"""Plan common terrain edges from the final, unstitched LOD grids of a batch.

Collect each tile independently, then apply one plan to all participants. The shared
profile only lowers vertices, including where a road mask or a tunnel cut differs.
"""

from __future__ import annotations

import argparse
import hashlib
import json
from collections import defaultdict
from pathlib import Path

import numpy as np

from .chunks import LODS

SCHEMA = "terrain-lod-seams/1"
COARSE = max(LODS)
SIDES = {"north": (0, slice(None)), "east": (slice(None), -1),
         "south": (-1, slice(None)), "west": (slice(None), 0)}


def edge_coords(bounds):
    west, south, east, north = bounds
    nw, ne, sw, se = (west, north), (east, north), (west, south), (east, south)
    return {"north": (nw, ne), "east": (ne, se), "south": (sw, se), "west": (nw, sw)}


def envelope(levels):
    """Lower envelope at every metre; all input segment breaks lie on these samples."""
    metres = np.arange(len(levels[1]))
    return np.minimum.reduce([np.interp(metres, metres[::step], levels[step]) for step in LODS])


def snapshot(bounds, grids):
    return {"bounds": list(bounds), "edges": {
        side: envelope({step: grids[step][index] for step in LODS}).tolist()
        for side, index in SIDES.items()}}


def _digest(tile):
    return hashlib.sha256(json.dumps(tile, sort_keys=True, allow_nan=False).encode()).hexdigest()


def shared_anchors(cap):
    """One linear segment per coarsest cell, below every input segment.

    Anchors are multiples of COARSE millimetres so all 1 m samples are exact
    millimetres too, even after the GLB writer rounds vertex positions.
    """
    cap = np.asarray(cap, dtype=float)
    if len(cap) < COARSE + 1 or (len(cap) - 1) % COARSE or not np.isfinite(cap).all():
        raise ValueError("invalid terrain edge samples")
    metres = np.arange(len(cap))
    anchors = cap[::COARSE]
    profile = np.interp(metres, metres[::COARSE], anchors)
    deficits = (profile[:-1] - cap[:-1]).reshape(-1, COARSE).max(axis=1)
    drop = np.maximum(np.r_[0, deficits], np.r_[deficits, 0])
    return np.floor((anchors - drop) * (1000 // COARSE)).astype(np.int64) * COARSE


def make_plan(snapshots):
    groups, corners = defaultdict(list), defaultdict(list)
    patches = {name: {"source": _digest(tile), "edges_mm": {}, "corners_mm": {}}
               for name, tile in sorted(snapshots.items())}
    for name in patches:
        tile = snapshots[name]
        for side, points in edge_coords(tile["bounds"]).items():
            values = np.asarray(tile["edges"][side], dtype=float)
            length = sum(abs(a - b) for a, b in zip(*points))
            if len(values) != length + 1 or not np.isfinite(values).all():
                raise ValueError(f"{name}/{side}: edge does not match bounds")
            groups[points].append((name, side, values))
            for point, value in zip(points, (values[0], values[-1])):
                corners[point].append(int(np.floor(value * (1000 // COARSE))) * COARSE)

    shared = {}
    for points, members in groups.items():
        if len(members) == 1:
            continue
        if len(members) != 2 or members[0][1] == members[1][1]:
            raise ValueError(f"overlapping tiles at {points}")
        anchors = shared_anchors(np.minimum(members[0][2], members[1][2]))
        for point, height in zip(points, (anchors[0], anchors[-1])):
            corners[point].append(int(height))
        shared[points] = anchors, members
    if not shared:
        raise ValueError("no full shared terrain edges")
    shared_corners = {point: min(corners[point]) for edge in shared for point in edge}
    for points, (anchors, members) in shared.items():
        anchors[0], anchors[-1] = (shared_corners[point] for point in points)
        for name, side, _ in members:
            patches[name]["edges_mm"][side] = anchors.tolist()
    for name, tile in snapshots.items():
        for side, points in edge_coords(tile["bounds"]).items():
            for i, point in enumerate(points):
                if point in shared_corners:
                    patches[name]["corners_mm"][f"{side}:{i}"] = shared_corners[point]
    return {"schema": SCHEMA, "tiles": patches}


def apply(plan, region, tile, grids):
    if plan["schema"] != SCHEMA or region not in plan["tiles"]:
        raise ValueError(f"{region}: missing terrain seam plan")
    patch = plan["tiles"][region]
    if patch["source"] != _digest(tile):
        raise ValueError(f"{region}: terrain seam inputs changed; collect the batch again")
    profiles = {}
    for side, anchors in patch["edges_mm"].items():
        metres = np.arange(len(tile["edges"][side]))
        profile = np.interp(metres, metres[::COARSE], anchors) / 1000
        if np.any(profile > np.asarray(tile["edges"][side]) + 1e-10):
            raise ValueError(f"{region}/{side}: terrain seam would raise ground")
        profiles[side] = profile
    for key, height_mm in patch["corners_mm"].items():
        side, end = key.split(":")
        end = -int(end)
        if height_mm / 1000 > tile["edges"][side][end] + 1e-10:
            raise ValueError(f"{region}/{side}: terrain seam corner would raise ground")
    for step, grid in grids.items():
        for side, profile in profiles.items():
            grid[SIDES[side]] = profile[::step]
        for key, height_mm in patch["corners_mm"].items():
            side, end = key.split(":")
            grid[SIDES[side]][-int(end)] = height_mm / 1000


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(data, sort_keys=True, allow_nan=False) + "\n", encoding="utf-8")
    temporary.replace(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("snapshots", type=Path, nargs="+")
    args = parser.parse_args()
    snapshots = {}
    for path in args.snapshots:
        data = json.loads(path.read_text(encoding="utf-8"))
        name = data["region"]
        if name in snapshots:
            parser.error(f"duplicate snapshot for {name}")
        snapshots[name] = data["tile"]
    write(args.out, make_plan(snapshots))


if __name__ == "__main__":
    main()
