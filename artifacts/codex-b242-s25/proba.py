"""Dowody offline B-242. Wynik JSON trafia na stdout."""
import hashlib
import json
import sys
from collections import Counter
from pathlib import Path
from types import SimpleNamespace

import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString, Point, box

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools/worldgen"))

from fidelity import metrics, osm_truth
from roads.network import edge_section
from roadgraph import edge_attrs


def source():
    manifest = osm_truth.manifest()
    pbf = REPO / manifest["local_path"]
    with pbf.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    if digest != manifest["sha256"]:
        raise ValueError(f"SHA-256 pliku PBF nie odpowiada manifestowi: {digest}")

    tiles = {}
    for region_id in ("bialystok-industrial-c", "bialystok-dojlidy"):
        config = REPO / "Data/Regions" / region_id / "region.yaml"
        bounds = yaml.safe_load(config.read_text(encoding="utf-8"))["bbox"]
        tiles[region_id] = box(*(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")))
    to_grid = Transformer.from_crs(4326, 2180, always_xy=True)
    tagged_ways = []
    tagged_count = Counter()
    missing_geometry = []
    shared_keys = ("lanes:both_ways", "turn:lanes:both_ways")
    ways = (osmium.FileProcessor(str(pbf)).with_locations()
            .with_filter(osmium.filter.KeyFilter(*shared_keys)))
    for way in ways:
        tags = dict(way.tags)
        if not way.is_way() or tags.get("highway") not in metrics.DRIVABLE or tags.get("area") == "yes":
            continue
        tagged_count.update(k for k in shared_keys if k in tags)
        if len(way.nodes) < 2 or any(not node.location.valid() for node in way.nodes):
            missing_geometry.append(way.id)
            continue
        points = [to_grid.transform(node.lon, node.lat) for node in way.nodes]
        line = LineString(points)
        hit = [tile for tile, bbox in tiles.items() if bbox.intersects(line)]
        if hit:
            tagged_ways.append((way.id, tags, hit, [n.ref for n in way.nodes], points))

    # Wlot to ramię prowadzące do węzła o co najmniej trzech incydencjach drogowych.
    candidate_nodes = {node for _, _, _, nodes, _ in tagged_ways for node in nodes}
    degree = Counter()
    if candidate_nodes:
        highways = (osmium.FileProcessor(str(pbf), osmium.osm.WAY)
                    .with_filter(osmium.filter.KeyFilter("highway")))
        for way in highways:
            if way.tags["highway"] in metrics.DRIVABLE and way.tags.get("area") != "yes":
                for a, b in zip(way.nodes, way.nodes[1:]):
                    degree.update(n.ref for n in (a, b) if n.ref in candidate_nodes)
    by_tile = {tile: [] for tile in tiles}
    for way_id, tags, hit, nodes, points in tagged_ways:
        oneway = edge_attrs(tags, 1)["oneway"]["v"]
        for tile in hit:
            approaches = []
            for i, (node, xy) in enumerate(zip(nodes, points)):
                if degree[node] < 3 or not tiles[tile].covers(Point(xy)):
                    continue
                if i > 0 and oneway != "-1":
                    approaches.append({"wlot": node, "z": nodes[i-1], "kierunek_osm": "forward"})
                if i + 1 < len(nodes) and oneway != "yes":
                    approaches.append({"wlot": node, "z": nodes[i+1], "kierunek_osm": "backward"})
            by_tile[tile].append({"way": way_id, "oneway": oneway, "wloty": approaches,
                                  "tags": metrics.osm_lane_truth(tags), "name": tags.get("name")})
    return {"snapshot": manifest["snapshot"], "sha256": digest, "attribution": manifest["attribution"],
            "license": manifest["license"], "pbf_tag_counts": dict(tagged_count),
            "missing_geometry": missing_geometry, "regions": by_tile}


def fixture():
    tags = {"highway": "secondary", "lanes": "3", "lanes:forward": "1", "lanes:backward": "1",
            "lanes:both_ways": "1", "turn:lanes:both_ways": "left",
            "turn:lanes:forward": "through;right", "turn:lanes:backward": "through"}
    eid = "w42:1-2"
    section = edge_section({"id": eid, "attrs": edge_attrs(tags, 100)})
    ctx = SimpleNamespace(ways={42: {"tags": tags}}, net=SimpleNamespace(sections={eid: section}))
    return metrics.lane_compare(ctx, eid)


if __name__ == "__main__":
    print(json.dumps({"pbf": source, "fixture": fixture}[sys.argv[1]](), indent=2, ensure_ascii=True))
