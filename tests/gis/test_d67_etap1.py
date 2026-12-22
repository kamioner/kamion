"""Offline schema and seam checks for DW669 and S8 W stage 1."""
import csv
import json
from pathlib import Path
import sys

import pytest
import yaml

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools/worldgen"))
from powiaty import powiaty_for_bbox
from regions import REGIONS, TILE_SIZE_M
from streaming.tile_graph import load_tiles, side_of

DATA = REPO / "Data"
CATALOG = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
PLAN = DATA / "Plans/d67-etap1"
REGION_DIR = DATA / "Regions"


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def read_yaml(path):
    return yaml.safe_load(path.read_text(encoding="utf-8"))


STAGE = read_json(DATA / "build_regions.d67-etap1.json")
TILES = STAGE["regions"][1:]
SIDES = {"N", "E", "S", "W"}
CELLS = {
    (-2, -1), (-2, -2), (-2, -3), (-1, -3),
    (-9, -1), (-10, -1), (-11, -1), (-12, -1), (-12, -2), (-13, -2), (-14, -2),
    (-13, -1), (-13, 0), (-13, 1),
}


def registry_bounds(rid):
    return {"id": rid, **dict(zip(("xmin", "ymin", "xmax", "ymax"), REGIONS[rid].bbox))}


def on_boundary(point, bbox):
    x, y = point
    xmin, ymin, xmax, ymax = bbox
    return (xmin <= x <= xmax and ymin <= y <= ymax
            and (x in (xmin, xmax) or y in (ymin, ymax)))


@pytest.mark.parametrize("rid", TILES)
def test_region_definition_matches_registry_and_route(rid):
    folder = REGION_DIR / rid
    data = read_yaml(folder / "region.yaml")
    reg = REGIONS[rid]
    assert data["id"] == rid
    assert data["crs"]["horizontal"].startswith("EPSG:2180")
    assert "EPSG:9651" in data["crs"]["vertical"]
    assert tuple(data["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")) == reg.bbox
    assert data["bbox"]["width_m"] == data["bbox"]["height_m"] == reg.width == reg.height == TILE_SIZE_M
    assert (data["origin"]["x"], data["origin"]["y"]) == reg.origin
    counties = (data["teryt_powiat"], *data.get("teryt_powiat_extra", ()))
    assert counties == reg.powiaty == powiaty_for_bbox(reg.bbox)
    assert any(source["id"] == "osm-geofabrik-podlaskie" for source in data["sources"])
    if data.get("definition_only"):
        assert data["origin"]["z"] is None
        assert not data["products"]
        assert not (folder / "route_start.json").exists()

    route = read_json(folder / "route_endpoints.json")
    start, end = route["start_epsg2180"], route["end_epsg2180"]
    assert start != end
    assert on_boundary(start, reg.bbox) and on_boundary(end, reg.bbox)
    xmin, ymin, xmax, ymax = reg.bbox
    for x, y in route.get("via_epsg2180", ()):
        assert xmin < x < xmax and ymin < y < ymax


def test_stage_set_geometry_and_build_isolation():
    catalog = read_json(CATALOG)
    full = next(part["regions"] for part in catalog["sets"] if part["name"] == "d67-full")
    assert STAGE["schema"] == "truck-sim-pl/build-regions/1"
    assert STAGE["regions"][0] == "d67-full"
    assert len(TILES) == len(set(TILES)) == len(CELLS)
    assert not set(TILES).intersection(full)
    actual = set()
    for rid in TILES:
        x, y, _, _ = REGIONS[rid].bbox
        i, dx = divmod(x-776971, TILE_SIZE_M)
        j, dy = divmod(y-595199, TILE_SIZE_M)
        assert dx == dy == 0
        actual.add((i, j))
        for other in REGIONS:
            if rid != other:
                side_of(registry_bounds(rid), registry_bounds(other))  # raises on overlap
    assert actual == CELLS
    active = {tile["id"] for tile in load_tiles()}
    for rid in TILES:
        data = read_yaml(REGION_DIR / rid / "region.yaml")
        assert (rid in active) == (not data.get("definition_only", False))


def test_queue_and_seams():
    with (PLAN / "queue.csv").open(encoding="utf-8", newline="") as f:
        queue = list(csv.DictReader(f))
    assert [row["tile"] for row in queue] == TILES
    ready = set(REGIONS) - set(TILES)
    for row in queue:
        assert row["depends_on"].split() and set(row["depends_on"].split()) <= ready
        ready.add(row["tile"])

    with (PLAN / "szwy.csv").open(encoding="utf-8", newline="") as f:
        seams = list(csv.DictReader(f))
    assert set(TILES) <= {row[key] for row in seams for key in ("z", "do")}
    for row in seams:
        a, b = row["z"], row["do"]
        assert side_of(registry_bounds(a), registry_bounds(b)) == (
            side_of(registry_bounds(a), registry_bounds(b))[0], TILE_SIZE_M)
        assert side_of(registry_bounds(a), registry_bounds(b))[0] in SIDES
        for point in row["przecięcia_EPSG2180"].split(" / "):
            xy = tuple(map(float, point.split()))
            assert on_boundary(xy, REGIONS[a].bbox) and on_boundary(xy, REGIONS[b].bbox)


def test_stage_source_coverage():
    manifests = DATA / "SourceManifests"
    indexed = set()
    for pattern in ("gugik-nmt-*.json", "gugik-orto-*-rgb-0p25-*.json"):
        for path in manifests.glob(pattern):
            source = read_json(path)
            for entry in source["files"]:
                # KTL raster exports are not sheet inventories and cannot prove coverage.
                if path.stem in {"gugik-nmt-ktl-s25", "gugik-nmt-ktl-xyz-s25"}:
                    assert source["id"] == path.stem and source["product"] == "NMT"
                    assert entry["size_bytes"] > 0 and len(entry["sha256"]) == 64
                    assert "godlo" not in entry and "local_path" in entry
                    continue
                if entry.get("size_bytes") and len(entry["sha256"]) == 64:
                    indexed.add((source["product"], entry["godlo"], entry["akt_rok"]))
    with (PLAN / "arkusze.csv").open(encoding="utf-8") as f:
        for row in csv.DictReader(f):
            assert row["status"] == "LOKALNIE"
            assert row["lata_lokalne"].split()
            for year in row["lata_lokalne"].split():
                assert (row["produkt"], row["godło_1_5000"], year) in indexed
    with (PLAN / "paczki-powiatowe.csv").open(encoding="utf-8") as f:
        for row in csv.DictReader(f):
            assert row["status"] == "LOKALNIE"
            assert (manifests / f"gugik-{row['paczka']}-{row['teryt']}.json").is_file()
    with (PLAN / "pokrycie.csv").open(encoding="utf-8") as f:
        coverage = list(csv.DictReader(f))
    assert {row["region"] for row in coverage} == set(TILES)
    assert all(float(row[p + "_proc_bbox"]) == 100 for row in coverage for p in ("NMT", "ORTO"))
