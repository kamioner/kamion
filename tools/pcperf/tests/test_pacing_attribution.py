"""ADR 0333: pacing_attribution splits slow frames into clean, contended and unsampled."""
import csv
import json
import sys
from fractions import Fraction
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pacing_attribution as pa  # noqa: E402


def _write(run: Path, frames, sysload_rows):
    (run / "frametimes.csv").write_text(
        "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab\n"
        + "".join(f"{i},{t},{ms},5,7,1.00,2,\n" for i, (t, ms) in enumerate(frames)), encoding="utf-8")
    hdr = ("wall,t_game_s,cpu_total_pct,cpu_game_pct,cpu_other_pct,game_fg,fg_name,mem_avail_mb,gpu_util_pct,"
           "gpu_clock_mhz,mem_clock_mhz,gpu_pstate,gpu_power_w,gpu_temp_c,top_other\n")
    (run / "sysload.csv").write_text(hdr + "".join(
        f"x,{t},{o + 20},20,{o},{fg},Kamion,1000,50,1500,4000,P0,100,60,Unity:1={o};robocopy:2=1\n"
        for t, o, fg in sysload_rows), encoding="utf-8")


@pytest.mark.parametrize(("filename", "field", "values"), [
    ("frames.csv", "frame_ms", ("16", "50")),
    ("frametimes.csv", "frame_ms", ("16", "50")),
    ("frames.csv", "t_s", ("9", "10.1")),
    ("frametimes.csv", "t_s", ("9", "10.1")),
    ("frames.csv", "frame", ("0", "1")),
    ("frametimes.csv", "frame", ("0", "1")),
    ("sysload.csv", "cpu_other_pct", ("2", "35")),
    ("sysload.csv", "t_game_s", ("11.5", "50")),
    ("sysload.csv", "game_fg", ("0", "1")),
])
@pytest.mark.parametrize("reverse", [False, True])
def test_duplicate_csv_columns_replace_gate_report(tmp_path, capsys, filename, field, values, reverse):
    _write(tmp_path, [(10.1, 50)], [(11.5, 2, 1)])
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--require-foreground", "--json", str(output)]
    assert pa.main(args) == 0
    assert json.loads(output.read_text(encoding="utf-8"))["slow_clean"] == 1
    capsys.readouterr()

    path = tmp_path / filename
    context = {"frame_ms": ("t_s", "10.1"), "t_s": ("frame_ms", "50")}
    other_field, other_value = context.get(field, ("t_game_s", "11.5"))
    if field == other_field:
        other_field, other_value = "cpu_other_pct", "2"
    first, second = values[::-1] if reverse else values
    path.write_text(f'{field},{other_field},"{field}"\n{first},{other_value},{second}\n', encoding="utf-8-sig")
    if filename == "frames.csv":
        (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":0}}', encoding="utf-8")

    assert pa.main(args) == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    error = f"{path}: duplicate CSV column(s): {field}"
    assert captured.err == f"duplicate_csv_columns: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "duplicate_csv_columns", "error": error, "path": str(path), "fields": [field],
    }


def test_unused_duplicate_csv_columns_do_not_affect_attribution(tmp_path, capsys):
    _write(tmp_path, [(10.1, 50)], [(11.5, 2, 1)])
    (tmp_path / "frametimes.csv").write_text(
        "frame,t_s,frame_ms,gpu_ms,gpu_ms\n0,10.1,50,5,7\n", encoding="utf-8",
    )
    (tmp_path / "sysload.csv").write_text(
        "t_game_s,cpu_other_pct,wall,wall\n11.5,2,first,second\n", encoding="utf-8",
    )
    assert pa.main([str(tmp_path)]) == 0
    assert "clean 1  contended 0  unsampled 0" in capsys.readouterr().out


def test_duplicate_csv_columns_without_json_name_every_field(tmp_path, capsys):
    _write(tmp_path, [(10.1, 50)], [(11.5, 2, 1)])
    path = tmp_path / "sysload.csv"
    path.write_text("t_game_s,game_fg,cpu_other_pct,t_game_s,game_fg\n", encoding="utf-8")
    assert pa.main([str(tmp_path)]) == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err == f"duplicate_csv_columns: {path}: duplicate CSV column(s): t_game_s, game_fg\n"


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("copies, player_time, duration, frame", [
    (1, 10.1, 50, "97"),
    (9, 10.1, 50, "97"),
    (1, 10.1, 16, "97"),
    (1, 12, 16, "097"),
])
def test_duplicate_frame_anywhere_replaces_gate_report(tmp_path, capsys, name, shift, copies,
                                                       player_time, duration, frame):
    _write(tmp_path, [(10.1, 50)], [(11.5, 2, 1)])
    if name == "frames.csv":
        (tmp_path / "run.json").write_text(
            json.dumps({"recording": {"windowStartRealtime_s": shift}}), encoding="utf-8",
        )
    path = tmp_path / name
    valid = f'frame,t_s,frame_ms,note\n97,{10.1-shift:.4f},50,"start\ncontinued"\n\n'
    path.write_text(valid, encoding="utf-8")
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--t-max", "11", "--json", str(output)]
    assert pa.main(args) == 0
    assert json.loads(output.read_text(encoding="utf-8"))["slow_clean"] == 1
    capsys.readouterr()

    path.write_text(valid + f"{frame},{player_time-shift:.4f},{duration},copy\n" * copies, encoding="utf-8")
    assert pa.main(args) == 2
    captured = capsys.readouterr()
    error = f"{path}: duplicate frame=97 (CSV lines 2 and 5)"
    assert captured.out == ""
    assert captured.err == f"duplicate_frame: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "duplicate_frame", "error": error, "path": str(path), "frame": 97, "lines": [2, 5],
    }


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("has_frame", [False, True])
@pytest.mark.parametrize("t_min, contended", [("10", 1), ("11.1", 0)])
def test_backwards_frame_timestamp_replaces_gate_report(tmp_path, capsys, name, shift, has_frame,
                                                       t_min, contended):
    _write(tmp_path, [], [(11, 1, 1), (12, 25, 1)])
    if name == "frames.csv":
        (tmp_path / "run.json").write_text(
            json.dumps({"recording": {"windowStartRealtime_s": shift}}), encoding="utf-8",
        )
    path = tmp_path / name
    header = ("frame," if has_frame else "") + "t_s,frame_ms,note\n"
    first = ("101," if has_frame else "") + f'{10.95 - shift:.3f},16,"start\ncontinued"\n\n'
    second = ("102," if has_frame else "") + "{:.3f},100,slow\n"
    third = ("103," if has_frame else "") + f"{11.5 - shift:.3f},16,end\n"
    path.write_text(header + first + second.format(11.05 - shift) + third, encoding="utf-8")
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0", "--t-min", t_min, "--json", str(output)]
    assert pa.main(args) == 0
    valid_report = json.loads(output.read_text(encoding="utf-8"))
    assert (valid_report["slow_clean"], valid_report["slow_contended"]) == (0, contended)
    capsys.readouterr()

    path.write_text(header + first + second.format(10.94 - shift) + third, encoding="utf-8")
    assert pa.main(args) == 2
    captured = capsys.readouterr()
    error = f"{path}: CSV line 5: t_s moved backwards from 10.95 s to 10.94 s on the player clock"
    assert captured.out == ""
    assert captured.err == f"nonmonotonic_frame_timestamp: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "nonmonotonic_frame_timestamp", "error": error, "path": str(path),
        "line": 5, "field": "t_s", "previous_t_s": 10.95, "current_t_s": 10.94,
    }


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("has_frame", [False, True])
def test_equal_timestamps_remain_distinct_frames(tmp_path, name, shift, has_frame):
    if name == "frames.csv":
        (tmp_path / "run.json").write_text(
            json.dumps({"recording": {"windowStartRealtime_s": shift}}), encoding="utf-8",
        )
    prefix = "frame," if has_frame else ""
    (tmp_path / name).write_text(
        f"{prefix}t_s,frame_ms\n"
        + "".join(f"{str(frame) + ',' if has_frame else ''}{10.1-shift:.4f},50\n" for frame in (97, 98)),
        encoding="utf-8",
    )
    assert pa.read_frames(tmp_path) == [(Fraction("10.1"), 50)] * 2


