"""Testy parsera pomiaru PC (ADR 0266). Uruchomienie: uv run --with pytest pytest tools/pcperf/tests -q"""
from __future__ import annotations

import csv
import hashlib
import json
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pc_metrics as pm  # noqa: E402

BUDGET = Path(__file__).resolve().parents[1] / "budgets" / "pc-budgets.json"
MACHINES = Path(__file__).resolve().parents[1] / "budgets" / "pc-machines.json"


# ---------------------------------------------------------------- dane syntetyczne


def make_run(tmp: Path, frame_ms: list[float], *, fps_dt: float | None = None, width=1920, height=1080, tier="High",
             target_fps=60, warmup=5.0, editor=False, focus_lost=0, end="duration", draws=1500, tris=2_000_000,
             gc_step_at: list[int] | None = None, loads=None, memory=True, process=True, private_peak=4000.0,
             vram_peak=3000.0, gpu="Synthetic GPU", cpu="Synthetic CPU", dropped=0, vsync=0,
             fullscreen="FullScreenWindow", gpu_vendor="X", seconds=None,
             scene_indices: list[int] | None = None) -> Path:
    d = tmp / "run"
    d.mkdir(parents=True, exist_ok=True)
    lines = [",".join(pm.FRAMES_HEADER)]
    t = 0.0
    gc = 10
    for i, ms in enumerate(frame_ms):
        if gc_step_at and i in gc_step_at:
            gc += 1
        scene = scene_indices[i] if scene_indices is not None else 1
        lines.append(f"{i + 100},{t:.4f},{ms:.3f},{ms * 0.6:.3f},{ms * 0.8:.3f},{draws},{draws // 2},{draws // 10},{tris},{gc},{scene}")
        t += (fps_dt if fps_dt is not None else ms / 1000.0)
    if seconds is None:
        seconds = float(lines[-1].split(",")[1])
    (d / "frames.csv").write_text("\n".join(lines) + "\n", encoding="utf-8")
    if memory:
        mem = [",".join(pm.MEMORY_HEADER)]
        for k in range(40):
            mem.append(f"{k * 0.5:.3f},{1000 + k:.1f},{1500 + 2 * k:.1f},50.0,64.0,-1.0,{gc}")
        (d / "memory.csv").write_text("\n".join(mem) + "\n", encoding="utf-8")
    if process:
        pr = [",".join(pm.PROCESS_HEADER)]
        pr.append(f"0.0,1000.0,1200.0,500.0,10.0,,")
        pr.append(f"2.0,3000.0,{private_peak},{vram_peak},12.0,61,95")
        pr.append(f"4.0,2900.0,{private_peak - 100},{vram_peak - 10},12.0,62,96")
        (d / "process.csv").write_text("\n".join(pr) + "\n", encoding="utf-8")
    run = {
        "format": pm.RUN_FORMAT, "label": "test", "endReason": end, "isEditor": editor, "platform": "WindowsPlayer",
        "unityVersion": "6000.3.28f1", "appVersion": "0.1.0", "development": False, "buildLabel": "0.1.0 (abc)",
        "commandLine": "Kamion.exe -metrics x",
        "system": {"os": "Windows 11", "cpu": cpu, "gpu": gpu, "gpuVendor": gpu_vendor, "graphicsApi": "Direct3D 12",
                   "deviceModel": "PC", "cpuCores": 12, "cpuFrequencyMHz": 3600, "systemMemoryMb": 32768, "gpuMemoryMb": 12000},
        "display": {"width": width, "height": height, "vSyncCount": vsync, "targetFrameRate": target_fps, "qualityLevel": 2,
                    "refreshRateHz": 144.0, "fullScreenMode": fullscreen, "qualityName": tier},
        "options": {"seconds": seconds, "warmupSeconds": warmup, "start": "region", "vsyncOverride": -1, "maxFps": 1000},
        "recording": {"windowStartRealtime_s": 12.0, "drivingReadyRealtime_s": -1.0, "frames": len(frame_ms),
                      "droppedFrames": dropped, "focusLost": focus_lost, "gcAtStart": 10, "gcAtEnd": gc, "memorySamples": 40,
                      "countersAvailable": True},
        "loads": loads if loads is not None else [
            {"scene": "Region_knyszyn", "loadStart_s": 3.0, "firstFrameEnd_s": 11.5, "seconds": 8.5, "startSource": "frame"}],
        "inGame": {"samples": 0, "over33Ms": 0, "over50Ms": 0, "over100Ms": 0, "meanFps": 0, "p50Ms": 0, "p95Ms": 0, "p99Ms": 0, "maxMs": 0},
    }
    (d / "run.json").write_text(json.dumps(run), encoding="utf-8")
    (d / pm.PROCESS_META_NAME).write_text('{"playerExitCode": 0}', encoding="utf-8")
    return d


def steady(n: int, ms: float) -> list[float]:
    return [ms] * n


# ---------------------------------------------------------------- percentyle (te same przypadki co PcMetricsMathTests)


def test_nearest_rank_one_to_hundred():
    a = [float(i) for i in range(1, 101)]
    assert pm.nearest_rank(a, 0.50) == 50
    assert pm.nearest_rank(a, 0.95) == 95
    assert pm.nearest_rank(a, 0.99) == 99
    assert pm.nearest_rank(a, 1.0) == 100
    assert pm.nearest_rank(a, 0.0) == 1


def test_nearest_rank_small_and_empty():
    assert pm.nearest_rank([10.0, 20.0, 30.0], 0.50) == 20
    assert pm.nearest_rank([10.0, 20.0, 30.0], 0.95) == 30
    assert pm.nearest_rank([10.0], 0.99) == 10
    assert pm.nearest_rank([], 0.5) is None


def test_nearest_rank_integer_product_not_rounded_up():
    a = [float(i) for i in range(1, 21)]
    assert pm.nearest_rank(a, 0.95) == 19


def test_summarize_unsorted():
    s = pm.summarize([5.0, 1.0, 3.0, 2.0, 4.0])
    assert s["p50"] == 3 and s["max"] == 5 and s["samples"] == 5 and s["mean"] == 3


def test_slope_per_minute():
    ts = [0.0, 30.0, 60.0, 90.0]
    assert pm.slope_per_minute(ts, [100.0, 110.0, 120.0, 130.0]) == pytest.approx(20.0)
    assert pm.slope_per_minute([0.0, 1.0], [1.0, 2.0]) is None


# ---------------------------------------------------------------- analiza i budżet


def test_pass_recommended_class(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0))
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "PASS", rep["checks"]
    assert rep["gate_eligible"] is False          # brak maszyny referencyjnej w budżecie
    assert rep["reference_machine"] is False
    m = rep["metrics"]
    assert m["frame_ms"]["p99"] == pytest.approx(15.0)
    assert m["region_load_s"]["max"] == pytest.approx(8.5)
    assert m["process"]["private_mb"]["peak"] == pytest.approx(4000.0)
    assert m["unity_memory"]["reserved_mb_per_min"] == pytest.approx(240.0)   # 2 MB / 0,5 s
    assert all(c["value_status"] == "WORKING_VALUE" for c in rep["checks"])
    assert pm.exit_code(rep) == 0


def test_p50_at_fps_cap_is_not_fail(tmp_path):
    # Klasa min: 1080p, Low, limit 30 FPS; player trzyma klatkę 33,334 ms (okres 33,333) — budżet p50 33,3 nie może dać FAIL.
    d = make_run(tmp_path, steady(3000, 33.334), tier="Low", target_fps=30, private_peak=3000.0, vram_peak=1500.0)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "min")
    p50 = next(c for c in rep["checks"] if c["metric"] == "frame_ms.p50")
    assert p50["status"] == "PASS", rep["checks"]
    assert p50["max"] == pytest.approx(33.3) and p50["max_effective"] == pytest.approx(33.667)
    assert rep["verdict"] == "PASS", rep["checks"]
    # Za tolerancją (1 %) nadal FAIL; próg p95 (36 ms, daleko od okresu) bez tolerancji.
    d2 = make_run(tmp_path / "b", steady(3000, 33.8), tier="Low", target_fps=30, private_peak=3000.0, vram_peak=1500.0)
    rep2 = pm.evaluate(pm.load_run(d2), pm.load_budget(BUDGET), "min")
    assert next(c for c in rep2["checks"] if c["metric"] == "frame_ms.p50")["status"] == "FAIL"
    assert "max_effective" not in next(c for c in rep2["checks"] if c["metric"] == "frame_ms.p95")


def test_cap_tolerance_only_for_frame_time_at_period():
    disp = {"targetFrameRate": 60}
    assert pm.effective_limit({"metric": "frame_ms.p50"}, 16.7, disp) == pytest.approx(16.833)
    assert pm.effective_limit({"metric": "frame_ms.p95"}, 18.5, disp) == 18.5
    assert pm.effective_limit({"metric": "draw_calls.p95"}, 16.7, disp) == 16.7
    assert pm.effective_limit({"metric": "frame_ms.p50"}, 16.7, {"targetFrameRate": -1}) == 16.7
    assert pm.effective_limit({"metric": "frame_ms.p50"}, 16.7, {"targetFrameRate": 1000}) == 16.7
    assert pm.effective_limit({"metric": "frame_ms.p50"}, 16.7, None) == 16.7


def test_warmup_frames_excluded(tmp_path):
    # 5 s rozgrzewki po 100 ms (50 klatek), potem 15 ms — nie mogą wpłynąć na p99 ani na liczbę > 100 ms.
    frames = steady(50, 100.5) + steady(6000, 15.0)
    d = make_run(tmp_path, frames)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["metrics"]["frames_window"] == 6000
    assert rep["metrics"]["frames_over"]["100"]["count"] == 0
    assert rep["verdict"] == "PASS"


def test_spikes_fail_and_counts(tmp_path):
    frames = steady(6000, 15.0)
    for i in range(1000, 1100):      # 100 klatek po 40 ms = 1,6 % > 33,3 ms -> FAIL (limit 0,5 %)
        frames[i] = 40.0
    frames[3000] = 120.0             # 1 przycięcie > 100 ms -> FAIL (limit 0)
    d = make_run(tmp_path, frames)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    st = {c["metric"]: c for c in rep["checks"]}
    assert st["frames_over_pct>33.3ms"]["status"] == "FAIL"
    assert st["frames_over_count>100ms"]["value"] == 1
    assert st["frames_over_count>100ms"]["status"] == "FAIL"
    assert rep["verdict"] == "FAIL"
    assert pm.exit_code(rep) == 1


