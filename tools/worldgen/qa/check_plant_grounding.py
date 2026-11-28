"""Read exported tree instances and compare their contact with the 1 m terrain mesh.

Run from the repository root with tools/worldgen on PYTHONPATH:
    python -m qa.check_plant_grounding <wave-queue.csv> <output.json>
The after pass uses the same reseat step as build_world, without writing tile data.
"""
from __future__ import annotations

import argparse
import csv
import json
from pathlib import Path

import numpy as np
import yaml

from streetscape.grounding import reseat
from streetscape.tree_crown_profile import SUNK_M
from terrain_mesh.chunks import sample_surface


def measure(tile):
    region = Path("Data/Regions") / tile
    world = Path("Data/raw/derived") / tile / "world"
    config = yaml.safe_load((region / "region.yaml").read_text(encoding="utf-8"))
    grid = np.load(world / "terrain_conformed.npy", mmap_mode="r")
    bbox, origin = config["bbox"], config["origin"]
    e0, n0 = bbox["xmin"] - origin["x"], bbox["ymax"] - origin["y"]
    files = sorted(world.glob("instances_*.json"))
    if not files:
        raise FileNotFoundError(f"{tile}: missing instance files")
    summary = dict(tile=tile, plants=0, outside=0, changed=0, before_above=0, before_below=0,
                   after_above=0, after_below=0, before_anchor_above=0, before_anchor_below=0,
                   after_anchor_above=0, after_anchor_below=0)
    highest, lowest = [], []
    for file in files:
        plants = [item for item in json.loads(file.read_text(encoding="utf-8"))["instances"]
                  if item["p"].startswith("tree_")]
        if not plants:
            continue
        e, n, old_z = np.array([(item["e"], item["n"], item["z"]) for item in plants]).T
        ground = sample_surface(grid, e0, n0, e, n)
        reseat(plants, grid, e0, n0)
        new_z = np.array([item["z"] for item in plants])
        summary["plants"] += len(plants)
        summary["outside"] += int(np.count_nonzero((e < e0) | (e > e0 + grid.shape[1] - 1) |
                                                   (n > n0) | (n < n0 - grid.shape[0] + 1)))
        summary["changed"] += int(np.count_nonzero(new_z != old_z))
        before, after = old_z - ground - SUNK_M, new_z - ground - SUNK_M
        for phase, delta in (("before", before), ("after", after)):
            for suffix, offset in (("", 0), ("_anchor", SUNK_M)):
                summary[f"{phase}{suffix}_above"] += int(np.count_nonzero(delta + offset > 0.15))
                summary[f"{phase}{suffix}_below"] += int(np.count_nonzero(delta + offset < -0.30))
        for order, records in ((np.argsort(-before)[:15], highest), (np.argsort(before)[:15], lowest)):
            for k in order:
                records.append(dict(tile=tile, file=file.name, p=plants[k]["p"], src=plants[k].get("src"),
                                    e=float(e[k]), n=float(n[k]), terrain_m=round(float(ground[k]), 6),
                                    old_z_m=float(old_z[k]), new_z_m=float(new_z[k]),
                                    before_m=round(float(before[k]), 6), after_m=round(float(after[k]), 6)))
    return summary, highest, lowest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("queue", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    with args.queue.open(encoding="utf-8-sig", newline="") as source:
        tiles = sorted({row["tile"] for row in csv.DictReader(source)})
    rows, highest, lowest = [], [], []
    for tile in tiles:
        summary, top, bottom = measure(tile)
        rows.append(summary)
        highest.extend(top)
        lowest.extend(bottom)
        print(tile, summary["plants"], summary["before_above"], summary["before_below"],
              summary["after_above"], summary["after_below"], flush=True)
    totals = {key: sum(row[key] for row in rows) for key in rows[0] if key != "tile"}
    report = dict(tile_count=len(tiles), totals=totals, tiles=rows,
                  highest=sorted(highest, key=lambda r: -r["before_m"])[:15],
                  lowest=sorted(lowest, key=lambda r: r["before_m"])[:15],
                  rebuild=[row["tile"] for row in rows if row["changed"]])
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(totals)


if __name__ == "__main__":
    main()
