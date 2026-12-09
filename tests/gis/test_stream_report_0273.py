"""ADR 0273 §7: the run report parses the streamer / pack / safety log lines exactly as the C# code prints them."""
from __future__ import annotations

import csv
import importlib.util
import json
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("stream_report", REPO / "scripts" / "stream-report.py")
sr = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(sr)

LOG = """\
[STREAM] on: start bialystok-industrial-c, 1/1 neighbour tile scenes available (0 from packs), load radius 400 m, unload +300 m, max 4 tiles, budget 1450 MB (High content, desktop)
[STREAM] pinned bialystok-industrial-c (start tile: no safe pose yet)
[STREAM] load World_bialystok-maczka_High_Tile (resident 1 tiles)
[STREAM] ready World_bialystok-maczka_High_Tile: load 1830 ms, activation 412 ms (96 chunks), vehicle 212 m from the tile, resident 2 tiles / 687 MB (ESTIMATED)
[STREAM] pinned bialystok-maczka (newest safe pose)
[PACKS] acquire dk65-06 set=0.1.0-abc scene=World_dk65-06 tile=World_dk65-06_Tile loaded 2 bundle(s), held regions 1, bundles 2
[STREAM] ready World_dk65-06_Tile: load 900 ms, activation 300 ms (40 chunks), vehicle 0 m from the tile, resident 3 tiles / 900 MB (ESTIMATED)
[STREAM] over budget: resident 1500 MB (ESTIMATED) > 1450 MB, loading the tile ahead anyway (ADR 0235 §4)
[STREAM] unload World_bialystok-maczka_High_Tile
[PACKS] release dk65-06|Low: unloaded [dk65-06,common], held regions 0
[SAFETY] reset #1 reason=Fell from=(1.0,2.0,3.0) speed=40 km/h -> safe pose (1,2,3) yaw=0 age=3.0 s
"""


def test_parse_log_counts_every_kind():
    r = sr.parse_log(LOG)
    assert r["on"].startswith("start bialystok-industrial-c")
    assert r["loads"] == 1 and r["unloads"] == 1 and r["over_budget"] == 1
    assert [p["tile"] for p in r["pins"]] == ["bialystok-industrial-c", "bialystok-maczka"]
    assert [x["load_ms"] for x in r["ready"]] == [1830, 900]
    assert r["ready"][1]["vehicle_m"] == 0
    assert r["packs_acquire"] == 1 and r["packs_release"] == 1
    assert [x["reason"] for x in r["resets"]] == ["Fell"]


def test_gate_flags_reset_late_tile_spikes_and_memory(tmp_path):
    frames = tmp_path / "frametimes.csv"
    frames.write_text("frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab\n" +
                      "".join(f"{i},{i / 60:.3f},{40.0 if i % 10 == 0 else 16.6},0,0,1,0,0\n" for i in range(200)), encoding="utf-8")
    mem = tmp_path / "mem.csv"
    mem.write_text("t_s,working_set_mb,private_mb\n0,3000,2900\n1,6500,6000\n", encoding="utf-8")
    f = sr.parse_frames(frames, 33.3)
    assert f["frames"] == 200 and f["over_threshold"] == 20 and f["max"] == 40.0
    m = sr.parse_memory(mem)
    assert m["peak_working_set_mb"] == 6500
    fails = sr.gate(sr.parse_log(LOG), f, m, 12, 6144)
    assert len(fails) == 4, fails
    ok = sr.gate(sr.parse_log(LOG.replace("vehicle 0 m", "vehicle 50 m").replace("[SAFETY] reset #1", "[SAFETY] x")), None, None, 12, None)
    assert ok == []


def test_gate_off_when_streaming_was_not_on():
    assert sr.gate(sr.parse_log("[STREAM] off: no neighbour tile scene"), None, None, 12, None)[0].startswith("streaming was not on")


@pytest.fixture
def timely_log(tmp_path):
    log = tmp_path / "stream.log"
    log.write_text("\n".join(LOG.splitlines()[:4]), encoding="utf-8")
    return log


@pytest.mark.parametrize("options", [("--frames",), ("--memory",), ("--frames", "--memory")])
@pytest.mark.parametrize("mode", ["--gate", "--full-gate"])
def test_gate_names_explicit_unreadable_inputs(timely_log, tmp_path, capsys, options, mode):
    args = ["--log", str(timely_log), "--json", mode]
    requested = [(option, tmp_path / f"absent-{option[2:]}.csv") for option in options]
    for option, path in requested:
        args.extend([option, str(path)])
    if mode == "--full-gate" or len(options) == 2:
        args.extend(["--memory-limit-mb", "100"])
    if mode == "--full-gate" and "--memory" not in options:
        memory = tmp_path / "memory.csv"
        memory.write_text("working_set_mb\n100\n", encoding="utf-8")
        args.extend(["--memory", str(memory)])
    if mode == "--full-gate" and "--frames" not in options:
        frames = tmp_path / "frames.csv"
        frames.write_text("frame,t_s,frame_ms\n1,0,16\n", encoding="utf-8")
        args.extend(["--frames", str(frames)])

    assert sr.main(args) == 1
    report = json.loads(capsys.readouterr().out)
    assert len(report["gate_failures"]) == len(requested)
    for (option, path), failure in zip(requested, report["gate_failures"]):
        assert option in failure and str(path) in failure
        assert report[option.removeprefix("--")] is None


@pytest.mark.parametrize("contents", [None, "working_set_mb\n", "working_set_mb\nunavailable\n"])
def test_gate_requires_working_set_samples_with_limit(timely_log, tmp_path, capsys, contents):
    args = ["--log", str(timely_log), "--json", "--gate", "--memory-limit-mb", "100"]
    path = tmp_path / "mem.csv"
    if contents is not None:
        path.write_text(contents, encoding="utf-8")
        args.extend(["--memory", str(path)])

    assert sr.main(args) == 1
    [failure] = json.loads(capsys.readouterr().out)["gate_failures"]
    assert "--memory-limit-mb" in failure and "--memory" in failure
    if contents is not None:
        assert str(path) in failure


def test_log_only_keeps_diagnostic_output(timely_log, capsys):
    assert sr.main(["--log", str(timely_log)]) == 0
    output = capsys.readouterr().out
    assert "STREAM  on:" in output and "ready 1" in output
    assert "smoothness not assessed" in output and "DIAGNOSTIC  PASS" in output


@pytest.mark.parametrize(("frame_ms", "expected_status", "failure"), [
    (None, "not_assessed", "missing frame timing evidence"),
    (33.3, "assessed", None),
    (50, "assessed", "13 frames > 33.3 ms (limit 12)"),
    ("NaN", "not_assessed", "no valid frame samples"),
])
def test_full_gate_requires_frame_evidence_and_checks_spike_limit(
        timely_log, tmp_path, capsys, frame_ms, expected_status, failure):
    memory = tmp_path / "memory.csv"
    memory.write_text("working_set_mb\n100\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--memory", str(memory), "--memory-limit-mb", "100", "--full-gate", "--json"]
    if frame_ms is not None:
        frames = tmp_path / "frames.csv"
        rows = ["NaN"] if frame_ms == "NaN" else ["50"] * 12 + [str(frame_ms), "16"]
        records = (f"{i},{i / 60:.4f},{ms}\n" for i, ms in enumerate(rows, 42))
        frames.write_text("frame,t_s,frame_ms\n" + "".join(records), encoding="utf-8")
        args.extend(["--frames", str(frames)])

    assert sr.main(args) == int(failure is not None)
    report = json.loads(capsys.readouterr().out)
    assert report["mode"] == "full_gate"
    assert report["frame_status"] == expected_status
    failures = report["gate_failures"]
    if frame_ms == "NaN":
        assert failures.pop(0) == f"--frames {frames}: rejected 1 frame_ms sample(s)"
    if failure is None:
        assert report["frames"]["over_threshold"] == 12
        assert failures == []
    else:
        [reason] = failures
        assert failure in reason
        if frame_ms is None:
            assert "--frames" in reason


