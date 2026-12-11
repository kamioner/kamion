import json
import runpy
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/d3d-summary.py"
CONTENT_HASH = "445f22e7527a"
OTHER_CONTENT_HASH = "dd0c952ff66d"
EXE_SHA = "a1" * 32
OTHER_EXE_SHA = "b2" * 32
SCENE = {"arguments": ["-scene", "knyszyn"]}
DRIVE_ARGS = ["-stream", "1", "-autopilot", "route", "-speed", "50"]
HARDWARE = {"cpu": "Test CPU", "gpu": "Test GPU"}
DISPLAY = {"width": 1920, "height": 1080, "qualityName": "High", "vSyncCount": 0,
           "fullScreenMode": "FullScreenWindow", "refreshRateHz": 60}
BUDGET = {"class": {"name": "zalecany"}, "checks": [{"metric": "frame_ms.p99", "max": 25}]}


def write_report(root, run, api, p99, verdict="PASS", *, frames=100, build_label=None,
                 target_fps=60, display_settings=None, budget=None):
    directory = root / run
    directory.mkdir()
    report = {
        "system": {} if api is None else {"graphicsApi": api, **HARDWARE},
        "metrics": {"frames_window": frames, "frame_ms": {"p99": p99}, "warmup_s": 5},
        "options": {"seconds": 90},
        "verdict": verdict,
        **(budget or {}),
    }
    if build_label is not None:
        report["run"] = {"buildLabel": build_label}
    if target_fps is not None:
        if display_settings is None:
            display_settings = DISPLAY
        report["display"] = {"targetFrameRate": target_fps, **display_settings}
    (directory / "pc-report.json").write_text(json.dumps(report), encoding="utf-8")


def run_summary(root, monkeypatch, capsys, *args):
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(root), *args])
    with pytest.raises(SystemExit) as result:
        runpy.run_path(str(SCRIPT), run_name="__main__")
    return result.value.code, capsys.readouterr().out


@pytest.mark.parametrize(("field", "changed_run"), [
    ("gpu", "d3d11-r1"),
    ("cpu", "d3d12-r1"),
    ("gpu", "d3d12-r2"),
])
def test_plan_checks_hardware_on_both_apis_and_every_repetition(
    tmp_path, monkeypatch, capsys, field, changed_run,
):
    repetitions = 2 if changed_run.endswith("r2") else 1
    for api in ("d3d11", "d3d12"):
        for rep in range(1, repetitions + 1):
            run = f"{api}-r{rep}"
            p99 = 16.67 if api == "d3d11" else 26.08
            write_report(tmp_path, run, f"Direct3D{api[-2:]}", p99, frames=100 + rep, build_label="abc")
            write_meta(tmp_path, run, {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    plan = ("--expect", f"60={repetitions}")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 0
    assert "Pokrycie obu API kompletne." in output

    path = tmp_path / changed_run / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["system"][field] = "Different hardware"
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 2
    assert f"system.{field}: NIEZGODNE." in output
    assert f'"Different hardware": {changed_run}' in output
    matching_run = "d3d12-r1" if changed_run == "d3d11-r1" else "d3d11-r1"
    assert f'"{HARDWARE[field]}": {matching_run}' in output
    assert "| 16.67 |" in output and "| 26.08 |" in output
    assert f"Direct3D11={repetitions}/{repetitions}, Direct3D12={repetitions}/{repetitions}" in output
    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0


@pytest.mark.parametrize(("system_fields", "field", "diagnostic", "expected"), [
    ('"cpu":"Test CPU"', "gpu", "UNVERIFIED", 0),
    ('"gpu":"Test GPU","cpu":"  "', "cpu", "UNVERIFIED", 0),
    ('"gpu":null,"cpu":"Test CPU"', "gpu", "musi być tekstem", 2),
    ('"gpu":"Test GPU","cpu":7', "cpu", "musi być tekstem", 2),
    (r'"gpu":"Test GPU","g\u0070u":"Test GPU","cpu":"Test CPU"', "gpu", "powielone pole", 2),
    ('"gpu":"Test GPU","cpu":"Test CPU","cpu":"Test CPU"', "cpu", "powielone pole", 2),
])
def test_plan_hardware_validates_fields_and_accepts_historical_absence(
    tmp_path, monkeypatch, capsys, system_fields, field, diagnostic, expected,
):
    for api in ("d3d11", "d3d12"):
        write_report(tmp_path, api, f"Direct3D{api[-2:]}", 17.50, build_label="abc")
        write_meta(tmp_path, api, {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
    path = tmp_path / "d3d12" / "pc-report.json"
    payload = path.read_text(encoding="utf-8")
    system = json.dumps({"graphicsApi": "Direct3D12", **HARDWARE})
    payload = payload.replace(system, '{"graphicsApi":"Direct3D12",' + system_fields + "}", 1)
    path.write_text(payload, encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == expected
    assert "Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    if expected:
        assert any(str(path) in line and f"system.{field}" in line and diagnostic in line
                   for line in output.splitlines())
    else:
        assert f"system.{field}: UNVERIFIED. Brak wartości: d3d12." in output
        assert "Pokrycie obu API kompletne." in output
        assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize(("scenario", "expected_counts", "expected_code"), [
    ("full", "Direct3D11=2/2, Direct3D12=2/2. komplet.", 0),
    ("missing_run", "Direct3D11=2/2, Direct3D12=1/2. brak Direct3D12.", 2),
    ("missing_mode", "Direct3D11=0/2, Direct3D12=0/2. brak Direct3D11, Direct3D12.", 2),
    ("invalid_and_broken", "Direct3D11=2/2, Direct3D12=0/2. brak Direct3D12.", 2),
])
def test_explicit_repetition_plan(tmp_path, monkeypatch, capsys, scenario, expected_counts, expected_code):
    for fps in (60, 1000):
        if fps == 60 and scenario == "missing_mode":
            continue
        for api in ("Direct3D11", "Direct3D12"):
            for rep in (1, 2):
                run = f"{api}-{fps}-r{rep}"
                verdict = "PASS"
                if fps == 60 and api == "Direct3D12":
                    if scenario == "invalid_and_broken":
                        verdict = "INVALID"
                        if rep == 2:
                            directory = tmp_path / run
                            directory.mkdir()
                            (directory / "pc-report.json").write_text("{", encoding="utf-8")
                            continue
                    elif rep == 1:
                        if scenario == "missing_run":
                            continue
                        verdict = "FAIL"
                write_report(tmp_path, run, api, 17.50, verdict, frames=100 + rep,
                             build_label="abc", target_fps=fps, display_settings={
                                 **DISPLAY,
                                 "vSyncCount": 0 if fps == 60 else 2,
                             })
                scene = SCENE if fps == 60 else {"arguments": ["-scene", "drivinglab"]}
                write_meta(tmp_path, run, {**scene, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=2", "--expect", "1000=2")

    assert code == expected_code
    assert f"Pokrycie trybu 60 FPS: {expected_counts}" in output
    assert "Pokrycie trybu 1000 FPS: Direct3D11=2/2, Direct3D12=2/2. komplet." in output
    assert ("Pokrycie obu API kompletne." in output) == (expected_code == 0)
    if scenario == "full":
        assert "| Direct3D12-60-r1 | Direct3D12 | FAIL |" in output
        assert 'sceny A/B dla 60 FPS: ZGODNE. "knyszyn".' in output
        assert 'sceny A/B dla 1000 FPS: ZGODNE. "drivinglab".' in output
        assert "dla 60 FPS, display.vSyncCount: ZGODNE. 0." in output
        assert "dla 1000 FPS, display.vSyncCount: ZGODNE. 2." in output
    if scenario == "invalid_and_broken":
        assert "| Direct3D12-60-r1 | Direct3D12 | INVALID |" in output
        assert "| Direct3D12-60-r2 | - | BŁĄD:" in output


@pytest.mark.parametrize(("field", "different"), [
    ("width", 1280),
    ("height", 720),
    ("qualityName", "Low"),
    ("vSyncCount", 1),
    ("fullScreenMode", "Windowed"),
])
def test_plan_rejects_different_display_settings(tmp_path, monkeypatch, capsys, field, different):
    settings = DISPLAY
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, display_settings=settings)
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL",
                 display_settings={**settings, field: different})
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, SCENE)

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert "| display.vSyncCount | display.fullScreenMode | display.refreshRateHz |" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert f"Zgodność obrazu A/B dla 60 FPS, display.{field}: NIEZGODNE." in output
    assert f"- d3d11 (Direct3D11): display.{field} = {json.dumps(settings[field])}" in output
    assert f"- d3d12 (Direct3D12): display.{field} = {json.dumps(different)}" in output
    assert "Zestaw A/B niekompletny." in output
    if field == "vSyncCount":
        rows = [line for line in output.splitlines() if line.startswith(("| d3d11 |", "| d3d12 |"))]
        assert [row.rsplit("|", 4)[1].strip() for row in rows] == ["0", "1"]
    if field == "fullScreenMode":
        rows = [line for line in output.splitlines() if line.startswith(("| d3d11 |", "| d3d12 |"))]
        assert [row.rsplit("|", 3)[1].strip() for row in rows] == ["FullScreenWindow", "Windowed"]

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 0
    assert "display." not in output


@pytest.mark.parametrize("dimensions", [{}, {"width": True, "height": "1080"}])
def test_plan_reports_unknown_dimensions_and_preserves_archive(tmp_path, monkeypatch, capsys, dimensions):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label="abc")
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", build_label="abc",
                 display_settings={"qualityName": "High", "vSyncCount": 0, **dimensions})
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 0
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    for field in ("width", "height"):
        assert f"display.{field}: UNVERIFIED. Brak poprawnej wartości: d3d12." in output
    assert 'display.qualityName: ZGODNE. "High".' in output
    assert "Pokrycie obu API kompletne." in output
    assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize("vsync", [{}, *({"vSyncCount": value} for value in (None, True, 0.0, "0", -1))])
def test_plan_reports_unknown_vsync_and_preserves_coverage(tmp_path, monkeypatch, capsys, vsync):
    settings = {"width": 1920, "height": 1080, "qualityName": "High"}
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label="abc",
                 display_settings={**settings, "vSyncCount": 0})
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, build_label="abc",
                 display_settings={**settings, **vsync})
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 0
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "display.vSyncCount: UNVERIFIED. Brak poprawnej wartości: d3d12." in output
    assert "| 1920 | 1080 | \"High\" | UNVERIFIED |" in output
    assert "Pokrycie obu API kompletne." in output
    assert "Zestaw A/B kompletny." not in output


