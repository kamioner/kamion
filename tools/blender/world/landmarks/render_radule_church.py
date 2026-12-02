"""Matched Blender renders of the two shipping GLBs on the s8-09 NMT."""
from __future__ import annotations

import json
import math
import struct

import bpy
import numpy as np
from mathutils import Matrix, Vector

from landmark_export import REPO

MATERIALS = REPO / "art-source/world/materials"
TERRAIN = REPO / "Data/Regions/s8-09/terrain.json"
SPEC = MATERIALS / "materials_spec.json"
WEATHER = {
    "clear": (2.35, 0.53, 0.04, (0.50, 0.65, 0.84)),
    "overcast": (0.27, 0.95, 0.94, (0.72, 0.76, 0.82)),
}


def math_node(tree, op, left, right=0, *, clamp=False):
    node = tree.nodes.new("ShaderNodeMath")
    node.operation = op
    node.use_clamp = clamp
    for socket, value in zip(node.inputs, (left, right)):
        if isinstance(value, (float, int)):
            socket.default_value = value
        else:
            tree.links.new(value, socket)
    return node.outputs[0]


def image_node(tree, path, uv, color_space):
    if not path.is_file():
        raise FileNotFoundError(f"Missing High texture {path}. Run the Radule PBR bake before QA.")
    node = tree.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(path), check_existing=True)
    node.image.colorspace_settings.name = color_space
    tree.links.new(uv, node.inputs["Vector"])
    return node


def multiply_color(tree, color, factor):
    node = tree.nodes.new("ShaderNodeMixRGB")
    node.blend_type = "MULTIPLY"
    node.inputs[0].default_value = 1
    for socket, value in zip(node.inputs[1:], (color, factor)):
        if isinstance(value, tuple):
            socket.default_value = value
        else:
            tree.links.new(value, socket)
    return node.outputs[0]


def z_splash(tree, uv, settings):
    xyz = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(uv, xyz.inputs[0])
    z = xyz.outputs["Y"]
    below = math_node(tree, "SUBTRACT", 1, math_node(tree, "DIVIDE", z, settings["splash_h"]), clamp=True)
    strength = settings.get("splash_band", [0.0, 0.0, 0.0])[1]
    return math_node(tree, "SUBTRACT", 1, math_node(tree, "MULTIPLY", below, 0.19 + strength * 0.45))


def runoff_factor(tree, strength):
    uv = tree.nodes.new("ShaderNodeUVMap")
    uv.uv_map = "Runoff"
    split = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(uv.outputs[0], split.inputs[0])
    u, v = split.outputs[:2]
    is_sill = math_node(tree, "GREATER_THAN", v, 48)
    depth = math_node(tree, "SUBTRACT", math_node(tree, "SUBTRACT", v, 1),
                      math_node(tree, "MULTIPLY", is_sill, 64))
    inv_scale = math_node(tree, "ADD", 0.25, math_node(tree, "MULTIPLY", is_sill, 0.15))
    coord = tree.nodes.new("ShaderNodeCombineXYZ")
    tree.links.new(math_node(tree, "ADD", math_node(tree, "DIVIDE", u, 24),
                             math_node(tree, "MULTIPLY", is_sill, 0.31)), coord.inputs[0])
    runoff_depth = math_node(tree, "MULTIPLY", depth, inv_scale, clamp=True)
    runoff_depth = math_node(tree, "MINIMUM", runoff_depth, 0.985)
    tree.links.new(math_node(tree, "SUBTRACT", 1, runoff_depth), coord.inputs[1])
    runoff = image_node(tree, MATERIALS / "parapet_runoff/High/T_parapet_runoff.png", coord.outputs[0], "Non-Color")
    split_color = tree.nodes.new("ShaderNodeSeparateColor")
    tree.links.new(runoff.outputs["Color"], split_color.inputs[0])
    streak = math_node(tree, "MULTIPLY", split_color.outputs["Red"], strength)
    streak = math_node(tree, "MULTIPLY", streak, math_node(tree, "GREATER_THAN", v, 0.5))
    return math_node(tree, "SUBTRACT", 1, streak)