@pytest.mark.parametrize(("last_frame", "spikes", "expected", "status", "code", "failure"), [
    (118, 12, 119, "MISMATCH", 1, "frame trace end mismatch (expected 119, got 118)"),
    (119, 13, 119, "VERIFIED", 1, "13 frames > 33.3 ms (limit 12)"),
    (119, 12, 119, "VERIFIED", 0, None),
    (120, 12, 119, "MISMATCH", 1, "frame trace end mismatch (expected 119, got 120)"),
    (118, 12, None, "UNVERIFIED", 0, None),
])
def test_full_gate_checks_expected_last_frame(
        timely_log, tmp_path, capsys, last_frame, spikes, expected, status, code, failure):
    frames = tmp_path / "frames.csv"
    memory = tmp_path / "memory.csv"
    first_frame = 42
    rows = (f"{i},{i / 60:.4f},{40 if i - first_frame < spikes else 16}\n" for i in range(first_frame, last_frame + 1))
    frames.write_text("frame,t_s,frame_ms\n" + "".join(rows), encoding="utf-8")
    memory.write_text("working_set_mb\n100\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "100", "--full-gate"]
    if expected is not None:
        args += ["--expect-last-frame", str(expected)]

    assert sr.main(args + ["--json"]) == code
    report = json.loads(capsys.readouterr().out)
    assert report["frames"]["over_threshold"] == spikes
    assert report["frame_end"] == {"status": status, "expected": expected, "actual": last_frame}
    if failure:
        [reason] = report["gate_failures"]
        assert failure in reason
    else:
        assert report["gate_failures"] == []

    assert sr.main(args) == code
    expected_display = "not supplied" if expected is None else str(expected)
    assert f"{status} (expected {expected_display}, actual {last_frame})" in capsys.readouterr().out


@pytest.mark.parametrize(("first", "last", "spikes", "expected", "expected_last", "status", "code", "failure"), [
    (0, 119, 13, 0, 119, "VERIFIED", 1, "13 frames > 33.3 ms (limit 12)"),
    (1, 119, 12, 0, 119, "MISMATCH", 1, "frame trace start mismatch (expected 0, got 1)"),
    (0, 119, 12, 0, 119, "VERIFIED", 0, None),
    (42, 161, 12, 42, None, "VERIFIED", 0, None),
    (41, 161, 12, 42, 161, "MISMATCH", 1, "frame trace start mismatch (expected 42, got 41)"),
    (1, 119, 12, None, 119, "UNVERIFIED", 0, None),
    (0, 118, 12, 0, 119, "VERIFIED", 1, "frame trace end mismatch (expected 119, got 118)"),
])
def test_full_gate_checks_expected_first_frame(
        timely_log, tmp_path, capsys, first, last, spikes, expected, expected_last, status, code, failure):
    frames = tmp_path / "frames.csv"
    memory = tmp_path / "memory.csv"
    rows = (f"{i},{i / 60:.4f},{40 if i - first < spikes else 16}\n" for i in range(first, last + 1))
    frames.write_text("frame,t_s,frame_ms\n" + "".join(rows), encoding="utf-8")
    memory.write_text("working_set_mb\n100\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "100", "--full-gate"]
    if expected is not None:
        args += ["--expect-first-frame", str(expected)]
    if expected_last is not None:
        args += ["--expect-last-frame", str(expected_last)]

    assert sr.main(args + ["--json"]) == code
    report = json.loads(capsys.readouterr().out)
    assert report["frames"]["frames"] == last - first + 1
    assert report["frames"]["over_threshold"] == spikes
    assert report["frame_start"] == {"status": status, "expected": expected, "actual": first}
    end_status = "UNVERIFIED" if expected_last is None else ("VERIFIED" if last == expected_last else "MISMATCH")
    assert report["frame_end"] == {"status": end_status, "expected": expected_last, "actual": last}
    if failure:
        [reason] = report["gate_failures"]
        assert failure in reason
    else:
        assert report["gate_failures"] == []

    assert sr.main(args) == code
    expected_display = "not supplied" if expected is None else str(expected)
    assert f"start   {status} (expected {expected_display}, actual {first})" in capsys.readouterr().out


@pytest.mark.parametrize("mode", [[], ["--gate"]])
@pytest.mark.parametrize("option", ["--expect-first-frame", "--expect-last-frame"])
def test_expected_frame_requires_full_gate(timely_log, capsys, mode, option):
    with pytest.raises(SystemExit) as exc_info:
        sr.main(["--log", str(timely_log), option, "0"] + mode)
    assert exc_info.value.code == 2
    assert f"{option} requires --full-gate" in capsys.readouterr().err


@pytest.mark.parametrize(("contents", "failure", "sample_count"), [
    ("frame,t_s,frame_ms\n15,0,16\n17,1,40\n", "line 3: frame gap (previous 15, expected 16, got 17)", 2),
    ("frame,t_s,frame_ms\n15,0,16\n16,1,40\n16,2,40\n",
     "line 4: repeated frame (previous 16, expected 17, got 16)", 3),
    ("frame,t_s,frame_ms\n15,0,16\n16,1,40\n14,2,40\n",
     "line 4: frame counter went backwards (previous 16, expected 17, got 14)", 3),
    ("frame,t_s,frame_ms\n15,0,16\n16.0,1,40\n", "line 3: expected an integer frame number, got '16.0'", 2),
    ("frame,t_s,frame_ms\n,0,16\n", "line 2: expected an integer frame number, got ''", 1),
    ("t_s,frame_ms\n0,16\n", "missing frame continuity evidence: missing 'frame' column", 1),
    ("frame, frame ,t_s,frame_ms\n15,16,0,16\n", "missing frame continuity evidence: duplicate 'frame' columns", 1),
    ('frame,t_s,frame_ms,ab\n15,0,16,"quoted\nfield"\n\n17,1,40,no\n',
     "line 5: frame gap (previous 15, expected 16, got 17)", 2),
])
def test_full_gate_requires_continuous_frame_counter(timely_log, tmp_path, capsys, contents, failure, sample_count):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "memory.csv"
    frames.write_text(contents, encoding="utf-8")
    memory.write_text("working_set_mb\n100\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory), "--memory-limit-mb", "100"]
    expected_stats = sr.parse_frames(frames, 33.3)
    assert expected_stats["frames"] == sample_count
    assert expected_stats["rejected_frames"] == 0

    for mode in ([], ["--gate"], ["--full-gate"]):
        full = mode == ["--full-gate"]
        assert sr.main(args + mode + ["--json"]) == int(full)
        report = json.loads(capsys.readouterr().out)
        assert report["frames"] == expected_stats
        assert report["gate_failures"] == ([f"--frames {frames}: {failure}"] if full else [])

    assert sr.main(args + ["--full-gate", "--expect-first-frame", "15", "--expect-last-frame", "17", "--json"]) == 1
    report = json.loads(capsys.readouterr().out)
    assert report["frame_start"] == {"status": "UNVERIFIED", "expected": 15, "actual": None}
    assert report["frame_end"] == {"status": "UNVERIFIED", "expected": 17, "actual": None}
    assert report["gate_failures"] == [f"--frames {frames}: {failure}"]

    assert sr.main(args + ["--full-gate"]) == 1
    assert f"FULL GATE  FAIL: --frames {frames}: {failure}" in capsys.readouterr().out


@pytest.mark.parametrize(("columns", "middle_time", "failure"), [
    (["t_s"], "1.0001", None),
    (["t_s"], "1.0000", None),
    (["t_s"], "0.0333", "line 61: t_s went backwards"),
    (["t_s"], "0.9999", "line 61: t_s went backwards"),
    (["t_s"], "0.99999999999999999999", "line 61: t_s went backwards"),
    (["t_s"], "NaN", "line 61: expected a finite, non-negative t_s"),
    (["t_s"], "Infinity", "line 61: expected a finite, non-negative t_s"),
    (["t_s"], "-0.0001", "line 61: expected a finite, non-negative t_s"),
    (["t_s"], "", "line 61: expected a finite, non-negative t_s"),
    (["t_s"], "bad", "line 61: expected a finite, non-negative t_s"),
    ([], "1.0001", "missing 't_s' column"),
    (["t_s", "t_s"], "1.0001", "duplicate 't_s' columns"),
    (["t_s", " t_s "], "1.0001", "duplicate 't_s' columns"),
])
def test_full_gate_checks_frame_timestamps(timely_log, tmp_path, capsys, columns, middle_time, failure):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "memory.csv"
    with frames.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["frame", *columns, "frame_ms"])
        for frame in range(1, 120):
            time = middle_time if frame == 60 else f"{(frame + 1) / 60:.4f}"
            writer.writerow([frame, *([time] * len(columns)), 40 if frame <= 12 else 16.667])
    memory.write_text("t_s,working_set_mb\n0,5000\n1,5050\n2,5020\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144"]
    stats = sr.parse_frames(frames, 33.3)
    assert (stats["frames"], stats["over_threshold"], stats["rejected_frames"]) == (119, 12, 0)
    full_options = ["--full-gate", "--expect-first-frame", "1", "--expect-last-frame", "119",
                    "--expect-ready-scene", "World_bialystok-maczka_High_Tile", "--max-memory-gap-s", "1"]

    for mode in ([], ["--gate"], full_options):
        full = mode == full_options
        assert sr.main(args + mode + ["--json"]) == int(full and failure is not None)
        report = json.loads(capsys.readouterr().out)
        assert report["frames"] == stats
        assert report["memory"]["peak_working_set_mb"] == 5050
        assert len(report["log"]["ready"]) == 1
        if full:
            assert report["frame_start"]["status"] == report["frame_end"]["status"] == "VERIFIED"
            assert report["memory_coverage"]["status"] == "VERIFIED"
        if full and failure:
            [message] = report["gate_failures"]
            assert message.startswith(f"--frames {frames}: {failure}")
        else:
            assert report["gate_failures"] == []

    if failure:
        assert sr.main(args + full_options) == 1
        assert f"FULL GATE  FAIL: --frames {frames}: {failure}" in capsys.readouterr().out


@pytest.mark.parametrize("measured_pause", [False, True])
def test_full_gate_frame_clock_jump(timely_log, tmp_path, capsys, measured_pause):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "memory.csv"
    memory.write_text("t_s,working_set_mb\n0,5000\n", encoding="utf-8")
    times = (40 if frame <= 12 else 16.7 for frame in range(1, 120))
    clock = 0.0
    with frames.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["frame", "t_s", "frame_ms"])
        for frame, ms in enumerate(times, 1):
            pause = 2500 if frame == 60 else 0
            clock += ms + pause
            writer.writerow([frame, f"{clock / 1000:.4f}", f"{ms + pause * measured_pause:.3f}"])
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144"]
    stats = sr.parse_frames(frames, 33.3)
    assert (stats["frames"], stats["over_threshold"]) == (119, 12 + measured_pause)
    for mode in ([], ["--gate"], ["--full-gate"]):
        assert sr.main(args + mode + ["--json"]) == int(bool(mode) and measured_pause)
        report = json.loads(capsys.readouterr().out)
        assert report["frames"] == stats
        assert "frame_clock" not in report

    checked = args + ["--full-gate", "--max-frame-clock-diff-ms", "1"]
    assert sr.main(checked + ["--json"]) == 1
    report = json.loads(capsys.readouterr().out)
    assert report["frames"] == stats
    if measured_pause:
        assert report["frame_clock"]["status"] == "VERIFIED"
        assert report["gate_failures"] == ["13 frames > 33.3 ms (limit 12)"]
    else:
        assert report["frame_clock"] == {
            "status": "FAIL", "limit_ms": "1.0", "worst_pair": {
                "path": str(frames), "line": 61, "previous_frame": 59, "frame": 60,
                "gap_ms": "2516.7", "frame_ms": "16.7", "diff_ms": "2500.0",
            },
        }
        assert sr.main(checked) == 1
        assert (f"{frames}: line 61: frames 59 -> 60, t_s gap 2516.7 ms, "
                "frame_ms 16.7 ms, difference 2500.0 ms") in capsys.readouterr().out


@pytest.mark.parametrize(("frozen", "frame", "diff_ms"), [(False, 60, "16.7"), (True, 2, "40.0")])
def test_full_gate_frame_clock_stop(timely_log, tmp_path, capsys, frozen, frame, diff_ms):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "memory.csv"
    memory.write_text("t_s,working_set_mb\n0,5000\n", encoding="utf-8")
    clock = 0
    with frames.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["frame", "t_s", "frame_ms"])
        for number in range(1, 120):
            duration = 400 if number <= 12 else 167  # Tenths of a millisecond
            if number == 1 or (not frozen and number != frame):
                clock += duration
            writer.writerow([number, f"{clock / 10000:.4f}", f"{duration / 10:.3f}"])

    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate"]
    assert sr.main(args + ["--json"]) == 0
    baseline = json.loads(capsys.readouterr().out)
    assert "frame_clock" not in baseline

    checked = args + ["--max-frame-clock-diff-ms", "1"]
    assert sr.main(checked + ["--json"]) == 1
    report = json.loads(capsys.readouterr().out)
    assert report["frames"] == baseline["frames"]
    stats = report["frames"]
    assert (stats["frames"], stats["over_threshold"], stats["p99"]) == (119, 12, 40)
    assert report["frame_clock"] == {
        "status": "FAIL", "limit_ms": "1.0", "worst_pair": {
            "path": str(frames), "line": frame + 1, "previous_frame": frame - 1, "frame": frame,
            "gap_ms": "0.0", "frame_ms": diff_ms, "diff_ms": diff_ms,
        },
    }
    assert sr.main(checked) == 1
    assert (f"{frames}: line {frame + 1}: frames {frame - 1} -> {frame}, t_s gap 0.0 ms, "
            f"frame_ms {diff_ms} ms, difference {diff_ms} ms") in capsys.readouterr().out
    assert sr.main(args + ["--max-frame-clock-diff-ms", diff_ms, "--json"]) == 0
    assert json.loads(capsys.readouterr().out)["frame_clock"]["status"] == "VERIFIED"


