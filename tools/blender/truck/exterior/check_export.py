"""Track A6 (exterior) — validate the exported TRAKT exterior FBX files against truck_exterior_manifest.json.

    blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/exterior/check_export.py -- \
        [--manifest art-source/truck/exterior/export/truck_exterior_manifest.json]

Per LOD (round trip through the FBX importer with the project axis settings): file exists; every manifest object is
present with the same triangle count and material slots; every imported mesh is declared; triangle budget
(TRI_LIMIT of a6_export.py) covers all imported meshes except declared collision hulls; every mesh
with a baked slot (Paint/Trim/Metal/Lights) has the 'Atlas' UV; pivots of the rig parts (wheels, steering knuckles,
doors, wipers, mirrors, cab) land where the manifest says, read from the RAW FBX node transforms (Unity = raw with X negated,
relative to the root; tolerance 1 mm) - Blender's FBX importer is not trusted for this; the hierarchy must be flat;
wheel pivots sit on the axle lines (rear z = 0, front z = wheelbase, height = static wheel centre). Textures: every
path exists, is a power-of-two square and has the size the manifest states. Exit code 1 on any failure.
"""
from collections import defaultdict
import json
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Vector

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", ".."))
TRI_LIMIT = {"LOD0": 140000, "LOD1": 45000, "LOD2": 17900, "LOD3": 6000}   # = a6_export.TRI_LIMIT
BAKED_MATS = ("MI_Ext_Paint", "MI_Ext_Trim", "MI_Ext_Metal", "MI_Ext_Lights")
# Wheel and steering meshes remain outside the static atlas audit. The right
# wheels and caliper intentionally reuse the corresponding left UVs (ADR 0061).
UV_REUSE_PREFIXES = ("WHEEL_", "STEER_")


def raw_fbx_globals(path):
    """Parse the binary FBX (Blender's own parser) and compose the node transforms exactly as an FBX reader does
    (Lcl Translation * PreRotation * Lcl Rotation (XYZ) * Lcl Scaling, parents via OO connections).
    -> {name: (global 4x4 in raw FBX space, parent name or None)}. Unity = raw with X negated."""
    from io_scene_fbx import parse_fbx
    root, _ver = parse_fbx.parse(path)

    def find(el, name):
        return [e for e in el.elems if e.id == name]

    def props(el):
        out = {}
        for p70 in find(el, b"Properties70"):
            for p in p70.elems:
                out[p.props[0].decode()] = p.props[4:]
        return out
    models = {}
    for e in find(root, b"Objects")[0].elems:
        if e.id == b"Model":
            models[e.props[0]] = (e.props[1].split(b"\x00")[0].decode(), props(e))
    par = {}
    for c in find(root, b"Connections")[0].elems:
        if c.props[0] == b"OO" and c.props[1] in models and c.props[2] in models:
            par[c.props[1]] = c.props[2]

    def local(pr):
        t = Vector(pr.get("Lcl Translation", (0, 0, 0)))
        r = Euler([math.radians(a) for a in pr.get("Lcl Rotation", (0, 0, 0))], "XYZ").to_matrix().to_4x4()
        q = Euler([math.radians(a) for a in pr.get("PreRotation", (0, 0, 0))], "XYZ").to_matrix().to_4x4()
        sc = pr.get("Lcl Scaling", (1, 1, 1))
        return Matrix.Translation(t) @ q @ r @ Matrix.Diagonal((*sc, 1))

    def glob(uid):
        m = local(models[uid][1])
        return glob(par[uid]) @ m if uid in par else m
    return {models[u][0]: (glob(u), models[par[u]][0] if u in par else None) for u in models}


def render_mesh_triangles(lod, objs, info, errors):
    """Inventory the imported FBX. Collision hulls have their own manifest counts."""
    triangles = {}
    for name, obj in sorted(objs.items()):
        if obj.type == "MESH":
            obj.data.calc_loop_triangles()
            triangles[name] = len(obj.data.loop_triangles)

    for name in (info["root"], *info.get("empties", {})):
        obj = objs.get(name)
        if obj is None or obj.type != "EMPTY":
            errors.append(f"{lod}: {name} missing or not an empty")

    for name, hull in info.get("collision", {}).items():
        if name in info["objects"]:
            errors.append(f"{lod}: {name} declared as both an object and a collision mesh")
            continue
        count = triangles.pop(name, None)
        if count is None:
            errors.append(f"{lod}: collision mesh {name} missing or not a mesh")
        elif count != hull["tris"]:
            errors.append(f"{lod}: collision mesh {name} has {count} tris, manifest {hull['tris']}")

    for name, count in triangles.items():
        if name not in info["objects"]:
            errors.append(f"{lod}: mesh {name} not declared in manifest ({count} tris)")
    return triangles


def uv_side(a, b, point):
    return (b[0] - a[0]) * (point[1] - a[1]) - (b[1] - a[1]) * (point[0] - a[0])


