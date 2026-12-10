import numpy as np
import pytest

from perfgate.cli import main
from perfgate.compare import compare_runs
from perfgate.formats import load_run_dir
from perfgate.metrics import analyze_diag_series
from perfgate.quality import check_run_quality

from conftest import diag_line, make_rows, write_run_dir


def test_compare_significant_regression_detected():
    rng = np.random.default_rng(7)
    a = rng.normal(33.33, 0.2, 3000)
    b = rng.normal(36.0, 0.2, 3000)  # +2.67 ms p50/p95 — wyraźna regresja
    comps = compare_runs(a, b, target_ms=1000 / 30, boot=4000, seed=42)
    p95 = next(c for c in comps if c.name == "p95_ms")
    assert p95.ci95_lo > 0
    assert p95.verdict == "regression"
    fps = next(c for c in comps if c.name == "mean_fps")
    assert fps.ci95_hi < 0
    assert fps.verdict == "regression"  # spadek FPS to regresja


def test_compare_no_difference():
    rng = np.random.default_rng(11)
    a = rng.normal(33.33, 0.5, 4000)
    b = rng.normal(33.33, 0.5, 4000)
    comps = compare_runs(a, b, target_ms=1000 / 30, boot=4000, seed=42)
    p95 = next(c for c in comps if c.name == "p95_ms")
    assert p95.ci95_lo < 0 < p95.ci95_hi
    assert p95.verdict == "no-significant-difference"


def test_compare_reproducible_same_seed():
    rng = np.random.default_rng(3)
    a = rng.normal(33.33, 1.0, 500)
    b = rng.normal(34.0, 1.0, 500)
    c1 = compare_runs(a, b, 1000 / 30, boot=500, seed=99)
    c2 = compare_runs(a, b, 1000 / 30, boot=500, seed=99)
    assert [c.ci95_lo for c in c1] == [c.ci95_lo for c in c2]


def test_compare_jumps_distinguishes_blocks_from_full_alternation():
    blocks = np.repeat([10, 30], 50)
    alternating = np.tile([10, 30], 50)
    kwargs = dict(target_ms=20, boot=2000, seed=42, metrics=("alternation_pct",))

    forward, = compare_runs(blocks, alternating, **kwargs)
    reverse, = compare_runs(alternating, blocks, **kwargs)
    identical, = compare_runs(blocks, blocks.copy(), **kwargs)

    assert (forward.a, forward.b) == pytest.approx((100 / 99, 100))
    assert 0 < forward.ci95_lo <= forward.diff <= forward.ci95_hi
    assert forward.verdict == "regression"
    assert reverse.ci95_hi < 0
    assert reverse.verdict == "improvement"
    assert identical.diff == 0
    assert identical.ci95_lo < 0 < identical.ci95_hi
    assert identical.verdict == "no-significant-difference"
    assert compare_runs(blocks, alternating, **kwargs) == [forward]


def test_compare_jumps_ci_depends_on_clustering_at_equal_jump_rates():
    clustered_jumps = np.arange(99) < 12
    dispersed_jumps = np.arange(99) % 8 == 3
    clustered = 10 + 20 * (np.r_[0, clustered_jumps.cumsum()] % 2)
    dispersed = 10 + 20 * (np.r_[0, dispersed_jumps.cumsum()] % 2)
    constant = np.full(100, 10)
    kwargs = dict(target_ms=20, boot=2000, seed=42, metrics=("alternation_pct",))

    clustered_result, = compare_runs(constant, clustered, **kwargs)
    dispersed_result, = compare_runs(constant, dispersed, **kwargs)

    assert clustered_result.diff == dispersed_result.diff == pytest.approx(100 * 12 / 99)
    assert clustered_result.ci95_lo < dispersed_result.ci95_lo
    assert clustered_result.ci95_hi > dispersed_result.ci95_hi


@pytest.mark.parametrize(
    "short, expected",
    [([], None), ([10], None), ([10, 20], 100), ([10, 20, 20, 20], 100 / 3)],
)
def test_compare_jumps_reports_short_series_without_ci(short, expected):
    enough = [10, 10, 10, 10, 10]
    comparison = compare_runs(short, enough, target_ms=20, boot=10)
    result = next(c for c in comparison if c.name == "alternation_pct")

    assert result.b == 0
    if expected is None:
        assert result.a is None
        assert result.diff is None
    else:
        assert result.a == pytest.approx(expected)
        assert result.diff == pytest.approx(-expected)
    assert result.ci95_lo is None and result.ci95_hi is None
    assert result.verdict == "no-data"
    at_minimum, = compare_runs(enough, enough, 20, boot=10, metrics=("alternation_pct",))
    assert at_minimum.ci95_lo == at_minimum.ci95_hi == 0
    assert at_minimum.verdict == "no-significant-difference"


