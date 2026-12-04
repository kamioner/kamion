"""Gate 3 CLI verdicts follow coverage of required editor renders."""
import json
from pathlib import Path
import subprocess
import sys

from PIL import Image
import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/gate3_evidence.py"
REQUIRED = "main-camera:High-overcast"
EXTRA = "High-overcast/other.png"
DUPLICATE = "High-overcast/Main_Camera.png"


@pytest.mark.parametrize(
    "overcast, reused, code, covered, missing, extras, collisions, id_collisions",
    [
        (["Main_Camera.png"], [], 0, 4, [], [], [], []),
        (["other.png"], [], 1, 3, [REQUIRED], [EXTRA], [], []),
        (["main-camera.png", "other.png"], [], 0, 4, [], [EXTRA], [], []),
        (["main-camera.png", "Main_Camera.png"], [], 1, 3, [], [],
         [{"key": REQUIRED, "files": [DUPLICATE, "High-overcast/main-camera.png"]}], []),
        (["main-camera.png"], ["Main_Camera"], 1, 0, [], [], [], [["main-camera", "Main_Camera"]]),
    ],
    ids=["complete", "same-count-replacement", "extra", "filename-collision", "camera-id-collision"],
)
def test_required_editor_renders(tmp_path, overcast, reused, code, covered, missing, extras, collisions, id_collisions):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text(json.dumps({
        "cameras": [{"id": "main-camera"}],
        "reuse_from_control_cameras": reused,
    }), encoding="utf-8")
    for folder, files in {
        "Low-clear": ["main-camera.png"],
        "Low-overcast": ["main-camera.png"],
        "High-clear": ["main-camera.png"],
        "High-overcast": overcast,
    }.items():
        target = tmp_path / "renders" / folder
        target.mkdir(parents=True)
        for name in files:
            color = "black" if name == "other.png" else "gray"
            Image.new("RGB", (4, 4), color).save(target / name)

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "Low,High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    check = result["checks"]["editor_renders_complete"]
    assert check["verdict"] == result["overall"] == ("PASS" if code == 0 else "FAIL")
    assert (check["rendered"], check["expected"]) == (covered, 4)
    assert check["missing"] == missing
    assert check["extras"] == extras
    assert check["collisions"] == collisions
    assert check["camera_id_collisions"] == id_collisions
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert f"{covered}/4 required renders." in report
    for key in missing:
        assert f"missing `{key}`" in report
    for path in extras:
        assert f"extra PNG `{path}`" in report
    if collisions:
        assert f"render name collision for `{REQUIRED}` (`{DUPLICATE}`," in report
    if id_collisions:
        assert "camera ID collision (`main-camera`, `Main_Camera`)" in report
