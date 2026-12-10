"""Próby B-287 na syntetycznych raportach playera, bez uruchamiania gry."""
import csv
import json
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from pc_metrics import report_input_hashes  # noqa: E402
from sweep.analyze import main  # noqa: E402


def make_report(root, point, tier="High", *, cfg=None, verdict="NO_BUDGET",
                tris=1, draws=1, frame=10, fps=1000, vsync=0, measured_tier=None,
                cpu=8, invalid_reasons=()):
    folder = root / "runs" / f"{point}__{cfg or f'unc-{tier}'}"
    folder.mkdir(parents=True)
    data = {
        "display": {
            "qualityName": measured_tier or tier,
            "targetFrameRate": fps,
            "vSyncCount": vsync,
            "width": 1920,
            "height": 1080,
        },
        "verdict": verdict,
        "invalid_reasons": list(invalid_reasons),
        "metrics": {
            "frame_ms": {"p50": frame, "p95": frame, "p99": frame},
            "cpu_main_ms": {"p50": cpu},
            "draw_calls": {"p50": draws * 1000, "p95": draws * 1000},
            "tris": {"p50": tris * 1_000_000, "p95": tris * 1_000_000},
        },
    }
    (folder / "pc-report.json").write_text(json.dumps(data), encoding="utf-8")
    (folder / "pc-metrics-meta.json").write_text(
        json.dumps({"timestamp": "20261117-062000"}), encoding="utf-8"
    )


def populate(root):
    # High: the original failure, including one invalid row and rank two before filtering.
    for i in range(3):
        make_report(root, f"line-{i}", tris=1 + i, draws=1 + i, frame=10 + i,
                    verdict="INVALID" if i == 1 else "NO_BUDGET")

    # Low: five eligible rows, including a valid run over its performance budget.
    for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2), (3, 4), (4, 3)]):
        make_report(root, f"grid-{i}", "Low", tris=tris, draws=draws,
                    frame=2 + 3 * tris + 4 * draws,
                    verdict=["NO_BUDGET", "PASS", "FAIL"][i % 3],
                    cpu=None if i == 0 else 8)

    # Medium: sufficient observations to attempt a fit, but no independent predictors.
    for i in range(3):
        make_report(root, f"collinear-{i}", "Medium", tris=1 + i, draws=2 + i)
    # Ultra deliberately absent.


def read_fit(path):
    def invalid_constant(value):
        pytest.fail(f"Not valid JSON: {value}")
    return json.loads((path / "fit.json").read_text(encoding="utf-8"),
                      parse_constant=invalid_constant)


