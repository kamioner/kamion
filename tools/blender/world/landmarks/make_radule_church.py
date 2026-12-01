"""Build the Radule church and render its near/far silhouette in Blender 4.2.

blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_radule_church.py -- --qa artifacts/codex-hero-raduly-s25/blender

GUGiK LoD2 is the envelope. Dimensions of facade elements are WORKING_VALUE and
are derived from observations listed in the asset's reference register.
"""
from __future__ import annotations

import argparse
from collections import defaultdict
import hashlib
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

REPO = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(REPO / "tools/worldgen"))
from terrain_mesh.gltf import GLB
from streetscape.materials import M

ASSET = "radule_church"
PROTOTYPE = "landmark_" + ASSET
SOURCE = REPO / "art-source/world/landmarks" / ASSET
WALL, BASE, ROOF, GLASS, METAL = (
    "radule_lime", "plinth_grey", "radule_sheet", "glass", "hall_flashing",
)
TRIM = "radule_ochre"
PATINA = "radule_patina"
LANTERN_GLASS = "radule_lantern_glass"
BRICK = "chimney_brick"
LIMITS = (15000, 3000)


class SurfaceMesh:
    """Hard surfaces with face normals and UVs in metres in the face plane."""

    def __init__(self):
        self.parts = defaultdict(list)

    def face(self, pts, mat, *, normal=None, u=None, smooth_center=None, vertex_normal=None):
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
            self.parts[mat].append((a, b, c, normal, u, v, smooth_center, vertex_normal))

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
            vs, ns, uvs = [], [], []
            for a, b, c, n, u, v, smooth_center, vertex_normal in parts:
                for p in (a, b, c):
                    relative = p - anchor
                    vs.append(relative)
                    if vertex_normal is not None:
                        ns.append(vertex_normal(p))
                    else:
                        ns.append(n if smooth_center is None else (p - smooth_center).normalized())
                    uvs.append((relative.dot(u), p.dot(v) if abs(n.z) < 0.01 else relative.dot(v)))
            yield {"mat": mat, "V": np.array(vs), "N": np.array(ns),
                   "UV": np.array(uvs), "T": np.arange(len(vs)).reshape(-1, 3)}


def clip(ring, axis, threshold, sign):
    """Clip a planar ring to one side of an axis-aligned line."""
    result = []
    for a, b in zip(ring, ring[1:] + ring[:1]):
        da = (a[axis] - threshold) * sign
        db = (b[axis] - threshold) * sign
        if da >= 0:
            result.append(a)
        if da * db < 0:
            result.append(a.lerp(b, da / (da - db)))
    return result


def facade(mesh, raw, openings, base_depth, fine, *, lantern=False):
    pts = [Vector((x, y, -base_depth if z == 0 else z)) for x, y, z in raw[:-1]]
    n = sum((p.cross(q) for p, q in zip(pts, pts[1:] + pts[:1])), Vector()).normalized()
    u = Vector((0, 0, 1)).cross(n).normalized()
    a = min(pts, key=lambda p: p.dot(u))
    ring = [Vector(((p - a).dot(u), p.z)) for p in pts]

    def project(p, depth):
        return Vector((a.x, a.y, 0)) + p.x * u + Vector((0, 0, p.y)) + depth * n

    def panel(poly, mat):
        if len(poly) >= 3:
            mesh.face([project(p, 0) for p in poly], mat, normal=n, u=u)

    def band(poly):
        if base_depth:
            panel(clip(poly, 1, 0.62, -1), BASE)
            poly = clip(poly, 1, 0.62, 1)
        if base_depth and fine:
            panel(clip(poly, 1, 2.61, -1), WALL)
            poly = clip(poly, 1, 2.61, 1)
            panel(clip(poly, 1, 2.86, -1), TRIM)
            poly = clip(poly, 1, 2.86, 1)
        panel(poly, WALL)

    for x0, x1, z0, z1 in openings:
        border = 0.11 if lantern else 0.13
        x0, x1, z0, z1 = x0 - border, x1 + border, z0 - border, z1 + border
        band(clip(ring, 0, x0, -1))
        strip = clip(clip(ring, 0, x0, 1), 0, x1, -1)
        band(clip(strip, 1, z0, -1))
        band(clip(strip, 1, z1, 1))
        if strip and min(p.y for p in strip) < z1 < max(p.y for p in strip):
            boundary = [Vector(p) for p in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))]
            inner = [Vector(p) for p in ((x0 + border, z0 + border), (x1 - border, z0 + border),
                                        (x1 - border, z1 - border), (x0 + border, z1 - border))]
            outer = [project(p, 0) for p in boundary]
            rim = [project(p, 0) for p in inner]
            inset = [project(p, -0.19) for p in inner]
            mesh.face(inset, LANTERN_GLASS if lantern and fine else GLASS, normal=n, u=u)
            for i in range(4):
                j = (i + 1) % 4
                mesh.face([outer[i], outer[j], rim[j], rim[i]], TRIM, normal=n, u=u)
                mesh.face([rim[j], rim[i], inset[i], inset[j]], TRIM)
            if lantern and fine:
                xc, zc = (x0 + x1) / 2, (z0 + z1) / 2
                half = 0.046
                for lo, hi, bottom, top in (
                    (xc - half, xc + half, z0 + border, z1 - border),
                    (x0 + border, xc - half, zc - half, zc + half),
                    (xc + half, x1 - border, zc - half, zc + half),
                ):
                    bar = [project(Vector(p), -0.16) for p in
                           ((lo, bottom), (hi, bottom), (hi, top), (lo, top))]
                    mesh.face(bar, TRIM, normal=n, u=u)
        ring = clip(ring, 0, x1, 1)
    band(ring)


