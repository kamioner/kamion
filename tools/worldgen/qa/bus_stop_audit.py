"""Reproduce the B-103 stop crosswalk from a local OSM map response and a BKM GTFS ZIP."""

from __future__ import annotations

import argparse
import csv
import hashlib
import io
import json
import math
import re
import unicodedata
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path
from zipfile import ZipFile

from pyproj import Transformer

MAX_DISTANCE_M = 30.0  # P9-401
TO_EPSG2180 = Transformer.from_crs(4326, 2180, always_xy=True)


def project(lon, lat):
    lon, lat = float(lon), float(lat)
    if not (-180 <= lon <= 180 and -90 <= lat <= 90):
        raise ValueError(f"Invalid WGS84 position: {lon}, {lat}")
    return TO_EPSG2180.transform(lon, lat, errcheck=True)


def osm_stops(path):
    root = ET.parse(path).getroot()
    bounds = root.find("bounds")
    if root.tag != "osm" or bounds is None:
        raise ValueError("Expected OSM API 0.6 map XML with bounds")
    bbox = tuple(float(bounds.attrib[key]) for key in ("minlon", "minlat", "maxlon", "maxlat"))
    west, south, east, north = bbox
    stops = {}
    for node in root.findall("node"):
        tags = {tag.attrib["k"]: tag.attrib["v"] for tag in node.findall("tag")}
        if tags.get("highway") != "bus_stop":
            continue
        node_id = int(node.attrib["id"])
        if node_id in stops:
            raise ValueError(f"Duplicate OSM node: {node_id}")
        lon, lat = float(node.attrib["lon"]), float(node.attrib["lat"])
        stops[node_id] = (
            tags.get("ref", "").strip(), tags.get("name", "").strip(), project(lon, lat),
            west <= lon <= east and south <= lat <= north,
        )
    return bbox, stops


def gtfs_stops(path):
    by_code = defaultdict(list)
    required = {"stop_id", "stop_code", "stop_name", "stop_lon", "stop_lat"}
    with ZipFile(path) as archive, archive.open("stops.txt") as source:
        reader = csv.DictReader(io.TextIOWrapper(source, encoding="utf-8-sig", newline=""))
        if not required.issubset(reader.fieldnames or ()):
            raise ValueError("GTFS stops.txt is missing required columns")
        for row in reader:
            code = row["stop_code"].strip()
            if not code or (row.get("location_type") or "").strip() not in ("", "0"):
                continue
            name = re.sub(rf"\s*\({re.escape(code)}\)$", "", row["stop_name"].strip()).strip()
            by_code[code].append((row["stop_id"], name, project(row["stop_lon"], row["stop_lat"])))
    return by_code


def normalized_name(name):
    return " ".join(unicodedata.normalize("NFC", name).casefold().split())


def crosswalk(stops, by_code):
    osm_codes = Counter(stop[0] for stop in stops.values())
    for node_id, (ref, name, xy, inside) in sorted(stops.items()):
        row = dict(osm_node=node_id, osm_ref=ref, osm_name=name, inside_bbox=inside,
                   osm_east=xy[0], osm_north=xy[1], gtfs_stop_id="", gtfs_stop_code="",
                   gtfs_name="", gtfs_east=None, gtfs_north=None, distance_m=None, name_status="")
        candidates = by_code.get(ref, ())
        if not ref:
            row["status"] = "missing_osm_ref"
        elif osm_codes[ref] > 1:
            row["status"] = "duplicate_osm_ref"
        elif not candidates:
            row["status"] = "missing_gtfs_code"
        elif len(candidates) > 1:
            row["status"] = "duplicate_gtfs_code"
        else:
            stop_id, gtfs_name, gtfs_xy = candidates[0]
            distance = math.dist(xy, gtfs_xy)
            row.update(gtfs_stop_id=stop_id, gtfs_stop_code=ref, gtfs_name=gtfs_name,
                       gtfs_east=gtfs_xy[0], gtfs_north=gtfs_xy[1], distance_m=distance,
                       status="matched" if distance <= MAX_DISTANCE_M else "too_far")
            row["name_status"] = ("same" if name and normalized_name(name) == normalized_name(gtfs_name)
                                  else "review")
        yield row


