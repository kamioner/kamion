"""List city seams to inspect for route links. A shared edge is not a drivable portal."""
import csv
import json
import sys
from itertools import combinations
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from regions import REGIONS
from streaming.tile_graph import side_of

OUT = ROOT / "Data/Streaming/route_links.bialystok-candidates.csv"


def seams(plan):
    graphs = {p.parent.name for p in (ROOT / "Data/Regions").glob("*/roads.graph.json")
              if p.stat().st_size}
    tiles = {rid: dict(id=rid, **dict(zip(("xmin", "ymin", "xmax", "ymax"), REGIONS[rid].bbox)))
             for rid in sorted(plan["regions"] + plan["candidates"])}
    for a, b in combinations(tiles, 2):
        if a in plan["candidates"] or b in plan["candidates"]:
            side, length = side_of(tiles[a], tiles[b])
            if side and len(side) == 1 and length > 0:
                missing = [rid for rid in (a, b) if rid not in graphs]
                yield a, side, b, "UNVERIFIED", " ".join(missing)


if __name__ == "__main__":
    plan = json.loads((ROOT / "Data/build_regions.bialystok-full.json").read_text(encoding="utf-8"))
    rows = list(seams(plan))
    with OUT.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(["tile", "side", "neighbor", "route_status", "missing_graphs"])
        writer.writerows(rows)
