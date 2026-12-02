"""Hard-surface mesh assembly and GLB export for surveyed hero landmarks."""
from collections import defaultdict
import hashlib
import json
from pathlib import Path
import sys

import numpy as np
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

REPO = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(REPO / "tools/worldgen"))
from terrain_mesh.gltf import GLB
from streetscape.materials import M


class SurfaceMesh:
    """Hard surfaces with face normals and UVs in metres in the face plane."""

    def __init__(self):
        self.parts = defaultdict(list)

    def face(self, pts, mat, *, normal=None, u=None, smooth_center=None, vertex_normal=None, uv1=None):
        pts = [Vector(p) for p in pts]
        triangles = tessellate_polygon([pts])
        if not triangles:
            return
        if normal is None:
            normal = sum((p.cross(q) for p, q in zip(pts, pts[1:] + pts[:1])), Vector()).normalized()
        else:
            normal = Vector(normal).normalized()
        if u is None:
            u = Vector((0, 0, 1)).cross(normal)
            if u.length < 0.01:
                u = Vector((1, 0, 0))
        u = Vector(u).normalized()
        v = normal.cross(u).normalized()
        for tri in triangles:
            a, b, c = (pts[i] for i in tri)
            area = (b - a).cross(c - a)
            if area.length < 1e-5:
                continue
            if area.dot(normal) < 0:
                b, c = c, b
            self.parts[mat].append((a, b, c, normal, u, v, smooth_center, vertex_normal, uv1))

    def prism(self, ring, lo, hi, mat):
        low = [(x, y, lo) for x, y in ring]
        top = [(x, y, hi) for x, y in ring]
        self.extrude(low, top, mat)

    def extrude(self, a, b, mat):
        n = len(a)
        self.face(a[::-1], mat)
        self.face(b, mat)
        for i in range(n):
            j = (i + 1) % n
            self.face([a[i], a[j], b[j], b[i]], mat)

    def primitives(self, anchor):
        for mat, parts in sorted(self.parts.items()):
            vs, ns, uvs, secondary = [], [], [], []
            has_uv1 = any(part[-1] is not None for part in parts)
            for a, b, c, n, u, v, smooth_center, vertex_normal, uv1 in parts:
                for p in (a, b, c):
                    relative = p - anchor
                    vs.append(relative)
                    if vertex_normal is not None:
                        ns.append(vertex_normal(p))
                    else:
                        ns.append(n if smooth_center is None else (p - smooth_center).normalized())
                    uvs.append((relative.dot(u), p.dot(v) if abs(n.z) < 0.01 else relative.dot(v)))
                    if has_uv1:
                        secondary.append(uv1(p) if uv1 is not None else (0, 0))
            yield {"mat": mat, "V": np.array(vs), "N": np.array(ns),
                   "UV": np.array(uvs), "T": np.arange(len(vs)).reshape(-1, 3),
                   **({"UV1": np.array(secondary)} if has_uv1 else {})}


def rotate_horizontal(primitives, rotation):
    for primitive in primitives:
        primitive["V"][:, :2] = primitive["V"][:, :2] @ rotation
        primitive["N"][:, :2] = primitive["N"][:, :2] @ rotation


def export_landmark(directory, asset, dims, lods, limits, extra_meta=None):
    prototype = "landmark_" + asset
    glb = GLB(M)
    tris, materials = [], set()
    for level, (primitives, limit) in enumerate(zip(lods, limits, strict=True)):
        count = sum(len(p["T"]) for p in primitives)
        print(f"{asset} LOD{level}: {count}/{limit}", flush=True)
        if not 0 < count <= limit:
            raise ValueError(f"{asset} LOD{level} exceeds its triangle budget")
        glb.add_mesh(prototype + (f".lod{level}" if level else ""), primitives)
        tris.append(count)
        materials.update(p["mat"] for p in primitives)
    payload = glb.bytes({"asset": asset})
    meta = {
        "prototype": prototype,
        "glb_sha256": hashlib.sha256(payload).hexdigest(),
        "dims_sha256": hashlib.sha256(json.dumps(dims, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
        "tris": tris,
        "materials": sorted(materials),
        **(extra_meta or {}),
    }
    (directory / f"{asset}.glb").write_bytes(payload)
    (directory / f"{asset}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")