def test_display_settings_are_scoped_to_eligible_runs_within_each_planned_mode(
    tmp_path, monkeypatch, capsys,
):
    low = {**DISPLAY, "width": 1280, "height": 720, "qualityName": "Low", "vSyncCount": 2,
           "fullScreenMode": "ExclusiveFullScreen", "refreshRateHz": 144}
    for api in ("Direct3D11", "Direct3D12"):
        write_report(tmp_path, f"{api}-60", api, 17, "FAIL", build_label="abc")
        write_report(tmp_path, f"{api}-30", api, 34, build_label="abc", target_fps=30, display_settings=low)
        write_report(tmp_path, f"{api}-1000", api, 8, build_label="abc", target_fps=1000,
                     display_settings=low if api == "Direct3D12" else None)
    write_report(tmp_path, "excluded", "Direct3D12", 0, build_label="abc", display_settings=low)
    for directory in tmp_path.iterdir():
        scene = SCENE if directory.name.endswith(("-30", "-60")) else {}
        write_meta(tmp_path, directory.name, {**scene, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1", "--expect", "30=1")

    assert code == 0
    assert 'dla 60 FPS, display.qualityName: ZGODNE. "High".' in output
    assert 'dla 30 FPS, display.qualityName: ZGODNE. "Low".' in output
    assert 'dla 60 FPS, display.fullScreenMode: ZGODNE. "FullScreenWindow".' in output
    assert 'dla 30 FPS, display.fullScreenMode: ZGODNE. "ExclusiveFullScreen".' in output
    assert "dla 60 FPS, display.refreshRateHz: ZGODNE. 60." in output
    assert "dla 30 FPS, display.refreshRateHz: ZGODNE. 144." in output
    assert "Zgodność obrazu A/B dla 1000 FPS" not in output
    assert "Pokrycie obu API kompletne." in output


@pytest.mark.parametrize("other_mode", [{}, {"fullScreenMode": "Unknown"}, {"fullScreenMode": 3}])
def test_plan_checks_fullscreen_repetitions_with_unverified_other_api(
    tmp_path, monkeypatch, capsys, other_mode,
):
    archived_display = {key: value for key, value in DISPLAY.items() if key != "fullScreenMode"}
    for api in ("Direct3D11", "Direct3D12"):
        settings = DISPLAY if api == "Direct3D11" else archived_display | other_mode
        for rep in (1, 2):
            run = f"{api}-r{rep}"
            write_report(tmp_path, run, api, 17, frames=100 + rep, display_settings=settings)
            write_meta(tmp_path, run, SCENE)

    plan = ("--expect", "60=2")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 0
    assert "display.fullScreenMode: UNVERIFIED. Brak poprawnej wartości: Direct3D12-r1, Direct3D12-r2." in output
    assert '| "High" | 0 | UNVERIFIED |' in output

    path = tmp_path / "Direct3D11-r2" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["display"]["fullScreenMode"] = "MaximizedWindow"
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 2
    assert "Pokrycie trybu 60 FPS: Direct3D11=2/2, Direct3D12=2/2. komplet." in output
    assert "display.fullScreenMode: NIEZGODNE." in output
    assert '- Direct3D11-r1 (Direct3D11): display.fullScreenMode = "FullScreenWindow"' in output
    assert '- Direct3D11-r2 (Direct3D11): display.fullScreenMode = "MaximizedWindow"' in output


@pytest.mark.parametrize(("field", "different"), [
    ("width", 1280),
    ("height", 720),
    ("qualityName", "Low"),
    ("vSyncCount", 1),
    ("refreshRateHz", 144),
])
@pytest.mark.parametrize("conflicting_api", ["Direct3D11", "Direct3D12"])
def test_plan_checks_display_repetitions_with_missing_field_on_other_api(
    tmp_path, monkeypatch, capsys, field, different, conflicting_api,
):
    missing_api = "Direct3D12" if conflicting_api == "Direct3D11" else "Direct3D11"
    incomplete_display = {key: value for key, value in DISPLAY.items() if key != field}
    for api in (conflicting_api, missing_api):
        for rep in (1, 2):
            run = f"{api}-r{rep}"
            settings = DISPLAY if api == conflicting_api else incomplete_display
            write_report(tmp_path, run, api, 17, frames=100 + rep, display_settings=settings)
            write_meta(tmp_path, run, SCENE)

    plan = ("--expect", "60=2")
    prefix = f"Zgodność obrazu A/B dla 60 FPS, display.{field}"
    missing = f"{prefix}: UNVERIFIED. Brak poprawnej wartości: {missing_api}-r1, {missing_api}-r2."
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 0
    assert missing in output

    path = tmp_path / f"{conflicting_api}-r2" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["display"][field] = different
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 2
    assert f"{prefix}: NIEZGODNE." in output
    assert f"- {conflicting_api}-r1 ({conflicting_api}): display.{field} = {json.dumps(DISPLAY[field])}" in output
    assert f"- {conflicting_api}-r2 ({conflicting_api}): display.{field} = {json.dumps(different)}" in output
    assert missing in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=2/2, Direct3D12=2/2. komplet." in output
    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0


@pytest.mark.parametrize(("left", "right", "expected"), [
    (60, 60, 0),
    (60, 60.0, 0),
    (59.94006, 59.94006, 0),
    (60, 144, 2),
    (144, 60, 2),
    (59.94006, 59.94007, 2),
])
def test_plan_compares_refresh_rate_as_hz(tmp_path, monkeypatch, capsys, left, right, expected):
    for api, hz, verdict, p99 in (("11", left, "PASS", 16.67), ("12", right, "FAIL", 26.08)):
        run = f"d3d{api}"
        write_report(tmp_path, run, f"Direct3D{api}", p99, verdict, build_label="abc",
                     display_settings={**DISPLAY, "refreshRateHz": hz}, budget=BUDGET)
        write_meta(tmp_path, run, {"arguments": [*SCENE["arguments"], *DRIVE_ARGS, "-trailer", "solo"],
                                   "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == expected
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    rows = [line for line in output.splitlines() if line.startswith(("| d3d11 |", "| d3d12 |"))]
    assert [row.rsplit("|", 2)[1].strip() for row in rows] == [str(left), str(right)]
    assert "| d3d12 | Direct3D12 | FAIL |" in output
    prefix = "Zgodność obrazu A/B dla 60 FPS, display.refreshRateHz"
    if expected == 2:
        assert f"{prefix}: NIEZGODNE." in output
        assert f"- d3d11 (Direct3D11): display.refreshRateHz = {left}" in output
        assert f"- d3d12 (Direct3D12): display.refreshRateHz = {right}" in output
    else:
        assert f"{prefix}: ZGODNE. {left}." in output
        assert "Zestaw A/B kompletny." in output
    code, archive = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "display.refreshRateHz" not in archive


@pytest.mark.parametrize("declaration", [
    {},
    *({"refreshRateHz": value} for value in (None, float("inf"), float("-inf"), float("nan"),
                                             True, False, 0, -60, "60")),
])
def test_plan_reports_invalid_or_missing_refresh_rate_as_unverified(
    tmp_path, monkeypatch, capsys, declaration,
):
    archived_display = {key: value for key, value in DISPLAY.items() if key != "refreshRateHz"}
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label="abc")
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", build_label="abc",
                 display_settings=archived_display | declaration)
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 0
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "display.refreshRateHz: UNVERIFIED. Brak poprawnej wartości: d3d12." in output
    row, = [line for line in output.splitlines() if line.startswith("| d3d12 | Direct3D12 | FAIL |")]
    assert row.endswith("| UNVERIFIED |")
    assert "Pokrycie obu API kompletne." in output
    assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize(("p99", "diagnostic"), [
    (None, "(brak pola)"),
    (None, "null"),
    (-1, "-1"),
    (0, "0"),
    ("26.08", '"26.08"'),
    (True, "true"),
    (float("inf"), "Infinity"),
    (float("nan"), "NaN"),
])
def test_plan_excludes_invalid_p99_but_keeps_report_visible(tmp_path, monkeypatch, capsys, p99, diagnostic):
    write_report(tmp_path, "d3d11", "Direct3D11", 17)
    write_report(tmp_path, "d3d12", "Direct3D12", p99, "FAIL", frames=4983)
    path = tmp_path / "d3d12" / "pc-report.json"
    if diagnostic == "(brak pola)":
        report = json.loads(path.read_text(encoding="utf-8"))
        del report["metrics"]["frame_ms"]["p99"]
        path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert "| d3d12 | Direct3D12 | FAIL | 4983 |" in output
    assert f"{path} pominięto w pokryciu A/B" in output
    assert f"metrics.frame_ms.p99 = {diagnostic}." in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=0/1. brak Direct3D12." in output

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 0
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=1. komplet." in output
    assert "metrics.frame_ms.p99" not in output


@pytest.mark.parametrize(("fields", "cell", "diagnostic"), [
    ({}, "-", "(brak pola)"),
    ({"frames_window": None}, "-", "null"),
    ({"frames_window": 0}, "0", "0"),
    ({"frames_window": -1}, "-1", "-1"),
    ({"frames_window": True}, "True", "true"),
    ({"frames_window": 4983.0}, "4983.00", "4983.0"),
    ({"frames_window": "4983"}, "4983", '"4983"'),
])
def test_plan_excludes_invalid_window_but_keeps_report_visible(
    tmp_path, monkeypatch, capsys, fields, cell, diagnostic,
):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, frames=1)
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", frames=4983)
    path = tmp_path / "d3d12" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["metrics"] = {"frame_ms": {"p99": 26.08}, **fields}
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert f"| d3d12 | Direct3D12 | FAIL | {cell} | - | - | 26.08 |" in output
    assert f"{path} pominięto w pokryciu A/B" in output
    assert f"metrics.frames_window = {diagnostic}. Wymagana dodatnia liczba całkowita." in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=0/1. brak Direct3D12." in output

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=1. komplet." in output
    assert "metrics.frames_window" not in output


@pytest.mark.parametrize(("frame_metrics", "field"), [
    ('"metrics":{"frames_over":{"100":{"count":4,"count":4}}}', "metrics.frames_over.100.count"),
    ('"metrics":{"frames_over":{"100":{"count":4,"pct":4,"pct":4}}}', "metrics.frames_over.100.pct"),
    ('"metrics":{"frames_over":{"100":{},"100":{"count":4}}}', "metrics.frames_over.100"),
    ('"metrics":{"frames_over":{},"frames_over":{"100":{"count":4}}}', "metrics.frames_over"),
    (r'"metrics":{"frame_ms":{"p50":16,"p\u00350":16,"p99":26.08}}', "metrics.frame_ms.p50"),
    ('"metrics":{"frame_ms":{"p95":16,"p95":16,"p99":26.08}}', "metrics.frame_ms.p95"),
    ('"metrics":{"frame_ms":{"p99":26.08,"max":30,"max":30}}', "metrics.frame_ms.max"),
    ('"metrics":{"frame_ms":{"p99":-1,"p99":26.08}}', "metrics.frame_ms.p99"),
    ('"metrics":{"frame_ms":{"p99":26.08,"p99":-1}}', "metrics.frame_ms.p99"),
    (r'"metrics":{"frame_ms":{"p99":26.08,"p\u00399":26.08}}', "metrics.frame_ms.p99"),
    ('"metrics":{"frame_ms":{"p99":26.08},"frame_ms":{"p99":26.08}}', "metrics.frame_ms"),
    ('"metrics":{},"metrics":{"frame_ms":{"p99":26.08}}', "metrics"),
])
@pytest.mark.parametrize("has_other_d3d12", [False, True])
def test_plan_excludes_ambiguous_frame_statistics_with_a_report_error(
    tmp_path, monkeypatch, capsys, frame_metrics, field, has_other_d3d12,
):
    write_pair(tmp_path)
    meta = {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA}
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, meta)
    broken = tmp_path / "d3d12" / "pc-report.json"
    original = json.loads(broken.read_text(encoding="utf-8"))
    del original["metrics"]
    prefix = json.dumps(original)[:-1]
    broken.write_text(f"{prefix},{frame_metrics}}}", encoding="utf-8")
    if has_other_d3d12:
        write_report(tmp_path, "d3d12-valid", "Direct3D12", 26.08, build_label="abc")
        write_meta(tmp_path, "d3d12-valid", meta)

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == (0 if has_other_d3d12 else 2)
    assert f"Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12={int(has_other_d3d12)}/1." in output
    row, = [line for line in output.splitlines() if line.startswith("| d3d12 |")]
    assert f"BŁĄD: {broken}" in row
    assert f"powielone pole {field!r}" in row
    assert "Ostrzeżenie: liczba błędnych raportów pc-report.json pominiętych w pokryciu A/B: 1." in output
    assert ("Pokrycie obu API kompletne." in output) == has_other_d3d12

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "| d3d12 | Direct3D12 | PASS |" in output
    assert "powielone pole" not in output


