"""Blender EEVEE views of the High-detail synthetic footing cutaway."""

import json
from pathlib import Path

import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parent


def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1.)
    shader.inputs["Roughness"].default_value = .82
    return mat


def box(name, bounds, offset, mat):
    x0, x1, y0, y1, z0, z1 = bounds
    bpy.ops.mesh.primitive_cube_add(size=1, location=(offset + (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2))
    obj = bpy.context.object
    obj.name = name
    obj.scale = (x1 - x0, y1 - y0, z1 - z0)
    obj.data.materials.append(mat)


def terrain(rows, offset, mat):
    cols = len(rows[0])
    vertices = [(x + offset, y, z) for row in rows for x, y, z in row]
    faces = [(a, a + 1, a + cols + 1, a + cols)
             for i in range(len(rows) - 1) for j in range(cols - 1) for a in (i * cols + j,)]
    # Close the cut face so the footing's overlap with the ground is visible.
    base = len(vertices)
    vertices.extend((x + offset, y, -.2) for x, y, _ in rows[0])
    faces.extend((j, base + j, base + j + 1, j + 1) for j in range(cols - 1))
    mesh = bpy.data.meshes.new("Przekrój terenu")
    mesh.from_pydata(vertices, [], faces)
    obj = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat)


def look(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x, scene.render.resolution_y = 960, 480
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Światło")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (.20, .24, .28, 1.)
    soil = material("Przekrój gruntu", (.24, .18, .10))
    concrete = material("Beton stopy", (.29, .31, .33))
    stem = material("Beton trzonu", (.47, .46, .43))
    cutaway = json.loads((OUT / "model-przekroju.json").read_text(encoding="utf-8"))
    for offset, (label, data) in zip((-2.0, 2.0), cutaway.items()):
        x0, x1, cut, y1, bottom, top = data["foot"]
        terrain(data["terrain"], offset, soil)
        # Pull the cutaway face forward by 2 cm so it does not flicker against the soil face.
        box(label + " · stopa", [x0, x1, cut - .02, y1, bottom, top], offset, concrete)
        box(label + " · fragment trzonu", [-.59, .59, cut - .02, 2.42, top, 4.12], offset, stem)

    bpy.ops.object.camera_add(location=(1.45, -14., 7.3))
    scene.camera = bpy.context.object
    look(scene.camera, (0., 1.65, 2.0))
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 8.6
    bpy.ops.object.light_add(type="SUN", location=(-5., -4., 7.))
    sun = bpy.context.object
    look(sun, (0., 1.6, 0.))
    bpy.ops.object.light_add(type="AREA", location=(1., -3., 9.))
    fill = bpy.context.object
    fill.data.shape = "DISK"
    look(fill, (0., 1.6, 1.))
    for weather, sunlight, fill_w, fill_size in (("clear", 2.3, 800, 4.), ("overcast", .12, 2900, 12.)):
        sun.data.energy = sunlight
        fill.data.energy = fill_w
        fill.data.size = fill_size
        scene.render.filepath = str(OUT / f"high-{weather}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