@pytest.mark.parametrize("frame", ["", "97.5"])
def test_invalid_frame_number_is_reported(tmp_path, frame, capsys):
    path = tmp_path / "frametimes.csv"
    path.write_text(f"frame,t_s,frame_ms\n{frame},10.1,50\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--json", str(output)]) == 2
    assert capsys.readouterr().err.startswith("invalid_frame_number: ")
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_frame_number", "error": f"{path}: CSV line 2: frame={frame!r} must be an integer",
        "path": str(path), "line": 2, "field": "frame", "value": frame,
    }


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("source", ["frames", "sysload"])
@pytest.mark.parametrize("mutation, difference", [("before_metric", 1), ("extra_tail", 1), ("short", -1)])
def test_csv_record_width_replaces_gate_report(tmp_path, capsys, name, shift, source, mutation, difference):
    frame_path = tmp_path / name
    sysload_path = tmp_path / "sysload.csv"
    if shift:
        (tmp_path / "run.json").write_text(json.dumps({
            "recording": {"windowStartRealtime_s": shift},
        }), encoding="utf-8")
    frame_rows = [["t_s", "frame_ms", "note", "unused"]]
    frame_rows += [[10.1 + i * 0.05 - shift, 50 if i < 13 else 16, "left, right\nnext line", ""]
                   for i in range(14)]
    sysload_rows = [
        ["t_game_s", "cpu_other_pct", "top_other", "unused"],
        [11.5, 0, "worker, helper\nnext line", ""],
        [12.5, 0, "worker", ""],
    ]
    for path, rows in [(frame_path, frame_rows), (sysload_path, sysload_rows)]:
        with path.open("w", encoding="utf-8-sig", newline="") as stream:
            csv.writer(stream).writerows(rows)

    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--json", str(output)]
    assert pa.main(args) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow_clean"]) == (14, 13)
    assert not capsys.readouterr().err

    # The second data record starts on physical line 4, after a quoted multiline field.
    path, rows = (frame_path, frame_rows) if source == "frames" else (sysload_path, sysload_rows)
    record = rows[2]
    if mutation == "before_metric":
        record.insert(1, 16 if source == "frames" else 35)
    elif mutation == "extra_tail":
        record.append("extra")
    else:
        record.pop()
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        csv.writer(stream).writerows(rows)

    assert pa.main(args) == 2
    captured = capsys.readouterr()
    error = f"{path}: CSV line 4: expected 4 fields from the header, got {4 + difference}"
    assert not captured.out
    assert captured.err == f"invalid_csv_width: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_csv_width", "error": error, "path": str(path),
        "line": 4, "expected_fields": 4, "actual_fields": 4 + difference,
    }


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("source", ["frames", "sysload"])
@pytest.mark.parametrize("location", ["header", "record"])
def test_csv_syntax_replaces_gate_report(tmp_path, capsys, name, shift, source, location):
    frame_path = tmp_path / name
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    frame_rows = [f'{10.1 + i * 0.05 - shift:.3f},{16 if i == 0 else 50},"frame, {i}"\n'
                  for i in range(14)]
    frame_rows[0] = frame_rows[0].replace('0"\n', '0\ncontinued"\n')
    frame_rows[-1] = frame_rows[-1].replace('"frame, 13"', "last")
    frame_path.write_text('t_s,frame_ms,"note"\n' + "".join(frame_rows), encoding="utf-8-sig")
    sysload_path = tmp_path / "sysload.csv"
    sysload_path.write_text(
        't_game_s,cpu_other_pct,"fg_name"\n10,0,"start, HUD"\n11,0,HUD\n', encoding="utf-8-sig",
    )
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0", "--t-min", "10", "--t-max", "11", "--json", str(output)]
    assert pa.main(args) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow_clean"], report["slow_unsampled"], report["seconds_sampled"]) == (
        14, 13, 0, 2,
    )
    assert not capsys.readouterr().err

    path = frame_path if source == "frames" else sysload_path
    if location == "header":
        field, line = ("note" if source == "frames" else "fg_name"), 1
    else:
        field, line = ("frame, 12", 15) if source == "frames" else ("start, HUD", 2)
    original = path.read_text(encoding="utf-8-sig")
    path.write_text(original.replace(f'"{field}"\n', f'"{field}\n', 1), encoding="utf-8-sig")

    assert pa.main(args) == 2
    captured = capsys.readouterr()
    reason = """',' expected after '"'""" if location == "header" else "unexpected end of data"
    error = f"{path}: CSV line {line}: {reason}"
    assert not captured.out
    assert captured.err == f"invalid_csv_syntax: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_csv_syntax", "error": error, "path": str(path), "line": line,
    }


