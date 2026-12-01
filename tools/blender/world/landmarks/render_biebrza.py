"""Headless Blender control render of the same isolated A/B stage used in Unity."""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_radule_church import REPO, apply_preview_maps

ARTIFACT = REPO / "artifacts/codex-hero-biebrza-s25"


def main():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.gltf(filepath=str(ARTIFACT / "preview.glb"))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    catalog = json.loads((ARTIFACT / "materials.json").read_text(encoding="utf-8"))
    cameras = json.loads((ARTIFACT / "cameras.json").read_text(encoding="utf-8"))["cameras"]
    for mat in bpy.data.materials:
        spec = catalog.get(mat.name)
        if spec and mat.use_nodes:
            apply_preview_maps(mat, spec, mat.node_tree.nodes.get("Principled BSDF"))
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    scene.render.resolution_percentage = 100
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.data.sensor_fit = "VERTICAL"
    scene.camera = camera
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (.46, -.58, -.65)
    bpy.ops.object.light_add(type="AREA", location=(0, 0, 75))
    fill = bpy.context.object
    fill.data.shape = "DISK"
    fill.data.size = 165
    scene.world.use_nodes = True
    target = ARTIFACT / "blender"
    target.mkdir(exist_ok=True)
    for weather, energy, fill_energy, angle, sky in (
        ("clear", 2.45, 220000, .035, (.26, .40, .56)),
        ("overcast", .30, 690000, .80, (.47, .51, .56)),
    ):
        sun.data.energy = energy
        sun.data.angle = angle
        fill.data.energy = fill_energy
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*sky, 1)
        for entry in cameras:
            e, n, z = entry["pos"]
            x, y, h = entry["look_at"]
            camera.location = (-e, -n, z)
            camera.rotation_euler = (Vector((-x, -y, h)) - camera.location).to_track_quat("-Z", "Y").to_euler()
            camera.data.lens = camera.data.sensor_height / (2 * math.tan(math.radians(entry["fov_deg"]) / 2))
            for tag in ("before", "after"):
                for obj in meshes:
                    obj.hide_render = not obj.name.startswith(("site_", tag + "_"))
                scene.render.filepath = str(target / f"{tag}-{weather}-{entry['id']}.png")
                bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
