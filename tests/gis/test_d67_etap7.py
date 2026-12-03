"""Offline preflight for the S19 corridor, its two directions and reopened anchors."""
from collections import Counter
import json
from math import dist
from runpy import run_path

import pytest
import yaml
from shapely.geometry import Point, box

from conftest import REPO
from tools.worldgen import regions, wave_corridors
from tools.worldgen.streaming import route_links
from tools.worldgen.streaming.tile_graph import PORTAL_TOL_M
from tools.worldgen.wave_inputs import regional_inputs, rows

DATA = REPO / "Data"
PLAN = DATA / "Plans/d67-etap7"
REGIONS = DATA / "Regions"
WAVE_LINKS = REPO / "artifacts/regen-wave-25-s25/linki.py"
NEW = ("s19-krynice-01", "s19-krynice-02")
REOPENED = {"dk65-05": {1151531612, 1151531613, 1151531608},
            "dk65-06": {1151531613, 1151531608, 1557884361, 1557884362}}


def read(path):
    return json.loads(path.read_bytes())


def proposal():
    return yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))


def test_queue_registry_and_build_spec():
    queue = rows(PLAN / "queue.csv")
    assert tuple(row["tile"] for row in queue) == NEW
    assert {row["tile"] for row in rows(PLAN / "odswiezane.csv")} == set(REOPENED)
    assert read(DATA / "build_regions.d67-etap7.json")["regions"] == ["d67-full", *NEW]
    menu = rows(DATA / "Plans/region_menu.authored.csv")
    assert [row["id"] for row in menu if row["stage"] == "7"] == list(NEW)
    for tile in NEW:
        r = regions.get(tile)
        doc = yaml.safe_load((REGIONS / tile / "region.yaml").read_text(encoding="utf-8"))
        assert doc.get("definition_only") or (REGIONS / tile / "roads.graph.json").is_file()
        assert tuple(doc["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")) == r.bbox
        assert (doc["origin"]["x"], doc["origin"]["y"]) == r.origin
        assert r.bbox[2] - r.bbox[0] == r.bbox[3] - r.bbox[1] == 2048
        assert r.teryt_powiat == doc["teryt_powiat"] == "2002"


def test_reopening_removes_only_the_construction_on_drivable_ways():
    for tile, active in REOPENED.items():
        document = read(REGIONS / tile / "graph_filter.authored.json")
        assert not active.intersection(document["drop_osm_ways"])
        overrides = yaml.safe_load((REGIONS / tile / "overrides.yaml").read_text(encoding="utf-8"))["overrides"]
        site_ways = {axis["osm_way"] for entry in overrides if entry.get("kind") == "construction_site"
                     for axis in entry["axes"]}
        assert not active & site_ways
        graph = read(REGIONS / tile / "roads.graph.json")
        route = read(REGIONS / tile / "route_start.json")
        route_edges = set(route["edge"])
        edge_ways = {e["id"]: e["osm_way"] for e in graph["edges"]}
        assert route_edges and route_edges <= edge_ways.keys()
        assert {edge_ways[e] for e in route_edges}.isdisjoint(active)
        if tile == "dk65-06":
            assert 1511762681 in site_ways
    source = read(DATA / "SourceManifests/osm-geofabrik-podlaskie.json")
    for tile in (*NEW, *REOPENED):
        doc = read(REGIONS / tile / "turn_restrictions.json")
        assert doc["schema"] == "truck-sim-pl/turn-restrictions/1"
        assert doc["source_sha256"] == source["sha256"]
    assert {row["id"] for row in read(REGIONS / "dk65-06/turn_restrictions.json")["restrictions"]} == {
        21724589, 21724590, 21724591
    }


