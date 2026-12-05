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
@pytest.mark.usefixtures("valid_audit")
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


@pytest.mark.parametrize(
    "case, audit_status, code",
    [
        ("valid", None, 0),
        ("no_mesh_coverage", None, 1),
        ("missing_normals", None, 1),
        ("missing", "missing", 1),
        ("bad_json", "invalid", 1),
        ("bad_encoding", "invalid", 1),
        ("wrong_structure", "invalid", 1),
        ("unreadable", "unreadable", 1),
    ],
)
def test_audit_input_with_complete_editor_renders(tmp_path, valid_audit, case, audit_status, code):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray").save(render)

    if case in ("valid", "no_mesh_coverage", "missing_normals"):
        audit = json.loads(valid_audit.read_text(encoding="utf-8"))
        if case == "missing_normals":
            audit["mesh_summary"]["missing_normals"] = 1
            audit["meshes"][0]["has_normals"] = False
        else:
            audit["meshes"] = []  # The exporter lists only problematic meshes.
            audit["mesh_summary"]["checked"] = int(case == "valid")
        valid_audit.write_text(json.dumps(audit), encoding="utf-8")
    elif case in ("missing", "unreadable"):
        valid_audit.unlink()
        if case == "unreadable":
            valid_audit.mkdir()
    elif case == "bad_json":
        valid_audit.write_text("{", encoding="utf-8")
    elif case == "bad_encoding":
        valid_audit.write_bytes(b"\xff")
    elif case == "wrong_structure":
        valid_audit.write_text("{}", encoding="utf-8")

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    overall = "FAIL" if code else "PASS"
    assert result["overall"] == overall
    assert f"Overall: **{overall}**" in report
    checks = result["checks"]
    assert checks["editor_renders_complete"]["verdict"] == "PASS"
    assert checks["editor_renders_complete"]["rendered"] == 2
    assert checks["frame_exposure"]["verdict"] == "PASS"
    assert "2/2 required renders." in report
    sheet = result["sheets"]["eye"]
    assert sheet["editor_renders"] == 2
    assert (tmp_path / sheet["sheet"]).is_file()
    if audit_status:
        assert checks["audit_input"]["status"] == audit_status
        assert checks["audit_input"]["path"] == str(valid_audit)
        assert result["verdicts"]["audit_input"] == "FAIL"
        assert "meshes_normals_uv" not in checks
        assert "## audit_input: FAIL" in report
        assert f"`{valid_audit}`: **{audit_status}**" in report
        assert "Geometry and material checks were not run." in report
    else:
        assert "audit_input" not in checks
        mesh_check = checks["meshes_normals_uv"]
        assert mesh_check["verdict"] == overall
        assert mesh_check["meshes_checked"] == int(case != "no_mesh_coverage")
        assert mesh_check["missing_normals"] == int(case == "missing_normals")
        if case == "no_mesh_coverage":
            assert "No mesh audit coverage" in mesh_check["coverage_error"]
            assert mesh_check["coverage_error"] in report