def test_short_frame_outside_window_is_rejected(tmp_path):
    _write(tmp_path, [(10.1, 50)], [(11.5, 2, 1)])
    with (tmp_path / "frametimes.csv").open("a", encoding="utf-8") as stream:
        stream.write("1,9,16\n")
    with pytest.raises(pa.CsvRecordWidthError, match="CSV line 3: expected 8 fields from the header, got 3"):
        pa.read_frames(tmp_path, t_min=10)


def test_clean_vs_contended(tmp_path):
    frames = [(10.0 + i * 0.5, 16.7) for i in range(40)] + [(12.2, 55.0), (20.2, 48.0), (25.2, 45.0)]
    frames.sort()
    rows = [(10.5 + i, 2.0, 1) for i in range(20)]
    rows[10] = (20.5, 35.0, 1)          # other process busy -> covers frame at 20.2
    rows[15] = (25.5, 1.0, 0)           # game not in foreground -> covers 25.2
    _write(tmp_path, frames, rows)
    r = pa.attribute(pa.read_frames(tmp_path), pa.read_sysload(tmp_path / "sysload.csv", 0.0), require_fg=True)
    assert r.slow == 3
    assert r.slow_clean == 1 and r.clean_slow_list[0][0] == 12.2
    assert r.slow_contended == 2
    assert r.reasons["not_foreground"] == 1
    assert r.contenders["Unity"] == 2


def test_unsampled_and_exit_codes(tmp_path):
    _write(tmp_path, [(50.0, 80.0)], [(10.5, 0.0, 1)])
    r = pa.attribute(pa.read_frames(tmp_path), pa.read_sysload(tmp_path / "sysload.csv", 0.0))
    assert r.slow_unsampled == 1
    assert pa.main([str(tmp_path)]) == 0
    assert pa.main([str(tmp_path / "nope")]) == 2


@pytest.mark.parametrize("samples, last_frame, expected", [
    ("11,0\n12,0\n", 11.5, (2, 0, 2, 0, 0)),
    ("3,35\n11,0\n12,0\n20,35\n", 11.5, (2, 0, 2, 0, 0)),
    ("3,35\n11,35\n12,0\n20,35\n", 11.5, (2, 1, 1, 1, 0)),
    ("3,35\n11,0\n12.25,35\n20,35\n", 12, (2, 1, 1, 1, 0)),
    ("3,35\n11,0\n15,35\n20,35\n", 12, (1, 0, 1, 0, 1)),
    ("11,0\n11.75,35\n12.25,35\n12.25,35\n", 12, (3, 2, 1, 1, 0)),
    ("11,0\n12,0\n12.25,35\n", 12, (2, 0, 2, 0, 0)),
])
@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
def test_sysload_window(tmp_path, name, shift, samples, last_frame, expected):
    (tmp_path / name).write_text(
        f"t_s,frame_ms\n{10.5 - shift},55\n{last_frame - shift},60\n", encoding="utf-8",
    )
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    (tmp_path / "sysload.csv").write_text(
        "t_game_s,cpu_other_pct\n" + "".join(
            f"{float(t) + 0.5},{cpu}\n" for t, cpu in csv.reader(samples.splitlines())
        ), encoding="utf-8",
    )
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--t-min", "10", "--t-max", "12", "--json", str(output)]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert tuple(report[key] for key in (
        "seconds_sampled", "seconds_contended", "slow_clean", "slow_contended", "slow_unsampled",
    )) == expected


@pytest.mark.parametrize("name, origin_ms", [("frametimes.csv", 0), ("frames.csv", 9000)])
@pytest.mark.parametrize("offset, sample_end, frame_end_ms, expected", [
    ("0", "10.05", 10050, (13, 0)),
    ("0.30", "10.35", 10049, (13, 0)),
    ("0.30", "10.35", 10050, (13, 0)),
    ("0.30", "10.35", 10051, (12, 1)),
])
def test_decimal_sample_end(tmp_path, name, origin_ms, offset, sample_end, frame_end_ms, expected):
    times = [9400 + i * 50 for i in range(12)] + [frame_end_ms]
    (tmp_path / name).write_text(
        "t_s,frame_ms\n" + "".join(f"{(t - origin_ms) / 1000:.3f},50\n" for t in times), encoding="utf-8",
    )
    (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":9}}', encoding="utf-8")
    (tmp_path / "sysload.csv").write_text(f"t_game_s,cpu_other_pct\n{sample_end},0\n12,35\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--offset-s", offset, "--t-min", "9", "--json", str(output)]) == 0
    result = json.loads(output.read_text(encoding="utf-8"))
    assert (result["slow_clean"], result["slow_contended"]) == expected
    assert (result["frames"], result["slow"], result["slow_unsampled"]) == (13, 13, 0)
    assert (result["seconds_sampled"], result["seconds_contended"]) == (2, 1)


@pytest.mark.parametrize("name, times", [("frametimes.csv", ("0.299", "0.3", "0.4", "0.401")),
                                         ("frames.csv", ("0.199", "0.2", "0.3", "0.301"))])
