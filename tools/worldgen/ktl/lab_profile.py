"""Offline KTL1 laboratory variant. KTLQ adds one profile byte per edge.

Keep the camera tail, centre elevations and object records byte-identical.
Only the visual grid gets the ditch depression. Never use for wheel contact.
"""
import argparse
import json
from pathlib import Path
import struct

import numpy as np
from scipy.spatial import cKDTree


def upgrade(source, graph):
    edges = sorted(graph["edges"], key=lambda e: e["id"])
    if source[:8] != struct.pack("<4sI", b"KTL1", len(edges)):
        raise ValueError("expected matching KTL1 graph")
    out = bytearray(b"KTLQ" + source[4:8])
    offset = 8
    west, south, east, north = graph["bbox"]
    stations = []
    for edge in edges:
        _, _, width, count = struct.unpack_from("<4H", source, offset)
        end = offset + 8 + 6 * count
        points = np.frombuffer(source, "<u2", count * 3, offset + 8).reshape(-1, 3)
        xy = points[:, :2] * .04
        path = np.asarray(edge["geometry"]) - [west, south]
        if not np.allclose(xy[[0, -1]], path[[0, -1]], atol=.021, rtol=0):
            raise ValueError(f"edge mismatch {edge['id']}")
        attrs = {k: v.get("v") for k, v in edge["attrs"].items()}
        rural = (attrs.get("highway") == "primary" and attrs.get("surface") == "asphalt"
                 and width == 640 and attrs.get("bridge") in (None, "no")
                 and attrs.get("tunnel") in (None, "no"))
        out.append(int(rural))
        out.extend(source[offset:end])
        offset = end
        if rural:
            stations.append(xy)

    # WORKING_VALUE: shallow visual ditch in the 2 m NMT grid. Taper around
    # junctions and borders, preserve the original samples outside the verge.
    tree = cKDTree(np.concatenate(stations)) if stations else None
    ends = cKDTree(np.concatenate([s[[0, -1]] for s in stations])) if stations else None
    changed = 0
    for patch in range(1024):
        step = source[offset]
        if step not in (2, 8):
            raise ValueError("bad NMT spacing")
        size = (64 // step + 1)**2
        heights = np.frombuffer(source, "<u2", size, offset + 1)
        if tree and step == 2:
            y, x = np.mgrid[0:65:step, 0:65:step].reshape(2, -1)
            xy = np.column_stack((64 * (patch % 32) + x, 2048 - 64 * (patch // 32) - y))
            distance = tree.query(xy)[0]
            fade = np.clip((ends.query(xy)[0] - 12) / 8, 0, 1)
            fade *= np.clip(np.minimum(xy, 2048 - xy).min(axis=1) / 8, 0, 1)
            depth = np.rint(48 * fade * np.clip(1 - abs(distance - 6) / 2, 0, 1))
            changed += np.count_nonzero(depth)
            heights = np.maximum(0, heights - depth).astype("<u2")
        out.append(step)
        out.extend(heights.tobytes())
        offset += 1 + 2 * size
    out.extend(source[offset:])
    return out, len(stations), changed


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("source", type=Path)
    parser.add_argument("graph", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    data, roads, samples = upgrade(args.source.read_bytes(), json.loads(args.graph.read_bytes()))
    args.output.write_bytes(data)
    print(f"bytes={len(data)} rural={roads} lowered_samples_including_shared={samples}")
