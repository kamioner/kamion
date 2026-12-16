"""List city seams to inspect for route links. A shared edge is not a drivable portal."""
import csv
import json
import math
import sys
from itertools import combinations
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from regions import REGIONS
from streaming.tile_graph import side_of

OUT = ROOT / "Data/Streaming/route_links.bialystok-candidates.csv"


def checked_tile(rid):
    bbox = REGIONS[rid].bbox
    xmin, ymin, xmax, ymax = bbox
    finite = all(not isinstance(value, bool) and math.isfinite(value) for value in bbox)
    if not (finite and xmin < xmax and ymin < ymax):
        raise ValueError(f"{rid}: invalid bbox {bbox}, expected finite xmin < xmax and ymin < ymax")
    return dict(id=rid, xmin=xmin, ymin=ymin, xmax=xmax, ymax=ymax)


def seams(plan):
    if not isinstance(plan, dict) or plan.get("schema") != "truck-sim-pl/build-regions/1":
        raise ValueError("Expected plan schema truck-sim-pl/build-regions/1")
    for field in ("regions", "candidates"):
        ids = plan.get(field)
        if not isinstance(ids, list):
            raise ValueError(f"{field}: expected a list of region IDs")
        for index, rid in enumerate(ids):
            if not isinstance(rid, str) or rid not in REGIONS:
                raise ValueError(f"{field}[{index}]: invalid region ID {rid!r}")
    tiles = {rid: checked_tile(rid) for rid in sorted(plan["regions"] + plan["candidates"])}
    graphs = set()
    for rid in tiles:
        graph = ROOT / "Data/Regions" / rid / "roads.graph.json"
        if graph.is_file() and graph.stat().st_size:
            try:
                data = load_unique_json(graph)
            except ValueError as error:
                raise ValueError(f"{rid}: invalid JSON in {graph}: {error}") from error
            if not isinstance(data, dict) or not all(
                isinstance(data.get(key), list) for key in ("nodes", "edges")
            ):
                raise ValueError(f"{rid}: expected an object with nodes and edges lists in {graph}")
            graphs.add(rid)
    for a, b in combinations(tiles, 2):
        if a in plan["candidates"] or b in plan["candidates"]:
            side, length = side_of(tiles[a], tiles[b])
            if side and len(side) == 1 and length > 0:
                missing = [rid for rid in (a, b) if rid not in graphs]
                yield a, side, b, "UNVERIFIED", " ".join(missing)


def export_csv(plan, output):
    rows = list(seams(plan))
    with output.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(["tile", "side", "neighbor", "route_status", "missing_graphs"])
        writer.writerows(rows)


def load_unique_json(path):
    def unique_keys(pairs):
        obj = {}
        for key, value in pairs:
            if key in obj:
                raise ValueError(f"{path}: duplicate JSON key {key!r}")
            obj[key] = value
        return obj

    return json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_keys)


def export_plan(path, output):
    export_csv(load_unique_json(path), output)


if __name__ == "__main__":
    try:
        export_plan(ROOT / "Data/build_regions.bialystok-full.json", OUT)
    except ValueError as error:
        sys.exit(str(error))