@pytest.mark.parametrize(("maximum", "extra_metrics", "cell", "diagnostic"), [
    (155.971, {"frames_over": {"100": {"count": 4, "pct": 100 * 4 / 4983}}}, "4", None),
    (100, {"frames_over": {"100": {"count": 0, "pct": 0}}}, "0", None),
    (100.000001, {"frames_over": {"100": {"count": 4983, "pct": 100}}}, "4983", None),
    (155.971, {"frames_over": {"100": {"count": 4}}}, "4", None),
    (None, {"frames_over": {"100": {"count": 4, "pct": 100 * 4 / 4983}}}, "4", None),
    (155.971, {}, "UNVERIFIED", None),
    (155.971, {"frames_over": {"33.3": {"count": 38}}}, "UNVERIFIED", None),
    (155.971, {"frames_over": {"100": {"count": -1}}}, None, "Wymagany zakres 0…4983"),
    (155.971, {"frames_over": {"100": {"count": 4984}}}, None, "Wymagany zakres 0…4983"),
    (155.971, {"frames_over": {"100": {"count": 0}}}, None, "sprzeczny z metrics.frame_ms.max"),
    (100, {"frames_over": {"100": {"count": 1}}}, None, "sprzeczny z metrics.frame_ms.max"),
    (155.971, {"frames_over": {"100": {"count": True}}}, None, "Wymagana liczba całkowita"),
    (155.971, {"frames_over": {"100": {"count": 4.0}}}, None, "Wymagana liczba całkowita"),
    (155.971, {"frames_over": {"100": {"pct": 100 * 4 / 4983}}}, None, "brak pola"),
    (155.971, {"frames_over": {"100": {"count": 4, "pct": 1}}}, None, "pct = 1. Oczekiwano"),
    (155.971, {"frames_over": {"100": {"count": 4, "pct": True}}}, None, "pct = true. Oczekiwano"),
    (155.971, {"frames_over": {"100": None}}, None, "musi być obiektem JSON"),
    (155.971, {"frames_over": None}, None, "musi być obiektem JSON"),
])
def test_plan_checks_frames_over_100(tmp_path, monkeypatch, capsys, maximum, extra_metrics, cell, diagnostic):
    write_report(tmp_path, "d3d11", "Direct3D11", 17)
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", frames=4983)
    for api in ("d3d11", "d3d12"):
        write_meta(tmp_path, api, SCENE)
    path = tmp_path / "d3d12" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["metrics"].update(extra_metrics)
    if cell == "4983":
        report["metrics"]["frame_ms"]["p99"] = 100.000001
    if maximum is not None:
        report["metrics"]["frame_ms"]["max"] = maximum
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    row, = [line for line in output.splitlines() if line.startswith("| d3d12 |")]
    if diagnostic:
        assert code == 2
        assert f"BŁĄD: {path}" in row
        assert "metrics.frames_over" in row
        assert diagnostic in row
        assert "Direct3D11=1/1, Direct3D12=0/1" in output
    else:
        assert code == 0
        assert row.split("|")[3].strip() == "FAIL"
        assert row.split("|")[9].strip() == cell
        assert "Direct3D11=1/1, Direct3D12=1/1" in output

    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0


@pytest.mark.parametrize(("frame", "frames", "count", "conflict"), [
    ({"p99": 26.08}, 4983, 4, None),
    ({"p99": 101}, 4983, 4, "p99"),
    ({"p99": 26.08}, 4983, 50, "p99"),
    ({"p99": 26.08}, 4983, 49, None),
    ({"p99": 100}, 4983, 4, None),
    ({"p50": 101, "p95": 101, "p99": 101}, 100, 50, "p50"),
    ({"p50": 100, "p95": 101, "p99": 101}, 100, 51, "p50"),
    ({"p50": 100, "p95": 101, "p99": 101}, 100, 50, None),
    ({"p95": 101, "p99": 101}, 100, 5, "p95"),
    ({"p95": 100, "p99": 101}, 100, 6, "p95"),
    ({"p95": 100, "p99": 101}, 100, 5, None),
])
def test_plan_checks_percentile_ranks_against_frames_over_100(
    tmp_path, monkeypatch, capsys, frame, frames, count, conflict,
):
    write_pair(tmp_path)
    for api in ("d3d11", "d3d12"):
        write_meta(tmp_path, api, SCENE)
    path = tmp_path / "d3d12" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["metrics"].update(
        frames_window=frames,
        frame_ms={**frame, "max": 155.971},
        frames_over={"100": {"count": count, "pct": 100 * count / frames}},
    )
    path.write_text(json.dumps(report), encoding="utf-8")

    plan = ("--expect", "60=1")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    if conflict is None:
        assert code == 0
        assert "Direct3D11=1/1, Direct3D12=1/1. komplet." in output
        return

    assert code == 2
    assert "Direct3D11=1/1, Direct3D12=0/1." in output
    row, = [line for line in output.splitlines() if line.startswith("| d3d12 |")]
    assert f"BŁĄD: {path}" in row
    assert f"metrics.frame_ms.{conflict} = {frame[conflict]} ms" in row
    assert f"metrics.frames_over.100.count = {count} z {frames} klatek" in row
    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0

    write_report(tmp_path, "d3d12-valid", "Direct3D12", 27, build_label="abc")
    write_meta(tmp_path, "d3d12-valid", SCENE)
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 0
    assert "Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert row in output


