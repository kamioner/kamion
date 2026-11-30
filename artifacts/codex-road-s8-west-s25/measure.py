"""Measure the corridor and draw a map from the local OSM cache."""
import csv
import json
import math
import re
import sqlite3
import statistics
from collections import Counter, defaultdict
from pathlib import Path
from zipfile import ZipFile

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import networkx as nx
import numpy as np
import rasterio
import yaml
from matplotlib.collections import LineCollection
from matplotlib.patches import Patch
from pyproj import Transformer
from rasterio.warp import transform_bounds
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import linemerge, polygonize, substring, unary_union

OUT = Path(__file__).resolve().parent
ROOT = Path("Data/Regions")
GUGIK = Path("Data/raw/gugik")
PLAN = Path("tools/worldgen/regions.py").read_text(encoding="utf-8")
SEED = "s8-12"
END = "Zambrów Wschód"
QUEUE = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-18-s25\queue-full.csv")


def bbox(tile):
    match = re.search(rf'id="{tile}",.*?bbox=\(([^)]+)\)', PLAN, re.S)
    return tuple(map(float, match[1].split(",")))


def points(geometry):
    if geometry.geom_type == "Point":
        return [geometry]
    if hasattr(geometry, "geoms"):
        return [point for part in geometry.geoms for point in points(part)]
    return []


def station(point):
    return round(route.project(point) / 1000, 3)


def xy(point):
    return [round(point.x, 2), round(point.y, 2)]


def tile_cells(geometry, size, x0, y0):
    west, south, east, north = geometry.bounds
    cells = {}
    for i in range(math.floor((west - x0) / size), math.floor((east - x0) / size) + 1):
        for j in range(math.floor((south - y0) / size), math.floor((north - y0) / size) + 1):
            x, y = x0 + size * i, y0 + size * j
            cell = box(x, y, x + size, y + size)
            if geometry.intersection(cell).length > 0.01:
                cells[i, j] = cell
    return cells


def tagged_stats(lines, section):
    groups = Counter()
    for ident, line, tags in lines:
        length = line.intersection(section).length
        if length > 0.01:
            signature = tuple(tags.get(k, "brak") for k in ("highway", "surface", "oneway", "lanes", "maxspeed", "maxspeed:hgv"))
            groups[signature] += length
    return [[list(k), round(v, 1)] for k, v in groups.most_common()]


