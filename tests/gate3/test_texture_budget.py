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
DUPLICATE_PATH = "Assets/World/Materials/qa_roof.png"
DUPLICATE_TEXTURES = {
    "same-path-below-budget": (1_000_000,),
    "same-path-at-budget": (1_000_000,),
    "conflicting-path-below-budget": (2_000_000, 3_000_000),
}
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
INVALID_DIMENSIONS = {
    f"{field}-{name}": {field: value}
    for field in ("eff_w", "eff_h")
    for name, value in {
        "zero": 0, "negative": -1, "missing": None, "text": "1024",
        "fractional": 1.5, "float": 1024.0, "boolean": True,
    }.items()
}
INVALID_DIMENSIONS["mixed-dimensions"] = {"eff_w": 0, "eff_h": False}
VALID_ASTC_FORMATS = {
    "astc-auto": "Automatic(ASTC_6x6)",
    "astc-explicit": "ASTC_12x12",
    "astc-hdr": "ASTC_HDR_4x4",
    "astc-legacy": "ASTC_RGBA_5x5",
    "astc-graphics": "RGBA_ASTC8X8_UNorm",
    "astc-graphics-hdr": "RGBA_ASTC10X10_UFloat",
    "astc-graphics-suffix": "ASTC_6x6_SRGB",
}
INVALID_ASTC_FORMATS = {
    "astc-zero-width": "ASTC_0x6",
    "astc-zero-height": "ASTC_6x0",
    "astc-too-large": "ASTC_999x999",
    "astc-rectangular": "ASTC_5x4",
    "astc-incomplete": "Automatic(ASTC_6x)",
    "astc-bad-wrapper": "Automatic(ASTC_6x6",
    "astc-bad-graphics": "RGBA_ASTC0X6_UNorm",
    "astc-mixed": "ASTC_0x6",
}


