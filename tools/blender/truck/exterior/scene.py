"""Render setup, backdrops (A3 measuring studio, A4 overcast yard), lighting presets, cameras,
measurements, triangle stats and the driver-visibility analysis (ray casting from the eye point)."""
import json
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.dirname(HERE))   # tools/blender/truck (export_qa)
import export_qa as EQ  # noqa: E402
import geom as G  # noqa: E402
from geom import EYE, WB, link, set_group  # noqa: E402
import materials as M  # noqa: E402


# ---------------------------------------------------------------- render
def setup_render(res="1600x900", samples=192):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    try:
        prefs.compute_device_type = "OPTIX"
        prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type == "OPTIX"
        sc.cycles.device = "GPU"
    except Exception:
        sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_adaptive_sampling = True
    sc.cycles.adaptive_threshold = 0.015
    sc.cycles.use_denoising = True
    sc.cycles.denoiser = "OPENIMAGEDENOISE"
    sc.cycles.sample_clamp_indirect = 8.0
    sc.render.resolution_x, sc.render.resolution_y = (int(v) for v in res.split("x"))
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = "JPEG"
    sc.render.image_settings.color_mode = "RGB"
    sc.render.image_settings.quality = 86
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "None"
    sc.render.film_transparent = False


def lighting(kind):
    """overcast: sky gradient (zenith darker/bluer, bright horizon) + weak, very soft sun, full GI.
    urp: URP-like - flat ambient (SH stand-in) + one directional light, no diffuse bounce, 1 glossy
    bounce (reflection probe stand-in). studio: A2/A3 neutral grey + one soft sun."""
    sc = bpy.context.scene
    for o in list(bpy.data.objects):
        if o.type == "LIGHT":
            bpy.data.objects.remove(o)
    w = bpy.data.worlds.get("world_" + kind) or bpy.data.worlds.new("world_" + kind)
    w.use_nodes = True
    nt = w.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputWorld")
    bg = nt.nodes.new("ShaderNodeBackground")
    nt.links.new(bg.outputs[0], out.inputs[0])
    c = sc.cycles
    if kind == "overcast":
        tc = nt.nodes.new("ShaderNodeTexCoord")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(tc.outputs["Generated"], sep.inputs[0])
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.0
        ramp.color_ramp.elements[0].color = (0.46, 0.47, 0.47, 1)     # ground bounce side
        ramp.color_ramp.elements[1].position = 0.52
        ramp.color_ramp.elements[1].color = (0.86, 0.88, 0.90, 1)     # bright horizon band
        e = ramp.color_ramp.elements.new(1.0)
        e.color = (0.60, 0.64, 0.70, 1)                               # zenith
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = -1
        mr.inputs["From Max"].default_value = 1
        nt.links.new(sep.outputs[2], mr.inputs["Value"])
        nt.links.new(mr.outputs[0], ramp.inputs[0])
        nt.links.new(ramp.outputs[0], bg.inputs["Color"])
        bg.inputs["Strength"].default_value = 1.15
        sun_e, sun_a, rot = 0.9, 30.0, (math.radians(50), 0, math.radians(-150))
        c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transmission_bounces = 8, 4, 4, 8
    elif kind == "lowsun":
        # late-autumn low sun (~8 deg), clear-ish sky: warm direct light raking the front/left, cooler sky fill
        tc = nt.nodes.new("ShaderNodeTexCoord")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(tc.outputs["Generated"], sep.inputs[0])
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.0
        ramp.color_ramp.elements[0].color = (0.30, 0.29, 0.27, 1)
        ramp.color_ramp.elements[1].position = 0.52
        ramp.color_ramp.elements[1].color = (0.80, 0.74, 0.66, 1)     # warm haze at the horizon
        e = ramp.color_ramp.elements.new(1.0)
        e.color = (0.30, 0.42, 0.62, 1)                               # blue zenith
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = -1
        mr.inputs["From Max"].default_value = 1
        nt.links.new(sep.outputs[2], mr.inputs["Value"])
        nt.links.new(mr.outputs[0], ramp.inputs[0])
        nt.links.new(ramp.outputs[0], bg.inputs["Color"])
        bg.inputs["Strength"].default_value = 0.75
        sun_e, sun_a, rot = 4.2, 0.6, (math.radians(82), 0, math.radians(-125))
        c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transmission_bounces = 8, 4, 4, 8
    elif kind == "urp":
        bg.inputs["Color"].default_value = (0.50, 0.55, 0.62, 1)
        bg.inputs["Strength"].default_value = 0.55
        sun_e, sun_a, rot = 3.4, 1.5, (math.radians(48), 0, math.radians(-145))
        c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transmission_bounces = 4, 0, 1, 3
    else:  # studio
        bg.inputs["Color"].default_value = (0.62, 0.64, 0.66, 1)
        bg.inputs["Strength"].default_value = 0.85
        sun_e, sun_a, rot = 2.6, 6.0, (math.radians(42), 0, math.radians(-145))
        c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transmission_bounces = 8, 3, 3, 8
    c.transparent_max_bounces = 16
    sc.world = w
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy = sun_e
    sun.angle = math.radians(sun_a)
    if kind == "lowsun":
        sun.color = (1.0, 0.80, 0.60)
    ob = bpy.data.objects.new("sun", sun)
    ob.rotation_euler = rot
    sc.collection.objects.link(ob)


