"""Pomiar osi DK8, inwentaryzacja OSM i mapa planowanych komórek."""

import csv
import json
import math
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.lines import Line2D
from matplotlib.patches import Rectangle
import networkx as nx
from shapely.geometry import LineString, Point, box

import yaml

from pomiar import Extract, OUT, PBF, REGIONS, read_route
from pokrycie import coverage

QUEUE = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-18-s25\queue-full.csv")
WIDTH = 2048


def details(data, graph, path, route):
    offsets = [0.0]
    segments = []
    county_crossings = []
    for a, b in zip(path, path[1:]):
        edge = graph[a][b]
        start, end = offsets[-1], offsets[-1] + edge["length"]
        offsets.append(end)
        wid = edge["wid"]
        if segments and segments[-1]["way"] == wid:
            segments[-1]["to_m"] = end
        else:
            segments.append({"way": wid, "from_m": start, "to_m": end, "tags": data.ways[wid][2]})
    along = dict(zip(path, offsets))
    used = {s["way"] for s in segments}
    points, crossings, roads, surroundings = [], [], [], []
    for nid, (xy, tags) in data.points.items():
        point = Point(xy)
        distance = route.distance(point)
        if tags.get("place") and tags.get("name") and distance <= 1350:
            points.append({"id": nid, "m": route.project(point), "distance_m": distance, "xy": xy, "tags": tags})
        elif (distance <= 100 and any(k in tags for k in ("historic", "tourism", "amenity", "barrier", "waterway"))) or (
                nid in along and any(k in tags for k in ("highway", "railway"))):
            surroundings.append({"id": nid, "m": route.project(point), "distance_m": distance, "tags": tags})
    for wid, (ids, line, tags) in data.ways.items():
        if wid in used:
            continue
        common = [n for n in ids if n in along]
        if tags.get("highway") and common:
            roads.append({"way": wid, "stations_m": sorted(along[n] for n in set(common)), "tags": tags})
        if any(k in tags for k in ("railway", "waterway", "bridge", "tunnel", "boundary")) and route.intersects(line):
            hit = route.intersection(line)
            crossings.append({"way": wid, "m": route.project(hit.representative_point()), "shared_nodes": common, "tags": tags})
    for rid, (tags, members) in data.counties.items():
        for wid in members.intersection(data.ways):
            hit = route.intersection(data.ways[wid][1])
            if not hit.is_empty:
                county_crossings.append({"relation": rid, "way": wid, "m": route.project(hit.representative_point()), "tags": tags})
    building_100m = [0] * math.ceil(route.length / 1000)
    envelope = route.buffer(100)
    for _, line, tags in data.ways.values():
        if "building" in tags and envelope.intersects(line):
            p = line.representative_point()
            idx = min(int(route.project(p) / 1000), len(building_100m) - 1)
            building_100m[idx] += 1
    return {
        "length_m": route.length,
        "segments": segments,
        "places": sorted(points, key=lambda d: d["m"]),
        "crossings": sorted(crossings, key=lambda d: d["m"]),
        "counties": sorted(county_crossings, key=lambda d: d["m"]),
        "side_roads": sorted(roads, key=lambda d: d["stations_m"][0]),
        "nearby_points": sorted(surroundings, key=lambda d: d["m"]),
        "buildings_100m_per_km": building_100m,
    }


def grid(route, bounds):
    xmin, ymin = bounds["xmin"], bounds["ymin"]
    left, bottom, right, top = route.bounds
    cell_shapes, cell_stats = {}, []
    for i in range(math.floor((left - xmin) / WIDTH), math.floor((right - xmin) / WIDTH) + 1):
        for j in range(math.floor((bottom - ymin) / WIDTH), math.floor((top - ymin) / WIDTH) + 1):
            x, y = xmin + i * WIDTH, ymin + j * WIDTH
            cell = box(x, y, x + WIDTH, y + WIDTH)
            clipped = route.intersection(cell)
            if clipped.length < 0.001:
                continue
            cell_shapes[(i, j)] = cell
            components = list(clipped.geoms) if hasattr(clipped, "geoms") else [clipped]
            for line in components:
                if line.length < 0.001:
                    continue
                stations = [route.project(Point(line.coords[k])) for k in (0, -1)]
                cell_stats.append({"ij": [i, j], "from_m": min(stations), "to_m": max(stations), "bbox": cell.bounds})
    return cell_shapes, sorted(cell_stats, key=lambda d: d["from_m"])