def triangle_overlap_area(first, second):
    """Clip two counterclockwise UV triangles and return the intersection area."""
    first_edges = tuple(zip(first, first[1:] + first[:1]))
    second_edges = tuple(zip(second, second[1:] + second[:1]))
    # Check separating edges before interpolation, including exact boundary
    # contact. This avoids turning a shared edge into a sliver by rounding.
    if any(max(uv_side(a, b, p) for p in points) <= 0.0
           for edges, points in ((first_edges, second), (second_edges, first)) for a, b in edges):
        return 0.0

    polygon = list(first)
    for a, b in second_edges:
        clipped = []
        prev = polygon[-1]
        prev_side = uv_side(a, b, prev)
        for point in polygon:
            side = uv_side(a, b, point)
            if (prev_side > 0.0 > side) or (side > 0.0 > prev_side):
                t = prev_side / (prev_side - side)
                clipped.append((prev[0] + t * (point[0] - prev[0]), prev[1] + t * (point[1] - prev[1])))
            if side >= 0.0:
                clipped.append(point)
            prev, prev_side = point, side
        polygon = clipped
        if len(polygon) < 3:
            return 0.0
    return abs(math.fsum(uv_side(polygon[0], a, b) for a, b in zip(polygon[1:], polygon[2:]))) / 2.0


def atlas_triangles(obj):
    """Yield triangles with their material, source face and UV island."""
    mesh = obj.data
    points = [tuple(loop.uv) for loop in mesh.uv_layers["Atlas"].data]
    materials = [slot.material.name.split(".")[0] if slot.material else "" for slot in obj.material_slots]
    face_materials = [materials[p.material_index] if materials else "" for p in mesh.polygons]
    parent = list(range(len(mesh.polygons)))

    def find(face):
        while parent[face] != face:
            parent[face] = parent[parent[face]]
            face = parent[face]
        return face

    # A continuous edge joins faces on the same baked slot. Separate mesh edges
    # or a UV seam stay separate, even when individual UV corners coincide.
    edge_faces = {}
    for face, mat in zip(mesh.polygons, face_materials):
        if mat not in BAKED_MATS:
            continue
        loops = list(face.loop_indices)
        for i, j in zip(loops, loops[1:] + loops[:1]):
            loop = mesh.loops[i]
            uv_edge = (points[i], points[j])
            if loop.vertex_index > mesh.loops[j].vertex_index:
                uv_edge = uv_edge[::-1]
            key = (mat, loop.edge_index, uv_edge)
            other = edge_faces.setdefault(key, face.index)
            parent[find(face.index)] = find(other)

    mesh.calc_loop_triangles()
    for triangle in mesh.loop_triangles:
        face = triangle.polygon_index
        mat = face_materials[face]
        if mat not in BAKED_MATS:
            continue
        uv = tuple(points[i] for i in triangle.loops)
        orientation = uv_side(*uv)
        if orientation:
            yield mat, (obj.name, face), (obj.name, find(face)), uv if orientation > 0.0 else uv[::-1]


