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
    args = parser.parse_args()
    data = Path(route.REPO) / "Data"
    relations = route.read_pbf_restrictions(str(args.pbf))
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

    digest = route._file_sha256(str(args.pbf))
    for stage in range(1, 7):
        queue = data / "Plans" / f"d67-etap{stage}" / "queue.csv"
        with queue.open(encoding="utf-8-sig", newline="") as stream:
            tiles = [r["tile"] for r in csv.DictReader(stream)]
        for tile in tiles:
            directory = data / "Regions" / tile
            bounds = yaml.safe_load((directory / "region.yaml").read_text("utf-8"))["bbox"]
            area = box(*(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")))
            ways = {w for w, line in geometries.items() if line.intersection(area).length > 0.01}
            rows = [r for r in relations if ways.intersection(route._relation_ways(r))]
            doc = route.build_restrictions_doc(args.pbf.name, digest, rows)
            (directory / "turn_restrictions.json").write_text(
                json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n"
            )


if __name__ == "__main__":
    main()