def data_inventory(area, scope, cells, gap):
    rasters = {}
    failures = []
    candidates = Counter()
    for path in GUGIK.rglob("*"):
        if path.suffix.lower() not in {".tif", ".asc", ".npz"}:
            continue
        product = re.search(r"gugik-(nmpt|nmt|orto)-", str(path))
        if not product:
            continue
        product = product[1]
        candidates[product] += 1
        try:
            if product == "nmpt" and path.suffix.lower() == ".npz":
                with np.load(path) as dataset:
                    geom = box(*dataset["bbox"])
            else:
                with rasterio.open(path) as source:
                    bounds = source.bounds
                    if source.crs and source.crs.to_epsg() != 2180:
                        bounds = transform_bounds(source.crs, "EPSG:2180", *bounds)
                    if not source.crs:
                        if not (100000 < bounds.left < 900000 and 100000 < bounds.bottom < 900000):
                            raise ValueError("CRS/układ nieustalony")
                    geom = box(*bounds)
            if geom.intersection(area).area > 0 or geom.intersection(gap).length > 0:
                rasters.setdefault(product, []).append((path.parent.name, geom))
        except (rasterio.RasterioIOError, ValueError) as error:
            failures.append([path.name, str(error)])
    result = {}
    for product in sorted(candidates):
        found = rasters.get(product, [])
        merged = unary_union([g for _, g in found])
        result[product] = {
            "files_checked": candidates[product],
            "datasets": sorted({name for name, _ in found}),
            "axis_m": round(merged.intersection(scope).length, 1),
            "gap_axis_m": round(merged.intersection(gap).length, 1),
            "tile_area_pct": round(100 * merged.intersection(area).area / area.area, 2),
            "tiles": {str(k): round(100 * merged.intersection(v).area / v.area, 2) for k, v in cells.items()
                      if merged.intersection(v).area > 0},
        }
    archives = {}
    for directory in sorted(GUGIK.glob("lod2-*")):
        for archive in directory.glob("*.zip"):
            with ZipFile(archive) as zipped:
                entries = [name for name in zipped.namelist() if name.endswith(".gml")]
                matches = []
                envelopes = 0
                for name in entries:
                    with zipped.open(name) as member:
                        header = member.read(6000)
                    lo = re.search(rb"<gml:lowerCorner>([^<]+)", header)
                    hi = re.search(rb"<gml:upperCorner>([^<]+)", header)
                    if not (lo and hi):
                        continue
                    envelope = box(*map(float, lo[1].split()[:2]), *map(float, hi[1].split()[:2]))
                    envelopes += 1
                    if envelope.intersection(area).area > 0:
                        matches.append(name)
                archives[archive.name] = {
                    "files": len(entries), "envelopes": envelopes,
                    "intersecting_tile_envelopes": matches,
                }
    bdot = {}
    for path in sorted(GUGIK.glob("bdot*/gpkg/*__OT_SKJZ_L.gpkg")):
        with sqlite3.connect(path.resolve().as_uri() + "?mode=ro", uri=True) as db:
            cols = db.execute("SELECT min_x,min_y,max_x,max_y,srs_id FROM gpkg_contents").fetchone()
        bdot[path.parent.parent.name] = list(cols)
    return result, failures, archives, bdot


def connector_paths(ways, nodes, near, ends):
    classes = {"trunk", "trunk_link", "primary", "primary_link", "secondary",
               "secondary_link", "tertiary", "tertiary_link", "unclassified",
               "motorway_link", "residential"}
    graph = nx.DiGraph()
    for ident, line, tags in ways:
        if tags.get("highway") not in classes or any(tags.get(key) in {"no", "private"} for key in
                                                    ("access", "motor_vehicle", "hgv")):
            continue
        coords = list(line.coords)
        one = tags.get("oneway", "yes" if tags.get("junction") == "roundabout" else "no")
        for a, b in zip(coords, coords[1:]):
            length = math.dist(a, b)
            weight = length * {"residential": 1.8, "unclassified": 1.5}.get(tags["highway"], 1)
            if one != "-1":
                graph.add_edge(a, b, weight=weight, ident=ident)
            if one not in {"yes", "1"}:
                graph.add_edge(b, a, weight=weight, ident=ident)
    towns = {t["name"]: p for _, p, t in nodes if t.get("place") == "town"
             and t.get("name") in {"Zambrów", "Wysokie Mazowieckie"}}
    destinations = {
        "Zambrów": [(i, p, t) for i, p, t in ends],
        "Wysokie Mazowieckie": [(i, p, t) for i, p, t in near if t.get("name") in {"Kobylin", "Sikory", "Mężenin"}],
    }
    evidence = defaultdict(list)
    paths = {}
    for town, starts in destinations.items():
        target = min(graph, key=lambda node: towns[town].distance(Point(node)))
        for ident, start, tags in starts:
            try:
                path = nx.shortest_path(graph, start.coords[0], target, weight="weight")
            except (nx.NetworkXNoPath, nx.NodeNotFound):
                continue
            line = LineString(path)
            ids = list(dict.fromkeys(graph[a][b]["ident"] for a, b in zip(path, path[1:])))
            refs = list(dict.fromkeys(by_id[i][1]["ref"] for i in ids if by_id[i][1].get("ref")))
            limits = []
            for i in ids:
                tags_on_way = by_id[i][1]
                restrictions = {k: tags_on_way[k] for k in ("maxweight", "maxheight", "hgv", "hgv:conditional")
                                if k in tags_on_way}
                if restrictions:
                    limits.append([i, restrictions])
            westbound = start.distance(route) < 0.01
            evidence[town].append([tags["name"], ident, westbound, round(line.length, 1), refs, ids, limits])
            if westbound and (town not in paths or line.length < paths[town].length):
                paths[town] = line
    return paths, dict(evidence)


