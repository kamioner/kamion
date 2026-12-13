"""Offline regression for cab textures with Blender and 8×8 PNGs."""

import json
from pathlib import Path
import shutil
import subprocess

from PIL import Image
import pytest


REPO = Path(__file__).resolve().parents[2]
EXPORT = REPO / "art-source/truck/interior/export/cab_interior_manifest.json"
CHECKER = REPO / "tools/blender/truck/interior/check_export.py"
BLENDER = shutil.which("blender")


@pytest.fixture
def cab_export(tmp_path):
    manifest = json.loads(EXPORT.read_text(encoding="utf-8"))
    root = tmp_path / "textures"
    manifest["textures_root"] = root.as_posix()

    def copy_map(tier, original):
        path = root / tier / Path(original).name
        path.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(REPO / original, path)
        return path.as_posix()

    for material in manifest["materials"].values():
        for tier, entry in material.get("textures", {}).items():
            for role in entry.keys() - {"size"}:
                entry[role] = copy_map(tier, entry[role])
    for info in manifest["lods"].values():
        for tier, entry in info["ao_atlas"].items():
            entry["path"] = copy_map(tier, entry["path"])
    return manifest


@pytest.mark.skipif(BLENDER is None, reason="Blender is required for the cab export check")
@pytest.mark.parametrize("case", [
    "valid", "swap_content", "wrong_channels", "wrong_role", "wrong_ao", "missing_grime_entry",
    "missing_grime_file", "missing_grime_entry_and_file", "wrong_implicit_grime_channels", "absent_detail",
])
def test_cab_export_texture_contract(cab_export, tmp_path, case):
    manifest = cab_export
    materials = manifest["materials"]
    plastic = materials["MI_Cab_Plastic"]["textures"]["High"]
    rubber = materials["MI_Cab_Rubber"]["textures"]["High"]
    glass = materials["MI_Cab_Glass"]
    expected_error = None
    if case == "swap_content":
        detail, normal = Path(rubber["detail"]), Path(rubber["normal"])
        with Image.open(detail) as a, Image.open(normal) as b:
            assert a.mode == b.mode == "RGBA" and a.size == b.size
        first = detail.read_bytes()
        detail.write_bytes(normal.read_bytes())
        normal.write_bytes(first)
        expected_error = ("MI_Cab_Rubber/High/detail", "SHA-256")
    elif case == "wrong_channels":
        # Rename the RGB normal as Detail, preserving the filename and square size under test.
        shutil.copyfile(plastic["normal"], plastic["detail"])
        expected_error = ("MI_Cab_Plastic/High/detail", "T_Cab_Plastic_Detail.png", "RGB (3 channels); expected 8-bit RGBA")
    elif case == "wrong_role":
        rubber["detail"] = rubber["normal"]  # Both are RGBA.
        expected_error = ("MI_Cab_Rubber/High/detail", "T_Cab_Rubber_Normal.png", "expected path")
    elif case == "wrong_ao":
        ao = manifest["lods"]["LOD2"]["ao_atlas"]["Medium"]["path"]
        shutil.copyfile(plastic["detail"], ao)
        expected_error = ("LOD2/Medium/ao_atlas", "T_Cab_AO_LOD2.png", "RGBA (4 channels); expected 8-bit grayscale")
    elif case == "missing_grime_entry":
        glass.pop("textures")
    elif case in ("missing_grime_file", "missing_grime_entry_and_file", "wrong_implicit_grime_channels"):
        entry = glass["textures"]["High"]
        path = Path(entry["grime"])
        if case == "wrong_implicit_grime_channels":
            entry.pop("grime")
            Image.new("RGB", (8, 8), (96, 182, 63)).save(path)
            expected_error = ("MI_Cab_Glass/High/grime", path.name, "RGB (3 channels); expected 8-bit RGBA")
        else:
            if case == "missing_grime_entry_and_file":
                entry.pop("grime")
            path.unlink()
            expected_error = ("MI_Cab_Glass/High/grime", path.name, "No such file")
    elif case == "absent_detail":
        plastic.pop("detail")
        expected_error = ("MI_Cab_Plastic/High/detail", "T_Cab_Plastic_Detail.png", "missing or invalid path")

    path = tmp_path / "manifest.json"
    path.write_text(json.dumps(manifest), encoding="utf-8")
    result = subprocess.run(
        [BLENDER, "-b", "--factory-startup", "--python-exit-code", "1", "--python", str(CHECKER),
         "--", "--textures-only", "--manifest", str(path)],
        cwd=REPO, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=60,
    )
    print(result.stdout)
    if expected_error is None:
        assert result.returncode == 0 and "CHECK PASS" in result.stdout, result.stdout
    else:
        assert result.returncode == 1 and "CHECK FAIL" in result.stdout, result.stdout
        assert any(all(fragment in line for fragment in expected_error) for line in result.stdout.splitlines()), result.stdout
        if case == "swap_content":
            assert "MI_Cab_Rubber/High/normal" in result.stdout
