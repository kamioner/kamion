"""Materialize stage 7 from the pinned S19 measurement and local OSM."""
import csv
import json
from pathlib import Path
import sys

import geopandas as gpd
import networkx as nx
import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString, Point, box
from shapely.ops import unary_union

PLAN = Path(__file__).parent
ROOT = PLAN.parents[2]
REGIONS = ROOT / "Data/Regions"
PROOF = ROOT / "artifacts/codex-etap7-plan-s25"
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from navgraph.build_route_graph import build_restrictions_doc, filter_restrictions_for_graph, read_pbf_restrictions
from roadgraph import DRIVABLE, build, to_digraph
from roads.pipeline import effective_graph
from sources import sha256_of

sys.path.insert(0, str(PLAN.with_name("d67-etap7-propozycje")))
import pomiar

NEW = ("s19-krynice-01", "s19-krynice-02")
UPDATE = ("dk65-05", "dk65-06")
CELLS = {(-6, 0): "s8-02", (-5, 0): "s8-01", (-4, 0): "dk65-01",
         (-4, -1): "dk8-s8-jeroniki", (-4, 1): "dk65-02",
         (-4, 2): NEW[0], (-4, 3): NEW[1], (-5, 3): UPDATE[0], (-5, 4): UPDATE[1]}
TITLES = {NEW[0]: "S19 — na północ od Fast",
          NEW[1]: "S19 — węzeł Dobrzyniewo"}
WAYS_OPEN = {UPDATE[0]: {1151531612, 1151531613, 1151531608},
             UPDATE[1]: {1151531613, 1151531608, 1557884361, 1557884362}}


def dump(path, payload, indent=2):
    path.write_text(json.dumps(payload, ensure_ascii=False, indent=indent) + "\n", encoding="utf-8", newline="\n")