data = json.loads((OUT / "osm-cache.json").read_text(encoding="utf-8"))
ways = [(ident, LineString(coords), tags) for ident, coords, tags in data["ways"]]
by_id = {ident: (line, tags) for ident, line, tags in ways}
nodes = [(ident, Point(coords), tags) for ident, coords, tags in data["nodes"]]
main = [(ident, line, tags) for ident, line, tags in ways
        if tags.get("highway") == "motorway" and tags.get("ref") == "S8"]
seed = box(*bbox(SEED))
ends = [(ident, point, tags) for ident, point, tags in nodes if tags.get("name") == END
        and tags.get("highway") == "motorway_junction"]
assert len(ends) == 2
sections = []
seams = []
gap_lines = []
for direction, bucket in (("zachód", [w for w in main if w[1].coords[0][0] > w[1].coords[-1][0]]),
                          ("wschód", [w for w in main if w[1].coords[0][0] < w[1].coords[-1][0]])):
    merged = linemerge([line for _, line, _ in bucket])
    lines = list(merged.geoms) if hasattr(merged, "geoms") else [merged]
    base = min(lines, key=lambda line: line.distance(seed) + min(line.distance(p) for _, p, _ in ends))
    start = min(points(base.intersection(seed.boundary)), key=lambda p: p.x)
    end_id, end, _ = min(ends, key=lambda row: base.distance(row[1]))
    assert base.distance(end) < 0.01 and start.distance(end) > 10000
    line = substring(base, base.project(start), base.project(end))
    relevant = [(i, g, t) for i, g, t in bucket if line.buffer(0.001).intersects(g)]
    # Clip with linear referencing on the original merged axis. GEOS strict line
    # intersections can drop the cut end under round-off, so use a 1 mm buffer.
    sections.append((direction, line, tagged_stats(relevant, line.buffer(0.001)), end_id))
    seams.append([direction, xy(start), [[i, t] for i, g, t in relevant if g.distance(start) < 0.01]])
    # The local extraction and merged carriageway also cover the southern s8-05 seam.
    southern_edge = LineString([(758539, 595199), (760587, 595199)])
    gap_start = min(points(base.intersection(southern_edge)), key=lambda p: p.distance(start))
    gap_lines.append(substring(base, base.project(gap_start), base.project(start)))
route = sections[0][1]
axes = unary_union([row[1] for row in sections])
regions = {f"s8-{n:02}": box(*bbox(f"s8-{n:02}")) for n in range(1, 13)}
cfg = yaml.safe_load((ROOT / "s8-05/region.yaml").read_text(encoding="utf-8"))["bbox"]
size = cfg["width_m"]
x0, y0 = bbox(SEED)[:2]
cells = tile_cells(axes, size, x0, y0)
area = unary_union(list(cells.values()))
band = axes.buffer(500)
near = []
near_names = []
for ident, point, tags in nodes:
    if point.distance(axes) > 1500:
        continue
    if tags.get("highway") == "motorway_junction" and point.distance(axes) < 30:
        near.append((ident, point, tags))
    elif tags.get("place") in {"village", "hamlet", "town"} and tags.get("name"):
        near_names.append([station(point), round(point.distance(axes)), ident, tags["name"], tags["place"]])
    elif tags.get("railway") in {"level_crossing", "crossing"} and point.distance(axes) <= 500:
        near.append((ident, point, tags))
