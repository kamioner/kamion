"""Unit tests for the offline shared world texture planner & GUID remap simulator."""
from __future__ import annotations

import importlib.util
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MOD_PATH = ROOT / "scripts" / "world_shared_texture_plan.py"
spec = importlib.util.spec_from_file_location("world_shared_texture_plan", MOD_PATH)
assert spec and spec.loader
mod = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = mod
spec.loader.exec_module(mod)


def _write_tex(root: Path, region: str, rel: str, data: bytes, guid: str, importer_extra: str = "sRGBTexture: 1") -> None:
    p = root / region / rel
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_bytes(data)
    meta = (
        "fileFormatVersion: 2\n"
        f"guid: {guid}\n"
        "TextureImporter:\n"
        f"  {importer_extra}\n"
        "  maxTextureSize: 1024\n"
    )
    Path(str(p) + ".meta").write_text(meta, encoding="utf-8")


def _write_mat(root: Path, region: str, name: str, tex_guid: str, self_guid: str) -> None:
    p = root / region / "Materials" / name
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(
        f"%YAML 1.1\nMaterial:\n  m_Name: {name}\n  m_SavedProperties:\n    m_TexEnvs:\n"
        f"    - _BaseMap:\n        m_Texture: {{fileID: 2800000, guid: {tex_guid}, type: 3}}\n",
        encoding="utf-8",
    )
    Path(str(p) + ".meta").write_text(f"fileFormatVersion: 2\nguid: {self_guid}\n", encoding="utf-8")


def _write_scene(root: Path, region: str, name: str, tex_guids: list[str], mesh_guid: str) -> None:
    p = root / region / name
    p.parent.mkdir(parents=True, exist_ok=True)
    refs = "\n".join(f"  - {{fileID: 2800000, guid: {g}, type: 3}}" for g in tex_guids)
    p.write_text(
        f"%YAML 1.1\nMonoBehaviour:\n  worldTextures:\n{refs}\n"
        f"MeshFilter:\n  m_Mesh: {{fileID: 4300000, guid: {mesh_guid}, type: 3}}\n",
        encoding="utf-8",
    )


def test_deduplicates_identical_textures_and_remaps_safely(tmp_path: Path) -> None:
    world = tmp_path / "world"
    stage = tmp_path / "stage"
    shared_bytes = b"\x89PNG-shared-asphalt"
    g_a = "a" * 32
    g_b = "b" * 32
    mesh_a = "1" * 32
    mesh_b = "2" * 32
    mat_a = "3" * 32
    mat_b = "4" * 32

    _write_tex(world, "reg-a", "Textures/PBR/asphalt/T_asphalt_BaseColor.png", shared_bytes, g_a)
    _write_tex(world, "reg-b", "Textures/PBR/asphalt/T_asphalt_BaseColor.png", shared_bytes, g_b)
    _write_mat(world, "reg-a", "M_road.mat", g_a, mat_a)
    _write_mat(world, "reg-b", "M_road.mat", g_b, mat_b)
    _write_scene(world, "reg-a", "World_reg-a.unity", [g_a], mesh_a)
    _write_scene(world, "reg-b", "World_reg-b.unity", [g_b], mesh_b)

    recs = mod.scan_region_textures(world, "reg-a") + mod.scan_region_textures(world, "reg-b")
    plan = mod.build_shared_plan(recs, tier="Medium")

    assert plan["stats"]["source_files"] == 2
    assert plan["stats"]["unique_shared_assets"] == 1
    assert plan["stats"]["excess_bytes"] == len(shared_bytes)
    assert plan["stats"]["conflict_entries"] == 0

    canon_guid = plan["shared_assets"][0]["guid"]
    assert plan["shared_assets"][0]["canonical_path"].startswith(
        "Assets/_Generated/World/_Shared/Textures/PBR/Medium/"
    )

    rep_a = mod.stage_remap_region(world, "reg-a", plan, stage)
    rep_b = mod.stage_remap_region(world, "reg-b", plan, stage)
    assert rep_a == {
        "region": "reg-a",
        "files_checked": 2,
        "files_changed": 2,
        "refs_rewritten": 2,
        "dangling_old_guids": 0,
        "non_idempotent_files": 0,
    }
    assert rep_b["dangling_old_guids"] == 0
    assert rep_b["non_idempotent_files"] == 0

    # Mesh GUID preserved, texture GUID rewritten to canonical GUID
    scene_a = (stage / "reg-a" / "World_reg-a.unity").read_text(encoding="utf-8")
    assert canon_guid in scene_a
    assert mesh_a in scene_a
    assert g_a not in scene_a

    # Source region untouched
    assert g_a in (world / "reg-a" / "World_reg-a.unity").read_text(encoding="utf-8")


def test_same_filename_different_sha256_never_collides(tmp_path: Path) -> None:
    """Regression test for real conflict: signs/E-2_27981.png differs across regions."""
    world = tmp_path / "world"
    _write_tex(world, "bialystok-porosly", "Textures/E-2_27981.png", b"board-A-39922", "c" * 32)
    _write_tex(world, "dw669-starosielce", "Textures/E-2_27981.png", b"board-B-60664", "d" * 32)

    recs = mod.scan_region_textures(world, "bialystok-porosly") + mod.scan_region_textures(world, "dw669-starosielce")
    plan = mod.build_shared_plan(recs, tier="Medium")

    assert plan["stats"]["unique_shared_assets"] == 2
    assert plan["stats"]["conflict_entries"] == 2
    paths = [a["canonical_path"] for a in plan["shared_assets"]]
    guids = [a["guid"] for a in plan["shared_assets"]]
    assert len(set(paths)) == 2
    assert len(set(guids)) == 2
    assert all("E-2_27981__" in p for p in paths)


def test_same_sha256_different_meta_importer_stays_separate(tmp_path: Path) -> None:
    world = tmp_path / "world"
    payload = b"same-pixels-different-import"
    _write_tex(world, "reg-a", "Textures/sample.png", payload, "e" * 32, importer_extra="sRGBTexture: 1")
    _write_tex(world, "reg-b", "Textures/sample.png", payload, "f" * 32, importer_extra="sRGBTexture: 0")

    recs = mod.scan_region_textures(world, "reg-a") + mod.scan_region_textures(world, "reg-b")
    plan = mod.build_shared_plan(recs, tier="Medium")

    assert plan["stats"]["unique_shared_assets"] == 2
    assert plan["stats"]["conflict_entries"] == 2
    assert len({a["guid"] for a in plan["shared_assets"]}) == 2


def test_collapses_intra_region_duplicates(tmp_path: Path) -> None:
    """Regression test for paving_20x10_grey vs paving_20x10_tint shared MaskMap/Normal/Var."""
    world = tmp_path / "world"
    payload = b"identical-paving-maskmap"
    _write_tex(world, "reg-c", "Textures/PBR/paving_20x10_grey/T_paving_20x10_grey_MaskMap.png", payload, "5" * 32)
    _write_tex(world, "reg-c", "Textures/PBR/paving_20x10_tint/T_paving_20x10_tint_MaskMap.png", payload, "6" * 32)

    plan = mod.build_shared_plan(mod.scan_region_textures(world, "reg-c"), tier="Medium")
    assert plan["stats"]["source_files"] == 2
    assert plan["stats"]["unique_shared_assets"] == 1
    assert plan["stats"]["intra_or_alias_collapsed_groups"] == 1
    assert plan["stats"]["excess_bytes"] == len(payload)
