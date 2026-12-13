"""Record all clipped road exits and inspect candidate yards on the local ortho."""

import csv
import json
import sys
from pathlib import Path

import numpy as np
import rasterio
from PIL import Image, ImageDraw
from pyproj import Transformer
from rasterio.windows import from_bounds
from shapely.geometry import LineString, Polygon, box


ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = Path(__file__).resolve().parent
RID = EVIDENCE.name
REGION = ROOT / "Data" / "Regions" / RID
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from powiaty import powiat_shares, ring_bbox


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def attrs(edge, key):
    return edge["attrs"].get(key, {}).get("v")


def audit_exits(graph):
    west, south, east, north = graph["bbox"]
    exits = []
    boundary = {node["id"]: node for node in graph["nodes"] if node.get("boundary")}
    for edge in graph["edges"]:
        for endpoint in ("from", "to"):
            node = boundary.get(edge[endpoint])
            if node is None:
                continue
            x, y = node["x"], node["y"]
            side = [side for coordinate, limit, side in (
                (x, west, "W"), (y, south, "S"), (x, east, "E"), (y, north, "N")
            ) if abs(coordinate - limit) < 0.001]
            exits.append(dict(side="/".join(side), e=x, n=y, z_terrain_m=node["z_terrain"],
                              node=node["id"], way=edge["osm_way"], edge=edge["id"],
                              highway=attrs(edge, "highway"), name=attrs(edge, "name"),
                              lanes=attrs(edge, "lanes"), oneway=attrs(edge, "oneway")))
    with (EVIDENCE / "seam-exits.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(exits[0]))
        writer.writeheader()
        writer.writerows(sorted(exits, key=lambda row: (row["side"], row["e"], row["n"])))
    return {side: sum(row["side"] == side for row in exits) for side in "NESW"}


def audit_yard(graph, raster, way_id, center, size):
    current = load(EVIDENCE / f"osm-way-{way_id}.json")["elements"]
    nodes = {item["id"]: (item["lon"], item["lat"]) for item in current if item["type"] == "node"}
    way = next(item for item in current if item["type"] == "way")
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    boundary = [project(*nodes[node_id]) for node_id in way["nodes"]]
    parcel = Polygon(boundary).intersection(box(*graph["bbox"]))
    cx, cy = center
    half = size / 2
    left, top = cx - half, cy + half
    px = 720
    window = from_bounds(left, cy - half, cx + half, top, raster.transform)
    data = raster.read(window=window, out_shape=(3, px, px), boundless=True,
                       resampling=rasterio.enums.Resampling.bilinear)
    ortho = Image.fromarray(np.moveaxis(data, 0, -1))
    draw = ImageDraw.Draw(ortho)

    def pixel(point):
        x, y = point
        return (x - left) * px / size, (top - y) * px / size

    draw.line([pixel(p) for p in boundary], fill="#ee65dd", width=3)
    survey = box(left, cy - half, cx + half, top)
    nearby = []
    for edge in graph["edges"]:
        line = LineString(edge["geometry"])
        if not survey.intersects(line):
            continue
        road_class = attrs(edge, "highway")
        color = "#ffca48" if road_class == "trunk" else "#52dbfe"
        draw.line([pixel(p) for p in edge["geometry"]], fill=color, width=2)
        distance = line.distance(parcel)
        if road_class != "trunk" and distance <= 35:
            nearby.append(dict(way=edge["osm_way"], edge=edge["id"], highway=road_class,
                               type=attrs(edge, "service"), surface=attrs(edge, "surface"),
                               access=attrs(edge, "access"), hgv=attrs(edge, "hgv"),
                               distance_m=round(distance, 2)))
    draw.rectangle((0, 0, px, 24), fill="#1e252a")
    draw.text((8, 6), f"GUGiK 2024 | OSM {way_id} (pink) | trunk (yellow) | other roads (blue)",
              fill="white")
    ortho.save(EVIDENCE / f"ortho-osm-{way_id}.png")
    return {"way": way_id, "area_inside_tile_m2": round(parcel.area, 1),
            "nearby_service_or_local_edges": sorted(nearby, key=lambda edge: edge["distance_m"])}


def main():
    graph = load(REGION / "roads.graph.json")
    ortho = load(REGION / "ortho.json")
    exits = audit_exits(graph)
    with rasterio.open(ROOT / ortho["file"]) as raster:
        if raster.crs.to_epsg() != 2180 or list(raster.bounds) != graph["bbox"]:
            raise ValueError(f"Niezgodny CRS lub bbox rastra: {raster.crs}, {raster.bounds}")
        yards = [audit_yard(graph, raster, 264843214, (785060, 587893), 360),
                 audit_yard(graph, raster, 1432555870, (784883, 588153), 280)]
    results = {"exit_counts": exits, "county_shares_tile": powiat_shares(graph["bbox"]),
               "county_shares_far_bbox": powiat_shares(ring_bbox((784139, 588031))),
               "yards": yards}
    (EVIDENCE / "input-audit.json").write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