@pytest.mark.parametrize(("scenario", "api_status", "reason"), [
    ("same_family", "CONSISTENT", None),
    ("mixed_last", "MIXED", "mixed_graphics_api"),
    ("mixed_first", "MIXED", "mixed_graphics_api"),
    ("missing", "UNVERIFIED", None),
    ("report_only", "CONSISTENT", None),
    ("run_only", "CONSISTENT", None),
    ("disagreement", "MISMATCH", "graphics_api_metadata_mismatch"),
])
def test_sweep_graphics_api(tmp_path, scenario, api_status, reason):
    root = tmp_path / "series"
    d3d11 = "Direct3D 11.0 [level 11.1]"
    d3d12 = "Direct3D 12 [level 12.1]"
    expected_apis = []
    for point, tris, draws in [("a", 1, 1), ("b", 2, 1), ("c", 1, 2), ("d", 3, 2)]:
        mixed = (scenario, point) in {("mixed_last", "d"), ("mixed_first", "a")}
        frame = 2 + 3 * tris + 4 * draws
        make_report(root, point, tris=tris, draws=draws, frame=frame + 12 if mixed else frame)
        folder = root / "runs" / f"{point}__unc-High"
        report_path = folder / "pc-report.json"
        report = json.loads(report_path.read_text(encoding="utf-8"))
        report_api, run_api = (d3d12, d3d12) if mixed else (d3d11, " direct3d 11 ")
        if point == "d":
            if scenario == "missing":
                report_api = run_api = None
            elif scenario == "report_only":
                run_api = None
            elif scenario == "run_only":
                report_api = None
            elif scenario == "disagreement":
                run_api = d3d12
        if report_api is not None:
            report["system"] = {"graphicsApi": report_api}
        report_path.write_text(json.dumps(report), encoding="utf-8")
        if run_api is not None:
            (folder / "run.json").write_text(json.dumps({"system": {"graphicsApi": run_api}}), encoding="utf-8")
        expected_apis.append((report_api or (run_api or "UNVERIFIED").strip(),
                              (run_api or "UNVERIFIED").strip()))
    (root / "contention.json").write_text('{"windows": []}', encoding="utf-8")

    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), str(root)],
                            capture_output=True, encoding="utf-8", check=False)
    assert result.returncode == (2 if reason else 0), result.stderr
    with (root / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert [(row["graphics_api"], row["graphics_api_run"]) for row in rows] == expected_apis
    assert f"Graphics API: {api_status}" in result.stdout
    if reason:
        d3d12_point = "a" if scenario == "mixed_first" else "d"
        assert f"Graphics API group (D3D12): {d3d12_point}__unc-High" in result.stdout
        assert "Graphics API group (D3D11):" in result.stdout
    if scenario == "missing":
        assert "UNVERIFIED graphics API runs: d__unc-High" in result.stdout
    if scenario == "disagreement":
        assert f"d__unc-High: pc-report*.json={d3d11!r}, run.json={d3d12!r}" in result.stdout

    fit = read_fit(root)["High"]
    for model in (fit, fit["without_contention_filter"]):
        assert model["graphics_api_status"] == api_status
        assert model["reason"] == reason
        assert model["candidates"] == 4
        if reason:
            assert (model["n"], model["rank"], model["frame_ms"]) == (0, 0, None)
            assert model["excluded_by_reason"] == {reason: 4}
        else:
            assert (model["n"], model["rank"]) == (4, 3)
            assert [model["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])


@pytest.mark.parametrize(("width", "height", "frame", "status"), [
    (1920, 1080, 16, "VERIFIED"),
    (1280, 720, 16, "MISMATCH"),
    (1280, 720, 8, "MISMATCH"),
    (1280, 1080, 16, "MISMATCH"),
    (1920, 720, 16, "MISMATCH"),
    (None, 720, 16, "MISMATCH"),
    (None, None, 16, "UNVERIFIED"),
    (1920, None, 16, "UNVERIFIED"),
])
def test_sweep_resolution_contract(tmp_path, width, height, frame, status):
    root = tmp_path / "series"
    for point, tris, draws in [("a", 1, 1), ("b", 2, 1), ("c", 1, 2), ("d", 2, 2)]:
        make_report(root, point, tris=tris, draws=draws,
                    frame=frame if point == "d" else 2 + 3 * tris + 4 * draws)
    report = root / "runs" / "d__unc-High" / "pc-report.json"
    data = json.loads(report.read_text(encoding="utf-8"))
    for key, value in (("width", width), ("height", height)):
        if value is None:
            del data["display"][key]
        else:
            data["display"][key] = value
    report.write_text(json.dumps(data), encoding="utf-8")
    (root / "contention.json").write_text('{"windows": []}', encoding="utf-8")

    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), str(root)],
                            capture_output=True, encoding="utf-8", check=False)

    mismatch = status == "MISMATCH"
    assert result.returncode == (2 if mismatch else 0), result.stderr
    with (root / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert rows[-1]["frame_p50"] == str(frame)
    assert rows[-1]["resolution_status"] == status
    assert rows[-1]["fit_exclusion"] == ("resolution_mismatch" if mismatch else "")
    assert rows[-1]["width"] == (str(width) if width is not None else "")
    assert rows[-1]["height"] == (str(height) if height is not None else "")
    details = f"d__unc-High: observed width={width}, height={height}; expected width=1920, height=1080"
    if mismatch:
        assert details in result.stderr
        assert "resolution_mismatch" in result.stderr
    else:
        assert not result.stderr
    if status == "UNVERIFIED":
        assert f"Resolution UNVERIFIED: {details}" in result.stdout
        assert "descriptive analysis" in result.stdout

    fit = read_fit(root)["High"]
    for model in (fit, fit["without_contention_filter"]):
        assert (model["candidates"], model["n"], model["rank"]) == (4, 3 if mismatch else 4, 3)
        assert model["excluded_by_reason"] == ({"resolution_mismatch": 1} if mismatch else {})
        assert model["unverified_resolution"] == (1 if status == "UNVERIFIED" else 0)
        assert [model["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])


@pytest.mark.parametrize("third_name", [
    "valid-2__unc-High",
    "valid-2",
    "valid-2__unc-High__extra",
    "__unc-High",
    "valid-2__",
    " __unc-High",
])
def test_sweep_cli_writes_fresh_outputs_for_valid_names(tmp_path, third_name):
    root = tmp_path / "series"
    for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2)]):
        make_report(root, f"valid-{i}", tris=tris, draws=draws, frame=2 + 3 * tris + 4 * draws)
    third = root / "runs" / "valid-2__unc-High"
    valid_name = third.name == third_name
    if not valid_name:
        third.rename(third.with_name(third_name))
    (root / "runs" / "no-report").mkdir()
    for product in ("summary.csv", "fit.json"):
        (root / product).write_text("stale output", encoding="utf-8")

    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), root.name],
                            cwd=tmp_path, capture_output=True, encoding="utf-8", check=False)

    assert result.returncode == (0 if valid_name else 2), result.stderr
    if valid_name:
        assert not result.stderr
    else:
        assert str(root / "runs" / third_name) in result.stderr
        assert "<point>__<cfg>" in result.stderr
        assert "no-report" not in result.stderr
    count = 3 if valid_name else 2
    with (root / "summary.csv").open(newline="", encoding="utf-8") as file:
        assert [row["point"] for row in csv.DictReader(file)] == [f"valid-{i}" for i in range(count)]
    high = read_fit(root)["High"]
    assert (high["candidates"], high["n"]) == (count, count)
    assert high["reason"] == (None if valid_name else "insufficient_samples")