def test_directional_visits_have_distinct_paths_and_seam_points():
    visits = rows(PLAN / "przejazd.csv")
    seams = rows(PLAN / "szwy.csv")
    scheme = proposal()
    assert len({row["id"] for row in scheme["links"]}) == len(visits) == 18
    change_lane = next(row for row in scheme["links"] if row["id"] == "w25-tam-02-s8-01")
    assert change_lane["head_from"] == "link:w25-tam-01-s8-02"
    direction_tiles = {}
    for direction, corridor in zip(("tam", "powrot"), scheme["corridors"], strict=True):
        leg = [row for row in visits if row["kierunek"] == direction]
        joints = [row for row in seams if row["kierunek"] == direction]
        direction_tiles[direction] = [row["region"] for row in leg]
        assert corridor["tiles"] == direction_tiles[direction]
        assert corridor["paths"] == ["link:" + row["link"] for row in leg]
        for (a, b), joint in zip(zip(leg, leg[1:]), joints, strict=True):
            assert (joint["z"], joint["do"]) == (a["region"], b["region"])
            seam = box(*regions.get(joint["z"]).bbox).intersection(box(*regions.get(joint["do"]).bbox))
            points = [Point(*map(float, p.split())) for p in joint["przecięcia_EPSG2180"].split("/")]
            assert len(points) == (1 if "dk8-s8-jeroniki" in (joint["z"], joint["do"]) else 2)
            assert all(seam.distance(p) < 0.001 for p in points)
            assert dist(points[0].coords[0], (float(a["end_x"]), float(a["end_y"]))) < 0.001
            assert not joint["most_osm"]
    assert Counter(direction_tiles["tam"])["dk65-01"] == 2
    assert "dk8-s8-jeroniki" not in direction_tiles["powrot"]


@pytest.fixture
def planned_corridors():
    scheme = proposal()
    # Use the authored link endpoints, independently of the seam CSV used by audit().
    links = {
        "link:" + row["id"]: dict(id=row["id"], tile=row["tile"], destination=row["destination"],
                                 replacesRoute="", startX=row["start_epsg2180"][0],
                                 startY=row["start_epsg2180"][1], endX=row["end_epsg2180"][0],
                                 endY=row["end_epsg2180"][1])
        for row in scheme["links"]
    }
    return scheme["corridors"], links


@pytest.mark.parametrize(("variant", "rejected"), [
    ("correct", None),
    ("missing-return", "dk65-06 → s8-02"),
    ("swapped-portals", "s8-02 → dk65-06"),
    ("swapped-dk65-01-links", "s8-02 → dk65-06"),
    ("shortcut", "s8-02 → dk65-06"),
])
def test_corridor_audit_uses_both_explicit_directions(planned_corridors, variant, rejected):
    (outbound, inbound), links = planned_corridors
    visits, paths = outbound["tiles"], outbound["paths"]
    assert visits[2:5] == ["dk65-01", "dk8-s8-jeroniki", "dk65-01"]
    before, ramp, after = (links[path] for path in paths[2:5])
    if variant == "swapped-portals":
        # Move both sides of each join so the gap check alone accepts the exchange.
        for axis in ("X", "Y"):
            start_key, end_key = "start" + axis, "end" + axis
            ramp[start_key], ramp[end_key] = ramp[end_key], ramp[start_key]
            before[end_key], after[start_key] = ramp[start_key], ramp[end_key]
    elif variant == "swapped-dk65-01-links":
        paths[2], paths[4] = paths[4], paths[2]
    elif variant == "shortcut":
        # Join the outer endpoints with one synthetic visit, bypassing the ramp.
        before["endX"], before["endY"] = after["endX"], after["endY"]
        del visits[3:5], paths[3:5]
    specs = [outbound] if variant == "missing-return" else [outbound, inbound]
    tiles = {tile: tile_bounds(tile) for spec in specs for tile in spec["tiles"]}
    exported_links = list(links.values())
    corridors = [route_links.corridor(spec, tiles, exported_links, REGIONS) for spec in specs]
    outbound_joins = corridors[0]["joins"]
    if variant in ("swapped-portals", "shortcut"):
        assert all(join["gapM"] <= PORTAL_TOL_M for join in outbound_joins)
    elif variant == "swapped-dk65-01-links":
        assert any(join["gapM"] > PORTAL_TOL_M for join in outbound_joins)
    data = dict(links=exported_links, corridors=corridors)
    if rejected is None:
        wave_corridors.audit(7, data, tiles, REGIONS)
    else:
        with pytest.raises(ValueError, match=f"brak ciągłego przejazdu po punktach szwów {rejected}"):
            wave_corridors.audit(7, data, tiles, REGIONS)


