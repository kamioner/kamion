"""Verify KTLS tile export: determinism, budget <= 2 MB, valid contours, graph widths, KTLR regression."""
import hashlib
import json
import struct
import sys
from pathlib import Path

import numpy as np
from shapely import Polygon

sys.path.insert(0, "tools/worldgen")
sys.path.insert(0, "tools/worldgen/ktl")
from inlets import resolve_width_cm
from lab_profile import ground_mask, upgrade

p = Path(sys.argv[1])
r = Path("Data/Regions/knyszyn-w")
base = (p / "base.ktl").read_bytes()
data = (p / "detail.ktl").read_bytes()
graph = json.loads((r / "roads.graph.json").read_bytes())
src = json.loads((r / "generated/streetscape_sources.json").read_bytes())

# 1. Verify KTLS determinism & budget
rebuilt = upgrade(base, graph, src, detailed=True, inlets=True)[0]
assert data == rebuilt, "KTLS export not deterministic"
assert data[:4] == b"KTLS", f"unexpected magic {data[:4]!r}"
assert len(data) <= 2_000_000, f"KTLS exceeds 2 MB budget: {len(data)}"

# 2. Verify KTLR backward compatibility (exact SHA-256 of codex-ktl-jakosc3-s25)
legacy_ktlr = upgrade(base, graph, src, detailed=True, inlets=False)[0]
legacy_sha = hashlib.sha256(legacy_ktlr).hexdigest()
assert legacy_ktlr[:4] == b"KTLR"
assert legacy_sha == "ba695506e2936302048a7ff149915997f3f1e8cd751c2fb4124fb859d0e8d27a", f"KTLR regression: {legacy_sha}"

# 3. Parse KTLS edges & assert graph widths
a = b = 8
edges = sorted(graph["edges"], key=lambda e: e["id"])
width_diffs = 0
for edge in edges:
    flags = data[b]
    b += 1
    base_n = struct.unpack_from("<H", base, a + 6)[0]
    base_w = struct.unpack_from("<H", base, a + 4)[0]
    if (flags & 3) == 1:
        phase = struct.unpack_from("<H", data, b)[0]
        assert phase < 1200
        b += 2
    got_w = struct.unpack_from("<H", data, b + 4)[0]
    exp_w = resolve_width_cm(edge)
    assert got_w == exp_w, f"{edge['id']}: width {got_w} != {exp_w}"
    if got_w != base_w:
        width_diffs += 1
    cnt = struct.unpack_from("<H", data, b + 6)[0]
    assert cnt >= 2, f"{edge['id']}: trimmed count {cnt} < 2"
    a += 8 + 6 * base_n
    b += 8 + 6 * cnt


def read16():
    global b
    v = struct.unpack_from("<H", data, b)[0]
    b += 2
    return v


def read_poly():
    global b
    rc = read16()
    rings = []
    for _ in range(rc):
        n = read16()
        assert n >= 3
        ring = []
        for _ in range(n):
            ring.append(struct.unpack_from("<ii", data, b))
            b += 10
        rings.append(ring)
    poly = Polygon(rings[0], rings[1:])
    assert poly.is_valid and poly.area > 0, f"invalid polygon area={poly.area}"
    return poly, rc


j_count = read16()
j_areas = []
for _ in range(j_count):
    poly, _ = read_poly()
    j_areas.append(poly.area * 1e-4)

i_count = read16()
i_areas = []
for _ in range(i_count):
    poly, rc = read_poly()
    assert rc == 2
    i_areas.append(poly.area * 1e-4)

c_count = read16()
c_areas = []
for _ in range(c_count):
    poly, rc = read_poly()
    assert rc == 1
    c_areas.append(poly.area * 1e-4)

d_count = read16()
for _ in range(d_count):
    assert read16() == 1 and read16() == 4
    b += 40

n = struct.unpack_from("<I", data, b)[0]
b += 4
assert n == 897 ** 2
cover = np.frombuffer(ground_mask(graph, src), np.uint8).reshape(1025, 1025)
raw = np.frombuffer(data[b:b + n], np.uint8).reshape(897, 897)
expected = np.choose(cover[::-8, ::8] >> 6, [100, 0, 255, 100])
assert np.mean(abs(raw[::7, ::7] - expected)) < np.mean(abs(raw[::-7, ::7] - expected))
b += n

# Verify shared NMT seams and bounds
nodes = []
for i in range(1024):
    assert base[a] == data[b]
    step = data[b]
    for y in range(0, 65, step):
        for x in range(0, 65, step):
            k = (i % 32 * 64 + x, i // 32 * 64 + y)
            h = struct.unpack_from("<H", data, b + 1)[0]
            orig = struct.unpack_from("<H", base, a + 1)[0]
            assert 0 <= orig - h <= 48 and (orig == h or not set(k) & {0, 2048})
            nodes.append((k, h))
            a += 2
            b += 2
    a += 1
    b += 1

seen = {}
for i, (k, h) in enumerate(nodes):
    pair = (h, data[b + i])
    assert seen.setdefault(k, pair) == pair
assert data[b + len(nodes):] == base[a:]

sha = hashlib.sha256(data).hexdigest()
print(f"SHA256={sha}")
print(f"bytes={len(data)} headroom={2_000_000 - len(data)} magic={data[:4].decode()}")
print(f"edges={len(edges)} width_updated={width_diffs}")
print(f"junctions={j_count} total_j_area_m2={sum(j_areas):.2f}")
print(f"islands={i_count} curb_ring_area_m2={sum(i_areas):.2f}")
print(f"inlet_curbs={c_count} total_curb_area_m2={sum(c_areas):.2f}")
print(f"dash_parts={d_count} samples={len(nodes)} shared_checked={len(nodes) - len(seen)}")
print(f"KTLR_legacy_sha256={legacy_sha}")
print("PASS deterministic, KTLR-compat, budget<=2MB, graph widths, valid contours, seams, tail bytes")
