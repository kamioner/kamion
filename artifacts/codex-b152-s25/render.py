"""Render the generated crop in Blender with matched cameras and lighting."""
import json
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent


def xyz(enh):
    east, north, up = enh
    return Vector((-east, -north, up))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(HERE / "wycinek.glb"))
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 16
    scene.render.resolution_x = 760
    scene.render.resolution_y = 456
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    sky = bpy.data.worlds.new("Sky")
    scene.world = sky
    # Ambient light in EEVEE is rendered using a baked volume around the crop.
    sky.use_nodes = True
    bg = sky.node_tree.nodes.get("Background")
    sun = bpy.data.lights.new("Sun", "SUN")
    sun_obj = bpy.data.objects.new("Sun", sun)
    scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = Vector((-0.55, .35, -1)).to_track_quat("-Z", "Y").to_euler()
    fill = bpy.data.lights.new("Sky fill", "SUN")
    fill.energy = .55
    fill_obj = bpy.data.objects.new("Sky fill", fill)
    fill_obj.rotation_euler = Vector((0.3, -.35, -1)).to_track_quat("-Z", "Y").to_euler()
    fill.use_shadow = False
    scene.collection.objects.link(fill_obj)
    data = bpy.data.cameras.new("Crop")
    camera = bpy.data.objects.new("Crop", data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    data.lens_unit = "FOV"
    data.clip_end = 400
    import math
    shots = json.loads((HERE / "pomiary.json").read_text(encoding="utf-8"))["cameras"]
    for light, energy, blur, color in (("clear", 2.4, .04, (.32, .48, .70)),
                                       ("overcast", .85, .45, (.58, .63, .67))):
        sun.energy, sun.angle = energy, blur
        bg.inputs[0].default_value = (*color, 1)
        fill.energy = .55 if light == "clear" else 1.15
        for side in ("przed", "po"):
            bpy.data.objects["przed"].hide_render = side != "przed"
            bpy.data.objects["po"].hide_render = side != "po"
            for entry in shots:
                camera.location = xyz(entry["pos"])
                camera.rotation_euler = (xyz(entry["look_at"]) - camera.location).to_track_quat("-Z", "Y").to_euler()
                data.angle = math.radians(entry["fov_deg"])
                scene.render.filepath = str(HERE / f"{entry['id']}-{light}-{side}.png")
                bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
