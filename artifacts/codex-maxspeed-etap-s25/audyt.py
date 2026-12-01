"""Audit the D67 stage axes against the pinned local OSM snapshot (EPSG:2180)."""
import csv
import hashlib
import json
import math
from collections import Counter, defaultdict
from pathlib import Path
import sys

import networkx as nx
import osmium
from pyproj import Transformer
from shapely import LineString, Point, Polygon, STRtree, box, prepare, union_all
from shapely.ops import substring

sys.path.insert(0, "tools/worldgen")
import roadgraph
from streetscape.signs_route import parse_traffic_sign

OUT = Path(__file__).parent
ART = OUT.parent
DATA = Path("Data")
MATCH_M = 0.22  # 0.1 m rounding on some plan vertices, plus interpolated seams
SIGN_M = 25.0  # candidates near the axis, matching the streetscape snap radius
CONTEXT_M = 300.0  # WORKING_VALUE: look around the four DK65 fills for boundary evidence
DK65_FILLS = {272699573, 407798961, 58806560, 440562862}


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def table(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def write(name, rows):
    with (OUT / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def ends(tile):
    data = load(DATA / "Regions" / tile / "route_endpoints.json")
    return [data["start_epsg2180"], *data.get("via_epsg2180", []), data["end_epsg2180"]]


def close_to(line, xy):
    return line.project(Point(xy))


def axes():
    synthesis = {row["label"]: LineString(row["point_chain"])
                 for row in load(ART / "codex-road-synthesis-s25/pomiary.json")["routes"]}
    dk65 = [row for row in table(ART / "codex-road-dk65-north-s25/odcinki.csv")
            if row["trasa"] == "DK65 północ"]
    dw676 = LineString(load(ART / "codex-road-dw-local-s25/korytarze-pomiar.json")["676_suprasl"]["xy"])
    dk8 = load(ART / "codex-road-dk8-north-s25/pomiar.json")
    finish = next(row["stations_m"][0] for row in dk8["side_roads"] if row["way"] == 250634875)
    return {
        "1 DW669": synthesis["DW669"],
        "1 S8/DW671": synthesis["S8 W"],
        "2 DW678": synthesis["DW678"],
        "3 DK65": LineString([(float(dk65[0]["E_od"]), float(dk65[0]["N_od"])),
                              *((float(r["E_do"]), float(r["N_do"])) for r in dk65)]),
        "4 DW676": substring(dw676, close_to(dw676, ends("dw676-suprasl-01")[0]), dw676.length),
        "5 DK8": substring(LineString(dk8["route_2180"]), 0, finish),
        "6 DK65/DW670/DK8": synthesis["DW670"],
    }


def extract(pbf, area):
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    west, south, east, north = Transformer.from_crs(2180, 4326, always_xy=True).transform_bounds(*area.bounds)
    roads, signs, settlements = {}, [], {}
    prepare(area)
    features = osmium.osm.NODE | osmium.osm.WAY
    for obj in osmium.FileProcessor(str(pbf), features).with_locations():
        if isinstance(obj, osmium.osm.Node):
            sign_tags = [(key, obj.tags.get(key)) for key in ("traffic_sign", "traffic_sign:forward", "traffic_sign:backward")
                         if obj.tags.get(key)]
            if not sign_tags or not obj.location.valid() or not (west <= obj.lon <= east and south <= obj.lat <= north):
                continue
            tags = dict(obj.tags)
            point = Point(project(obj.lon, obj.lat))
            if not area.intersects(point):
                continue
            for key, raw in sign_tags:
                codes = ["E-17a"] if raw == "city_name" else parse_traffic_sign(raw, tags)
                codes = [c for c in codes if c.startswith("B-33") or c in {"B-34", "D-42", "D-43", "E-17a", "E-18a"}]
                if codes:
                    direction = (tags.get("traffic_sign:direction") or tags.get("direction", "")
                                 if key == "traffic_sign" else key.split(":")[1])
                    signs.append((obj.id, point, codes, direction, key, raw))
        elif obj.tags.get("highway") in roadgraph.DRIVABLE or obj.tags.get("landuse") in {
            "residential", "farmyard"
        }:
            nodes = [(n.ref, n.lon, n.lat) for n in obj.nodes if n.location.valid()]
            if len(nodes) != len(obj.nodes) or len(nodes) < 2:
                continue
            ids, lon, lat = zip(*nodes)
            if max(lon) < west or min(lon) > east or max(lat) < south or min(lat) > north:
                continue
            x, y = project(lon, lat)
            line = LineString(zip(x, y))
            if not area.intersects(line) or line.length == 0:
                continue
            if obj.tags.get("highway") in roadgraph.DRIVABLE:
                roads[obj.id] = (line, ids, dict(obj.tags))
            elif line.is_ring:
                settlements[obj.id] = (obj.tags.get("landuse"), Polygon(line))
    return roads, signs, settlements


def directed_axis(roads, anchors, refs):
    """Reuse the authored control points, snapping to a directed PBF segment within the plan's rounding."""
    graph = nx.DiGraph()
    segments = {}
    for way, (line, ids, tags) in roads.items():
        ref = set(tags.get("ref", "").split(";"))
        if not (refs & ref or tags["highway"].endswith("_link") or tags.get("junction") == "roundabout"):
            continue
        coords = list(line.coords)
        direction = roadgraph.edge_attrs(tags, line.length)["oneway"]["v"]
        for a, b, xy, yz in zip(ids, ids[1:], coords, coords[1:]):
            if xy != yz:
                segments[(a, b)] = (xy, yz, direction, way)
    keys = list(segments)
    lines = [LineString(segments[key][:2]) for key in keys]
    tree = STRtree(lines)
    splits = defaultdict(list)
    anchor_ids = []
    for index, xy in enumerate(anchors):
        p = Point(xy)
        i = tree.nearest(p)
        key = keys[i]
        line = lines[i]
        s = line.project(p)
        if line.distance(p) > MATCH_M:
            raise ValueError(f"unmatched authored control point: {xy}, {line.distance(p):.2f} m")
        if s <= 0.005 or s >= line.length - 0.005:
            anchor_ids.append(key[0] if s <= 0.005 else key[1])
        else:
            anchor_ids.append(-index - 1)
            splits[key].append((s, -index - 1, line.interpolate(s).coords[0]))
    for (a, b), (xy, yz, direction, way) in segments.items():
        chain = [(0.0, a, xy), *sorted(splits[a, b]), (math.dist(xy, yz), b, yz)]
        for (start, u, p), (stop, v, q) in zip(chain, chain[1:]):
            graph.add_node(u, xy=p)
            graph.add_node(v, xy=q)
            if direction != "-1":
                graph.add_edge(u, v, weight=stop - start, way=way)
            if direction != "yes":
                graph.add_edge(v, u, weight=stop - start, way=way)
    path = [anchor_ids[0]]
    for a, b in zip(anchor_ids, anchor_ids[1:]):
        path.extend(nx.shortest_path(graph, a, b, weight="weight")[1:])
    return LineString([graph.nodes[i]["xy"] for i in path])


def road_pieces(axis, roads):
    """Match plan segments using all three sample points to eliminate perpendicular crossings."""
    ways = list(roads)
    lines = [roads[way][0] for way in ways]
    tree = STRtree(lines)
    station = 0.0
    pieces = []
    for a, b in zip(axis.coords, list(axis.coords)[1:]):
        length = math.dist(a, b)
        if not length:
            continue
        seg = LineString([a, b])
        samples = [Point(a), seg.interpolate(0.5, normalized=True), Point(b)]
        choices = []
        for i in tree.query(samples[1], predicate="dwithin", distance=MATCH_M):
            line = lines[i]
            errors = [line.distance(p) for p in samples]
            if max(errors) <= MATCH_M:
                direction = "forward" if line.project(samples[0]) < line.project(samples[-1]) else "backward"
                choices.append((sum(errors), ways[i], direction))
        _, way, direction = min(choices, default=(0, None, ""))
        if pieces and pieces[-1][2:] == (way, direction):
            pieces[-1] = (pieces[-1][0], station + length, way, direction)
        else:
            pieces.append((station, station + length, way, direction))
        station += length
    return pieces


def sign_rows(label, axis, pieces, roads, signs):
    for node, point, codes, direction, key, raw in signs:
        distance = axis.distance(point)
        if distance > SIGN_M:
            continue
        s = axis.project(point)
        nearby = [p for p in pieces if p[2] is not None and p[0] - 1 <= s <= p[1] + 1]
        attached = [p for p in nearby if node in roads[p[2]][1]]
        for code in codes:
            following = []
            for start, stop, way, travel in attached:
                if direction not in {"forward", "backward"}:
                    continue
                follows_axis = direction == travel
                if (follows_axis and stop > s + 0.3) or (not follows_axis and start < s - 0.3):
                    following.append((way, roads[way][2].get(f"maxspeed:{direction}", roads[way][2].get("maxspeed", ""))))
            finding = "UNVERIFIED"
            if code.startswith("B-33_") and len(following) == 1 and distance <= MATCH_M:
                value = following[0][1]
                finding = "brak limitu za znakiem" if not value else "zgodny" if value == code[5:] else "sprzeczny"
            if code == "D-42" and len(following) == 1 and distance <= MATCH_M and following[0][1] == "90":
                finding = "rozjazd granicy D-42 i limitu 90"
            yield dict(os=label, m=round(s, 2), osm_node=node, znak=code, kierunek=direction,
                       E=round(point.x, 2), N=round(point.y, 2), dystans_m=round(distance, 2),
                       way_topologiczny=";".join(str(p[2]) for p in attached),
                       way_i_limit_za_znakiem=json.dumps(following, ensure_ascii=False),
                       tag=key, raw=raw, wynik=finding)


def speed_rows(label, axis, pieces, roads):
    authored = roadgraph.load_authored_speeds() if roadgraph.AUTHORED_SPEEDS.is_file() else {}
    for start, stop, way, direction in pieces:
        tags = roads[way][2] if way is not None else {}
        attr = roadgraph.edge_attrs(tags, stop-start)["maxspeed"] if tags else {}
        after = roadgraph.edge_attrs(tags, stop-start, authored.get(way))["maxspeed"] if tags else {}
        p, q = axis.interpolate(start), axis.interpolate(stop)
        extras = {k: v for k, v in tags.items() if k.startswith(("maxspeed:", "source:maxspeed", "zone:traffic"))}
        oneway = tags.get("oneway", "yes" if tags.get("highway") in {"motorway", "motorway_link"} or
                          tags.get("junction") == "roundabout" else "no")
        wrong_dir = direction == "backward" and oneway in {"yes", "1", "true"} or direction == "forward" and oneway == "-1"
        yield dict(os=label, od_m=round(start, 3), do_m=round(stop, 3), dl_m=round(stop-start, 3),
                   od_E=round(p.x, 2), od_N=round(p.y, 2), do_E=round(q.x, 2), do_N=round(q.y, 2),
                   osm_way=way, ref=tags.get("ref", ""), name=tags.get("name", ""), highway=tags.get("highway", ""),
                   oneway=oneway, kierunek_osm=direction, przeciwny_do_oneway=int(wrong_dir), lanes=tags.get("lanes", ""),
                   maxspeed=tags.get("maxspeed", ""), tagi_predkosci=json.dumps(extras, ensure_ascii=False, sort_keys=True),
                   graf_przed=attr.get("v"), zrodlo_grafu_przed=attr.get("src", ""),
                   graf_po=after.get("v"), zrodlo_grafu_po=after.get("src", ""))


def dk65_context(rows, roads, signs, settlements):
    for i, row in enumerate(rows):
        way = row["osm_way"]
        if way not in DK65_FILLS:
            continue
        line, ids, tags = roads[way]
        previous, following = rows[i-1], rows[i+1]
        neighbors = [roads[r["osm_way"]] for r in (previous, following)]
        assert all(r["maxspeed"] == "90" and r["highway"] == "primary" and r["oneway"] == "no" and r["lanes"] in {"2", ""}
                   for r in (previous, following))
        assert all(set(ids).intersection(other_ids) for _, other_ids, _ in neighbors)
        landuse = sorted((round(line.distance(p), 2), oid, landuse) for oid, (landuse, p) in settlements.items()
                         if line.distance(p) <= CONTEXT_M)
        boundaries = sorted((round(line.distance(p), 2), node, codes) for node, p, codes, *_ in signs
                            if line.distance(p) <= CONTEXT_M)
        yield dict(os=row["os"], way=way, od_m=row["od_m"], do_m=row["do_m"], dl_way_m=round(line.length, 2),
                   przed=previous["osm_way"], po=following["osm_way"], ref=tags["ref"], bridge=tags.get("bridge", ""),
                   landuse_do_300m=json.dumps(landuse), znaki_do_300m=json.dumps(boundaries))


def plot_dk65(axis, rows):
    """Draw the unchanged road geometry with graph speeds before and after the fills."""
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    colors = {50: "#be4133", 90: "#136e62"}
    sites = [row for row in rows if row["osm_way"] in DK65_FILLS]
    fig, panels = plt.subplots(2, len(sites), figsize=(10, 4.5), layout="constrained")
    fig.suptitle("Cztery mosty na DK65 · prędkość w grafie")
    for column, site in enumerate(sites):
        start, stop = site["od_m"], site["do_m"]
        span = substring(axis, start - 65, stop + 65)
        bridge = substring(axis, start, stop)
        for i, key in enumerate(("graf_przed", "graf_po")):
            panel = panels[i, column]
            panel.plot(*span.xy, linewidth=4, color=colors[90])
            panel.plot(*bridge.xy, linewidth=5, color=colors[site[key]], solid_capstyle="butt")
            panel.set_aspect("equal", adjustable="datalim")
            panel.set_xticks([])
            panel.set_yticks([])
            panel.set_title(f"w{site['osm_way']} · {site['dl_m']:.0f} m" if i == 0 else "")
            panel.set_xlabel(f"{site[key]} km/h" + (" · WORKING_VALUE" if i else " · domyślne"))
            if column == 0:
                panel.set_ylabel("Po" if i else "Przed")
    fig.supxlabel("Zielone odcinki sąsiednie · OSM 90 km/h     |     EPSG:2180 · © OpenStreetMap contributors")
    fig.savefig(OUT / "dk65-przed-po.png", dpi=96)
    plt.close(fig)


def main():
    routes = axes()
    tiles1 = table(DATA / "Plans/d67-etap1/queue.csv")
    extent = union_all([line.buffer(300) for line in routes.values()] +
                       [box(*bounds["bbox"]).buffer(50) for bounds in load(Path("docs/reports/map/s8_loop_plan.json"))["tiles"]])
    manifest = load(DATA / "SourceManifests/osm-geofabrik-podlaskie.json")
    pbf = DATA / "raw/osm/podlaskie-261108.osm.pbf"
    with pbf.open("rb") as stream:
        assert hashlib.file_digest(stream, "sha256").hexdigest() == manifest["sha256"]
    roads, signs, settlements = extract(pbf, extent)
    points669 = [xy for row in tiles1 if row["chain"] == "DW669" for xy in ends(row["tile"])]
    # Adjacent tile definitions round the same crossing independently; follow listed points in order.
    anchors = [xy for i, xy in enumerate(points669) if i == 0 or math.dist(xy, points669[i-1]) > MATCH_M]
    routes["1 DW669"] = directed_axis(roads, anchors, {"669", "678"})
    crossings = table(DATA / "Plans/d67-etap1/szwy.csv")
    anchors = [[float(v) for v in row["przecięcia_EPSG2180"].split()] for row in crossings if row["korytarz"] == "S8 W"]
    routes["1 S8/DW671"] = directed_axis(roads, anchors, {"S8", "671"})
    speed, signal, summary = [], [], []
    for label, axis in routes.items():
        pieces = road_pieces(axis, roads)
        rows = list(speed_rows(label, axis, pieces, roads))
        signs_here = list(sign_rows(label, axis, pieces, roads, signs))
        speed.extend(rows)
        signal.extend(signs_here)
        lengths = Counter()
        directional = 0.0
        wrong_dir = 0.0
        overridden = 0.0
        for row in rows:
            key = row["zrodlo_grafu_przed"] or "unmatched"
            lengths[key] += row["dl_m"]
            if row["przeciwny_do_oneway"]:
                wrong_dir += row["dl_m"]
            if row["zrodlo_grafu_po"] == "authored_override":
                overridden += row["dl_m"]
            if not row["maxspeed"] and {"maxspeed:forward", "maxspeed:backward"} <= json.loads(row["tagi_predkosci"]).keys():
                directional += row["dl_m"]
        total = axis.length
        summary.append(dict(os=label, m=round(total, 2), osm_m=round(lengths["osm"], 2),
                            derived_m=round(lengths["derived"], 2), bez_tagu_m=round(lengths["default"], 2),
                            niedopasowane_m=round(lengths["unmatched"], 2),
                            pokrycie_pct=round((lengths["osm"]+lengths["derived"])/total*100, 2),
                            tylko_kierunkowe_m=round(directional, 2), przeciwnie_do_oneway_m=round(wrong_dir, 2),
                            override_m=round(overridden, 2), fallback_po_m=round(lengths["default"]-overridden, 2),
                            braki_way=len({r["osm_way"] for r in rows if r["zrodlo_grafu_przed"] == "default"}),
                            B33=sum(r["znak"].startswith("B-33") for r in signs_here),
                            D42_D43=sum(r["znak"] in {"D-42", "D-43"} for r in signs_here),
                            E17a_E18a=sum(r["znak"] in {"E-17a", "E-18a"} for r in signs_here)))
        if label == "3 DK65":
            write("dk65-kontekst.csv", list(dk65_context(rows, roads, signs, settlements)))
            plot_dk65(axis, rows)
    write("odcinki.csv", speed)
    write("znaki.csv", signal)
    write("pokrycie.csv", summary)
    for row in summary:
        print(row)


if __name__ == "__main__":
    main()
