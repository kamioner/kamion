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
BYTE_FIELD = "est_android_bytes"
INVALID_BYTE_COUNTS = {
    "missing-bytes": None,
    "negative-bytes": -2_000_000,
    "fractional-bytes": 1.5,
    "float-bytes": 1.0,
    "boolean-bytes": True,
    "text-bytes": "1000000",
    "out-of-range-bytes": 2**63,
    "invalid-within-budget": False,
}


@pytest.mark.parametrize(("case", "mb", "errors", "over_budget", "missing_materials"), [
    ("empty", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS), (), ()),
    ("ultra-only", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS[:-1]), (), ()),
    ("duplicate", 64, ("Duplicate tier High: tiers[2], tiers[4]",), (), ()),
    ("invalid", 64, ("tiers[2] (High): budgetTextureMB must be a positive finite number",), (), ()),
    ("over-budget", 258, (), ALL_TIERS[:-1], ()),
    ("within-budget", 64, (), (), ()),
    ("low-over-budget", 66, (), ("Low",), ()),
    ("zero-bytes", 64, (), (), ()),
    *((case, 65, (), ("Low",), ()) for case in INVALID_BYTE_COUNTS if case != "invalid-within-budget"),
    ("invalid-within-budget", 64, (), (), ()),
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
    invalid_bytes = case in INVALID_BYTE_COUNTS
    if invalid_bytes or case == "zero-bytes":
        extra_texture = dict(audit["textures"][0], path="Assets/extra.png")
        if case == "missing-bytes":
            del extra_texture[BYTE_FIELD]
        else:
            extra_texture[BYTE_FIELD] = INVALID_BYTE_COUNTS.get(case, 0)
        audit["textures"].append(extra_texture)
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
    expected = "PASS" if case in ("within-budget", "zero-bytes", "matching-map", "shared-map") else "FAIL"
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
    assert budget["textures"] == len(audit["textures"])
    assert budget["texture_byte_errors"] == ([
        {"index": mb, "path": "Assets/extra.png", "field": BYTE_FIELD, "reason": "expected a nonnegative Int64"},
    ] if invalid_bytes else [])
    if invalid_bytes:
        assert f"- FAIL textures[{mb}] (`Assets/extra.png`): `{BYTE_FIELD}`" in markdown
        assert "Excluded from the byte estimate." in markdown
        assert all(row["path"] != "Assets/extra.png" for row in budget["largest"])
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
