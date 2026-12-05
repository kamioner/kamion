"""Replay Windows #12 scene rosters offline using both tracked build plans."""
from __future__ import annotations

import importlib
from pathlib import Path

import pytest

SCRIPTS = Path(__file__).resolve().parents[2] / "scripts"
BASE_SCENES = [
    "Assets/_Project/Core/Scenes/Boot.unity",
    "Assets/_Project/World/Scenes/DrivingLab.unity",
]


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
    monkeypatch.setattr("sys.argv", ["build12-scope.py", "--stage", str(stage), "--mode", "scenes", "--log", str(log)])

    def run(scenes):
        log.write_text("[BUILD] Windows x64 synthetic scenes=[" + ", ".join(scenes) + "]\n", encoding="utf-8")
        return scope_cli.main()

    return run, BASE_SCENES + region_scenes


def test_complete_region_scene_roster(build12, capsys):
    run, scenes = build12
    assert run(scenes) == 0
    assert not capsys.readouterr().err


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
