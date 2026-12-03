"""Read-only DW678 audit: directional route edges, pinned OSM tags and offline plots."""

import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import sys

import networkx as nx
import osmium
from pyproj import Transformer
from shapely import LineString, Point
from shapely.ops import substring
import yaml

REPO = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(REPO / "tools/worldgen"))
import roadgraph
from roads import pipeline
from roads.build_world import control_route_path
from streetscape.signs_route import parse_traffic_sign

DATA = REPO / "Data"
# Stations from the stage-2 audit on the synthesis axis (not directional chainage).
SITES = {
    "Luka 1": (3377.734, 3456.293, 3240, 3600),
    "Luka 2": (9649.281, 13556.130, 9450, 13750),
    "Lipowa": (14563.511, 14593.8, 14465, 14700),
    "Luka 3": (23208.343, 23453.436, 23050, 23454),
}
DIRECTIONS = {"dw678-to-lupianka": "Łupianka Stara", "dw678-to-krywlany": "Krywlany"}
SIGN_CODES = {"D-42", "D-43", "B-34"}
LIPOWA_SIGN = 12184867233


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def link_path(tile, link):
    graph = pipeline.effective_graph(tile)
    directed = roadgraph.to_digraph(graph)
    stops = [link["start_epsg2180"], *link.get("via_epsg2180", []), link["end_epsg2180"]]
    nodes = [min(directed.nodes, key=lambda n: math.dist((directed.nodes[n]["x"], directed.nodes[n]["y"]), xy))
             for xy in stops]
    return graph, directed, [nodes[0], *(n for a, b in zip(nodes, nodes[1:])
                                        for n in nx.shortest_path(directed, a, b, weight="length")[1:])]


def oriented_edge(directed, edges, u, v):
    edge = edges[directed[u][v]["id"]]
    forward = u == edge["from"]
    geometry = edge["geometry"] if forward else edge["geometry"][::-1]
    return u, v, forward, edge, LineString(geometry)


def terminal_segment(directed, edges, nodes, point, returning):
    """The survey ends inside a two-way edge. Cover the tail skipped by the route's node snap."""
    endpoint = nodes[0] if returning else nodes[-1]
    adjacent = directed.in_edges(endpoint) if returning else directed.out_edges(endpoint)
    pieces = []
    for u, v in adjacent:
        _, _, forward, edge, line = oriented_edge(directed, edges, u, v)
        along = line.project(point)
        if line.distance(point) <= 0.01 and 0 < along < line.length:
            if returning:
                pieces.append(("koniec-osi", v, forward, edge, substring(line, along, line.length)))
            else:
                pieces.append((u, "koniec-osi", forward, edge, substring(line, 0, along)))
    if len(pieces) != 1:
        raise ValueError(f"DW678 terminal has {len(pieces)} candidate edges at {point}")
    return pieces[0]


def route_edges(terminal):
    cfg = yaml.safe_load((DATA / "Streaming/route_links.yaml").read_text(encoding="utf-8"))
    links = {link["id"]: link for link in cfg["links"]}
    for corridor in cfg["corridors"]:
        if corridor["id"] not in DIRECTIONS:
            continue
        direction = DIRECTIONS[corridor["id"]]
        station = 0.0
        for tile, source in zip(corridor["tiles"], corridor["paths"], strict=True):
            if source == "route":
                graph, directed, nodes = control_route_path(tile)
            else:
                graph, directed, nodes = link_path(tile, links[source.removeprefix("link:")])
            edges = {e["id"]: e for e in graph["edges"]}
            path = [oriented_edge(directed, edges, u, v) for u, v in zip(nodes, nodes[1:])]
            if tile == "dw678-13":
                returning = corridor["id"] == "dw678-to-krywlany"
                tip = terminal_segment(directed, edges, nodes, terminal, returning)
                path = [tip, *path] if returning else [*path, tip]
            for u, v, forward, edge, line in path:
                yield direction, tile, station, u, v, forward, edge, line
                station += line.length