@pytest.mark.parametrize(("metadata", "diagnostic"), [
    (None, "FileNotFoundError"),
    ('{"timestamp":', "JSONDecodeError"),
    ("[]", "expected a JSON object"),
    ("{}", "timestamp"),
    ('{"timestamp":"20261131-062000"}', "ValueError"),
])
@pytest.mark.parametrize("valid_count", [2, 3])
def test_sweep_excludes_unusable_metadata(tmp_path, capsys, metadata, diagnostic, valid_count):
    for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2)][:valid_count]):
        make_report(tmp_path, f"valid-{i}", tris=tris, draws=draws, frame=2 + 3 * tris + 4 * draws)
    make_report(tmp_path, "rejected")
    meta = tmp_path / "runs" / "rejected__unc-High" / "pc-metrics-meta.json"
    if metadata is None:
        meta.unlink()
    else:
        meta.write_text(metadata, encoding="utf-8")

    main(tmp_path)

    output = capsys.readouterr()
    assert str(meta) in output.err
    assert diagnostic in output.err
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert {row["point"] for row in rows if not row["fit_exclusion"]} == {
        f"valid-{i}" for i in range(valid_count)
    }
    rejected, = [row for row in rows if row["fit_exclusion"]]
    assert (rejected["point"], rejected["fit_exclusion"], rejected["frame_p50"]) == (
        "rejected", "invalid_metadata", "",
    )
    fit = read_fit(tmp_path)["High"]
    assert (fit["candidates"], fit["n"], fit["rank"], fit["excluded"]) == (
        valid_count + 1, valid_count, valid_count, 1,
    )
    assert fit["excluded_by_reason"] == {"invalid_metadata": 1}
    if valid_count == 3:
        assert fit["status"] == "fitted"
        assert [fit["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])
    else:
        assert fit["reason"] == "insufficient_samples"
        assert fit["frame_ms"] is None


@pytest.mark.parametrize(("payload", "diagnostic"), [
    (b'{"metrics":', "JSONDecodeError"),
    (bytes([255]), "UnicodeDecodeError"),
    (b"[]", "expected a JSON object"),
    (b'{"display":[]}', "display: expected a JSON object"),
    (b'{"metrics":"bad"}', "metrics: expected a JSON object"),
    (b'{"metrics":{"frame_ms":[1]}}', "metrics.frame_ms: expected a JSON object"),
    (b'{"metrics":{"process":false}}', "metrics.process: expected a JSON object"),
    (b'{"metrics":{"process":{"gpu_dedicated_mb":1}}}', "metrics.process.gpu_dedicated_mb: expected a JSON object"),
])
@pytest.mark.parametrize("valid_count", [2, 3])
def test_sweep_excludes_unusable_report(tmp_path, capsys, payload, diagnostic, valid_count):
    for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2)][:valid_count]):
        make_report(tmp_path, f"valid-{i}", tris=tris, draws=draws, frame=2 + 3 * tris + 4 * draws)
    make_report(tmp_path, "rejected")
    path = tmp_path / "runs" / "rejected__unc-High" / "pc-report.json"
    path.write_bytes(payload)

    main(tmp_path)

    output = capsys.readouterr()
    assert str(path) in output.err
    assert diagnostic in output.err
    assert "invalid_report" in output.out
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert len(rows) == valid_count + 1
    rejected, = [row for row in rows if row["fit_exclusion"]]
    assert (rejected["point"], rejected["fit_exclusion"], rejected["frame_p50"]) == (
        "rejected", "invalid_report", "",
    )
    assert rejected["start"] == "2026-11-17 06:20:00"
    fit = read_fit(tmp_path)["High"]
    assert (fit["candidates"], fit["n"], fit["rank"]) == (valid_count + 1, valid_count, valid_count)
    assert fit["excluded_by_reason"] == {"invalid_report": 1}
    if valid_count == 3:
        assert fit["status"] == "fitted"
        assert [fit["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])
    else:
        assert (fit["status"], fit["reason"], fit["frame_ms"]) == ("not_fitted", "insufficient_samples", None)


@pytest.mark.parametrize(("scenario", "expected_p50", "expected_verdict", "diagnostic"), [
    ("matching", "16", "FAIL", ""),
    ("swapped", "16", "PASS", "frames.csv, pc-metrics-meta.json"),
    ("malformed", "16", "PASS", "JSONDecodeError"),
    ("missing_key", "16", "PASS", "memory.csv"),
    ("missing_original", "", "", "FileNotFoundError"),
    ("legacy_with_current", "", "", "expected an object with input hashes"),
    ("changed_trace", "", "", "frames.csv"),
    ("legacy_only", "16", "PASS", ""),
    ("changed_trace_original_only", "", "", "frames.csv"),
])
def test_sweep_binds_assessment_to_run(tmp_path, capsys, scenario, expected_p50, expected_verdict, diagnostic):
    for point, tris, draws in [("a", 1, 1), ("b", 2, 1), ("c", 1, 2), ("d", 2, 2)]:
        make_report(tmp_path, point, tris=tris, draws=draws, frame=2 + 3 * tris + 4 * draws, verdict="PASS")
    folder = tmp_path / "runs" / "d__unc-High"
    frames = folder / "frames.csv"
    frames.write_text("frame_ms\n16\n", encoding="utf-8")
    original_path = folder / "pc-report.json"
    original = json.loads(original_path.read_bytes())
    if scenario not in ("legacy_with_current", "legacy_only"):
        original["inputs_sha256"] = report_input_hashes(folder)
        original_path.write_text(json.dumps(original), encoding="utf-8")

    current = dict(original, verdict="FAIL", inputs_sha256=report_input_hashes(folder))
    if scenario in ("swapped", "missing_original", "legacy_with_current"):
        other = tmp_path / "other"
        other.mkdir()
        (other / frames.name).write_text("frame_ms\n40\n", encoding="utf-8")
        (other / "pc-metrics-meta.json").write_text('{"timestamp":"20261117-062100"}', encoding="utf-8")
        current["inputs_sha256"] = report_input_hashes(other)
        current["metrics"] = dict(original["metrics"], frame_ms={"p50": 40})
    elif scenario == "missing_key":
        del current["inputs_sha256"]["memory.csv"]
    if scenario not in ("legacy_only", "changed_trace_original_only"):
        payload = "{" if scenario == "malformed" else json.dumps(current)
        (folder / "pc-report-current.json").write_text(payload, encoding="utf-8")
    if scenario == "missing_original":
        original_path.unlink()
    if scenario in ("changed_trace", "changed_trace_original_only"):
        frames.write_text("frame_ms\n40\n", encoding="utf-8")

    main(tmp_path)

    errors = capsys.readouterr().err
    if diagnostic:
        assert "d__unc-High" in errors and diagnostic in errors
    else:
        assert not errors
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        row = next(row for row in csv.DictReader(file) if row["point"] == "d")
    assert (row["frame_p50"], row["verdict"], row["fit_exclusion"]) == (
        expected_p50, expected_verdict, "" if expected_p50 else "invalid_report",
    )
    fit = read_fit(tmp_path)["High"]
    assert fit["n"] == (4 if expected_p50 else 3)
    assert [fit["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])


@pytest.mark.parametrize(("field", "original_value", "repeated_member"), [
    ("metrics.frame_ms.p50", "16", '"p50": 16, "p50": 8'),
    ("metrics.frame_ms.p50", "16", '"p50": 8, "p50": 16'),
    ("metrics.frame_ms.p50", "16", r'"p50": 16, "p\u00350": 16'),
    ("metrics.frame_ms", '{"p50": 16, "p95": 16, "p99": 16}',
     '"frame_ms": null, "frame_ms": {"p50": 16, "p95": 16, "p99": 16}'),
])
@pytest.mark.parametrize("current", [False, True], ids=["original-only", "current-with-fallback"])
def test_sweep_rejects_duplicate_frame_median(tmp_path, capsys, field, original_value,
                                             repeated_member, current):
    for point, tris, draws in [("a", 1, 1), ("b", 2, 1), ("c", 1, 2), ("d", 2, 2)]:
        make_report(tmp_path, point, tris=tris, draws=draws, frame=2 + 3 * tris + 4 * draws,
                    verdict="PASS")
    folder = tmp_path / "runs" / "d__unc-High"
    original = folder / "pc-report.json"
    (folder / "frames.csv").write_text("frame_ms\n16\n", encoding="utf-8")
    report = json.loads(original.read_bytes())
    report["inputs_sha256"] = report_input_hashes(folder)
    original.write_text(json.dumps(report), encoding="utf-8")

    assert main(tmp_path, []) == 0
    summary = tmp_path / "summary.csv"
    with summary.open(newline="", encoding="utf-8") as file:
        control = list(csv.DictReader(file))
    control_fit = read_fit(tmp_path)["High"]
    assert (control_fit["n"], control_fit["rank"]) == (4, 3)
    assert capsys.readouterr().err == ""
    for product in (summary, tmp_path / "fit.json"):
        product.write_text("stale output", encoding="utf-8")

    path = folder / "pc-report-current.json" if current else original
    if current:
        report["verdict"] = "FAIL"
    key = field.split(".")[-1]
    needle = f'"{key}": {original_value}'
    raw = json.dumps(report)
    assert raw.count(needle) == 1
    path.write_text(raw.replace(needle, repeated_member), encoding="utf-8")

    assert main(tmp_path, []) == 0
    errors = capsys.readouterr().err
    assert str(path) in errors
    assert f"duplicate field {field!r}" in errors
    with summary.open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == ["a", "b", "c", "d"]
    if current:
        assert rows == control
    else:
        assert rows[:3] == control[:3]
        assert rows[-1]["fit_exclusion"] == "invalid_report"
        assert rows[-1]["frame_p50"] == ""

    high = read_fit(tmp_path)["High"]
    for fit in (high, high["without_contention_filter"]):
        assert (fit["candidates"], fit["n"], fit["rank"]) == (4, 4 if current else 3, 3)
        assert fit["excluded_by_reason"] == ({} if current else {"invalid_report": 1})
        assert [fit["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])


def test_sweep_full_rank_short_collinear_and_missing(tmp_path):
    populate(tmp_path)
    main(tmp_path)
    fits = read_fit(tmp_path)

    low = fits["Low"]
    assert (low["status"], low["n"], low["rank"], low["excluded"]) == ("fitted", 5, 3, 0)
    assert low["frame_ms"]["a"] == pytest.approx(2)
    assert low["frame_ms"]["b_per_Mtris"] == pytest.approx(3)
    assert low["frame_ms"]["c_per_kdraws"] == pytest.approx(4)
    assert low["frame_ms"]["rmse"] == pytest.approx(0)
    assert low["cpu_share"] == pytest.approx((8 / 26 + 8 / 13) / 2)
    assert 0 < low["frame_ms"]["bootstrap_full_rank"] < 2000
    assert low["frame_ms"]["ci90"]["a"] == pytest.approx([2, 2])

    assert fits["High"]["excluded_by_reason"] == {"invalid_verdict": 1}
    for tier, reason, n, rank, excluded in [
        ("High", "insufficient_samples", 2, 2, 1),
        ("Medium", "rank_deficient", 3, 2, 0),
        ("Ultra", "no_candidates", 0, 0, 0),
    ]:
        fit = fits[tier]
        assert (fit["status"], fit["reason"], fit["n"], fit["rank"], fit["excluded"]) == (
            "not_fitted", reason, n, rank, excluded,
        )
        assert fit["frame_ms"] is None
        assert fit["frame_vs_tris_only"] is None
        assert fit["frame_vs_draws_only"] is None


def test_sweep_exclusions_and_minimal_full_rank_fit(tmp_path):
    for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2)]):
        make_report(tmp_path, f"valid-{i}", tris=tris, draws=draws)
    make_report(tmp_path, "tier", measured_tier="Ultra")
    make_report(tmp_path, "fps", fps=60)
    make_report(tmp_path, "no-vsync", vsync=None)
    make_report(tmp_path, "vsync", vsync=1)
    make_report(tmp_path, "incomplete", verdict="INCOMPLETE")
    make_report(tmp_path, "invalid-reasons", invalid_reasons=["focus lost"])
    make_report(tmp_path, "nan", tris=float("nan"))
    make_report(tmp_path, "zero", frame=0)
    make_report(tmp_path, "missing-metric", frame=None)
    make_report(tmp_path, "capped", cfg="zal-High-60", fps=60)

    main(tmp_path)
    fit = read_fit(tmp_path)["High"]
    assert (fit["status"], fit["candidates"], fit["n"], fit["excluded"]) == ("fitted", 12, 3, 9)
    assert fit["excluded_by_reason"] == {
        "tier_mismatch": 1, "uncapped_context": 3, "invalid_verdict": 2, "invalid_metrics": 3,
    }
    assert fit["frame_ms"]["ci90"] is None
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert len(rows) == 13
    assert next(row for row in rows if row["point"] == "missing-metric")["fit_exclusion"] == "invalid_metrics"


def test_sweep_with_no_reports(tmp_path):
    (tmp_path / "runs").mkdir()
    main(tmp_path)
    assert all(fit["reason"] == "no_candidates" for fit in read_fit(tmp_path).values())


def test_fit_without_contention_and_coefficient_impact(tmp_path):
    points = [(1, 1), (2, 1), (1, 2), (3, 4), (4, 3)]
    for i, (tris, draws) in enumerate(points):
        point = f"point-{i}"
        make_report(tmp_path, point, tris=tris, draws=draws,
                    frame=2 + 3 * tris + 4 * draws + (40 if i == 3 else 0))
        if i < 4:
            data = {"recording": {"windowStartUtc": f"2026-11-17T01:0{i}:00Z", "windowElapsed_s": 50},
                    "options": {"warmupSeconds": 5}}
            run = tmp_path / "runs" / f"{point}__unc-High" / "run.json"
            run.write_text(json.dumps(data), encoding="utf-8")
    start = datetime.fromisoformat("2026-11-17T01:03:20Z")
    end = datetime.fromisoformat("2026-11-17T01:04:00Z")
    main(tmp_path, [(start, end, "build")])

    fit = read_fit(tmp_path)["High"]
    assert fit["n"] == 3
    assert fit["excluded_by_reason"] == {"contended": 1, "unknown_contention": 1}
    baseline = fit["without_contention_filter"]
    assert baseline["n"] == 5
    for key, expected in (("a", 2), ("b_per_Mtris", 3), ("c_per_kdraws", 4)):
        assert fit["frame_ms"][key] == pytest.approx(expected)
        assert fit["coefficient_delta"][key] == pytest.approx(expected - baseline["frame_ms"][key])
    assert abs(fit["coefficient_delta"]["c_per_kdraws"]) > 1


IDENTITY_A = {"exeSha256": "a" * 64, "contentHash": "b" * 12, "buildGitSha": "c" * 10}
IDENTITY_B = {"exeSha256": "d" * 64, "contentHash": "e" * 12, "buildGitSha": "f" * 10}


def identity_series(root, changes, *, last_delay=0, unknown=None, machines=None):
    for point, tris, draws in [("a", 1, 1), ("b", 3, 1), ("c", 1, 2), ("d", 3, 2)]:
        frame = 2 + 3 * tris + 4 * draws + (last_delay if point == "d" else 0)
        make_report(root, point, tris=tris, draws=draws, frame=frame)
        folder = root / "runs" / f"{point}__unc-High"
        identity = {} if point == unknown else dict(IDENTITY_A)
        if point == "d":
            identity.update(changes)
        meta = dict(timestamp="20261117-062000", **identity)
        if machines is not None and point in machines:
            meta["machine"] = machines[point]
        (folder / "pc-metrics-meta.json").write_text(json.dumps(meta), encoding="utf-8")
        (folder / "frames.csv").write_text(f"frame_ms\n{frame}\n", encoding="utf-8")
        report_path = folder / "pc-report.json"
        report = json.loads(report_path.read_bytes())
        report["inputs_sha256"] = report_input_hashes(folder)
        report_path.write_text(json.dumps(report), encoding="utf-8")
        if point == "d":
            current = dict(report, verdict="PASS")
            (folder / "pc-report-current.json").write_text(json.dumps(current), encoding="utf-8")


@pytest.mark.parametrize(("changes", "delay", "unknown"), [
    ({}, 0, None),
    (IDENTITY_B, 0, None),
    (IDENTITY_B, 12, None),
    *[({field: value}, 0, None) for field, value in IDENTITY_B.items()],
    (IDENTITY_B, 12, "c"),
    ({**IDENTITY_B, "contentHash": None, "buildGitSha": None}, 0, "c"),
])
def test_sweep_cli_player_identity(tmp_path, changes, delay, unknown):
    identity_series(tmp_path, changes, last_delay=delay, unknown=unknown)
    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), str(tmp_path)],
                            capture_output=True, encoding="utf-8", check=False)

    assert result.returncode == (2 if changes else 0), result.stdout
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == ["a", "b", "c", "d"]
    assert rows[-1]["verdict"] == "PASS"
    assert float(rows[-1]["frame_p50"]) == 19 + delay
    for field in IDENTITY_A:
        assert rows[-1][field] == (changes.get(field, IDENTITY_A[field]) or "UNVERIFIED")
        if unknown:
            assert rows[2][field] == "UNVERIFIED"
    high = read_fit(tmp_path)["High"]
    assert high["candidates"] == 4
    if changes:
        fields = ", ".join(field for field in IDENTITY_A if changes.get(field))
        assert f"Conflicting fields: {fields}\n" in result.stdout
        assert "a__unc-High" in result.stdout and "d__unc-High" in result.stdout
        assert "Player identity group 2" in result.stdout
        assert (high["status"], high["reason"], high["n"]) == ("not_fitted", "mixed_player_identity", 0)
        assert all(high[field] is None for field in ("frame_ms", "frame_vs_tris_only", "frame_vs_draws_only"))
        if unknown:
            assert "UNVERIFIED runs: c__unc-High" in result.stdout
    else:
        assert high["identity_status"] == "CONSISTENT"
        assert (high["n"], high["rank"]) == (4, 3)
        assert [high["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])


@pytest.mark.parametrize("changes", [{}, IDENTITY_B])
def test_sweep_player_identity_with_contention(tmp_path, capsys, changes):
    identity_series(tmp_path, changes, last_delay=12)
    for i, point in enumerate("abcd"):
        folder = tmp_path / "runs" / f"{point}__unc-High"
        run = dict(recording=dict(windowStartUtc=f"2026-11-17T01:0{i}:00Z", windowElapsed_s=50),
                   options=dict(warmupSeconds=5))
        (folder / "run.json").write_text(json.dumps(run), encoding="utf-8")
        for path in folder.glob("pc-report*.json"):
            report = json.loads(path.read_bytes())
            report["inputs_sha256"] = report_input_hashes(folder)
            path.write_text(json.dumps(report), encoding="utf-8")
    bounds = [datetime.fromisoformat(value) for value in ("2026-11-17T01:03:20Z", "2026-11-17T01:04:00Z")]

    assert main(tmp_path, [(*bounds, "build")]) == (2 if changes else 0)
    assert not capsys.readouterr().err
    high = read_fit(tmp_path)["High"]
    baseline = high["without_contention_filter"]
    assert high["excluded_by_reason"]["contended"] == 1
    if changes:
        assert high["reason"] == baseline["reason"] == "mixed_player_identity"
        assert (high["n"], baseline["n"]) == (0, 0)
        assert high["coefficient_delta"] is None
    else:
        assert (high["n"], baseline["n"]) == (3, 4)
        assert high["frame_ms"]["a"] == pytest.approx(2)
        assert baseline["frame_ms"]["a"] == pytest.approx(-10)


def test_sweep_player_identity_legacy_descriptive_fit(tmp_path, capsys):
    populate(tmp_path)

    assert main(tmp_path) == 0
    assert "Player identity: UNVERIFIED" in capsys.readouterr().out
    low = read_fit(tmp_path)["Low"]
    assert low["identity_status"] == "UNVERIFIED"
    assert (low["status"], low["n"], low["rank"]) == ("fitted", 5, 3)


@pytest.mark.parametrize("hashed_report", [False, True], ids=["archive", "matched-inputs"])
@pytest.mark.parametrize("field", IDENTITY_A)
@pytest.mark.parametrize("variant", ["other-first", "other-last", "same-value", "escaped-key"])
def test_sweep_rejects_repeated_player_identity(tmp_path, capsys, hashed_report, field, variant):
    identity_series(tmp_path, {}, machines=dict.fromkeys("abcd", "host-a"))
    folder = tmp_path / "runs" / "d__unc-High"
    meta = folder / "pc-metrics-meta.json"
    original_field = f'{json.dumps(field)}: {json.dumps(IDENTITY_A[field])}'
    other_field = f'{json.dumps(field)}: {json.dumps(IDENTITY_B[field])}'
    escaped_field = r'"\u%04x%s": %s' % (ord(field[0]), field[1:], json.dumps(IDENTITY_B[field]))
    fields = {
        "other-first": (other_field, original_field),
        "other-last": (original_field, other_field),
        "same-value": (original_field, original_field),
        "escaped-key": (escaped_field, original_field),
    }
    meta.write_text(meta.read_text(encoding="utf-8").replace(original_field, ", ".join(fields[variant])),
                    encoding="utf-8-sig")
    current_report = folder / "pc-report-current.json"
    original_report = folder / "pc-report.json"
    if hashed_report:
        report = json.loads(current_report.read_bytes())
        report["inputs_sha256"] = report_input_hashes(folder)
        current_report.write_text(json.dumps(report), encoding="utf-8")
    else:
        current_report.unlink()
        report = json.loads(original_report.read_bytes())
        del report["inputs_sha256"]
        original_report.write_text(json.dumps(report), encoding="utf-8")
    source_reports = {path: path.read_bytes() for path in folder.glob("pc-report*.json")}

    assert main(tmp_path, []) == 2
    result = capsys.readouterr()
    assert result.err.splitlines() == [f"Excluded run: {meta}: duplicate field {field!r}"]
    assert "Player identity: INVALID" in result.out
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert rows[-1]["fit_exclusion"] == "ambiguous_player_identity"
    assert rows[-1][field] == "UNVERIFIED"
    assert all(rows[-1][key] == value for key, value in IDENTITY_A.items() if key != field)
    assert rows[-1]["verdict"] == ("PASS" if hashed_report else "NO_BUDGET")
    assert all(path.read_bytes() == data for path, data in source_reports.items())
    high = read_fit(tmp_path)["High"]
    for model in (high, high["without_contention_filter"]):
        assert model["identity_status"] == "INVALID"
        assert model["machine_status"] == "CONSISTENT"
        assert (model["status"], model["reason"]) == ("not_fitted", "ambiguous_player_identity")
        assert (model["candidates"], model["n"], model["rank"]) == (4, 0, 0)
        assert model["excluded_by_reason"] == {"ambiguous_player_identity": 4}
        assert all(model[key] is None for key in ("frame_ms", "frame_vs_tris_only", "frame_vs_draws_only"))
    assert high["coefficient_delta"] is None


@pytest.mark.parametrize("repeat_machine", [False, True])
def test_sweep_repeated_player_identity_in_capped_run(tmp_path, capsys, repeat_machine):
    identity_series(tmp_path, {}, machines=dict.fromkeys("abcd", "host-a"))
    make_report(tmp_path, "e", cfg="cap-High", fps=60)
    meta = tmp_path / "runs" / "e__cap-High" / "pc-metrics-meta.json"
    raw = json.dumps(dict(timestamp="20261117-062000", machine="host-a", **IDENTITY_A))
    repeated = f', "exeSha256": {json.dumps(IDENTITY_A["exeSha256"])}'
    if repeat_machine:
        repeated += ', "machine": "host-a"'
    meta.write_text(raw[:-1] + repeated + "}", encoding="utf-8")

    assert main(tmp_path, []) == 2
    result = capsys.readouterr()
    assert f"Excluded run: {meta}: duplicate field 'exeSha256'" in result.err
    if repeat_machine:
        assert f"Excluded run: {meta}: duplicate field 'machine'" in result.err
    high = read_fit(tmp_path)["High"]
    expected_reason = "ambiguous_machine_identity" if repeat_machine else "ambiguous_player_identity"
    for model in (high, high["without_contention_filter"]):
        assert model["identity_status"] == "INVALID"
        assert model["machine_status"] == ("INVALID" if repeat_machine else "CONSISTENT")
        assert model["reason"] == expected_reason
        assert (model["candidates"], model["n"], model["rank"]) == (4, 0, 0)
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert len(rows) == 5
    assert (rows[-1]["point"], rows[-1]["cfg"], rows[-1]["fit_exclusion"]) == ("e", "cap-High", expected_reason)


@pytest.mark.parametrize(("machines", "delay", "status", "csv_machines"), [
    (dict.fromkeys("abcd", "host-a"), 0, "CONSISTENT", ["host-a"] * 4),
    (dict(a="host-a", b=" Host-A ", c="HOST-A", d="\thost-a "), 0, "CONSISTENT",
     ["host-a", "Host-A", "HOST-A", "host-a"]),
    (dict(a="host-a", b="host-a", c="host-a", d="host-b"), 0, "MIXED",
     ["host-a", "host-a", "host-a", "host-b"]),
    (dict(a="host-a", b="host-a", c="host-a", d="host-b"), 12, "MIXED",
     ["host-a", "host-a", "host-a", "host-b"]),
    (dict(a="host-a", c=" ", d={"hostname": "host-a"}), 0, "UNVERIFIED",
     ["host-a", "UNVERIFIED", "UNVERIFIED", "UNVERIFIED"]),
    (dict(b=None, c="unverified", d="host\nname"), 0, "UNVERIFIED", ["UNVERIFIED"] * 4),
    (dict(a="host-a", d="host-b"), 0, "MIXED", ["host-a", "UNVERIFIED", "UNVERIFIED", "host-b"]),
])
def test_sweep_cli_machine_identity(tmp_path, machines, delay, status, csv_machines):
    identity_series(tmp_path, {}, last_delay=delay, machines=machines)
    (tmp_path / "contention.json").write_text('{"windows": []}', encoding="utf-8")
    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), str(tmp_path)],
                            capture_output=True, encoding="utf-8", check=False)

    assert result.returncode == (2 if status == "MIXED" else 0), result.stdout
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert [row["machine"] for row in rows] == csv_machines
    assert float(rows[-1]["frame_p50"]) == 19 + delay
    assert f"Machine identity: {status}" in result.stdout
    if "UNVERIFIED" in csv_machines:
        unknown = [f"{row['point']}__unc-High" for row in rows if row["machine"] == "UNVERIFIED"]
        assert f"UNVERIFIED machine runs: {', '.join(unknown)}" in result.stdout
    if status == "MIXED":
        assert "Machine group (host-a): a__unc-High" in result.stdout
        assert "Machine group (host-b): d__unc-High" in result.stdout

    high = read_fit(tmp_path)["High"]
    for model in (high, high["without_contention_filter"]):
        assert model["identity_status"] == "CONSISTENT"
        assert model["machine_status"] == status
        assert model["candidates"] == 4
        if status == "MIXED":
            assert (model["status"], model["reason"]) == ("not_fitted", "mixed_machine_identity")
            assert (model["n"], model["rank"]) == (0, 0)
            assert model["excluded_by_reason"] == {"mixed_machine_identity": 4}
            assert all(model[key] is None for key in ("frame_ms", "frame_vs_tris_only", "frame_vs_draws_only"))
        else:
            assert (model["status"], model["n"], model["rank"]) == ("fitted", 4, 3)
            assert [model["frame_ms"][key] for key in ("a", "b_per_Mtris", "c_per_kdraws")] == pytest.approx([2, 3, 4])
    assert high["coefficient_delta"] == (
        None if status == "MIXED" else dict(a=0, b_per_Mtris=0, c_per_kdraws=0)
    )