@pytest.mark.parametrize("end, covered", [
    ("3.199", 1), ("3.200", 1), ("3.201", 0), ("3.20000000000000000000000000001", 0),
])
def test_decimal_window_edges_and_coverage_gap(tmp_path, name, times, end, covered):
    before, first, last, after = times
    (tmp_path / name).write_text(
        f"t_s,frame_ms\n{before},bad\n{first},50\n{last},50\n{after},bad\n", encoding="utf-8",
    )
    (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":0.1}}', encoding="utf-8")
    # The clean sample ends at the lower window bound. The contended sample starts
    # covering the window only if its end is at most 2.5 s after the upper bound.
    (tmp_path / "sysload.csv").write_text(f"t_game_s,cpu_other_pct\n0.6,0\n{end},35\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--offset-s", "0.3", "--t-min", "0.3", "--t-max", "0.4",
                    "--json", str(output)]) == 0
    result = json.loads(output.read_text(encoding="utf-8"))
    assert (result["frames"], result["slow"], result["slow_clean"]) == (2, 2, 1)
    assert (result["slow_contended"], result["slow_unsampled"]) == (covered, 1 - covered)
    assert (result["seconds_sampled"], result["seconds_contended"]) == (1 + covered, covered)


def test_decimal_clocks_distinguish_timestamps_beyond_float_precision(tmp_path):
    (tmp_path / "frames.csv").write_text("t_s,frame_ms\n0.0000000000000001,50\n0,50\n", encoding="utf-8")
    (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":10}}', encoding="utf-8")
    with pytest.raises(pa.FrameTimestampOrderError):
        pa.read_frames(tmp_path)

    sysload = tmp_path / "sysload.csv"
    sysload.write_text("t_game_s,cpu_other_pct\n10,0\n10.0000000000000001,35\n", encoding="utf-8")
    assert [sample.cpu_other for sample in pa.read_sysload(sysload, 0)] == [0, 35]
    sysload.write_text("t_game_s,cpu_other_pct\n10,0\n10.0,35\n", encoding="utf-8")
    with pytest.raises(pa.SysloadConflictError):
        pa.read_sysload(sysload, 0)


@pytest.mark.parametrize("name, metadata, expected_time, expected_contended", [
    ("frames.csv", '{"recording":{"windowStartRealtime_s":20}}', 21, 1),
    ("frames.csv", '{"recording":{"windowStartRealtime_s":0}}', 1, 0),
    ("frametimes.csv", '{"recording":{"windowStartRealtime_s":20}}', 1, 0),
    ("frametimes.csv", "{", 1, 0),
])
def test_frame_clock_matches_sysload(tmp_path, name, metadata, expected_time, expected_contended):
    (tmp_path / name).write_text("frame,t_s,frame_ms\n1,1.0,55\n", encoding="utf-8")
    (tmp_path / "run.json").write_text(metadata, encoding="utf-8")
    (tmp_path / "sysload.csv").write_text("t_game_s,cpu_other_pct\n1.5,0\n21.5,35\n", encoding="utf-8")
    frames = pa.read_frames(tmp_path)
    assert frames == [(expected_time, 55.0)]
    result = pa.attribute(frames, pa.read_sysload(tmp_path / "sysload.csv", 0.5),
                          t_min=expected_time, t_max=expected_time)
    assert (result.slow, result.slow_contended, result.slow_clean) == (1, expected_contended, 1 - expected_contended)


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("cpu_pair", [(0, 35), (35, 0)])
def test_cli_rejects_conflicting_sysload_samples(tmp_path, capsys, name, shift, cpu_pair):
    (tmp_path / name).write_text(
        "t_s,frame_ms\n" + "".join(f"{10 + i / 20 - shift:.2f},50\n" for i in range(1, 14)),
        encoding="utf-8",
    )
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    sysload = tmp_path / "probe.csv"
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--sysload", str(sysload), "--offset-s", "0.25", "--t-max", "10.75"]
    header = "t_game_s,cpu_other_pct\n"
    sysload.write_text(header + "11.000,0\n", encoding="utf-8")
    assert pa.main([*args, "--json", str(output)]) == 0
    valid = json.loads(output.read_text(encoding="utf-8"))
    assert (valid["slow_clean"], valid["slow_contended"], valid["slow_unsampled"]) == (13, 0, 0)
    assert valid["seconds_sampled"] == 1
    capsys.readouterr()

    cpu_a, cpu_b = cpu_pair
    sysload.write_text(header + f"11.000,{cpu_a}\n\n11,{cpu_b}\n", encoding="utf-8")
    assert pa.main(args) == 2
    diagnostic = capsys.readouterr()
    assert not diagnostic.out
    assert str(sysload) in diagnostic.err
    assert "t_game_s=11.0" in diagnostic.err
    assert "CSV lines 2 and 4" in diagnostic.err

    assert pa.main([*args, "--json", str(output)]) == 2
    raw = output.read_text(encoding="utf-8")
    report = json.loads(raw)
    assert raw == json.dumps(report, indent=2, allow_nan=False)
    assert report == {
        "status": "conflicting_sysload_samples",
        "error": diagnostic.err.strip().split(": ", 1)[1],
        "path": str(sysload),
        "t_game_s": 11.0,
        "lines": [2, 4],
    }


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("bad_value", ["", "NaN", "n/a", "inf", "-inf"])
@pytest.mark.parametrize("has_next_sample", [False, True])
def test_invalid_sysload_timestamp_replaces_gate_report(tmp_path, capsys, name, shift, bad_value, has_next_sample):
    (tmp_path / name).write_text(
        "t_s,frame_ms\n" + "".join(f"{10 + i / 20 - shift:.2f},{50 if i < 13 else 17}\n" for i in range(14)),
        encoding="utf-8",
    )
    if shift:
        (tmp_path / "run.json").write_text(json.dumps({
            "recording": {"windowStartRealtime_s": shift},
        }), encoding="utf-8")
    sysload = tmp_path / "probe.csv"
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--sysload", str(sysload), "--offset-s", "0", "--json", str(output)]
    header = "cpu_other_pct,t_game_s\n\n"
    next_sample = "35,12.000\n" if has_next_sample else ""
    sysload.write_text(header + "0,11.000\n" + next_sample, encoding="utf-8")
    assert pa.main(args) == 0
    valid = json.loads(output.read_text(encoding="utf-8"))
    assert tuple(valid[key] for key in ("frames", "slow", "slow_clean", "slow_contended", "slow_unsampled")) == (
        14, 13, 13, 0, 0,
    )
    assert not capsys.readouterr().err

    bad_row = f"0,{bad_value}"
    sysload.write_text(header + bad_row + "\n" + next_sample, encoding="utf-8")
    assert pa.main(args) == 2
    captured = capsys.readouterr()
    assert not captured.out
    error = f"{sysload}: CSV line 3: t_game_s={bad_value!r} must be a finite source timestamp with a finite player time"
    assert captured.err == f"invalid_sysload_timestamp: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_sysload_timestamp", "error": error, "path": str(sysload),
        "line": 3, "field": "t_game_s", "value": bad_value,
    }


