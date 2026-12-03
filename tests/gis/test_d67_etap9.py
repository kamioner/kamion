import csv
import json
import math
from pathlib import Path

import geopandas as gpd
import networkx as nx
import pytest
import yaml
from pyproj import Transformer
from shapely.geometry import Point, box

from tools.worldgen import osm_extract, powiaty, roadgraph, sources
from tools.worldgen.qa.edge_closures_check import closures
from tools.worldgen.regions import REGIONS, source_pins

ROOT = Path(__file__).resolve().parents[2]
PLAN = ROOT / "Data/Plans/d67-etap9"
REGION_DIR = ROOT / "Data/Regions"
MANIFESTS = ROOT / "Data/SourceManifests"
ANCHOR = "dk8-wasilkow-03"
PILOT = "dk19-sokolka-01"


def rows(name):
    with (PLAN / name).open(encoding="utf-8", newline="") as stream:
        return list(csv.DictReader(stream))


def json_doc(path):
    return json.loads(path.read_text(encoding="utf-8"))


def point(row, prefix):
    return [float(row[f"{prefix}_{axis}"]) for axis in ("E", "N")]


def test_queue_visits_and_build_spec():
    queue = rows("queue.csv")
    tiles = [r["tile"] for r in queue]
    assert tiles == [f"dk19-sokolka-{i:02}" for i in range(1, 22)]
    assert [r["depends_on"] for r in queue] == [ANCHOR, *tiles[:-1]]
    spec = json_doc(ROOT / "Data/build_regions.d67-etap9.json")
    assert spec["regions"] == ["d67-full", *tiles]
    visits = rows("przejazd.csv")
    ordered = [ANCHOR, *tiles]
    for direction, order, length in (("tam", ordered, 32284.089), ("powrot", ordered[::-1], 32274.932)):
        route = [r for r in visits if r["kierunek"] == direction]
        assert [r["region"] for r in route] == order
        assert float(route[0]["od_m"]) == 0
        assert math.isclose(float(route[-1]["do_m"]), length, abs_tol=0.001)
        assert all(float(r["do_m"]) > float(r["od_m"]) for r in route)
        for a, b in zip(route, route[1:]):
            assert a["do_m"] == b["od_m"]
            assert math.dist(point(a, "koniec"), point(b, "start")) < 0.001


def test_seams_preserve_both_carriageways_and_bridge():
    visits = rows("przejazd.csv")
    forward = [r for r in visits if r["kierunek"] == "tam"]
    backward = [r for r in visits if r["kierunek"] == "powrot"][::-1]
    seams = rows("szwy.csv")
    assert len(seams) == 21
    assert [r["rozstaw_m"] for r in seams if " / " in r["przecięcia_EPSG2180"]] == ["13.591", "17.311"]
    for i, seam in enumerate(seams):
        a, b = seam["z"], seam["do"]
        assert (a, b) == (forward[i]["region"], forward[i+1]["region"])
        edge = box(*REGIONS[a].bbox).intersection(box(*REGIONS[b].bbox))
        assert edge.geom_type == "LineString" and edge.length == 2048
        cuts = [list(map(float, s.split())) for s in seam["przecięcia_EPSG2180"].split("/")]
        assert math.dist(cuts[0], point(forward[i], "koniec")) < 0.001
        assert math.dist(cuts[-1], point(backward[i+1], "koniec")) < 0.001
        assert all(edge.distance(Point(p)) < 0.001 for p in cuts)
    assert seams[2]["most_tam"] == "269075493"
    assert not seams[2]["most_powrót"]
    assert len(rows("mosty.csv")) == 7
    assert {r["węzeł_OSM"] for r in rows("kolej.csv")} == {"2139391688", "60038665", "3310608852"}


def border_cuts(graph, east):
    nodes = {n["id"]: (n["x"], n["y"]) for n in graph["nodes"] if n.get("boundary") and n["x"] == east}
    return [(e, nodes[n]) for e in graph["edges"] for n in (e["from"], e["to"]) if n in nodes]