def test_quality_battery_too_low(tmp_path):
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 100, start_t=5.0),
        battery="  level: 30\n  temperature: 280\n",
    )
    q = check_run_quality(load_run_dir(d))
    assert not q.valid
    assert any("bateria 30 %" in r for r in q.reasons)


@pytest.mark.parametrize(
    ("diag_temps", "battery_temp", "valid", "evidence"),
    [
        ([34], 370, True, "temperatura startowa z [DIAG]: t=0s temp=34.0C"),
        ([37], 340, False, "temperatura startowa z [DIAG]: t=0s temp=37.0C"),
        ([], 370, False, "temperatura startowa z battery.txt: 37.0 °C"),
        ([36], 370, True, "temperatura startowa z [DIAG]: t=0s temp=36.0C"),
        (["-", "1e999", 34, 37], 370, True, "temperatura startowa z [DIAG]: t=2s temp=34.0C"),
        (["-"], 360, True, "temperatura startowa z battery.txt: 36.0 °C"),
        ([37], None, False, "temperatura startowa z [DIAG]: t=0s temp=37.0C"),
        (["-"], None, True, None),
    ],
)
def test_quality_start_temp_source(tmp_path, diag_temps, battery_temp, valid, evidence):
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 100, start_t=5.0),
        diag_lines=[diag_line(i, temp=temp) for i, temp in enumerate(diag_temps)] or None,
        battery=f"  level: 80\n  temperature: {battery_temp}\n" if battery_temp is not None else None,
    )
    q = check_run_quality(load_run_dir(d))
    assert q.valid is valid
    assert q.reasons == ([] if valid else ["temperatura startowa 37.0 °C > 36.0 °C"])
    assert q.evidence == ([evidence] if evidence is not None else [])


def test_quality_screen_off_or_locked(tmp_path):
    lines = [diag_line(t, fps=0.0) for t in range(0, 61, 5)]
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 100, start_t=5.0),
        diag_lines=lines,
        battery="  level: 80\n  temperature: 280\n",
    )
    q = check_run_quality(load_run_dir(d))
    assert not q.valid
    assert any("ekran wyłączony" in r for r in q.reasons)


@pytest.mark.parametrize(
    ("samples", "evidence"),
    [
        ([(t, 0.5) for t in range(0, 31, 2)], "t=0..30s fps max=0.50"),
        ([(t, 0.5) for t in range(0, 31, 2)] + [(32, 30)], "t=0..30s fps max=0.50"),
        ([(t, 0) for t in range(0, 31, 2)], "t=0..30s fps max=0.00"),
        ([(t, 1.0) for t in range(0, 31, 2)], None),
        ([(t, 0.5) for t in (0, 5, 10, 15, 20, 25, 29)], None),
        ([(0, 30)] + [(t, 0.5) for t in range(4, 35, 5)] + [(36, 0.8), (38, 30)],
         "t=4..36s fps max=0.80"),
        ([(t, 30 if t == 15 else 0.5) for t in range(0, 31, 5)], None),
        ([(t, 1.0 if t == 15 else 0.5) for t in range(0, 31, 5)], None),
        ([(t, 0.5) for t in (0, 5, 10, 15, 20, 15, 20, 25, 30, 35)], None),
        ([(t, 0.5) for t in (0, 5, 10, 15, 15, 20, 25, 30)], None),
        ([(t, "-" if t == 15 else 0.5) for t in range(0, 31, 5)], None),
        ([(t, 0.5) for t in range(0, 26, 5)] + [(float("inf"), 0.5)], None),
    ],
    ids=["without-recovery", "recovered", "zero-fps", "exactly-one-fps",
         "29-seconds", "middle", "split-at-30-fps", "split-at-one-fps",
         "time-reset", "repeated-time", "missing-fps", "infinite-time"],
)
def test_cli_check_contiguous_low_fps(tmp_path, capsys, samples, evidence):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(
        "".join(f"11-11 12:00:00.000 123 124 I Unity : [DIAG] t={t}s fps={fps}\n" for t, fps in samples),
        encoding="utf-8",
    )

    assert main(["check", str(tmp_path)]) == int(evidence is not None)
    output = capsys.readouterr().out
    if evidence is None:
        assert output.startswith("VALID:")
    else:
        assert output.startswith("DO ODRZUCENIA:")
        assert f"[DIAG] {evidence}" in output