def test_memory_and_load_over_budget(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), private_peak=9000.0,
                 loads=[{"scene": "A", "seconds": 25.0, "startSource": "marked"}, {"scene": "B", "seconds": -1}])
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    st = {c["metric"]: c["status"] for c in rep["checks"]}
    assert st["process.private_mb.peak"] == "FAIL"
    assert st["region_load_s.max"] == "FAIL"
    assert rep["metrics"]["region_load_s"]["loads"] == [{"scene": "A", "seconds": 25.0, "start": "marked"}]


@pytest.mark.parametrize("seconds,end,code,verdict", [
    (8.5, 11.5, 0, "PASS"),
    (25.0, 28.0, 1, "FAIL"),
    (8.5, 28.0, 2, None),
])
def test_load_seconds_match_timestamp_difference(tmp_path, capsys, seconds, end, code, verdict):
    load = {"scene": "Region_knyszyn", "seconds": seconds, "loadStart_s": 3.0, "firstFrameEnd_s": end}
    d = make_run(tmp_path, steady(1000, 15.0), loads=[load], **DEV_GPU, **REC_EMU)

    assert pm.main([str(d), "--class", "zalecany"]) == code
    path = d / "pc-report.json"
    if verdict is None:
        assert not path.exists()
        error = capsys.readouterr().err
        assert "run.json: loads[0] (scena 'Region_knyszyn')" in error
        assert "seconds=8.5 s, firstFrameEnd_s - loadStart_s=25.0 s" in error
    else:
        rep = json.loads(path.read_text(encoding="utf-8"))
        assert rep["verdict"] == verdict
        assert rep["gate_eligible"] is (verdict == "PASS")
        assert rep["metrics"]["region_load_s"]["max"] == seconds


def test_load_time_multiple_entries_legacy_pending_and_rounding(tmp_path, capsys):
    loads = [
        {"scene": "Legacy", "seconds": 6.0},
        {"scene": "PartialLegacy", "loadStart_s": 1.0, "seconds": 2.0},
        {"scene": "Pending", "loadStart_s": 1.0, "firstFrameEnd_s": -1, "seconds": -1},
        {"scene": "Zero", "loadStart_s": 0.3, "firstFrameEnd_s": 0.3, "seconds": 0},
        {"scene": "Rounded", "loadStart_s": 0.1, "firstFrameEnd_s": 0.3, "seconds": 0.2},
    ]
    d = make_run(tmp_path, steady(1000, 15.0), loads=loads)
    run = pm.load_run(d)
    metrics = pm.analyze(run)["region_load_s"]
    assert metrics["max"] == 6.0
    assert [entry["seconds"] for entry in metrics["loads"]] == [6.0, 2.0, 0.0, 0.2]

    # The discrepancy is smaller than the precision used for CSV frame timestamps.
    loads[-1]["seconds"] = 0.20001
    run_path = d / "run.json"
    run_path.write_text(json.dumps({**run.run, "loads": loads}), encoding="utf-8")
    assert pm.main([str(d), "--class", "zalecany"]) == 2
    error = capsys.readouterr().err
    assert "run.json: loads[4] (scena 'Rounded')" in error
    assert "seconds=0.20001 s, firstFrameEnd_s - loadStart_s=0.19999999999999998 s" in error


@pytest.mark.parametrize("overrides", [
    {"seconds": -1},
    {"seconds": -2},
    {"seconds": float("nan")},
    {"seconds": float("inf")},
    {"seconds": True},
    {"seconds": "8.5"},
    {"seconds": None},
    {"loadStart_s": 12},
    {"loadStart_s": float("inf")},
    {"firstFrameEnd_s": -1},
    {"firstFrameEnd_s": None},
])
def test_load_time_invalid_completed_entry(tmp_path, capsys, overrides):
    load = {"seconds": 8.5, "loadStart_s": 3.0, "firstFrameEnd_s": 11.5, **overrides}
    d = make_run(tmp_path, steady(2, 15.0), loads=[load])
    assert pm.main([str(d)]) == 2
    assert "run.json: loads[0]" in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


def test_gc_collections_counted_in_window_only(tmp_path):
    frames = steady(6000, 15.0)
    d = make_run(tmp_path, frames, gc_step_at=[10, 1000, 2000, 3000])   # 10 = w rozgrzewce
    assert pm.main([str(d), "--class", "zalecany"]) == 1
    rep = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert rep["verdict"] == "FAIL"
    assert rep["metrics"]["gc"]["collections_in_window"] == 3
    st = {c["metric"]: c["status"] for c in rep["checks"]}
    assert st["gc.collections_in_window"] == "FAIL"


@pytest.mark.parametrize("line,value,reason", [
    (2, "-1", "musi być skończoną"),
    (2, "10.5", "musi być skończoną"),
    (2, "10.0000000000000001", "musi być skończoną"),
    (2, "NaN", "musi być skończoną"),
    (2, "Inf", "musi być skończoną"),
    (2, "-Inf", "musi być skończoną"),
    (2, "", "nie jest liczbą"),
    (20, "10", "cofnął się"),  # Rozgrzewka.
    (1502, "10", "cofnął się"),  # Środek śladu, końcowa wartość zachowana.
    (6001, "10", "cofnął się"),
])
def test_gc_invalid_counter_rejected_in_any_frame(tmp_path, capsys, line, value, reason):
    d = make_run(tmp_path, steady(6000, 15.0), gc_step_at=[10, 1000, 2000, 3000])
    path = d / "frames.csv"
    lines = path.read_text(encoding="utf-8").splitlines()
    fields = lines[line - 1].split(",")
    fields[pm.FRAMES_HEADER.index("gc_count")] = value
    lines[line - 1] = ",".join(fields)
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == pm.EXIT_INVALID
    assert f"frames.csv: wiersz {line}: gc_count {reason}" in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


def test_missing_process_csv_is_incomplete_not_fail(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), process=False)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "INCOMPLETE"
    assert pm.exit_code(rep) == 0
    st = {c["metric"]: c["status"] for c in rep["checks"]}
    assert st["process.private_mb.peak"] == "NO_DATA"


def test_counters_unavailable_are_no_data(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), draws=-1, tris=-1)
    p = d / "frames.csv"
    lines = p.read_text(encoding="utf-8").splitlines()
    for i, line in enumerate(lines[1:], start=1):
        fields = line.split(",")
        fields[3:5] = ["0.000", "0.000"]
        lines[i] = ",".join(fields)
    p.write_text("\n".join(lines) + "\n", encoding="utf-8")
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "INCOMPLETE"
    assert pm.exit_code(rep) == 0
    assert not rep["invalid_reasons"]
    assert rep["metrics"]["frame_ms"]["p99"] == 15.0
    for metric in ("cpu_main_ms", "gpu_ms", "draw_calls", "tris"):
        assert rep["metrics"][metric] is None
    st = {c["metric"]: c["status"] for c in rep["checks"]}
    assert st["draw_calls.p95"] == "NO_DATA" and st["tris.p95"] == "NO_DATA"


