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
        ([("wall", "Lit", 1.7e308, 512), ("roof", "Lit", 1.7e308, 512)], 2, 0, [], []),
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
def test_texel_density_cli(run_texel_audit, materials, measured, range_failures, coverage, exempt):
    statistics = []
    for name, shader, area, density in materials:
        statistics.append(dict(name=name, path=f"Assets/{name}.mat", shader=shader, area_m2=area,
                               texel_per_m_mean=density, texel_per_m_min=density, texel_per_m_max=density))
    failures = range_failures + len(coverage)
    check, report = run_texel_audit(statistics, failures)
    assert check["materials_measured"] == measured
    assert check["range_failures"] == len(check["failing"]) == range_failures
    assert check["statistic_errors"] == []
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


@pytest.mark.parametrize(
    "values, invalid_fields",
    [
        ((256, 512, 400), ("min", "mean", "max")),
        ((600, 512, 768), ("min", "mean", "max")),
        ((512.001, 512, 512), ("min", "mean", "max")),
        ((256, 512, 511.998), ("min", "mean", "max")),
        ((256, 512, "1e309"), ("max",)),
        ((256, float("nan"), 768), ("mean",)),
        ((False, 512, 768), ("min",)),
        ((256, "512", 768), ("mean",)),
        ((256, 512), ("max",)),
        ((-1, 512, 768), ("min",)),
        ((256, 512, None), ("max",)),
        ((256, 512, 511.999), ()),
        ((512.001, 512, 768), ()),
        ((512, 512, 512), ()),
    ],
)
def test_texel_statistics_cli(run_texel_audit, values, invalid_fields):
    material = dict(name="wall", path="Assets/wall.mat", area_m2=1)
    material.update((f"texel_per_m_{field}", value) for field, value in zip(("min", "mean", "max"), values))
    check, report = run_texel_audit([material], int(bool(invalid_fields)))
    assert check["range_failures"] == 0
    assert check["coverage_errors"] == []
    if invalid_fields:
        error, = check["statistic_errors"]
        assert check["materials_measured"] == 0
        assert error["name"] == "wall"
        assert error["path"] == "Assets/wall.mat"
        assert error["fields"] == [f"texel_per_m_{field}" for field in invalid_fields]
        assert "FAIL wall (`Assets/wall.mat`)" in report
    else:
        assert check["materials_measured"] == 1
        assert check["statistic_errors"] == []


@pytest.mark.parametrize(
    "area, reason",
    [
        ({"area_m2": True}, "expected a JSON number"),
        ({"area_m2": "1e309"}, "expected a finite number"),
        ({"area_m2": None}, "expected a JSON number"),
        ({"area_m2": "1"}, "expected a JSON number"),
        ({}, "missing required field"),
    ],
    ids=["boolean", "overflow", "null", "string", "missing"],
)
def test_invalid_material_area_replaces_pass(run_texel_audit, area, reason):
    wall = dict(name="wall", path="Assets/wall.mat", area_m2=1,
                texel_per_m_mean=512, texel_per_m_min=512, texel_per_m_max=512)
    roof = {**wall, "name": "roof", "path": "Assets/roof.mat"}
    del roof["area_m2"]
    roof.update(area)
    error = {"name": "roof", "path": "Assets/roof.mat", "field": "area_m2", "reason": reason}

    before, _ = run_texel_audit([wall], 0)
    assert before["materials_measured"] == 1
    after, report = run_texel_audit([wall, roof], 1, area_errors=[error])
    assert after["area_errors"] == [error]
    assert [row["name"] for row in after["all"]] == ["wall"]
    assert after["materials_measured"] == 1
    assert after["coverage_errors"] == after["statistic_errors"] == []
    assert f"FAIL roof (`Assets/roof.mat`), field `area_m2`: {reason}." in report


@pytest.fixture
def run_texel_audit(tmp_path, valid_audit):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light, colour in (("clear", "gray"), ("overcast", "silver")):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), colour).save(render)

    base_audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    flat = base_audit["materials"][0]
    flat["area_m2"] = 0

    def run(materials, failures, *, area_errors=()):
        audit = {**base_audit, "materials": [flat]}
        for material in materials:
            audit["materials"].append({"shader": "Lit", "base_map": BASE_MAP,
                                       "base_color_srgb": flat["base_color_srgb"], **material})
        if materials:
            audit["textures"] = [{"path": BASE_MAP, "est_android_bytes": 16,
                                  "eff_w": 4, "eff_h": 4, "format": "ASTC_4x4"}]
            texture = tmp_path / "game" / BASE_MAP
            texture.parent.mkdir(parents=True, exist_ok=True)
            Image.new("RGB", (4, 4), "gray").save(texture)
        raw = json.dumps(audit).replace('"1e309"', '1e309')
        valid_audit.write_text(raw, encoding="utf-8")

        cli = subprocess.run(
            [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
             "--phone-dir", str(tmp_path / "phone"), "--region", "test",
             "--tiers", "High", "--lightings", "clear,overcast"],
            capture_output=True, text=True, check=False,
        )
        assert cli.returncode == int(failures > 0), cli.stderr
        assert "Traceback" not in cli.stderr

        def reject_non_json_constant(value):
            pytest.fail(f"Invalid JSON constant: {value}")

        result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"),
                            parse_constant=reject_non_json_constant)
        report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
        check = result["checks"]["texel_density"]
        assert result["overall"] == check["verdict"] == ("FAIL" if failures else "PASS")
        albedo = result["checks"]["albedo_histogram"]
        assert albedo["verdict"] == ("FAIL" if area_errors else "PASS")
        if area_errors:
            assert albedo["area_errors"] == area_errors
            assert albedo["materials_checked"] == 1 + len(materials) - len(area_errors)
        assert all(verdict == "PASS" for key, verdict in result["verdicts"].items()
                   if key not in ("texel_density", "albedo_histogram"))
        assert f"Overall: **{result['overall']}**" in report
        assert check["untextured_materials"] == 1
        assert check["fail"] == failures
        assert (tmp_path / "sheets/eye.png").is_file()
        return check, report

    return run