def table(name, header, rows):
    with (PLAN / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(header.split(","))
        writer.writerows(rows)


def cell_bounds(i, j):
    x, y = 776971 + 2048 * i, 595199 + 2048 * j
    return (x, y, x + 2048, y + 2048)


def write_regions(measure, pbf, sha):
    # Build only an in-memory OSM topology for GIS planning.
    bounds = {tile: box(*cell_bounds(*ij)) for ij, tile in CELLS.items()
              if tile in NEW + UPDATE}
    roads = []
    projector = Transformer.from_crs(4326, 2180, always_xy=True)
    invert = Transformer.from_crs(2180, 4326, always_xy=True)
    x0 = min(g.bounds[0] for g in bounds.values())
    y0 = min(g.bounds[1] for g in bounds.values())
    x1 = max(g.bounds[2] for g in bounds.values())
    y1 = max(g.bounds[3] for g in bounds.values())
    window = invert.transform_bounds(x0 - 100, y0 - 100, x1 + 100, y1 + 100)
    for way in osmium.FileProcessor(str(pbf)).with_locations().with_filter(
            osmium.filter.EntityFilter(osmium.osm.WAY)).with_filter(osmium.filter.KeyFilter("highway")):
        if way.tags["highway"] not in DRIVABLE or way.tags.get("service") in {"parking_aisle", "drive-through"}:
            continue
        coords = [(node.lon, node.lat) for node in way.nodes if node.location.valid()]
        west, south, east, north = window
        if not any(west <= x <= east and south <= y <= north for x, y in coords):
            continue
        if len(coords) < 2 or len(coords) != len(way.nodes):
            continue
        line = LineString([projector.transform(*point) for point in coords])
        tags = dict(way.tags)
        roads.append(dict(tags, osm_id=way.id, node_ids=[node.ref for node in way.nodes],
                          service=tags.get("service"), geometry=line))
    roads = gpd.GeoDataFrame(roads, geometry="geometry", crs=2180)
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry", crs=2180)
    graphs = {}
    rels = read_pbf_restrictions(str(pbf))
    for ij, tile in CELLS.items():
        directory = REGIONS / tile
        if tile in NEW:
            directory.mkdir(exist_ok=True)
            x, y, xx, yy = bounds[tile].bounds
            region = dict(id=tile, title=TITLES[tile],
                          status=f"WORKING_ASSUMPTION (etap 7, ADR 0203, komórka ({ij[0]},{ij[1]}))",
                          candidate="L_s19_etap7", definition_only=True,
                          crs=dict(horizontal="EPSG:2180 (ETRF2000-PL / CS92)",
                                   vertical="PL-EVRF2007-NH (EPSG:9651)",
                                   axes_unity="X = east, Y = up, Z = north [ADR 0003]"),
                          bbox=dict(xmin=x, ymin=y, xmax=xx, ymax=yy, width_m=2048, height_m=2048),
                          origin=dict(x=int((x + xx) / 2), y=int((y + yy) / 2), z=None),
                          teryt_powiat="2002", products={}, big_products_not_in_git=[],
                          sources=[dict(id="osm-geofabrik-podlaskie", license="ODbL 1.0",
                                        attribution="© OpenStreetMap contributors",
                                        manifest="Data/SourceManifests/osm-geofabrik-podlaskie.json",
                                        manifest_sha256=sha256_of(ROOT / "Data/SourceManifests/osm-geofabrik-podlaskie.json"))],
                          rebuild=[f"wgpy.cmd tools/worldgen/build_region.py --region {tile} --offline-index"])
            (directory / "region.yaml").write_text(yaml.safe_dump(region, sort_keys=False, allow_unicode=True),
                                                   encoding="utf-8", newline="\n")
        if tile in bounds:
            filter_path = directory / "graph_filter.authored.json"
            rules = json.loads(filter_path.read_bytes()) if filter_path.is_file() else {}
            graph = build(roads, points, bounds[tile].bounds,
                          drop_service=rules.get("drop_service", ()), drop_ways=rules.get("drop_osm_ways", ()))
            restrictions = filter_restrictions_for_graph(rels, graph)
            dump(directory / "turn_restrictions.json", build_restrictions_doc(pbf.name, sha, restrictions), indent=1)
            if tile in WAYS_OPEN:
                assert WAYS_OPEN[tile] <= {edge["osm_way"] for edge in graph["edges"]}
        else:
            graph = json.loads((directory / "roads.graph.json").read_bytes())
        graphs[tile] = effective_graph(tile, graph)
    for key in ("rows", "back_rows"):
        way_ids = {row["way"] for row in measure[key]}
        possible = filter_restrictions_for_graph(rels, {"edges": [{"osm_way": wid} for wid in way_ids]})
        dump(PROOF / f"relacje-{key}.json", possible)
    return graphs


def audit_legacy_routes(graphs):
    """Check the existing Fasty control path against the reopened in-memory topology."""
    report = []
    for tile in UPDATE:
        directory = REGIONS / tile
        old = effective_graph(tile)
        new = graphs[tile]
        endpoints = json.loads((directory / "route_endpoints.json").read_bytes())
        paths = []
        for graph in (old, new):
            g = to_digraph(graph)
            stops = [endpoints["start_epsg2180"], *endpoints.get("via_epsg2180", ()), endpoints["end_epsg2180"]]
            nodes = [min(graph["nodes"], key=lambda n: (n["x"] - x)**2 + (n["y"] - y)**2)["id"]
                     for x, y in stops]
            edges = {edge["id"]: edge["osm_way"] for edge in graph["edges"]}
            path = []
            length = 0.0
            for start, end in zip(nodes, nodes[1:]):
                part = nx.shortest_path(g, start, end, weight="length")
                for a, b in zip(part, part[1:]):
                    edge = g[a][b]
                    path.append(edges[edge["id"]])
                    length += edge["length"]
            paths.append((list(dict.fromkeys(path)), round(length, 3)))
        if paths[0] != paths[1]:
            raise ValueError(f"{tile}: zmiana przebiegu trasy przez Fasty: {paths}")
        report.append(dict(region=tile, ways=paths[0][0], before_m=paths[0][1], after_m=paths[1][1]))
    dump(PROOF / "fasty-przed-po.json", report)


def controls(visit, segments, graph, name, first, last):
    """Snap to nodes on the traced ways and ensure the runtime search follows them."""
    xy = {node["id"]: [node["x"], node["y"]] for node in graph["nodes"]}
    by_way = {}
    for edge in graph["edges"]:
        by_way.setdefault(edge["osm_way"], set()).update((edge["from"], edge["to"]))
    inline = {}
    for row in segments:
        if row["end"] < visit["start"] or row["start"] > visit["end"]:
            continue
        line = LineString(row["points"])
        for node in by_way.get(row["way"], []):
            point = Point(xy[node])
            if line.distance(point) > 0.02:
                continue
            station = row["start"] + line.project(point)
            if visit["start"] - 0.02 <= station <= visit["end"] + 0.02:
                inline[node] = station
    nodes = sorted(inline, key=lambda node: (inline[node], node))
    if len(nodes) < 2:
        raise ValueError(f"{name}: za mało węzłów na śladzie")
    if not first and Point(xy[nodes[0]]).distance(Point(visit["enter"])) > 0.02:
        raise ValueError(f"{name}: brak węzła wejściowego")
    if not last and Point(xy[nodes[-1]]).distance(Point(visit["exit"])) > 0.02:
        raise ValueError(f"{name}: brak węzła wyjściowego")
    directed = to_digraph(graph)
    allowed_ways = {row["way"] for row in segments if row["end"] >= visit["start"]
                    and row["start"] <= visit["end"]}
    # Coordinates are resolved again by the runtime, so reject ambiguous equal-distance snaps.
    first_at = {}
    for node, point in xy.items():
        first_at.setdefault(tuple(point), node)
    for node in nodes:
        if first_at[tuple(xy[node])] != node:
            raise ValueError(f"{name}: wieloznaczne współrzędne węzła {node}")
    path = []
    for a, b in zip(nodes, nodes[1:]):
        path.extend(nx.shortest_path(directed, a, b, weight="length")[:-1])
    path.append(nodes[-1])
    edges = {edge["id"]: edge["osm_way"] for edge in graph["edges"]}
    travelled = [edges[directed[a][b]["id"]] for a, b in zip(path, path[1:])]
    if not set(travelled) <= allowed_ways:
        raise ValueError(f"{name}: przejazd poza pomierzonymi ways: {set(travelled) - allowed_ways}")
    return [xy[node] for node in nodes], path, travelled


def trip(directions, graphs):
    runs = []
    seam_rows = []
    links, corridors, checks = [], [], []
    for side, (visits, segments, seams) in directions.items():
        name = "krynice" if side == "tam" else "s8-z-krynic"
        paths, tiles = [], []
        for number, visit in enumerate(visits, 1):
            tile = CELLS[tuple(visit["ij"])]
            start, end = (list(visit[key]) for key in ("enter", "exit"))
            length = visit["end"] - visit["start"]
            ident = f"w25-{side}-{number:02d}-{tile}"
            points, node_path, way_path = controls(visit, segments, graphs[tile], ident,
                                                   number == 1, number == len(visits))
            via = points[1:-1]
            link = dict(id=ident, tile=tile, destination=name,
                        start_epsg2180=points[0], via_epsg2180=via, end_epsg2180=points[-1])
            if ident == "w25-tam-02-s8-01":
                # The through path in s8-01 chooses the lane left of the exit lane.
                link.update(head_from=paths[-1],
                            note="authored_override: przejście na pas zasadniczy S8 przed węzłem Choroszcz")
            links.append(link)
            checks.append(dict(id=ident, nodes=node_path, ways=way_path, start=points[0], end=points[-1]))
            paths.append(f"link:{ident}")
            tiles.append(tile)
            runs.append((side, number, tile, length, *start, *end, ident))
            if side == "tam" and tile in NEW:
                dump(REGIONS / tile / "route_endpoints.json",
                     dict(description=TITLES[tile], provenance="authored_override; ślad OSM, ODbL 1.0",
                          start_epsg2180=start, via_epsg2180=via, end_epsg2180=end,
                          confidence="UNVERIFIED — przejazd zestawu po imporcie"))
        corridors.append(dict(id=f"w25-s19-{side}", destination=name, tiles=tiles, paths=paths))
        for seam in seams:
            before, after = CELLS[tuple(seam["before"])], CELLS[tuple(seam["after"])]
            opposite = [s for s in directions["powrot" if side == "tam" else "tam"][2]
                        if s["before"] == seam["after"] and s["after"] == seam["before"]]
            assert len(opposite) <= 1
            points = [seam["xy"]] + ([opposite[0]["xy"]] if opposite else [])
            seam_rows.append(("S19", side, before, after, seam["m"],
                              " / ".join(f"{x:.6f} {y:.6f}" for x, y in points),
                              f"{seam['xy'][0]:.6f} {seam['xy'][1]:.6f}",
                              seam["angle"], seam["corner"], seam["vertex"],
                              " ".join(map(str, seam["bridge"])),
                              " ".join(f"{wid}={lanes or '?'}" for wid, lanes, _ in seam["lanes"])))
    table("przejazd.csv", "kierunek,wizyta,region,metry,start_x,start_y,end_x,end_y,link", runs)
    table("szwy.csv", "korytarz,kierunek,z,do,metry,przecięcia_EPSG2180,punkt_kierunku_EPSG2180,kąt_od_normalnej,do_narożnika_m,do_węzła_osm_m,most_osm,pasy_50m", seam_rows)
    dump(PROOF / "kontrola-grafu.json", checks)
    proposal = dict(schema="truck-sim-pl/route-links/1", links=links, corridors=corridors)
    (PLAN / "route_links.WORKING_VALUE.yaml").write_text(
        "# authored_override (WORKING_VALUE) — punkty osi do odbioru na grafach po chain.\n"
        + yaml.safe_dump(proposal, sort_keys=False, allow_unicode=True), encoding="utf-8", newline="\n")


def audit_anchors(directions):
    geometry_cache = {}
    records = []
    for side, (visits, segments, _) in directions.items():
        for ij in dict.fromkeys(tuple(v["ij"]) for v in visits):
            tile = CELLS[ij]
            if tile in NEW:
                continue
            directory = REGIONS / tile
            graph = json.loads((directory / "roads.graph.json").read_bytes())
            bounds = box(*graph["bbox"])
            if tile not in geometry_cache:
                geometry = {}
                for edge in graph["edges"]:
                    geometry.setdefault(edge["osm_way"], []).append(LineString(edge["geometry"]))
                geometry_cache[tile] = geometry
            missing = []
            for row in segments:
                part = LineString(row["points"]).intersection(bounds)
                if part.length <= 0.1:
                    continue
                wid = row["way"]
                live = geometry_cache[tile].get(wid, [])
                gap = part.difference(unary_union(live).buffer(0.01)).length if live else part.length
                if gap > 0.1:
                    missing.append((wid, round(gap, 3)))
            assert {wid for wid, _ in missing} <= WAYS_OPEN.get(tile, set()), (tile, missing)
            terrain = json.loads((directory / "terrain.json").read_bytes())
            records.append(dict(region=tile, kierunek=side, nodata=terrain["missing_samples"],
                                brakujące_osm_way_i_m=missing))
    dump(PROOF / "kotwice.json", records)


def main():
    if any((REGIONS / tile / "roads.graph.json").is_file() for tile in NEW):
        raise ValueError("Generator planu służy do przygotowania definicji przed budową etapu 7.")
    manifest = json.loads((ROOT / "Data/SourceManifests/osm-geofabrik-podlaskie.json").read_bytes())
    pbf = ROOT / manifest["local_path"]
    sha = sha256_of(pbf)
    if sha != manifest["sha256"]:
        raise ValueError(f"Niezgodny PBF: {pbf.name}")
    ways, nodes, context = pomiar.load()
    # Choroszcz is a through movement on S8. Relation 12093940 permits
    # 183639800 -> 223394827, so do not take the exit to Choroszcz/Dzikie.
    ways.pop(183639800)
    measure = pomiar.evaluate(ways, nodes, context, pomiar.existing_tiles(), *pomiar.ROUTES["S19"], "S19")
    PROOF.mkdir(parents=True, exist_ok=True)
    directions = {side: (measure[prefix + "visits"], measure[prefix + "rows"],
                         [s for s in measure["seams"] if s["direction"] == side])
                  for side, prefix in (("tam", ""), ("powrot", "back_"))}
    graphs = write_regions(measure, pbf, sha)
    audit_legacy_routes(graphs)
    trip(directions, graphs)
    audit_anchors(directions)
    dump(PROOF / "slad-s19.json", measure)


if __name__ == "__main__":
    main()
