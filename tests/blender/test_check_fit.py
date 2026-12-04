"""Exercise the cab fit CLI with the tracked exterior and four interior FBX inputs."""

import json
from pathlib import Path
import shutil
import subprocess

import pytest


REPO = Path(__file__).resolve().parents[2]
CHECKER = REPO / "tools/blender/truck/check_fit.py"
REFERENCE = REPO / "art-source/truck/interior/export/SM_CabInterior_LOD1.fbx"
BLENDER = shutil.which("blender")


def run_blender(script, *args):
    return subprocess.run(
        [BLENDER, "-b", "--factory-startup", "--python-exit-code", "2",
         "--python", str(script), "--", *map(str, args)],
        cwd=REPO, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        text=True, timeout=60,
    )


@pytest.mark.skipif(BLENDER is None, reason="Blender is required for the cab fit check")
@pytest.mark.parametrize(("case", "count", "outside_glass", "code"), [
    ("reference", 24_600, 0, 0),
    ("anchor-only", 0, 0, 1),
    ("filtered-only", 0, 0, 1),
    ("glass-penetration", 1503, 3, 1),
])
def test_check_fit(tmp_path, case, count, outside_glass, code):
    interior = REFERENCE
    if case != "reference":
        interior = tmp_path / f"{case}.fbx"
        fixture = run_blender(Path(__file__).with_name("check_fit_fixture.py"), case, interior)
        assert fixture.returncode == 0 and interior.is_file(), fixture.stdout

    report = tmp_path / f"{case}.json"
    result = run_blender(CHECKER, "--interior", interior, "--report", report)
    assert report.is_file(), result.stdout
    data = json.loads(report.read_text(encoding="utf-8"))
    print(f"{case}: exit={result.returncode}, tested={data['verts_tested']}, "
          f"outside={data['verts_outside']}, glass={data['verts_outside_glass_zone']}, "
          f"fraction={data['outside_fraction']}, pass={data['pass']}, "
          f"error={data.get('error')}")
    assert data["frame_check_windscreen_a2"] is True
    assert data["verts_tested"] == count
    assert data["verts_outside"] == data["verts_outside_glass_zone"] == outside_glass
    assert data["outside_fraction"] <= 0.002
    assert result.returncode == code, result.stdout
    assert data["pass"] is (code == 0)
    if count == 0:
        assert "No interior vertices to test after filtering" in data["error"]
        assert data["error"] in result.stdout
