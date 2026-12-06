"""Gate 3 CLI regression coverage for texture budgets with complete renders."""
import json
import subprocess
import sys
from pathlib import Path

import pytest
from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/gate3_evidence.py"
ALL_TIERS = ("Low", "Medium", "High", "Ultra")
BASE_MAP = "Assets/qa_wall.png"


@pytest.mark.parametrize(("case", "mb", "errors", "over_budget", "missing_materials"), [
    ("empty", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS), (), ()),
    ("ultra-only", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS[:-1]), (), ()),
    ("duplicate", 64, ("Duplicate tier High: tiers[2], tiers[4]",), (), ()),
    ("invalid", 64, ("tiers[2] (High): budgetTextureMB must be a positive finite number",), (), ()),
    ("over-budget", 258, (), ALL_TIERS[:-1], ()),
    ("within-budget", 64, (), (), ()),
    ("oversized", 64, (), (), ()),
    ("uncompressed", 64, (), (), ()),
    ("missing-map", 0, (), (), ("wall",)),
    ("unrelated-map", 1, (), (), ("wall",)),
    ("matching-map", 1, (), (), ()),
    ("shared-map", 1, (), (), ()),
    ("shared-missing-map", 0, (), (), ("wall", "wall_shared")),
])
def test_texture_budget_cli(tmp_path, valid_audit, case, mb, errors, over_budget, missing_materials):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray" if light == "clear" else "silver").save(render)

    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    tiers = audit["tiers"]
    if case == "empty":
        tiers.clear()
    elif case == "ultra-only":
        del tiers[:-1]
    elif case == "duplicate":
        tiers.append(tiers[2].copy())
    elif case == "invalid":
        tiers[2]["budgetTextureMB"] = "256"

    audit["textures"] = [
        {"path": f"tex-{i}.png", "est_android_bytes": 1_000_000,
         "eff_w": 1024, "eff_h": 1024, "format": "ASTC_4x4"}
        for i in range(mb)
    ]
    if case.endswith("-map") or case == "oversized":
        texture = tmp_path / "game" / BASE_MAP
        texture.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray").save(texture)
        material = dict(audit["materials"][0], name="wall", base_map=BASE_MAP,
                        texel_per_m_mean=512, texel_per_m_min=512, texel_per_m_max=512)
        audit["materials"].append(material)
        if case in ("shared-map", "shared-missing-map"):
            audit["materials"].append(dict(material, name="wall_shared"))
        if case in ("matching-map", "shared-map", "oversized"):
            audit["textures"][0].update(path=BASE_MAP, eff_w=2048, eff_h=2048)
    if case == "oversized":
        audit["textures"][0]["eff_w"] = 4096
    elif case == "uncompressed":
        audit["textures"][0]["format"] = "RGBA32"
    valid_audit.write_text(json.dumps(audit), encoding="utf-8")

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    expected = "PASS" if case in ("within-budget", "matching-map", "shared-map") else "FAIL"
    assert cli.returncode == int(expected == "FAIL"), cli.stderr
    report = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    markdown = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert report["overall"] == expected
    assert f"Overall: **{expected}**" in markdown
    assert f"## textures_within_budget: {expected}" in markdown
    checks = report["checks"]
    assert all(check["verdict"] == "PASS" for name, check in checks.items()
               if name != "textures_within_budget")
    budget = checks["textures_within_budget"]
    assert budget["verdict"] == expected
    assert budget["estimated_mb"] == mb
    assert budget["textures"] == mb
    assert budget["missing_base_maps"] == [{"name": name, "path": BASE_MAP} for name in missing_materials]
    for name in missing_materials:
        assert f"- FAIL {name}: base map `{BASE_MAP}` missing from texture inventory." in markdown
    assert budget["tier_errors"] == list(errors)
    assert [row["tier"] for row in budget["per_tier"] if row["status"] == "FAIL"] == list(over_budget)
    assert len(budget["over_max_dim"]) == int(case == "oversized")
    assert budget["uncompressed_large_count"] == int(case == "uncompressed")
    for error in errors:
        assert f"- FAIL {error}" in markdown
    for row in budget["per_tier"]:
        assert f"- {row['tier']}: {float(mb)} MB vs budget {row['budget_mb']} MB: {row['status']}" in markdown
