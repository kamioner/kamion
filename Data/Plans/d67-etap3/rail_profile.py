"""Read-only B-207 survey. Run from repo root with wgpy.cmd, output to artifacts."""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import subprocess
import sys

import matplotlib
import networkx as nx
import osmium
from pyproj import Transformer
from shapely.geometry import LineString, Point, box
from shapely.ops import substring
import yaml

matplotlib.use("Agg")
import matplotlib.pyplot as plt

sys.path.insert(0, "tools/worldgen")
from regions import REGIONS
from streetscape import rail

PLAN = Path("Data/Plans/d67-etap3")
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
PBF_SHA = "0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d"
PREFIX = "dk65-grajewo-"
B153 = "c1969ae90:Data/Regions/dk65-grajewo-09/overrides.yaml"


def parts(geometry):
    if geometry.is_empty:
        return ()
    return getattr(geometry, "geoms", (geometry,))


def azimuth(start, end):
    return math.degrees(math.atan2(end.x - start.x, end.y - start.y)) % 360


def read_network(window):
    transform = Transformer.from_crs(4326, 2180, always_xy=True)
    ways = {}
    graph = nx.Graph()
    objects = osmium.FileProcessor(str(PBF)).with_locations()
    for way in objects.with_filter(osmium.filter.KeyFilter("railway")):
        if not way.is_way() or not rail.classify_way(dict(way.tags))[0]:
            continue
        if not all(node.location.valid() for node in way.nodes):
            continue
        nodes = [node.ref for node in way.nodes]
        coords = [transform.transform(node.lon, node.lat) for node in way.nodes]
        line = LineString(coords)
        if not line.intersects(window):
            continue
        ways[way.id] = (line, dict(way.tags), nodes)
        for a, b, p, q in zip(nodes, nodes[1:], coords, coords[1:]):
            graph.add_edge(a, b, weight=math.dist(p, q))
    return ways, graph


def seam_rows(seams, tiles, roads, ways, graph, bridge_node, bridge_start, plans):
    distances = nx.single_source_dijkstra_path_length(graph, bridge_node)
    for src, dst in seams:
        seam = tiles[src].intersection(tiles[dst])
        road = roads[src, dst]
        axis = 0 if seam.bounds[0] == seam.bounds[2] else 1
        into_dst = -1 if axis == 0 else 1
        for way, (line, tags, ids) in sorted(ways.items()):
            # Work segment by segment so an OSM way can cross the same edge twice.
            coords = list(line.coords)
            for index, (a, b) in enumerate(zip(coords, coords[1:])):
                point = LineString([a, b]).intersection(seam)
                if point.is_empty:
                    continue
                if point.geom_type != "Point" or (point.x, point.y) in (a, b):
                    raise ValueError(f"Unresolved seam geometry for way {way}: {point.wkt}")
                osm_forward = (b[axis] - a[axis]) * into_dst > 0
                start, end = (a, b) if osm_forward else (b, a)
                direction = "N" if axis == 0 else "E"
                offset = (point.y - road.y) if axis == 0 else (point.x - road.x)
                distance = min(distances.get(ids[index], math.inf) + point.distance(Point(a)),
                               distances.get(ids[index + 1], math.inf) + point.distance(Point(b)))
                clip_offsets = {}
                for tile in (src, dst):
                    offsets = [track.line.distance(point) for track in plans.get(tile, ())
                               if track.id.startswith(f"osm:way/{way}:")]
                    clip_offsets[tile] = round(min(offsets), 3) if offsets else ""
                yield {
                    "szew": f"{src}>{dst}", "osm_way": way,
                    "rola_osm": tags.get("service", tags.get("usage", "")),
                    "kierunek_osm": "+" if osm_forward else "-",
                    "azymut_do_kafla_deg": round(azimuth(Point(start), Point(end)), 2),
                    "E_m": round(point.x, 3), "N_m": round(point.y, 3),
                    "znak_offsetu": f"+{direction}",
                    "offset_od_DK65_m": round(offset, 2),
                    "do_mostu_w_linii_prostej_m": round(point.distance(bridge_start), 2),
                    "do_mostu_po_grafie_m": round(distance, 2) if math.isfinite(distance) else "UNVERIFIED",
                    "do_osi_plan_z_m": clip_offsets[src],
                    "do_osi_plan_do_m": clip_offsets[dst],
                }


def draw_line(ax, line, **style):
    for part in parts(line):
        ax.plot(*part.xy, **style)