@pytest.mark.parametrize(("case", "mb", "errors", "over_budget", "missing_materials"), [
    ("empty", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS), (), ()),
    ("ultra-only", 258, tuple(f"Missing tier: {name}" for name in ALL_TIERS[:-1]), (), ()),
    ("duplicate", 64, ("Duplicate tier High: tiers[2], tiers[4]",), (), ()),
    ("invalid", 64, ("tiers[2] (High): budgetTextureMB must be a positive finite number",), (), ()),
    ("over-budget", 258, (), ALL_TIERS[:-1], ()),
    ("within-budget", 64, (), (), ()),
    ("low-over-budget", 65, (), ("Low",), ()),
    ("same-path-below-budget", 59, (), ALL_TIERS, ()),
    ("same-path-at-budget", 63, (), ALL_TIERS, ()),
    ("conflicting-path-below-budget", 59, (), ALL_TIERS, ()),
    ("zero-bytes", 64, (), (), ()),
    *((case, 65, (), ("Low",), ()) for case in INVALID_BYTE_COUNTS if case != "invalid-within-budget"),
    ("invalid-within-budget", 64, (), (), ()),
    ("oversized", 64, (), (), ()),
    ("uncompressed", 64, (), (), ()),
    *((case, 1, (), (), ()) for case in VALID_ASTC_FORMATS),
    *((case, 2 if case == "astc-mixed" else 1, (), (), ()) for case in INVALID_ASTC_FORMATS),
    *((case, 64, (), (), ()) for case in INVALID_DIMENSIONS),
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
    duplicate_sizes = DUPLICATE_TEXTURES.get(case, ())
    if duplicate_sizes:
        texture = dict(audit["textures"][0], path=DUPLICATE_PATH)
        audit["textures"].append(texture)
        audit["textures"].extend(dict(texture, est_android_bytes=size) for size in duplicate_sizes)
        (tmp_path / "gate3-evidence.json").write_text('{"overall": "PASS"}', encoding="utf-8")
        (tmp_path / "gate3-evidence.md").write_text("Overall: **PASS**\n", encoding="utf-8")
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
    elif case in VALID_ASTC_FORMATS:
        audit["textures"][0]["format"] = VALID_ASTC_FORMATS[case]
    elif case in INVALID_ASTC_FORMATS:
        audit["textures"][0]["format"] = INVALID_ASTC_FORMATS[case]
    if case == "astc-mixed":
        audit["textures"][1]["eff_w"] = 4096
    invalid_dimensions = INVALID_DIMENSIONS.get(case, {})
    for field, value in invalid_dimensions.items():
        if value is None:
            del audit["textures"][0][field]
        else:
            audit["textures"][0][field] = value
    if case == "mixed-dimensions":
        audit["textures"][1]["eff_w"] = 4096
        audit["textures"][2]["format"] = "RGBA32"
    valid_audit.write_text(json.dumps(audit), encoding="utf-8")

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    passing = ("within-budget", "zero-bytes", "matching-map", "shared-map", *VALID_ASTC_FORMATS)
    expected = "PASS" if case in passing else "FAIL"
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
    assert budget["estimated_mb_complete"] is not bool(duplicate_sizes or invalid_bytes or missing_materials)
    if duplicate_sizes:
        indices = list(range(mb, mb + 1 + len(duplicate_sizes)))
        assert budget["duplicate_texture_paths"] == [{"path": DUPLICATE_PATH, "indices": indices}]
        assert all(row["path"] != DUPLICATE_PATH for row in budget["largest"])
        entries = ", ".join(f"textures[{index}]" for index in indices)
        assert f"- FAIL duplicate texture path `{DUPLICATE_PATH}`: {entries}." in markdown
        assert f"incomplete estimate: {float(mb)} MB" in markdown
    else:
        assert budget["duplicate_texture_paths"] == []
    assert budget["texture_byte_errors"] == ([
        {"index": mb, "path": "Assets/extra.png", "field": BYTE_FIELD, "reason": "expected a nonnegative Int64"},
    ] if invalid_bytes else [])
    if invalid_bytes:
        assert f"- FAIL textures[{mb}] (`Assets/extra.png`): `{BYTE_FIELD}`" in markdown
        assert "Excluded from the byte estimate." in markdown
        assert all(row["path"] != "Assets/extra.png" for row in budget["largest"])
    assert budget["texture_dimension_errors"] == [
        {"index": 0, "path": "tex-0.png", "field": field, "reason": "expected a positive integer"}
        for field in invalid_dimensions
    ]
    for field in invalid_dimensions:
        assert f"- FAIL textures[0] (`tex-0.png`): `{field}` expected a positive integer." in markdown
    format_errors = budget["texture_format_errors"]
    if case in INVALID_ASTC_FORMATS:
        fmt = INVALID_ASTC_FORMATS[case]
        reason = ("expected a Unity ASTC format with a complete block size"
                  if case in ("astc-incomplete", "astc-bad-wrapper")
                  else "unsupported Unity ASTC block size (expected 4x4, 5x5, 6x6, 8x8, 10x10 or 12x12)")
        assert format_errors == [{"index": 0, "path": "tex-0.png", "format": fmt, "reason": reason}]
        assert f"- FAIL textures[0] (`tex-0.png`): `format` `{fmt!r}`: {reason}." in markdown
    else:
        assert not format_errors
    if invalid_dimensions:
        assert budget["largest"][0] == {
            "path": "tex-0.png", "size": "invalid dimensions", "format": "ASTC_4x4", "mb": 1.0,
        }
    assert budget["missing_base_maps"] == [{"name": name, "path": BASE_MAP} for name in missing_materials]
    for name in missing_materials:
        assert f"- FAIL {name}: base map `{BASE_MAP}` missing from texture inventory." in markdown
    assert budget["tier_errors"] == list(errors)
    assert [row["tier"] for row in budget["per_tier"] if row["status"] == "FAIL"] == list(over_budget)
    assert len(budget["over_max_dim"]) == int(case in ("oversized", "mixed-dimensions", "astc-mixed"))
    assert budget["uncompressed_large_count"] == int(case in ("uncompressed", "mixed-dimensions"))
    if case in ("mixed-dimensions", "astc-mixed"):
        assert budget["over_max_dim"] == [{"path": "tex-1.png", "size": "4096x1024"}]
        assert "- FAIL `tex-1.png`: 4096x1024 exceeds 2048 px." in markdown
    if case == "mixed-dimensions":
        assert budget["uncompressed_large"] == [{"path": "tex-2.png", "size": "1024x1024", "format": "RGBA32"}]
        assert "- FAIL `tex-2.png`: uncompressed 1024x1024 RGBA32 exceeds" in markdown
    for error in errors:
        assert f"- FAIL {error}" in markdown
    for row in budget["per_tier"]:
        if duplicate_sizes:
            assert row["corridor_textures_mb"] == mb
            assert f"- {row['tier']}: FAIL due to duplicate texture paths" in markdown
        else:
            assert f"- {row['tier']}: {float(mb)} MB vs budget {row['budget_mb']} MB: {row['status']}" in markdown