def extract_pbf(way_ids, area):
    source = load(DATA / "SourceManifests/osm-geofabrik-podlaskie.json")
    path = REPO / source["local_path"]
    with path.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != source["sha256"]:
            raise ValueError(f"SHA-256 mismatch: {path}")
    to_xy = Transformer.from_crs(4326, 2180, always_xy=True)
    west, south, east, north = Transformer.from_crs(2180, 4326, always_xy=True).transform_bounds(*area.bounds)
    ways, signs = {}, []
    for obj in osmium.FileProcessor(str(path), osmium.osm.NODE | osmium.osm.WAY):
        if isinstance(obj, osmium.osm.Way):
            if obj.id in way_ids:
                ways[obj.id] = (dict(obj.tags), tuple(n.ref for n in obj.nodes))
            continue
        if not (west <= obj.lon <= east and south <= obj.lat <= north):
            continue
        for key in ("traffic_sign", "traffic_sign:forward", "traffic_sign:backward"):
            raw = obj.tags.get(key)
            if not raw:
                continue
            codes = parse_traffic_sign(raw, dict(obj.tags))
            relevant = [code for code in codes if code in SIGN_CODES or code.startswith("B-33")]
            if relevant:
                direction = key.partition(":")[2] or obj.tags.get("traffic_sign:direction") or obj.tags.get("direction", "")
                signs.extend((obj.id, Point(to_xy.transform(obj.lon, obj.lat)), code, direction, raw) for code in relevant)
    if way_ids - ways.keys():
        raise ValueError(f"Missing PBF ways: {sorted(way_ids - ways.keys())}")
    return ways, signs


def projected_sites(axis, line):
    # Sample the edge ends and its vertices to cover curved edges as well as straight segments.
    stations = [axis.project(Point(xy)) for xy in line.coords]
    lo, hi = min(stations), max(stations)
    return lo, hi, ";".join(name for name, (_, _, a, b) in SITES.items() if lo < b and hi > a)


def graph_profile(route, ways, axis):
    for direction, tile, start, u, v, forward, edge, line in route:
        way = edge["osm_way"]
        tags = ways[way][0]
        travel = "forward" if forward else "backward"
        oneway = roadgraph.edge_attrs(tags, line.length)["oneway"]["v"]
        if (oneway == "yes" and not forward) or (oneway == "-1" and forward):
            raise ValueError(f"{direction}/{tile}/{edge['id']}: conflicts with PBF oneway={oneway}")
        lo, hi, sites = projected_sites(axis, line)
        speed = edge["attrs"]["maxspeed"]
        directional = tags.get(f"maxspeed:{travel}", "")
        yield dict(kierunek=direction, kafel=tile, od_m=round(start, 3), do_m=round(start + line.length, 3),
                   os_od_m=round(lo, 3), os_do_m=round(hi, 3), okna=sites, droga=tags.get("name", ""),
                   ref=tags.get("ref", ""), osm_way=way, krawedz=edge["id"], od_wezla=u, do_wezla=v,
                   kierunek_osm=travel, oneway=oneway, maxspeed_osm=tags.get("maxspeed", ""),
                   maxspeed_kierunkowy=directional, limit_osm=directional or tags.get("maxspeed", "UNVERIFIED"),
                   zrodlo_osm=tags.get("source:maxspeed", ""), inne_tagi=json.dumps(
                       {k: v for k, v in tags.items() if k.startswith("maxspeed:")}, sort_keys=True),
                   graf_kmh=speed["v"], graf_zrodlo=speed["src"], graf_pewnosc=speed["conf"], teren="UNVERIFIED")


def mapped_signs(profile, route, ways, signs):
    # Same 25 m candidate radius as the preceding audit. Follow only the same OSM way for directional assignment.
    for sign_id, point, code, sign_dir, raw in signs:
        for direction in DIRECTIONS.values():
            nearby = [(row, record[-1]) for row, record in zip(profile, route, strict=True)
                      if row["kierunek"] == direction and record[-1].distance(point) <= 25]
            if not nearby:
                continue
            attached = [(row, line) for row, line in nearby if sign_id in ways[row["osm_way"]][1]]
            after = [(row, line) for row, line in attached
                     if line.project(point) < line.length - 0.001 and line.distance(point) <= 0.01]
            row, line = min(after or attached or nearby, key=lambda item: item[1].distance(point))
            if not after or sign_dir not in {"forward", "backward"}:
                applies = "UNVERIFIED"
            else:
                applies = "tak" if row["kierunek_osm"] == sign_dir else "przeciwny"
            yield dict(osm_node=sign_id, kod=code, tag=raw, kierunek_osm_znaku=sign_dir,
                       kierunek_trasy=direction, dotyczy=applies, kafel=row["kafel"], okna=row["okna"],
                       E=round(point.x, 3), N=round(point.y, 3), dystans_m=round(line.distance(point), 3),
                       stacja_m=round(row["od_m"] + line.project(point), 3),
                       osm_way_za=row["osm_way"] if after else "", graf_za=row["graf_kmh"] if after else "",
                       osm_za=row["limit_osm"] if after else "", teren="UNVERIFIED")