@pytest.mark.parametrize(("frame", "diagnostic"), [
    ({"p50": 16.66, "p95": 16.669, "p99": 26.080, "max": 155.971}, None),
    ({"p50": 16.669, "p95": 16.669, "p99": 16.669, "max": 16.669}, None),
    ({"p99": 26.08}, None),
    ({"p50": -1, "p95": 16.669, "p99": 26.08}, "p50 = -1. Wymagana dodatnia"),
    ({"p50": 0, "p95": 16.669, "p99": 26.08}, "p50 = 0. Wymagana dodatnia"),
    ({"p50": -2, "p95": -1, "p99": 26.08}, "p50 = -2. Wymagana dodatnia"),
    ({"p95": -1, "p99": 26.08}, "p95 = -1. Wymagana dodatnia"),
    ({"p95": 0, "p99": 26.08}, "p95 = 0. Wymagana dodatnia"),
    ({"p99": 26.08, "max": -1}, "max = -1. Wymagana dodatnia"),
    ({"p99": 26.08, "max": 0}, "max = 0. Wymagana dodatnia"),
    ({"p95": 16.669, "p99": 10, "max": 155.971}, "p95 = 16.669 > metrics.frame_ms.p99 = 10"),
    ({"p95": 16.669, "p99": 200, "max": 155.971}, "p99 = 200 > metrics.frame_ms.max = 155.971"),
    ({"p50": 30, "p99": 26.08}, "p50 = 30 > metrics.frame_ms.p99 = 26.08"),
    ({"p50": 17, "p95": 16, "p99": 26.08}, "p50 = 17 > metrics.frame_ms.p95 = 16"),
    ({"p50": True, "p99": 26.08}, "p50 = true."),
    ({"p95": "16.669", "p99": 26.08}, 'p95 = "16.669".'),
    ({"p95": float("nan"), "p99": 26.08}, "p95 = NaN."),
    ({"p99": 26.08, "max": float("inf")}, "max = Infinity."),
    ({"p99": 26.08, "max": None}, "max = null."),
])
def test_plan_checks_available_frame_statistics(tmp_path, monkeypatch, capsys, frame, diagnostic):
    write_pair(tmp_path)
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, SCENE)
    path = tmp_path / "d3d12" / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    report["verdict"] = "FAIL"
    report["metrics"] = {"frames_window": 4983, "frame_ms": frame}
    path.write_text(json.dumps(report), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert "| d3d12 | Direct3D12 | FAIL | 4983 |" in output
    if diagnostic is None:
        assert code == 0
        assert "Direct3D11=1/1, Direct3D12=1/1. komplet." in output
        return
    assert code == 2
    assert "Direct3D11=1/1, Direct3D12=0/1." in output
    assert f"{path} pominięto w pokryciu A/B. metrics.frame_ms.{diagnostic}" in output
    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0

    write_report(tmp_path, "d3d12-valid", "Direct3D12", 26.08, build_label="abc")
    write_meta(tmp_path, "d3d12-valid", SCENE)
    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")
    assert code == 0
    assert "Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert f"{path} pominięto w pokryciu A/B" in output


@pytest.mark.parametrize(("field", "conflict"), [
    ("metrics.frames_window", 0),
    ("verdict", "INVALID"),
    ("system.graphicsApi", "Direct3D11"),
    ("display.targetFrameRate", 1000),
    ("display.width", 1280),
    ("display.height", 720),
    ("display.qualityName", "Low"),
    ("display.vSyncCount", 1),
    ("display.fullScreenMode", "Windowed"),
    ("display.refreshRateHz", 144),
    ("run.buildLabel", "other"),
    ("run", {"buildLabel": "other"}),
    ("system", {"graphicsApi": "Direct3D11"}),
    ("display", {"targetFrameRate": 1000}),
])
@pytest.mark.parametrize("variant", ["conflict_first", "conflict_last", "equal", "escaped"])
@pytest.mark.parametrize("has_other_d3d12", [False, True])
def test_plan_excludes_ambiguous_coverage_fields(
    tmp_path, monkeypatch, capsys, field, conflict, variant, has_other_d3d12,
):
    write_pair(tmp_path)
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, SCENE)
    broken = tmp_path / "d3d12" / "pc-report.json"
    payload = broken.read_text(encoding="utf-8")
    report = json.loads(payload)
    *parents, key = field.split(".")
    parent = report[parents[0]] if parents else report
    valid_pair = f"{json.dumps(key)}: {json.dumps(parent[key])}"
    duplicate_key = json.dumps(key)
    if variant == "escaped":
        duplicate_key = rf'"\u{ord(key[0]):04x}{key[1:]}"'
    duplicate_value = conflict if variant.startswith("conflict") else parent[key]
    duplicate_pair = f"{duplicate_key}: {json.dumps(duplicate_value)}"
    pairs = (valid_pair, duplicate_pair) if variant == "conflict_last" else (duplicate_pair, valid_pair)
    assert payload.count(valid_pair) == 1
    broken.write_text(payload.replace(valid_pair, ", ".join(pairs), 1), encoding="utf-8")

    if has_other_d3d12:
        write_report(tmp_path, "d3d12-valid", "Direct3D12", 26.08, build_label="abc")
        write_meta(tmp_path, "d3d12-valid", SCENE)

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")
    assert code == (0 if has_other_d3d12 else 2)
    assert f"Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12={int(has_other_d3d12)}/1." in output
    row, = [line for line in output.splitlines() if line.startswith("| d3d12 |")]
    assert f"BŁĄD: {broken}" in row
    assert f"powielone pole {field!r}" in row
    assert "Ostrzeżenie: liczba błędnych raportów pc-report.json pominiętych w pokryciu A/B: 1." in output

    if variant != "conflict_last":
        code, output = run_summary(tmp_path, monkeypatch, capsys)
        assert code == 0
        assert "| d3d12 | Direct3D12 | PASS |" in output
        assert "powielone pole" not in output


