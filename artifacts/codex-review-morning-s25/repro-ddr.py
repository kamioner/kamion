from types import SimpleNamespace
from pathlib import Path
import sys

import numpy as np
from shapely.geometry import box

sys.path.insert(0, str(Path.cwd() / "tools/worldgen"))
from streetscape import paved
from terrain_mesh.chunks import sample_surface

hf = SimpleNamespace(x0=0.0, y1=16.0)
ground = np.full((17, 17), 0.72)
ground[8:11, 8] = 0.20
path = box(2, 8, 14, 10)
neighbor = box(2, 6, 14, 7.7)
meshes = {}

def add(layer, mat, vertices, uv, triangles, **kwargs):
    meshes.setdefault(mat, []).append(vertices[triangles])

paved._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": path, "mat": "cycle_asphalt"},
             np.ones_like(ground), hf, ground=ground, occupied=path.union(neighbor))

mat = paved.CYCLE_EDGE_WALL_MAT
wall = np.concatenate(meshes[mat])
wall = wall[(wall[:, :, 1].max(axis=1) <= 8) &
            (wall[:, :, 0].min(axis=1) < 8) & (wall[:, :, 0].max(axis=1) > 8)]
assert len(wall) == 2, wall
edges = np.roll(wall, -1, axis=1)
crosses = (wall[:, :, 0] - 8) * (edges[:, :, 0] - 8) < 0
a, b = wall[crosses], edges[crosses]
q = a + ((8 - a[:, 0]) / (b[:, 0] - a[:, 0]))[:, None] * (b - a)
floor = float(sample_surface(ground, hf.x0, hf.y1, 8, q[0, 1], band="fine"))
wall_bottom = float(q[:, 2].min())
gap = wall_bottom - floor
print(f"wall span x={wall[:,:,0].min():.3f}..{wall[:,:,0].max():.3f} m")
print(f"x=8: wall bottom={wall_bottom:.3f} m, terrain={floor:.3f} m, gap={gap:.3f} m")
assert gap > 0.30
