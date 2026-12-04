"""Batch-plan the lighting of full shared terrain edges from final 1 m grids."""

from __future__ import annotations

import argparse
import hashlib
import json
from collections import defaultdict
from pathlib import Path

import numpy as np

from .chunks import EDGES, LODS

SCHEMA = "terrain-edge-lighting/1"
COARSE = max(LODS)
# Bit order also used by WorldMeshBake.TerrainEdges.
INSET = {
    "north": (1, slice(None)), "east": (slice(None), -2),
    "south": (-2, slice(None)), "west": (slice(None), 1),
}


def snapshot(bounds, z):
    return {"bounds": list(bounds), "strips": {
        side: [z[edge].tolist(), z[INSET[side]].tolist()] for side, edge in EDGES.items()
    }}


def _digest(tile):
    return hashlib.sha256(json.dumps(tile, sort_keys=True, allow_nan=False).encode()).hexdigest()


def _coordinates(bounds):
    w, s, e, n = bounds
    return {"north": ((w, n), (e, n)), "east": ((e, n), (e, s)),
            "south": ((w, s), (e, s)), "west": ((w, n), (w, s))}


def _slopes(side, edge, inset):
    along = np.gradient(edge)
    if side in ("north", "south"):
        return np.column_stack((along, inset - edge if side == "north" else edge - inset))
    return np.column_stack((inset - edge if side == "west" else edge - inset, along))


def _normals(slopes):
    # Columns are derivatives along east and south; output is ENU.
    result = np.column_stack((-slopes[:, 0], slopes[:, 1], np.ones(len(slopes))))
    return result / np.linalg.norm(result, axis=1, keepdims=True)


def _join_corners(corners, sharp):
    for point, links in corners.items():
        groups = []
        local = {}
        for a, b, anchor, ga, gb in links:
            local[a], local[b] = ga, gb
            joined = {a, b}
            other = []
            for group in groups:
                if group & joined:
                    joined |= group
                else:
                    other.append(group)
            groups = other + [joined]
        for group in groups:
            if any(pair <= group for pair in sharp[point]):
                raise ValueError(f"{point}: authored crease reconnects through smooth edges")
            slope = np.mean([local[name] for name in sorted(group)], axis=0)
            for a, _, anchor, _, _ in links:
                if a in group:
                    anchor[:] = slope


def make_plan(snapshots, authored_overrides=()):
    authored_overrides = sorted(authored_overrides, key=lambda override: sorted(override["tiles"]))
    creases = set()
    for override in authored_overrides:
        pair = frozenset(override["tiles"])
        if override["kind"] != "terrain_crease" or len(override["tiles"]) != 2 or len(pair) != 2:
            raise ValueError(f"invalid terrain crease override: {override}")
        creases.add(pair)
    groups = defaultdict(list)
    patches = {name: {"source": _digest(tile), "edges": {}}
               for name, tile in sorted(snapshots.items())}
    for name in patches:
        tile = snapshots[name]
        for side, points in _coordinates(tile["bounds"]).items():
            length = sum(abs(a - b) for a, b in zip(*points))
            strip = np.asarray(tile["strips"][side], dtype=float)
            if length < COARSE or length % COARSE or strip.shape != (2, length + 1) or not np.isfinite(strip).all():
                raise ValueError(f"{name}/{side}: invalid terrain edge strip")
            groups[points].append((name, side, _slopes(side, *strip)))

    corners, sharp = defaultdict(list), defaultdict(list)
    shared = {}
    seen = set()
    for points, members in groups.items():
        if len(members) == 1:
            continue
        if len(members) != 2 or members[0][1] == members[1][1]:
            raise ValueError(f"overlapping terrain edges at {points}")
        (a, _, ga), (b, _, gb) = members
        pair = frozenset((a, b))
        seen.add(pair)
        if pair in creases:
            for point in points:
                sharp[point].append(pair)
            continue
        # Relative slopes remove any height offset between the two rims.
        slopes = ((ga + gb) * 0.5)[::COARSE].copy()
        shared[points] = slopes, members
        for end, point in zip((0, -1), points):
            corners[point].append((a, b, slopes[end], ga[end], gb[end]))
    if not seen or not creases <= seen:
        raise ValueError("missing full shared edge for the terrain lighting batch or authored crease")
    _join_corners(corners, sharp)
    for slopes, members in shared.values():
        values = _normals(slopes).tolist()
        for name, side, _ in members:
            patches[name]["edges"][side] = values
    return {"schema": SCHEMA, "authored_overrides": authored_overrides, "tiles": patches}


def profiles(plan, region, tile):
    if plan["schema"] != SCHEMA or region not in plan["tiles"]:
        raise ValueError(f"{region}: missing terrain lighting plan")
    patch = plan["tiles"][region]
    if patch["source"] != _digest(tile):
        raise ValueError(f"{region}: terrain lighting inputs changed; collect the batch again")
    result = {}
    for side, values in patch["edges"].items():
        count = len(tile["strips"][side][0])
        knots = np.arange(0, count, COARSE)
        anchors = np.asarray(values, dtype=float)
        if anchors.shape != (len(knots), 3) or not np.isfinite(anchors).all() or np.any(anchors[:, 2] <= 0):
            raise ValueError(f"{region}/{side}: invalid terrain lighting normals")
        vertices = np.column_stack([np.interp(np.arange(count), knots, axis) for axis in anchors.T])
        result[side] = vertices / np.linalg.norm(vertices, axis=1, keepdims=True)
    return result


def chunk_mask(profiles, ci, cj, count):
    on_border = (cj == 0, ci == count - 1, cj == count - 1, ci == 0)
    return sum(1 << bit for bit, (side, border) in enumerate(zip(EDGES, on_border))
               if border and side in profiles)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--authored-overrides", type=Path)
    parser.add_argument("snapshots", type=Path, nargs="+")
    args = parser.parse_args()
    snapshots = {}
    for path in args.snapshots:
        data = json.loads(path.read_text(encoding="utf-8"))
        name = data["region"]
        if name in snapshots:
            parser.error(f"duplicate snapshot for {name}")
        snapshots[name] = data["tile"]
    overrides = ()
    if args.authored_overrides:
        overrides = json.loads(args.authored_overrides.read_text(encoding="utf-8"))["authored_overrides"]
    plan = make_plan(snapshots, overrides)
    args.out.parent.mkdir(parents=True, exist_ok=True)
    temporary = args.out.with_suffix(args.out.suffix + ".tmp")
    temporary.write_text(json.dumps(plan, sort_keys=True, allow_nan=False) + "\n", encoding="utf-8")
    temporary.replace(args.out)


if __name__ == "__main__":
    main()
