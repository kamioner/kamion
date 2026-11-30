"""Bramka GIS wariantu C. Progi frame_estimate pochodzą z analizy fali 14."""
import json
import sys
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen/qa"))
from city_budget_analysis import classify_tile

CATALOG = ROOT / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
REGIONS = [entry["id"] for entry in json.loads(CATALOG.read_text(encoding="utf8"))["regions"]]
LIMITS = {
    "city_dense": (3_600_000, 1_550_000),
    "city_outer": (2_400_000, 1_050_000),
    "town": (2_400_000, 850_000),
    "rural_corridor": (2_000_000, 700_000),
}


def test_catalog_covers_generated_tiles():
    reports = (ROOT / "Data/Regions").glob("*/generated/streetscape_qa.json")
    assert len(REGIONS) == len(set(REGIONS)) >= 54
    assert set(REGIONS) == {path.parents[1].name for path in reports}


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
        worst = max(frames, key=lambda frame: frame["tris_" + tier])
        assert 0 < worst["tris_" + tier] <= limit, (region, tile_type, tier, worst["camera"])