def render_maps(out, bbox, rows):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.collections import LineCollection

    west, south, east, north = bbox
    outline = [project(lon, lat) for lon, lat in
               ((west, south), (east, south), (east, north), (west, north), (west, south))]
    ox, oy = outline[0]
    points = [(row["osm_east"] - ox, row["osm_north"] - oy) for row in rows]
    matched = [(point, row) for point, row in zip(points, rows) if row["status"] == "matched"]
    targets = [(row["gtfs_east"] - ox, row["gtfs_north"] - oy) for _, row in matched]
    for after in (False, True):
        fig, ax = plt.subplots(figsize=(7.8, 8), layout="constrained")
        ax.set_title("Po audycie OSM ↔ GTFS BKM" if after else "Przed audytem • węzły OSM")
        ax.plot([x - ox for x, _ in outline], [y - oy for _, y in outline],
                color="#7b8490", linewidth=1, linestyle="--", label="Bbox zapytania P9")
        ax.scatter(*zip(*points), s=20, color="#26475e", label=f"Węzły OSM ({len(rows)})")
        if after and targets:
            ax.add_collection(LineCollection([(point, target) for (point, _), target in zip(matched, targets)],
                                             colors="#9b3c18", linewidths=1))
            ax.scatter(*zip(*targets), s=23, facecolors="none", edgecolors="#9b3c18",
                       label=f"Potwierdzone kody GTFS ({len(matched)})")
            review = [(point, row) for point, row in matched if row["name_status"] == "review"]
            for point, row in review:
                ax.annotate(row["osm_ref"], point, xytext=(6, 4), textcoords="offset points", fontsize=8)
        plot_extent = points + targets + [(x - ox, y - oy) for x, y in outline]
        ax.set(xlim=(min(x for x, _ in plot_extent) - 100, max(x for x, _ in plot_extent) + 100),
               ylim=(min(y for _, y in plot_extent) - 100, max(y for _, y in plot_extent) + 100),
               xlabel="Wschód [m]", ylabel="Północ [m]", aspect="equal")
        ax.grid(alpha=0.15)
        ax.legend(loc="upper left")
        fig.text(0.5, 0.01, "© OpenStreetMap contributors (ODbL 1.0)" + (" • GTFS BKM" if after else ""),
                 ha="center", fontsize=8)
        fig.savefig(out / ("po.png" if after else "przed.png"), dpi=120)
        plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--osm", type=Path, required=True, help="Local OSM API 0.6 map XML")
    parser.add_argument("--gtfs", type=Path, required=True, help="Local BKM GTFS ZIP")
    parser.add_argument("--out", type=Path, required=True, help="Directory for reference QA artifacts")
    parser.add_argument("--expect-count", type=int, help="Fail if the OSM stop count changes")
    args = parser.parse_args()
    bbox, stops = osm_stops(args.osm)
    if not stops:
        parser.error("No highway=bus_stop nodes in the OSM map response")
    rows = list(crosswalk(stops, gtfs_stops(args.gtfs)))
    matched = [row for row in rows if row["status"] == "matched"]
    distances = [row["distance_m"] for row in matched]
    with args.osm.open("rb") as osm, args.gtfs.open("rb") as gtfs:
        osm_sha = hashlib.file_digest(osm, "sha256").hexdigest()
        gtfs_sha = hashlib.file_digest(gtfs, "sha256").hexdigest()
    summary = {
        "osm_sha256": osm_sha,
        "gtfs_sha256": gtfs_sha,
        "bbox_wsen": bbox,
        "osm_nodes": len(rows),
        "inside_bbox": sum(row["inside_bbox"] for row in rows),
        "status_counts": dict(Counter(row["status"] for row in rows)),
        "matched_name_counts": dict(Counter(row["name_status"] for row in matched)),
        "max_allowed_distance_m": MAX_DISTANCE_M,
        "min_matched_distance_m": min(distances, default=None),
        "max_matched_distance_m": max(distances, default=None),
    }
    args.out.mkdir(parents=True, exist_ok=True)
    with (args.out / "przystanki.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    report = json.dumps(summary, indent=2) + "\n"
    (args.out / "podsumowanie.json").write_text(report, encoding="utf-8")
    render_maps(args.out, bbox, rows)
    print(report, end="")
    return int(len(matched) != len(rows) or args.expect_count not in (None, len(rows)))


if __name__ == "__main__":
    raise SystemExit(main())
