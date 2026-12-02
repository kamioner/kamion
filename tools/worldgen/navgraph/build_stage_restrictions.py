"""Extract stage turn restrictions before roads.graph.json exists, using EPSG:2180 tile bounds."""
import argparse
import csv
import json
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely.geometry import LineString, box
import yaml

from tools.worldgen import roadgraph
from tools.worldgen.navgraph import build_route_graph as route


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pbf", required=True, type=Path)
    parser.add_argument("--stages", nargs="+", type=int, default=list(range(1, 7)),
                        help="stages to write (default: 1–6)")
    args = parser.parse_args()
    data = Path(route.REPO) / "Data"
    manifest = json.loads((data / "SourceManifests/osm-geofabrik-podlaskie.json").read_text("utf-8"))
    digest = route._file_sha256(str(args.pbf))
    if digest != manifest["sha256"]:
        raise ValueError(f"{args.pbf}: SHA-256 differs from the Podlaskie manifest")
    relations = route.read_pbf_restrictions(str(args.pbf))
    if not relations:
        raise ValueError(f"{args.pbf}: no turn restrictions in pinned extract")
    members = {way for row in relations for way in route._relation_ways(row)}
    geometries = {}
    project = Transformer.from_crs(4326, 2180, always_xy=True)
    for way in osmium.FileProcessor(str(args.pbf)).with_locations().with_filter(
        osmium.filter.EntityFilter(osmium.osm.WAY)
    ):
        if way.id not in members or way.tags.get("highway") not in roadgraph.DRIVABLE:
            continue
        if way.tags.get("service") in ("parking_aisle", "drive-through"):
            continue
        geometries[way.id] = LineString([project.transform(n.lon, n.lat) for n in way.nodes])

    pending = {}
    for stage in args.stages:
        queue = data / "Plans" / f"d67-etap{stage}" / "queue.csv"
        with queue.open(encoding="utf-8-sig", newline="") as stream:
            tiles = [r["tile"] for r in csv.DictReader(stream)]
        for tile in tiles:
            directory = data / "Regions" / tile
            bounds = yaml.safe_load((directory / "region.yaml").read_text("utf-8"))["bbox"]
            area = box(*(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")))
            ways = {w for w, line in geometries.items() if line.intersection(area).length > 0.01}
            rows = [r for r in relations if ways.intersection(route._relation_ways(r))]
            target = directory / "turn_restrictions.json"
            if not rows and target.exists() and json.loads(target.read_text("utf-8"))["restrictions"]:
                raise ValueError(f"{tile}: refusing to replace existing turn restrictions with an empty list")
            pending[target] = route.build_restrictions_doc(Path(manifest["local_path"]).name, digest, rows)

    for target, doc in pending.items():
        target.write_text(json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
