"""Fala 26: geografia, kierunki i offline inventory spójne z planem."""
import json
import math
from pathlib import Path

import pytest
import yaml
from pyproj import Transformer

from tools.worldgen import powiaty, regions
from tools.worldgen.osm_extract import BBOX_WGS84
from tools.worldgen.streaming import tile_graph
from tools.worldgen.wave_inputs import rows

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "Data"
PLAN = DATA / "Plans/d67-etap8"
ANCHOR = "s8-12"
TILES = [f"s8-zambrow-{n:02}" for n in range(1, 24)]
ROUTE = [ANCHOR, *TILES]
COORDS = ("xmin", "ymin", "xmax", "ymax")


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def point(row, prefix):
    return [float(row[f"{prefix}_{axis}"]) for axis in "EN"]


def bounds(tile):
    return dict(zip(COORDS, regions.REGIONS[tile].bbox))


def test_queue_visits_build_and_menu():
    queue = rows(PLAN / "queue.csv")
    assert [r["tile"] for r in queue] == TILES
    assert [r["depends_on"] for r in queue] == ROUTE[:-1]
    build = read(DATA / "build_regions.d67-etap8.json")["regions"]
    base = read(DATA / "build_regions.d67-etap1.json")["regions"]
    assert ANCHOR in base
    assert build == [*base, *TILES]
    assert [r["id"] for r in rows(PLAN.parent / "region_menu.authored.csv") if r["stage"] == "8"] == TILES


def test_seams_match_both_directed_itineraries():
    seams = rows(PLAN / "szwy.csv")
    assert [(s["z"], s["do"]) for s in seams] == list(zip(ROUTE, TILES))
    for direction, route in (("tam", ROUTE), ("powrot", ROUTE[::-1])):
        visits = [v for v in rows(PLAN / "przejazd.csv") if v["kierunek"] == direction]
        assert [v["region"] for v in visits] == route
        assert [int(v["wizyta"]) for v in visits] == list(range(1, 25))
        assert float(visits[0]["od_m"]) == 0
        assert 36149 < float(visits[-1]["do_m"]) < 36150
        ordered = seams if direction == "tam" else reversed(seams)
        for a, b, seam in zip(visits[:-1], visits[1:], ordered, strict=True):
            assert a["do_m"] == b["od_m"]
            ab = point(a, "koniec")
            assert ab == point(b, "start")
            points = [list(map(float, s.split())) for s in seam["przecięcia_EPSG2180"].split("/")]
            assert len(points) == 2
            assert math.dist(*points) > 8
            assert ab == points[direction == "powrot"]
            a_box, b_box = bounds(a["region"]), bounds(b["region"])
            side, length = tile_graph.side_of(a_box, b_box)
            other_side, _ = tile_graph.side_of(b_box, a_box)
            assert length == 2048
            assert all(tile_graph.on_seam(p, a_box, side, eps=0.001)
                       and tile_graph.on_seam(p, b_box, other_side, eps=0.001) for p in points)


def test_registered_grid_restrictions_and_osm_extent():
    osm = read(DATA / "SourceManifests/osm-geofabrik-podlaskie.json")
    projection = Transformer.from_crs(2180, 4326, always_xy=True)
    for tile in TILES:
        region = regions.REGIONS[tile]
        path = DATA / "Regions" / tile
        doc = yaml.safe_load((path / "region.yaml").read_text(encoding="utf-8"))
        assert tuple(doc["bbox"][key] for key in COORDS) == region.bbox
        assert (doc["origin"]["x"], doc["origin"]["y"]) == region.origin
        assert region.width == region.height == 2048
        assert (region.bbox[0]-776971) % 2048 == (region.bbox[1]-595199) % 2048 == 0
        assert (doc["teryt_powiat"], *doc.get("teryt_powiat_extra", [])) == region.powiaty
        assert region.powiaty == powiaty.powiaty_for_bbox(region.bbox)
        lon, lat, east, north = projection.transform_bounds(*powiaty.ring_bbox(region.origin))
        assert BBOX_WGS84[0] <= lon < east <= BBOX_WGS84[2]
        assert BBOX_WGS84[1] <= lat < north <= BBOX_WGS84[3]
        restrictions = read(path / "turn_restrictions.json")
        assert restrictions["schema"] == "truck-sim-pl/turn-restrictions/1"
        assert restrictions["source"] == Path(osm["local_path"]).name
        assert restrictions["source_sha256"] == osm["sha256"]
        assert isinstance(restrictions["restrictions"], list)


