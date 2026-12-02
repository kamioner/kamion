"""Reposition generic VQA cameras from existing High exports, without tile generation.

Run from the repository root with tools/worldgen on PYTHONPATH:
    python -m qa.control_cameras --region dw678-02 --out artifacts/dw678-02/control_cameras.json
"""
import argparse
import json
from pathlib import Path

import numpy as np

from qa.route_obstacles import read_glb
from roads import pipeline
from roads.control_camera_clearance import Clearance, SOLIDS, camera_chunk, place


def load(region):
    root = pipeline.REGIONS / region
    data = pipeline.load_region(region)
    world = root.parents[1] / "raw" / "derived" / region / "world"
    origin = np.asarray([data["origin"]["x"], data["origin"]["y"]])
    bb = data["bbox"]
    bounds = np.array([[bb["xmin"], bb["ymin"]], [bb["xmax"], bb["ymax"]]]) - origin
    terrain = np.load(world / "terrain_conformed.npy", mmap_mode="r")

    def geometry(i, j):
        instances = json.loads((world / f"instances_{i}_{j}.json").read_text(encoding="utf-8"))["instances"]
        prims = ((node, vertices, faces) for node, _, vertices, faces in read_glb(world / f"chunk_{i}_{j}.glb", SOLIDS))
        return camera_chunk(prims, instances)

    return root, world, origin, Clearance(bounds, terrain, geometry)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--region", required=True)
    parser.add_argument("--out", required=True, type=Path)
    args = parser.parse_args(argv)
    output = args.out.resolve()
    if not output.is_relative_to((pipeline.REPO / "artifacts").resolve()):
        parser.error("--out must be inside this worktree's artifacts/")
    root, _, origin, clearance = load(args.region)
    doc = json.loads((root / "generated/control_cameras.json").read_text(encoding="utf-8"))
    if args.region != "bialystok-industrial-c":
        doc["cameras"] = place(doc["cameras"], pipeline.effective_graph(args.region), origin, clearance)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    unresolved = [c["id"] for c in doc["cameras"] if "unresolved" in c.get("clearance", {})]
    print(f"{args.region}: {len(doc['cameras'])} cameras; unresolved: {', '.join(unresolved) or 'none'}")
    return int(bool(unresolved))


if __name__ == "__main__":
    raise SystemExit(main())