def preview_material(mat, exported, sets):
    node_tree = mat.node_tree
    bsdf = node_tree.nodes.get("Principled BSDF")
    settings = exported.get("extras", {})
    color = tuple(exported["pbrMetallicRoughness"]["baseColorFactor"][:3])
    uv = node_tree.nodes.new("ShaderNodeTexCoord").outputs["UV"]
    name = settings.get("texture_set")
    if name:
        spec = sets[name]
        source = spec.get("source", {})
        tile_u, tile_v = spec["tile_m"] if (
            settings.get("set_tile") or source.get("elements_per_tile") or spec.get("atlas")) else (4, 4)
        scale = node_tree.nodes.new("ShaderNodeVectorMath")
        scale.operation = "MULTIPLY"
        scale.inputs[1].default_value = (1 / tile_u, 1 / tile_v, 1)
        node_tree.links.new(uv, scale.inputs[0])

        def image(kind, colorspace):
            return image_node(node_tree, MATERIALS / name / "High" / f"T_{name}_{kind}.png",
                              scale.outputs["Vector"], colorspace)

        if spec.get("kind") == "modulation_set":
            tint = tuple(c * 2 for c in color)
        else:
            mean = spec["albedo"]["mean_rgb_linear"]
            luma = (0.2126, 0.7152, 0.0722)
            multiplier = np.clip(np.dot(luma, color) / max(np.dot(luma, mean), 0.001), 0.4, 2.5)
            tint = (float(multiplier),) * 3
        albedo = multiply_color(node_tree, image("BaseColor", "sRGB").outputs["Color"], (*tint, 1))
        normal = node_tree.nodes.new("ShaderNodeNormalMap")
        node_tree.links.new(image("Normal", "Non-Color").outputs["Color"], normal.inputs["Color"])
        node_tree.links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
        smooth = math_node(node_tree, "MULTIPLY", image("MaskMap", "Non-Color").outputs["Alpha"],
                           settings.get("set_smooth", 1))
        node_tree.links.new(math_node(node_tree, "SUBTRACT", 1, smooth), bsdf.inputs["Roughness"])
    else:
        albedo = (*color, 1)
    if "splash_h" in settings:
        albedo = multiply_color(node_tree, albedo, z_splash(node_tree, uv, settings))
    if settings.get("runoff"):
        albedo = multiply_color(node_tree, albedo, runoff_factor(node_tree, 0.58 * settings.get("runoff_strength", 1)))
    if not isinstance(albedo, tuple):
        node_tree.links.new(albedo, bsdf.inputs["Base Color"])


def import_model(path, stage, sets):
    with path.open("rb") as f:
        length = struct.unpack_from("<I", f.read(20), 12)[0]
        exported = {mat["name"]: mat for mat in json.loads(f.read(length))["materials"]}
    bpy.ops.import_scene.gltf(filepath=str(path), merge_vertices=True)
    visible = None
    materials = set()
    for obj in bpy.context.selected_objects:
        obj.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ obj.matrix_world
        if len(obj.data.uv_layers) > 1:
            obj.data.uv_layers[1].name = "Runoff"
        obj.hide_render = obj.name.endswith(".lod1")
        if not obj.hide_render:
            visible = obj
        materials.update(slot.material for slot in obj.material_slots)
        obj.name = stage + "-" + obj.name
    for mat in materials:
        preview_material(mat, exported[mat.name], sets)
        mat.name = stage + "-" + mat.name
    if visible is None:
        raise ValueError(f"No LOD0 mesh in {path}")
    return visible