@pytest.mark.parametrize("machine_fields", [
    '"machine": "host-b", "machine": "host-a"',
    '"machine": "host-a", "machine": "host-b"',
    '"machine": "host-a", "machine": "host-a"',
    r'"mach\u0069ne": "host-b", "machine": "host-a"',
])
def test_sweep_cli_rejects_repeated_machine(tmp_path, machine_fields):
    identity_series(tmp_path, {}, last_delay=12, machines=dict.fromkeys("abcd", "host-a"))
    meta = tmp_path / "runs" / "d__unc-High" / "pc-metrics-meta.json"
    original = meta.read_text(encoding="utf-8")
    meta.write_text(original.replace('"machine": "host-a"', machine_fields), encoding="utf-8-sig")
    for path in meta.parent.glob("pc-report*.json"):
        report = json.loads(path.read_bytes())
        report["inputs_sha256"] = report_input_hashes(meta.parent)
        path.write_text(json.dumps(report), encoding="utf-8")
    (tmp_path / "contention.json").write_text('{"windows": []}', encoding="utf-8")
    analyzer = Path(__file__).resolve().parents[1] / "sweep" / "analyze.py"
    result = subprocess.run([sys.executable, "-X", "utf8", "-B", str(analyzer), str(tmp_path)],
                            capture_output=True, encoding="utf-8", check=False)

    assert result.returncode == 2, result.stdout
    assert str(meta) in result.stderr
    assert "duplicate field 'machine'" in result.stderr
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert rows[-1]["machine"] == "UNVERIFIED"
    assert rows[-1]["fit_exclusion"] == "ambiguous_machine_identity"
    assert float(rows[-1]["frame_p50"]) == 31

    high = read_fit(tmp_path)["High"]
    for model in (high, high["without_contention_filter"]):
        assert model["machine_status"] == "INVALID"
        assert model["status"] == "not_fitted"
        assert model["reason"] == "ambiguous_machine_identity"
        assert (model["candidates"], model["n"], model["rank"]) == (4, 0, 0)
        assert model["excluded_by_reason"] == {"ambiguous_machine_identity": 4}
        assert all(model[key] is None for key in ("frame_ms", "frame_vs_tris_only", "frame_vs_draws_only"))
    assert high["coefficient_delta"] is None