def test_sysload_timestamp_that_overflows_player_clock_is_rejected(tmp_path):
    sysload = tmp_path / "sysload.csv"
    sysload.write_text("t_game_s,cpu_other_pct\n1e308,0\n", encoding="utf-8")
    with pytest.raises(pa.SysloadTimestampError, match=r"t_game_s='1e308'"):
        pa.read_sysload(sysload, -1e308)


@pytest.mark.parametrize("name, player_time", [("frametimes.csv", 0), ("frames.csv", 20)])
def test_zero_frame_timestamp_on_inclusive_window_bounds(tmp_path, name, player_time):
    (tmp_path / name).write_text("t_s,frame_ms\n0,55\n", encoding="utf-8")
    (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":20}}', encoding="utf-8")
    assert pa.read_frames(tmp_path, player_time, player_time) == [(player_time, 55)]


def test_archived_first_relative_frame_is_selected_on_player_clock(tmp_path):
    start = 5.74002640589569
    (tmp_path / "frames.csv").write_text("t_s,frame_ms\n\n-0.0002,1551.208\n0.0438,34.811\n",
                                        encoding="utf-8")
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": start},
    }), encoding="utf-8")
    assert pa.read_frames(tmp_path, 5.7398, 5.74) == [(Fraction("5.73982640589569"), 1551.208)]
    assert pa.read_frames(tmp_path, 0, 3) == []


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 0)])
def test_first_frame_before_player_start_is_rejected(tmp_path, name, shift):
    (tmp_path / name).write_text("t_s,frame_ms\n-0.0002,50\n", encoding="utf-8")
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    with pytest.raises(pa.FrameTimestampError, match=r"CSV line 2: t_s='-0.0002'"):
        pa.read_frames(tmp_path)


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 20)])
def test_cli_requires_frames_in_selected_window(tmp_path, capsys, name, shift):
    (tmp_path / name).write_text("t_s,frame_ms\n1,55\n2,60\n4,16\n", encoding="utf-8")
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    (tmp_path / "sysload.csv").write_text(
        f"t_game_s,cpu_other_pct\n{2 + shift},1\n{3 + shift},1\n", encoding="utf-8",
    )
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0", "--json", str(output)]

    assert pa.main([*args, "--t-min", str(shift), "--t-max", str(shift + 3)]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert report["frames"] == report["slow_clean"] == 2
    assert report["clean_slow"] == [[shift + 1, 55, 1], [shift + 2, 60, 1]]

    empty_args = ["--t-min", "0", "--t-max", "3"] if shift else []
    for window_args, status, bounds, upper_text in (
        (empty_args, "no_frames_in_window", (0, 3) if shift else (10, None), "3.0" if shift else "inf"),
        (["--t-min", "3", "--t-max", "1"], "invalid_time_window", (3, 1), "1.0"),
    ):
        assert pa.main([*args, *window_args]) == 2
        report = json.loads(output.read_text(encoding="utf-8"))
        assert report["status"] == status
        assert (report["t_min_s"], report["t_max_s"]) == bounds
        assert "slow_clean" not in report
        assert f"--t-min {bounds[0]:.1f} s, --t-max {upper_text} s" in report["error"]
        assert report["error"] in capsys.readouterr().err

    fast_time = str(shift + 4)
    assert pa.main([*args, "--t-min", fast_time, "--t-max", fast_time]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow"]) == (1, 0)
    assert "status" not in report


@pytest.mark.parametrize("rows", ["", "9,NaN\n9,Inf\n9,0\n9,-1\n9,\n"])
def test_no_usable_frames_is_an_empty_window(tmp_path, rows):
    (tmp_path / "frametimes.csv").write_text("t_s,frame_ms\n" + rows, encoding="utf-8")
    (tmp_path / "sysload.csv").write_text("t_game_s,cpu_other_pct\n11,1\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--json", str(output)]) == 2
    assert json.loads(output.read_text(encoding="utf-8"))["status"] == "no_frames_in_window"


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("bad_value", ["", "broken", "NaN", "inf", "-inf", "-0.0002"])
def test_invalid_frame_timestamp_replaces_gate_report(tmp_path, capsys, name, shift, bad_value):
    path = tmp_path / name
    header = "frame,t_s,frame_ms\n"
    rows = [f"{i},{10 + i / 20 - shift:.2f},{50 if i < 14 else 16}\n" for i in range(1, 15)]
    rows.insert(6, "\n")
    path.write_text(header + "".join(rows), encoding="utf-8")
    (tmp_path / "run.json").write_text(json.dumps({
        "recording": {"windowStartRealtime_s": shift},
    }), encoding="utf-8")
    (tmp_path / "sysload.csv").write_text("t_game_s,cpu_other_pct\n11,0\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    # With the shift, a small negative source timestamp would land inside this window.
    args = [str(tmp_path), "--offset-s", "0", "--t-min", "9", "--t-max", "11", "--json", str(output)]
    assert pa.main(args) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow_clean"]) == (14, 13)
    assert not capsys.readouterr().err

    rows[7] = f"7,{bad_value},50\n"
    path.write_text(header + "".join(rows), encoding="utf-8")
    assert pa.main(args) == 2
    diagnostic = capsys.readouterr()
    assert not diagnostic.out
    error = (f"{path}: CSV line 9: t_s={bad_value!r} must yield a finite, non-negative "
             "player time; only the first frames.csv record may precede the recording start")
    assert diagnostic.err == f"invalid_frame_timestamp: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_frame_timestamp", "error": error, "path": str(path),
        "line": 9, "field": "t_s", "value": bad_value,
    }


def test_frame_timestamp_that_overflows_player_clock_is_rejected(tmp_path):
    (tmp_path / "frames.csv").write_text("t_s,frame_ms\n1e308,50\n", encoding="utf-8")
    (tmp_path / "run.json").write_text('{"recording":{"windowStartRealtime_s":1e308}}', encoding="utf-8")
    with pytest.raises(pa.FrameTimestampError, match=r"t_s='1e308'"):
        pa.read_frames(tmp_path)


@pytest.mark.parametrize("name, shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("bad_value", ["", "broken", "NaN", "inf", "-inf", "0", "-1"])
def test_invalid_frame_duration_replaces_gate_report(tmp_path, capsys, name, shift, bad_value):
    path = tmp_path / name
    header = "frame,t_s,frame_ms\n"
    rows = [f"{i},{10 + i / 20 - shift:.2f},{50 if i < 14 else 16}\n" for i in range(1, 15)]
    outside_window = f"15,{12 - shift},NaN\n"
    path.write_text(header + "".join(rows) + outside_window, encoding="utf-8")
    if shift:
        (tmp_path / "run.json").write_text(json.dumps({
            "recording": {"windowStartRealtime_s": shift},
        }), encoding="utf-8")
    (tmp_path / "sysload.csv").write_text("t_game_s,cpu_other_pct\n11,0\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0", "--t-min", "10", "--t-max", "11", "--json", str(output)]
    assert pa.main(args) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow_clean"]) == (14, 13)
    assert not capsys.readouterr().err

    frame_prefix = f"7,{10.35 - shift:.2f}"
    rows[6] = f"{frame_prefix},{bad_value}\n"
    path.write_text(header + "".join(rows) + outside_window, encoding="utf-8")
    assert pa.main(args) == 2
    diagnostic = capsys.readouterr()
    assert not diagnostic.out
    error = f"{path}: CSV line 8: frame_ms={bad_value!r} must be a finite, positive duration"
    assert diagnostic.err == f"invalid_frame_ms: {error}\n"
    assert json.loads(output.read_text(encoding="utf-8")) == {
        "status": "invalid_frame_ms", "error": error, "path": str(path),
        "line": 8, "field": "frame_ms", "value": bad_value,
    }


@pytest.mark.parametrize("bound", ["--t-min=nan", "--t-max=nan", "--t-min=inf", "--t-max=-inf"])
def test_unusable_time_bound_is_an_invalid_window(tmp_path, bound):
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), bound, "--json", str(output)]) == 2
    raw = output.read_text(encoding="utf-8")
    assert json.loads(raw)["status"] == "invalid_time_window"
    assert "NaN" not in raw and "Infinity" not in raw