@pytest.mark.parametrize(("field", "conflict", "escaped_key"), [
    ("arguments", ["-scene", "drivinglab"], r"\u0061rguments"),
    ("contentHash", OTHER_CONTENT_HASH, r"content\u0048ash"),
    ("exeSha256", OTHER_EXE_SHA, r"exe\u0053ha256"),
])
@pytest.mark.parametrize("variant", ["conflict_first", "conflict_last", "same", "escaped"])
def test_plan_rejects_duplicate_metadata_keys(tmp_path, monkeypatch, capsys, field, conflict,
                                             escaped_key, variant):
    write_pair(tmp_path)
    meta = {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA}
    write_meta(tmp_path, "d3d11", meta)
    path = write_meta(tmp_path, "d3d12", meta)
    expected = json.dumps(meta[field])
    different = json.dumps(conflict)
    first = different if variant == "conflict_first" else expected
    last = different if variant == "conflict_last" else expected
    second_key = escaped_key if variant == "escaped" else field
    other_fields = json.dumps({key: value for key, value in meta.items() if key != field})[:-1]
    path.write_text(f'{other_fields},"{field}":{first},"{second_key}":{last}}}', encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert "| d3d11 | Direct3D11 | PASS |" in output
    assert "| d3d12 | Direct3D12 | PASS |" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    diagnostic, = [line for line in output.splitlines() if f"powielone pole {field!r}" in line]
    assert f"BŁĄD: {path} (d3d12" in diagnostic
    if field == "arguments":
        assert "Zgodność deklaracji sceny A/B dla 60 FPS:" not in output
    else:
        label = "danych" if field == "contentHash" else "EXE"
        assert f"Zgodność {label} A/B: UNVERIFIED." in output


def test_plan_ignores_duplicate_metadata_keys_outside_checked_fields(tmp_path, monkeypatch, capsys):
    write_pair(tmp_path)
    original = json.dumps({**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})[:-1]
    write_meta(tmp_path, "d3d11", {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
    write_meta(tmp_path, "d3d12",
               (original + ',"nested":{"exeSha256":null,"exeSha256":0},"extra":0,"extra":1}').encode())
    write_report(tmp_path, "d3d11-30", "Direct3D11", 33, target_fps=30, build_label="abc")
    write_report(tmp_path, "d3d12-30", "Direct3D12", 33, target_fps=30, build_label="abc")
    for run in ("d3d11-30", "d3d12-30"):
        write_meta(tmp_path, run, b'{"extra":0,"extra":1}')

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 0
    assert "powielone pole" not in output
    assert "Pokrycie trybu 30 FPS: Direct3D11=1, Direct3D12=1. komplet." in output
    assert "dla 30 FPS, -trailer: UNVERIFIED." in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output


@pytest.mark.parametrize(("scenario", "expected", "diagnostics"), [
    ("25/25", 0, ("checks.frame_ms.p99: ZGODNE. 25.",)),
    ("25/10", 2, ("checks.frame_ms.p99: NIEZGODNE.",
                   "d3d11 (Direct3D11): checks.frame_ms.p99 = 25",
                   "d3d12 (Direct3D12): checks.frame_ms.p99 = 10")),
    ("10/10", 0, ("checks.frame_ms.p99: ZGODNE. 10.",)),
    ("effective_equal", 0, ("checks.frame_ms.p99: ZGODNE. 25.",)),
    ("effective_conflict", 2, ("checks.frame_ms.p99: NIEZGODNE.",)),
    ("class", 2, ("class.name: NIEZGODNE.",)),
    ("missing_metric", 2, ("checks.draw_calls.p95: NIEZGODNE.", "(brak metryki)")),
    ("mixed", 2, ("tryb werdyktu: NIEZGODNE.", "NO_BUDGET")),
    ("historical", 0, ("class.name: UNVERIFIED.", "checks: UNVERIFIED.")),
    ("partial", 2, ("class.name: UNVERIFIED.", "checks.frame_ms.p99: NIEZGODNE.")),
    ("duplicate_metric", 2, ("powtórzona metryka",)),
    ("bad_limit", 2, ("max_effective dla 'frame_ms.p99' musi być skończoną liczbą",)),
])
def test_plan_compares_budget_basis(tmp_path, monkeypatch, capsys, scenario, expected, diagnostics):
    p99 = {"metric": "frame_ms.p99", "max": 10 if scenario == "10/10" else 25}
    draws = {"metric": "draw_calls.p95", "max": 2000}
    left = {**BUDGET, "checks": [p99, draws]}
    right_p99 = dict(p99)
    if scenario in ("25/10", "partial"):
        right_p99["max"] = 10
    elif scenario == "effective_equal":
        right_p99.update(max=20, max_effective=25)
    elif scenario == "effective_conflict":
        right_p99["max_effective"] = 10
    elif scenario == "bad_limit":
        right_p99["max_effective"] = None
    right = {"class": {"name": "wysoki" if scenario == "class" else "zalecany"},
             "checks": [draws, right_p99]}
    if scenario == "missing_metric":
        right["checks"].remove(draws)
    elif scenario == "duplicate_metric":
        right["checks"].append(right_p99)
    elif scenario == "historical":
        right = {}
    elif scenario == "partial":
        del right["class"]
    elif scenario == "mixed":
        right = {"checks": []}

    left_verdict = "FAIL" if scenario == "10/10" else "PASS"
    right_verdict = ("NO_BUDGET" if scenario == "mixed" else
                     "FAIL" if scenario in ("25/10", "10/10", "partial", "effective_conflict") else "PASS")
    for api, budget, verdict in (("11", left, left_verdict), ("12", right, right_verdict)):
        run = f"d3d{api}"
        write_report(tmp_path, run, f"Direct3D{api}", 15, verdict, budget=budget)
        write_meta(tmp_path, run, SCENE)
        write_report(tmp_path, f"{run}-uncapped", f"Direct3D{api}", 15, "NO_BUDGET",
                     target_fps=-1, budget={"checks": []})
        write_meta(tmp_path, f"{run}-uncapped", SCENE)

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1", "--expect=-1=1")

    assert code == expected
    assert f"| d3d11 | Direct3D11 | {left_verdict} |" in output
    assert f"| d3d12 | Direct3D12 | {right_verdict} |" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "Zgodność budżetu A/B dla -1 FPS, tryb werdyktu: ZGODNE. \"NO_BUDGET\"." in output
    assert "Zgodność budżetu A/B dla -1 FPS, class.name" not in output
    for diagnostic in diagnostics:
        assert diagnostic in output
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "Zgodność budżetu" not in output


@pytest.mark.parametrize("verdict", ["FAIL", "INCOMPLETE", "NO_BUDGET"])
def test_plan_counts_valid_p99_for_nonpassing_verdicts(tmp_path, monkeypatch, capsys, verdict):
    write_report(tmp_path, "d3d11", "Direct3D11", 17)
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, verdict, frames=4983)
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, SCENE)
    write_report(tmp_path, "invalid-p99", "Direct3D12", None)
    write_report(tmp_path, "invalid-verdict", "Direct3D12", None, "INVALID")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 0
    assert f"| d3d12 | Direct3D12 | {verdict} | 4983 | - | - | 26.08 |" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "invalid-p99" in output.split("Ostrzeżenie:")[1]
    assert "invalid-verdict" not in output.split("Ostrzeżenie:")[1]


@pytest.mark.parametrize(("scenario", "coverage", "expected_code"), [
    ("replacement", "Direct3D11=2/2, Direct3D12=1/2", 2),
    ("extra", "Direct3D11=2/2, Direct3D12=2/2", 0),
    ("conflicting_meta", "Direct3D11=2/2, Direct3D12=2/2", 2),
    ("missing_hashes", "Direct3D11=2/2, Direct3D12=2/2", 0),
    ("conflicting_scene", "Direct3D11=2/2, Direct3D12=2/2", 2),
    ("conflicting_drive", "Direct3D11=2/2, Direct3D12=2/2", 2),
    ("missing_scene", "Direct3D11=2/2, Direct3D12=2/2", 2),
    ("no_plan", "Direct3D11=2, Direct3D12=3", 0),
])
def test_duplicate_report_preserves_rows_and_metadata_checks(
    tmp_path, monkeypatch, capsys, scenario, coverage, expected_code,
):
    meta = {"arguments": SCENE["arguments"] + DRIVE_ARGS,
            "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA}
    for api in ("Direct3D11", "Direct3D12"):
        write_report(tmp_path, f"{api}-r2", api, 16.67, build_label="abc")
        write_meta(tmp_path, f"{api}-r2", meta)
        if api == "Direct3D12" and scenario == "replacement":
            continue
        write_report(tmp_path, f"{api}-r1", api, 26.08, "FAIL", build_label="abc")
        write_meta(tmp_path, f"{api}-r1", meta)

    original = tmp_path / "Direct3D12-r2" / "pc-report.json"
    payload = original.read_text(encoding="utf-8")
    copies = {"renamed-copy": payload}
    if scenario == "extra":
        # Druga kopia ma inne formatowanie oraz kolejność kluczy.
        copies["another-copy"] = json.dumps(json.loads(payload), indent=2, sort_keys=True)
    for name, copy_payload in copies.items():
        duplicate = tmp_path / name / original.name
        duplicate.parent.mkdir()
        duplicate.write_text(copy_payload, encoding="utf-8")
        overrides = {
            "conflicting_meta": {"exeSha256": OTHER_EXE_SHA},
            "conflicting_scene": {"arguments": ["-scene", "drivinglab"]},
            "conflicting_drive": {"arguments": SCENE["arguments"] + DRIVE_ARGS[:-1] + ["30"]},
            "missing_scene": {"arguments": []},
        }
        copy_meta = {"arguments": meta["arguments"]} if scenario == "missing_hashes" else {
            **meta, **overrides.get(scenario, {}),
        }
        write_meta(tmp_path, name, copy_meta)

    args = () if scenario == "no_plan" else ("--expect", "60=2")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *args)

    assert code == expected_code
    assert f"Pokrycie trybu 60 FPS: {coverage}." in output
    assert "| Direct3D12-r2 | Direct3D12 | PASS |" in output
    assert "| renamed-copy | Direct3D12 | PASS |" in output
    assert ("| Direct3D12-r1 | Direct3D12 | FAIL |" in output) == (scenario != "replacement")
    warning = "identyczne raporty pc-report.json liczone raz w pokryciu A/B: "
    if scenario == "no_plan":
        assert warning not in output
    else:
        group = next(line.split(warning)[1] for line in output.splitlines() if warning in line)
        assert set(group.split(", ")) == {"Direct3D12-r2", *copies}
        for name in copies:
            assert f"| {name} | Direct3D12 | PASS |" in output
    if scenario == "conflicting_meta":
        assert "Zgodność EXE A/B: NIEZGODNE." in output
        assert f"- {OTHER_EXE_SHA}: renamed-copy" in output
    elif scenario == "missing_hashes":
        assert "Zgodność EXE A/B: UNVERIFIED. Ważne pomiary bez poprawnego skrótu: 1." in output
    else:
        assert "Zgodność EXE A/B: ZGODNE." in output
    if scenario == "conflicting_scene":
        assert 'renamed-copy (Direct3D12): -scene "drivinglab"' in output
    elif scenario == "conflicting_drive":
        assert "dla 60 FPS, -speed: NIEZGODNE." in output
        assert "renamed-copy (Direct3D12): -speed = 30.0" in output
    elif scenario == "missing_scene":
        assert "brak flagi -scene" in output


@pytest.mark.parametrize(("scenario", "expected_count", "expected_code"), [
    ("same_trace", 1, 2),
    ("reverse_order", 1, 2),
    ("independent_trace", 2, 0),
    ("different_run", 2, 0),
    ("missing_hash", 2, 0),
    ("invalid_hash", 2, 0),
    ("ambiguous_hash", 2, 0),
    ("conflicting_settings", 2, 2),
    ("conflicting_budget", 2, 2),
    ("no_plan", 2, 0),
])
def test_plan_counts_source_trace_once(tmp_path, monkeypatch, capsys, scenario, expected_count, expected_code):
    meta = {"arguments": SCENE["arguments"] + DRIVE_ARGS, "exeSha256": EXE_SHA}
    original, reanalysis = ("c", "b") if scenario == "reverse_order" else ("b", "c")
    trace = {"run.json": "a1" * 32, "frames.csv": "b2" * 32}
    reanalyzed_trace = {name: digest.upper() for name, digest in trace.items()}
    if scenario == "different_run":
        reanalyzed_trace["run.json"] = "c3" * 32
    elif scenario == "missing_hash":
        del reanalyzed_trace["frames.csv"]
    elif scenario == "invalid_hash":
        reanalyzed_trace["frames.csv"] = "z" * 64

    def write_measurement(name, api, p99, verdict, hashes, *, width=1920, metadata=meta):
        write_report(tmp_path, name, api, p99, verdict, display_settings={**DISPLAY, "width": width})
        write_meta(tmp_path, name, metadata)
        path = tmp_path / name / "pc-report.json"
        report = json.loads(path.read_text(encoding="utf-8"))
        report["inputs_sha256"] = hashes
        if scenario == "conflicting_budget":
            report["verdict"] = "FAIL" if name == reanalysis else "PASS"
            report["class"] = BUDGET["class"]
            report["checks"] = [{"metric": "frame_ms.p99", "max": 10 if name == reanalysis else 25}]
        payload = json.dumps(report)
        if scenario == "ambiguous_hash" and name == reanalysis:
            other_digest = "9" * 64
            payload = payload.replace('"frames.csv":', f'"frames.csv": "{other_digest}", "frames.csv":')
        path.write_text(payload, encoding="utf-8")

    write_measurement("d3d11-a", "Direct3D11", 15, "PASS", {**trace, "run.json": "11" * 32})
    write_measurement("d3d11-b", "Direct3D11", 16, "PASS", {**trace, "run.json": "22" * 32})
    write_measurement(original, "Direct3D12", 15, "PASS", trace)
    conflict = scenario == "conflicting_settings"
    write_measurement(
        reanalysis, "Direct3D12", 15, "NO_BUDGET", {**reanalyzed_trace, "memory.csv": "f0" * 32},
        width=1280 if conflict else 1920, metadata={**meta, "exeSha256": OTHER_EXE_SHA} if conflict else meta,
    )
    if scenario in ("independent_trace", "conflicting_settings", "conflicting_budget"):
        write_measurement("d3d12-independent", "Direct3D12", 29, "FAIL", {**trace, "frames.csv": "d4" * 32})

    args = () if scenario == "no_plan" else ("--expect", "60=2")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *args)

    assert code == expected_code
    coverage = f"Direct3D11=2/2, Direct3D12={expected_count}/2" if args else "Direct3D11=2, Direct3D12=2"
    assert f"Pokrycie trybu 60 FPS: {coverage}." in output
    assert f"| {original} | Direct3D12 | PASS |" in output
    reanalysis_verdict = "FAIL" if scenario == "conflicting_budget" else "NO_BUDGET"
    assert f"| {reanalysis} | Direct3D12 | {reanalysis_verdict} |" in output
    warning = "raporty z tego samego śladu (SHA-256 run.json i frames.csv) liczone raz w pokryciu A/B: "
    if scenario in ("same_trace", "reverse_order", "independent_trace", "conflicting_settings", "conflicting_budget"):
        assert warning + "b, c" in output
    else:
        assert warning not in output
    if scenario in ("independent_trace", "conflicting_settings"):
        assert "| d3d12-independent | Direct3D12 | FAIL |" in output
    if scenario == "conflicting_budget":
        assert "dla 60 FPS, checks.frame_ms.p99: NIEZGODNE." in output
    if conflict:
        assert "display.width: NIEZGODNE." in output
        assert "Zgodność EXE A/B: NIEZGODNE." in output


@pytest.mark.parametrize("plan", [("60",), ("0=2",), ("60=0",), ("60=1", "60=2")])
def test_invalid_plan_is_rejected(tmp_path, monkeypatch, capsys, plan):
    args = [argument for entry in plan for argument in ("--expect", entry)]
    code, output = run_summary(tmp_path, monkeypatch, capsys, *args)
    assert code == 2
    assert not output


@pytest.mark.parametrize(("field", "different", "label"), [
    ("contentHash", OTHER_CONTENT_HASH, "danych"),
    ("exeSha256", OTHER_EXE_SHA, "EXE"),
])
def test_complete_plan_still_requires_matching_hashes(tmp_path, monkeypatch, capsys, field, different, label):
    write_pair(tmp_path)
    meta = {**SCENE, "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA}
    write_meta(tmp_path, "d3d11", meta)
    write_meta(tmp_path, "d3d12", {**meta, field: different})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert f"Zgodność {label} A/B: NIEZGODNE." in output


@pytest.mark.parametrize(("metadata", "code", "diagnostic"), [
    ({"arguments": ["-SCENE", "Knyszyn", "-force-d3d12", None]}, 0,
     'sceny A/B dla 60 FPS: ZGODNE. "knyszyn".'),
    ({"arguments": ["-scene", "drivinglab"]}, 2, "sceny A/B dla 60 FPS: NIEZGODNE."),
    (None, 2, "brak pola 'arguments'"),
    ({}, 2, "brak pola 'arguments'"),
    ({"arguments": "-scene knyszyn"}, 2, "musi być tablicą"),
    ({"arguments": ["-scene", 7]}, 2, "musi być tekstem"),
    ({"arguments": ["-tier", "High"]}, 2, "brak flagi -scene"),
    ({"arguments": ["-scene"]}, 2, "brak wartości po fladze -scene"),
    ({"arguments": ["-scene", None]}, 2, "brak wartości po fladze -scene"),
    ({"arguments": ["-scene", "-tier", "High"]}, 2, "brak wartości po fladze -scene"),
    ({"arguments": ["-scene", "  "]}, 2, "brak wartości po fladze -scene"),
    ({"arguments": ["-scene", "knyszyn", "-Scene", "knyszyn"]}, 2, "powtórzona flaga -scene"),
])
def test_plan_checks_scene_without_changing_coverage(tmp_path, monkeypatch, capsys, metadata, code, diagnostic):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label="abc")
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", build_label="abc")
    hashes = {"contentHash": CONTENT_HASH, "exeSha256": EXE_SHA}
    write_meta(tmp_path, "d3d11", {**hashes, **SCENE})
    if metadata is not None:
        write_meta(tmp_path, "d3d12", {**hashes, **metadata})

    actual_code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert actual_code == code
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "| d3d11 | Direct3D11 | PASS | 100 | - | - | 16.67 |" in output
    assert "| d3d12 | Direct3D12 | FAIL | 100 | - | - | 26.08 |" in output
    assert diagnostic in output
    assert ("Pokrycie obu API kompletne." in output) == (code == 0)
    if "NIEZGODNE" in diagnostic:
        assert '- d3d11 (Direct3D11): -scene "knyszyn"' in output
        assert '- d3d12 (Direct3D12): -scene "drivinglab"' in output
    elif code == 2:
        assert f"BŁĄD: {tmp_path / 'd3d12' / 'pc-metrics-meta.json'}" in output

    archive_code, archive_output = run_summary(tmp_path, monkeypatch, capsys)
    assert archive_code == 0
    assert "deklaracji sceny" not in archive_output
    assert "BŁĄD" not in archive_output