def exported_signs(profile, route, axis, boundary):
    """Survey cached sign instances. Distance and facing only identify candidates off the centreline."""
    expected = {"D-42": next(s["kierunek_trasy"] for s in boundary
                            if s["osm_node"] == LIPOWA_SIGN and s["dotyczy"] == "tak"),
                "D-43": next(s["kierunek_trasy"] for s in boundary
                            if s["osm_node"] == LIPOWA_SIGN and s["dotyczy"] == "przeciwny")}
    near_route = {}
    for row, record in zip(profile, route, strict=True):
        if row["okna"]:
            near_route.setdefault(row["kafel"], []).append((row, record[-1]))
    for tile, edges in near_route.items():
        origin = pipeline.load_region(tile)["origin"]
        for path in sorted((DATA / "raw/derived" / tile / "world").glob("instances_*.json")):
            for item in load(path)["instances"]:
                if item["p"] not in {"plate_D-42", "plate_D-43"}:
                    continue
                point = Point(origin["x"] + item["e"], origin["y"] + item["n"])
                station = axis.project(point)
                sites = ";".join(name for name, (_, _, a, b) in SITES.items() if a <= station <= b)
                if not sites:
                    continue
                face = (-math.sin(item["yaw"]), math.cos(item["yaw"]))
                matches = []
                for row, line in edges:
                    distance = line.distance(point)
                    if distance > 15.0:  # Existing OSM sign snap radius, used here to shortlist candidates.
                        continue
                    along = line.project(point)
                    a = line.interpolate(max(0, along - 1))
                    b = line.interpolate(min(line.length, along + 1))
                    dot = ((b.x - a.x) * face[0] + (b.y - a.y) * face[1]) / a.distance(b)
                    if dot <= -math.sqrt(0.5):  # WORKING_VALUE: candidate faces approaching traffic within 45°.
                        matches.append((distance, row, along, dot))
                if matches:
                    distance, row, along, dot = min(matches, key=lambda match: match[0])
                    code = item["p"].removeprefix("plate_")
                    expected_direction = expected[code] if item["src"].startswith(f"osm:node/{LIPOWA_SIGN}") else "UNVERIFIED"
                    yield dict(kafel=tile, plik=path.name, kod=code,
                               identyfikator=item["src"], kierunek_trasy=row["kierunek"],
                               kierunek_wg_wezla=expected_direction, yaw_rad=item["yaw"], iloczyn_skalar=round(dot, 5),
                               osm_way=row["osm_way"], krawedz=row["krawedz"], graf=row["graf_kmh"],
                               zrodlo_grafu=row["graf_zrodlo"], dystans_m=round(distance, 3),
                               stacja_m=round(row["od_m"] + along, 3), os_m=round(station, 3), okna=sites,
                               E=round(point.x, 3), N=round(point.y, 3), teren="UNVERIFIED")