@pytest.mark.parametrize(("rows", "limit", "code", "status", "line"), [
    ("10,0.1000,9\n11,0.1167,16.600\n", "0.100", 0, "VERIFIED", 3),
    ("10,0.1000,9\n11,0.1167,16.600\n", "0.09999999999999999999", 1, "FAIL", 3),
    ("10,0.1000,9\n11,0.1167,16.800\n", "0.100", 0, "VERIFIED", 3),
    ("10,0.1000,9\n11,0.1167,16.800\n", "0.099", 1, "FAIL", 3),
    ("10,0.1000,9\n11,0.1000,0.040\n", "0", 0, "UNVERIFIED", None),
    ("10,0.1000,9\n11,0.1000,0.1005\n", "0", 0, "UNVERIFIED", None),
    ("10,0.1000,9\n11,0.0999,16.600\n", "0", 1, "UNVERIFIED", None),
    ("10,0.1000,9\n", "0", 0, "UNVERIFIED", None),
    ("10,0.1000,9\n\n11,0.1167,16.600\n", "0", 1, "FAIL", 4),
])
def test_full_gate_frame_clock_limit_and_unpaired_rows(timely_log, tmp_path, capsys, rows, limit, code, status, line):
    frames = tmp_path / "frametimes.csv"
    frames.write_text("frame,t_s,frame_ms\n" + rows, encoding="utf-8")
    memory = tmp_path / "memory.csv"
    memory.write_text("t_s,working_set_mb\n0,5000\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate", "--max-frame-clock-diff-ms", limit, "--json"]
    assert sr.main(args) == code
    report = json.loads(capsys.readouterr().out)
    clock = report["frame_clock"]
    assert clock["status"] == status
    if line is None:
        assert clock["worst_pair"] is None
    else:
        assert clock["worst_pair"]["line"] == line
        assert clock["worst_pair"]["diff_ms"] == "0.1"
    if "0.0999," in rows:
        assert "t_s went backwards" in report["gate_failures"][0]