@pytest.mark.parametrize(
    ("times", "thermal", "gap", "interval"),
    [
        ([0, 5, 10, 15, 20, 25, 30], 0, None, "0..30"),
        ([0, 5, 10, 16, 21, 26, 31], 0, None, "0..31"),
        ([0, 5, 10, 17, 22, 27, 32], 0, "10..17", None),
        ([0, 5, 25, 30], 0, "5..25", None),
        ([0, 30], 0, "0..30", None),
        ([0, 30], 3, "0..30", None),
        ([0, *range(20, 51, 5)], 0, "0..20", "20..50"),
        ([*range(0, 31, 5), 50], 0, "30..50", "0..30"),
    ],
    ids=["nominal", "six-seconds", "seven-seconds", "twenty-seconds", "thirty-seconds",
         "thermal-in-gap", "interval-after-gap", "interval-before-gap"],
)
def test_cli_check_low_fps_gap(tmp_path, capsys, times, thermal, gap, interval):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(
        "\n".join(diag_line(t, temp=34, fps=0.5, thermal=thermal if t == times[-1] else 0)
                  for t in times),
        encoding="utf-8",
    )

    assert main(["check", str(tmp_path)]) == int(bool(thermal or interval))
    result = capsys.readouterr()
    assert result.err == ""
    reasons = [line for line in result.out.splitlines() if line.startswith("- ")]
    assert len(reasons) == int(bool(thermal)) + int(interval is not None)
    assert ("SEVERE+" in result.out) == bool(thermal)
    assert ("ekran wyłączony" in result.out) == (interval is not None)
    if interval:
        assert f"t={interval}s fps max=0.50" in result.out
    assert ("UNVERIFIED" in result.out) == (gap is not None)
    if gap:
        assert f"UNVERIFIED: ciągłość niskiego FPS w [DIAG] t={gap}s" in result.out


@pytest.mark.parametrize(
    ("fps_values", "bad_times", "screen_off"),
    [
        ([0.5] * 15 + [-1], [30], False),
        ([-1] * 16, list(range(0, 31, 2)), False),
        ([0.5] * 16 + [-1], [32], True),
        ([0.5] * 8 + [-1] + [0.5] * 8, [16], False),
    ],
    ids=["negative-at-30", "all-negative", "negative-after-full-interval", "negative-splits-interval"],
)
def test_cli_check_rejects_negative_fps(tmp_path, capsys, fps_values, bad_times, screen_off):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(
        "\n".join(diag_line(t * 2, fps=fps) for t, fps in enumerate(fps_values)),
        encoding="utf-8",
    )

    assert main(["check", str(tmp_path)]) == 1
    result = capsys.readouterr()
    assert result.out.count("- ujemny FPS w [DIAG]") == len(bad_times)
    assert [line.strip() for line in result.out.splitlines() if "fps=-1" in line] == [
        f"dowód: [DIAG] t={t}s fps=-1" for t in bad_times
    ]
    assert ("ekran wyłączony" in result.out) == screen_off
    if screen_off:
        assert "[DIAG] t=0..30s fps max=0.50" in result.out
    assert result.err == ""


def test_cli_check_keeps_independent_rejection_reasons_after_negative_fps(tmp_path, capsys):
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 10, start_t=0),
        diag_lines=["[DIAG] t=0.25s fps=-1.5", diag_line(2, fps=30, thermal=3)],
    )

    assert main(["check", str(d)]) == 1
    output = capsys.readouterr().out
    assert "ujemny FPS w [DIAG]" in output
    assert "[DIAG] t=0.25s fps=-1.5" in output
    assert "[DIAG] t=2s thermal=3" in output
    assert "brak klatek w frametimes.csv po warm-up" in output
    assert "ekran wyłączony" not in output


def test_quality_severe_thermal(tmp_path):
    lines = [diag_line(0, thermal=0), diag_line(50, thermal=3)]
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 100, start_t=5.0),
        diag_lines=lines,
        battery="  level: 80\n  temperature: 280\n",
    )
    q = check_run_quality(load_run_dir(d))
    assert not q.valid
    assert any("SEVERE" in r for r in q.reasons)