def test_draft_links_have_a_path_for_each_visit_and_keep_anchor_approach():
    path = PLAN / "route_links.WORKING_VALUE.yaml"
    draft = yaml.safe_load(path.read_text(encoding="utf-8"))
    links = {f'link:{r["id"]}': r for r in draft["links"]}
    assert len(links) == len(draft["links"]) == 48
    zambrow_nodes = {"link:w26-tam-24": [717928.758, 575339.440],
                     "link:w26-powrot-01": [717923.121, 575322.376]}
    used = set()
    for corridor, direction in zip(draft["corridors"], ("tam", "powrot"), strict=True):
        visits = [v for v in rows(PLAN / "przejazd.csv") if v["kierunek"] == direction]
        assert corridor["tiles"] == [v["region"] for v in visits]
        for visit, ref in zip(visits, corridor["paths"], strict=True):
            assert ref not in used
            used.add(ref)
            link = links[ref]
            assert link["tile"] == visit["region"]
            assert link["destination"] == corridor["destination"]
            if direction == "tam" and visit["region"] == ANCHOR:
                assert link["head_from"] == "route:s8-11"
                assert link["start_epsg2180"] == read(DATA / "Regions/s8-11/route_endpoints.json")["end_epsg2180"]
            else:
                start = zambrow_nodes[ref] if ref == "link:w26-powrot-01" else point(visit, "start")
                assert link["start_epsg2180"] == start
            end = zambrow_nodes[ref] if ref == "link:w26-tam-24" else point(visit, "koniec")
            assert link["end_epsg2180"] == end
            if ref == "link:w26-tam-24":
                assert read(DATA / "Regions" / TILES[-1] / "route_endpoints.json")["end_epsg2180"] == end
            via = link["via_epsg2180"]
            assert not via or via == [point(visit, "via")]
    assert used == links.keys()


def test_bridge_corner_and_oblique_seams_are_explicit():
    seams = {(s["z"], s["do"]): s for s in rows(PLAN / "szwy.csv")}
    for a, b in ((16, 17), (17, 18)):
        assert seams[(TILES[a-1], TILES[b-1])]["most_OSM"] == "372723840 372723841"
    assert seams[(TILES[20], TILES[21])]["most_OSM"] == "253656373 253656365"
    assert float(seams[(TILES[8], TILES[9])]["kąt_powrót_deg"]) == pytest.approx(70.9, abs=0.1)
    for tile in TILES:
        authored = read(DATA / "Regions" / tile / "route_endpoints.json")
        assert bool(authored.get("no_standalone_start")) == (tile in {TILES[16], TILES[18], TILES[20]})
    assert read(DATA / "Regions" / TILES[16] / "route_endpoints.json")["needs_neighbour_context"]
    assert {tile for tile in TILES if regions.REGIONS[tile].rail} == set(TILES[15:18])
    assert all(regions.REGIONS[rid].water for rid in TILES[20:22])


def test_sources_and_measured_raster_coverage():
    pins = rows(PLAN / "cache.csv")
    assert len({(r["manifest"], r["godlo"], r["local_path"]) for r in pins}) == len(pins)
    for pin in pins:
        manifest = read(DATA / "SourceManifests" / f'{pin["manifest"]}.json')
        assert any(f["local_path"] == pin["local_path"] and f["sha256"] == pin["sha256"]
                   and int(f["size_bytes"]) == int(pin["size_bytes"]) > 0 for f in manifest["files"])
    packages = rows(PLAN / "paczki-powiatowe.csv")
    sheets = rows(PLAN / "arkusze.csv")
    coverage = {c["region"]: c for c in rows(PLAN / "pokrycie.csv")}
    assert set(coverage) == set(TILES)
    for rid in TILES:
        region = regions.REGIONS[rid]
        required = powiaty.powiaty_for_bbox(powiaty.ring_bbox(region.origin))
        listed = {(r["teryt"], r["paczka"]) for r in packages if r["region"] == rid and r["status"] == "LOKALNIE"}
        assert listed == {(c, p) for c in required for p in ("bdot10k", "lod1-2024", "lod2-2017")}
        for product in ("NMT", "ORTO"):
            selected = [s for s in sheets if s["region"] == rid and s["produkt"] == product]
            assert selected
            for row in selected:
                assert row["status"] == "LOKALNIE"
                assert sum(r["godlo"] == row["godło_1_5000"] and r["manifest"].startswith(f"gugik-{product.lower()}-")
                           for r in pins) == 1
        assert coverage[rid]["NMT_NoData_z_32m"] == coverage[rid]["ORTO_NoData_rdzeń"] == "0"
    heights = rows(PLAN / "rzędne-szwów.csv")
    assert len(heights) == len(TILES)
    assert all(int(s["NoData_wspólny_bok"]) == 0 and float(s["max_abs_dz_m"]) < 0.05 for s in heights)
