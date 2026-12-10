import json
from dataclasses import replace
from pathlib import Path

import numpy as np
import pytest
from matplotlib.figure import Figure

from perfgate.cli import main
from perfgate.metrics import campose_alternation
from perfgate.report import generate_report

from conftest import diag_line, make_rows, write_run_dir


def test_report_end_to_end(tmp_path):
    ft = [33.333] * 2000 + [50.1] * 20  # trochę klatek > 1.5x
    lines = [diag_line(t, temp=28.0 + t / 200.0, pss=850 + t / 20.0) for t in range(0, 91, 5)]
    d = write_run_dir(
        tmp_path / "run1",
        make_rows(ft),
        diag_lines=lines,
        battery="  level: 80\n  temperature: 370\n",
        thermal="Thermal Status: 0\n\tTemperature{mValue=30.0, mType=0, mName=AP, mStatus=0}\n",
        meminfo="        TOTAL   870000   736515\n",
    )
    out = tmp_path / "out"
    rp = generate_report(d, out_dir=out, warmup_s=0.0, target_fps=30)
    md = rp.read_text(encoding="utf-8")
    assert "Raport bramki wydajności" in md
    assert "VALID" in md
    assert "temperatura startowa z [DIAG]: t=0s temp=28.0C" in md
    assert "naprzemienność" in md
    assert "throttling: nie wykryto" in md
    for png in ("frametimes.png", "windows.png", "thermal_pss.png"):
        assert (out / png).exists() and (out / png).stat().st_size > 1000


def test_report_shows_unverified_low_fps_gap_on_valid_run(tmp_path):
    run = write_run_dir(
        tmp_path / "run",
        make_rows([33.333] * 100, start_t=5.0),
        diag_lines=[diag_line(t, fps=0.5) for t in (0, 30)],
    )
    report = generate_report(run, out_dir=tmp_path / "out", warmup_s=5.0, target_fps=30)
    markdown = report.read_text(encoding="utf-8")
    assert "**VALID**" in markdown
    assert "UNVERIFIED: ciągłość niskiego FPS w [DIAG] t=0..30s" in markdown
    assert "ekran wyłączony" not in markdown


@pytest.mark.parametrize("options,width,count", [
    ([], "10", 16),
    (["--window-s", "4"], "4", 22),
    (["--window-s", "4.25"], "4.25", 22),
    (["--window-s", "30"], "30", 0),
])
def test_cli_report_window_labels(tmp_path, monkeypatch, options, width, count):
    run = write_run_dir(tmp_path / "run", make_rows([32.0] * 800))
    out = tmp_path / "out"
    saved = []
    savefig = Figure.savefig

    def capture(figure, path, *args, **kwargs):
        if Path(path).name == "windows.png":
            saved.append(figure)
        return savefig(figure, path, *args, **kwargs)

    monkeypatch.setattr(Figure, "savefig", capture)
    assert main(["report", str(run), "--out", str(out), "--warmup-s", "0", *options]) == 0
    md = (out / "report.md").read_text(encoding="utf-8")
    assert f"## Okna przesuwne ({width} s, krok 1 s)" in md
    assert (out / "frametimes.png").exists()
    if not count:
        assert not saved
        assert not (out / "windows.png").exists()
        assert "windows.png" not in md
        assert "najgorsze okno" not in md
        return

    assert f"najgorsze okno wg p95: t=0–{width} s" in md
    assert (out / "windows.png").exists()
    (figure,) = saved
    ax, ax2 = figure.axes
    assert ax.get_title() == f"Okna przesuwne {width} s: p95 / FPS / naprzemienność"
    labels = [f"{metric} w oknie {width} s" for metric in ("p95", "FPS", "naprzemienność")]
    assert [item.get_text() for item in ax2.get_legend().get_texts()] == labels
    assert [len(line.get_xdata()) for axis in figure.axes for line in axis.lines] == [count] * 3


@pytest.mark.parametrize("samples,fraction,percentage", [
    ([], None, "n/a"),
    ([(0, 0), (24, 4)], None, "n/a"),
    ([(0, 0), (25, 4)], None, "n/a"),
    ([(0, 0), (25, 0), (26, 4)], None, "n/a"),
    ([(0, 0), (25, 0), (26, 4), (27, 0)], 1.0, "100.0 %"),
])
def test_report_with_short_camera_trace(tmp_path, samples, fraction, percentage):
    run = write_run_dir(tmp_path / "run", make_rows([33.333] * 901))
    trace = run / "diag" / "campose.csv"
    trace.parent.mkdir()
    trace.write_text(
        "t_s,head_x_mm\n" + "".join(f"{time},{offset}\n" for time, offset in samples),
        encoding="utf-8",
    )

    assert campose_alternation(trace) == {"head_x_mm": fraction}
    report = generate_report(run).read_text(encoding="utf-8")
    assert "Raport bramki wydajności" in report
    assert "| frame p95 |" in report
    assert f"| head_x_mm | {percentage} |" in report