@pytest.mark.parametrize("column,value", [
    ("frame_ms", "NaN"), ("frame_ms", "+Inf"), ("frame_ms", "-Inf"),
    ("frame_ms", "0"), ("frame_ms", "-1"), ("frame_ms", ""),
    ("t_s", "NaN"), ("t_s", "Inf"), ("t_s", "-1"), ("t_s", "0.0100"),
])
def test_invalid_frame_timing_rejected_before_warmup(tmp_path, capsys, column, value):
    d = make_run(tmp_path, steady(1000, 15.0))
    p = d / "frames.csv"
    lines = p.read_text(encoding="utf-8").splitlines()
    fields = lines[3].split(",")  # t_s = 0.0300, poprzedni = 0.0150
    fields[pm.FRAMES_HEADER.index(column)] = value
    lines[3] = ",".join(fields)
    p.write_text("\n".join(lines) + "\n", encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == pm.EXIT_INVALID
    assert f"frames.csv: wiersz 4: {column}" in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


def test_equal_frame_timestamps_allowed_after_rounding(tmp_path):
    d = make_run(tmp_path, steady(2, 15.0), fps_dt=0.00004)
    run = pm.load_run(d)
    assert [frame["t_s"] for frame in run.frames] == [0.0, 0.0]


@pytest.mark.parametrize("kw,needle", [
    ({"editor": True}, "edytorze"),
    ({"focus_lost": 1}, "fokus"),
    ({"end": "quit"}, "endReason"),
    ({"dropped": 5}, "bufor"),
])
def test_invalid_runs(tmp_path, kw, needle):
    d = make_run(tmp_path, steady(6000, 15.0), **kw)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "INVALID"
    assert any(needle in r for r in rep["invalid_reasons"])
    assert pm.exit_code(rep) == 2


def test_too_few_frames_invalid(tmp_path):
    d = make_run(tmp_path, steady(400, 15.0), warmup=0.0)
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "INVALID"


def make_coverage_run(path: Path, case: str) -> Path:
    # 300 próbek rozgrzewki i 600 w oknie we wszystkich trzech plikach.
    before_warmup = [i / 60 for i in range(300)]
    if case == "full":
        times = [5 + i * 85 / 599 for i in range(600)]
    else:
        times = [5 + i / 60 for i in range(600)]
        if case == "gapped":
            times[300:] = [90 - (599 - i) / 60 for i in range(300, 600)]
    times = before_warmup + times
    ms = [16.667] + [(t - prev) * 1000 for prev, t in zip(times, times[1:])]
    if case == "gapped":
        ms[600] = 16.667  # za luką jest zwykła klatka, bez zapisu długiej klatki
    d = make_run(path, ms, seconds=90)
    p = d / "frames.csv"
    header, *rows = p.read_text(encoding="utf-8").splitlines()
    fields = [row.split(",") for row in rows]
    for row, t in zip(fields, times, strict=True):
        row[1] = f"{t:.4f}"
    p.write_text("\n".join([header, *(",".join(row) for row in fields)]) + "\n", encoding="utf-8")
    return d


@pytest.mark.parametrize("case,verdict,code,reason", [
    ("full", "FAIL", 1, None),  # pełny zapis wolnych klatek przekracza budżet
    ("truncated", "INVALID", 2, "za krótki zapis"),
    ("gapped", "INVALID", 2, "luka czasowa"),
])
def test_coverage_equal_sample_counts(tmp_path, case, verdict, code, reason):
    d = make_coverage_run(tmp_path, case)
    assert pm.main([str(d), "--class", "zalecany"]) == code
    rep = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert rep["metrics"]["frames_window"] == 600
    assert rep["verdict"] == verdict
    if reason:
        assert any(reason in item for item in rep["invalid_reasons"])
    else:
        assert not rep["invalid_reasons"]


def test_coverage_missing_row_detected_even_in_short_gap(tmp_path):
    d = make_run(tmp_path, steady(610, 16.667), warmup=0)
    p = d / "frames.csv"
    rows = p.read_text(encoding="utf-8").splitlines()
    del rows[300]
    p.write_text("\n".join(rows) + "\n", encoding="utf-8")
    rep = pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == "INVALID"
    assert any("nieciągłe numery klatek" in reason for reason in rep["invalid_reasons"])


@pytest.mark.parametrize("accounted,verdict", [(True, "FAIL"), (False, "INVALID")])
def test_coverage_long_frame_vs_missing_samples(tmp_path, accounted, verdict):
    run = pm.load_run(make_coverage_run(tmp_path, "gapped"))
    if accounted:
        run.frames[600]["frame_ms"] = (run.frames[600]["t_s"] - run.frames[599]["t_s"]) * 1000
    rep = pm.evaluate(run, pm.load_budget(BUDGET), "zalecany")
    assert rep["verdict"] == verdict


@pytest.mark.parametrize("focus_lost,delayed,verdict,code", [
    (0, False, "FAIL", 1),
    (1, False, "INVALID", 2),
    (1, True, "INVALID", 2),
    (0, True, "INVALID", 2),
])
def test_coverage_hitch_crossing_window_end(tmp_path, focus_lost, delayed, verdict, code):
    # WindowsPlayer DOM 20261118-103258, frames 1973–1975. Replay the two
    # intervals at the end of a synthetic window, varying focus independently.
    tail = [33.333, 3721.954] if delayed else [3721.954]
    d = make_run(tmp_path, steady(601, 15) + tail, warmup=0,
                 seconds=12.75 if delayed else 10, focus_lost=focus_lost)
    path = d / "frames.csv"
    with path.open(encoding="utf-8") as f:
        rows = list(csv.reader(f))
    for row, elapsed in zip(rows[-len(tail):], ["12.7465", "12.7513"]):
        row[1] = elapsed
    with path.open("w", encoding="utf-8", newline="") as f:
        csv.writer(f).writerows(rows)
    meta = d / "run.json"
    data = json.loads(meta.read_text(encoding="utf-8"))
    data["recording"]["windowElapsed_s"] = float(rows[-1][1])
    data["inGame"].update(samples=len(rows) - 1, maxMs=tail[-1], p50Ms=15, p95Ms=15,
                          p99Ms=15, over33Ms=1, over50Ms=1, over100Ms=1,
                          meanFps=1000 * (len(rows) - 1) / (601 * 15 + sum(tail)))
    meta.write_text(json.dumps(data), encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["metrics"]["frames_window"] == data["recording"]["frames"]
    assert report["metrics"]["frame_ms"]["max"] == tail[-1]
    reasons = report["invalid_reasons"]
    assert any("straciło fokus" in reason for reason in reasons) == bool(focus_lost)
    assert any("luka czasowa" in reason for reason in reasons) == delayed


@pytest.mark.parametrize("recorded_load,expected_valid", [(True, True), (False, False)])
def test_coverage_scene_change_only_excuses_recorded_skip(tmp_path, recorded_load, expected_valid):
    run = pm.load_run(make_coverage_run(tmp_path, "gapped"))
    for frame in run.frames[600:]:
        frame["scene"] += 1
        frame["frame"] += 1
    if recorded_load:
        load = run.run["loads"][0]
        load["firstFrameEnd_s"] = run.run["recording"]["windowStartRealtime_s"] + run.frames[600]["t_s"]
        load["seconds"] = load["firstFrameEnd_s"] - load["loadStart_s"]
    rep = pm.evaluate(run, pm.load_budget(BUDGET), "zalecany")
    assert (not rep["invalid_reasons"]) is expected_valid


def test_coverage_missing_start_and_rounded_end(tmp_path):
    run = pm.load_run(make_coverage_run(tmp_path, "full"))
    run.run["options"]["seconds"] = 90.00004
    assert not pm.coverage_reasons(run, 5)
    del run.frames[:320]
    assert any("luka czasowa" in item for item in pm.coverage_reasons(run, 5))


@pytest.mark.parametrize("duration", [None, "90", float("nan"), 5])
def test_coverage_requires_declared_duration(tmp_path, duration):
    run = pm.load_run(make_coverage_run(tmp_path, "full"))
    run.run["options"]["seconds"] = duration
    assert any("options.seconds" in reason for reason in pm.coverage_reasons(run, 5))


def test_context_mismatch_invalid_unless_allowed(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), width=2560, height=1440, tier="Ultra")
    budget = pm.load_budget(BUDGET)
    rep = pm.evaluate(pm.load_run(d), budget, "zalecany")
    assert rep["verdict"] == "INVALID"
    assert len(rep["class"]["context_mismatch"]) == 2
    rep2 = pm.evaluate(pm.load_run(d), budget, "zalecany", allow_mismatch=True)
    assert rep2["verdict"] == "PASS"
    rep3 = pm.evaluate(pm.load_run(d), budget, "wysoki")
    assert rep3["class"]["context_mismatch"] == []


def test_reference_machine_makes_gate_eligible(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), gpu="Ref GPU", cpu="Ref CPU")
    budget = pm.load_budget(BUDGET)
    budget["referenceMachines"] = [{"gpu": "Ref GPU", "cpu": "Ref CPU", "class": "zalecany"}]
    rep = pm.evaluate(pm.load_run(d), budget, "zalecany")
    assert rep["reference_machine"] is True and rep["gate_eligible"] is True


def test_unknown_frames_column_rejected(tmp_path):
    d = make_run(tmp_path, steady(10, 15.0))
    p = d / "frames.csv"
    p.write_text(p.read_text().replace("scene", "scene_x", 1))
    with pytest.raises(pm.FormatError):
        pm.load_run(d)


def test_wrong_run_format_rejected(tmp_path):
    d = make_run(tmp_path, steady(10, 15.0))
    j = json.loads((d / "run.json").read_text())
    j["format"] = "something/else"
    (d / "run.json").write_text(json.dumps(j))
    with pytest.raises(pm.FormatError):
        pm.load_run(d)


def test_unknown_class_raises(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0))
    with pytest.raises(KeyError):
        pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), "ultra-max")


def test_no_budget_reports_numbers_only(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0))
    rep = pm.evaluate(pm.load_run(d), None, None)
    assert rep["verdict"] == "NO_BUDGET" and rep["checks"] == []
    assert pm.exit_code(rep) == 0


def test_cli_writes_reports_and_exit_codes(tmp_path, capsys):
    d = make_run(tmp_path, steady(6000, 15.0))
    assert pm.main([str(d), "--class", "zalecany"]) == 0
    rep = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert rep["verdict"] == "PASS"
    assert rep["inputs_sha256"] == {
        name: hashlib.sha256((d / name).read_bytes()).hexdigest() if (d / name).exists() else None
        for name in ("run.json", "frames.csv", "memory.csv", "process.csv", "pc-metrics-meta.json", "Player.log")
    }
    md = (d / "pc-report.md").read_text(encoding="utf-8")
    assert "WORKING_VALUE" in md and "Werdykt budżetu: PASS" in md and "informacyjny" in md
    assert "_ms_window" not in json.dumps(rep)
    assert pm.main([str(tmp_path / "nope"), "--class", "zalecany"]) == 2


@pytest.mark.parametrize(("filename", "row_count", "delta", "line", "width"), [
    ("process.csv", 2, 1, 6, 7),
    ("process.csv", 1, -1, 3, 7),
    ("frames.csv", 1, 1, 3, 11),
    ("memory.csv", 1, 1, 3, 7),
])
def test_cli_rejects_csv_width_and_replaces_previous_pass(
    tmp_path, capsys, filename, row_count, delta, line, width,
):
    run = make_run(tmp_path, steady(1000, 16.667), tris=750_000,
                   gpu="NVIDIA GeForce RTX 5070", gpu_vendor="NVIDIA")
    (run / pm.PROCESS_META_NAME).write_text(
        '{"playerExitCode": 0, "processSamples": 3}', encoding="utf-8"
    )
    args = [str(run), "--class", "zalecany"]
    path = run / filename
    records = path.read_text(encoding="utf-8").splitlines()
    if row_count == 2:
        # A quoted numeric field can span physical lines without adding a sample.
        records[1] = '"0.0\n",' + records[1].split(",", 1)[1]
        records.insert(2, "")
    records.insert(1, "")
    path.write_text("\n".join(records) + "\n", encoding="utf-8-sig")
    assert pm.main(args) == 0
    report_path = run / "pc-report.json"
    before = json.loads(report_path.read_text(encoding="utf-8"))
    assert before["verdict"] == "PASS"
    assert before["gate_eligible"] is True
    capsys.readouterr()

    start = 4 if row_count == 2 else 2
    for index in range(start, start + row_count):
        if delta > 0:
            fields = records[index].split(",")
            fields.insert(3, '"1000.0,\n123"')
            records[index] = ",".join(fields)
        else:
            records[index] = records[index].rsplit(",", 1)[0]
    path.write_text("\n".join(records) + "\n", encoding="utf-8-sig")

    assert pm.main(args) == pm.EXIT_INVALID
    diagnostic = f"{filename}: wiersz {line}: oczekiwano {width} pól, otrzymano {width + delta}"
    output = capsys.readouterr()
    assert diagnostic in output.err
    assert output.out == ""
    after = json.loads(report_path.read_text(encoding="utf-8"))
    assert after["verdict"] == "INVALID"
    assert after["gate_eligible"] is False
    assert after["metrics"] is None
    assert after["invalid_reasons"] == [diagnostic]
    assert after["inputs_sha256"][filename] == pm.file_sha256(path)
    assert diagnostic in (run / "pc-report.md").read_text(encoding="utf-8")