@pytest.mark.parametrize(("machine_fields", "reason"), [
    ('"machine": "host-b"', "mixed_machine_identity"),
    ('"machine": "host-a", "machine": "host-a"', "ambiguous_machine_identity"),
])
def test_sweep_machine_conflict_covers_capped_runs(tmp_path, capsys, machine_fields, reason):
    identity_series(tmp_path, {}, machines=dict.fromkeys("abcd", "host-a"))
    make_report(tmp_path, "e", cfg="cap-High", fps=60)
    path = tmp_path / "runs" / "e__cap-High" / "pc-metrics-meta.json"
    meta = json.dumps(dict(timestamp="20261117-062000", **IDENTITY_A))
    path.write_text(meta[:-1] + ", " + machine_fields + "}", encoding="utf-8")

    assert main(tmp_path) == 2
    output = capsys.readouterr()
    if reason == "mixed_machine_identity":
        assert "Machine group (host-b): e__cap-High" in output.out
    else:
        assert "e__cap-High" in output.err
    assert read_fit(tmp_path)["High"]["reason"] == reason


@pytest.mark.parametrize("scenario", [
    "copy", "reassessed_copy", "legacy_copy", "launch_copy", "contended_copy",
    "independent", "same_stats", "same_frames", "no_origin", "reports_only",
])
def test_sweep_duplicate_measurement(tmp_path, capsys, scenario):
    def write_measurement(point, tris, draws, minute):
        frame = 2 + 3 * tris + 4 * draws
        make_report(tmp_path, point, tris=tris, draws=draws, frame=frame)
        folder = tmp_path / "runs" / f"{point}__unc-High"
        if scenario != "reports_only":
            sample = 2 if point == "d" and scenario == "same_stats" else 1
            (folder / "frames.csv").write_text(f"frame,frame_ms\n{sample},{frame}\n", encoding="utf-8")
        if scenario == "launch_copy":
            meta = dict(timestamp="20261117-062000", playerLaunchUtc=f"2026-11-17T06:{minute}:00Z")
            (folder / "pc-metrics-meta.json").write_text(json.dumps(meta), encoding="utf-8")
        elif scenario not in {"no_origin", "reports_only"}:
            run = dict(recording=dict(windowStartUtc=f"2026-11-17T06:{minute}:00Z", windowElapsed_s=50),
                       options=dict(warmupSeconds=5))
            (folder / "run.json").write_text(json.dumps(run), encoding="utf-8")
        if scenario not in {"legacy_copy", "reports_only"}:
            path = folder / "pc-report.json"
            report = dict(json.loads(path.read_bytes()), inputs_sha256=report_input_hashes(folder))
            path.write_text(json.dumps(report), encoding="utf-8")
        return folder

    original = write_measurement("a", 1, 1, 20)
    write_measurement("b", 2, 1, 21)
    write_measurement("c", 1, 2, 22)
    is_copy = scenario.endswith("_copy") or scenario == "copy"
    if is_copy:
        extra = original.with_name("d__unc-High")
        shutil.copytree(original, extra)
        if scenario == "reassessed_copy":
            report = dict(json.loads((extra / "pc-report.json").read_bytes()), verdict="PASS")
            (extra / "pc-report-current.json").write_text(json.dumps(report), encoding="utf-8")
    elif scenario == "independent":
        write_measurement("d", 2, 2, 23)
    else:
        write_measurement("d", 1, 1, 23 if scenario == "same_frames" else 20)

    windows = []
    if scenario == "contended_copy":
        start = datetime.fromisoformat("2026-11-17T06:20:10Z")
        end = datetime.fromisoformat("2026-11-17T06:20:20Z")
        windows = [(start, end, "build")]
    assert main(tmp_path, windows) == (2 if is_copy else 0)
    errors = capsys.readouterr().err
    with (tmp_path / "summary.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    assert [row["point"] for row in rows] == list("abcd")
    assert rows[-1]["duplicate_of"] == ("a__unc-High" if is_copy else "")
    if is_copy:
        assert "d__unc-High" in errors and "a__unc-High" in errors
        assert rows[-1]["fit_exclusion"] == "duplicate_measurement"
    if scenario == "reassessed_copy":
        assert rows[-1]["verdict"] == "PASS"
    if scenario == "same_stats":
        for field in ("frame_p50", "draws_p50", "tris_p50"):
            assert rows[0][field] == rows[-1][field]
    high = read_fit(tmp_path)["High"]
    baseline = high["without_contention_filter"]
    assert (baseline["n"], baseline["rank"]) == (3 if is_copy else 4, 3)
    assert (baseline["frame_ms"]["ci90"] is None) == is_copy
    if scenario == "contended_copy":
        assert high["n"] == 2
        assert high["excluded_by_reason"] == {"contended": 1, "duplicate_measurement": 1}
    else:
        assert (high["n"], high["rank"]) == (baseline["n"], 3)
        assert high["frame_ms"]["ci90"] == baseline["frame_ms"]["ci90"]