def test_report_keeps_requested_fps_and_displays_active_fallback(tmp_path):
    d = write_run_dir(tmp_path / "fallback", make_rows([33.333] * 100))
    (d / "metrics.json").write_text(json.dumps({
        "serial": "fixture", "timestamp": "20261114-074426",
        "requestedFps": 60, "mirrorRendersPerFrame": {"mean": 1.75, "max": 2},
    }), encoding="utf-8")
    (d / "summary.json").write_text(json.dumps({
        "targetFps": 30, "capFallback": "thermal", "resolution": "2256x2504",
    }), encoding="utf-8")
    md = generate_report(d, warmup_s=0.0).read_text(encoding="utf-8")
    assert "Cel: 60 FPS = 16.667 ms/klatkę" in md
    assert "końcowy limit 30 FPS, fallback thermal, rozdzielczość gry 2256x2504" in md
    assert "rendery lusterek na klatkę, średnia / maksimum | 1.75 / 2" in md


def test_cli_report_and_check(tmp_path):
    d = write_run_dir(tmp_path / "run2", make_rows([33.333] * 500), battery="  level: 80\n  temperature: 276\n")
    assert main(["report", str(d), "--out", str(tmp_path / "rep"), "--warmup-s", "0"]) == 0
    assert (tmp_path / "rep" / "report.md").exists()
    assert main(["check", str(d)]) == 0
    d2 = write_run_dir(tmp_path / "run3", make_rows([33.333] * 500), battery="  level: 10\n  temperature: 276\n")
    assert main(["check", str(d2)]) == 1


def test_cli_compare(tmp_path):
    rng = np.random.default_rng(5)
    a = rng.normal(33.33, 0.2, 1500)
    b = rng.normal(36.0, 0.2, 1500)
    da = write_run_dir(tmp_path / "A", make_rows(list(a)))
    db = write_run_dir(tmp_path / "B", make_rows(list(b)))
    assert main(["compare", str(da), str(db), "--boot", "1000", "--warmup-s", "0"]) == 0


def _write_warmup_pair(tmp_path, warmup_a, warmup_b):
    rows = make_rows([80.0] * 50 + [16.0] * 20)
    rows = [replace(row, t_s=i / 10) for i, row in enumerate(rows)]
    paths = []
    for side, warmup in (("A", warmup_a), ("B", warmup_b)):
        path = write_run_dir(tmp_path / side, rows)
        (path / "metrics.json").write_text(
            json.dumps({
                "serial": "fixture",
                "timestamp": "fixture",
                "requestedFps": 60,
                "frameTime": {"warmupSeconds": warmup},
            }),
            encoding="utf-8",
        )
        paths.append(path)
    return paths


@pytest.mark.parametrize("warmup_a,warmup_b,override,empty_sides", [
    (7, 5, None, {"A": 7}),
    (5, 7, None, {"B": 7}),
    (7, 8, None, {"A": 7, "B": 8}),
    (5, 5, 7, {"A": 7, "B": 7}),
])
def test_cli_compare_rejects_empty_warmup_windows(
    tmp_path, capsys, monkeypatch, warmup_a, warmup_b, override, empty_sides,
):
    a, b = _write_warmup_pair(tmp_path, warmup_a, warmup_b)
    out = tmp_path / "compare.md"

    def unexpected_bootstrap(*args, **kwargs):
        pytest.fail("Wywołano bootstrap z pustym oknem po rozgrzewce")

    monkeypatch.setattr("perfgate.cli.compare_runs", unexpected_bootstrap)
    args = ["compare", str(a), str(b), "--out", str(out)]
    if override is not None:
        args += ["--warmup-s", str(override)]
    assert main(args) == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    errors = captured.err.splitlines()
    assert len(errors) == len(empty_sides)
    for line, (side, warmup) in zip(errors, empty_sides.items()):
        assert f"{side} ({tmp_path / side})" in line
        assert "brak klatek w oknie po rozgrzewce" in line
        assert f"t_s >= {float(warmup)} s" in line
    assert not out.exists()