def test_cli_refuses_to_publish_if_report_input_changes(tmp_path, monkeypatch, capsys):
    d = make_run(tmp_path, steady(1601, 15.0))
    load_run = pm.load_run

    def load_then_change(*args):
        run = load_run(*args)
        (d / "frames.csv").write_bytes(b"")
        return run

    monkeypatch.setattr(pm, "load_run", load_then_change)
    assert pm.main([str(d), "--class", "zalecany"]) == 2
    assert "pliki pomiaru zmieniły się" in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


@pytest.mark.parametrize("metric", ["frames_over_count", "frames_over_pct"])
@pytest.mark.parametrize("token", ["1e309", "-1e309", "NaN", "null", '"100"', "true", "false", "9" * 309])
def test_cli_rejects_bad_frame_threshold(tmp_path, capsys, metric, token):
    run = make_run(tmp_path, steady(1600, 15.0) + [125.0])
    budget = tmp_path / "budzet.json"
    budget.write_text(
        '{"format":"kamion/pc-budgets/1","classes":{"zalecany":{"checks":['
        f'{{"metric":"{metric}","threshold_ms":{token},"max":0}}]}}}}}}',
        encoding="utf-8",
    )
    args = [str(run), "--budget", str(budget), "--class", "zalecany"]
    reports = [run / "pc-report.json", run / "pc-report.md"]
    assert pm.main(args) == 2
    result = capsys.readouterr()
    assert result.out == ""
    assert f"{budget}: klasa 'zalecany', metryka {metric}: threshold_ms" in result.err
    assert not any(path.exists() for path in reports)

    for path in reports:
        path.write_bytes(path.name.encode())
    assert pm.main(args) == 2
    assert all(path.read_bytes() == path.name.encode() for path in reports)


@pytest.mark.parametrize("metric", ["frames_over_count", "draw_calls.p95"])
@pytest.mark.parametrize("max_field", [
    ',"max":1e309', ',"max":-1e309', ',"max":NaN', ',"max":null', '',
    ',"max":"1"', ',"max":false', ',"max":true', ',"max":' + "9" * 309,
], ids=["overflow", "negative-overflow", "nan", "null", "missing", "text", "false", "true", "large-int"])
def test_cli_rejects_bad_max_before_writing_reports(tmp_path, capsys, metric, max_field):
    run = make_run(tmp_path, steady(1600, 15.0) + [125.0], draws=-1)
    budget = tmp_path / "budzet.json"
    first_check = '{"metric":"frame_ms.p50","max":16.7}'
    threshold = ',"threshold_ms":100' if metric == "frames_over_count" else ""
    second_check = f'{{"metric":"{metric}"{threshold}{max_field}}}'
    budget.write_text(
        f'{{"format":"{pm.BUDGET_FORMAT}","classes":{{"zalecany":{{"checks":[{first_check},{second_check}]}}}}}}',
        encoding="utf-8",
    )
    args = [str(run), "--budget", str(budget), "--class", "zalecany"]
    prefix = tmp_path / "output" / "report"
    assert pm.main([*args, "--out", str(prefix)]) == 2
    result = capsys.readouterr()
    assert result.out == ""
    assert f"{budget}: klasa 'zalecany', metryka {metric}: max musi być skończoną liczbą JSON" in result.err
    assert not prefix.parent.exists()

    reports = {run / "pc-report.json": b'{"previous":true}', run / "pc-report.md": b"# Raport poprzedni\n"}
    for path, content in reports.items():
        path.write_bytes(content)
    assert pm.main(args) == 2
    assert all(path.read_bytes() == content for path, content in reports.items())


@pytest.mark.parametrize(("limit", "verdict", "code"), [(0, "FAIL", 1), (1, "PASS", 0)])
def test_cli_compares_finite_max_in_selected_class(tmp_path, capsys, limit, verdict, code):
    run = make_run(tmp_path, steady(1600, 15.0) + [125.0])
    budget = tmp_path / "budzet.json"
    budget.write_text(json.dumps({
        "format": pm.BUDGET_FORMAT,
        "classes": {
            "zalecany": {"checks": [{"metric": "frames_over_count", "threshold_ms": 100, "max": limit}]},
            "min": {"checks": [{"metric": "frames_over_count", "threshold_ms": 100, "max": None}]},
        },
    }), encoding="utf-8")
    args = [str(run), "--budget", str(budget)]
    path = run / "pc-report.json"
    assert pm.main([*args, "--class", "zalecany"]) == code
    saved = path.read_bytes()
    report = json.loads(saved)
    assert report["verdict"] == verdict
    check, = report["checks"]
    assert (check["metric"], check["value"], check["max"], check["status"]) == (
        "frames_over_count>100ms", 1, limit, verdict,
    )
    capsys.readouterr()

    assert pm.main([*args, "--class", "nieznana"]) == 2
    assert "brak klasy 'nieznana'" in capsys.readouterr().err
    assert path.read_bytes() == saved

    assert pm.main(args) == 0
    diagnostics = json.loads(path.read_bytes())
    assert diagnostics["verdict"] == "NO_BUDGET"
    assert diagnostics["checks"] == []


@pytest.mark.parametrize("metric", ["frames_over_count", "frames_over_pct"])
@pytest.mark.parametrize(("threshold", "verdict", "code"), [(100, "FAIL", 1), (125.0, "PASS", 0)])
def test_cli_frame_threshold_compares_strictly_in_selected_class(tmp_path, metric, threshold, verdict, code):
    run = make_run(tmp_path, steady(1600, 15.0) + [125.0])
    budget = tmp_path / "budzet.json"
    budget.write_text(json.dumps({
        "format": pm.BUDGET_FORMAT,
        "classes": {
            "zalecany": {"checks": [{"metric": metric, "threshold_ms": threshold, "max": 0}]},
            "min": {"checks": [{"metric": metric, "threshold_ms": None, "max": 0}]},
        },
    }), encoding="utf-8")
    args = [str(run), "--budget", str(budget)]
    assert pm.main([*args, "--class", "zalecany"]) == code
    path = run / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["metrics"]["frames_over"]["100"]["count"] == 1
    check, = report["checks"]
    assert check["metric"] == f"{metric}>{threshold:g}ms"
    assert check["status"] == verdict
    count = int(threshold < 125)
    expected = count if metric == "frames_over_count" else 100 * count / report["metrics"]["frames_window"]
    assert check["value"] == expected

    budget.write_text("invalid JSON", encoding="utf-8")
    assert pm.main(args) == 0
    diagnostics = json.loads(path.read_text(encoding="utf-8"))
    assert diagnostics["verdict"] == "NO_BUDGET"
    assert diagnostics["checks"] == []
    assert diagnostics["metrics"] == report["metrics"]


def test_budget_file_all_working_value_and_classes():
    b = pm.load_budget(BUDGET)
    assert b["status"] == "WORKING_VALUE"
    assert set(b["classes"]) == {"min", "zalecany", "wysoki"}
    assert b["referenceMachines"] == []          # referencyjny PC nieustalony (ADR 0260)
    for name, c in b["classes"].items():
        assert c["status"] == "WORKING_VALUE", name
        metrics = {ch["metric"] for ch in c["checks"]}
        for required in ("frame_ms.p50", "frame_ms.p95", "frame_ms.p99", "frames_over_pct", "process.private_mb.peak",
                         "process.gpu_dedicated_mb.peak", "region_load_s.max", "draw_calls.p95", "tris.p95"):
            assert required in metrics, (name, required)
        # p50 zgodny z limitem FPS klasy
        p50 = next(ch["max"] for ch in c["checks"] if ch["metric"] == "frame_ms.p50")
        assert p50 == pytest.approx(1000.0 / c["targetFps"], abs=0.05)
    # zabezpieczenie mobilne zachowane (< 2 M tris Ultra / 1,5 M High)
    assert b["mobileSafeguard"]["trisInView"]["Ultra"] == 2_000_000


def test_docs03_table_matches_budget_file():
    """Tabela w docs/03 i plik budżetu muszą mówić to samo (p50/p95/p99 per klasa)."""
    doc = (Path(__file__).resolve().parents[3] / "docs" / "03_ETAPY_I_BRAMKI.md").read_text(encoding="utf-8")
    b = pm.load_budget(BUDGET)
    for key, row in (("frame_ms.p50", "Czas klatki p50"), ("frame_ms.p95", "Czas klatki p95"), ("frame_ms.p99", "Czas klatki p99")):
        line = next(l for l in doc.splitlines() if l.startswith(f"| {row} "))
        for cls in ("min", "zalecany", "wysoki"):
            v = next(ch["max"] for ch in b["classes"][cls]["checks"] if ch["metric"] == key)
            assert f"{v:.1f}".replace(".", ",") in line, (row, cls, v)


def test_cross_check_with_in_game_percentiles(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0))
    rep0 = pm.evaluate(pm.load_run(d), None, None)
    assert rep0["cross_check"] is None                 # inGame.samples == 0 -> brak kontroli
    n = rep0["metrics"]["frames_window"]
    j = json.loads((d / "run.json").read_text())
    j["inGame"].update({"samples": n, "p50Ms": 15.0, "p95Ms": 15.0, "p99Ms": 15.0})
    (d / "run.json").write_text(json.dumps(j))
    cc = pm.evaluate(pm.load_run(d), None, None)["cross_check"]
    assert cc["ok"] is True and cc["samples_game"] == n
    j["inGame"]["p99Ms"] = 16.0
    (d / "run.json").write_text(json.dumps(j))
    cc2 = pm.evaluate(pm.load_run(d), None, None)["cross_check"]
    assert cc2["ok"] is False and cc2["max_diff_ms"] == pytest.approx(1.0)


# ---------------------------------------------------------------- D76: emulacja klas na maszynie deweloperskiej