def existing_regions(cells):
    rows = []
    for source in sorted(REGIONS.glob("*/region.yaml")):
        data = yaml.safe_load(source.read_text(encoding="utf-8"))
        b = data.get("bbox", {})
        if not {"xmin", "ymin", "xmax", "ymax"} <= b.keys():
            continue
        footprint = box(b["xmin"], b["ymin"], b["xmax"], b["ymax"])
        near = [(key, footprint.intersection(cell)) for key, cell in cells.items() if footprint.intersects(cell)]
        if near:
            rows.append({"region": source.parent.name, "contacts": [
                {"ij": key, "area_m2": contact.area, "boundary_m": contact.length}
                for key, contact in near if contact.length > 0
            ]})
    return rows


def draw(route, cells, result, data):
    fig, ax = plt.subplots(figsize=(8, 9.6))
    fig.subplots_adjust(left=.07, right=.71, top=.91, bottom=.095)
    fig.patch.set_facecolor("#faf9f6")
    ax.set_facecolor("#faf9f6")
    envelope = route.buffer(2100)
    for _, line, tags in data.ways.values():
        major = tags.get("highway") in {"primary", "secondary", "trunk", "motorway"}
        water = tags.get("waterway") == "river"
        if (major or water) and envelope.intersects(line):
            clipped = envelope.intersection(line)
            for part in clipped.geoms if hasattr(clipped, "geoms") else [clipped]:
                if part.geom_type == "LineString":
                    ax.plot(*part.xy, color="#8cbacb" if water else "#c6c3bc", lw=0.8, zorder=2)
    for b, color in [(cell.bounds, "#d9e6dd") for cell in cells.values()] + [(result["anchor_bbox"], "#eccb90")]:
        x, y, x1, y1 = b
        ax.add_patch(Rectangle((x, y), x1-x, y1-y, facecolor=color, edgecolor="#9aab9e", lw=0.6, alpha=.68))
    ax.plot(*route.xy, color="#ac442d", lw=2.4, solid_capstyle="round", zorder=4)
    for m in [*range(0, int(route.length), 10000), route.length]:
        if m > route.length:
            continue
        p = route.interpolate(m)
        ax.scatter(p.x, p.y, facecolor="#faf9f6", edgecolor="#ac442d", s=20, zorder=5)
        ax.annotate(f"{m/1000:.0f} km" if m not in (0, route.length) else ("0 km" if m == 0 else f"{m/1000:.1f} km".replace(".", ",")),
                    (p.x, p.y), xytext=(8, -7), textcoords="offset points", fontsize=8, color="#843824")
    labels = {"Korycin", "Suchowola", "Sztabin", "Augustów", "Przewalanka", "Katrynka", "Kamień", "Chodorówka Nowa", "Krasnybór", "Białobrzegi", "Podcisówek", "Kopiec", "Horodnianka", "Gabowe Grądy"}
    for p in result["places"]:
        if p["tags"]["name"] in labels:
            x, y = p["xy"]
            ax.annotate(p["tags"]["name"], (x, y), xytext=(-7, 4), textcoords="offset points", ha="right", fontsize=8, zorder=6)
    x0, y0, x1, y1 = route.bounds
    ax.set(xlim=(x0-6500, x1+5500), ylim=(y0-3200, y1+3200), aspect="equal")
    ax.annotate("", xy=(.91,.91), xytext=(.91,.85), xycoords="axes fraction",
                arrowprops={"arrowstyle":"->","color":"#333b36"})
    ax.text(.91, .925, "N", ha="center", transform=ax.transAxes, fontsize=10)
    ax.annotate("Augustów · węzeł Borki", route.coords[-1], xytext=(-7, 12),
                textcoords="offset points", ha="right", fontsize=9, color="#292d29")
    scale_x, scale_y = x0-4100, y0-1650
    ax.plot([scale_x, scale_x+5000], [scale_y]*2, color="#333b36", lw=2)
    ax.text(scale_x+2500, scale_y+480, "5 km", ha="center", fontsize=8)
    ax.set_axis_off()
    fig.text(.06,.954,"DK8 od Wasilkowa do Augustowa", fontsize=21, weight="bold")
    fig.legend(handles=[Line2D([0], [0], color="#ac442d", lw=2, label="Badany odcinek DK8"),
                       Rectangle((0,0),1,1,facecolor="#d9e6dd",edgecolor="#9aab9e",label="Proponowane komórki"),
                       Rectangle((0,0),1,1,facecolor="#eccb90",edgecolor="#9aab9e",label="dk8-korycin-01")],
              loc="center left", bbox_to_anchor=(.69,.72), frameon=False, fontsize=8)
    fig.text(.06,.041,"© OpenStreetMap contributors · lokalny PBF 2026-11-08 · EPSG:2180", fontsize=8, color="#505751")
    fig.savefig(OUT / "mapa-dk8.png", dpi=100)
    plt.close(fig)


