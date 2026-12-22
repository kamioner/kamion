"""Replay Windows #12 scene rosters offline using both tracked build plans."""
from __future__ import annotations

import importlib
import json
from pathlib import Path

import pytest

SCRIPTS = Path(__file__).resolve().parents[2] / "scripts"
BASE_SCENES = [
    "Assets/_Project/Core/Scenes/Boot.unity",
    "Assets/_Project/World/Scenes/DrivingLab.unity",
]
OUTPUT = "C:/synthetic/build 12/Kamion.exe"


def build_header(scenes, output=OUTPUT):
    return (f"[BUILD] Windows x64 \u2192 {output} (development=False, worldHigh=True) "
            f"scenes=[{', '.join(scenes)}]\n")


def build_result(status="Succeeded", output=OUTPUT):
    return f"BUILD_RESULT: {status} errors=0 warnings=0 size=1000 time=1s output={output}\n"


def write_build_settings(project, entries):
    settings = project / "ProjectSettings/EditorBuildSettings.asset"
    settings.parent.mkdir(exist_ok=True)
    roster = "".join(f"  - enabled: {enabled}\n    path: {path}\n" for path, enabled in entries)
    settings.write_text(f"EditorBuildSettings:\n  m_Scenes:\n{roster}  m_configObjects: {{}}\n",
                        encoding="utf-8")


@pytest.fixture(params=[(1, 68), (2, 81)], ids=["stage-1", "stage-2"])
def build12(request, tmp_path, monkeypatch):
    monkeypatch.syspath_prepend(str(SCRIPTS))
    scope_cli = importlib.import_module("build12-scope")
    stage, region_count = request.param
    plan = scope_cli.scope(stage)
    assert plan["errors"] == []
    assert len(plan["regionIds"]) == region_count
    assert "bialystok-industrial-c" in plan["regionIds"]

    region_scenes = [scope_cli.cbs.scene_path(region, high=high, tile=tile)
                     for region in plan["regionIds"] for high in (False, True) for tile in (False, True)]
    for path in BASE_SCENES + region_scenes:
        scene = tmp_path / "game" / path
        scene.parent.mkdir(parents=True, exist_ok=True)
        scene.write_bytes(b"%YAML 1.1\n")

    monkeypatch.setattr(scope_cli, "ROOT", tmp_path)
    monkeypatch.setattr(scope_cli, "scope", lambda selected_stage: plan)
    log = tmp_path / "synthetic-build.log"
    write_build_settings(tmp_path / "game", [(scene, 1) for scene in BASE_SCENES])

    def run(scenes=None, *, make_log=None):
        argv = ["build12-scope.py", "--stage", str(stage), "--mode", "scenes"]
        if scenes is not None:
            header = build_header(scenes)
            content = header + build_result() if make_log is None else make_log(header)
            log.write_text(content, encoding="utf-8")
            argv += ["--log", str(log)]
        monkeypatch.setattr("sys.argv", argv)
        return scope_cli.main()

    return run, BASE_SCENES + region_scenes


def test_complete_startup_settings(build12, tmp_path, capsys):
    run, _ = build12
    write_build_settings(tmp_path / "game", [("Assets/Disabled.unity", 0), *[(scene, 1) for scene in BASE_SCENES]])
    assert run() == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("scene", BASE_SCENES, ids=["boot", "driving-lab"])
@pytest.mark.parametrize("defect", ["disabled", "omitted", "missing-file", "empty-file"])
def test_incomplete_startup_settings(build12, tmp_path, capsys, scene, defect):
    run, _ = build12
    project = tmp_path / "game"
    if defect == "disabled":
        write_build_settings(project, [(path, int(path != scene)) for path in BASE_SCENES])
    elif defect == "omitted":
        write_build_settings(project, [(path, 1) for path in BASE_SCENES if path != scene])
    elif defect == "missing-file":
        (project / scene).unlink()
    else:
        (project / scene).write_bytes(b"")

    assert run() == 1
    failure, = capsys.readouterr().err.splitlines()
    assert scene in failure
    reason = {"disabled": "brak włączonego wpisu", "omitted": "brak włączonego wpisu",
              "missing-file": "brak pliku sceny", "empty-file": "pusty plik"}
    assert reason[defect] in failure


@pytest.mark.parametrize("first", [BASE_SCENES[1], "Assets/Extra Scene.unity"], ids=["driving-lab", "space-in-path"])
def test_boot_must_be_first_enabled_scene(build12, tmp_path, capsys, first):
    run, _ = build12
    entries = [(first, 1), (BASE_SCENES[0], 1)]
    if first != BASE_SCENES[1]:
        entries.append((BASE_SCENES[1], 1))
    write_build_settings(tmp_path / "game", entries)
    assert run() == 1
    failure, = capsys.readouterr().err.splitlines()
    assert BASE_SCENES[0] in failure and first in failure
    assert "pierwsza włączona scena" in failure


def test_missing_editor_build_settings(build12, tmp_path, capsys):
    run, _ = build12
    (tmp_path / "game/ProjectSettings/EditorBuildSettings.asset").unlink()
    assert run() == 1
    failure, = capsys.readouterr().err.splitlines()
    assert "Brak pliku" in failure and "EditorBuildSettings.asset" in failure
    assert all(scene in failure for scene in BASE_SCENES)


def test_finished_log_does_not_depend_on_current_startup_settings(build12, tmp_path, capsys):
    run, scenes = build12
    (tmp_path / "game/ProjectSettings/EditorBuildSettings.asset").unlink()
    (tmp_path / "game" / BASE_SCENES[0]).unlink()
    assert run(scenes) == 0
    assert not capsys.readouterr().err