mops, features, crossing, rail, ancillary = [], [], [], [], []
rail_hits = []
for ident, line, tags in ways:
    if not line.intersects(band):
        continue
    highway = tags.get("highway", "")
    if highway in {"rest_area", "services"} or "MOP" in tags.get("name", ""):
        shape = Polygon(line.coords) if line.is_ring else line
        mops.append((ident, shape.centroid, tags, shape))
    if highway.endswith("_link") and line.distance(axes) < 100:
        ancillary.append((ident, line, tags))
    if tags.get("railway") == "rail":
        rail.append((ident, line, tags))
    if tags.get("bridge") or tags.get("tunnel") or tags.get("junction") in {"roundabout", "circular"}:
        features.append([station(line.centroid), round(line.distance(axes)), ident, tags])
    if highway or tags.get("railway") or tags.get("waterway"):
        if tags.get("ref") == "S8":
            continue
        hits = points(line.intersection(axes))
        if hits:
            crossing.append([station(hits[0]), ident, len(hits), tags])
            if tags.get("railway") == "rail":
                rail_hits.extend(hits)

boundaries = {i: LineString(coords) for i, coords, _ in
              json.loads((OUT / "county-cache.json").read_text(encoding="utf-8"))}
county = []
county_tile_pct = {}
gap = unary_union(gap_lines)
for ident, (tags, members) in data["counties"].items():
    if tags.get("teryt:terc") not in {"2002", "2013", "2014"}:
        continue
    polygon = unary_union(list(polygonize([boundaries[m] for m in members])))
    county_tile_pct[tags["teryt:terc"]] = round(100 * polygon.intersection(area).area / area.area, 2)
    county.append([tags["name"], tags["teryt:terc"], round(route.intersection(polygon).length, 1),
                   round(gap_lines[0].intersection(polygon).length, 1),
                   sorted(station(p) for p in points(polygon.boundary.intersection(route)))])
assert abs(sum(row[2] for row in county) - route.length) < 1
rasters, failures, archives, bdot = data_inventory(area, route, cells, gap_lines[0])
buildings = sum(1 for _, line, tags in ways if tags.get("building") and line.centroid.intersects(band))
building_tiles = {str(k): sum(1 for _, line, tags in ways if tags.get("building")
                              and line.centroid.within(cell)) for k, cell in cells.items()}
entrances = []
for ident, point, tags in near:
    adjacent = [[i, t] for i, line, t in ancillary if line.distance(point) < 0.01]
    entrances.append([station(point), ident, xy(point), tags, adjacent])
seam_extra = []
for tile in ["s8-05", "s8-06", "s8-11", "s8-12"]:
    for ident, line, tags in main:
        for p in points(line.intersection(regions[tile].boundary)):
            seam_extra.append([tile, ident, xy(p), tags])
junction_roads = []
for ident, point, tags in near:
    if tags.get("highway") != "motorway_junction":
        continue
    close = [(i, t["ref"], t.get("highway"), round(g.distance(point))) for i, g, t in ways
             if t.get("ref") and t.get("ref") != "S8" and t.get("highway") and g.distance(point) < 800]
    junction_roads.append([tags["name"], ident, sorted(close, key=lambda row: row[-1])[:15]])
paths, connectors = connector_paths(ways, nodes, near, ends)
with QUEUE.open(newline="", encoding="utf-8-sig") as handle:
    timing = [[row["tile"], int(row["build_s"]), int(row["total_s"]), row["source_wave"]]
              for row in csv.DictReader(handle) if re.fullmatch(r"s8-0[1-5]", row["tile"])]
build_s = [row[1] for row in timing]
total_s = [row[2] for row in timing]
timing_range = {
    "samples": sorted(timing), "build_s_min_med_max": [min(build_s), statistics.median(build_s), max(build_s)],
    "total_s_min_med_max": [min(total_s), statistics.median(total_s), max(total_s)],
}
ancillary_geometry = unary_union([axes, *(shape for _, _, _, shape in mops),
                                  *(line.intersection(band) for _, line, _ in ancillary)])
coverage_bounds = Transformer.from_crs(2180, 4326, always_xy=True).transform_bounds(*area.bounds)