@pytest.mark.parametrize(("field", "replacement", "diagnostic"), [
    ("-stream", ["-stream", "0"], "NIEZGODNE"),
    ("-stream", ["-stream", "01"], "NIEZGODNE"),
    ("-autopilot", ["-autopilot", "circle50"], "NIEZGODNE"),
    ("-speed", ["-speed", "30"], "NIEZGODNE"),
    ("-stream", [], "NIEZGODNE"),
    ("-autopilot", [], "NIEZGODNE"),
    ("-speed", [], "NIEZGODNE"),
    ("-stream", ["-stream", "1", "-Stream", "1"], "powtórzona flaga"),
    ("-autopilot", ["-autopilot", "route", "-Autopilot", "route"], "powtórzona flaga"),
    ("-speed", ["-speed", "50", "-Speed", "50.0"], "powtórzona flaga"),
    ("-stream", ["-stream", None], "brak wartości"),
    ("-speed", ["-speed", "1e999"], "skończoną liczbą"),
])
def test_plan_rejects_bad_drive_declarations(tmp_path, monkeypatch, capsys, field, replacement, diagnostic):
    offset = DRIVE_ARGS.index(field)
    changed = DRIVE_ARGS[:offset] + replacement + DRIVE_ARGS[offset + 2:]
    for api, p99, drive in (("11", 16.67, DRIVE_ARGS), ("12", 26.08, changed)):
        run = f"d3d{api}"
        write_report(tmp_path, run, f"Direct3D{api}", p99, build_label="abc")
        write_meta(tmp_path, run, {"arguments": SCENE["arguments"] + drive})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert code == 2
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "| 16.67 |" in output and "| 26.08 |" in output
    if diagnostic == "NIEZGODNE":
        assert f"dla 60 FPS, {field}: NIEZGODNE." in output
        assert f"d3d11 (Direct3D11): {field} =" in output
        assert f"d3d12 (Direct3D12): {field} =" in output
        if not replacement:
            assert f"d3d12 (Direct3D12): {field} = (brak flagi)" in output
    else:
        assert any("pc-metrics-meta.json" in line and "d3d12, 60 FPS" in line
                   and field in line and diagnostic in line for line in output.splitlines())
    assert run_summary(tmp_path, monkeypatch, capsys)[0] == 0