def ground_mesh(scene, data, anchor):
    tile = json.loads(TERRAIN.read_text(encoding="utf-8"))
    encoding = tile["encoding"]
    raw = np.memmap(REPO / encoding["file"], dtype="<u2", mode="r", shape=tuple(tile["samples"]))
    _, yl, _, yt = tile["bbox"]
    centre = (yt - yl) / 2

    def heights(e, n):
        # Extend the boundary elevation into the distant backdrop.
        x = np.clip(centre + e, 0, raw.shape[1] - 1)
        y = np.clip(centre - n, 0, raw.shape[0] - 1)
        i = np.minimum(np.floor(x).astype(int), raw.shape[1] - 2)
        j = np.minimum(np.floor(y).astype(int), raw.shape[0] - 2)
        fx, fy = x - i, y - j
        value = ((1 - fy) * ((1 - fx) * raw[j, i] + fx * raw[j, i + 1])
                 + fy * ((1 - fx) * raw[j + 1, i] + fx * raw[j + 1, i + 1]))
        return encoding["offset_m"] + encoding["scale_m_per_unit"] * value

    outline = np.array(data["footprint_local_en"])
    floor = np.median(heights(*outline.T))
    grid = np.arange(-140, 141, 1)
    e, n = np.meshgrid(grid + anchor[0], grid + anchor[1])
    z = heights(e, n) - floor
    dist = np.full(e.shape, np.inf)
    inside = np.zeros(e.shape, bool)
    for (ax, ay), (bx, by) in zip(outline, outline[1:]):
        dx, dy = bx - ax, by - ay
        along = np.clip(((e - ax) * dx + (n - ay) * dy) / (dx * dx + dy * dy), 0, 1)
        dist = np.minimum(dist, np.hypot(e - ax - along * dx, n - ay - along * dy))
        if dy:
            inside ^= ((ay > n) != (by > n)) & (e < ax + dx * (n - ay) / dy)
    dist[inside] = 0
    # Match the authored foundation operation. World road/yard conditioning
    # and placement of surrounding vegetation are outside this Blender scene.
    weight = np.clip(1 - dist / 5, 0, 1)
    z -= np.clip(z + 0.12, 0, 0.55) * weight**2 * (3 - 2*weight)
    v = np.column_stack((e.ravel() - anchor[0], n.ravel() - anchor[1], z.ravel()))
    row = len(grid)
    f = [(i, i + 1, i + 1 + row, i + row) for i in range(len(v) - row) if (i + 1) % row]
    mesh = bpy.data.meshes.new("NMT s8-09")
    mesh.from_pydata(v.tolist(), [], f)
    mesh.polygons.foreach_set("use_smooth", [True] * len(f))
    ground = bpy.data.objects.new(mesh.name, mesh)
    scene.collection.objects.link(ground)
    mat = bpy.data.materials.new("Podgląd murawy")
    mat.use_nodes = True
    tree = mat.node_tree
    uv = tree.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    noise = tree.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 0.56
    noise.inputs["Detail"].default_value = 5
    tree.links.new(uv, noise.inputs["Vector"])
    ramp = tree.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.050, 0.057, 0.022, 1)
    ramp.color_ramp.elements[1].color = (0.135, 0.154, 0.061, 1)
    tree.links.new(noise.outputs["Fac"], ramp.inputs[0])
    bsdf = tree.nodes.get("Principled BSDF")
    tree.links.new(ramp.outputs[0], bsdf.inputs["Base Color"])
    detail = tree.nodes.new("ShaderNodeTexNoise")
    detail.inputs["Scale"].default_value = 30
    tree.links.new(uv, detail.inputs["Vector"])
    bump = tree.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.32
    bump.inputs["Distance"].default_value = 0.021
    tree.links.new(detail.outputs["Fac"], bump.inputs["Height"])
    tree.links.new(bump.outputs[0], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.94
    mesh.materials.append(mat)
    bpy.ops.mesh.primitive_plane_add(size=2000, location=(0, 0, float(z.min()) - 0.075))
    bpy.context.object.data.materials.append(mat)

    def ground_level(point):
        x, y = (round(value) + 140 for value in point)
        return z[y, x]

    return ground_level


def camera_positions(data, dims, ground_level):
    anchor = Vector(dims["axis"]["origin_en"])
    wall = data["walls"][37]
    right, left = Vector(wall[0][:2]), Vector(wall[-2][:2])
    u = (right - left).normalized()
    outside = Vector((u.y, -u.x))
    door_centre = sum(dims["authored_overrides"]["doors_m"]["37"][:2]) / 2
    portal = left + u * door_centre - anchor
    eye = portal + outside * 10 + u * 2.25
    ground = ground_level(eye)
    close_target = portal + 0.6 * u

    w0, w1 = (Vector(data["walls"][32][i][:2]) - anchor for i in (0, -2))
    u = (w1 - w0).normalized()
    lookout = (w0 + w1) / 2 + Vector((-u.y, u.x)) * 30
    return (
        ("cab-10m", (*eye, ground + 2.6), (*close_target, 2.72), 47),
        ("cab-30m", (*lookout, ground_level(lookout) + 2.6), (-3.5, 5.7, 16.8), 60),
        ("aerial", (35, -48, 52), (-4, 4.7, 7.6), 45),
    )


def render_comparison(output, baseline, current, data, dims):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    preferences = bpy.context.preferences.addons["cycles"].preferences
    if "CUDA" in {kind[0] for kind in preferences.get_device_types(bpy.context)}:
        preferences.compute_device_type = "CUDA"
        preferences.refresh_devices()
        for device in preferences.devices:
            device.use = device.type == "CUDA"
        if any(device.use for device in preferences.devices):
            scene.cycles.device = "GPU"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 600
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.world = bpy.data.worlds.new("Światło dzienne")
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes["Background"]
    sets = json.loads(SPEC.read_text(encoding="utf-8"))["sets"]
    before = import_model(baseline, "before", sets)
    after = import_model(current, "after", sets)
    ground = ground_mesh(scene, data, dims["axis"]["origin_en"])
    cameras = camera_positions(data, dims, ground)
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.data.sensor_fit = "VERTICAL"
    scene.camera = camera
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (0.52, -0.65, -0.27)
    output.mkdir(parents=True, exist_ok=True)
    (output / "cameras.json").write_text(json.dumps(cameras, indent=2) + "\n", encoding="utf-8")
    for label, pos, target, fov in cameras:
        camera.location = pos
        camera.rotation_euler = (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.angle_y = math.radians(fov)
        for weather, (power, ambient, softness, sky) in WEATHER.items():
            sun.data.energy = power
            sun.data.angle = softness
            background.inputs["Strength"].default_value = ambient
            background.inputs["Color"].default_value = (*sky, 1)
            for stage, model in (("before", before), ("after", after)):
                before.hide_render = model != before
                after.hide_render = model != after
                scene.render.filepath = str(output / f"{label}-{weather}-{stage}.png")
                bpy.ops.render.render(write_still=True)
