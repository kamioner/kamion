"""Verify the standalone High and Low rail catenary GLBs in Blender."""

import hashlib
import json
from pathlib import Path
import sys

import bpy

source = Path(sys.argv[sys.argv.index("--") + 1])
profiles = json.loads((source / "geometry-audit.json").read_bytes())["profiles"]

for quality, expected in profiles.items():
    path = source / f"dw671-line38-{quality}.glb"
    assert hashlib.sha256(path.read_bytes()).hexdigest() == expected["glb_sha256"]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    for obj in meshes:
        obj.data.calc_loop_triangles()
    actual = {obj.name.rsplit(f"_{quality}_", 1)[-1]: len(obj.data.loop_triangles) for obj in meshes}
    assert actual == {chunk: info["triangles"] for chunk, info in expected["chunks"].items()}
    print(quality, f"{len(meshes)} meshes", f"{sum(actual.values())} triangles", actual)