@pytest.mark.parametrize("warmup_b,override", [(5, None), (6.9, None), (7, 5)])
def test_cli_compare_uses_warmup_including_boundary(tmp_path, capsys, warmup_b, override):
    a, b = _write_warmup_pair(tmp_path, 5, warmup_b)
    out = tmp_path / "compare.md"
    args = ["compare", str(a), str(b), "--boot", "32", "--out", str(out)]
    if override is not None:
        args += ["--warmup-s", str(override)]
    assert main(args) == 0
    captured = capsys.readouterr()
    assert captured.err == ""
    assert "| p50_ms | 16.000 | 16.000 |" in captured.out
    assert out.exists()


def _write_compare_run(path, target):
    run = write_run_dir(path, make_rows([32.0] * 800))
    (run / "metrics.json").write_text(
        json.dumps({"serial": "fixture", "timestamp": "fixture", "requestedFps": target}),
        encoding="utf-8",
    )
    return run


@pytest.mark.parametrize("target_a,target_b", [(30, 60), (60, 30)])
def test_cli_compare_rejects_different_targets_before_bootstrap(
    tmp_path, capsys, monkeypatch, target_a, target_b,
):
    a = _write_compare_run(tmp_path / "A", target_a)
    b = _write_compare_run(tmp_path / "B", target_b)
    out = tmp_path / "compare.md"

    def unexpected_bootstrap(*args, **kwargs):
        pytest.fail("Wywołano bootstrap dla różnych celów FPS")

    monkeypatch.setattr("perfgate.cli.compare_runs", unexpected_bootstrap)
    assert main(["compare", str(a), str(b), "--warmup-s", "0", "--out", str(out)]) == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    assert f"A ({a}): {target_a} FPS" in captured.err
    assert f"B ({b}): {target_b} FPS" in captured.err
    assert not out.exists()


@pytest.mark.parametrize("target,over,pacing,fallback_side", [
    (30, "0.000", "1.333", None),
    (60, "100.000", "15.333", None),
    (60, "100.000", "15.333", "A"),
    (60, "100.000", "15.333", "B"),
])
def test_cli_compare_uses_equal_requested_targets(tmp_path, capsys, target, over, pacing, fallback_side):
    a = _write_compare_run(tmp_path / "A", target)
    b = _write_compare_run(tmp_path / "B", target)
    if fallback_side:
        (tmp_path / fallback_side / "summary.json").write_text(
            json.dumps({"targetFps": 30, "capFallback": "thermal"}), encoding="utf-8",
        )
    out = tmp_path / "compare.md"

    assert main(["compare", str(a), str(b), "--warmup-s", "0", "--boot", "32", "--out", str(out)]) == 0
    captured = capsys.readouterr()
    assert captured.err == ""
    assert f"cel {target} FPS" in captured.out
    assert f"| over_1_5x_pct | {over} | {over} |" in captured.out
    assert f"| pacing_mad_ms | {pacing} | {pacing} |" in captured.out
    assert out.exists()


def test_cli_history(tmp_path):
    root = tmp_path / "hist"
    write_run_dir(root / "r1", make_rows([33.333] * 300))
    write_run_dir(root / "r2", make_rows([40.0] * 300))
    out = tmp_path / "hist.md"
    assert main(["history", str(root), "--out", str(out), "--warmup-s", "0"]) == 0
    txt = out.read_text(encoding="utf-8")
    assert "r1" in txt and "r2" in txt and "p95" in txt


def test_cli_unknown_column_exit_code(tmp_path):
    d = tmp_path / "bad"
    d.mkdir()
    (d / "frametimes.csv").write_text(
        "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab,extra\n1,0,33,0,0,0.75,0,,x\n",
        encoding="utf-8",
    )
    assert main(["report", str(d)]) == 2


@pytest.mark.parametrize("command", ["check", "compare"])
def test_cli_duplicate_frame_column_returns_only_error(tmp_path, capsys, command):
    valid = write_run_dir(tmp_path / "valid", make_rows([16.0, 16.0]))
    bad = tmp_path / "bad"
    bad.mkdir()
    path = bad / "frametimes.csv"
    path.write_text(
        "frame,t_s,frame_ms,cpu_main_ms,gpu_ms,render_scale,mirror_n,ab, frame_ms \n"
        "1,5,16,3,7,1,1,,80\n"
        "2,6,16,3,7,1,1,,80\n",
        encoding="utf-8",
    )
    comparison = tmp_path / "comparison.md"
    args = ["check", str(bad)] if command == "check" else [
        "compare", str(valid), str(bad), "--boot", "8", "--out", str(comparison),
    ]

    assert main(args) == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    assert f"{path}: powtórzona kolumna" in captured.err
    assert "frame_ms" in captured.err
    assert not comparison.exists()