def run(data, graph, bounds, end):
    path = nx.shortest_path(graph, "seam", end, weight="length")
    route = LineString([graph.nodes[n]["xy"] for n in path])
    cells, stats = grid(route, bounds)
    result = details(data, graph, path, route)
    result.update(
        start_2180=route.coords[0],
        finish_2180=route.coords[-1],
        finish_node=end,
        seam_angle_deg=math.degrees(math.atan2(abs(route.coords[1][1]-route.coords[0][1]), abs(route.coords[1][0]-route.coords[0][0]))),
        tile_parts=stats,
        existing_contacts=existing_regions(cells),
        raster_coverage=coverage(route, cells),
        anchor_bbox=[bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")],
    )
    with QUEUE.open(encoding="utf-8-sig", newline="") as handle:
        result["queue"] = list(csv.DictReader(handle))
    (OUT / "pomiar.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    draw(route, cells, result, data)



def finish(data, graph):
    """Pierwszy wspólny węzeł DK8 i DK16 w rejonie Augustowa."""
    city = next(Point(xy) for xy, tags in data.points.values()
                if tags.get("name") == "Augustów" and tags.get("place") == "town")
    distances = nx.single_source_dijkstra_path_length(graph, "seam", weight="length")
    candidates = []
    for ids, _, tags in data.ways.values():
        if "16" not in tags.get("ref", "").split(";") or not tags.get("highway"):
            continue
        candidates.extend(n for n in ids if n in distances and Point(graph.nodes[n]["xy"]).distance(city) <= 6000)
    if candidates:
        return min(candidates, key=distances.__getitem__)
    raise RuntimeError("Brak osiągalnego węzła DK8/DK16 w promieniu 6 km od Augustowa.")


if __name__ == "__main__":
    import time

    started = time.monotonic()
    data = Extract()
    data.apply_file(str(PBF), locations=True, idx="flex_mem")
    print(f"OSM: {len(data.ways)} linii, {len(data.points)} punktów, {time.monotonic()-started:.1f} s", flush=True)
    graph, bounds = read_route(data)
    end = finish(data, graph)
    print("Start", graph.nodes["seam"], "meta", end, graph.nodes[end], flush=True)
    run(data, graph, bounds, end)
    print("Zapisano pomiar i mapę.", flush=True)