@pytest.mark.parametrize("threshold", ["inf", "-inf", "nan"])
@pytest.mark.parametrize("joined", [False, True])
def test_nonfinite_threshold_reports_argument(tmp_path, capsys, threshold, joined):
    output = tmp_path / "pacing.json"
    output.write_text('{"slow_clean":0}', encoding="utf-8")
    args = [f"--threshold-ms={threshold}"] if joined else ["--threshold-ms", threshold]

    assert pa.main([str(tmp_path), *args, "--json", str(output)]) == 2
    raw = output.read_text(encoding="utf-8")
    report = json.loads(raw)
    assert raw == json.dumps(report, indent=2, allow_nan=False)
    assert report["status"] == "invalid_threshold"
    assert "slow_clean" not in report
    assert f"--threshold-ms {threshold}" in report["error"]
    assert report["error"] in capsys.readouterr().err


@pytest.mark.parametrize("offset", ["nan", "inf", "-inf"])
@pytest.mark.parametrize("joined", [False, True])
def test_nonfinite_offset_reports_argument(tmp_path, capsys, offset, joined):
    _write(tmp_path, [(10.5, 55), (11.5, 60)], [(11.5, 2, 1), (12.5, 35, 1)])
    output = tmp_path / "pacing.json"
    output.write_text('{"slow_clean":1}', encoding="utf-8")
    args = [f"--offset-s={offset}"] if joined else ["--offset-s", offset]

    assert pa.main([str(tmp_path), *args, "--json", str(output)]) == 2
    raw = output.read_text(encoding="utf-8")
    report = json.loads(raw)
    assert raw == json.dumps(report, indent=2, allow_nan=False)
    assert set(report) == {"status", "error"}
    assert report["status"] == "invalid_offset"
    assert f"--offset-s {offset}" in report["error"]
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err.strip() == f"invalid_offset: {report['error']}"


@pytest.mark.parametrize("threshold", ["nan", "inf", "-inf", "-1", "101"])
@pytest.mark.parametrize("joined", [False, True])
def test_invalid_other_cpu_replaces_report_before_reading_input(tmp_path, capsys, threshold, joined):
    output = tmp_path / "pacing.json"
    output.write_text('{"slow_clean":13}', encoding="utf-8")
    args = [f"--other-cpu={threshold}"] if joined else ["--other-cpu", threshold]

    assert pa.main([str(tmp_path / "missing_run"), *args, "--json", str(output)]) == 2
    raw = output.read_text(encoding="utf-8")
    report = json.loads(raw)
    assert raw == json.dumps(report, indent=2, allow_nan=False)
    assert set(report) == {"status", "error"}
    assert report["status"] == "invalid_other_cpu"
    assert f"--other-cpu {float(threshold)!r}:" in report["error"]
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err.strip() == f"invalid_other_cpu: {report['error']}"


