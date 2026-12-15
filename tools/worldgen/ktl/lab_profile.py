"""Offline KTL1 laboratory variant. KTLQ adds a profile byte per edge and one cover byte per NMT sample.

Keep the camera tail, centre elevations and object records byte-identical.
Only the visual grid gets the ditch depression. Never use for wheel contact.
"""
import argparse
import json
from pathlib import Path
import struct

import numpy as np
from scipy.spatial import cKDTree
from scipy.ndimage import distance_transform_edt
from PIL import Image, ImageDraw


def ground_mask(graph, sources):
    """One byte per 2 m node. Top two bits are cover, low six road clearance."""
    if graph["bbox"] != sources["bbox"]:
        raise ValueError("ground envelope mismatch")
    west, _, _, north = graph["bbox"]

    def pixels(coords):
        return [(round((x-west)/2), round((north-y)/2)) for x, y in coords]

    cover = Image.new("L", (1025, 1025))
    for layer, kind, code in (("OT_PTTR_A", "roślinność trawiasta", 1),
                              ("OT_PTTR_A", "uprawa na gruntach ornych", 2),
                              ("OT_PTLZ_A", None, 3)):
        mask = Image.new("L", cover.size)
        draw = ImageDraw.Draw(mask)
        for feature in sources["bdot10k"].get(layer, []):
            if kind and feature["props"].get("rodzaj") != kind:
                continue
            geom = feature["geometry"]
            polygons = geom["coordinates"] if geom["type"] == "MultiPolygon" else [geom["coordinates"]]
            for outer, *holes in polygons:
                draw.polygon(pixels(outer), 255)
                for hole in holes:
                    draw.polygon(pixels(hole), 0)
        cover.paste(code, (0, 0, *cover.size), mask)

    roads = Image.new("L", cover.size, 1)
    draw = ImageDraw.Draw(roads)
    for edge in graph["edges"]:
        draw.line(pixels(edge["geometry"]), 0)
    # WORKING_VALUE: KTL1 two-lane half width, shader reaches full grass at 20 m.
    clearance = np.clip((distance_transform_edt(roads)*2 - 3.2)/20, 0, 1)
    return ((np.asarray(cover) << 6) | np.rint(63*clearance).astype(np.uint8)).tobytes()


def upgrade(source, graph, sources):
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
    cover = np.frombuffer(ground_mask(graph, sources), np.uint8).reshape(1025, 1025)
    masks = bytearray()
    for patch in range(1024):
        step = source[offset]
        if step not in (2, 8):
            raise ValueError("bad NMT spacing")
        size = (64 // step + 1)**2
        row, col = divmod(patch, 32)
        masks.extend(cover[row*32:row*32+33:step//2, col*32:col*32+33:step//2].tobytes())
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
    out.extend(masks)
    out.extend(source[offset:])
    return out, len(stations), changed


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("source", type=Path)
    parser.add_argument("graph", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    sources = args.graph.parent / "generated/streetscape_sources.json"
    data, roads, samples = upgrade(args.source.read_bytes(), json.loads(args.graph.read_bytes()),
                                   json.loads(sources.read_bytes()))
    args.output.write_bytes(data)
    print(f"bytes={len(data)} rural={roads} lowered_samples_including_shared={samples}")
