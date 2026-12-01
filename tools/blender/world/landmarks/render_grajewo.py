"""Render the production GLBs over the same isolated A/B stage used by Unity."""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_radule_church import M, REPO, apply_preview_maps

ARTIFACT = REPO / "artifacts/codex-hero-grajewo-s25"
LANDMARKS = REPO / "art-source/world/landmarks"


def load(path):
    seen = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    return {obj.name: obj for obj in bpy.data.objects if obj.type == "MESH" and obj not in seen}


def world_pose(p):
    return Vector((-p[0], -p[1], p[2]))


def nearest_lod(camera, nodes, lod_ends):
    position = world_pose(camera["pos"])
    result = []
    for family, options in nodes.items():
        end = lod_ends[family]
        distance = (position - options[0].location).length
        lod = sum(distance > d for d in end)
        if lod < len(options):
            result.append(options[lod])
    return result


def main(artifact=ARTIFACT, site="grajewo", after_nodes=("fence", "paving"), lod_ends=None, texture_sets=None):
    if lod_ends is None:
        lod_ends = {"church": (105, 420), "belfry": (82.5, 675), "square": (67.5, 240)}
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    data = json.loads((artifact / "gis-placement.json").read_text(encoding="utf-8"))
    stage = load(artifact / "preview.glb")
    nodes = {}
    for entry in data["preview_instances"]:
        proto = entry["p"]
        asset = proto.removeprefix("landmark_")
        lods = load(LANDMARKS / asset / f"{asset}.glb")
        for obj in lods.values():
            obj.location = world_pose(entry["pos"])
        nodes[asset.removeprefix(site + "_")] = [lods[name] for name in sorted(lods)]
    for material in bpy.data.materials:
        key = material.name.split(".")[0]
        spec = M.get(key)
        if spec is None or not material.use_nodes:
            continue
        shader = material.node_tree.nodes.get("Principled BSDF")
        default_tile = (texture_sets or {}).get(spec.get("texture_set"), {}).get("tile_m")
        apply_preview_maps(material, spec, shader, tile_m=spec.get("set_tile_m", default_tile) if texture_sets else None)
        if spec.get("texture") == "fence_mesh":
            tex = material.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(str(REPO / "art-source/world/textures/fence_mesh.png"), check_existing=True)
            material.node_tree.links.new(tex.outputs["Alpha"], shader.inputs["Alpha"])
            material.surface_render_method = "DITHERED"

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.render.resolution_x = 960
    scene.render.resolution_y = 540
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.data.sensor_fit = "VERTICAL"
    scene.camera = camera
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (.46, -.58, -.65)
    bpy.ops.object.light_add(type="AREA", location=(0, 0, 70))
    fill = bpy.context.object
    fill.data.shape = "DISK"
    fill.data.size = 165
    scene.world.use_nodes = True
    target = artifact / "blender"
    target.mkdir(exist_ok=True)
    meshes = [*stage.values(), *(o for lods in nodes.values() for o in lods)]
    for weather, energy, fill_energy, angle, sky in (
        ("clear", 2.45, 220000, .035, (.26, .40, .56)),
        ("overcast", .30, 690000, .80, (.47, .51, .56)),
    ):
        sun.data.energy = energy
        sun.data.angle = angle
        fill.data.energy = fill_energy
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*sky, 1)
        for entry in data["cameras"]:
            camera.location = world_pose(entry["pos"])
            camera.rotation_euler = (world_pose(entry["look_at"]) - camera.location).to_track_quat("-Z", "Y").to_euler()
            camera.data.lens = camera.data.sensor_height / (2 * math.tan(math.radians(entry["fov_deg"]) / 2))
            for mode, shown in (("before", [stage["baseline"], stage["baseline_fence"]]),
                                ("after", [*(stage[name] for name in after_nodes), *nearest_lod(entry, nodes, lod_ends)])):
                for obj in meshes:
                    obj.hide_render = obj != stage["context"] and obj not in shown
                scene.render.filepath = str(target / f"{mode}-{weather}-{entry['id']}.png")
                bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
