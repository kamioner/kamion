"""Offline schema and seam checks for DK8 stage 5."""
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
PLAN = DATA / "Plans/d67-etap5"
REGION_DIR = DATA / "Regions"


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def read_yaml(path):
    return yaml.safe_load(path.read_text(encoding="utf-8"))


STAGE = read_json(DATA / "build_regions.d67-etap5.json")
TILES = STAGE["regions"][1:]
SIDES = {"N", "E", "S", "W"}
CELLS = {(-1,4), (-1,5), (-1,6), (-2,6), (-2,7), (-2,8), (-2,9), (-2,10), (-3,10), (-3,11), (-2,11), (-2,12), (-2,13), (-2,14), (-3,14), (-3,15), (-3,16)}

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
    assert route["description"].strip()
    start, end = route["start_epsg2180"], route["end_epsg2180"]
    assert start != end
    assert on_boundary(start, reg.bbox)
    if rid == TILES[-1]:
        assert end == [771295.5, 628989.6]  # rozjazd DW671 wewnątrz kafla
    else:
        assert on_boundary(end, reg.bbox)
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
    assert [(s["z"], s["do"]) for s in seams] == list(zip(["dk8-korycin-01", *TILES[:-1]], TILES))
    for row in seams:
        a, b = row["z"], row["do"]
        side, length = side_of(registry_bounds(a), registry_bounds(b))
        assert side in SIDES and length == TILE_SIZE_M
        main, *extra = [tuple(map(float, p.split())) for p in row["przecięcia_EPSG2180"].split(" / ")]
        assert list(main) == read_json(REGION_DIR / b / "route_endpoints.json")["start_epsg2180"]
        if a in TILES:
            assert list(main) == read_json(REGION_DIR / a / "route_endpoints.json")["end_epsg2180"]
        assert extra == ([(771650.95, 627967.0)] if b == "dk8-korycin-18" else [])
        for xy in (main, *extra):
            assert on_boundary(xy, REGIONS[a].bbox) and on_boundary(xy, REGIONS[b].bbox)



def test_acquisition_list_covers_each_tile():
    def rows(name):
        with (PLAN / name).open(encoding="utf-8", newline="") as stream:
            return list(csv.DictReader(stream))

    sheets = rows("arkusze.csv")
    coverage = rows("pokrycie.csv")
    packages = rows("paczki-powiatowe.csv")
    assert {r["region"] for r in coverage} == set(TILES)
    for rid in TILES:
        assert {r["produkt"] for r in sheets if r["region"] == rid} == {"NMT", "ORTO"}
        ring = next(r["powiaty_far_field"].split() for r in coverage if r["region"] == rid)
        assert {(r["teryt"], r["paczka"]) for r in packages if r["region"] == rid} == {
            (county, product) for county in ring for product in ("bdot10k", "lod1-2024", "lod2-2017")
        }

    cache = rows("cache.csv")
    assert cache and all(len(row["sha256"]) == 64 for row in cache)
    for entry in sheets:
        assert entry["status"] in {"LOKALNIE", "DO_POZYSKANIA"}
        if entry["status"] == "LOKALNIE":
            assert any(line["godlo"] == entry["godło_1_5000"] and
                       entry["produkt"].lower() in line["manifest"] for line in cache)
    assert all(0 <= float(row[p + "_proc_bbox"]) <= 100
               for row in coverage for p in ("NMT", "ORTO"))
    assert all(row["status"] in {"LOKALNIE", "BRAK"} for row in packages)
    anchor = read_json(REGION_DIR / "dk8-korycin-01" / "route_endpoints.json")
    first = read_json(REGION_DIR / TILES[0] / "route_endpoints.json")
    assert anchor["end_epsg2180"] == first["start_epsg2180"]


def test_stage_six_requires_intermediate_cells():
    from shapely.geometry import box

    dk8 = [box(*REGIONS[rid].bbox) for rid in TILES]
    dk65 = read_json(DATA / "build_regions.d67-etap3.json")["regions"][1:]
    assert min(a.distance(box(*REGIONS[b].bbox)) for a in dk8 for b in dk65) == 20480
    jasionowka = box(*REGIONS["dw671-jasionowka-01"].bbox)
    assert min(tile.distance(jasionowka) for tile in dk8) == 8192