def test_fasty_keeps_existing_joins_with_wave25_links(planned_corridors):
    _, links = planned_corridors
    authored = yaml.safe_load(route_links.SRC.read_text(encoding="utf-8"))
    legacy = next(c for c in authored["corridors"] if c["id"] == "bialystok-tykocin")
    start = legacy["tiles"].index("dk65-04")
    fasty = legacy["tiles"][start:start + 4]
    spec = dict(legacy, tiles=fasty)
    tiles = {tile: tile_bounds(tile) for tile in fasty}
    baseline = route_links.corridor(spec, tiles, [], REGIONS)
    expanded = route_links.corridor(spec, tiles, list(links.values()), REGIONS)
    assert expanded == baseline
    run_path(str(WAVE_LINKS))["audit_fasty"]({"corridors": [expanded]})


def tile_bounds(tile):
    x, y, xx, yy = regions.get(tile).bbox
    return {"xmin": x, "ymin": y, "xmax": xx, "ymax": yy}


def test_pinned_input_inventory_and_masks():
    cache = rows(PLAN / "cache.csv")
    assert len(cache) == len({row["url"] for row in cache}) == 43
    for row in cache:
        manifest = read(DATA / "SourceManifests" / (row["manifest"] + ".json"))
        matches = [f for f in manifest["files"] if f["local_path"] == row["local_path"]]
        assert len(matches) == 1
        assert matches[0]["sha256"] == row["sha256"]
        assert matches[0]["size_bytes"] == int(row["size_bytes"])
        assert row["url"].startswith("https://opendata.geoportal.gov.pl/")
    mask = rows(PLAN / "pokrycie.csv")
    assert len(mask) == 9
    for row in mask:
        assert float(row["nmt_index_pct"]) == float(row["orto_index_pct"]) == 100
        assert {int(value) for key, value in row.items() if "nodata" in key} == {0}
    assert {row["teryt"] for row in rows(PLAN / "paczki-powiatowe.csv")} == {"2002", "2008", "2061"}


def test_local_source_bytes():
    if not (REPO / "Data/raw/gugik").is_dir():
        pytest.skip("Lokalny cache GUGiK jest poza repo")
    regional_inputs(REPO, PLAN, tiles=NEW)
    # Chain switches the reopened anchors from historical WFS inventories to offline indexes.
    regional_inputs(REPO, PLAN, tiles=REOPENED, check_indexes=False)
    for tile in REOPENED:
        for product in ("nmt", "orto"):
            manifest = read(DATA / "SourceManifests" / f"wave-offline-{product}-{tile}.json")
            planned = {row["godło_1_5000"] for row in rows(PLAN / "arkusze.csv")
                       if row["region"] == tile and row["produkt"] == product.upper()}
            assert {file["godlo"] for file in manifest["files"]} == planned


def test_merge_keeps_earlier_links_and_is_idempotent():
    merge = run_path(str(WAVE_LINKS))["merge"]
    source = (DATA / "Streaming/route_links.yaml").read_text(encoding="utf-8")
    new = merge(source, proposal())
    before = yaml.safe_load(source)
    after = yaml.safe_load(new)
    for key in ("links", "corridors"):
        existing_ids = {row["id"] for row in before[key]}
        expected = [row for row in proposal()[key] if row["id"] not in existing_ids]
        assert after[key] == before[key] + expected
    assert merge(new, proposal()) == new