# ---------------------------------------------------------------- backdrops
def _mat_concrete():
    m = bpy.data.materials.new("yard_concrete")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 0.35
    noise.inputs["Detail"].default_value = 8
    nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.17, 0.17, 0.165, 1)
    ramp.color_ramp.elements[1].color = (0.27, 0.265, 0.255, 1)
    nt.links.new(noise.outputs["Fac"], ramp.inputs[0])
    # slab joints every 5 m (dark lines)
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])
    lines = []
    for ax in (0, 1):
        a = nt.nodes.new("ShaderNodeMath"); a.operation = "DIVIDE"; a.inputs[1].default_value = 5.0
        nt.links.new(sep.outputs[ax], a.inputs[0])
        f = nt.nodes.new("ShaderNodeMath"); f.operation = "PINGPONG"; f.inputs[1].default_value = 0.5
        nt.links.new(a.outputs[0], f.inputs[0])
        lt = nt.nodes.new("ShaderNodeMath"); lt.operation = "LESS_THAN"; lt.inputs[1].default_value = 0.003
        nt.links.new(f.outputs[0], lt.inputs[0])
        lines.append(lt)
    mx = nt.nodes.new("ShaderNodeMath"); mx.operation = "MAXIMUM"
    nt.links.new(lines[0].outputs[0], mx.inputs[0]); nt.links.new(lines[1].outputs[0], mx.inputs[1])
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    nt.links.new(mx.outputs[0], mix.inputs[0])
    nt.links.new(ramp.outputs[0], mix.inputs[6])
    mix.inputs[7].default_value = (0.06, 0.06, 0.06, 1)
    nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.88
    return m