@pytest.mark.parametrize(("args", "message"), [
    (["--max-frame-clock-diff-ms", "1"], "requires --full-gate"),
    (["--gate", "--max-frame-clock-diff-ms", "1"], "requires --full-gate"),
    (["--full-gate", "--max-frame-clock-diff-ms", "-1"], "must be finite and non-negative"),
    (["--full-gate", "--max-frame-clock-diff-ms", "NaN"], "must be finite and non-negative"),
    (["--full-gate", "--max-frame-clock-diff-ms", "Infinity"], "must be finite and non-negative"),
])
def test_frame_clock_limit_argument(timely_log, capsys, args, message):
    with pytest.raises(SystemExit) as exc:
        sr.main(["--log", str(timely_log), *args])
    assert exc.value.code == 2
    assert f"--max-frame-clock-diff-ms {message}" in capsys.readouterr().err


@pytest.mark.parametrize(("csv_contents", "limit", "code", "status", "gap", "peak", "reason"), [
    ("t_s,working_set_mb\n0,5000\n12,5000\n", "2", 1, "FAIL", 12, 5000, "t_s from 0.0 s to 12.0 s"),
    ("t_s,working_set_mb\n0,5000\n1,5000\n2,5000\n", "2", 0, "VERIFIED", 1, 5000, None),
    ("t_s,working_set_mb\n0,5000\n1,6500\n2,5000\n", "2", 1, "VERIFIED", 1, 6500, "peak working set 6500 MB"),
    ("t_s,working_set_mb\n0,5000\n2,5000\n", "2", 0, "VERIFIED", 2, 5000, None),
    ("t_s,working_set_mb\n1.00,5000\n2.00,5000\n", "1.00", 0, "VERIFIED", 1, 5000, None),
    ("t_s,working_set_mb\n1.14,5000\n2.14,5000\n", "1.00", 0, "VERIFIED", 1, 5000, None),
    ("t_s,working_set_mb\n1.14,5000\n2.13,5000\n", "1.00", 0, "VERIFIED", 0.99, 5000, None),
    ("t_s,working_set_mb\n1.14,5000\n2.15,5000\n", "1.00", 1, "FAIL", 1.01, 5000,
     "gap 1.01 s > 1.0 s (t_s from 1.14 s to 2.15 s)"),
    ("t_s,working_set_mb\n0,5000\n1,5000\n", "0.99999999999999999999999999999", 1, "FAIL", 1, 5000,
     "gap 1.0 s > 0.99999999999999999999999999999 s"),
    ("t_s,working_set_mb\n1,5000\n2.00000000000000000000000000001,5000\n", "1", 1, "FAIL", 1, 5000,
     "gap 1.00000000000000000000000000001 s > 1.0 s"),
    ("t_s,working_set_mb\n1,5000\n1.00000000000000000000000000001,5000\n", "1", 0, "VERIFIED", 1e-29,
     5000, None),
    ("working_set_mb\n5000\n5000\n", "2", 1, "FAIL", None, 5000, "missing 't_s' column"),
    ("t_s,working_set_mb\n2,5000\n1,5000\n", "2", 1, "FAIL", None, 5000, "line 3: t_s must strictly increase"),
    ("t_s,working_set_mb\n1,5000\n1,5000\n", "2", 1, "FAIL", None, 5000, "line 3: t_s must strictly increase"),
    ("t_s,working_set_mb\n0,5000\nNaN,5000\n", "2", 1, "FAIL", None, 5000, "line 3: expected a finite"),
    ("t_s, t_s,working_set_mb\n0,0,5000\n1,1,5000\n", "2", 1, "FAIL", None, 5000, "duplicate 't_s' columns"),
    ("t_s,working_set_mb\n0,5000\n", "2", 1, "FAIL", None, 5000, "need at least two memory timestamps"),
    ("working_set_mb\n5000\n", None, 0, "UNVERIFIED", None, 5000, None),
])
def test_full_gate_memory_coverage(timely_log, tmp_path, capsys, csv_contents, limit, code, status, gap, peak, reason):
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n0,0,16\n1,1,16\n", encoding="utf-8")
    memory = tmp_path / "mem.csv"
    memory.write_text(csv_contents, encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate"]
    if limit is not None:
        args.extend(["--max-memory-gap-s", limit])

    assert sr.main(args + ["--json"]) == code
    captured = capsys.readouterr()
    assert captured.err == ""
    report = json.loads(captured.out)
    coverage = report["memory_coverage"]
    assert coverage["status"] == status
    assert coverage["limit_s"] == (float(limit) if limit is not None else None)
    assert coverage["max_gap_s"] == gap
    if gap is not None:
        assert isinstance(coverage["max_gap_s"], float)
    if gap == 12:
        assert (coverage["from_s"], coverage["to_s"]) == (0, 12)
    assert report["memory"]["peak_working_set_mb"] == peak
    assert bool(report["gate_failures"]) == (reason is not None)
    if reason:
        assert reason in report["gate_failures"][0]

    assert sr.main(args) == code
    captured = capsys.readouterr()
    assert captured.err == ""
    output = captured.out
    assert f"memory coverage {status}" in output
    if gap is not None:
        assert f"max gap {float(gap)} s" in output
    if reason:
        assert reason in output


@pytest.mark.parametrize(("mode", "limit", "reason"), [
    ([], "2", "requires --full-gate"),
    (["--gate"], "2", "requires --full-gate"),
    (["--full-gate"], "0", "must be finite and positive"),
    (["--full-gate"], "-1", "must be finite and positive"),
    (["--full-gate"], "nan", "must be finite and positive"),
    (["--full-gate"], "inf", "must be finite and positive"),
])
def test_invalid_memory_gap_option(timely_log, capsys, mode, limit, reason):
    with pytest.raises(SystemExit) as exc:
        sr.main(["--log", str(timely_log), *mode, "--max-memory-gap-s", limit])
    assert exc.value.code == 2
    assert f"--max-memory-gap-s {reason}" in capsys.readouterr().err


@pytest.mark.parametrize(("times", "bounds", "start_status", "end_status", "inner_status"), [
    (["1.14", "2.14", "3.14"], ("0.14", "4.14"), "VERIFIED", "VERIFIED", "VERIFIED"),
    (["1.14", "2.14", "3.14"], ("0.13999999999999999999999999999", "4.14"), "FAIL", "VERIFIED", "VERIFIED"),
    (["1.14", "2.14", "3.14"], ("0.14", "4.14000000000000000000000000001"), "VERIFIED", "FAIL", "VERIFIED"),
    (["0", "1", "2"], ("0", "5"), "VERIFIED", "FAIL", "VERIFIED"),
    (["3", "4", "5"], ("0", "5"), "FAIL", "VERIFIED", "VERIFIED"),
    (["0", "2"], ("0", "2"), "VERIFIED", "VERIFIED", "FAIL"),
    (["0", "1", "2"], ("0.5", "1.5"), "VERIFIED", "VERIFIED", "VERIFIED"),
    (["3", "4"], ("0", None), "FAIL", "UNVERIFIED", "VERIFIED"),
    (["0", "1"], (None, "5"), "UNVERIFIED", "FAIL", "VERIFIED"),
    (["3", "4"], (None, None), "UNVERIFIED", "UNVERIFIED", "VERIFIED"),
    (["0", "nan"], ("0", "2"), "FAIL", "FAIL", "FAIL"),
])
def test_full_gate_memory_edges(timely_log, tmp_path, capsys, times, bounds, start_status, end_status, inner_status):
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n0,0,16\n1,1,16\n", encoding="utf-8")
    memory = tmp_path / "mem.csv"
    memory.write_text("t_s,working_set_mb\n" + "".join(f"{time},5000\n" for time in times), encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate", "--max-memory-gap-s", "1", "--expect-last-frame", "1"]
    for edge, bound in zip(("start", "end"), bounds):
        if bound is not None:
            args.extend((f"--expect-memory-{edge}-s", bound))
    code = int("FAIL" in (start_status, end_status, inner_status))
    assert sr.main(args + ["--json"]) == code
    report = json.loads(capsys.readouterr().out)
    assert report["frame_end"]["status"] == "VERIFIED"
    assert report["memory"]["peak_working_set_mb"] == 5000
    assert report["memory_coverage"]["status"] == inner_status
    assert sr.main(args) == code
    output = capsys.readouterr().out
    for edge, status, bound, actual in zip(("start", "end"), (start_status, end_status), bounds, (times[0], times[-1])):
        result = report["memory_edges"][edge]
        assert result["status"] == status
        assert f"memory {edge} edge {status}" in output
        if times[-1] == "nan":
            assert result["actual_s"] is None
        else:
            assert float(result["actual_s"]) == float(actual)
        if bound is None:
            assert result["expected_s"] is None
        else:
            assert float(result["expected_s"]) == float(bound)
        assert (f"memory {edge} edge:" in " ".join(report["gate_failures"])) == (status == "FAIL")
        if status == "FAIL" and len(bound) > 10:
            assert bound in output
            assert result["gap_s"] == "1.00000000000000000000000000001"


@pytest.mark.parametrize(("options", "reason"), [
    (["--expect-memory-start-s", "0"], "requires --full-gate and --max-memory-gap-s"),
    (["--full-gate", "--expect-memory-end-s", "12"], "requires --full-gate and --max-memory-gap-s"),
    (["--expect-memory-start-s", "-1"], "must be finite and non-negative"),
    (["--expect-memory-start-s", "garbage"], "must be finite and non-negative"),
    (["--expect-memory-end-s", "inf"], "must be finite and non-negative"),
    (["--expect-memory-end-s", "nan"], "must be finite and non-negative"),
    (["--expect-memory-start-s", "2", "--expect-memory-end-s", "1"], "must be less than"),
    (["--expect-memory-start-s", "2", "--expect-memory-end-s", "2"], "must be less than"),
])
def test_invalid_memory_edges(timely_log, capsys, options, reason):
    if "requires" not in reason:
        options = ["--full-gate", "--max-memory-gap-s", "1", *options]
    with pytest.raises(SystemExit) as exc:
        sr.main(["--log", str(timely_log), *options])
    assert exc.value.code == 2
    assert reason in capsys.readouterr().err


def test_full_gate_requires_memory_evidence_and_limit(timely_log, tmp_path, capsys):
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0,16\n", encoding="utf-8")
    assert sr.main(["--log", str(timely_log), "--frames", str(frames), "--full-gate", "--json"]) == 1
    report = json.loads(capsys.readouterr().out)
    assert len(report["gate_failures"]) == 2
    assert any("--memory-limit-mb" in failure for failure in report["gate_failures"])
    assert any("--memory with working_set_mb" in failure for failure in report["gate_failures"])


@pytest.mark.parametrize("bad_value", ["NaN", ""])
@pytest.mark.parametrize("option", ["frames", "memory"])
def test_full_gate_rejects_mixed_required_samples(timely_log, tmp_path, capsys, option, bad_value):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "mem.csv"
    frame_row = f"1,1,{bad_value}\n" if option == "frames" else ""
    memory_row = f"1,{bad_value}\n" if option == "memory" else ""
    frames.write_text("frame,t_s,frame_ms\n0,0,16\n" + frame_row, encoding="utf-8")
    memory.write_text("t_s,working_set_mb\n0,5000\n" + memory_row, encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144"]
    path, field = (frames, "frame_ms") if option == "frames" else (memory, "working_set_mb")
    reason = f"--{option} {path}: rejected 1 {field} sample(s)"

    for mode in ([], ["--gate"], ["--full-gate"]):
        full = mode == ["--full-gate"]
        assert sr.main(args + mode + ["--json"]) == int(full)
        report = json.loads(capsys.readouterr().out)
        assert report["gate_failures"] == ([reason] if full else [])
        assert report["frame_status"] == "assessed"
        assert report["frames"]["frames"] == 1
        assert report["frames"]["max"] == 16
        assert report["frames"]["rejected_frames"] == int(option == "frames")
        assert report["memory"]["samples"] == 1
        assert report["memory"]["peak_working_set_mb"] == 5000
        assert report["memory"]["rejected_working_set_samples"] == int(option == "memory")

    assert sr.main(args + ["--full-gate"]) == 1
    assert f"FULL GATE  FAIL: {reason}" in capsys.readouterr().out


def test_full_gate_keeps_invalid_private_memory_diagnostic(timely_log, tmp_path, capsys):
    frames = tmp_path / "frametimes.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0,16\n", encoding="utf-8")
    memory = tmp_path / "mem.csv"
    memory.write_text("working_set_mb,private_mb\n5000,NaN\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate", "--json"]

    assert sr.main(args) == 0
    report = json.loads(capsys.readouterr().out)
    assert report["gate_failures"] == []
    assert report["memory"]["rejected_private_samples"] == 1


@pytest.mark.parametrize(("option", "malformed_row", "expected_width", "actual_width"), [
    ("frames", "2,0.033,16.667,40,0,0,0,0,", 8, 9),
    ("frames", "2,0.033,16.667,0,0,0,0", 8, 7),
    ("memory", "2,5000,6500,6000", 3, 4),
    ("memory", '"2\n",5000', 3, 2),
])
def test_full_gate_checks_csv_record_width(
        timely_log, tmp_path, capsys, option, malformed_row, expected_width, actual_width):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "memory.csv"
    frame_prefix = ('frame,t_s,frame_ms,gpu_ms,gc_bytes,draws,tris,ab\n'
                    '1,0.016,16.667,0,0,0,0,"quoted, field\nsecond line"\n\n')
    memory_prefix = 't_s,working_set_mb,private_mb\n"1\n",5000,\n\n'
    spikes = "".join(f"{i},0.05,40,0,0,0,0,\n" for i in range(3, 15))
    frames.write_text(frame_prefix + "2,0.033,16.667,0,0,0,0,\n" + spikes,
                      encoding="utf-8-sig")
    memory.write_text(memory_prefix + "2,5000,\n", encoding="utf-8-sig")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate", "--json"]

    assert sr.main(args) == 0
    valid = json.loads(capsys.readouterr().out)
    assert valid["frames"]["over_threshold"] == 12
    assert valid["memory"]["peak_private_mb"] is None

    path, prefix = (frames, frame_prefix) if option == "frames" else (memory, memory_prefix)
    suffix = spikes if option == "frames" else ""
    path.write_text(prefix + malformed_row + "\n" + suffix, encoding="utf-8-sig")
    assert sr.main(args) == 1
    invalid = json.loads(capsys.readouterr().out)
    assert invalid[option] is None
    assert invalid["gate_failures"] == [
        f"cannot read --{option} {path}: CSV width mismatch at line 5: "
        f"expected {expected_width} fields, got {actual_width}"
    ]


@pytest.mark.parametrize(("option", "column", "prefix", "values"), [
    ("frames", "frame_ms", "", "40,16"),
    ("memory", "working_set_mb", "", "6500,5000"),
    ("memory", "private_mb", "working_set_mb,", "5000,4500,4100"),
])
@pytest.mark.parametrize(("padding", "encoding"), [
    ("{}", "utf-8"),
    (" {} ", "utf-8"),
    ("{}", "utf-8-sig"),
])
def test_full_gate_rejects_duplicate_metric_headers(
        timely_log, tmp_path, capsys, option, column, prefix, values, padding, encoding):
    frames = tmp_path / "frametimes.csv"
    memory = tmp_path / "mem.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0,16\n", encoding="utf-8")
    memory.write_text("working_set_mb,private_mb\n5000,4500\n", encoding="utf-8")
    path = frames if option == "frames" else memory
    path.write_text(f"{prefix}{column},{padding.format(column)}\n{values}\n", encoding=encoding)
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate"]

    assert sr.main(args + ["--json"]) == 1
    report = json.loads(capsys.readouterr().out)
    [failure] = report["gate_failures"]
    assert failure == f"cannot read --{option} {path}: duplicate CSV column(s): {column}"
    assert report[option] is None

    assert sr.main(args) == 1
    assert f"FULL GATE  FAIL: {failure}" in capsys.readouterr().out


@pytest.mark.parametrize(("distance_m", "expected_failure"), [
    (None, "no streamed tile ready"),
    (212, None),
    (0, "already inside"),
])
def test_corridor_gate_requires_a_timely_ready(tmp_path, capsys, distance_m, expected_failure):
    lines = LOG.splitlines(keepends=True)
    run = "".join(lines[:2])
    if distance_m is not None:
        run += lines[2] + lines[3].replace("vehicle 212 m", f"vehicle {distance_m} m")
    log_path = tmp_path / "player.log"
    log_path.write_text(run, encoding="utf-8")

    args = ["--log", str(log_path), "--json"]
    assert sr.main([*args, "--gate"]) == (0 if expected_failure is None else 1)
    report = json.loads(capsys.readouterr().out)
    assert [tile["vehicle_m"] for tile in report["log"]["ready"]] == ([] if distance_m is None else [distance_m])
    if expected_failure is None:
        assert report["gate_failures"] == []
    else:
        assert len(report["gate_failures"]) == 1
        assert expected_failure in report["gate_failures"][0]

    assert sr.main(args) == 0
    diagnostic = json.loads(capsys.readouterr().out)
    assert report["mode"] == "gate" and diagnostic["mode"] == "diagnostic"
    assert diagnostic == {**report, "mode": "diagnostic", "frame_status": "not_assessed"}


@pytest.mark.parametrize("on_first", [True, False], ids=["on-ready-off", "off-on-ready"])
def test_cli_requires_selection_and_gates_each_session(tmp_path, capsys, on_first):
    log = tmp_path / "combined.log"
    on = [LOG.splitlines()[i] for i in (0, 3)]
    off = ["[STREAM] off: no neighbour tile scene"]
    lines = on + off if on_first else off + on
    log.write_text("\n".join(f"12-04 10:00:00.000 I Unity: {line}" for line in lines), encoding="utf-8")
    args = ["--log", str(log), "--gate", "--json"]

    with pytest.raises(SystemExit) as exc:
        sr.main(args)
    assert exc.value.code == 2
    error = capsys.readouterr()
    assert error.out == ""
    assert "2 streaming sessions" in error.err and "--session" in error.err

    on_session = 1 if on_first else 2
    assert sr.main(args + ["--session", str(on_session)]) == 0
    enabled = json.loads(capsys.readouterr().out)
    assert enabled["log"]["on"].startswith("start ")
    assert enabled["log"]["off"] is None
    assert len(enabled["log"]["ready"]) == 1
    assert enabled["log"]["session"] == {
        "number": on_session, "count": 2, "start_line": on_session, "end_line": on_session + 1,
    }

    off_session = 3 - on_session
    assert sr.main(args + ["--session", str(off_session)]) == 1
    disabled = json.loads(capsys.readouterr().out)
    assert disabled["log"]["on"] is None
    assert disabled["log"]["off"] == "no neighbour tile scene"
    assert disabled["log"]["ready"] == []
    assert disabled["gate_failures"][0].startswith("streaming was not on")


@pytest.mark.parametrize(("variant", "expected_code"), [
    ("complete", 0),
    ("missing", 1),
    ("duplicate", 1),
    ("at_entry", 1),
    ("no_expectations", 0),
])
def test_full_gate_requires_timely_ready_for_each_expected_scene(tmp_path, capsys, variant, expected_code):
    first_scene = "World_dk65-03_High_Tile"
    second_scene = "World_dk65-04_High_Tile"
    first_ready = LOG.splitlines()[3].replace("World_bialystok-maczka_High_Tile", first_scene)
    second_ready = first_ready.replace(first_scene, second_scene)
    selected_ready = {
        "complete": [second_ready],
        "missing": [],
        "duplicate": [first_ready],
        "at_entry": [second_ready.replace("vehicle 212 m", "vehicle 0 m")],
        "no_expectations": [],
    }
    log = tmp_path / "player.log"
    log.write_text("\n".join([LOG.splitlines()[0], first_ready, *selected_ready[variant],
                              "[STREAM] on: another attempt", first_ready, second_ready]), encoding="utf-8")
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0,16.6\n", encoding="utf-8")
    memory = tmp_path / "memory.csv"
    memory.write_text("working_set_mb\n90\n", encoding="utf-8")
    args = ["--log", str(log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "100", "--session", "1", "--full-gate",
            "--required-scene", "World_elsewhere_High_Tile"]
    if variant != "no_expectations":
        args += ["--expect-ready-scene", first_scene, "--expect-ready-scene", second_scene]

    assert sr.main(args + ["--json"]) == expected_code
    report = json.loads(capsys.readouterr().out)
    missing = f"missing timely ready for expected scene(s): {second_scene}"
    failures = [missing] if expected_code else []
    if variant == "at_entry":
        failures.insert(0, f"tile(s) ready only with the vehicle already inside: {second_scene}")
    assert report["gate_failures"] == failures

    if variant == "missing":
        assert sr.main(args) == 1
        assert f"FULL GATE  FAIL: {missing}" in capsys.readouterr().out


@pytest.mark.parametrize("mode", [[], ["--gate"]], ids=["diagnostic", "partial"])
def test_expect_ready_scene_requires_full_gate(timely_log, capsys, mode):
    with pytest.raises(SystemExit) as exc:
        sr.main(["--log", str(timely_log), *mode, "--expect-ready-scene", "World_dk65-04_High_Tile"])
    assert exc.value.code == 2
    assert "--expect-ready-scene requires --full-gate" in capsys.readouterr().err


@pytest.mark.parametrize(("events", "session", "missing", "reject_line"), [
    ("a A u a A", None, (), None),
    ("a A u a", None, ((5, "a"),), None),
    ("a A u a r", None, (), 6),
    ("A", None, (), None),
    ("a b B A u a A", None, (), None),
    ("a b B u a A", None, ((2, "a"),), None),
    ("a b B a A", None, ((2, "a"),), None),
    ("a b A B u a b A", None, ((8, "b"),), None),
    ("a A u a | A", "1", ((5, "a"),), None),
    ("a A u a | A", "2", (), None),
    ("a A | A a", "2", ((6, "a"),), None),
], ids=["reload", "missing", "rejection", "ready-only", "interleaved",
        "unload-before-ready", "retry-before-ready", "other-scene-missing",
        "ready-in-next-session", "second-session", "ready-before-load"])
def test_full_gate_matches_each_load_to_its_outcome(
        timely_log, tmp_path, capsys, events, session, missing, reject_line):
    a = "World_bialystok-maczka_High_Tile"
    b = "World_bialystok-kleeberga_High_Tile"
    on, _, load, ready = LOG.splitlines()[:4]
    lines = {"a": load, "b": load.replace(a, b), "A": ready, "B": ready.replace(a, b),
             "u": f"[STREAM] unload {a}", "r": f"[STREAM] {a} has no WorldRegionRoot: unloading", "|": on}
    timely_log.write_text("\n".join([on, *(f"I Unity: {lines[event]}" for event in events.split())]), encoding="utf-8")
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0,16.6\n", encoding="utf-8")
    memory = tmp_path / "memory.csv"
    memory.write_text("working_set_mb\n90\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--full-gate", "--frames", str(frames),
            "--memory", str(memory), "--memory-limit-mb", "100", "--required-scene", a,
            "--expect-ready-scene", a]
    if "b" in events:
        args += ["--expect-ready-scene", b]
    if session:
        args += ["--session", session]

    scenes = {"a": a, "b": b}
    failures = [f"unfinished load for expected scene {scenes[key]} (log line {line})" for line, key in missing]
    if reject_line:
        failures.append(f"rejected scene {a}: has no WorldRegionRoot (log line {reject_line})")
    code = int(bool(failures))
    assert sr.main(args + ["--json"]) == code
    result = json.loads(capsys.readouterr().out)
    assert result["gate_failures"] == failures
    assert result["log"]["unfinished_loads"] == [{"scene": scenes[key], "line": line} for line, key in missing]

    assert sr.main(args) == code
    text = capsys.readouterr().out
    assert ("FULL GATE  FAIL: " + "; ".join(failures) if failures else "FULL GATE  PASS") in text


@pytest.mark.parametrize("option, valid_field, bad_field, line, valid_failures", [
    ("frames", '"quoted, ""AB""\nsecond line"', '"AB', 15,
     ["13 frames > 33.3 ms (limit 12)"]),
    ("memory", '"4900"', '"4900', 3,
     ["peak working set 6500 MB > 6144 MB"]),
])
def test_full_gate_rejects_unterminated_quotes(
        timely_log, tmp_path, capsys, option, valid_field, bad_field, line, valid_failures):
    frames = tmp_path / "frames.csv"
    memory = tmp_path / "memory.csv"
    frames.write_text("frame,t_s,frame_ms,ab\n1,0,16.6,no\n", encoding="utf-8")
    memory.write_text("working_set_mb,private_mb\n5000,4900\n", encoding="utf-8")
    path = frames if option == "frames" else memory
    contents = ("frame,t_s,frame_ms,ab\n1,0,16.6,no\n2,1,40,{field}\n" + "".join(f"{i},{i},40,no\n" for i in range(3, 15))
                if option == "frames"
                else "working_set_mb,private_mb\n5000,{field}\n6500,6000\n")
    args = ["--log", str(timely_log), "--frames", str(frames), "--memory", str(memory),
            "--memory-limit-mb", "6144", "--full-gate", "--json"]

    path.write_text(contents.format(field=valid_field), encoding="utf-8-sig")
    assert sr.main(args) == 1
    valid = json.loads(capsys.readouterr().out)
    assert valid[option] is not None
    assert valid["gate_failures"] == valid_failures

    path.write_text(contents.format(field=bad_field), encoding="utf-8-sig")
    assert sr.main(args) == 1
    invalid = json.loads(capsys.readouterr().out)
    assert invalid[option] is None
    assert len(invalid["gate_failures"]) == 1
    assert invalid["gate_failures"][0].startswith(f"cannot read --{option} {path}: CSV syntax error at line {line}:")


@pytest.mark.parametrize("contents, line", [
    ('"frame_ms,ab\n16.6,no\n', 2),
    ('frame_ms,ab\n16.6,"closed"trailing\n', 2),
])
def test_csv_syntax_errors_report_the_parser_line(tmp_path, contents, line):
    path = tmp_path / "frames.csv"
    path.write_text(contents, encoding="utf-8")
    with pytest.raises(csv.Error, match=rf"CSV syntax error at line {line}:"):
        sr.parse_frames(path, 33.3)


def test_sessions_scope_resets_and_other_events():
    preamble = "[SAFETY] reset #5 reason=Fell\n"
    second = "[STREAM] on: start knyszyn\n"
    combined = preamble + LOG + second
    first = sr.parse_log(combined, session=1)
    assert first["resets"] == [{"n": 1, "reason": "Fell"}]
    assert first["packs_acquire"] == 1 and first["loads"] == 1 and len(first["ready"]) == 2
    assert first["session"]["start_line"] == 2
    current = sr.parse_log(combined, session=2)
    assert current["on"] == "start knyszyn"
    assert current["resets"] == current["ready"] == current["pins"] == []
    assert current["packs_acquire"] == current["loads"] == current["unloads"] == 0
    assert current["session"]["start_line"] == current["session"]["end_line"] == len(combined.splitlines())


@pytest.mark.parametrize("session", [0, -1, 2])
def test_invalid_session_number(session):
    with pytest.raises(ValueError, match=r"--session .* out of range"):
        sr.parse_log(LOG, session=session)


def test_log_without_markers_is_diagnostic_only():
    text = "[SAFETY] reset #1 reason=Fell"
    report = sr.parse_log(text)
    assert report["session"] is None
    assert report["resets"] == [{"n": 1, "reason": "Fell"}]
    assert sr.gate(report, None, None, 12, None)[0].startswith("streaming was not on")
    with pytest.raises(ValueError, match="0 streaming sessions"):
        sr.parse_log(text, session=1)


@pytest.mark.parametrize(
    "rows, samples, rejected_ws, rejected_private, peak_ws, peak_private, status, failure",
    [
        ("0,NaN,NaN\n1,200,150\n", 1, 1, 1, 200, 150, 1, "peak working set 200 MB"),
        ("0,200,150\n1,NaN,NaN\n", 1, 1, 1, 200, 150, 1, "peak working set 200 MB"),
        ("", 0, 0, 0, None, None, 1, "no valid working_set_mb samples"),
        ("0,-1,-2\n", 0, 1, 1, None, None, 1, "no valid working_set_mb samples"),
        ("0,bad,60\n1,,\n", 0, 2, 0, None, 60, 1, "no valid working_set_mb samples"),
        ("0,200,150\n", 1, 0, 0, 200, 150, 1, "peak working set 200 MB"),
        ("0,inf,-inf\n1,80,bad\n2,0,\n", 2, 1, 2, 80, None, 0, None),
        ("0,100,\n", 1, 0, 0, 100, None, 0, None),
    ],
)
def test_memory_csv_gate(tmp_path, capsys, rows, samples, rejected_ws, rejected_private,
                         peak_ws, peak_private, status, failure):
    log = tmp_path / "player.log"
    log.write_text("\n".join(LOG.splitlines()[:4]), encoding="utf-8")
    mem = tmp_path / "mem.csv"
    mem.write_text("t_s,working_set_mb,private_mb\n" + rows, encoding="utf-8")
    args = ["--log", str(log), "--memory", str(mem), "--memory-limit-mb", "100", "--gate"]
    assert sr.main(args + ["--json"]) == status
    result = json.loads(capsys.readouterr().out, parse_constant=pytest.fail)
    assert result["memory"] == {
        "samples": samples,
        "rejected_working_set_samples": rejected_ws,
        "rejected_private_samples": rejected_private,
        "peak_working_set_mb": peak_ws,
        "peak_private_mb": peak_private,
    }
    if failure:
        assert len(result["gate_failures"]) == 1
        assert failure in result["gate_failures"][0]
    else:
        assert result["gate_failures"] == []

    assert sr.main(args) == status
    output = capsys.readouterr().out
    assert f"rejected WS {rejected_ws}, private {rejected_private}" in output
    if peak_ws is None:
        assert "peak working set n/a" in output


@pytest.mark.parametrize(
    "contents, peak, rejected",
    [("", None, 0), ("t_s,other_mb\n0,200\n", None, 1), ("t_s,working_set_mb\n0,0\n", 0, 0)],
)
def test_memory_csv_missing_counters_or_valid_zero(tmp_path, contents, peak, rejected):
    mem = tmp_path / "mem.csv"
    mem.write_text(contents, encoding="utf-8-sig")
    result = sr.parse_memory(mem)
    assert result["peak_private_mb"] is None
    assert result["rejected_private_samples"] == 0
    assert result["peak_working_set_mb"] == peak
    assert result["rejected_working_set_samples"] == rejected


@pytest.mark.parametrize("limit, expected_code", [("6144", 1), ("7000", 0), (None, 0)])
def test_memory_limit_on_valid_samples(timely_log, tmp_path, capsys, limit, expected_code):
    memory = tmp_path / "memory.csv"
    memory.write_text("t_s,working_set_mb\n0,3000\n1,6500\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--memory", str(memory), "--gate", "--json"]
    if limit is not None:
        args.extend(["--memory-limit-mb", limit])

    assert sr.main(args) == expected_code
    result = json.loads(capsys.readouterr().out)
    assert result["memory"]["peak_working_set_mb"] == 6500
    assert result["gate_failures"] == (["peak working set 6500 MB > 6144 MB"] if expected_code else [])


@pytest.mark.parametrize("limit_args", [
    ("--memory-limit-mb", "nan"),
    ("--memory-limit-mb", "inf"),
    ("--memory-limit-mb=-inf",),
    ("--memory-limit-mb", "-inf"),
    ("--memory-limit-mb", "1e999"),
])
def test_non_finite_memory_limit_is_invalid(timely_log, tmp_path, capsys, limit_args):
    memory = tmp_path / "memory.csv"
    memory.write_text("t_s,working_set_mb\n0,3000\n1,6500\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--memory", str(memory), "--gate", "--json", *limit_args]

    with pytest.raises(SystemExit) as error:
        sr.main(args)
    assert error.value.code == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    diagnostic = captured.err.splitlines()[-1]
    assert "error:" in diagnostic and "--memory-limit-mb" in diagnostic
    if limit_args != ("--memory-limit-mb", "-inf"):
        assert "must be finite" in diagnostic


@pytest.mark.parametrize(("rows", "valid", "rejected", "exit_code"), [
    ("1,16\n2,NaN\n3,invalid\n4,-1\n", 1, 3, 0),
    ("1,NaN\n2,invalid\n3,-1\n", 0, 3, 1),
    ("", 0, 0, 1),
    ('1,Inf\n2,-Inf\n3,0\n4,\n5,""\n', 0, 5, 1),
    ("1,16\n", 1, 0, 0),
])
def test_frame_sample_gate_and_json(tmp_path, capsys, rows, valid, rejected, exit_code):
    log = tmp_path / "player.log"
    log.write_text("\n".join(LOG.splitlines()[:4]), encoding="utf-8")
    frames = tmp_path / "frametimes.csv"
    frames.write_text("frame,frame_ms\n" + rows, encoding="utf-8")
    args = ["--log", str(log), "--frames", str(frames)]

    def reject_non_json_constant(token):
        pytest.fail(f"non-JSON constant: {token}")

    assert sr.main(args + ["--gate", "--json"]) == exit_code
    result = json.loads(capsys.readouterr().out, parse_constant=reject_non_json_constant)
    stats = result["frames"]
    assert stats["frames"] == valid
    assert stats["rejected_frames"] == rejected
    assert stats["over_threshold"] == 0
    assert [stats[key] for key in ("p50", "p95", "p99", "max")] == [16.0 if valid else None] * 4
    assert result["gate_failures"] == ([] if valid else ["frametimes CSV has no valid frame samples"])

    assert sr.main(args) == 0
    report = capsys.readouterr().out
    assert f"{valid} valid, {rejected} rejected" in report
    assert ("p50 16.0" in report) == bool(valid)
    assert ("DIAGNOSTIC  FAIL: frametimes CSV has no valid frame samples" in report) == (valid == 0)


def test_non_finite_frame_threshold_is_invalid(capsys):
    with pytest.raises(SystemExit) as error:
        sr.main(["--log", "unused.log", "--threshold-ms", "NaN", "--json"])
    assert error.value.code == 2
    assert "--threshold-ms must be finite" in capsys.readouterr().err


PACK_SCENE = "World_bialystok-kleeberga_High_Tile"
BOUNDARY_SCENE = "World_dk65-01_High_Tile"
PACK_REASON = "pack not usable (verify / load / no tile scene)"
BOUNDARY_REASON = "not in the build"
PACK_CLOSURE = f"[STREAM] {PACK_SCENE}: {PACK_REASON}: seam stays closed"
BOUNDARY_CLOSURE = f"W Unity: [STREAM] {BOUNDARY_SCENE} {BOUNDARY_REASON}: seam stays closed"


@pytest.mark.parametrize(("closures", "required", "blocking"), [
    ((PACK_CLOSURE,), (), ((PACK_SCENE, PACK_REASON),)),
    ((BOUNDARY_CLOSURE,), (), ()),
    ((PACK_CLOSURE, BOUNDARY_CLOSURE), (PACK_SCENE,), ((PACK_SCENE, PACK_REASON),)),
    ((PACK_CLOSURE, BOUNDARY_CLOSURE), (BOUNDARY_SCENE,), ((BOUNDARY_SCENE, BOUNDARY_REASON),)),
    ((PACK_CLOSURE, BOUNDARY_CLOSURE), (PACK_SCENE, BOUNDARY_SCENE),
     ((PACK_SCENE, PACK_REASON), (BOUNDARY_SCENE, BOUNDARY_REASON))),
    ((PACK_CLOSURE, BOUNDARY_CLOSURE), ("World_bialystok-maczka_High_Tile",), ()),
])
def test_gate_distinguishes_closed_seams(tmp_path, capsys, closures, required, blocking):
    log = tmp_path / "player.log"
    timely = "\n".join(line for line in LOG.splitlines() if "[STREAM] on:" in line or "vehicle 212 m" in line)
    log.write_text(timely + "\n" + "\n".join(closures), encoding="utf-8")
    args = ["--log", str(log)]
    for scene in required:
        args.extend(["--required-scene", scene])
    assert sr.main(args + ["--gate", "--json"]) == int(bool(blocking))
    report = json.loads(capsys.readouterr().out)
    details = []
    if PACK_CLOSURE in closures:
        details.append({"scene": PACK_SCENE, "kind": "pack_not_usable", "reason": PACK_REASON})
    if BOUNDARY_CLOSURE in closures:
        details.append({"scene": BOUNDARY_SCENE, "kind": "not_in_build", "reason": BOUNDARY_REASON})
    assert report["log"]["closed_seams"] == len(closures)
    assert report["log"]["closed_seam_details"] == details
    assert report["gate_failures"] == [f"closed seam to {scene}: {reason}" for scene, reason in blocking]

    assert sr.main(args) == 0
    summary = capsys.readouterr().out
    for detail in details:
        assert f"seam    {detail['scene']}: {detail['reason']}" in summary
    assert ("DIAGNOSTIC  FAIL" if blocking else "DIAGNOSTIC  PASS") in summary


@pytest.mark.parametrize("mode", ["--gate", "--full-gate"])
@pytest.mark.parametrize(("session", "required", "blocking"), [
    (2, None, True),
    (2, PACK_SCENE, True),
    (2, BOUNDARY_SCENE, False),
    (1, PACK_SCENE, False),
])
def test_gate_checks_scene_rejections_after_ready(timely_log, tmp_path, capsys, mode, session, required, blocking):
    ready_session = timely_log.read_text(encoding="utf-8").replace("World_bialystok-maczka_High_Tile", PACK_SCENE)
    log_lines = [
        "player startup",
        *ready_session.splitlines(),
        *ready_session.splitlines(),
        f"[STREAM] unload {PACK_SCENE}",
        f"[STREAM] load {PACK_SCENE} (resident 2 tiles)",
        f"E Unity: [STREAM] {PACK_SCENE} has no WorldRegionRoot: unloading",
    ]
    timely_log.write_text("\n".join(log_lines) + "\n", encoding="utf-8")
    args = ["--log", str(timely_log), "--session", str(session)]
    if required:
        args += ["--required-scene", required]
    if mode == "--full-gate":
        frames = tmp_path / "frames.csv"
        frames.write_text("frame,t_s,frame_ms\n0,0,16.6\n1,1,16.6\n", encoding="utf-8")
        memory = tmp_path / "memory.csv"
        memory.write_text("t_s,working_set_mb\n0,5000\n1,5000\n", encoding="utf-8")
        args += ["--frames", str(frames), "--memory", str(memory), "--memory-limit-mb", "6144"]

    details = {"scene": PACK_SCENE, "reason": "has no WorldRegionRoot", "line": len(log_lines)}
    failure = f"rejected scene {PACK_SCENE}: has no WorldRegionRoot (log line {len(log_lines)})"
    assert sr.main(args + [mode, "--json"]) == int(blocking)
    report = json.loads(capsys.readouterr().out)
    assert [entry["scene"] for entry in report["log"]["ready"]] == [PACK_SCENE]
    assert report["log"]["rejected_scenes"] == ([details] if session == 2 else [])
    assert report["gate_failures"] == ([failure] if blocking else [])

    assert sr.main(args) == 0
    summary = capsys.readouterr().out
    diagnostic = f"reject  {PACK_SCENE}: has no WorldRegionRoot (log line {len(log_lines)})"
    assert (diagnostic in summary) == (session == 2)
    assert ("DIAGNOSTIC  FAIL" if blocking else "DIAGNOSTIC  PASS") in summary