def uv_overlaps(objs):
    """Positive overlap between Atlas islands, in UV² per material and face pair."""
    triangles = defaultdict(list)
    for obj in objs:
        if obj.type != "MESH" or obj.name.startswith(UV_REUSE_PREFIXES) or "Atlas" not in obj.data.uv_layers:
            continue
        for mat, face, island, uv in atlas_triangles(obj):
            xs, ys = zip(*uv)
            triangles[mat].append((min(xs), max(xs), min(ys), max(ys), face, island, uv))

    overlaps = defaultdict(lambda: defaultdict(float))
    for mat, entries in triangles.items():
        active = []
        for xmin, xmax, ymin, ymax, face, island, uv in sorted(entries):
            active = [entry for entry in active if entry[0] > xmin]
            for _, low, high, other_face, other_island, other_uv in active:
                if island == other_island or ymin >= high or ymax <= low:
                    continue
                area = triangle_overlap_area(uv, other_uv)
                if area > 0.0:
                    pair = (face, other_face) if face < other_face else (other_face, face)
                    overlaps[mat][pair] += area
            active.append((xmax, ymin, ymax, face, island, uv))
    return overlaps


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    man = argv[argv.index("--manifest") + 1] if "--manifest" in argv else os.path.join(
        REPO, "art-source", "truck", "exterior", "export", "truck_exterior_manifest.json")
    m = json.load(open(man, encoding="utf-8"))
    wb = -m["origin"]["a2_frame"][1]
    errors, notes = [], []
    for lod, info in sorted(m["lods"].items()):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path = os.path.join(REPO, info["file"])
        if not os.path.exists(path):
            errors.append(f"{lod}: missing {info['file']}")
            continue
        bpy.ops.import_scene.fbx(filepath=path)     # default axes: raw FBX (Y up) -> Blender (x, -z, y)
        bpy.context.view_layer.update()
        objs = {o.name: o for o in bpy.data.objects}
        triangles = render_mesh_triangles(lod, objs, info, errors)
        total = sum(triangles.values())
        raw = raw_fbx_globals(path)
        if info["root"] not in raw:
            errors.append(f"{lod}: root {info['root']} missing")
            continue
        for name, oi in info["objects"].items():
            o = objs.get(name)
            if o is None:
                errors.append(f"{lod}: object {name} missing")
                continue
            if o.type == "MESH":
                me = o.data
                n = triangles[name]
                if n != oi["tris"]:
                    errors.append(f"{lod}: {name} has {n} tris, manifest {oi['tris']}")
                mats = [s.material.name.split(".")[0] for s in o.material_slots if s.material]
                if sorted(mats) != sorted(oi["materials"]):
                    errors.append(f"{lod}: {name} materials {mats} != manifest {oi['materials']}")
                if any(x in BAKED_MATS for x in mats) and "Atlas" not in me.uv_layers:
                    errors.append(f"{lod}: {name} has a baked slot but no 'Atlas' UV")
            elif o.type != "EMPTY" or oi["tris"] != 0:
                errors.append(f"{lod}: {name} expected a mesh or a zero-triangle empty, found {o.type}")
            u = oi["pivot_unity_vehicle"]
            g, par = raw.get(name, (None, None))
            if g is None:
                errors.append(f"{lod}: {name} not in the raw FBX node list")
                continue
            if par != info["root"]:
                errors.append(f"{lod}: {name} FBX parent {par}, expected the root (flat hierarchy)")
            t, r0 = g.translation, raw[info["root"]][0].translation
            got = (-(t.x - r0.x), t.y - r0.y, t.z - r0.z)
            d = max(abs(got[i] - u[i]) for i in range(3))
            if d > 0.001:
                errors.append(f"{lod}: {name} pivot (Unity, raw FBX) {tuple(round(c, 4) for c in got)} != manifest "
                              f"{u} ({d:.4f} m)")
            role = oi["role"]
            if role.startswith("WHEEL_"):
                zr = 0.0 if role[6] == "R" else wb
                if abs(u[2] - zr) > 0.002 or abs(u[1] - 0.5) > 0.03:
                    errors.append(f"{lod}: {name} pivot {u} not on the {'rear' if zr == 0 else 'front'} axle")
        overlaps = uv_overlaps([o for o in objs.values() if o.name in info["objects"]])
        for mat, pairs in sorted(overlaps.items()):
            (first, second), area = max(pairs.items(), key=lambda pair: pair[1])
            errors.append(f"{lod}: Atlas UV islands overlap in {mat}: {len(pairs)} face pairs, "
                          f"largest intersection {area:.9g} UV^2 ({first[0]} face {first[1]} / "
                          f"{second[0]} face {second[1]})")
        if total > TRI_LIMIT.get(lod, 1e9):
            errors.append(f"{lod}: {total} tris > budget {TRI_LIMIT[lod]}")
        if total != info["tris_total"]:
            errors.append(f"{lod}: total {total} != manifest {info['tris_total']}")
        notes.append(f"{lod}: {total} tris, {len(triangles)} meshes outside collision")
    # Wheel geometry per LOD vs LOD0 (REVIEW r5 R-W1, ADR 0039): collapse decimation pushed the B2.1 LOD2 tyres to
    # r 0.638 m (LOD0 0.538) -> shredded wheels on every Low device. Radius within +-2 %, width 75-105 % (hub dropped at LOD2).
    lod0w = {oi["role"]: oi for oi in m["lods"]["LOD0"]["objects"].values() if oi["role"].startswith("WHEEL_")}
    for lod, info in sorted(m["lods"].items()):
        for name, oi in info["objects"].items():
            ref = lod0w.get(oi["role"])
            if ref is None or "tyre_outer_radius_m" not in oi:
                continue
            r0, r = ref["tyre_outer_radius_m"], oi["tyre_outer_radius_m"]
            if abs(r / r0 - 1) > 0.02:
                errors.append(f"{lod}: {name} tyre radius {r} m vs LOD0 {r0} m (> 2 %, broken decimation)")
            w0, w = ref["width_m"], oi["width_m"]
            if w > 1.05 * w0 or w < 0.75 * w0:   # LOD2 drops hub / nuts (front width -18 % by design)
                errors.append(f"{lod}: {name} width {w} m vs LOD0 {w0} m (outside 75-105 %)")
    for slot, kinds in m["textures"].items():
        for kind, tiers in kinds.items():
            for tier, t in tiers.items():
                p = os.path.join(REPO, t["path"])
                if not os.path.exists(p):
                    errors.append(f"texture missing: {t['path']}")
                    continue
                im = bpy.data.images.load(p)
                w, h = im.size
                if w != h or w & (w - 1) or w != t["size"]:
                    errors.append(f"texture {t['path']}: {w}x{h}, manifest {t['size']} (need pow2 square)")
                bpy.data.images.remove(im)
    for n in notes:
        print("CHECK", n)
    for e in errors:
        print("ERROR", e)
    print("EXTERIOR EXPORT CHECK:", "PASS" if not errors else f"FAIL ({len(errors)})")
    sys.exit(1 if errors else 0)


if __name__ == "__main__":
    main()