DEV_GPU = dict(gpu="NVIDIA GeForce RTX 5070", gpu_vendor="NVIDIA", cpu="Intel(R) Core(TM) Ultra 7 270K Plus")
MIN_EMU = dict(width=1920, height=1080, tier="Low", target_fps=30, vram_peak=1500.0)   # VRAM min <= 1792 MB
REC_EMU = dict(width=1920, height=1080, tier="High", target_fps=60)


@pytest.mark.parametrize(
    "draw_samples, tris_samples, missing_in_warmup, busy_tail, private_peak, verdict, code",
    [
        (4666, 4666, False, False, 4000, "INCOMPLETE", 0),
        (1, 1, False, False, 4000, "INCOMPLETE", 0),
        (0, 0, False, False, 4000, "INCOMPLETE", 0),
        (4666, 5666, False, False, 4000, "INCOMPLETE", 0),
        (5666, 4666, False, False, 4000, "INCOMPLETE", 0),
        (5666, 5666, True, False, 4000, "PASS", 0),
        (5666, 5666, False, False, 4000, "PASS", 0),
        (5666, 5666, False, True, 4000, "FAIL", 1),
        (4666, 4666, False, False, 7600, "FAIL", 1),
        (4666, 5666, False, True, 4000, "FAIL", 1),
    ],
)
def test_cli_render_counter_coverage(tmp_path, draw_samples, tris_samples, missing_in_warmup,
                                     busy_tail, private_peak, verdict, code):
    d = make_run(tmp_path, steady(6000, 15.0), private_peak=private_peak, **DEV_GPU, **REC_EMU)
    frames = d / "frames.csv"
    with frames.open(encoding="utf-8", newline="") as file:
        rows = list(csv.DictReader(file))
    window = [row for row in rows if float(row["t_s"]) >= 5.0]
    assert len(window) == 5666
    for metric, samples, high in (("draw_calls", draw_samples, 4500), ("tris", tris_samples, 6_500_000)):
        if missing_in_warmup:
            for row in rows[:-len(window)]:
                row[metric] = -1
        if busy_tail:
            for row in window[-1000:]:
                row[metric] = high
        for row in window[samples:]:
            row[metric] = -1
    with frames.open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, pm.FRAMES_HEADER)
        writer.writeheader()
        writer.writerows(rows)

    assert pm.main([str(d), "--class", "zalecany"]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["measurement_kind"] == "emulation"
    assert report["gate_eligible"] is (verdict == "PASS")
    checks = {check["metric"]: check for check in report["checks"]}
    markdown = (d / "pc-report.md").read_text(encoding="utf-8")
    for metric, label, samples, low, high in (
        ("draw_calls", "Draw calls", draw_samples, 1500, 4500),
        ("tris", "Trójkąty", tris_samples, 2_000_000, 6_500_000),
    ):
        assert report["metrics"]["render_counter_coverage"][metric] == {"samples": samples, "frames": 5666}
        assert f"{label} — odczyty/klatki po rozgrzewce: {samples}/5666" in markdown
        check = checks[f"{metric}.p95"]
        if samples < 5666:
            assert check["status"] == "NO_DATA"
            assert check["value"] is None
            assert check["reason"] == "brak pełnych danych"
            assert "NO_DATA (brak pełnych danych)" in markdown
            summary = report["metrics"][metric]
            assert (summary["p95"] if summary else None) == (low if samples else None)
        else:
            assert check["status"] == ("FAIL" if busy_tail else "PASS")
            assert check["value"] == (high if busy_tail else low)
    assert checks["process.private_mb.peak"]["status"] == ("FAIL" if private_peak == 7600 else "PASS")


@pytest.mark.parametrize(
    "meta, verdict, gate, code, reason",
    [
        ({"playerExitCode": 0, "playerTimedOut": False}, "PASS", True, 0, None),
        ({"playerExitCode": 3}, "INVALID", False, 2, "timeout ładowania regionu"),
        ({"playerExitCode": -1, "playerTimedOut": False}, "INVALID", False, 2, "playerExitCode=-1"),
        ({"playerExitCode": -1, "playerTimedOut": True}, "INVALID", False, 2, "timeout wrappera"),
        ({"playerExitCode": -1}, "INVALID", False, 2, "timeout wrappera"),
        ({"playerExitCode": 0, "playerTimedOut": True}, "INVALID", False, 2, "timeout wrappera"),
        (None, "PASS", False, 0, "brak pc-metrics-meta.json"),
    ],
)
def test_cli_checks_player_exit(tmp_path, meta, verdict, gate, code, reason):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    run_path = d / "run.json"
    run = json.loads(run_path.read_text(encoding="utf-8"))
    n = pm.analyze(pm.load_run(d))["frames_window"]
    run["inGame"].update(samples=n, p50Ms=15.0, p95Ms=15.0, p99Ms=15.0)
    run_path.write_text(json.dumps(run), encoding="utf-8")
    meta_path = d / pm.PROCESS_META_NAME
    if meta is None:
        meta_path.unlink()
    else:
        meta_path.write_text(json.dumps(meta), encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["gate_eligible"] is gate
    assert report["cross_check"]["ok"] is True
    assert report["metrics"]["frames_window"] == 5666
    assert report["metrics"]["frame_ms"]["p99"] == 15.0
    if reason:
        reasons = report["invalid_reasons"] if code else report["measurement"]["reasons"]
        assert any(reason in item for item in reasons)
        assert reason in (d / "pc-report.md").read_text(encoding="utf-8")


@pytest.mark.parametrize("key", ["focusLost", "droppedFrames"])
@pytest.mark.parametrize("value", [1, 0.9, 0.0, -1, None, "0", False, True])
def test_cli_rejects_nonzero_or_invalid_recording_counter(tmp_path, key, value):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    run_path = d / "run.json"
    run = json.loads(run_path.read_text(encoding="utf-8"))
    run["recording"][key] = value
    run_path.write_text(json.dumps(run), encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == 2
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == "INVALID"
    assert report["gate_eligible"] is False
    expected = "nieujemną liczbą całkowitą JSON"
    if type(value) is int and value > 0:
        expected = {"focusLost": "straciło fokus 1×", "droppedFrames": "bufor klatek przepełniony"}[key]
    markdown = (d / "pc-report.md").read_text(encoding="utf-8")
    assert "Zalicza bramkę: **NIE**" in markdown
    assert any(f"recording.{key}" in reason and expected in reason and reason in markdown
               for reason in report["invalid_reasons"])


@pytest.mark.parametrize("missing", [("focusLost",), ("droppedFrames",), ("focusLost", "droppedFrames"), None])
def test_cli_reports_missing_recording_counters_in_class_and_diagnostics(tmp_path, missing):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    run_path = d / "run.json"
    run = json.loads(run_path.read_text(encoding="utf-8"))
    if missing is None:
        del run["recording"]
    else:
        for key in missing:
            del run["recording"][key]
    run_path.write_text(json.dumps(run), encoding="utf-8")
    keys = missing or ("focusLost", "droppedFrames")

    for flags, verdict, code, reasons_key in [
        (["--class", "zalecany", "--allow-context-mismatch"], "INVALID", 2, "invalid_reasons"),
        ([], "NO_BUDGET", 0, "recording_warnings"),
    ]:
        assert pm.main([str(d), *flags]) == code
        report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
        assert report["verdict"] == verdict
        assert report["gate_eligible"] is False
        markdown = (d / "pc-report.md").read_text(encoding="utf-8")
        for key in keys:
            assert any(f"recording.{key} niepotwierdzony" in reason and reason in markdown
                       for reason in report[reasons_key])


@pytest.mark.parametrize("metadata", ['{', '[]', '{}', '{"playerExitCode": false}', '{"playerExitCode": "0"}',
                                      '{"playerExitCode": 0, "playerTimedOut": "false"}'])
def test_cli_rejects_bad_player_metadata(tmp_path, capsys, metadata):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    (d / pm.PROCESS_META_NAME).write_text(metadata, encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == 2
    assert pm.PROCESS_META_NAME in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


@pytest.mark.parametrize("fields, repeated", [
    ('"playerExitCode": 3, "playerExitCode": 0', ("playerExitCode",)),
    ('"playerExitCode": 0, "playerExitCode": 3', ("playerExitCode",)),
    ('"playerExitCode": 0, "playerExitCode": 0', ("playerExitCode",)),
    (r'"playerExitCode": 3, "playerExit\u0043ode": 0', ("playerExitCode",)),
    ('"playerExitCode": 0, "playerTimedOut": true, "playerTimedOut": false', ("playerTimedOut",)),
    ('"playerExitCode": 0, "playerTimedOut": false, "playerTimedOut": true', ("playerTimedOut",)),
    ('"playerExitCode": 0, "playerTimedOut": false, "playerTimedOut": false', ("playerTimedOut",)),
    (r'"playerExitCode": 0, "playerTimedOut": true, "playerTimed\u004fut": false', ("playerTimedOut",)),
    ('"playerExitCode": 3, "playerExitCode": 0, "playerTimedOut": true, "playerTimedOut": false',
     ("playerExitCode", "playerTimedOut")),
])
def test_cli_rejects_duplicate_player_metadata_and_replaces_pass(tmp_path, capsys, fields, repeated):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU)
    prefix = d / "custom" / "assessment"
    command = [str(d), "--class", "zalecany", "--out", str(prefix)]
    json_report = prefix.with_suffix(".json")
    md_report = prefix.with_suffix(".md")
    assert pm.main(command) == 0
    before = json.loads(json_report.read_bytes())
    assert before["gate_eligible"] is True
    capsys.readouterr()

    meta = d / pm.PROCESS_META_NAME
    meta.write_text("{" + fields + "}", encoding="utf-8-sig")
    assert pm.main(command) == 2
    after = json.loads(json_report.read_bytes())
    markdown = md_report.read_text(encoding="utf-8")
    diagnostic, = after["invalid_reasons"]
    assert pm.PROCESS_META_NAME in diagnostic
    assert all(field in diagnostic for field in repeated)
    assert diagnostic in capsys.readouterr().err
    assert diagnostic in markdown
    assert "**Werdykt budżetu: INVALID**" in markdown
    assert "Zalicza bramkę: **NIE**" in markdown
    assert after["verdict"] == "INVALID"
    assert after["gate_eligible"] is False
    assert after["metrics"] is None
    assert after["inputs_sha256"] == pm.report_input_hashes(d)
    assert after["inputs_sha256"][meta.name] != before["inputs_sha256"][meta.name]


def test_cli_ignores_nested_duplicates_in_player_metadata(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU)
    (d / pm.PROCESS_META_NAME).write_text(
        '{"playerExitCode": 0, "playerTimedOut": false, "extension": '
        '{"playerExitCode": 3, "playerExitCode": 0, "playerTimedOut": true, "playerTimedOut": false}}',
        encoding="utf-8",
    )
    assert pm.main([str(d), "--class", "zalecany"]) == 0
    report = json.loads((d / "pc-report.json").read_bytes())
    assert report["gate_eligible"] is True


@pytest.fixture
def warmup_run(tmp_path):
    frames = steady(2000, 15.0)
    frames[470] = 125.0
    return make_run(tmp_path, frames, warmup=10, **DEV_GPU)


@pytest.mark.parametrize("override", [[], ["--warmup", "10"]])
@pytest.mark.parametrize("options, field", [
    ('"warmupSeconds": 5, "warmupSeconds": 10', "options.warmupSeconds"),
    ('"warmupSeconds": 10, "warmupSeconds": 5', "options.warmupSeconds"),
    ('"warmupSeconds": 10, "warmupSeconds": 10', "options.warmupSeconds"),
    ('"warmupSeconds": 5}, "options": {"warmupSeconds": 10', "options"),
    ('"warmupSeconds": 10}, "options": {"warmupSeconds": 5', "options"),
    ('"warmupSeconds": 10}, "options": {"warmupSeconds": 10', "options"),
    ('"warmupSeconds": 10}, "options": {', "options"),
    ('}, "options": {"warmupSeconds": 10', "options"),
    ('}, "options": {"warmupSeconds": 10}, "options": {', "options"),
])
def test_cli_rejects_duplicate_warmup_and_replaces_pass(warmup_run, capsys, override, options, field):
    d = warmup_run
    prefix = d / "custom" / "assessment"
    command = [str(d), "--class", "zalecany", "--out", str(prefix), *override]
    assert pm.main(command) == 0
    json_report = prefix.with_suffix(".json")
    before = json.loads(json_report.read_bytes())
    assert before["gate_eligible"] is True
    capsys.readouterr()

    run_path = d / "run.json"
    run = json.loads(run_path.read_bytes())
    run_options = run.pop("options")
    del run_options["warmupSeconds"]
    # Ostatnie options otrzymuje pozostałe poprawne pola, również gdy nie ma rozgrzewki.
    separator = ", " if not options.endswith("{") else ""
    run_path.write_text(json.dumps(run)[:-1] + ', "options": {' + options + separator +
                        json.dumps(run_options)[1:] + "}", encoding="utf-8")

    assert pm.main(command) == 2
    after = json.loads(json_report.read_bytes())
    diagnostic, = after["invalid_reasons"]
    assert f"{run_path}: powtórzone pole {field}" in diagnostic
    assert diagnostic in capsys.readouterr().err
    markdown = prefix.with_suffix(".md").read_text(encoding="utf-8")
    assert diagnostic in markdown
    assert "**Werdykt budżetu: INVALID**" in markdown
    assert "Zalicza bramkę: **NIE**" in markdown
    assert after["verdict"] == "INVALID"
    assert after["gate_eligible"] is False
    assert after["metrics"] is None
    assert after["inputs_sha256"] == pm.report_input_hashes(d)
    assert after["inputs_sha256"]["frames.csv"] == before["inputs_sha256"]["frames.csv"]
    assert after["inputs_sha256"]["run.json"] != before["inputs_sha256"]["run.json"]


@pytest.mark.parametrize("declared, override, expected, frames, over, verdict, code", [
    (5, [], 5, 1666, 1, "FAIL", 1),
    (10, [], 10, 1340, 0, "PASS", 0),
    (None, [], 5, 1666, 1, "FAIL", 1),
    (5, ["--warmup", "10"], 10, 1340, 0, "PASS", 0),
])
def test_cli_keeps_unambiguous_warmup(warmup_run, declared, override, expected, frames, over, verdict, code):
    run_path = warmup_run / "run.json"
    run = json.loads(run_path.read_bytes())
    if declared is None:
        del run["options"]["warmupSeconds"]
    else:
        run["options"]["warmupSeconds"] = declared
    run_path.write_text(json.dumps(run), encoding="utf-8")
    assert pm.main([str(warmup_run), "--class", "zalecany", *override]) == code
    report = json.loads((warmup_run / "pc-report.json").read_bytes())
    assert report["verdict"] == verdict
    assert report["gate_eligible"] is (verdict == "PASS")
    assert report["metrics"]["warmup_s"] == expected
    assert report["metrics"]["frames_window"] == frames
    assert report["metrics"]["frames_over"]["100"]["count"] == over


@pytest.mark.parametrize(
    "samples, declared, peak, verdict, code, gate",
    [
        (90, 90, 1200, "PASS", 0, True),
        (90, 90, 7600, "FAIL", 1, False),
        (89, 90, 1200, "INVALID", 2, False),
        (91, 90, 1200, "INVALID", 2, False),
        (None, 90, 1200, "INVALID", 2, False),
        (0, 0, 1200, "INCOMPLETE", 0, False),
        (89, None, 1200, "PASS", 0, True),
    ],
)
def test_cli_checks_process_sample_count(tmp_path, samples, declared, peak, verdict, code, gate):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    if samples is None:
        (d / "process.csv").unlink()
    else:
        rows = [",".join(pm.PROCESS_HEADER)]
        rows.extend(f"{t},1000,1200,3000,10,," for t in range(samples))
        if samples:
            rows[-1] = f"{samples - 1},1000,{peak},3000,10,,"
        (d / "process.csv").write_text("\n".join(rows) + "\n", encoding="utf-8")
    if declared is not None:
        (d / pm.PROCESS_META_NAME).write_text(
            json.dumps({"playerExitCode": 0, "processSamples": declared}), encoding="utf-8"
        )

    assert pm.main([str(d), "--class", "zalecany"]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["gate_eligible"] is gate
    assert report["metrics"]["process"]["samples"] == (samples or 0)
    assert report["metrics"]["process"]["declared_samples"] == declared
    markdown = (d / "pc-report.md").read_text(encoding="utf-8")
    if declared is not None:
        assert f"{samples or 0}/{declared}" in markdown
    if verdict == "INVALID":
        reason = next(reason for reason in report["invalid_reasons"] if "process.csv" in reason)
        assert f"{samples or 0} wierszy danych" in reason
        assert f"processSamples={declared}" in reason
        assert reason in markdown


@pytest.mark.parametrize("column", ["private_mb", "gpu_dedicated_mb"])
@pytest.mark.parametrize("value", ["-1", "NaN", "inf", "-inf", "brak"])
def test_cli_rejects_bad_process_memory_sample(tmp_path, capsys, column, value):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    (d / pm.PROCESS_META_NAME).write_text(
        json.dumps({"playerExitCode": 0, "processSamples": 3}), encoding="utf-8"
    )
    process = d / "process.csv"
    rows = process.read_text(encoding="utf-8").splitlines()
    fields = rows[2].split(",")
    fields[pm.PROCESS_HEADER.index(column)] = value
    rows[2] = ",".join(fields)
    process.write_text("\n".join(rows) + "\n", encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == pm.EXIT_INVALID
    captured = capsys.readouterr()
    assert f"process.csv: wiersz 3: {column}" in captured.err
    assert f"otrzymano {value!r}" in captured.err
    assert captured.out == ""
    assert not (d / "pc-report.json").exists()
    assert not (d / "pc-report.md").exists()


@pytest.mark.parametrize(
    "values, peak, verdict, code, gate",
    [
        (("500", "5300", "3000"), 5300, "FAIL", 1, False),
        (("0", "3000", "500"), 3000, "PASS", 0, True),
        (("500", "", "3000"), 3000, "PASS", 0, True),
        (("", "", ""), None, "INCOMPLETE", 0, False),
    ],
)
def test_cli_checks_dedicated_vram_peak(tmp_path, values, peak, verdict, code, gate):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    (d / pm.PROCESS_META_NAME).write_text(
        json.dumps({"playerExitCode": 0, "processSamples": 3}), encoding="utf-8"
    )
    rows = [",".join(pm.PROCESS_HEADER)]
    rows.extend(f"{t},1000,1200,{value},10,," for t, value in enumerate(values))
    (d / "process.csv").write_text("\n".join(rows) + "\n", encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["gate_eligible"] is gate
    process = report["metrics"]["process"]
    assert process["gpu_dedicated_mb"]["peak"] == peak
    assert process["samples"] == process["declared_samples"] == 3


@pytest.mark.parametrize("declared", ["90", True, 90.0, None, -1])
def test_cli_rejects_bad_process_sample_count(tmp_path, capsys, declared):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    (d / pm.PROCESS_META_NAME).write_text(
        json.dumps({"playerExitCode": 0, "processSamples": declared}), encoding="utf-8"
    )

    assert pm.main([str(d), "--class", "zalecany"]) == 2
    assert f"{pm.PROCESS_META_NAME}: processSamples" in capsys.readouterr().err
    assert not (d / "pc-report.json").exists()


def _eval(d, cls, machines=None, **kw):
    return pm.evaluate(pm.load_run(d), pm.load_budget(BUDGET), cls,
                       machines=pm.load_machines(MACHINES) if machines is None else machines, **kw)


@pytest.mark.parametrize("field, replacement, reason", [
    ("isEditor", "", "brak wymaganego pola"),
    ("isEditor", '"isEditor": null, ', "otrzymano null"),
    ("isEditor", '"isEditor": 0, ', "otrzymano 0"),
    ("isEditor", '"isEditor": "false", ', 'otrzymano "false"'),
    ("isEditor", '"isEditor": true, ', "pomiar w edytorze"),
    ("isEditor", '"isEditor": true, "isEditor": false, ', "powtórzenie"),
    ("isEditor", '"isEditor": false, "isEditor": true, ', "powtórzenie"),
    ("isEditor", r'"isEditor": false, "is\u0045ditor": false, ', "powtórzenie"),
    ("platform", "", "brak wymaganego pola"),
    ("platform", '"platform": null, ', "otrzymano null"),
    ("platform", '"platform": "WindowsEditor", ', 'otrzymano "WindowsEditor"'),
    ("platform", '"platform": "WindowsEditor", "platform": "WindowsPlayer", ', "powtórzenie"),
    ("platform", '"platform": "WindowsPlayer", "platform": "WindowsEditor", ', "powtórzenie"),
])
def test_cli_win64_provenance_replaces_previous_pass(tmp_path, field, replacement, reason):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU)
    command = [str(d), "--class", "zalecany"]
    json_report = d / "pc-report.json"
    md_report = d / "pc-report.md"
    assert pm.main(command) == 0
    before = json.loads(json_report.read_text(encoding="utf-8"))
    assert before["verdict"] == "PASS"
    assert before["gate_eligible"] is True
    assert before["measurement_kind"] == "emulation"
    assert before["measurement"]["decision"] == "D76"
    assert "**Werdykt budżetu: PASS**" in md_report.read_text(encoding="utf-8")

    metadata = d / "run.json"
    original_field = {"isEditor": '"isEditor": false, ', "platform": '"platform": "WindowsPlayer", '}
    raw = metadata.read_text(encoding="utf-8")
    assert raw.count(original_field[field]) == 1
    metadata.write_text(raw.replace(original_field[field], replacement), encoding="utf-8")

    assert pm.main(command) == 2
    after = json.loads(json_report.read_text(encoding="utf-8"))
    markdown = md_report.read_text(encoding="utf-8")
    assert after["verdict"] == "INVALID"
    assert after["gate_eligible"] is False
    assert after["inputs_sha256"] == pm.report_input_hashes(d)
    assert after["inputs_sha256"]["run.json"] != before["inputs_sha256"]["run.json"]
    assert "**Werdykt budżetu: INVALID**" in markdown
    assert "Zalicza bramkę: **NIE**" in markdown
    assert len(after["invalid_reasons"]) == 1
    diagnostic, = after["invalid_reasons"]
    assert diagnostic.startswith(f"run.json: {field}:")
    assert reason in diagnostic
    assert diagnostic in markdown
    assert before["metrics"]["frames_window"] == after["metrics"]["frames_window"] == 5666
    assert before["metrics"]["frame_ms"]["p99"] == after["metrics"]["frame_ms"]["p99"] == 15.0


@pytest.mark.parametrize("cls,cond,ms", [("min", MIN_EMU, 30.0), ("zalecany", REC_EMU, 15.0)])
def test_emulation_matching_config_is_gate_eligible(tmp_path, cls, cond, ms):
    d = make_run(tmp_path, steady(6000, ms), **DEV_GPU, **cond)
    rep = _eval(d, cls)
    assert rep["verdict"] == "PASS", rep["checks"]
    assert rep["measurement_kind"] == "emulation"
    assert rep["gate_eligible"] is True
    assert rep["reference_machine"] is False
    assert rep["measurement"]["machine"] == "dev-rtx5070" and rep["measurement"]["decision"] == "D76"
    ann = rep["measurement"]["annotation"]
    assert ann.startswith("EMULACJA (D76)") and f"klasy {cls}" in ann and "przed obietnicą wymagań" in ann
    md = pm.render_md(rep)
    assert "EMULACJA (D76) — nie zastępuje pomiaru na sprzęcie klasy " + cls in md
    assert "Zalicza bramkę: **TAK**" in md


def test_emulation_fail_verdict_not_eligible(tmp_path):
    frames = steady(6000, 15.0)
    frames[3000] = 120.0
    d = make_run(tmp_path, frames, **DEV_GPU, **REC_EMU)
    rep = _eval(d, "zalecany")
    assert rep["verdict"] == "FAIL" and rep["measurement_kind"] == "emulation" and rep["gate_eligible"] is False
    assert pm.exit_code(rep) == 1


@pytest.mark.parametrize("cls,kw,needle", [
    ("zalecany", dict(REC_EMU, width=2560, height=1440), "rozdzielczość"),
    ("zalecany", dict(REC_EMU, tier="Ultra"), "tier"),
    ("min", dict(MIN_EMU, target_fps=60), "limit FPS"),
    ("zalecany", dict(REC_EMU, vsync=1), "VSync"),
    ("zalecany", dict(REC_EMU, fullscreen="Windowed"), "tryb ekranu"),
])
def test_emulation_config_mismatch_is_informational(tmp_path, cls, kw, needle):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **kw)
    rep = _eval(d, cls, allow_mismatch=True)       # nawet PASS przy --allow-context-mismatch nie zalicza
    assert rep["measurement_kind"] == "informational"
    assert rep["gate_eligible"] is False
    assert rep["measurement"]["machine"] == "dev-rtx5070"
    assert any(needle in r for r in rep["measurement"]["reasons"]), rep["measurement"]["reasons"]
    assert rep["measurement"]["annotation"] is None
    assert "Dlaczego nie zalicza" in pm.render_md(rep)


def test_vsync_mismatch_alone_keeps_verdict_but_not_gate(tmp_path):
    # VSync nie jest warunkiem klasy w budżecie -> werdykt PASS, ale emulacja wymaga VSync 0
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU, vsync=1)
    rep = _eval(d, "zalecany")
    assert rep["verdict"] == "PASS" and rep["gate_eligible"] is False and rep["measurement_kind"] == "informational"
    assert pm.exit_code(rep) == 0


@pytest.mark.parametrize("gpu,vendor", [("NVIDIA GeForce RTX 4070", "NVIDIA"), ("NVIDIA GeForce RTX 5070 Ti", "NVIDIA"),
                                        ("Synthetic GPU", "X")])
def test_unmatched_gpu_is_informational(tmp_path, gpu, vendor):
    d = make_run(tmp_path, steady(6000, 15.0), gpu=gpu, gpu_vendor=vendor, **REC_EMU)
    rep = _eval(d, "zalecany")
    assert rep["verdict"] == "PASS"
    assert rep["measurement_kind"] == "informational" and rep["gate_eligible"] is False
    assert "nie jest w pc-machines.json" in rep["measurement"]["reasons"][0]


def test_dev_machine_class_without_emulation_is_informational(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, width=2560, height=1440, tier="Ultra", target_fps=60)
    rep = _eval(d, "wysoki")
    assert rep["verdict"] == "PASS" and rep["measurement_kind"] == "informational"
    assert "nie emuluje klasy wysoki" in rep["measurement"]["reasons"][0]


def test_reference_entry_in_machines_file_is_gate_eligible(tmp_path):
    d = make_run(tmp_path, steady(6000, 30.0), gpu="NVIDIA GeForce GTX 660", gpu_vendor="NVIDIA",
                 cpu="Intel(R) Core(TM) i5-6400 CPU @ 2.70GHz", **MIN_EMU, vsync=1, fullscreen="Windowed")
    machines = pm.load_machines(MACHINES)
    machines["reference"] = [{"id": "test-gtx660", "classes": ["min"],
                              "match": {"gpuContains": ["GTX 660"], "cpuContains": ["i5-6400"]}}]
    rep = _eval(d, "min", machines=machines)
    assert rep["measurement_kind"] == "reference" and rep["gate_eligible"] is True
    assert rep["measurement"]["annotation"] is None
    assert "EMULACJA" not in pm.render_md(rep)
    rep2 = _eval(d, "zalecany", machines=machines, allow_mismatch=True)   # wpis tylko dla klasy min
    assert rep2["measurement_kind"] == "informational"


def test_legacy_reference_machines_in_budget_still_work(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), gpu="Ref GPU", cpu="Ref CPU")
    budget = pm.load_budget(BUDGET)
    budget["referenceMachines"] = [{"gpu": "Ref GPU", "cpu": "Ref CPU", "class": "zalecany"}]
    rep = pm.evaluate(pm.load_run(d), budget, "zalecany")      # bez pliku maszyn (stare wywołanie)
    assert rep["measurement_kind"] == "reference" and rep["gate_eligible"] is True


@pytest.mark.parametrize("registry", ["machines", "legacy"])
@pytest.mark.parametrize("display,allow,reason,kind,verdict,code", [
    ({}, False, None, "reference", "PASS", 0),
    ({}, True, None, "reference", "PASS", 0),
    ({"width": 1280, "height": 720}, False, None, "reference", "INVALID", 2),
    ({"width": 1280, "height": 720}, True, "1280x720 != klasa 1920x1080", "informational", "PASS", 0),
    ({"tier": "Low"}, True, "tier Low != klasa High", "informational", "PASS", 0),
    ({"target_fps": 30}, True, "limit FPS 30 != klasa 60", "informational", "PASS", 0),
])
def test_reference_class_context_controls_gate(tmp_path, registry, display, allow, reason, kind, verdict, code):
    d = make_run(tmp_path, steady(1000, 15.0), gpu="Ref GPU", cpu="Ref CPU", **display)
    if registry == "machines":
        machines = pm.load_machines(MACHINES)
        machines["reference"] = [{"id": "test-ref", "classes": ["zalecany"],
                                  "match": {"gpuContains": ["Ref GPU"], "cpuContains": ["Ref CPU"]}}]
        registry_path = tmp_path / "machines.json"
        registry_path.write_text(json.dumps(machines), encoding="utf-8")
        registry_args = ["--machines", str(registry_path)]
    else:
        budget = pm.load_budget(BUDGET)
        budget["referenceMachines"] = [{"gpu": "Ref GPU", "cpu": "Ref CPU", "class": "zalecany"}]
        registry_path = tmp_path / "budget.json"
        registry_path.write_text(json.dumps(budget), encoding="utf-8")
        registry_args = ["--budget", str(registry_path)]
    override = ["--allow-context-mismatch"] if allow else []

    assert pm.main([str(d), "--class", "zalecany", *registry_args, *override]) == code
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["verdict"] == verdict
    assert report["measurement_kind"] == report["measurement"]["kind"] == kind
    assert report["gate_eligible"] is (verdict == "PASS" and kind == "reference")
    assert report["metrics"]["frame_ms"]["p95"] == 15
    assert report["checks"] and {check["status"] for check in report["checks"]} == {"PASS"}
    if reason:
        assert any(reason in item for item in report["measurement"]["reasons"])


def test_old_run_json_without_display_fields(tmp_path):
    """Stary / niepełny run.json: brak vSyncCount, fullScreenMode i gpuVendor -> nie wywraca się, emulacja niepotwierdzona."""
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU)
    j = json.loads((d / "run.json").read_text())
    del j["display"]["vSyncCount"], j["display"]["fullScreenMode"], j["system"]["gpuVendor"]
    (d / "run.json").write_text(json.dumps(j))
    rep = _eval(d, "zalecany")
    assert rep["verdict"] == "PASS"
    assert rep["measurement_kind"] == "informational" and rep["gate_eligible"] is False
    j.pop("system")
    (d / "run.json").write_text(json.dumps(j))
    rep2 = _eval(d, "zalecany")
    assert rep2["measurement_kind"] == "informational"
    pm.render_md(rep2)


def test_no_class_is_informational(tmp_path):
    d = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU, **REC_EMU)
    rep = pm.evaluate(pm.load_run(d), None, None, machines=pm.load_machines(MACHINES))
    assert rep["measurement_kind"] == "informational" and rep["gate_eligible"] is False