def test_anchor_east_closures_match_planned_crossings():
    anchor = json_doc(REGION_DIR / ANCHOR / "roads.graph.json")
    seam, = (r for r in rows("szwy.csv") if (r["z"], r["do"]) == (ANCHOR, PILOT))
    portal = tuple(map(float, seam["przecięcia_EPSG2180"].split()))
    east = anchor["bbox"][2]
    cuts = border_cuts(anchor, east)
    planned = rows("zapory-kotwicy.csv")
    assert len(cuts) == len(planned) == 2
    expected = {703484277: "portal_DK19", 305194000: "szew_lokalny_Spacerowa"}
    assert {int(r["osm_way"]): r["klasa"] for r in planned} == expected

    for row in planned:
        way = int(row["osm_way"])
        (edge, xy), = ((e, pos) for e, pos in cuts if e["osm_way"] == way)
        assert xy == (float(row["E"]), float(row["N"]))
        assert (math.dist(xy, portal) < 0.001) == (way == 703484277)
        tags = {k: v["v"] for k, v in edge["attrs"].items()}
        assert (tags.get("ref"), tags["highway"], tags.get("name")) == (
            ("19", "trunk", None) if way == 703484277 else (None, "unclassified", "Spacerowa")
        )
        assert [row[key] for key in ("przed_dolaczeniem", "podczas_aktywacji", "oba_ready", "odlaczanie", "po_odlaczeniu")] == [
            "zamknieta", "zamknieta", "otwarta", "zamknieta", "zamknieta"
        ]
    modeled = [r for r in closures(ANCHOR, anchor) if r["edge_xy"][0] == east]
    assert sorted(r["way"] for r in modeled) == sorted(expected)
    assert modeled[0]["row"].distance(modeled[1]["row"]) > 0.5


def test_anchor_east_cuts_have_real_pilot_continuations(monkeypatch):
    manifest = json_doc(MANIFESTS / "osm-geofabrik-podlaskie.json")
    pbf = ROOT / manifest["local_path"]
    if not pbf.is_file():
        pytest.skip("Brak lokalnego PBF z manifestu osm-geofabrik-podlaskie")
    assert sources.sha256_of(pbf) == manifest["sha256"]

    bbox = REGIONS[PILOT].bbox
    project = Transformer.from_crs(2180, 4326, always_xy=True)
    # Odczytaj sąsiedztwo uwzględniane przez filtr dróg (bufor 1 m); bez zapisu cache.
    monkeypatch.setattr(osm_extract, "BBOX_WGS84", project.transform_bounds(*box(*bbox).buffer(1).bounds))
    layers = osm_extract._parse(pbf)
    roads = gpd.GeoDataFrame(layers["roads"], geometry="geometry", crs=4326).to_crs(2180)
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry", crs=2180)
    filter_path = REGION_DIR / PILOT / "graph_filter.authored.json"
    filters = json_doc(filter_path) if filter_path.is_file() else {}
    pilot = roadgraph.build(roads, points, bbox, drop_service=filters.get("drop_service", ()),
                            drop_ways=filters.get("drop_osm_ways", ()))

    cuts = border_cuts(pilot, bbox[0])
    planned = rows("zapory-kotwicy.csv")
    assert sorted(e["osm_way"] for e, _ in cuts) == sorted(int(r["osm_way"]) for r in planned)
    for row in planned:
        way = int(row["osm_way"])
        (edge, xy), = ((e, pos) for e, pos in cuts if e["osm_way"] == way)
        # Ten sam way dochodzi do tego samego punktu z wnętrza kafla 01.
        planned_xy = (float(row["E"]), float(row["N"]))
        assert xy == pytest.approx(planned_xy, abs=0.001)
        assert any(p[0] > bbox[0] for p in edge["geometry"])
        assert edge["attrs"]["oneway"]["v"] == "no"
        same_way = nx.Graph()
        same_way.add_weighted_edges_from((e["from"], e["to"], e["length_m"]) for e in pilot["edges"] if e["osm_way"] == way)
        component = same_way.subgraph(nx.node_connected_component(same_way, edge["from"]))
        assert component.number_of_edges() == same_way.number_of_edges()
        print(f"way={way} pilot_edge={edge['id']} gap_m={math.dist(xy, planned_xy):.3f} "
              f"pilot_segment_m={edge['length_m']:.3f} connected_way_m={component.size(weight='weight'):.3f}")


def test_registered_definitions_match_prg_rings_and_osm_window():
    project = Transformer.from_crs(2180, 4326, always_xy=True)
    osm_window = box(*osm_extract.BBOX_WGS84)
    pbf = json_doc(MANIFESTS / "osm-geofabrik-podlaskie.json")
    county_rows = rows("paczki-powiatowe.csv")
    new = {r["tile"]: r for r in rows("queue.csv")}
    short = set()
    for tile in (ANCHOR, *new):
        reg = REGIONS[tile]
        ring = powiaty.ring_bbox(reg.origin)
        assert osm_window.covers(box(*project.transform_bounds(*ring)))
        assert abs(sum(powiaty.powiat_shares(ring).values()) - 1) < 0.001
        ring_counties = powiaty.powiaty_for_bbox(ring)
        assert {(r["teryt"], r["paczka"]) for r in county_rows if r["region"] == tile} == {
            (county, kind) for county in {*reg.powiaty, *ring_counties}
            for kind in ("bdot10k", "lod1-2024", "lod2-2017")
        }
        if tile == ANCHOR:
            continue
        assert all(box(*reg.bbox).intersection(box(*other.bbox)).area == 0
                   for other in REGIONS.values() if other.id != tile)
        folder = REGION_DIR / tile
        definition = yaml.safe_load((folder / "region.yaml").read_text(encoding="utf-8"))
        if not (folder / "roads.graph.json").exists():
            assert definition["definition_only"]
        assert tuple(definition["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax")) == reg.bbox
        assert reg.powiaty == powiaty.powiaty_for_bbox(reg.bbox)
        assert source_pins(tile)["nmt_year"] == "2025"
        restriction = json_doc(folder / "turn_restrictions.json")
        assert restriction["source_sha256"] == pbf["sha256"]
        assert restriction["schema"] == "truck-sim-pl/turn-restrictions/1"
        ids = [r["id"] for r in restriction["restrictions"]]
        assert ids == sorted(set(ids))
        if json_doc(folder / "route_endpoints.json")["no_standalone_start"]:
            short.add(tile)
    assert short == {"dk19-sokolka-02", "dk19-sokolka-18", "dk19-sokolka-20"}