@pytest.mark.parametrize(("first", "second"), [(3, 0), (0, 3), (0, 0)])
def test_cli_check_rejects_duplicate_diag_thermal(tmp_path, capsys, first, second):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(
        "--------- beginning of main\n\n"
        f"{diag_line(0)}\n{diag_line(10, thermal=first)} thermal={second}\n",
        encoding="utf-8",
    )

    assert main(["check", str(tmp_path)]) == 2
    result = capsys.readouterr()
    assert result.out == ""
    assert result.err == f"BŁĄD parsowania: {log}: wiersz 4: [DIAG] powtórzone pole 'thermal'\n"


@pytest.mark.parametrize(
    "raw",
    ["1e999", "-1e999", "3x", "3.5", "3.0", "tekst", "", "3'", "'3'x", "-2", "2147483648", "9" * 5000],
    ids=["overflow", "negative-overflow", "suffix", "fraction", "decimal", "text",
         "empty", "stray-quote", "quoted-prefix", "negative", "outside-int32", "long-token"],
)
def test_cli_check_rejects_malformed_thermal(tmp_path, capsys, raw):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(f"[DIAG] t=50.25s thermal={raw} fps=30 temp=28.0C\n", encoding="utf-8")

    assert main(["check", str(tmp_path)]) == 1
    result = capsys.readouterr()
    assert result.out.startswith("DO ODRZUCENIA:")
    assert "niepoprawny status termiczny" in result.out
    assert f"[DIAG] t=50.25s thermal={raw!r}" in result.out
    assert "SEVERE" not in result.out
    assert result.err == ""


@pytest.mark.parametrize("thermal", ["thermal=0 ", "thermal=- ", "thermal=-1 ", ""])
def test_cli_check_accepts_healthy_or_missing_thermal(tmp_path, capsys, thermal):
    log = tmp_path / "diag-logcat.txt"
    log.write_text(f"[DIAG] t=50s {thermal}fps=30 temp=28.0C\n", encoding="utf-8")

    assert main(["check", str(tmp_path)]) == 0
    assert capsys.readouterr().out.startswith("VALID:")


@pytest.mark.parametrize("raw", ["3x", "1e999"])
def test_cli_check_keeps_real_severe_after_bad_thermal(tmp_path, capsys, raw):
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 100, start_t=5.0),
        diag_lines=[diag_line(0), diag_line(50, thermal=raw), diag_line(70, thermal=3)],
    )

    assert main(["check", str(d)]) == 1
    result = capsys.readouterr()
    assert f"[DIAG] t=50s thermal={raw!r}" in result.out
    assert result.out.count("SEVERE+") == 1
    assert "thermal status 3 (SEVERE+) od t=70 s" in result.out
    assert "dowód: [DIAG] t=70s thermal=3" in result.out
    assert result.err == ""

    analysis = analyze_diag_series(load_run_dir(d)["diags"])
    assert analysis.throttle_t_s == 70
    assert analysis.max_thermal_status == 3


def test_quality_valid_run(tmp_path):
    lines = [diag_line(t, temp=28.0, thermal=0, fps=30.0) for t in range(0, 91, 5)]
    d = write_run_dir(
        tmp_path / "r",
        make_rows([33.333] * 2700),
        diag_lines=lines,
        battery="  level: 80\n  temperature: 276\n",
    )
    q = check_run_quality(load_run_dir(d))
    assert q.valid
    assert q.reasons == []


@pytest.mark.parametrize(
    ("last_s", "exit_code"),
    [(1.0, 1), (5.0, 0), (5.1, 0), (None, 0)],
    ids=["before-warmup", "at-warmup", "after-warmup", "missing-csv"],
)
def test_cli_check_requires_frames_after_warmup_when_csv_exists(tmp_path, capsys, last_s, exit_code):
    if last_s is not None:
        (tmp_path / "frametimes.csv").write_text(
            "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab\n"
            "1,0,33,10,9,1,1,A\n"
            "2,0.5,33,10,9,1,1,A\n"
            f"3,{last_s},33,10,9,1,1,A\n",
            encoding="utf-8",
        )

    assert main(["check", str(tmp_path), "--warmup-s", "5"]) == exit_code
    output = capsys.readouterr().out
    if exit_code == 1:
        assert output.startswith("DO ODRZUCENIA:")
        assert "t_s >= 5 s: 0 klatek" in output
        assert "liczba wszystkich próbek = 3" in output
    else:
        assert output.startswith("VALID:")