def _mat_simple(name, rgb, rough=0.8, rib=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    if rib:
        nt = m.node_tree
        tc = nt.nodes.new("ShaderNodeTexCoord")
        wv = nt.nodes.new("ShaderNodeTexWave")
        wv.wave_type = "BANDS"
        wv.bands_direction = "Z"
        wv.inputs["Scale"].default_value = rib
        nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
        bump = nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.3
        nt.links.new(wv.outputs["Fac"], bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    return m


def _plane(name, size, loc, rot, m):
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=size / 2)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    ob = bpy.data.objects.new(name, me)
    ob.location, ob.rotation_euler = loc, rot
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(ob)
    ob["group"] = "backdrop"
    return ob


def _bx(name, c, s, m):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=Vector(s), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    ob = bpy.data.objects.new(name, me)
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(ob)
    ob["group"] = "backdrop"
    return ob


def yard():
    """Simple logistics yard: concrete slabs, two sandwich-panel halls with dock doors, a far treeline
    (Podlasie flat horizon), lighting masts. No external assets."""
    _plane("ground", 400, (0, 0, 0), (0, 0, 0), _mat_concrete())
    wall = _mat_simple("hall_panel", (0.42, 0.43, 0.43), 0.6, rib=6.0)
    dock = _mat_simple("hall_dock", (0.10, 0.11, 0.12), 0.5)
    roofm = _mat_simple("hall_roof", (0.22, 0.22, 0.23), 0.7)
    mast = _mat_simple("mast", (0.35, 0.36, 0.37), 0.5)
    _bx("hall_A", (34, -8, 5), (16, 70, 10), wall)
    for k in range(6):
        _bx(f"dock_A{k}", (25.95, -32 + k * 9.5, 1.9), (0.1, 3.0, 3.2), dock)
    _bx("hall_B", (-6, -46, 4.5), (60, 16, 9), wall)
    _bx("hall_B_roof", (-6, -46, 9.05), (60.4, 16.4, 0.2), roofm)
    for k in range(5):
        _bx(f"dock_B{k}", (-28 + k * 10, -37.95, 1.9), (3.0, 0.1, 3.2), dock)
    forest()
    for k, (x, y) in enumerate(((-16, -20), (14, 22), (-22, 18), (18, -26))):
        _bx(f"mast_{k}", (x, y, 7), (0.25, 0.25, 14), mast)
        _bx(f"mast_head_{k}", (x, y, 14), (1.2, 0.5, 0.3), mast)


def _forest_material():
    """Crowns: per-tree tint (colour attribute 'tint') x noise clumps, rough."""
    m = bpy.data.materials.new("forest")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    at = nt.nodes.new("ShaderNodeAttribute")
    at.attribute_name = "tint"
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 0.9
    nz.inputs["Detail"].default_value = 6.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["To Min"].default_value = 0.45
    mr.inputs["To Max"].default_value = 1.25
    nt.links.new(nz.outputs["Fac"], mr.inputs["Value"])
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1.0
    nt.links.new(at.outputs["Color"], mul.inputs[6])
    nt.links.new(mr.outputs[0], mul.inputs[7])
    # aerial perspective: 100-170 m of autumn haze lifts the forest towards the horizon colour (no black cut-out)
    cam = nt.nodes.new("ShaderNodeCameraData")
    hz = nt.nodes.new("ShaderNodeMath")
    hz.operation = "MULTIPLY"
    hz.inputs[1].default_value = -1.0 / 1400.0
    nt.links.new(cam.outputs["View Distance"], hz.inputs[0])
    ex = nt.nodes.new("ShaderNodeMath")
    ex.operation = "EXPONENT"
    nt.links.new(hz.outputs[0], ex.inputs[0])
    haze = nt.nodes.new("ShaderNodeMix")
    haze.data_type = "RGBA"
    haze.inputs[6].default_value = (0.22, 0.26, 0.23, 1)
    nt.links.new(ex.outputs[0], haze.inputs[0])            # factor = transmittance: 1 -> crown colour
    nt.links.new(mul.outputs[2], haze.inputs[7])
    nt.links.new(haze.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.92
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.8
    nt.links.new(nz.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    return m


def forest(r0=230.0, r1=330.0, seed=11):
    """Podlasie forest edge round the yard (REVIEW r2 #11 / r3 X4: no saw-tooth 'mountains'): a few rows of
    individual trees - spruce/pine (stacked irregular whorls on a bare lower trunk) and birch/alder (lumpy
    crowns), heights 13-25 m, clearings and denser stands. Backdrop only, never exported."""
    rng = np.random.default_rng(seed)
    pal_con = [(0.028, 0.050, 0.026), (0.036, 0.058, 0.030), (0.026, 0.044, 0.030)]
    pal_dec = [(0.060, 0.080, 0.034), (0.070, 0.082, 0.036), (0.050, 0.072, 0.032), (0.085, 0.078, 0.042)]
    trunk_c = (0.05, 0.045, 0.04)
    birch_c = (0.20, 0.19, 0.18)
    fmat = _forest_material()
    root = bpy.data.objects.new("forest", None)
    bpy.context.scene.collection.objects.link(root)
    root["group"] = "backdrop"

    def variant(vi, kind):
        """One tree at the origin (bmesh), instanced many times on a vertex cloud (fast to build and render)."""
        bm = bmesh.new()
        tint = bm.loops.layers.color.new("tint")

        def paint(faces, c):
            for f in faces:
                for lp in f.loops:
                    lp[tint] = (*c, 1.0)

        def cone(z0, z1, r, seg, c):
            ring = []
            for k in range(seg):
                a_ = 2 * math.pi * k / seg + rng.random() * 0.4
                rr = r * (0.75 + 0.5 * rng.random())
                ring.append(bm.verts.new((rr * math.cos(a_), rr * math.sin(a_), z0 + rng.random() * 0.4)))
            tip = bm.verts.new((rng.normal() * 0.2, rng.normal() * 0.2, z1))
            fs = [bm.faces.new((ring[k], ring[(k + 1) % seg], tip)) for k in range(seg)]
            fs.append(bm.faces.new(list(reversed(ring))))
            paint(fs, c)

        def blob(cx, cy, zc, rx, rz, c):
            res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
            vs = res["verts"]
            for v in vs:
                k = 0.75 + 0.5 * rng.random()
                v.co = Vector((cx + v.co.x * rx * k, cy + v.co.y * rx * k, zc + v.co.z * rz * (0.85 + 0.3 * rng.random())))
            paint(list({f for v in vs for f in v.link_faces}), c)

        def trunk(h, r, c):
            res = bmesh.ops.create_cone(bm, cap_ends=False, segments=5, radius1=r, radius2=r * 0.6, depth=h)
            for v in res["verts"]:
                v.co += Vector((0, 0, h / 2))
            paint(list({f for v in res["verts"] for f in v.link_faces}), c)

        if kind == "pine":      # Scots pine: long bare trunk, flat irregular crown (the typical Podlasie edge)
            h = 17.0 + 8.0 * rng.random()
            c = pal_con[rng.integers(len(pal_con))]
            trunk(h * 0.8, 0.20, trunk_c)
            for t in range(5):
                blob(rng.normal() * 1.6, rng.normal() * 1.6, h * (0.78 + 0.04 * t) + rng.normal() * 0.6,
                     1.8 + 1.5 * rng.random(), 1.1 + 0.6 * rng.random(), c)
        elif kind == "spruce":  # stacked irregular whorls, blunt top
            h = 15.0 + 8.0 * rng.random()
            base = h * (0.15 + 0.10 * rng.random())
            c = pal_con[rng.integers(len(pal_con))]
            trunk(base + 1.0, 0.22, trunk_c)
            w = 2.0 + 1.2 * rng.random()
            for t in range(4):
                z0 = base + (h - base) * t * 0.22
                cone(z0, min(h, z0 + (h - base) * 0.45), w * (1.0 - 0.2 * t), 7, c)
        else:                   # birch / alder
            h = 13.0 + 8.0 * rng.random()
            c = pal_dec[rng.integers(len(pal_dec))]
            trunk(h * 0.55, 0.16, birch_c if rng.random() < 0.5 else trunk_c)
            for t in range(3):
                blob(rng.normal() * 1.2, rng.normal() * 1.2, h * (0.62 + 0.12 * t), 2.4 + 1.6 * rng.random(),
                     2.0 + 1.0 * rng.random(), c)
        me = bpy.data.meshes.new(f"tree_{vi}")
        bm.to_mesh(me)
        bm.free()
        me.materials.append(fmat)
        me.shade_smooth()      # soft crowns (flat-shaded icospheres read as boulders)
        return me

    kinds = ["pine"] * 8 + ["spruce"] * 4 + ["birch"] * 4
    pts = [[] for _ in kinds]
    n = 5200
    ang = rng.random(n) * 2 * math.pi
    clump = 0.5 + 0.5 * np.sin(ang * 23 + 1.3) * np.sin(ang * 7)      # clearings and denser stands
    for i in range(n):
        if rng.random() > 0.25 + 0.75 * clump[i]:
            continue
        r = r0 + (r1 - r0) * rng.random() ** 1.5
        pts[rng.integers(len(kinds))].append((r * math.cos(ang[i]), r * math.sin(ang[i]), 0.0))
    for vi, kind in enumerate(kinds):
        tree = bpy.data.objects.new(f"tree_{vi}", variant(vi, kind))
        cloud = bpy.data.meshes.new(f"forest_pts_{vi}")
        cloud.from_pydata(pts[vi], [], [])
        em = bpy.data.objects.new(f"forest_pts_{vi}", cloud)
        em.instance_type = "VERTS"
        for o in (em, tree):
            bpy.context.scene.collection.objects.link(o)
            o["group"] = "backdrop"
        tree.parent = em
        em.parent = root
    return root


def studio():
    """A2/A3 measuring studio: 1 m grid floor (5 m major), vertical grid walls for the ortho views."""
    _plane("ground", 120, (0, 0, 0), (0, 0, 0), _grid_material("grid", False))
    for name, loc, rot in (("wall_bok", (9.0, -2, 0), (math.pi / 2, 0, math.pi / 2)),
                           ("wall_przod", (0, -14.0, 0), (math.pi / 2, 0, 0))):
        ob = _plane(name, 60, loc, rot, _grid_material(name, True))
        ob.data.transform(Matrix.Translation((0, 30, 0)))
        ob.visible_shadow = False
        ob.hide_render = True


def _grid_material(name, emissive):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 0.9
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])

    def line(sock, period, width):
        a = nt.nodes.new("ShaderNodeMath"); a.operation = "DIVIDE"; a.inputs[1].default_value = period
        nt.links.new(sock, a.inputs[0])
        f = nt.nodes.new("ShaderNodeMath"); f.operation = "PINGPONG"; f.inputs[1].default_value = 0.5
        nt.links.new(a.outputs[0], f.inputs[0])
        lt = nt.nodes.new("ShaderNodeMath"); lt.operation = "LESS_THAN"; lt.inputs[1].default_value = width / period
        nt.links.new(f.outputs[0], lt.inputs[0])
        return lt.outputs[0]

    def both(period, width):
        mx = nt.nodes.new("ShaderNodeMath"); mx.operation = "MAXIMUM"
        nt.links.new(line(sep.outputs[0], period, width), mx.inputs[0])
        nt.links.new(line(sep.outputs[1], period, width), mx.inputs[1])
        return mx.outputs[0]

    mix1 = nt.nodes.new("ShaderNodeMix"); mix1.data_type = "RGBA"
    mix1.inputs[6].default_value = (0.42, 0.42, 0.41, 1)
    mix1.inputs[7].default_value = (0.24, 0.24, 0.24, 1)
    nt.links.new(both(1.0, 0.006), mix1.inputs[0])
    mix2 = nt.nodes.new("ShaderNodeMix"); mix2.data_type = "RGBA"
    nt.links.new(mix1.outputs[2], mix2.inputs[6])
    mix2.inputs[7].default_value = (0.12, 0.12, 0.12, 1)
    nt.links.new(both(5.0, 0.01), mix2.inputs[0])
    if emissive:
        em = nt.nodes.new("ShaderNodeEmission")
        mix1.inputs[6].default_value = (0.60, 0.61, 0.62, 1)
        mix1.inputs[7].default_value = (0.47, 0.48, 0.49, 1)
        mix2.inputs[7].default_value = (0.36, 0.37, 0.38, 1)
        nt.links.new(mix2.outputs[2], em.inputs["Color"])
        nt.links.new(em.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    else:
        nt.links.new(mix2.outputs[2], bsdf.inputs["Base Color"])
    return m


def mannequin():
    """1.80 m reference figure (parented to 'figure_root', moved per view)."""
    set_group("figure")
    before = set(bpy.data.objects)
    for s in (-1, 1):
        G.cyl(f"fig_leg{s}", (s * 0.10, 0, 0.45), 0.075, 0.82, "figure", axis="Z", seg=16, bev=0.03)
        G.box(f"fig_foot{s}", (s * 0.10, 0.05, 0.035), (0.10, 0.26, 0.07), "figure", bev=0.02)
        G.rod(f"fig_arm{s}", (s * 0.235, 0, 1.43), (s * 0.27, 0.02, 0.82), 0.045, "figure")
    G.box("fig_torso", (0, 0, 1.17), (0.40, 0.22, 0.62), "figure", bev=0.08, seg=3)
    G.cyl("fig_neck", (0, 0, 1.53), 0.05, 0.10, "figure", axis="Z", seg=16)
    G.sphere("fig_head", (0, 0, 1.68), 0.10, "figure", scale=(0.95, 1.05, 1.2))
    root = link(bpy.data.objects.new("figure_root", None))
    for ob in set(bpy.data.objects) - before:
        if ob is not root:
            ob.parent = root
    return root


# ---------------------------------------------------------------- cameras
def add_camera(name, loc, target=None, lens=45, ortho=None, rot=None, sensor=36):
    cam = bpy.data.cameras.new(name)
    cam.sensor_width = sensor
    cam.clip_start = 0.02
    cam.clip_end = 500
    if ortho:
        cam.type = "ORTHO"
        cam.ortho_scale = ortho
    else:
        cam.lens = lens
    ob = bpy.data.objects.new(name, cam)
    ob.location = loc
    if target is not None:
        ob.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    if rot is not None:
        ob.rotation_euler = rot
    bpy.context.scene.collection.objects.link(ob)
    return ob


def eye_dir(yaw_deg, pitch_deg):
    """yaw 0 = straight ahead (+Y), positive = to the left (driver side window), pitch positive = up."""
    y, p = math.radians(yaw_deg), math.radians(pitch_deg)
    return Vector((-math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p)))


CAMS = {
    "34przod": dict(loc=(-8.4, 10.6, 1.65), target=(-0.1, -0.9, 1.72), lens=42, fig=(2.8, 2.4)),
    "bok": dict(loc=(-30, -1.0, 1.95), rot=(math.radians(90), 0, math.radians(-90)), ortho=10.8, fig=(-2.0, 2.4)),
    "przod": dict(loc=(-0.0, 30, 2.0), rot=(math.radians(90), 0, math.radians(180)), ortho=7.4, fig=(-2.6, 2.4)),
    "34tyl": dict(loc=(9.2, -14.6, 2.5), target=(-0.3, -1.7, 1.55), lens=42, fig=(-2.6, -6.2)),
    "zbl_reflektor": dict(loc=(-2.75, 4.4, 1.80), target=(-1.06, 1.43, 1.60), lens=75, fig=None),   # B2 v2 lamp height
    # B2.2: 3/4 close-up of the grille band (TRAKT badge letters) and the inner low-beam module
    "zbl_znak": dict(loc=(-1.55, 3.55, 1.95), target=(-0.05, 1.41, 1.78), lens=70, fig=None),
    # B2.2: letter joints at ~1 px = 0.35 mm, and the three lamp modules (housing colour, inner lens reflection)
    "zbl_litery": dict(loc=(-0.35, 2.75, 1.86), target=(0.0, 1.42, 1.797), lens=85, fig=None),
    # r6 E-N2: the T bar's wrapped corner (driver side), its end chamfer and aluminium end cap
    "zbl_naroznik": dict(loc=(-3.6, 4.5, 1.92), target=(-1.02, 1.30, 1.70), lens=80, fig=None),
    "zbl_soczewka": dict(loc=(-1.75, 2.85, 1.74), target=(-1.06, 1.42, 1.668), lens=85, fig=None),
    "zbl_stopnie": dict(loc=(-4.4, 1.6, 1.15), target=(-1.2, -0.30, 0.78), lens=45, fig=None),
    # cab-side-s24 (ADR 0343): the cab side square on, along the skin as the class II mirror sees it, and from the rear
    "zbl_bok": dict(loc=(-8.2, 0.05, 2.15), target=(-1.2, 0.05, 2.15), lens=50, fig=None),
    "lusterko": dict(loc=(-1.80, 1.20, 2.55), target=(-1.42, -6.0, 1.70), lens=24, fig=None),
    "bok_tyl": dict(loc=(-3.6, -4.2, 2.3), target=(-1.2, 0.0, 2.2), lens=45, fig=None),
    "zbl_tyl": dict(loc=(-3.4, -7.6, 3.4), target=(0.0, -2.5, 1.25), lens=38, fig=None),
    "zbl_kolo": dict(loc=(4.2, -2.6, 0.95), target=(1.2, -3.7, 0.55), lens=50, fig=None),
    # B2.1: right (passenger) side - vertical exhaust stack behind the cab, arch marker, steps, corner lamps
    "34przod_p": dict(loc=(8.4, 10.6, 1.65), target=(0.1, -0.9, 1.72), lens=42, fig=None),
    "zbl_wydech": dict(loc=(4.6, 0.9, 2.2), target=(1.05, -1.25, 2.05), lens=32, fig=None),
    "top": dict(loc=(0.0, 3.0, 40), rot=(0, 0, 0), ortho=28.0, fig=None),
    # rounding pass: plan view of the cab only (corner radii, front crown, roof edge)
    "top_kabina": dict(loc=(0.0, 0.2, 40), rot=(0, 0, 0), ortho=5.6, fig=None),
    "tilt": dict(loc=(-30, -0.4, 2.3), rot=(math.radians(90), 0, math.radians(-90)), ortho=10.0, fig=None),
}
EYE_CAMS = {"oko_przod": (0, -6), "oko_lewo": (72, -8), "oko_prawo": (-48, -6)}


# ---------------------------------------------------------------- stamps
def stamp(text):
    r = bpy.context.scene.render
    r.use_stamp = True
    for a in ("date", "time", "render_time", "frame", "frame_range", "memory", "hostname", "camera", "lens",
              "scene", "marker", "filename", "sequencer_strip"):
        if hasattr(r, "use_stamp_" + a):
            setattr(r, "use_stamp_" + a, False)
    r.use_stamp_note = True
    r.stamp_note_text = text
    r.stamp_font_size = 20
    r.stamp_background = (0.08, 0.08, 0.08, 0.85)
    r.stamp_foreground = (0.92, 0.92, 0.92, 1)
    if hasattr(r, "use_stamp_labels"):
        r.use_stamp_labels = False


# ---------------------------------------------------------------- measurement + stats
TRUCK_GROUPS = ("cab", "lower", "frame", "wheels", "mirrors")


def truck_objects(groups=TRUCK_GROUPS):
    return [o for o in bpy.data.objects if o.get("group") in groups and o.type in {"MESH", "CURVE"}
            and not o.hide_render]


def measure(out_path):
    dg = bpy.context.evaluated_depsgraph_get()

    def bbox(obs):
        lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
        for ob in obs:
            for c in ob.evaluated_get(dg).bound_box:
                w = ob.matrix_world @ Vector(c)
                lo = Vector(map(min, lo, w))
                hi = Vector(map(max, hi, w))
        return lo, hi
    allo = truck_objects()
    body = [o for o in allo if o.get("group") != "mirrors" and not o.name.startswith(("front_mirror", "cam_"))]
    lo, hi = bbox(allo)
    blo, bhi = bbox(body)
    fz = max((bpy.data.objects["fifth_plate"].matrix_world @ Vector(c)).z
             for c in bpy.data.objects["fifth_plate"].evaluated_get(dg).bound_box)
    res = {
        "overall_length_m (incl. class VI mirror)": round(hi.y - lo.y, 3),
        "body_length_m (no mirrors)": round(bhi.y - blo.y, 3),
        "front_overhang_m (axle->bumper)": round(bhi.y, 3),
        "rear_overhang_m (axle->rear incl. lamps)": round(-blo.y - WB, 3),
        "overall_height_m": round(hi.z, 3),
        "width_body_m (no mirrors, limit 2.55)": round(bhi.x - blo.x, 3),
        "width_incl_mirrors_m": round(hi.x - lo.x, 3),
        "fifth_wheel_height_m": round(fz, 3),
        "wheelbase_m": WB,
    }
    json.dump(res, open(out_path, "w", encoding="utf-8"), indent=2, ensure_ascii=False)
    print("MEASURED", json.dumps(res, ensure_ascii=False))
    return res


def tri_stats(out_path, extra=None):
    dg = bpy.context.evaluated_depsgraph_get()
    by_group, by_slot, by_obj = {}, {}, []
    total = 0
    for ob in truck_objects():
        ev = ob.evaluated_get(dg)
        try:
            me = ev.to_mesh()
        except RuntimeError:
            continue
        me.calc_loop_triangles()
        n = len(me.loop_triangles)
        slots = {}
        for t in me.loop_triangles:
            mi = t.material_index
            mname = ob.material_slots[mi].material.name if mi < len(ob.material_slots) and ob.material_slots[
                mi].material else "?"
            sl = M.SLOTS.get(mname, "?")
            slots[sl] = slots.get(sl, 0) + 1
        ev.to_mesh_clear()
        g = ob.get("group")
        by_group[g] = by_group.get(g, 0) + n
        for k, v in slots.items():
            by_slot[k] = by_slot.get(k, 0) + v
        by_obj.append((n, ob.name))
        total += n
    by_obj.sort(reverse=True)
    res = {"lod0_exterior_tris": total, "by_group": by_group, "by_game_slot": by_slot,
           "top_objects": [{"name": n, "tris": t} for t, n in by_obj[:25]],
           "objects": len(by_obj), "render_materials": sorted({k for k in M.SLOTS}),
           "game_slots": sorted({v for v in M.SLOTS.values() if v != "-"})}
    if extra:
        res.update(extra)
    json.dump(res, open(out_path, "w", encoding="utf-8"), indent=2, ensure_ascii=False)
    print("TRIS", total, by_group)
    return res


def lod_estimate(ratios=(0.45, 0.15)):
    """Planned LOD1/LOD2: Decimate (collapse) per object, measured on the evaluated mesh. Plan only:
    final LODs are authored in A6 (merge into atlases, drop hidden parts first)."""
    dg = bpy.context.evaluated_depsgraph_get()
    out = {}
    obs = [o for o in truck_objects() if o.type == "MESH"]
    for r in ratios:
        for o in obs:
            md = o.modifiers.new("lodtmp", "DECIMATE")
            md.ratio = r
        dg.update()
        n = 0
        for o in obs:
            me = o.evaluated_get(dg).to_mesh()
            me.calc_loop_triangles()
            n += len(me.loop_triangles)
            o.evaluated_get(dg).to_mesh_clear()
        for o in obs:
            o.modifiers.remove(o.modifiers["lodtmp"])
        out[f"decimate_{r}"] = n
    return out


# ---------------------------------------------------------------- driver visibility
TRANSPARENT = {"glass", "glass_tint"}


def _classify(ob, mname):
    n = ob.name
    if n.startswith("ip_wheel"):
        return 4, "kierownica"
    if n.startswith("ip_"):
        return 5, "deska/wnętrze"
    if "mirror" in n or n.startswith("cam_"):
        return 3, "lusterko"
    if ob.get("group") == "cab" and mname in ("paint", "frit", "plastic_satin", "interior", "gap", "rubber"):
        return 2, "słupek/nadwozie"
    if ob.name == "ground" or ob.get("group") == "backdrop":
        return 0, "widoczne"
    return 1, "inne części"


def visibility(out_dir, az=(-110, 110), el=(-50, 30), step=0.5):
    """Ray-cast from the eye point. Image: azimuth (x, left = driver side) x elevation (y).
    Also: nearest visible ground distance per azimuth (blind-zone polygon) and A-pillar widths."""
    sc = bpy.context.scene
    dg = bpy.context.evaluated_depsgraph_get()
    azs = np.arange(az[1], az[0] - 1e-9, -step)   # left-to-right in the image: +yaw (left) first
    els = np.arange(el[0], el[1] + 1e-9, step)
    cat = np.zeros((len(els), len(azs)), dtype=np.int8)
    ground_d = np.full(len(azs), np.inf)
    ev_cache = {}
    for i, e in enumerate(els):
        for j, a in enumerate(azs):
            d = eye_dir(a, e)
            o = EYE.copy()
            hitcat = 0
            for _ in range(8):
                hit, loc, nrm, idx, ob, _m = sc.ray_cast(dg, o, d, distance=300)
                if not hit:
                    hitcat = 0
                    break
                ev = ev_cache.get(ob.name)
                if ev is None:
                    ev = ob.evaluated_get(dg).data
                    ev_cache[ob.name] = ev
                try:
                    mi = ev.polygons[idx].material_index
                    mname = ob.material_slots[mi].material.name
                except Exception:
                    mname = "?"
                if mname in TRANSPARENT:
                    o = loc + d * 1e-3
                    continue
                hitcat, _lbl = _classify(ob, mname)
                if hitcat == 0 and e < 0:
                    hd = math.hypot(loc.x - EYE.x, loc.y - EYE.y)
                    ground_d[j] = min(ground_d[j], hd)
                break
            cat[i, j] = hitcat
    pal = np.array([[0.80, 0.86, 0.92], [0.35, 0.35, 0.35], [0.70, 0.20, 0.15], [0.20, 0.35, 0.75],
                    [0.85, 0.60, 0.15], [0.45, 0.30, 0.20]], dtype=np.float32)
    img = pal[cat]
    # 10-degree grid + horizon
    for j, a in enumerate(azs):
        if abs(a % 10) < 1e-6:
            img[:, j] *= 0.8
    for i, e in enumerate(els):
        if abs(e % 10) < 1e-6:
            img[i, :] *= 0.8 if e else 0.45
    up = np.repeat(np.repeat(img, 4, axis=0), 4, axis=1)
    h, w = up.shape[:2]
    rgba = np.concatenate([up, np.ones((h, w, 1), np.float32)], axis=2)
    im = bpy.data.images.new("visibility_map", w, h)
    im.pixels.foreach_set(rgba.ravel())
    im.filepath_raw = os.path.join(out_dir, "widocznosc_mapa.png")
    im.file_format = "PNG"
    im.save()
    # metrics
    def blocked_span(e_deg, side):
        i = int(round((e_deg - el[0]) / step))
        row = cat[i]
        spans, cur = [], None
        for j, a in enumerate(azs):
            if (side > 0 and a < 0) or (side < 0 and a > 0):
                continue
            if row[j] == 2:
                cur = [a, a] if cur is None else [cur[0], a]
            elif cur is not None:
                spans.append(cur); cur = None
        if cur:
            spans.append(cur)
        return [(round(float(a), 1), round(float(b), 1)) for a, b in spans]
    def mirror_extent(side):
        """Angular size of the mirror heads seen from the eye (R2 #7: was ~3 deg wide, edge-on)."""
        cols = [j for j, a in enumerate(azs) if (a > 0) == (side > 0) and (cat[:, j] == 3).any()]
        rows = [i for i in range(len(els)) if any(cat[i, j] == 3 for j in cols)]
        if not cols:
            return None
        return {"yaw_deg": [round(float(azs[cols[0]]), 1), round(float(azs[cols[-1]]), 1)],
                "width_deg": round(len(cols) * step, 1), "height_deg": round(len(rows) * step, 1)}
    i0 = int(np.argmin(np.abs(azs - 0)))
    lower_pts = [o.matrix_world @ Vector(c) for o in truck_objects() if o.get("group") == "lower"
                 for c in o.evaluated_get(dg).bound_box]
    bumper_y = EQ.front_y_max(lower_pts)   # GR-S: mierzone czoło zderzaka z bryły lower (była stała 1.522; face_y daje ~1.417)
    res = {
        "eye_point_m": list(EYE),
        "ground_visible_from_m_ahead_of_bumper_straight_ahead": round(float(ground_d[i0] - (bumper_y - EYE.y)), 2),
        "ground_visible_from_m_ahead_of_bumper_at_passenger_corner": None,
        "pillar_and_body_spans_deg_at_eye_height (left side, +yaw)": blocked_span(0.0, 1),
        "pillar_and_body_spans_deg_at_eye_height (right side, -yaw)": blocked_span(0.0, -1),
        "mirrors_seen_from_eye_left (main+wide, incl. housings)": mirror_extent(1),
        "mirrors_seen_from_eye_right (main+wide+kerb, incl. housings)": mirror_extent(-1),
        "map_axes": f"x: yaw {az[1]}..{az[0]} deg (left = driver side), y: pitch {el[0]}..{el[1]} deg, 10 deg grid",
        "legend": {"jasnoniebieski": "widoczne (przez szybę)", "szary": "inne części", "czerwony": "słupek/nadwozie",
                   "niebieski": "lusterko", "pomarańczowy": "kierownica", "brązowy": "deska/wnętrze (proxy A3)"},
    }
    # passenger corner: azimuth towards the front-right corner of the bumper
    corner = Vector((1.245, bumper_y, 0))
    ac = -math.degrees(math.atan2(corner.x - EYE.x, corner.y - EYE.y))
    jc = int(np.argmin(np.abs(azs - ac)))
    dist_eye_corner = math.hypot(corner.x - EYE.x, corner.y - EYE.y)
    res["ground_visible_from_m_ahead_of_bumper_at_passenger_corner"] = round(float(ground_d[jc] - dist_eye_corner), 2)
    res["azimuth_to_passenger_corner_deg"] = round(ac, 1)
    json.dump(res, open(os.path.join(out_dir, "widocznosc.json"), "w", encoding="utf-8"), indent=2,
              ensure_ascii=False)
    print("VIS", json.dumps(res, ensure_ascii=False))
    return azs, ground_d, res


def blind_zone_mesh(azs, ground_d, cap=12.0):
    """Ground polygon: area the driver cannot see directly (between the eye and the first visible ground)."""
    set_group("analysis")
    bm = bmesh.new()
    c = bm.verts.new((EYE.x, EYE.y, 0.02))
    ring = []
    for a, d in zip(azs, ground_d):
        d = min(d, cap) if np.isfinite(d) else cap
        dv = eye_dir(a, 0)
        ring.append(bm.verts.new((EYE.x + dv.x * d, EYE.y + dv.y * d, 0.02)))
    for a, b in zip(ring, ring[1:]):
        bm.faces.new((c, a, b))
    m = bpy.data.materials.new("blind_zone")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.75, 0.08, 0.05, 1)
    b.inputs["Alpha"].default_value = 0.55
    G.STATE["mats"]["blind_zone"] = m
    return G.obj_from_bm("blind_zone", bm, "blind_zone", smooth=False)