def test_cli_emulation_default_machines_file(tmp_path, capsys):
    d = make_run(tmp_path, steady(6000, 30.0), **DEV_GPU, **MIN_EMU)
    assert pm.main([str(d), "--class", "min"]) == 0
    rep = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert rep["measurement_kind"] == "emulation" and rep["gate_eligible"] is True
    assert "EMULACJA (D76)" in (d / "pc-report.md").read_text(encoding="utf-8")
    out = capsys.readouterr().out
    assert out.startswith("verdict=PASS ") and "kind=emulation gate_eligible=true" in out
    empty = tmp_path / "m.json"
    empty.write_text(json.dumps({"format": pm.MACHINES_FORMAT, "reference": [], "emulation": []}))
    assert pm.main([str(d), "--class", "min", "--machines", str(empty)]) == 0
    assert json.loads((d / "pc-report.json").read_text(encoding="utf-8"))["measurement_kind"] == "informational"
    assert pm.main([str(d), "--class", "min", "--machines", str(tmp_path / "brak.json")]) == 2
    bad = tmp_path / "bad.json"
    bad.write_text(json.dumps({"format": "x"}))
    assert pm.main([str(d), "--class", "min", "--machines", str(bad)]) == 2


def test_machines_file_schema_and_consistency_with_budget():
    m = pm.load_machines(MACHINES)
    b = pm.load_budget(BUDGET)
    assert m["format"] == "kamion/pc-machines/1" and m["decision"] == "D76"
    assert m["reference"] == []                     # prawdziwy sprzęt klas jeszcze nie wskazany
    ids = [e["id"] for e in m["reference"] + m["emulation"]]
    assert len(ids) == len(set(ids))
    dev = next(e for e in m["emulation"] if e["id"] == "dev-rtx5070")
    assert set(dev["classes"]) == {"min", "zalecany"}      # D76: tylko min i zalecany
    assert pm.machine_matches({"gpu": "NVIDIA GeForce RTX 5070", "gpuVendor": "NVIDIA"}, dev["match"])
    assert not pm.machine_matches({"gpu": "NVIDIA GeForce RTX 5070 Ti", "gpuVendor": "NVIDIA"}, dev["match"])
    for e in m["emulation"]:
        assert e.get("method") and e.get("decision") == "D76"
        for cname, cfg in e["classes"].items():
            assert cname in b["classes"], cname
            bc = b["classes"][cname]
            # metoda emulacji = warunki klasy z budżetu (rozdzielczość, tier, limit FPS) + VSync wył.
            assert list(cfg["resolution"]) == list(bc["resolution"]), cname
            assert cfg["tier"] == bc["tier"] and cfg["targetFps"] == bc["targetFps"], cname
            assert cfg["vSyncCount"] == 0
            assert set(cfg["fullScreenModes"]) <= {"FullScreenWindow", "ExclusiveFullScreen", "MaximizedWindow", "Windowed"}
            assert cfg.get("realHardware")