def test_plan_compares_drive_declarations_within_each_fps_mode(tmp_path, monkeypatch, capsys):
    for api, p99, speed in (("11", 16.67, "50"), ("12", 26.08, "5.0e1")):
        for fps, drive in (
            (60, DRIVE_ARGS[:-1] + [speed]),
            (1000, ["-stream", "0", "-speed", "30"] if api == "11" else ["-stream", "0"]),
            (30, []),
        ):
            run = f"d3d{api}-{fps}"
            write_report(tmp_path, run, f"Direct3D{api}", p99, target_fps=fps, build_label="abc")
            write_meta(tmp_path, run, {"arguments": SCENE["arguments"] + ["-force-d3d" + api, None] + drive,
                                      "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1",
                              "--expect", "1000=1", "--expect", "30=1")

    assert code == 0
    for fps in (30, 60, 1000):
        assert f"Pokrycie trybu {fps} FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert 'dla 60 FPS, -stream: ZGODNE. "1".' in output
    assert 'dla 60 FPS, -autopilot: ZGODNE. "route".' in output
    assert "dla 60 FPS, -speed: ZGODNE. 50.0." in output
    assert 'dla 1000 FPS, -stream: ZGODNE. "0".' in output
    assert "dla 1000 FPS, -autopilot: UNVERIFIED." in output
    assert "dla 1000 FPS, -speed:" not in output
    assert "dla 30 FPS, -stream: UNVERIFIED." in output
    assert "dla 30 FPS, -autopilot: UNVERIFIED." in output
    assert "Pokrycie obu API kompletne." in output

    write_meta(tmp_path, "d3d12-1000", {
        "arguments": SCENE["arguments"] + ["-stream", "0", "-speed", "30", "-Speed", "30"],
        "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA,
    })
    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1", "--expect", "1000=1")
    assert code == 2
    assert "(d3d12-1000, 1000 FPS): powtórzona flaga -speed" in output
    assert "dla 60 FPS, -speed: ZGODNE. 50.0." in output


@pytest.mark.parametrize(("left", "right", "code", "diagnostic"), [
    (["-trailer", "solo"], ["-trailer", "40t"], 2, "NIEZGODNE"),
    (["-trailer", "solo"], [], 2, "NIEZGODNE"),
    ([], [], 0, "UNVERIFIED"),
    (["-trailer", "solo"], ["-trailer", " SOLO "], 0, 'ZGODNE. "solo"'),
    (["-trailer", "40"], ["-Trailer", "40t"], 0, 'ZGODNE. "40t"'),
    (["-trailer", "empty"], ["-trailer", "pusta"], 0, 'ZGODNE. "empty"'),
    (["-trailer", "24"], ["-trailer", "24t"], 0, 'ZGODNE. "24t"'),
    (["-trailer", "solo"], ["-trailer", "solo", "-Trailer", "solo"], 2, "powtórzona flaga"),
    (["-trailer", "solo"], ["-trailer"], 2, "brak wartości"),
    (["-trailer", "solo"], ["-trailer", None], 2, "brak wartości"),
    (["-trailer", "solo"], ["-trailer", "-force-d3d12", None], 2, "brak wartości"),
])
def test_plan_compares_trailer_declarations(tmp_path, monkeypatch, capsys, left, right, code, diagnostic):
    for api, p99, trailer in ((11, 16.67, left), (12, 26.08, right)):
        run = f"d3d{api}"
        write_report(tmp_path, run, f"Direct3D{api}", p99, build_label="abc")
        write_meta(tmp_path, run, {"arguments": ["-scene", "DrivingLab", *DRIVE_ARGS, *trailer],
                                  "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})

    actual, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")

    assert actual == code
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "| 16.67 |" in output and "| 26.08 |" in output
    if diagnostic.startswith(("powtórzona", "brak wartości")):
        assert f"{tmp_path / 'd3d12' / 'pc-metrics-meta.json'} (d3d12, 60 FPS): {diagnostic}" in output
        assert any(diagnostic in line and "-trailer" in line for line in output.splitlines())
    else:
        assert f"dla 60 FPS, -trailer: {diagnostic}" in output
    if diagnostic == "NIEZGODNE":
        assert 'd3d11 (Direct3D11): -trailer = "solo"' in output
        detail = '"40t"' if right else "(brak flagi)"
        assert f"d3d12 (Direct3D12): -trailer = {detail}" in output
    archive_code, archive_output = run_summary(tmp_path, monkeypatch, capsys)
    assert archive_code == 0
    assert "-trailer" not in archive_output


@pytest.mark.parametrize("plan", [("--expect", "60=1"), ("--expect", "60=1", "--expect", "1000=1")])
def test_plan_compares_trailer_in_additional_fps_and_repetitions(tmp_path, monkeypatch, capsys, plan):
    for run, api, fps, p99, trailer in (
        ("d3d11-60", 11, 60, 16.67, "solo"),
        ("d3d12-60", 12, 60, 17.50, "solo"),
        ("d3d11-1000", 11, 1000, 9.40, "40"),
        ("d3d12-1000", 12, 1000, 8.20, "40t"),
        ("d3d12-1000-repeat", 12, 1000, 8.40, "pusta"),
    ):
        write_report(tmp_path, run, f"Direct3D{api}", p99, build_label="abc", target_fps=fps)
        write_meta(tmp_path, run, {"arguments": [*SCENE["arguments"], "-trailer", trailer]})

    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)

    assert code == 2
    assert 'dla 60 FPS, -trailer: ZGODNE. "solo".' in output
    assert 'dla 1000 FPS, -trailer: NIEZGODNE.' in output
    assert 'd3d12-1000 (Direct3D12): -trailer = "40t"' in output
    assert 'd3d12-1000-repeat (Direct3D12): -trailer = "empty"' in output


@pytest.mark.parametrize(("api", "counts", "missing"), [
    ("Direct3D11", "Direct3D11=1, Direct3D12=0", "Direct3D12"),
    ("Direct3D 12 [level 12.1]", "Direct3D11=0, Direct3D12=1", "Direct3D11"),
    (None, "Direct3D11=0, Direct3D12=0", "Direct3D11, Direct3D12"),
    ("Vulkan 1.3", "Direct3D11=0, Direct3D12=0", "Direct3D11, Direct3D12"),
])
def test_missing_api_is_reported_from_metadata(tmp_path, monkeypatch, capsys, api, counts, missing):
    write_report(tmp_path, "nominally-d3d11-and-d3d12", api, 17.5)
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 2
    assert counts in output
    assert f"Brak ważnych pomiarów dla: {missing}\n" in output
    assert "| nominally-d3d11-and-d3d12 |" in output
    assert "| 17.50 |" in output


def test_empty_directory_is_incomplete(tmp_path, monkeypatch, capsys):
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 2
    assert "Direct3D11=0, Direct3D12=0" in output
    assert "Brak ważnych pomiarów dla: Direct3D11, Direct3D12" in output


def test_complete_pair_keeps_metrics_verdicts_and_quit_log(tmp_path, monkeypatch, capsys):
    write_report(tmp_path, "d3d12-label", "Direct3D 11.0 [level 11.1]", 16.67, build_label="0.1.0 (abc)")
    write_report(tmp_path, "d3d11-label", "Direct3D 12 [level 12.1]", 26.08, "FAIL", build_label="0.1.0 (abc)")
    for run in ("d3d12-label", "d3d11-label"):
        write_meta(tmp_path, run, {"contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
    (tmp_path / "d3d-ab.log").write_text("d3d12-quit1 exit=0\n", encoding="utf-8-sig")
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "Direct3D11=1, Direct3D12=1" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=1. komplet." in output
    assert "Zgodność etykiet A/B: ZGODNE." in output
    assert f"Zgodność danych A/B: ZGODNE. contentHash: {CONTENT_HASH}." in output
    assert f"Zgodność EXE A/B: ZGODNE. exeSha256: {EXE_SHA}." in output
    assert "Zestaw A/B kompletny." in output
    assert "| d3d12-label | Direct3D 11.0 [level 11.1] | PASS | 100 | - | - | 16.67 |" in output
    assert "| d3d11-label | Direct3D 12 [level 12.1] | FAIL | 100 | - | - | 26.08 |" in output
    assert "- d3d12-quit1 exit=0" in output


def test_different_fps_targets_keep_both_measurements_but_fail_comparison(tmp_path, monkeypatch, capsys):
    write_report(tmp_path, "nominally-uncapped", "Direct3D11", 16.67, build_label="abc", target_fps=60)
    write_report(tmp_path, "nominally-high60", "Direct3D12", 8.90, build_label="abc", target_fps=1000)

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 2
    assert "Pokrycie A/B: Direct3D11=1, Direct3D12=1" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=0. brak Direct3D12." in output
    assert "Pokrycie trybu 1000 FPS: Direct3D11=0, Direct3D12=1. brak Direct3D11." in output
    assert "| nominally-uncapped | Direct3D11 | PASS | 100 | - | - | 16.67 |" in output
    assert "| nominally-high60 | Direct3D12 | PASS | 100 | - | - | 8.90 |" in output
    assert "Zestaw A/B niekompletny." in output


def test_each_known_mode_has_its_own_counts(tmp_path, monkeypatch, capsys):
    for fps in (60, 1000):
        for api in ("Direct3D11", "Direct3D12"):
            write_report(tmp_path, f"{api}-{fps}", api, 16.67, build_label="abc", target_fps=fps)
    write_report(tmp_path, "repeat", "Direct3D11", 16.67, build_label="abc")
    write_report(tmp_path, "invalid", "Direct3D12", None, "INVALID", build_label="other", target_fps=30)

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "Pokrycie A/B: Direct3D11=3, Direct3D12=2" in output
    assert [line for line in output.splitlines() if line.startswith("Pokrycie trybu")] == [
        "Pokrycie trybu 60 FPS: Direct3D11=2, Direct3D12=1. komplet.",
        "Pokrycie trybu 1000 FPS: Direct3D11=1, Direct3D12=1. komplet.",
    ]
    assert "| invalid | Direct3D12 | INVALID |" in output


@pytest.mark.parametrize("old_target", [None, "60", True])
def test_unverified_fps_preserves_api_coverage(tmp_path, monkeypatch, capsys, old_target):
    write_report(tmp_path, "legacy-11", "Direct3D11", 16.67, build_label="abc", target_fps=None)
    write_report(tmp_path, "legacy-12", "Direct3D12", 8.90, build_label="abc", target_fps=old_target)

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert "Zgodność trybu A/B: UNVERIFIED. Bez potwierdzonego celu FPS: Direct3D11=1, Direct3D12=1." in output
    assert "Pokrycie obu API kompletne." in output
    assert "Zestaw A/B kompletny." not in output

    write_report(tmp_path, "known-11", "Direct3D11", 16.67, build_label="abc")
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 2
    assert "Pokrycie A/B: Direct3D11=2, Direct3D12=1" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=0. brak Direct3D12." in output
    assert "Zgodność trybu A/B: UNVERIFIED." in output


def test_mixed_builds_keep_both_measurements_but_fail_comparison(tmp_path, monkeypatch, capsys):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label="0.1.0 (abc)")
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, "FAIL", build_label="0.1.0 (def)")

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 2
    assert "Direct3D11=1, Direct3D12=1" in output
    assert "Zgodność etykiet A/B: NIEZGODNE." in output
    assert "Zestaw A/B kompletny." not in output
    row_11, row_12 = [line for line in output.splitlines() if line.startswith("| d3d")]
    assert row_11.startswith("| d3d11 | Direct3D11 | PASS | 100 | - | - | 16.67 |")
    assert row_11.endswith("| 0.1.0 (abc) |")
    assert row_12.startswith("| d3d12 | Direct3D12 | FAIL | 100 | - | - | 26.08 |")
    assert row_12.endswith("| 0.1.0 (def) |")


@pytest.mark.parametrize(("label_11", "label_12", "unlabeled"), [
    (None, None, 2),
    ("0.1.0 (abc)", "  ", 1),
    ("0.1.0 (abc)", ["0.1.0 (abc)"], 1),
])
def test_unlabeled_historical_measurements_still_cover_both_apis(
    tmp_path, monkeypatch, capsys, label_11, label_12, unlabeled,
):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67, build_label=label_11)
    write_report(tmp_path, "d3d12", "Direct3D12", 26.08, build_label=label_12)

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 0
    assert "Direct3D11=1, Direct3D12=1" in output
    assert f"Zgodność etykiet A/B: UNVERIFIED. Ważne pomiary bez etykiety buildu: {unlabeled}." in output
    assert output.count("| UNVERIFIED |") == unlabeled


@pytest.mark.parametrize("valid_verdict", ["FAIL", "INCOMPLETE", "NO_BUDGET"])
def test_invalid_run_stays_visible_without_covering_its_api(tmp_path, monkeypatch, capsys, valid_verdict):
    write_report(tmp_path, "d3d12-label", "Direct3D 11.0 [level 11.1]", 17.0, frames=5100, build_label="abc")
    write_report(tmp_path, "d3d12-invalid", "Direct3D 12 [level 12.1]", None, "INVALID", frames=0, build_label="def")

    code, output = run_summary(tmp_path, monkeypatch, capsys)
    invalid_row = "| d3d12-invalid | Direct3D 12 [level 12.1] | INVALID | 0 | - | - | - |"
    assert code == 2
    assert invalid_row in output
    assert "Direct3D11=1, Direct3D12=0" in output
    assert "Brak ważnych pomiarów dla: Direct3D12\n" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=0. brak Direct3D12." in output

    write_report(tmp_path, "d3d11-label", "Direct3D 12 [level 12.1]", 28.0, valid_verdict, frames=5100, build_label="abc")
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert invalid_row in output
    assert f"| d3d11-label | Direct3D 12 [level 12.1] | {valid_verdict} | 5100 | - | - | 28.00 |" in output
    assert "Direct3D11=1, Direct3D12=1" in output
    assert "Zgodność etykiet A/B: ZGODNE." in output


@pytest.mark.parametrize(("payload", "reason"), [
    (b'{"metrics":', "Expecting value"),
    (b'\xff', "invalid start byte"),
    (b'{"verdict":"PASS","system":{"graphicsApi":"Direct3D12"}}', "metrics"),
    (b'{"verdict":"PASS","metrics":{"frame_ms":[1]},"system":{"graphicsApi":"Direct3D12"}}', "frame_ms"),
    (b'{"metrics":{}}', "verdict"),
    (
        b'{"verdict":"INVALD","system":{"graphicsApi":"Direct3D12"},"metrics":{"frames_window":0}}',
        "pole 'verdict' ma nieznaną wartość 'INVALD'",
    ),
    (b'[]', "obiekt JSON"),
])
@pytest.mark.parametrize("has_other_d3d12", [True, False])
def test_bad_report_does_not_hide_or_count_valid_runs(
    tmp_path, monkeypatch, capsys, payload, reason, has_other_d3d12
):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67)
    if has_other_d3d12:
        write_report(tmp_path, "d3d12", "Direct3D12", 26.08)
    broken = tmp_path / "d3d12-retry" / "pc-report.json"
    broken.parent.mkdir()
    broken.write_bytes(payload)

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == (0 if has_other_d3d12 else 2)
    assert f"Pokrycie A/B: Direct3D11=1, Direct3D12={int(has_other_d3d12)}" in output
    valid_rows = [line for line in output.splitlines() if "| PASS |" in line]
    assert len(valid_rows) == 1 + has_other_d3d12
    row, = [line for line in output.splitlines() if line.startswith("| d3d12-retry |")]
    assert "BŁĄD" in row
    assert str(broken) in row
    assert reason in row
    assert "Ostrzeżenie" in output
    if not has_other_d3d12:
        assert "Brak ważnych pomiarów dla: Direct3D12" in output


def test_unreadable_report_is_listed(tmp_path, monkeypatch, capsys):
    write_report(tmp_path, "d3d11", "Direct3D11", 16.67)
    write_report(tmp_path, "d3d12-unreadable", "Direct3D12", 26.08)
    broken = tmp_path / "d3d12-unreadable" / "pc-report.json"
    read_text = Path.read_text

    def deny_report(path, *args, **kwargs):
        if path == broken:
            raise PermissionError("odmowa odczytu")
        return read_text(path, *args, **kwargs)

    monkeypatch.setattr(Path, "read_text", deny_report)
    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 2
    assert f"BŁĄD: {broken}" in output
    assert "odmowa odczytu" in output
    assert "Pokrycie A/B: Direct3D11=1, Direct3D12=0" in output


def write_meta(root, run, meta):
    path = root / run / "pc-metrics-meta.json"
    payload = meta if isinstance(meta, bytes) else json.dumps(meta).encode("utf-8")
    path.write_bytes(payload)
    return path


def write_pair(root):
    write_report(root, "d3d11", "Direct3D11", 16.67, build_label="abc")
    write_report(root, "d3d12", "Direct3D12", 26.08, build_label="abc")
    write_meta(root, "d3d11", {"contentHash": CONTENT_HASH})


def test_different_content_hashes_keep_measurements_and_fail_comparison(tmp_path, monkeypatch, capsys):
    write_pair(tmp_path)
    write_meta(tmp_path, "d3d12", {"contentHash": OTHER_CONTENT_HASH})
    write_report(tmp_path, "historical", "Direct3D11", 17.50, build_label="abc")

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 2
    assert "Zgodność danych A/B: NIEZGODNE." in output
    assert f"{CONTENT_HASH}: d3d11" in output
    assert f"{OTHER_CONTENT_HASH}: d3d12" in output
    assert "| d3d11 | Direct3D11 | PASS |" in output
    assert "| d3d12 | Direct3D12 | PASS |" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=2, Direct3D12=1. komplet." in output
    assert "Zgodność etykiet A/B: ZGODNE." in output
    assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize("meta", [None, {}])