def bell_tower(mesh, settings, fine):
    a = Vector(settings["base_en"])
    v = Vector(settings["outward_en"]).normalized()
    u = Vector((v.y, -v.x))
    gap = settings["gap_m"]
    top = settings["height_m"]

    def point(x, y, z):
        p = a + x * u + y * v
        return p.x, p.y, z

    # Deep opposing piers with a recessed bell bay and tapered upper ribs.
    side = [(-1.72, -1.5), (1.55, -1.5), (1.55, 21.3), (0.25, 21.3),
            (0.25, 23.45), (1.55, 23.45), (1.55, 26.05), (-1.72, 26.05)]
    outer = gap / 2 + 0.46
    for x0, x1 in ((-outer, -gap / 2), (gap / 2, outer)):
        mesh.extrude([point(x0, y, z) for y, z in side],
                     [point(x1, y, z) for y, z in side], WALL)
    base = settings["rib_depth_en_m"]
    mid = settings["rib_mid_depth_en_m"]
    tip = settings["rib_top_depth_en_m"]
    lower_z, mid_z = 26.03, 28.1
    tip_inner, tip_outer = 0.44, 0.71
    blade = [(outer, lower_z, base), (gap / 2, lower_z, base), (0.69, mid_z, mid),
             (tip_inner, top, tip), (tip_outer, top, tip), (1.05, mid_z, mid)]
    for sign in (-1, 1):
        profile = blade[::sign]
        mesh.extrude([point(sign * x, rear, z) for x, z, (rear, _) in profile],
                     [point(sign * x, front, z) for x, z, (_, front) in profile], WALL)
        if fine:
            coping = [point(x, y, z + 0.025) for x, y, z in
                      ((sign * tip_inner, tip[0], top), (sign * tip_outer, tip[0], top),
                       (sign * tip_outer, tip[1], top), (sign * tip_inner, tip[1], top))]
            mesh.face(coping, METAL, normal=(0, 0, 1))

    def beam(x0, x1, y0, y1, lo, hi, mat):
        ring = [point(x, y, 0)[:2] for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
        mesh.prism(ring, lo, hi, mat)

    for z in ((4.4, 10.1, 16.0, 21.1, 23.65) if fine else (16.0, 21.1, 23.65)):
        beam(-gap / 2, gap / 2, -0.85, settings["tie_front_m"], z - 0.24, z, WALL)
    beam(-gap / 2, gap / 2, 0.13, 0.39, 25.82, 26.06, BASE)
    beam(-0.085, 0.085, 0.48, 0.65, 26.06, top - 0.31, METAL)
    beam(-0.431, 0.431, 0.48, 0.65, top - 1.30, top - 1.13, METAL)

    # The simple metal bell profile is visible through the bay at close range.
    if fine:
        levels = ((21.45, 0.42), (21.56, 0.43), (21.79, 0.32),
                  (22.16, 0.23), (22.28, 0.14))
        rings = [[point(r * math.cos(k * math.tau / 12), -0.46 + r * math.sin(k * math.tau / 12), z)
                  for k in range(12)] for z, r in levels]
        mesh.face(rings[0][::-1], METAL)
        mesh.face(rings[-1], METAL)
        for lo, hi in zip(rings, rings[1:]):
            for k in range(12):
                j = (k + 1) % 12
                mesh.face([lo[k], lo[j], hi[j], hi[k]], METAL)


def lantern_roof(mesh, roofs, settings):
    # LoD2 gives six sectors with shared corners and intermediate survey
    # vertices along some eaves. Order the corners once, then fold a continuous rim.
    centre = Vector(roofs[0][0])
    corners = {tuple(p) for sector in roofs for p in sector[1:-1]
               if (Vector(p[:2]) - centre.xy).length > settings["corner_min_radius_m"]}
    if len(corners) != 6:
        raise ValueError(f"Expected six lantern corners, found {len(corners)}")
    corners = sorted(map(Vector, corners), key=lambda p: math.atan2(p.y - centre.y, p.x - centre.x))
    crest = Vector((*centre.xy, settings["crest_m"]))
    rim = []
    for a, b in zip(corners, corners[1:] + corners[:1]):
        outward = (a.xy - centre.xy).normalized() * settings["overhang_m"]
        rim.append(Vector((a.x + outward.x, a.y + outward.y, settings["tip_m"])))
        middle = (a + b) / 2
        rim.append(Vector((middle.x, middle.y, settings["valley_m"])))
    metal_depth = Vector((0, 0, 0.06))
    for a, b in zip(rim, rim[1:] + rim[:1]):
        mesh.face([crest, a, b], PATINA)
        mesh.face([crest - metal_depth, b - metal_depth, a - metal_depth], PATINA)
        mesh.face([a, a - metal_depth, b - metal_depth, b], PATINA)
    return centre.xy


def crown(mesh, centre, fine):
    # Open crown above the folded eaves, with small alternating finials.
    x, y = centre
    sides = 12 if fine else 6
    ring = [Vector((x + 0.64 * math.cos(k * math.tau / sides), y + 0.64 * math.sin(k * math.tau / sides)))
            for k in range(sides)]
    inner = [Vector((x, y)).lerp(p, 0.86) for p in ring]
    for a, b, d, c in zip(ring, ring[1:] + ring[:1], inner[1:] + inner[:1], inner):
        mesh.prism([a, b, d, c], 25.00, 25.10, TRIM)
    for k in range(0, sides, 2 if fine else 1):
        a, b = ring[k]
        radial = (ring[k] - Vector((x, y))).normalized()
        tangent = Vector((-radial.y, radial.x)) * 0.045
        foot = Vector((x, y)) + radial * 0.065
        mesh.extrude([(*(foot - tangent), 24.61), (*(ring[k] - tangent), 25.02),
                      (*(ring[k] + tangent), 25.02), (*(foot + tangent), 24.61)],
                     [(*(foot - tangent), 24.68), (*(ring[k] - tangent), 25.10),
                      (*(ring[k] + tangent), 25.10), (*(foot + tangent), 24.68)], TRIM)
        mesh.prism([(a - 0.045, b - 0.045), (a + 0.045, b - 0.045),
                    (a + 0.045, b + 0.045), (a - 0.045, b + 0.045)], 25.04, 25.62, TRIM)
    mesh.prism([(x - 0.07, y - 0.06), (x + 0.07, y - 0.06),
                (x + 0.07, y + 0.06), (x - 0.07, y + 0.06)], 24.58, 26.02, TRIM)


def align_roof_edge(ring, adjustment):
    vertex = adjustment["survey_vertex"]
    return [(*p[:2], adjustment["height_m"]) if p == vertex else p for p in ring]


def build(data, dims, fine, blockout=False):
    mesh = SurfaceMesh()
    detail = dims["authored_overrides"]
    edge = detail["roof_edge_adjustment"]
    depth = dims["min_plinth_depth_m"]
    for i, wall in enumerate(data["walls"]):
        centre = detail["window_centres_m"].get(str(i))
        lantern = i in (5, 6, 7, 13, 15, 16)
        if blockout:
            openings = []
        elif centre is not None:
            # Three stepped lancets, modelled as real reveals on both road-facing walls.
            width = 0.38 if fine else 0.49
            windows = detail["lancets"]
            openings = [(centre + j * 0.75 - width / 2, centre + j * 0.75 + width / 2,
                         windows["sill_m"], windows["head_m"] - windows["head_step_m"] * j)
                        for j in (-1, 0, 1)]
        elif lantern:
            openings = [(0.56, 2.35, 20.89, 22.95)]
        elif fine and str(i) in detail["annex_windows_m"]:
            openings = detail["annex_windows_m"][str(i)]
        else:
            openings = []
        facade(mesh, wall if blockout else align_roof_edge(wall, edge), openings,
               depth if any(p[2] == 0 for p in wall) else 0, fine, lantern=lantern)
    for i, roof in enumerate(data["roofs"]):
        if i >= 23 and not blockout:
            continue
        pts = roof[:-1] if blockout else align_roof_edge(roof[:-1], edge)
        normal = sum((Vector(p).cross(Vector(q)) for p, q in zip(pts, pts[1:] + pts[:1])), Vector())
        if normal.z < 0:
            normal.negate()
        u = Vector((0, 0, 1)).cross(normal)
        mesh.face(pts, METAL if i >= 23 else ROOF, normal=normal,
                  u=u if u.length > 0.01 else (1, 0, 0))
    if not blockout:
        bell_tower(mesh, detail["bell_tower"], fine)
        centre = lantern_roof(mesh, data["roofs"][23:], detail["lantern_eaves"])
        crown(mesh, centre, fine)
        x, y = detail["chimney_en"]
        square = [(x - 0.46, y - 0.46), (x + 0.46, y - 0.46), (x + 0.46, y + 0.46), (x - 0.46, y + 0.46)]
        height = detail["chimney_height_m"]
        mesh.prism(square, 6.2, height, BRICK)
        cap = [(x + (a - x) * 1.16, y + (b - y) * 1.16) for a, b in square]
        mesh.prism(cap, height - 0.17, height + 0.06, METAL)
    return list(mesh.primitives(Vector((*dims["axis"]["origin_en"], 0))))


def preview_object(name, primitives):
    vertices, faces, mat_slots, uvs = [], [], [], []
    mesh = bpy.data.meshes.new(name)
    for p in primitives:
        mat = bpy.data.materials.get(p["mat"])
        if mat is None:
            spec = M[p["mat"]]
            mat = bpy.data.materials.new(p["mat"])
            mat.diffuse_color = (*spec["color"], 1)
            mat.use_nodes = True
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value = mat.diffuse_color
            bsdf.inputs["Roughness"].default_value = spec["rough"]
            bsdf.inputs["Metallic"].default_value = spec.get("metal", 0)
            apply_preview_maps(mat, spec, bsdf, spec.get("set_tile_m"))
        mat_slots.extend([len(mesh.materials)] * len(p["T"]))
        mesh.materials.append(mat)
        faces.extend(p["T"] + len(vertices))
        vertices.extend(p["V"])
        uvs.extend(p["UV"])
    mesh.from_pydata(vertices, [], faces)
    uv_layer = mesh.uv_layers.new()
    for poly, mat in zip(mesh.polygons, mat_slots):
        poly.material_index = mat
        for loop_index in poly.loop_indices:
            uv_layer.data[loop_index].uv = uvs[mesh.loops[loop_index].vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def apply_preview_maps(material, spec, bsdf, tile_m=None):
    """Preview shared world bakes with the same metre UVs used by the importer."""
    name = spec.get("texture_set")
    if not name:
        return
    directory = REPO / "art-source/world/materials" / name / "High"
    base = directory / f"T_{name}_BaseColor.png"
    normal = directory / f"T_{name}_Normal.png"
    mask = directory / f"T_{name}_MaskMap.png"
    if not all(p.is_file() for p in (base, normal, mask)):
        return
    nodes, links = material.node_tree.nodes, material.node_tree.links
    uv = nodes.new("ShaderNodeTexCoord")
    scale = nodes.new("ShaderNodeVectorMath")
    if tile_m:
        scale.operation = "MULTIPLY"
        scale.inputs[1].default_value = (1 / tile_m[0], 1 / tile_m[1], 1)
    else:
        scale.operation = "SCALE"
        scale.inputs["Scale"].default_value = 0.5 if spec.get("set_tile") else 0.25
    links.new(uv.outputs["UV"], scale.inputs[0])

    def texture(path, colorspace):
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(path), check_existing=True)
        tex.image.colorspace_settings.name = colorspace
        links.new(scale.outputs["Vector"], tex.inputs["Vector"])
        return tex

    tint = nodes.new("ShaderNodeMixRGB")
    tint.blend_type = "MULTIPLY"
    tint.inputs[0].default_value = 1.0
    tint.inputs[2].default_value = tuple(min(c * 2.0, 1.0) for c in spec["color"]) + (1.0,)
    links.new(texture(base, "sRGB").outputs["Color"], tint.inputs[1])
    links.new(tint.outputs[0], bsdf.inputs["Base Color"])
    normals = nodes.new("ShaderNodeNormalMap")
    links.new(texture(normal, "Non-Color").outputs["Color"], normals.inputs["Color"])
    links.new(normals.outputs["Normal"], bsdf.inputs["Normal"])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    links.new(texture(mask, "Non-Color").outputs["Alpha"], rough.inputs[1])
    links.new(rough.outputs[0], bsdf.inputs["Roughness"])


def qa(out, lods, baseline):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    before = preview_object("LoD2 measurement blockout", baseline)
    near = preview_object(PROTOTYPE, lods[0])
    far = preview_object(PROTOTYPE + ".lod1", lods[1])
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.render.resolution_x = 960
    scene.render.resolution_y = 540
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    bpy.ops.mesh.primitive_plane_add(size=2000)
    ground = bpy.context.object
    ground.location.z = -0.08
    grass = bpy.data.materials.new("Neutral reference ground")
    grass.diffuse_color = (0.105, 0.121, 0.069, 1)
    ground.data.materials.append(grass)
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    scene.camera = cam
    cam.data.lens = 26
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (0.52, -0.60, -0.42)
    bpy.ops.object.light_add(type="AREA", location=(0, 20, 65))
    sky_fill = bpy.context.object
    sky_fill.data.shape = "DISK"
    sky_fill.data.size = 95
    out.mkdir(parents=True, exist_ok=True)
    for stage, models in (("blockout", (before, before)), ("hero", (near, far))):
        for weather, energy, fill, angle, world in (
                ("clear", 2.45, 160000, 0.035, (0.26, 0.40, 0.56)),
                ("overcast", 0.38, 510000, 0.85, (0.47, 0.51, 0.56))):
            sun.data.energy = energy
            sun.data.angle = angle
            sky_fill.data.energy = fill
            scene.world.use_nodes = True
            scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*world, 1)
            for label, pos, lod in (
                    ("s8-ne-63m", (33, 54, 2.6), 0),
                    ("s8-n-68m", (-3, 68, 2.6), 0),
                    ("s8-nw-120m", (-114, 38, 2.6), 1)):
                for model in (before, near, far):
                    model.hide_render = model != models[lod]
                cam.location = pos
                cam.rotation_euler = (Vector((0, 0, 15.5)) - cam.location).to_track_quat("-Z", "Y").to_euler()
                scene.render.filepath = str(out / f"{stage}-{weather}-{label}.png")
                bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--qa", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    data = json.loads((SOURCE / "lod2-bdot.json").read_text(encoding="utf-8"))
    dims = json.loads((SOURCE / "dims.json").read_text(encoding="utf-8"))
    lods = [build(data, dims, fine) for fine in (True, False)]
    glb = GLB(M)
    tris = [sum(len(p["T"]) for p in lod) for lod in lods]
    for index, (lod, count, limit) in enumerate(zip(lods, tris, LIMITS)):
        if not 0 < count <= limit:
            raise ValueError(f"LOD{index}: {count} triangles outside budget {limit}")
        glb.add_mesh(PROTOTYPE + (".lod1" if index == 1 else ""), lod)
    payload = glb.bytes({"asset": ASSET})
    (SOURCE / f"{ASSET}.glb").write_bytes(payload)
    meta = {
        "prototype": PROTOTYPE,
        "glb_sha256": hashlib.sha256(payload).hexdigest(),
        "dims_sha256": hashlib.sha256(json.dumps(dims, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
        "tris": tris,
        "materials": sorted({p["mat"] for lod in lods for p in lod}),
        "footprint_local_en": data["footprint_local_en"],
        "axes": "glTF (-E,U,N) relative to dims.axis.origin_en and ground",
    }
    (SOURCE / f"{ASSET}_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")
    print("Radule LOD triangles:", tris, flush=True)
    if args.qa:
        qa(args.qa.resolve(), lods, build(data, dims, False, blockout=True))


if __name__ == "__main__":
    main()
