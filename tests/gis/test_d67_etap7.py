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
from tools.worldgen.wave_inputs import regional_inputs, rows

DATA = REPO / "Data"
PLAN = DATA / "Plans/d67-etap7"
REGIONS = DATA / "Regions"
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
def passage(monkeypatch):
    scheme = proposal()
    files = rows(PLAN / "szwy.csv")
    portals = {}
    directions = []
    for direction, corridor in zip(("tam", "powrot"), scheme["corridors"], strict=True):
        leg = [row for row in files if row["kierunek"] == direction]
        joins = []
        destination = corridor["destination"]
        for index, row in enumerate(leg):
            a, b = row["z"], row["do"]
            xy = list(map(float, row["punkt_kierunku_EPSG2180"].split()))
            exit_link, entry_link = corridor["paths"][index:index + 2]
            portals.setdefault((a, destination), ({}, {}))[1][exit_link] = xy
            portals.setdefault((b, destination), ({}, {}))[0][entry_link] = xy
            side, _ = wave_corridors.tg.side_of(tile_bounds(a), tile_bounds(b))
            joins.append({"from": a, "to": b, "side": side, "gapM": 0, "exit": exit_link,
                          "entry": entry_link, "x": round(xy[0], 3), "y": round(xy[1], 3)})
        directions.append(dict(corridor, missing=[], joins=joins))
    monkeypatch.setattr(wave_corridors.links, "_ends",
                        lambda tile, _, links, dest: tuple(p.items() for p in portals[tile, dest]))
    tiles = {tile: tile_bounds(tile) for corridor in directions for tile in corridor["tiles"]}
    return directions, tiles, portals


def test_corridor_audit_uses_both_explicit_directions(passage):
    directions, tiles, _ = passage
    wave_corridors.audit(7, dict(links=[], corridors=directions), tiles, REGIONS)
    with pytest.raises(ValueError, match="dk65-06 → s8-02"):
        wave_corridors.audit(7, dict(links=[], corridors=directions[:1]), tiles, REGIONS)


@pytest.mark.parametrize("change,visit", [
    ("portals", "w25-tam-04-dk8-s8-jeroniki"),
    ("links", "w25-tam-03-dk65-01"),
    ("shortcut", "w25-tam-04-dk8-s8-jeroniki"),
])
def test_wrong_visit(passage, change, visit):
    directions, tiles, portals = passage
    out = directions[0]
    joins, paths = out["joins"], out["paths"]
    dest = out["destination"]
    if change == "portals":
        entries, exits = portals["dk8-s8-jeroniki", dest]
        entries[paths[3]], exits[paths[3]] = exits[paths[3]], entries[paths[3]]
    elif change == "links":
        # Keep every gap and the continuity of each renamed link intact.
        first, second = paths[2], paths[4]
        for ends in portals["dk65-01", dest]:
            ends[first], ends[second] = ends[second], ends[first]
        paths[2], paths[4] = second, first
        for i in (2, 4):
            joins[i - 1]["entry"] = joins[i]["exit"] = paths[i]
    else:
        del joins[2:4], paths[3:5], out["tiles"][3:5]
        joins[2]["exit"] = paths[2]
    out.pop("paths")  # The exported corridor only retains joins and tiles.
    with pytest.raises(ValueError, match=visit):
        wave_corridors.audit(7, dict(links=[], corridors=directions), tiles, REGIONS)


def test_variant_a_fasty_control_routes():
    source = yaml.safe_load((DATA / "Streaming/route_links.yaml").read_text(encoding="utf-8"))
    legacy = next(c for c in source["corridors"] if c["id"] == "bialystok-tykocin")
    start = legacy["tiles"].index("dk65-04")
    leg = legacy["tiles"][start:start + 4]
    assert leg == ["dk65-04", "dk65-05", "dk65-06", "dk65-07"]
    tiles = {tile: tile_bounds(tile) for tile in leg}
    result = wave_corridors.links.corridor(dict(legacy, tiles=leg), tiles, [], REGIONS)
    assert len(result["joins"]) == 3
    for join in result["joins"]:
        assert join["side"] in wave_corridors.OPPOSITE
        assert join["gapM"] <= wave_corridors.tg.PORTAL_TOL_M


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
    script = REPO / "artifacts/regen-wave-25-s25/linki.py"
    merge = run_path(str(script))["merge"]
    source = (DATA / "Streaming/route_links.yaml").read_text(encoding="utf-8")
    new = merge(source, proposal())
    before = yaml.safe_load(source)
    after = yaml.safe_load(new)
    for key in ("links", "corridors"):
        existing_ids = {row["id"] for row in before[key]}
        expected = [row for row in proposal()[key] if row["id"] not in existing_ids]
        assert after[key] == before[key] + expected
    assert merge(new, proposal()) == new