def write_csv(path, rows):
    with path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def plot(out, axis, profile, route, boundary, plates):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.ticker import FormatStrFormatter

    fig, panels = plt.subplots(1, 4, figsize=(10, 2.8), layout="constrained")
    for panel, (name, (lo, hi, a, b)) in zip(panels, SITES.items(), strict=True):
        panel.plot(*substring(axis, a, b).xy, color="#537991", linewidth=2)
        panel.plot(*substring(axis, lo, hi).xy, color="#ad4829", linewidth=4)
        panel.set(title=name, aspect="equal", xticks=[], yticks=[], box_aspect=0.75)
        panel.set_xlabel(f"{lo/1000:.3f}–{hi/1000:.3f} km")
    fig.suptitle("Przed audytem B-135 · oś planistyczna i zgłoszone odcinki")
    fig.supxlabel("EPSG:2180 · © OpenStreetMap contributors", fontsize=8)
    fig.savefig(out / "przed.png", dpi=96)
    plt.close(fig)

    fig, panels = plt.subplots(2, 4, figsize=(10, 4.5), layout="constrained")
    for row_i, direction in enumerate(DIRECTIONS.values()):
        for col, (name, (lo, hi, a, b)) in enumerate(SITES.items()):
            panel = panels[row_i, col]
            pieces = [(row, record[-1]) for row, record in zip(profile, route, strict=True)
                      if row["kierunek"] == direction and name in row["okna"].split(";")]

            def chainage(reference_station):
                point = axis.interpolate(reference_station)
                row, line = min(pieces, key=lambda piece: piece[1].distance(point))
                return (row["od_m"] + line.project(point)) / 1000

            panel.axvspan(*sorted((chainage(lo), chainage(hi))), color="#f3dfd5")
            for row, _ in pieces:
                y = float(row["graf_kmh"])
                missing = row["limit_osm"] == "UNVERIFIED"
                panel.hlines(y, row["od_m"] / 1000, row["do_m"] / 1000,
                             color="#ad4829" if missing else "#245f74", lw=3)
            if name == "Lipowa":
                sign = next(s for s in boundary if s["osm_node"] == LIPOWA_SIGN and s["kierunek_trasy"] == direction)
                x = sign["stacja_m"] / 1000
                panel.axvline(x, color="#444444", linestyle=":")
                actual = next((p["kod"] for p in plates if p["kierunek_trasy"] == direction
                               and p["identyfikator"].startswith(f"osm:node/{LIPOWA_SIGN}")), "")
                expected_label = "OSM: D-42" if sign["dotyczy"] == "tak" else "para: D-43"
                label = f"{expected_label}\neksport: {actual}" if actual else expected_label
                panel.annotate(label, (x, 27), xytext=(3, 0), textcoords="offset points", fontsize=7)
            panel.set(xlim=sorted((chainage(a), chainage(b))), ylim=(20, 111), yticks=[30, 50, 70, 90, 100])
            panel.locator_params(axis="x", nbins=3)
            panel.xaxis.set_major_formatter(FormatStrFormatter("%.2f"))
            panel.tick_params(labelsize=8, labelleft=col == 0)
            panel.grid(axis="y", alpha=0.25)
            if row_i == 0:
                panel.set_title(name)
            if col == 0:
                panel.set_ylabel(f"{direction}\nkm/h", fontsize=9)
    fig.suptitle("Po audycie B-135 · wartości grafu na obu przejazdach")
    fig.supxlabel("km od początku przejazdu · niebieski: tag OSM · rdzawy: brak tagu · © OpenStreetMap contributors", fontsize=8)
    fig.savefig(out / "po.png", dpi=96)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--cached-signs", action="store_true", help="compare existing derived sign instances (read-only)")
    args = parser.parse_args()
    plan = load(REPO / "artifacts/codex-road-synthesis-s25/pomiary.json")
    axis = LineString(next(row["point_chain"] for row in plan["routes"] if row["label"] == "DW678"))
    route = list(route_edges(Point(axis.coords[-1])))
    ways, signs = extract_pbf({row[-2]["osm_way"] for row in route}, axis.buffer(25))
    profile = list(graph_profile(route, ways, axis))
    boundary = list(mapped_signs(profile, route, ways, signs))
    if {r["kierunek_trasy"] for r in boundary if r["osm_node"] == LIPOWA_SIGN} != set(DIRECTIONS.values()):
        raise ValueError("Lipowa city_limit missing from the directional profile")
    args.output.mkdir(parents=True, exist_ok=True)
    write_csv(args.output / "profil.csv", profile)
    write_csv(args.output / "znaki-pbf.csv", boundary)
    plates = []
    if args.cached_signs:
        plates = list(exported_signs(profile, route, axis, boundary))
        if {r["kod"] for r in plates if f"osm:node/{LIPOWA_SIGN}" in r["identyfikator"]} != {"D-42", "D-43"}:
            raise ValueError("Lipowa D-42/D-43 pair missing from derived instances")
        write_csv(args.output / "znaki-eksport.csv", plates)
    plot(args.output, axis, profile, route, boundary, plates)
    for direction in DIRECTIONS.values():
        rows = [r for r in profile if r["kierunek"] == direction]
        print(f"{direction}: {len(rows)} edges, {rows[-1]['do_m']:.3f} m")


if __name__ == "__main__":
    main()
