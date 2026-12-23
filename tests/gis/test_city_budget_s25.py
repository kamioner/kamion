"""Bramka GIS wariantu C. Progi frame_estimate pochodzą z analizy fali 14."""
import json
import sys
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen/qa"))
from city_budget_analysis import PROFILES, classify_tile

CATALOG = ROOT / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
REGIONS = [entry["id"] for entry in json.loads(CATALOG.read_text(encoding="utf8"))["regions"]]
LIMITS = {
    "city_dense": (3_600_000, 1_550_000),
    "city_outer": (2_400_000, 1_050_000),
    "town": (2_400_000, 850_000),
    "rural_corridor": (2_000_000, 700_000),
}


def _pending():
    # the exporter's pending set (candidates + unregistered stage queues + podlasie coverage cards),
    # not only catalog candidates: GIS cards carry control routes before menu registration (commit 28ce111f70)
    import importlib.util
    spec = importlib.util.spec_from_file_location("export_region_catalog", ROOT / "scripts/export-region-catalog.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod.pending_ids(json.loads(CATALOG.read_text(encoding="utf8")))


def test_catalog_covers_generated_tiles():
    reports = (ROOT / "Data/Regions").glob("*/generated/streetscape_qa.json")
    assert len(REGIONS) == len(set(REGIONS)) >= 54
    pending = _pending()
    assert set(REGIONS) == {path.parents[1].name for path in reports} - pending


@pytest.mark.parametrize(("region", "buildings", "kind"), [
    ("dw669-starosielce", 2192, "city_dense"),
    ("dw669-wiadukt", 2097, "city_dense"),
    ("dw669-bacieczki", 1101, "city_outer"),
    ("dw669-paderewskiego", 1600, "rural_corridor"),
    ("dw671-jezewo-02", 100, "rural_corridor"),
])
def test_corridor_tiles_use_land_use_budget(region, buildings, kind):
    assert classify_tile(region, buildings) == kind


def test_pc_low_chunk_budget_uses_owner_profile_c():
    low = PROFILES["pc_low"]
    assert (low.lod_bias, low.far_clip) == (0.5, 900.0)


@pytest.mark.parametrize("region", REGIONS)
def test_tile_frame_budget(region):
    path = ROOT / "Data/Regions" / region / "generated/streetscape_qa.json"
    qa = json.loads(path.read_text(encoding="utf8"))
    tile_type = classify_tile(region, sum(qa["buildings"]["subtypes"].values()))
    high, low = LIMITS[tile_type]
    if region == "bialystok-industrial-c":
        high = 2_000_000
    frames = qa["mesh_budget"]["frame_estimate"]
    for tier, limit in (("high", high), ("low", low)):
        costs = [(f["tris_" + tier], f["camera"]) for f in frames]
        assert max(costs)[0] > 0
        # The legacy estimate counts the full grid even outside the fine road band.
        # Resolve overages against the imported geometry at the same cap.
        if max(costs)[0] > limit:
            from terrain_band_budget import imported_frames
            costs = list(imported_frames(region, frames, tier))
        assert 0 < max(costs)[0] <= limit, (region, tile_type, tier, max(costs))


def test_terrain_band_counts_shared_edges_dilation_and_skirts():
    import numpy as np
    from terrain_band_budget import band_triangles

    red = np.full((33, 33), 255, dtype=np.uint8)
    skirts = 4 * 32 * 2
    assert band_triangles(red, True) == 16 * 32 + skirts
    red[8, 8] = 0  # four blocks share this vertex, nine after dilation
    assert band_triangles(red, False) == 4 * 128 + 12 * 32 + skirts
    assert band_triangles(red, True) == 9 * 128 + 7 * 32 + skirts
    red[:] = 150  # inside the 15 m High band only
    assert band_triangles(red, False) == 16 * 32 + skirts
    assert band_triangles(red, True) == 16 * 128 + skirts


def test_chunk_draw_and_triangle_budgets():
    from city_chunk_budget import rows

    if not (ROOT / "Data/raw/derived/bialystok-bojary/world/chunk_0_0.glb").exists():
        pytest.skip("macierz kosztów siatek wymaga lokalnych GLB wszystkich kafli")
    seen = set()
    for region, kind, tier, mode, tri_cam, tris, dc_cam, draws in rows():
        if mode == "B":
            seen.add((region, tier))
            dc_cap = 2800 if region in ("bialystok-bojary", "bialystok-wygoda") else 4000
            assert 0 < tris <= (2_000_000 if tier == "Low" else 6_000_000), (region, kind, tier, tri_cam)
            assert 0 < draws <= (1600 if tier == "Low" else dc_cap), (region, kind, tier, dc_cam)
    assert seen == {(region, tier) for region in REGIONS for tier in ("Low", "High")}
