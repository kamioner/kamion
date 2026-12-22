"""Offline schema and seam checks for DW676 stage 4."""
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
PLAN = DATA / "Plans/d67-etap4"
REGION_DIR = DATA / "Regions"


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def read_yaml(path):
    return yaml.safe_load(path.read_text(encoding="utf-8"))


STAGE = read_json(DATA / "build_regions.d67-etap4.json")
TILES = STAGE["regions"][1:]
SIDES = {"N", "E", "S", "W"}
CELLS = {(1, 1), (2, 1), (3, 1), (3, 2), (4, 2), (5, 2), (5, 3), (6, 3)}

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
    assert route.get("no_standalone_start", False) is (rid in {TILES[0], TILES[5]})
    start, end = route["start_epsg2180"], route["end_epsg2180"]
    assert start != end
    assert on_boundary(start, reg.bbox)
    if rid == TILES[-1]:
        assert end == [789548.7, 603273.3]  # zjazd z mostu, wewnątrz kafla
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
    assert [(s["z"], s["do"]) for s in seams] == list(zip(["bialystok-wygoda", *TILES[:-1]], TILES))
    return_points = {
        "dw676-suprasl-01": (780989.18, 597247.0),
        "dw676-suprasl-02": (781067.0, 597313.22),
        "dw676-suprasl-03": (783115.0, 598895.08),
    }
    for row in seams:
        a, b = row["z"], row["do"]
        side, length = side_of(registry_bounds(a), registry_bounds(b))
        assert side in SIDES and length == TILE_SIZE_M
        main, *extra = [tuple(map(float, p.split())) for p in row["przecięcia_EPSG2180"].split(" / ")]
        assert list(main) == read_json(REGION_DIR / b / "route_endpoints.json")["start_epsg2180"]
        if a in TILES:
            assert list(main) == read_json(REGION_DIR / a / "route_endpoints.json")["end_epsg2180"]
        assert extra == ([return_points[b]] if b in return_points else [])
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

    local_years = {}
    manifests = DATA / "SourceManifests"
    for pattern in ("gugik-nmt-*.json", "gugik-orto-*-rgb-0p25-*.json"):
        for path in manifests.glob(pattern):
            manifest = read_json(path)
            for entry in manifest["files"]:
                # KTL raster exports are not sheet inventories and cannot prove coverage.
                if path.stem in {"gugik-nmt-ktl-s25", "gugik-nmt-ktl-xyz-s25"}:
                    assert manifest["id"] == path.stem and manifest["product"] == "NMT"
                    assert entry["size_bytes"] > 0 and len(entry["sha256"]) == 64
                    assert "godlo" not in entry and "local_path" in entry
                    continue
                key = manifest["product"], entry["godlo"]
                local_years.setdefault(key, set()).add(entry["akt_rok"])

    for sheet in sheets:
        assert sheet["status"] == "LOKALNIE"
        years = set(sheet["lata_lokalne"].split())
        assert years and years <= local_years[sheet["produkt"], sheet["godło_1_5000"]]
    for row in coverage:
        assert float(row["NMT_proc_bbox"]) == float(row["ORTO_proc_bbox"]) == 100
    for row in packages:
        assert row["status"] == "LOKALNIE" and row["crc_zip"] == "OK"
        assert (manifests / f"gugik-{row['paczka']}-{row['teryt']}.json").is_file()
