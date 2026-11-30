"""Measure the corridor and draw a map from the local OSM cache."""
import csv
import json
import math
import re
import sqlite3
from collections import Counter
from pathlib import Path
from zipfile import ZipFile

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import rasterio
import yaml
from matplotlib.collections import LineCollection
from matplotlib.patches import Patch
from rasterio.warp import transform_bounds
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import linemerge, polygonize, substring, unary_union

OUT = Path(__file__).resolve().parent
ROOT = Path("Data/Regions")
GUGIK = Path("Data/raw/gugik")
PLAN = Path("tools/worldgen/regions.py").read_text(encoding="utf-8")
SEED = "s8-12"
END = "Zambrów Wschód"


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


def data_inventory(area, scope, cells):
    rasters = {}
    failures = []
    candidates = Counter()
    for path in GUGIK.rglob("*"):
        if path.suffix.lower() not in {".tif", ".asc"}:
            continue
        product = re.search(r"gugik-(nmpt|nmt|orto)-", str(path))
        if not product:
            continue
        product = product[1]
        candidates[product] += 1
        try:
            with rasterio.open(path) as source:
                bounds = source.bounds
                if source.crs and source.crs.to_epsg() != 2180:
                    bounds = transform_bounds(source.crs, "EPSG:2180", *bounds)
                if not source.crs:
                    if not (100000 < bounds.left < 900000 and 100000 < bounds.bottom < 900000):
                        raise ValueError("CRS/układ nieustalony")
                geom = box(*bounds)
                if geom.intersection(area).area > 0 or geom.intersection(scope).length > 0:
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
            "tile_area_pct": round(100 * merged.intersection(area).area / area.area, 2),
            "tiles": {str(k): round(100 * merged.intersection(v).area / v.area, 2) for k, v in cells.items()
                      if merged.intersection(v).area > 0},
        }
    archives = {}
    for directory in sorted(GUGIK.glob("lod2-*")):
        for archive in directory.glob("*.zip"):
            with ZipFile(archive) as zipped:
                entries = zipped.namelist()
                archives[archive.name] = [len(entries), entries[:2]]
    bdot = {}
    for path in sorted(GUGIK.glob("bdot*/gpkg/*__OT_SKJZ_L.gpkg")):
        with sqlite3.connect(path.resolve().as_uri() + "?mode=ro", uri=True) as db:
            cols = db.execute("SELECT min_x,min_y,max_x,max_y,srs_id FROM gpkg_contents").fetchone()
        bdot[path.parent.parent.name] = list(cols)
    return result, failures, archives, bdot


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

county = []
for ident, (tags, members) in data["counties"].items():
    parts = [by_id[m][0] for m in members if m in by_id]
    for polygon in polygonize(parts):
        inside = route.intersection(polygon)
        if inside.length > 0:
            county.append([tags.get("name"), tags.get("teryt:terc"), len(parts), len(members),
                           round(inside.length, 1)])
rasters, failures, archives, bdot = data_inventory(area, route, cells)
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
county_cross = []
for ident, line, tags in ways:
    if tags.get("boundary") == "administrative" and tags.get("admin_level") in {"4", "6"}:
        for point in points(line.intersection(route)):
            county_cross.append([station(point), ident, xy(point), tags])

report = dict(
    seams=seams, seams_context=seam_extra, length_m={d: round(g.length, 1) for d, g, _, _ in sections},
    highway_tags={d: t for d, _, t, _ in sections}, cells=[[i, j, list(g.bounds)] for (i, j), g in cells.items()],
    band_cells=len(tile_cells(band.boundary.union(axes), size, x0, y0)),
    nodes=sorted(entrances), places=sorted(near_names), mops=sorted([station(p), i, xy(p), t] for i, p, t, _ in mops),
    features=sorted(features), crossings=sorted(crossing), rail_ways=[i for i, _, _ in rail],
    buildings_500m=buildings, buildings_by_tile=building_tiles, county=county, county_cross=county_cross,
    raster=rasters, raster_failures=failures, lod2=archives, bdot=bdot, junction_roads=junction_roads,
)
(OUT / "POMIARY.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

fig, ax = plt.subplots(figsize=(12, 7.1), layout="constrained")
fig.patch.set_facecolor("#f8f8f4")
ax.set_facecolor("#f8f8f4")
map_extent = box(route.bounds[0] - 5500, route.bounds[1] - 5400, seed.bounds[2] + 2100, seed.bounds[3] + 2300)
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
for name, off in {"Kobylin": (1, 14), "Sikory": (0, 14), "Mężenin": (4, 13), "Kołaki": (0, -23),
                  "Zambrów Wschód": (4, 14), "Jeżewo": (2, -23)}.items():
    group = [p for _, p, t in nodes if t.get("highway") == "motorway_junction" and t.get("name") == name]
    center = Point(sum(p.x for p in group) / len(group), sum(p.y for p in group) / len(group))
    ax.scatter(center.x, center.y, s=27, c="#193730", edgecolors="white", linewidths=.85, zorder=6)
    ax.annotate(name, xy(center), xytext=off, textcoords="offset points", fontsize=9, weight="bold", ha="center", zorder=7)
for names, label, offset in [(("Cibory",), "MOP Cibory\nPółnoc i Południe", (12, -34)),
                             (("Kossaki",), "MOP Kossaki", (0, 13)),
                             (("Kołaki",), "MOP Kołaki", (0, 13))]:
    cluster = [p for _, p, t, _ in mops if any(n in t["name"] for n in names)]
    if cluster:
        p = cluster[0]
        ax.scatter([q.x for q in cluster], [q.y for q in cluster], marker="s", s=20, color="#9d4b27", zorder=6)
        ax.annotate(label, xy(p), xytext=offset, textcoords="offset points", fontsize=8, color="#793817", ha="center")
for _, p, tags in nodes:
    if tags.get("place") == "town" and tags.get("name") in {"Zambrów", "Wysokie Mazowieckie"}:
        ax.scatter(p.x, p.y, s=18, color="#5c5044", zorder=6)
        ax.annotate(tags["name"], xy(p), xytext=(0, -15), textcoords="offset points", fontsize=9, ha="center")
for p in rail_hits:
    ax.scatter(p.x, p.y, marker="x", color="#795076", s=35, zorder=7)
minx, miny, maxx, maxy = map_extent.bounds
sx, sy = minx + 1600, maxy - 1800
ax.plot([sx, sx + 5000], [sy, sy], color="#3d514a", lw=2.1)
ax.text(sx + 2500, sy + 320, "5 km", ha="center", color="#3d514a", fontsize=9)
ax.annotate("N", xy=(maxx - 1300, maxy - 650), xytext=(maxx - 1300, maxy - 2250), ha="center",
            arrowprops=dict(arrowstyle="->", color="#3d514a"), fontsize=10)
ax.legend(handles=[Patch(facecolor="#086358", label="Pomiar S8"), Patch(facecolor="#beccb9", label="Plan ADR 0288"),
                   Patch(facecolor="#f8f8f4", edgecolor="#bbb6a7", label="Kafle przecięte przez S8"),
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