@pytest.mark.parametrize("threshold,contended", [(0, 3), (10, 2), (35, 2), (100, 1)])
@pytest.mark.parametrize("joined", [False, True])
def test_valid_other_cpu_threshold_is_inclusive(tmp_path, threshold, contended, joined):
    _write(tmp_path, [(10.5, 50), (11.5, 50), (12.5, 50)],
           [(11, 0, 1), (12, 35, 1), (13, 100, 1)])
    output = tmp_path / "pacing.json"
    args = [f"--other-cpu={threshold}"] if joined else ["--other-cpu", str(threshold)]

    assert pa.main([str(tmp_path), *args, "--json", str(output)]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert report["other_cpu_pct"] == threshold
    assert report["slow_contended"] == report["seconds_contended"] == contended
    assert report["slow_clean"] == 3 - contended
    assert report["slow_unsampled"] == 0


@pytest.mark.parametrize("offset, expected", [
    ("0.5", (1, 1, 0)),
    ("0", (2, 0, 0)),
    ("-2", (1, 0, 1)),
])
@pytest.mark.parametrize("joined", [False, True])
def test_finite_offset_matches_sysload(tmp_path, offset, expected, joined):
    _write(tmp_path, [(10.5, 55), (11.5, 60)], [(11.5, 2, 1), (12.5, 35, 1)])
    output = tmp_path / "pacing.json"
    args = [f"--offset-s={offset}"] if joined else ["--offset-s", offset]

    assert pa.main([str(tmp_path), *args, "--json", str(output)]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert report["offset_s"] == float(offset)
    assert report["slow"] == 2
    assert tuple(report[key] for key in ("slow_clean", "slow_contended", "slow_unsampled")) == expected


@pytest.mark.parametrize("metadata", [
    None, "{", "{}", '{"recording":[]}', '{"recording":{}}',
    *[f'{{"recording":{{"windowStartRealtime_s":{value}}}}}'
      for value in ('"bad"', "null", "true", "NaN", "1e999", "-1")],
])
def test_frames_csv_rejects_unusable_window_start(tmp_path, capsys, metadata):
    _write(tmp_path, [(1.0, 55.0)], [(1.0, 0.0, 1), (21.0, 35.0, 1)])
    (tmp_path / "frames.csv").write_text("frame,t_s,frame_ms\n1,1.0,55\n", encoding="utf-8")
    if metadata is not None:
        (tmp_path / "run.json").write_text(metadata, encoding="utf-8")
    report_path = tmp_path / "pacing.json"
    report_path.write_text('{"slow_clean":1}', encoding="utf-8")
    assert pa.main([str(tmp_path), "--offset-s", "0", "--t-min", "0", "--json", str(report_path)]) == 2
    report = json.loads(report_path.read_text(encoding="utf-8"))
    assert report["status"] == "invalid_frame_clock"
    assert "slow_clean" not in report
    assert "run.json" in report["error"]
    assert "recording.windowStartRealtime_s" in report["error"]
    assert report["error"] in capsys.readouterr().err


@pytest.mark.parametrize("metadata, field_path", [
    *[(f'{{"recording":{{"windowStartRealtime_s":{start},"windowStartRealtime_s":{end}}}}}',
       "recording.windowStartRealtime_s") for start, end in [(20, 30), (30, 20), (20, 20)]],
    *[(f'{{"recording":{{"windowStartRealtime_s":{start}}},"recording":{{"windowStartRealtime_s":{end}}}}}',
       "recording") for start, end in [(20, 30), (30, 20)]],
    (r'{"recording":{"windowStartRealtime_s":20,"windowStartRealtime_\u0073":30}}',
     "recording.windowStartRealtime_s"),
    (r'{"recording":{"windowStartRealtime_s":20},"recordin\u0067":{"windowStartRealtime_s":30}}',
     "recording"),
])
def test_frames_csv_rejects_repeated_clock_members(tmp_path, capsys, metadata, field_path):
    frames = tmp_path / "frames.csv"
    frames.write_text("frame,t_s,frame_ms\n1,0.5,50\n", encoding="utf-8")
    (tmp_path / "sysload.csv").write_text("t_game_s,cpu_other_pct\n21,2\n31,35\n", encoding="utf-8")
    run_json = tmp_path / "run.json"
    run_json.write_text('{"recording":{"windowStartRealtime_s":20}}', encoding="utf-8")
    report_path = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0", "--json", str(report_path)]
    assert pa.main(args) == 0
    assert json.loads(report_path.read_text(encoding="utf-8"))["slow_clean"] == 1
    capsys.readouterr()

    run_json.write_text(metadata, encoding="utf-8")
    assert pa.main(args) == 2
    error = f"{run_json}: duplicate field {field_path}"
    assert json.loads(report_path.read_text(encoding="utf-8")) == {
        "status": "invalid_frame_clock", "error": error,
    }
    assert f"invalid_frame_clock: {error}" in capsys.readouterr().err


def test_frames_csv_clock_validation_is_scoped_to_the_clock_path(tmp_path):
    (tmp_path / "run.json").write_text(
        r'{"recording":{"windowStartRealtime_\u0073":20,"notes":1,"notes":2},'
        r'"windowStartRealtime_s":1,"windowStartRealtime_s":2,'
        r'"extra":{"recording":1,"recording":2}}',
        encoding="utf-8",
    )
    assert pa.window_start_s(tmp_path) == 20


def test_missing_other_cpu_is_explicit_in_pacing_report(tmp_path, capsys):
    (tmp_path / "frametimes.csv").write_text(
        "t_s,frame_ms\n" + "".join(f"{t},50\n" for t in (10.2, 11.2, 12.2, 13.2, 14.2, 15.2, 16.2, 20.2)),
        encoding="utf-8",
    )
    sysload = tmp_path / "sysload.csv"
    sysload.write_text(
        "t_game_s,cpu_other_pct,cpu_game_pct,game_fg,gpu_pstate\n"
        "10.5,0,20,1,P0\n"
        "11.5,,20,1,P0\n"
        "12.5,bad,20,1,P0\n"
        "13.5,NaN,20,1,P0\n"
        "14.5,Inf,20,1,P0\n"
        "15.5,35,20,1,P0\n"
        "16.5,,20,1,P8\n",
        encoding="utf-8",
    )

    assert [sample.cpu_other for sample in pa.read_sysload(sysload, 0)] == [
        0.0, None, None, None, None, 35.0, None,
    ]
    report_path = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--offset-s", "0", "--json", str(report_path)]) == 0
    report = json.loads(report_path.read_text(encoding="utf-8"))
    assert report["slow"] == 8
    assert report["slow_clean"] == 1
    assert report["slow_contended"] == 2
    assert report["slow_unsampled"] == 5
    assert report["slow"] == report["slow_clean"] + report["slow_contended"] + report["slow_unsampled"]
    assert report["clean_slow"] == [[10.2, 50.0, 0.0]]
    assert report["reasons"] == {"other_cpu>=10%": 1, "gpu_P8": 1}
    assert report["unsampled_reasons"] == {"cpu_other_unavailable": 4, "no_covering_sample": 1}
    assert "unsampled reasons: cpu_other_unavailable=4, no_covering_sample=1" in capsys.readouterr().out


@pytest.mark.parametrize("name,shift", [("frametimes.csv", 0), ("frames.csv", 10)])
@pytest.mark.parametrize("fg,cpu,pstate,strict,counts,contention,unavailable", [
    ("1", "0", "P0", True, (13, 0, 0), {}, {}),
    ("1", "10", "P0", True, (0, 13, 0), {"other_cpu>=10%": 13}, {}),
    ("1", "-1", "P0", True, (0, 0, 13), {}, {"cpu_other_unavailable": 13}),
    ("1", "-1", "P8", True, (0, 13, 0), {"gpu_P8": 13}, {}),
    ("0", "-1", "P0", True, (0, 13, 0), {"not_foreground": 13}, {}),
    ("0", "0", "P0", True, (0, 13, 0), {"not_foreground": 13}, {}),
    ("", "0", "P0", True, (0, 0, 13), {}, {"game_fg_unavailable": 13}),
    (None, "0", "P0", True, (0, 0, 13), {}, {"game_fg_unavailable": 13}),
    ("unknown", "0", "P0", True, (0, 0, 13), {}, {"game_fg_unavailable": 13}),
    (None, "35", "P0", True, (0, 13, 0), {"other_cpu>=10%": 13}, {}),
    (None, "0", "P8", True, (0, 13, 0), {"gpu_P8": 13}, {}),
    (None, "0", "P0", False, (13, 0, 0), {}, {}),
    ("0", "", "P0", True, (0, 13, 0), {"not_foreground": 13}, {}),
    ("", "", "P0", True, (0, 0, 13), {}, {"cpu_other_unavailable": 13, "game_fg_unavailable": 13}),
    ("1", "0", "", False, (13, 0, 0), {}, {}),
    ("1", "0", "N/A", False, (13, 0, 0), {}, {}),
    ("1", "0", "[Not Supported]", False, (13, 0, 0), {}, {}),
    ("1", "0", "P3-invalid", False, (13, 0, 0), {}, {}),
    ("1", "", "N/A", False, (0, 0, 13), {}, {"cpu_other_unavailable": 13}),
    ("1", "35", "N/A", False, (0, 13, 0), {"other_cpu>=10%": 13}, {}),
    ("1", "0", "P2", False, (13, 0, 0), {}, {}),
    ("1", "0", "P3", False, (0, 13, 0), {"gpu_P3": 13}, {}),
    ("1", "0", "P12", False, (0, 13, 0), {"gpu_P12": 13}, {}),
    ("0", "0", "N/A", False, (13, 0, 0), {}, {}),
    ("0", "0", "N/A", True, (0, 13, 0), {"not_foreground": 13}, {}),
])
def test_cli_attributes_sysload_signals(tmp_path, capsys, name, shift, fg, cpu, pstate, strict,
                                       counts, contention, unavailable):
    frames = [(10 + i / 20, 50) for i in range(1, 14)] + [(10.72, 40)]
    (tmp_path / name).write_text(
        "t_s,frame_ms\n" + "".join(f"{t - shift:.2f},{ms}\n" for t, ms in frames), encoding="utf-8",
    )
    if name == "frames.csv":
        (tmp_path / "run.json").write_text(
            json.dumps({"recording": {"windowStartRealtime_s": shift}}), encoding="utf-8",
        )
    header = "t_game_s,cpu_other_pct,gpu_pstate"
    row = f"11,{cpu},{pstate}"
    if fg is not None:
        header += ",game_fg"
        row += f",{fg}"
    (tmp_path / "sysload.csv").write_text(f"{header}\n{row}\n", encoding="utf-8")
    output = tmp_path / "pacing.json"
    args = [str(tmp_path), "--offset-s", "0.25", "--t-max", "10.75", "--json", str(output)]
    if strict:
        args.append("--require-foreground")

    assert pa.main(args) == 0
    report = json.loads(output.read_text(encoding="utf-8"))
    assert (report["frames"], report["slow"]) == (14, 13)
    assert tuple(report[k] for k in ("slow_clean", "slow_contended", "slow_unsampled")) == counts
    assert (report["seconds_sampled"], report["seconds_contended"]) == (1, int(bool(contention)))
    assert report["reasons"] == contention
    assert report["unsampled_reasons"] == unavailable
    stdout = capsys.readouterr().out
    if unavailable:
        assert "unsampled reasons: " + ", ".join(f"{key}={value}" for key, value in unavailable.items()) in stdout


@pytest.mark.parametrize("states", [("", "0"), ("0", "unknown")])
def test_cli_rejects_duplicate_with_unknown_and_explicit_background(tmp_path, capsys, states):
    _write(tmp_path, [(10.5, 50)], [(11, 0, state) for state in states])
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--require-foreground", "--json", str(output)]) == 2
    report = json.loads(output.read_text(encoding="utf-8"))
    assert report["status"] == "conflicting_sysload_samples"
    assert report["lines"] == [2, 3]
    assert report["error"] in capsys.readouterr().err