@pytest.mark.parametrize("mutate", [
    lambda m: m.update(format="kamion/pc-machines/0"),
    lambda m: m.update(reference=None),
    lambda m: m["emulation"][0]["match"].update(gpuNameIs="x"),
    lambda m: m["emulation"][0]["classes"]["min"].pop("vSyncCount"),
    lambda m: m["emulation"][0].update(classes=["min"]),
])
def test_machines_file_validation_rejects_bad_entries(tmp_path, mutate):
    m = json.loads(MACHINES.read_text(encoding="utf-8"))
    mutate(m)
    p = tmp_path / "pc-machines.json"
    p.write_text(json.dumps(m), encoding="utf-8")
    with pytest.raises(pm.FormatError):
        pm.load_machines(p)


SCENE_ROUTE = "World_dk65-07_High"
SCENE_TRANSITION = "Loading"
STREAM_EVENT = "[STREAM] route continued into dk65-08: +500 m"


def make_scene_run(tmp: Path, case: str) -> Path:
    # Po rozgrzewce 1000 klatek. Trzecia próba wraca do celu po jawnej scenie przejściowej.
    scenes = {
        "route": [0] * 100 + [1] * 1000,
        "boot": [0] * 100 + [1] * 1000,  # Boot ponownie załadowany przed oknem
        "transition": [0] * 100 + [1] * 450 + [2] * 50 + [3] * 500,
    }[case]
    names = ["Boot"] if case == "boot" else [SCENE_ROUTE, SCENE_TRANSITION, SCENE_ROUTE][:max(scenes)]
    loads = [{"scene": name, "seconds": 1.0, "startSource": "frame"} for name in names]
    d = make_run(tmp, steady(len(scenes), 15.0), warmup=1.5, loads=loads, scene_indices=scenes, **DEV_GPU)
    run_path = d / "run.json"
    run = json.loads(run_path.read_text(encoding="utf-8"))
    run["initialScene"] = "Boot"
    run_path.write_text(json.dumps(run), encoding="utf-8")
    meta = {"arguments": ["-scene", "dk65-07"], "transitionScenes": [SCENE_TRANSITION], "playerExitCode": 0}
    (d / "pc-metrics-meta.json").write_text(json.dumps(meta), encoding="utf-8")
    if case == "transition":
        (d / "Player.log").write_text(STREAM_EVENT + "\n", encoding="utf-8")
    return d