def test_complete_region_scene_roster(build12, capsys):
    run, scenes = build12
    assert run(scenes) == 0
    result = capsys.readouterr()
    audit = json.loads(result.out)["log"]
    assert audit["scenes"] == audit["uniqueScenes"] == len(scenes)
    assert not result.err


@pytest.mark.parametrize("ktl", ["True", "False"], ids=["ktl-true", "ktl-false"])
def test_strict_audit_accepts_experimental_ktl_header(build12, capsys, ktl):
    """GR-I: since 121e194368 BuildCommands.cs logs `, experimentalKtl=...` in the header; the strict
    build-log audit must accept it (the old header without the field keeps passing above)."""
    run, scenes = build12

    def make_log(header):
        return header.replace("worldHigh=True)", f"worldHigh=True, experimentalKtl={ktl})") + build_result()

    assert run(scenes, make_log=make_log) == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize(("make_log", "reason"), [
    (lambda h: h + build_result("Failed"), "Failed"),
    (lambda h: h, "missing BUILD_RESULT"),
    (lambda h: build_result() + h, "missing BUILD_RESULT"),
    (lambda h: h + build_result() + h, "missing BUILD_RESULT"),
    (lambda h: h + build_result() + h.split(" scenes=")[0], "scenes=[...]"),
    (lambda h: h + build_result(output="D:/other/Kamion.exe"), "output mismatch"),
    (lambda h: h + "BUILD_RESULT: Succeeded\n", "missing output="),
    (lambda h: h + build_result() + "BUILD_RESULT: Failed (exception)\n", "Failed"),
    (lambda h: h + build_result("SucceededWithWarnings"), "SucceededWithWarnings"),
    (lambda h: h + "[BUILD] Android APK synthetic\n" + build_result(), "missing BUILD_RESULT"),
], ids=["failed", "no-result", "result-before-header", "retry-without-result", "partial-retry-header",
        "different-output", "no-result-output", "later-exception", "invalid-status", "android-result"])
def test_strict_audit_rejects_unconfirmed_build(build12, capsys, make_log, reason):
    run, scenes = build12
    status = run(scenes, make_log=make_log)
    result = capsys.readouterr()
    assert status != 0
    assert reason in result.err
    assert not result.out


def test_strict_audit_accepts_latest_success_with_equivalent_windows_path(build12, capsys):
    run, scenes = build12

    def retry(header):
        earlier_output = "D:/first/Kamion.exe"
        return (header.replace(OUTPUT, earlier_output) + build_result(output=earlier_output)
                + header + build_result(output=r"c:\synthetic\Build 12\Kamion.exe")
                + "Unity batchmode shutdown\n")

    assert run(scenes, make_log=retry) == 0
    assert not capsys.readouterr().err


@pytest.mark.parametrize("after_release", [False, True], ids=["development-only", "development-retry"])
def test_strict_audit_rejects_successful_development_build(build12, capsys, after_release):
    run, scenes = build12
    development_output = "D:/synthetic/build 12-dev/Kamion.exe"

    def make_log(header):
        release = header + build_result() if after_release else ""
        development = header.replace(OUTPUT, development_output).replace("development=False", "development=True")
        return release + development + build_result(output=development_output)

    assert run(scenes, make_log=make_log) == 2
    captured = capsys.readouterr()
    assert "development=False" in captured.err and "development=True" in captured.err
    assert development_output in captured.err
    assert not captured.out


def test_strict_audit_accepts_release_retry_after_development(build12, capsys):
    run, scenes = build12

    def make_log(header):
        development = header.replace("development=False", "development=True")
        return development + build_result() + header + build_result()

    assert run(scenes, make_log=make_log) == 0
    captured = capsys.readouterr()
    assert json.loads(captured.out)["log"]["uniqueScenes"] == len(scenes)
    assert not captured.err


def test_empty_high_tile_with_complete_log(build12, tmp_path, capsys):
    run, scenes = build12
    scene = "Assets/_Generated/World/bialystok-industrial-c/WorldC_High_Tile.unity"
    path = tmp_path / "game" / scene
    path.write_bytes(b"")

    assert run(scenes) == 1
    failure, = capsys.readouterr().err.splitlines()
    assert "pusty plik" in failure and str(path) in failure


@pytest.mark.parametrize("suffix", ["", "_Tile", "_High", "_High_Tile"])
def test_unexpected_region_scene_without_other_variants(build12, capsys, suffix):
    run, scenes = build12
    extra = f"Assets/_Generated/World/other/World_other{suffix}.unity"
    status = run(scenes + [extra])
    assert capsys.readouterr().err.splitlines() == [f"log: unexpected region scene in the build: {extra}"]
    assert status == 1


@pytest.mark.parametrize("suffix", ["", "_Tile", "_High", "_High_Tile"])
def test_missing_region_scene_reports_its_canonical_path(build12, capsys, suffix):
    run, scenes = build12
    missing = f"Assets/_Generated/World/bialystok-industrial-c/WorldC{suffix}.unity"
    status = run([scene for scene in scenes if scene != missing])
    assert capsys.readouterr().err.splitlines() == [f"log: expected scene not in the build: {missing}"]
    assert status == 1


def test_replacing_high_tile_reports_both_paths(build12, capsys):
    run, scenes = build12
    extra = "Assets/_Generated/World/other/World_other_High_Tile.unity"
    missing = "Assets/_Generated/World/bialystok-industrial-c/WorldC_High_Tile.unity"
    status = run([extra if scene == missing else scene for scene in scenes])
    assert capsys.readouterr().err.splitlines() == [
        f"log: expected scene not in the build: {missing}",
        f"log: unexpected region scene in the build: {extra}",
    ]
    assert status == 1
