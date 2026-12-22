"""Run from repository root after dotnet run --project tests/ktl/seams -- <samples>."""
import base64
import csv
import json
import runpy
import struct
import sys
from pathlib import Path

import numpy as np

samples = Path(sys.argv[1])
edge = runpy.run_path("artifacts/codex-ktl-q5-10-s25/bake.py")["edge"]


def load(key, visit):
    data = json.loads((samples / f"{key}-{visit}.json").read_text())
    for name in ("top", "bottom", "right", "masks"):
        if data[name]:
            data[name] = np.frombuffer(base64.b64decode(data[name]), "u1").reshape(-1, 4).astype(float)
    return data


def partition(key, y):
    """Independent half-open intersection at odd metres of the actual clip."""
    data = (samples / f"{key}.bin").read_bytes()
    offset = 4
    result = np.zeros((1024, 3), dtype=np.uint64)
    for _ in range(struct.unpack_from("<I", data)[0]):
        source, kind, _, variant, rings = struct.unpack_from("<QBBHI", data, offset)
        offset += 16
        for _ in range(rings):
            count = struct.unpack_from("<I", data, offset)[0]
            offset += 4
            ring = np.frombuffer(data, "<u2", count * 2, offset).reshape(-1, 2)
            offset += count * 4
            for i in np.flatnonzero(ring[:, 1] == y):
                if ring[i-1, 1] != y:
                    continue
                x, u = sorted((int(ring[i-1, 0]), int(ring[i, 0])))
                result[(x+24)//50:(u+24)//50] = kind+1, variant, source
    assert offset == len(data) and (result[:, 0] > 0).all(), key
    return result


def error(a, b):
    return float(np.max(np.abs(a-b)))


def phase(a, b):
    d = a-b
    return error(d, np.rint(d))


def interpolate(row, t):
    return np.stack([np.interp(t, np.arange(len(row)), c) for c in row.T], axis=1)


def scene_pair(tile, scene, lod):
    north = scene == "dw678-11"
    axis = 0 if north else 1
    row, vertices = profiles[scene]
    nodes = vertices[lod]
    assert nodes[0] == 0 and nodes[-1] == 2048
    # Same world stations on all LODs, even at detail-1 (301 m).
    along = np.arange(2049)
    local = np.full((len(along), 2), 1024., dtype=np.float32)
    local[:, axis] = along-1024
    opposite = local.copy()
    opposite[:, 1-axis] -= 2048
    ktl = np.array(tile["tile"])
    other = np.array(tile["scene"])
    assert np.array_equal(ktl[:2], -other[:2])
    # Interpolate scene-local coordinates on the actual GLB edge segments.
    opposite[:, axis] = np.interp(along, nodes, nodes-1024)
    t = ((local+1024) @ ktl[:2]).astype("f4")
    s = ((opposite+1024) @ -other[:2]).astype("f4")
    texel = ((t*.25+.5)/513)*513-.5
    mask = error(interpolate(tile["masks"], texel), interpolate(row, s/4))
    weight = tile["top" if north else "right"][:, 3]
    assert np.all(weight == 255)
    # Scene region coordinates must coincide before any periodic projection.
    uv = error(local+ktl[2:], opposite)
    if north:
        assert tile["east"] == 761611 and tile["north"]+1024 == 580863
    assert tile["grade"] == [-723, 116.08, 10, 24]
    return len(along), error(weight, 255), mask, uv, "m", len(nodes)


def terrain_pair(a, b, key, other):
    assert a["east"] == 761611
    assert a["north"]+2048 == b["north"] and a["east"] == b["east"]
    lo, hi = partition(key, 51200), partition(other, 0)
    mask = int(np.any(lo != hi))
    # Both textures clamp. Compare real boundary RGB separately from UV phase.
    # Include the exact detail camera target as a bilinear sample, as well
    # as all 1024 texel centres. Absolute eastings from KtlReview.Traverse.
    target = {"092-091": 761616.12, "092-090": 760602.2, "092-089": 761316.28,
              "092-088": 761475.48, "092-087": 761062.68}[key]
    x = np.r_[a["east"]-1024+np.arange(1, 2048, 2), target]
    indices = (x-a["east"]+1024)/2-.5
    material = error(interpolate(a["top"][:, :3], indices),
                     interpolate(b["bottom"][:, :3], indices))
    if b["masks"] is not None:
        mask = max(mask, error(b["bottom"][:, 3], 0))
    world = np.column_stack((x, np.full_like(x, a["north"]+1024)))

    def uv(tile):
        local = (world-[tile["east"], tile["north"]]).astype("f4")
        return local*.2*np.array(tile["scale"], dtype="f4")+.5

    return len(x), material, mask, phase(uv(a), uv(b)), "period", 1025


profiles = {}
for name in ("dw678-11", "knyszyn-w"):
    north = name == "dw678-11"
    raw = edge(name, north)
    profile = np.frombuffer(base64.b64decode(raw), "u1").reshape(-1, 4).astype(float)
    nodes = {2: np.arange(0, 2049, 4)}
    for level in (0, 1, 3):
        data = edge(name, north, level)
        nodes[level] = np.array(sorted(data))
        if north:
            print("DW678", level, "raw", data.get(302), "nodes", len(data))
    profiles[name] = profile, nodes

pairs = [(f"{view}-{i}", f"092-{93-i:03}", "dw678-11" if i == 1 else f"092-{94-i:03}")
         for view in ("edge", "detail") for i in range(1, 7)]
pairs += [("090-108-seam", "090-108", "knyszyn-w"), ("092-092-seam", "092-092", "dw678-11")]
results = []
for view, key, other in pairs:
    for visit in (0, 1):
        a = load(key, visit)
        if visit:
            assert (samples/f"{key}-0.json").read_bytes() == (samples/f"{key}-1.json").read_bytes()
        # KTL meshes use a fixed 2 m boundary at every interior stride.
        # Do not manufacture four copies of the same mesh measurement.
        for lod in (range(4) if other in profiles else ["fixed"]):
            if other in profiles:
                values = scene_pair(a, other, lod)
            else:
                values = terrain_pair(a, load(other, visit), key, other)
            n, material, mask, uv, unit, nodes = values
            # One f32 interpolation round trip at 513 texels and 255 levels.
            tol_mask = .02 if other in profiles else 0
            tol_uv = 0 if unit == "m" else 2**-22
            ok = material == 0 and mask <= tol_mask and uv <= tol_uv
            results.append([view, key, other, visit, lod, nodes, n, material, 0, mask,
                            tol_mask, uv, unit, tol_uv, int(ok)])

with (samples.parent/"seams.csv").open("w", newline="") as out:
    writer = csv.writer(out)
    writer.writerow("camera,tile,neighbor,reload,lod,edge_nodes,samples,material_max,tol_material,mask_max,tol_mask,uv_max,uv_unit,tol_uv,pass".split(","))
    writer.writerows(results)
assert len(results) == 52 and all(r[-1] for r in results), [r for r in results if not r[-1]][:4]
print(len(results), "rows", sum(r[6] for r in results), "comparisons")
