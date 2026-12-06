import json
from pathlib import Path
import subprocess
import sys

from PIL import Image
import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/gate3_evidence.py"
BASE_MAP = "Assets/qa_concrete.png"


@pytest.mark.parametrize(
    "materials, measured, range_failures, coverage, exempt",
    [
        ([("wall", "Lit", 1, 512)], 1, 0, [], []),
        ([("wall", "Lit", 1, 50)], 1, 1, [], []),
        ([("wall", "Lit", 0, 0)], 0, 0, [("wall", None)], []),
        ([("wall", "Lit", 1, 512), ("roof", "Lit", 0, 0)], 1, 0, [("roof", None)], []),
        ([("wall", "Lit", 1, 50), ("roof", "Lit", 0, 0)], 1, 1, [("roof", None)], []),
        ([("M_impostor_tree", "Lit", 0, 0), ("M_marking_white", "Kamion/World PBR", 0, 0)],
         0, 0, [], ["M_impostor_tree", "M_marking_white"]),
        ([("terrain", "Kamion/World Surface", 0, 0), ("road", "Kamion/World PBR", 0, 0)],
         0, 0, [("terrain", "world_planar"), ("road", "undetermined")], []),
        ([], 0, 0, [], []),
    ],
)
def test_texel_density_cli(tmp_path, valid_audit, materials, measured, range_failures, coverage, exempt):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light, colour in (("clear", "gray"), ("overcast", "silver")):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), colour).save(render)

    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    flat = audit["materials"][0]
    flat["area_m2"] = 0
    for name, shader, area, density in materials:
        audit["materials"].append(dict(flat, name=name, path=f"Assets/{name}.mat", shader=shader,
                                       base_map=BASE_MAP, area_m2=area, texel_per_m_mean=density,
                                       texel_per_m_min=density, texel_per_m_max=density))
    if materials:
        audit["textures"] = [{"path": BASE_MAP, "est_android_bytes": 16,
                              "eff_w": 4, "eff_h": 4, "format": "ASTC_4x4"}]
        texture = tmp_path / "game" / BASE_MAP
        texture.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray").save(texture)
    valid_audit.write_text(json.dumps(audit), encoding="utf-8")

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    failures = range_failures + len(coverage)
    assert cli.returncode == int(failures > 0), cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    check = result["checks"]["texel_density"]
    assert result["overall"] == check["verdict"] == ("FAIL" if failures else "PASS")
    assert all(verdict == "PASS" for key, verdict in result["verdicts"].items() if key != "texel_density")
    assert check["materials_measured"] == measured
    assert check["untextured_materials"] == 1
    assert check["fail"] == failures
    assert check["range_failures"] == len(check["failing"]) == range_failures
    assert len(check["coverage_errors"]) == len(coverage)
    assert check["exempt"] == exempt
    for row, (name, projection) in zip(check["coverage_errors"], coverage):
        path = f"Assets/{name}.mat"
        expected = {"name": name, "path": path, "base_map": BASE_MAP, "reason": "no_measurement_area"}
        if projection:
            expected["projection"] = projection
            assert f"projection: `{projection}`" in report
        assert row == expected
        assert f"FAIL {name}: no_measurement_area for material `{path}` with base map `{BASE_MAP}`" in report
    for name in exempt:
        assert f"EXEMPT {name}" in report
