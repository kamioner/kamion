"""Player entry points must consume the tracked, mastered vehicle bank."""
from pathlib import Path

import pytest


ROOT = Path(__file__).resolve().parents[2]
EDITOR = ROOT / "game/Assets/_Project/Editor"


@pytest.mark.parametrize("target,entry", [("windows", "BuildWindowsPlayer"), ("android", "BuildAndroidApk")])
def test_player_build_uses_committed_vehicle_audio(target, entry):
    script = (ROOT / f"scripts/build-{target}.ps1").read_text(encoding="utf-8")
    assert entry in script
    assert "render_all.py" not in script
    commands = (EDITOR / "Build/BuildCommands.cs").read_text(encoding="utf-8")
    method = f"Build{target.title()}"
    assert f"exit = {method}(" in commands.split(f"void {entry}()", 1)[1].split("\n        }", 1)[0]
    body = commands.split(f"int {method}(", 1)[1].split("\n        }", 1)[0]
    assert "VehicleAudioImporter.RequireLibraryForBuild();" in body
    importer = (EDITOR / "Audio/VehicleAudioImporter.cs").read_text(encoding="utf-8")
    check = importer.split("void RequireLibraryForBuild()", 1)[1].split("\n        }", 1)[0]
    assert "LoadAssetAtPath<VehicleAudioLibrary>" in check
    assert "Import(" not in check and "ImportBatch(" not in check