def test_route_links_draft_accounts_for_each_visit():
    draft = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    links = {f"link:{link['id']}": link for link in draft["links"]}
    visits = rows("przejazd.csv")
    used = set()
    for direction, corridor in zip(("tam", "powrot"), draft["corridors"], strict=True):
        expected = [r for r in visits if r["kierunek"] == direction]
        assert corridor["tiles"] == [r["region"] for r in expected]
        for path, visit in zip(corridor["paths"], expected, strict=True):
            assert path not in used
            used.add(path)
            link = links[path]
            assert link["tile"] == visit["region"]
            assert link["destination"] == corridor["destination"]
            for key, prefix in (("start_epsg2180", "start"), ("end_epsg2180", "koniec")):
                dk8_end = link["tile"] == ANCHOR and (direction, prefix) in {
                    ("tam", "start"), ("powrot", "koniec"),
                }
                if dk8_end:
                    assert link[key][1] == REGIONS[ANCHOR].bbox[1]
                else:
                    assert math.dist(link[key], point(visit, prefix)) < 0.001
            assert all(box(*REGIONS[link["tile"]].bbox).covers(Point(p)) for p in link["via_epsg2180"])
    assert used == links.keys()


def test_dk8_approach_is_pinned_to_existing_portals():
    draft = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    neighbour = json_doc(REGION_DIR / "dk8-wasilkow-02" / "roads.graph.json")
    anchor = json_doc(REGION_DIR / ANCHOR / "roads.graph.json")
    south = REGIONS[ANCHOR].bbox[1]
    for destination, endpoint, way, anchor_edge, neighbour_edge in (
        ("sokolka-dk19", "start_epsg2180", 703487195, "from", "to"),
        ("wasilkow-dk19", "end_epsg2180", 703487196, "to", "from"),
    ):
        planned = next(r[endpoint] for r in draft["links"] if r["tile"] == ANCHOR and r["destination"] == destination)
        for graph, endpoint_key in ((anchor, anchor_edge), (neighbour, neighbour_edge)):
            ids = {e[endpoint_key] for e in graph["edges"] if e["osm_way"] == way}
            actual = [(n["x"], n["y"]) for n in graph["nodes"]
                      if n["id"] in ids and n.get("boundary") and n["y"] == south]
            assert actual and min(math.dist(planned, point) for point in actual) < 0.001


def test_cache_pins_and_mask_inventory():
    pins = rows("cache.csv")
    assert len({(p["manifest"], p["godlo"], p["local_path"]) for p in pins}) == len(pins)
    manifests = {p["manifest"]: json_doc(MANIFESTS / f"{p['manifest']}.json") for p in pins}
    for pin in pins:
        entry = manifests[pin["manifest"]]["files"]
        assert sum(pin["sha256"] == r["sha256"] and pin["local_path"] == r["local_path"] for r in entry) == 1
    for product in ("NMT", "ORTO"):
        sheets = [r for r in rows("arkusze.csv") if r["produkt"] == product]
        assert {r["region"] for r in sheets} == {r["tile"] for r in rows("queue.csv")}
        gods = {r["godło_1_5000"] for r in sheets}
        assert len(gods) == 41
        assert gods == {r["godlo"] for r in pins if r["manifest"].startswith(f"gugik-{product.lower()}-")}
    county_manifests = {f"gugik-{r['paczka']}-{r['teryt']}" for r in rows("paczki-powiatowe.csv")}
    assert {(p["manifest"], p["local_path"]) for p in pins if p["manifest"] in county_manifests} == {
        (ident, r["local_path"]) for ident in county_manifests
        for r in json_doc(MANIFESTS / f"{ident}.json")["files"]
    }
    coverage = rows("pokrycie.csv")
    assert [r["region"] for r in coverage] == [r["tile"] for r in rows("queue.csv")]
    assert all(r["NMT_NoData_rdzen"] == r["NMT_NoData_z_marginesem"] == r["ORTO_NoData_rdzen"] == "0"
               for r in coverage)