def test_historical_pair_has_unverified_content_and_keeps_coverage(tmp_path, monkeypatch, capsys, meta):
    write_pair(tmp_path)
    if meta is not None:
        write_meta(tmp_path, "d3d12", meta)

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 0
    assert "Zgodność danych A/B: UNVERIFIED." in output
    assert "Pokrycie obu API kompletne." in output
    assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize(("meta", "reason"), [
    (b'{"contentHash":', "Expecting value"),
    (b"\xff", "invalid start byte"),
    ([], "obiekt JSON"),
    ({"contentHash": None}, "contentHash"),
    ({"contentHash": 44522}, "contentHash"),
    ({"contentHash": "445f22e7527g"}, "contentHash"),
    ({"contentHash": "445f22e7527"}, "contentHash"),
])
def test_bad_content_metadata_is_diagnosed_with_path_and_keeps_rows(
    tmp_path, monkeypatch, capsys, meta, reason,
):
    write_pair(tmp_path)
    bad_meta = write_meta(tmp_path, "d3d12", meta)

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 2
    assert "Zgodność danych A/B: UNVERIFIED." in output
    assert f"BŁĄD: {bad_meta}" in output
    assert reason in output
    assert "| d3d12 | Direct3D12 | PASS |" in output
    assert "Pokrycie A/B: Direct3D11=1, Direct3D12=1" in output


def test_only_covered_reports_affect_content_identity(tmp_path, monkeypatch, capsys):
    write_pair(tmp_path)
    for run in ("d3d11", "d3d12"):
        write_meta(tmp_path, run, {"contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
    write_report(tmp_path, "invalid", "Direct3D11", 16.67, "INVALID")
    write_meta(tmp_path, "invalid", {"contentHash": OTHER_CONTENT_HASH, "exeSha256": OTHER_EXE_SHA})
    write_report(tmp_path, "vulkan", "Vulkan", 16.67)
    write_meta(tmp_path, "vulkan", b'{"contentHash":')

    code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert code == 0
    assert "Zgodność danych A/B: ZGODNE." in output
    assert "Zgodność EXE A/B: ZGODNE." in output
    assert OTHER_CONTENT_HASH not in output
    assert OTHER_EXE_SHA not in output
    assert "BŁĄD" not in output


@pytest.mark.parametrize(("meta_12", "code", "exe_status"), [
    ({}, 0, "UNVERIFIED"),
    ({"exeSha256": EXE_SHA.upper()}, 0, "ZGODNE"),
    ({"exeSha256": OTHER_EXE_SHA}, 2, "NIEZGODNE"),
    ({"exeSha256": None}, 2, "UNVERIFIED"),
    ({"exeSha256": 7}, 2, "UNVERIFIED"),
    ({"exeSha256": "a" * 63}, 2, "UNVERIFIED"),
    ({"exeSha256": "z" * 64}, 2, "UNVERIFIED"),
    ({"exeSha256": EXE_SHA + " "}, 2, "UNVERIFIED"),
])
def test_exe_identity_is_checked_independently_of_content(
    tmp_path, monkeypatch, capsys, meta_12, code, exe_status,
):
    write_pair(tmp_path)
    write_meta(tmp_path, "d3d11", {"contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
    path_12 = write_meta(tmp_path, "d3d12", {"contentHash": CONTENT_HASH, **meta_12})

    actual_code, output = run_summary(tmp_path, monkeypatch, capsys)

    assert actual_code == code
    assert "| d3d11 | Direct3D11 | PASS |" in output
    assert "| d3d12 | Direct3D12 | PASS |" in output
    assert "Pokrycie A/B: Direct3D11=1, Direct3D12=1" in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1, Direct3D12=1. komplet." in output
    assert f"Zgodność danych A/B: ZGODNE. contentHash: {CONTENT_HASH}." in output
    assert f"Zgodność EXE A/B: {exe_status}." in output
    if exe_status == "NIEZGODNE":
        assert f"{EXE_SHA}: d3d11" in output
        assert f"{OTHER_EXE_SHA}: d3d12" in output
    elif exe_status == "ZGODNE":
        assert f"exeSha256: {EXE_SHA}." in output
        assert "Zestaw A/B kompletny." in output
    elif code == 0:
        assert "Pokrycie obu API kompletne." in output
    else:
        assert f"BŁĄD: {path_12}" in output
        assert "pole 'exeSha256'" in output
    if exe_status != "ZGODNE":
        assert "Zestaw A/B kompletny." not in output


@pytest.mark.parametrize(("field", "difference", "repetitions"), [
    ("options.seconds", 45, 1),
    ("metrics.warmup_s", 15, 1),
    ("options.seconds", 45, 2),
    ("metrics.warmup_s", 15, 2),
])
def test_plan_compares_window_within_each_fps(tmp_path, monkeypatch, capsys, field, difference, repetitions):
    for fps, seconds, warmup in ((60, 90, 5), (1000, 45, 0)):
        for api in ("d3d11", "d3d12"):
            for rep in range(1, repetitions + 1):
                run = f"{api}-{fps}-r{rep}"
                write_report(tmp_path, run, f"Direct3D{api[-2:]}", 17.5, "FAIL" if api == "d3d12" else "PASS",
                             frames=100 + rep, build_label="abc", target_fps=fps, budget=BUDGET)
                write_meta(tmp_path, run, {"arguments": [*SCENE["arguments"], *DRIVE_ARGS, "-trailer", "solo"],
                                           "contentHash": CONTENT_HASH, "exeSha256": EXE_SHA})
                path = tmp_path / run / "pc-report.json"
                report = json.loads(path.read_text(encoding="utf-8"))
                report["options"].update(seconds=seconds, warmupSeconds=2 if api == "d3d12" else 3)
                report["metrics"]["warmup_s"] = warmup
                path.write_text(json.dumps(report), encoding="utf-8")
    plan = ("--expect", f"60={repetitions}", "--expect", f"1000={repetitions}")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 0
    assert "Zestaw A/B kompletny." in output
    assert "dla 60 FPS, options.seconds: ZGODNE. 90." in output
    assert "dla 1000 FPS, metrics.warmup_s: ZGODNE. 0." in output

    changed = f"d3d12-60-r{repetitions}"
    path = tmp_path / changed / "pc-report.json"
    report = json.loads(path.read_text(encoding="utf-8"))
    section, key = field.split(".")
    original = report[section][key]
    report[section][key] = difference
    path.write_text(json.dumps(report), encoding="utf-8")
    code, output = run_summary(tmp_path, monkeypatch, capsys, *plan)
    assert code == 2
    for fps in (60, 1000):
        assert f"Pokrycie trybu {fps} FPS: Direct3D11={repetitions}/{repetitions}, Direct3D12={repetitions}/{repetitions}. komplet." in output
    assert f"dla 60 FPS, {field}: NIEZGODNE." in output
    assert f"dla 1000 FPS, {field}: ZGODNE." in output
    assert f"- d3d11-60-r1 (Direct3D11): {field} = {original}" in output
    assert f"- {changed} (Direct3D12): {field} = {difference}" in output
    assert "| d3d11-60-r1 | Direct3D11 | PASS |" in output
    assert f"| {changed} | Direct3D12 | FAIL |" in output
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert field not in output


@pytest.mark.parametrize(("before", "after", "diagnostic", "expected"), [
    ('"options": {"seconds": 90}, ', "", "options.seconds: UNVERIFIED", 0),
    ('"options": {"seconds": 90}', '"options": null', "options.seconds: UNVERIFIED", 0),
    (', "warmup_s": 5', "", "metrics.warmup_s: UNVERIFIED", 0),
    ('"options": {"seconds": 90}', '"options": []', "pole 'options' musi być obiektem", 2),
    ('"seconds": 90', '"seconds": true', "options.seconds = true", 2),
    ('"seconds": 90', '"seconds": 0', "options.seconds = 0", 2),
    ('"seconds": 90', '"seconds": -4', "options.seconds = -4", 2),
    ('"seconds": 90', '"seconds": 1e1000', "options.seconds = Infinity", 2),
    ('"seconds": 90', '"seconds": null', "options.seconds = null", 2),
    ('"warmup_s": 5', '"warmup_s": "5"', 'metrics.warmup_s = "5"', 2),
    ('"warmup_s": 5', '"warmup_s": -1', "metrics.warmup_s = -1", 2),
    ('"warmup_s": 5', '"warmup_s": NaN', "metrics.warmup_s = NaN", 2),
    ('"warmup_s": 5', '"warmup_s": 90', "metrics.warmup_s = 90, options.seconds = 90", 2),
    ('"warmup_s": 5', '"warmup_s": 91', "metrics.warmup_s = 91, options.seconds = 90", 2),
    ('"options": {"seconds": 90}', '"options": {}, "options": {"seconds": 90}', "powielone pole 'options'", 2),
    ('"seconds": 90', r'"s\u0065conds": 90, "seconds": 90', "powielone pole 'options.seconds'", 2),
    ('"warmup_s": 5', '"warmup_s": 15, "warmup_s": 5', "powielone pole 'metrics.warmup_s'", 2),
])
def test_plan_validates_window_declarations(tmp_path, monkeypatch, capsys, before, after, diagnostic, expected):
    for api in ("d3d11", "d3d12"):
        write_report(tmp_path, api, f"Direct3D{api[-2:]}", 17.5)
        write_meta(tmp_path, api, SCENE)
    path = tmp_path / "d3d12/pc-report.json"
    payload = path.read_text(encoding="utf-8")
    assert before in payload
    path.write_text(payload.replace(before, after, 1), encoding="utf-8")

    code, output = run_summary(tmp_path, monkeypatch, capsys, "--expect", "60=1")
    assert code == expected
    assert diagnostic in output
    assert "Pokrycie trybu 60 FPS: Direct3D11=1/1, Direct3D12=1/1. komplet." in output
    assert "| d3d12 | Direct3D12 | PASS |" in output
    if expected:
        assert any(str(path) in line and diagnostic in line for line in output.splitlines())
    else:
        assert "Brak poprawnej wartości: d3d12." in output
        assert "Pokrycie obu API kompletne." in output
    code, output = run_summary(tmp_path, monkeypatch, capsys)
    assert code == 0
    assert diagnostic not in output