def mop_side(point):
    d = route.project(point)
    before, after = route.interpolate(d - 1), route.interpolate(d + 1)
    cross = (after.x - before.x) * (point.y - before.y) - (after.y - before.y) * (point.x - before.x)
    return "zachód" if cross < 0 else "wschód"


report = dict(
    seams=seams, seams_context=seam_extra, length_m={d: round(g.length, 1) for d, g, _, _ in sections},
    highway_tags={d: t for d, _, t, _ in sections}, cells=[[i, j, list(g.bounds)] for (i, j), g in cells.items()],
    band_cells=len(tile_cells(band, size, x0, y0)),
    axes_mops_links_cells=len(tile_cells(ancillary_geometry, size, x0, y0)),
    tile_bounds_epsg2180=area.bounds,
    tile_bounds_wgs84=[round(value, 5) for value in coverage_bounds],
    county_tile_area_pct=county_tile_pct,
    gap_m=[round(line.length, 1) for line in gap_lines], queue=timing_range,
    connectors=connectors,
    connector_extra_cells={town: len(tile_cells(line, size, x0, y0).keys() - cells.keys()) for town, line in paths.items()},
    nodes=sorted(entrances), places=sorted(near_names),
    mops=sorted([station(p), i, xy(p), t, mop_side(p), g.geom_type, round(g.area)]
                for i, p, t, g in mops),
    features=sorted(features), crossings=sorted(crossing), rail_ways=[i for i, _, _ in rail],
    buildings_500m=buildings, buildings_by_tile=building_tiles, county=county,
    raster=rasters, raster_failures=failures, lod2=archives, bdot=bdot, junction_roads=junction_roads,
)
(OUT / "POMIARY.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

fig, ax = plt.subplots(figsize=(12, 7.1), layout="constrained")
fig.patch.set_facecolor("#f8f8f4")
ax.set_facecolor("#f8f8f4")
town_points = [(p, t["name"]) for _, p, t in nodes if t.get("place") == "town"
               and t.get("name") in {"Zambrów", "Wysokie Mazowieckie"}]
south = min([route.bounds[1], *(p.y for p, _ in town_points)]) - 1650
west = min([route.bounds[0], *(p.x for p, _ in town_points)]) - 1800
map_extent = box(west, south, seed.bounds[2] + 3800, seed.bounds[3] + 2000)
minor = [list(line.coords) for _, line, tags in ways if tags.get("highway") in
         {"primary", "secondary", "tertiary", "unclassified", "trunk"} and line.intersects(map_extent)]
links = [list(line.coords) for _, line, tags in ways if tags.get("highway") in
         {"motorway_link", "trunk_link", "primary_link"} and line.intersects(map_extent)]
other_s8 = [list(line.coords) for _, line, _ in main if line.intersects(map_extent)]
water = [list(line.coords) for _, line, tags in ways if tags.get("waterway") in {"river", "stream"}
         and line.intersects(map_extent)]
rail_map = [list(line.coords) for _, line, tags in ways if tags.get("railway") == "rail"
            and line.intersects(map_extent)]
for lines, color, width in [(minor, "#b7b4a6", .6), (water, "#93bccb", .7), (rail_map, "#9a8999", .9),
                            (other_s8, "#8c958f", 1.4), (links, "#476861", .75)]:
    ax.add_collection(LineCollection(lines, colors=color, linewidths=width))
for geometry in cells.values():
    ax.plot(*geometry.exterior.xy, color="#bbb6a7", linewidth=.55, zorder=2)
for tile in ("s8-10", "s8-11", SEED):
    geom = regions[tile]
    ax.fill(*geom.exterior.xy, color="#beccb9", alpha=.40, zorder=1)
    ax.text(geom.centroid.x, geom.bounds[3] - 320, tile, ha="center", color="#546550", fontsize=8)
for _, line, _, _ in sections:
    ax.plot(*line.xy, color="#086358", linewidth=2.7, zorder=4)
ax.scatter(*route.coords[0], s=32, facecolors="#f8f8f4", edgecolors="#086358", linewidths=1.4, zorder=7)
ax.annotate("szew s8-12", route.coords[0], xytext=(-3, -22), textcoords="offset points",
            fontsize=8, color="#086358", ha="center", zorder=7)
for line in paths.values():
    ax.plot(*line.xy, color="#967230", linewidth=1.25, linestyle="--", zorder=3)
for name, off in {"Kobylin": (1, 14), "Sikory": (0, 14), "Mężenin": (4, 13), "Kołaki": (0, -23),
                  "Zambrów Wschód": (4, 14), "Jeżewo": (2, -23)}.items():
    group = [p for _, p, t in nodes if t.get("highway") == "motorway_junction" and t.get("name") == name]
    center = Point(sum(p.x for p in group) / len(group), sum(p.y for p in group) / len(group))
    ax.scatter(center.x, center.y, s=27, c="#193730", edgecolors="white", linewidths=.85, zorder=6)
    ax.annotate(name, xy(center), xytext=off, textcoords="offset points", fontsize=9, weight="bold", ha="center", zorder=7)
for names, label, offset in [(("Cibory",), "MOP Cibory\nPółnoc i Południe", (12, -34)),
                             (("Kossaki",), "MOP Kossaki", (0, 13)),
                             (("Kołaki",), "MOP Kołaki", (-10, 13))]:
    cluster = [p for _, p, t, _ in mops if any(n in t.get("name", "") for n in names)]
    if cluster:
        p = cluster[0]
        ax.scatter([q.x for q in cluster], [q.y for q in cluster], marker="s", s=20, color="#9d4b27", zorder=6)
        ax.annotate(label, xy(p), xytext=offset, textcoords="offset points", fontsize=8, color="#793817", ha="center")
for p, name in town_points:
    ax.scatter(p.x, p.y, s=18, color="#5c5044", zorder=6)
    ax.annotate(name, xy(p), xytext=(0, -15), textcoords="offset points", fontsize=9, ha="center")
for p in rail_hits:
    ax.scatter(p.x, p.y, marker="x", color="#795076", s=35, zorder=7)
minx, miny, maxx, maxy = map_extent.bounds
sx, sy = minx + 1600, maxy - 1800
ax.plot([sx, sx + 5000], [sy, sy], color="#3d514a", lw=2.1)
ax.text(sx + 2500, sy + 320, "5 km", ha="center", color="#3d514a", fontsize=9)
ax.annotate("N", xy=(minx + 9500, maxy - 650), xytext=(minx + 9500, maxy - 2250), ha="center",
            arrowprops=dict(arrowstyle="->", color="#3d514a"), fontsize=10)
ax.legend(handles=[Patch(facecolor="#086358", label="Pomiar S8"), Patch(facecolor="#beccb9", label="Plan ADR 0288"),
                   Patch(facecolor="#f8f8f4", edgecolor="#bbb6a7", label="Kafle przecięte przez S8"),
                   Patch(facecolor="#967230", label="Wariant dojazdu do miasta"),
                   Patch(facecolor="#9a8999", label="Kolej")], loc="lower right", frameon=False, fontsize=8)
ax.set(xlim=(minx, maxx), ylim=(miny, maxy), aspect="equal")
ax.set_title("S8 od Jeżewa do węzła Zambrów Wschód", loc="left", fontsize=18, weight="bold", pad=13)
ax.set_xlabel("© OpenStreetMap contributors · lokalny zrzut 08.11.2026 · EPSG:2180", loc="left", fontsize=8)
ax.set_xticks([])
ax.set_yticks([])
for spine in ax.spines.values():
    spine.set_visible(False)
fig.savefig(OUT / "mapa-s8-zachod.png", dpi=175, facecolor=fig.get_facecolor())
fig.savefig(OUT / "mapa-podglad.png", dpi=80, facecolor=fig.get_facecolor())
print(json.dumps({key: report[key] for key in ("length_m", "seams", "highway_tags", "raster", "county")},
                 indent=2, ensure_ascii=False))