def plot_profiles(output, tiles, ways, active, historic, approaches, seam, connection, authored_join):
    view = box(741195, 629850, 742030, 630390)
    for after in (False, True):
        fig, ax = plt.subplots(figsize=(9, 6), dpi=100, layout="constrained")
        draw_line(ax, tiles["08"].intersection(tiles["09"]).intersection(view),
                  color="#888888", linestyle=":", label="Szew 08→09")
        main = ways[1529391757][0]
        draw_line(ax, main.intersection(tiles["08"]).intersection(view),
                  color="#125c72", lw=2, label="Oś toru aktywnego w 08")
        draw_line(ax, LineString(active["ends_en"]), color="#25334b", lw=4, label="Kratownica czynna")
        draw_line(ax, LineString(historic["ends_en"]), color="#865039", lw=3, label="Kratownica historyczna")
        for idx, (end, outer) in enumerate(zip(active["ends_en"], approaches)):
            draw_line(ax, LineString((end, outer)), color="#1e784e", lw=3,
                      label="Podejścia B-153" if idx == 0 else None)
        ax.scatter([seam.x, authored_join.x], [seam.y, authored_join.y], color="#21262d", s=22, zorder=5)
        if after:
            draw_line(ax, connection, color="#ab5f09", lw=2, linestyle="--", label="Zmierzony odcinek do powiązania")
        ax.annotate("Szew", seam.coords[0], xytext=(8, 8), textcoords="offset points")
        ax.annotate("Koniec podejścia", authored_join.coords[0], xytext=(-10, -20),
                    textcoords="offset points", ha="right")
        ax.set(xlim=(view.bounds[0], view.bounds[2]), ylim=(view.bounds[1], view.bounds[3]),
               xlabel="E [m] · EPSG:2180", ylabel="N [m] · EPSG:2180", aspect="equal")
        ax.ticklabel_format(useOffset=False, style="plain")
        ax.legend(loc="lower left", fontsize=9)
        ax.set_title("Po · pomiar brakującego odcinka" if after else "Przed · osobne zakresy 08 i B-153")
        fig.savefig(output / ("po.png" if after else "przed.png"))
        plt.close(fig)


def main(output):
    with PBF.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != PBF_SHA:
            raise ValueError("Unexpected OSM snapshot")
    tiles = {n: box(*REGIONS[PREFIX + n].bbox) for n in ("07", "08", "09")}
    seams = [("07", "08"), ("08", "09")]
    with (PLAN / "szwy.csv").open(encoding="utf-8", newline="") as stream:
        roads = {(row["z"][-2:], row["do"][-2:]): Point(list(map(float, row["przecięcia_EPSG2180"].split())))
                 for row in csv.DictReader(stream)
                 if (row["z"], row["do"]) in [(PREFIX + a, PREFIX + b) for a, b in seams]}
    window = tiles["07"].union(tiles["08"]).union(tiles["09"]).envelope
    ways, graph = read_network(window)
    active, historic = next(item["spans"] for item in yaml.safe_load(
        subprocess.check_output(["git", "show", B153]).decode("utf-8")
    )["overrides"] if item.get("kind") == "rail_bridge_silhouette")
    bridge = ways[active["track"]["osm_way"]][0]
    bridge_node = ways[97087559][2][0]
    assert ways[1529391757][2][-1] == bridge_node
    plans = {
        n: rail.Plan(rail.extract_osm(tile.bounds, PBF), (0, 0), tile_local=tile).tracks
        for n, tile in tiles.items() if REGIONS[PREFIX + n].rail
    }
    rows = list(seam_rows(seams, tiles, roads, ways, graph, bridge_node, Point(bridge.coords[0]), plans))
    output.mkdir(parents=True, exist_ok=True)
    with (output / "profile.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)

    main_axis = ways[1529391757][0]
    seam = main_axis.intersection(tiles["08"].intersection(tiles["09"]))
    approaches = active["track"]["approach_ends_en"]
    authored_join = Point(approaches[1])
    join_station = main_axis.project(authored_join)
    connection = substring(main_axis, main_axis.project(seam), join_station)
    projected_join = main_axis.interpolate(join_station)
    osm_heading = azimuth(main_axis.interpolate(join_station - 1), projected_join)
    authored_heading = azimuth(authored_join, Point(active["ends_en"][1]))
    angle = abs((osm_heading - authored_heading + 180) % 360 - 180)
    report = {
        "pbf_sha256": PBF_SHA,
        "b153": B153,
        "seam_en": list(seam.coords[0]),
        "authored_join_en": list(authored_join.coords[0]),
        "projected_join_en": list(projected_join.coords[0]),
        "seam_to_join_along_osm_m": round(connection.length, 3),
        "join_lateral_m": round(authored_join.distance(projected_join), 3),
        "join_azimuth_delta_deg": round(angle, 3),
        "join_to_bridge_along_osm_m": round(main_axis.length - join_station, 3),
    }
    (output / "measurement.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    plot_profiles(output, tiles, ways, active, historic, approaches, seam, connection, authored_join)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    main(parser.parse_args().output)