@pytest.mark.parametrize("case, share, valid, names", [
    ("route", 1.0, True, [SCENE_ROUTE]),
    ("boot", 0.0, False, ["Boot"]),
    ("transition", 0.95, True, [SCENE_ROUTE, SCENE_TRANSITION, SCENE_ROUTE]),
])
def test_declared_scene_end_to_end(tmp_path, case, share, valid, names):
    d = make_scene_run(tmp_path, case)
    assert pm.main([str(d), "--class", "zalecany", "--allow-context-mismatch"]) == (0 if valid else 2)
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    window = report["metrics"]["scene_window"]
    assert report["verdict"] == ("PASS" if valid else "INVALID")
    assert report["gate_eligible"] is valid
    assert window["expected"] == "dk65-07"
    assert window["target_frame_share"] == pytest.approx(share)
    assert window["target_frame_time_share"] == pytest.approx(share)
    assert [s["name"] for s in window["segments"]] == names
    assert report["metrics"]["frame_ms"]["samples"] == 1000
    if case == "transition":
        assert window["stream_route_events"] == [STREAM_EVENT]
        assert STREAM_EVENT in (d / "pc-report.md").read_text(encoding="utf-8")


def test_transition_must_be_declared_and_short_by_time(tmp_path):
    d = make_scene_run(tmp_path, "transition")
    r = pm.load_run(d, transition_scenes=[])
    window = pm.analyze(r)["scene_window"]
    assert window["status"] == "INVALID"
    assert any("nieoczekiwana scena 'Loading'" in reason for reason in window["reasons"])

    r = pm.load_run(d)
    for frame in r.frames:
        if frame["scene"] == 2:
            frame["frame_ms"] = 60.0
    window = pm.analyze(r)["scene_window"]
    assert window["target_frame_share"] == pytest.approx(0.95)
    assert window["target_frame_time_share"] == pytest.approx(19 / 23)
    assert window["status"] == "INVALID"


def test_correct_scene_does_not_validate_truncated_coverage(tmp_path):
    d = make_scene_run(tmp_path, "route")
    frames = d / "frames.csv"
    lines = frames.read_text(encoding="utf-8").splitlines()
    frames.write_text("\n".join(lines[:-100]) + "\n", encoding="utf-8")

    assert pm.main([str(d), "--class", "zalecany"]) == 2
    report = json.loads((d / "pc-report.json").read_text(encoding="utf-8"))
    assert report["metrics"]["scene_window"]["target_frame_share"] == 1
    assert report["verdict"] == "INVALID"
    assert not report["gate_eligible"]
    assert any("za krótki zapis" in reason for reason in report["invalid_reasons"])


def test_unknown_index_never_counts_as_target(tmp_path):
    d = make_scene_run(tmp_path, "route")
    r = pm.load_run(d)
    r.frames[-1]["scene"] = 33
    report = pm.evaluate(r, None, None)
    assert report["verdict"] == "INVALID"
    assert any("brak nazwy sceny dla indeksu 33" in reason for reason in report["invalid_reasons"])


@pytest.mark.parametrize("token, scenes", [
    ("c", ["WorldC", "WorldC_High"]),
    ("bojary", ["World_bialystok-bojary", "World_bialystok-bojary_High"]),
    ("World_dk65-07_High", ["World_dk65-07_High"]),
    ("DrivingLab", ["DrivingLab"]),
])
def test_expected_scene_names(token, scenes):
    assert pm.expected_scene_names(token) == scenes


def test_cli_scene_declaration_conflict(tmp_path, capsys):
    d = make_scene_run(tmp_path, "route")
    assert pm.main([str(d), "--expect-scene", "DrivingLab"]) == 2
    assert "koliduje" in capsys.readouterr().err
