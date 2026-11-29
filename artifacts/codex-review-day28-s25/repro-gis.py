from pathlib import Path
import sys

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
from streetscape.props import lamp_heritage
from streetscape.signs_route import parse_traffic_sign


cases = [
    ("PL:B-16[3.7]", {}),
    ("PL:B-16[3,7];PL:A-7", {}),
    ("PL:B-16", {"maxheight": "3,7 m"}),
    ("PL:B-16[3.7 t]", {}),
    ("PL:B-33[40 m]", {}),
]
for label, tags in cases:
    print(f"{label} {tags}: {parse_traffic_sign(label, tags)}")
assert parse_traffic_sign("PL:B-16[3,7];PL:A-7") == ["A-7"]
assert parse_traffic_sign("PL:B-33[40 m]") == ["B-33_40"]

lod0, _, _ = lamp_heritage()
vertex_blocks, triangle_blocks, _ = lod0.prims["fence_anthracite"]
count = {"negative y": [0, 0], "positive y": [0, 0]}
offset = 0
for vertices, triangles in zip(vertex_blocks, triangle_blocks):
    x, y, z = vertices[0]
    if len(vertices) == 7 and np.isclose(abs(x), 0.008) and np.isclose(abs(y), 0.35) and np.isclose(z, 3.57):
        tri = vertices[triangles - offset]
        normals = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
        totals = count["positive y" if y > 0 else "negative y"]
        totals[0] += int(np.count_nonzero(normals[:, 0] * x > 0))
        totals[1] += len(normals)
    offset += len(vertices)

for side, (outside, total) in count.items():
    print(f"Heritage medallion, {side}: {outside}/{total} outward triangles")
assert count == {"negative y": [0, 12], "positive y": [12, 12]}
