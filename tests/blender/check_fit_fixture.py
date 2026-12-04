"""Generate the synthetic interior FBX fixtures for test_check_fit.py."""

import sys


def export_fixture(case, output):
    import bpy

    bpy.ops.wm.read_factory_settings(use_empty=True)
    anchor = bpy.data.objects.new("CAB_MOUNT_REF", None)
    bpy.context.collection.objects.link(anchor)

    def add_mesh(name, triangles):
        mesh = bpy.data.meshes.new(name)
        verts = [point for triangle in triangles for point in triangle]
        faces = [(i, i + 1, i + 2) for i in range(0, len(verts), 3)]
        mesh.from_pydata(verts, [], faces)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.parent = anchor

    # Local FBX coordinates relative to CAB_MOUNT_REF (A2 y=0.225, z=1.15 m).
    beyond_glass = ((-0.01, 1.325, 1.35), (0.01, 1.325, 1.35), (0, 1.325, 1.36))
    if case == "filtered-only":
        for name in ("CAB_ShellPlaceholder_LOD1", "CAB_Glass_Windows_LOD1", "MIRROR_Debug"):
            add_mesh(name, [beyond_glass])
    elif case == "glass-penetration":
        # Keep the total outside fraction within budget so only the glazing rule can fail.
        inside = [
            ((x / 100, y / 100, 1.25), (x / 100 + 0.002, y / 100, 1.25),
             (x / 100, y / 100 + 0.002, 1.25))
            for x in range(-10, 10)
            for y in range(25)
        ]
        add_mesh("CAB_Interior_LOD1", [*inside, beyond_glass])
    bpy.ops.export_scene.fbx(filepath=output, object_types={"EMPTY", "MESH"}, add_leaf_bones=False)


if __name__ == "__main__":
    export_fixture(*sys.argv[sys.argv.index("--") + 1:])
