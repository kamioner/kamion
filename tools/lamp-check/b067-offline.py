"""Render rear lamp state comparisons from the exported meshes using Blender's BVH.

Run from the repo root: blender -b --python-exit-code 1 --python tools/lamp-check/b067-offline.py -- <output>
"""
import csv
import re
import struct
import sys
import zlib
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SIZE = (238, 110)
ROOT = Path.cwd()
PHOTOMETRY = (ROOT / "game/Assets/_Project/Vehicle/Runtime/LampPhotometry.cs").read_text(encoding="utf-8-sig")
LIGHTS = (ROOT / "game/Assets/_Project/Vehicle/Runtime/TruckLights.cs").read_text(encoding="utf-8-sig")
DUSK = (ROOT / "game/Assets/_Project/Rendering/Settings/Lighting/LP_Dusk.asset").read_text(encoding="utf-8-sig")
EXPORTS = {"tractor": "exterior/export/SM_TruckExterior", "trailer": "trailer/export/SM_Trailer"}
GROUPS = {4: "ind_l", 5: "ind_r", 6: "tail_brake", 7: "reverse", 9: "marker_side", 10: "marker_rear",
          14: "fog_rear", 16: "tail", 17: "stop"}
REC709 = np.array([0.2126, 0.7152, 0.0722])


def constant(name, source=PHOTOMETRY):
    return float(re.search(rf"\b{name}\s*[:=]\s*([0-9.e+]+)f?\b", source)[1])


def colour(name):
    match = re.search(rf"{name}Linear = {{ ([^}}]+) }}", PHOTOMETRY)
    return np.array([float(c.strip().removesuffix("f")) for c in match[1].split(",")])


def emission(group, exposure, brake):
    """CPU counterpart of TruckLampHueLimitRef at lens hdr=disp=1."""
    levels = {4: "IndicatorNits", 5: "IndicatorNits", 6: "BrakeNits" if brake else "TailNits",
              7: "ReverseNits", 9: "MarkerNits", 10: "MarkerNits", 14: "RearFogNits", 16: "TailNits", 17: "BrakeNits"}
    rgb = colour("Amber" if group in (4, 5, 9) else "White" if group == 7 else "Red")
    unit = constant("NitsPerEncodedUnit", LIGHTS)
    decoded = np.asarray(rgb * constant(levels[group]) / unit, dtype=np.float16).astype(float) * unit
    reference = constant("BrakeNits") if group in (6, 10, 16, 17) else 0
    limit_input = max(decoded.max(), reference) * exposure
    knee, ceiling = constant("HueKnee"), constant("HueCeiling")
    over = max(0, limit_input - knee)
    limited = min(limit_input, knee) + over / (1 + over / (ceiling - knee))
    return decoded * exposure * limited / limit_input


def view_mesh(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
    vertices, triangles, groups, materials, lamp_z = [], [], [], [], []
    for obj in bpy.context.selected_objects:
        if obj.type != "MESH" or obj.name.startswith(("COL_", "GLASS_")):
            continue
        mesh = obj.data
        uv = mesh.uv_layers.get("Data")
        offset = len(vertices)
        coords = [obj.matrix_world @ vertex.co for vertex in mesh.vertices]
        vertices.extend(coords)
        mesh.calc_loop_triangles()
        for tri in mesh.loop_triangles:
            group = 0
            if uv:
                samples = [uv.data[index].uv for index in tri.loops]
                candidate = round(samples[0].x)
                if candidate in GROUPS and all(round(p.x) == candidate and p.y >= 0.5 for p in samples):
                    group = candidate
            if group in (6, 16):
                lamp_z.extend(coords[index].z for index in tri.vertices)
            groups.append(group)
            triangles.append(tuple(offset + index for index in tri.vertices))
            materials.append(obj.material_slots[tri.material_index].name.lower() if obj.material_slots else "")
    assert lamp_z, path
    bvh = BVHTree.FromPolygons(vertices, triangles, all_triangles=True)
    width, height = SIZE
    direction = Vector((0, 1, 0))
    eye_y = min(v.y for v in vertices) - 1
    centre_z = (min(lamp_z) + max(lamp_z)) / 2
    group_map = np.zeros((height, width), dtype=np.int16)
    reflected = np.empty((height, width, 3))
    for row in range(height):
        for col in range(width):
            origin = Vector(((col + 0.5 - width / 2) * 2.85 / width, eye_y,
                             centre_z + (height / 2 - row - 0.5) * 2.85 / width))
            _, normal, face, _ = bvh.ray_cast(origin, direction)
            if face is None:
                reflected[row, col] = (0.008, 0.012, 0.017)
                continue
            group_map[row, col] = groups[face]
            # WORKING_VALUE: reflected scene proxy at dusk. Keep it fixed across switches.
            if groups[face] == 7:
                base = (0.024, 0.025, 0.028)
            elif groups[face] in (4, 5, 9):
                base = (0.027, 0.014, 0.008)
            elif groups[face]:
                base = (0.026, 0.011, 0.012)
            elif any(key in materials[face] for key in ("rubber", "lamp", "trim", "lens")):
                base = (0.014, 0.016, 0.018)
            else:
                base = (0.037, 0.041, 0.046)
            reflected[row, col] = np.asarray(base) * (0.55 + 0.45 * abs(normal.y))
    return group_map, reflected


def png(path, linear):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    x = np.clip(linear, 0, 1)
    srgb = np.where(x < 0.0031308, x * 12.92, 1.055 * x**(1 / 2.4) - 0.055)
    rgb = np.rint(255 * srgb).astype(np.uint8)
    height, width, _ = rgb.shape
    rows = b"".join(b"\0" + row.tobytes() for row in rgb)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
                     + chunk(b"sRGB", b"\0") + chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def render(reflected, group_map, active, exposure, brake):
    image = reflected.copy()
    for group in active:
        image[group_map == group] += emission(group, exposure, brake)
    return image


def run(output):
    with (ROOT / "tools/lamp-check/b067-states.csv").open(newline="") as source:
        states = list(csv.DictReader(source))
    dusk_ev = constant("ev100", DUSK)
    exposure = 1 / (1.2 * 2 ** dusk_ev)
    output.mkdir(parents=True, exist_ok=True)
    with (output / "obrysowe-emisja.csv").open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["group", "chamber", "r_linear", "g_linear", "b_linear", "y709_emission"])
        for group in (9, 10):
            rgb = emission(group, exposure, False)
            writer.writerow([group, GROUPS[group], *[f"{v:.6f}" for v in rgb], f"{rgb @ REC709:.6f}"])
    with (output / "pomiary-offline.csv").open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["tier", "vehicle", "case", "group", "chamber", "active", "pixels",
                         "ev100", "exposure", "r_linear", "g_linear", "b_linear", "y709", "y709_off", "clip_pixels"])
        for tier, lod in (("High", 0), ("Low", 2)):
            for vehicle, asset in EXPORTS.items():
                stem = f"{tier}-{vehicle}"
                group_map, reflected = view_mesh(ROOT / f"art-source/truck/{asset}_LOD{lod}.fbx")
                expected = {4, 5, 6, 7, 14} if vehicle == "tractor" else {4, 5, 7, 14, 16, 17}
                assert expected <= set(np.unique(group_map)), (stem, np.unique(group_map))
                frames = []
                for case in states:
                    active = {int(group) for group in case["active"].split(",") if group}
                    image = render(reflected, group_map, active, exposure, case["case"] == "brake")
                    frames.append(image)
                    for group, label in GROUPS.items():
                        mask = group_map == group
                        if not mask.any():
                            continue
                        pixels = image[mask]
                        rgb = pixels.mean(axis=0)
                        writer.writerow([tier, vehicle, case["case"], group, label, int(group in active),
                                         len(pixels), dusk_ev, f"{exposure:.8f}", *[f"{v:.6f}" for v in rgb],
                                         f"{rgb @ REC709:.6f}", f"{reflected[mask].mean(axis=0) @ REC709:.6f}",
                                         np.count_nonzero(np.any(pixels >= 1, axis=1))])
                # Four columns per row. The first 16 CSV cases follow row-major order.
                png(output / f"{stem}-dusk-matrix.png",
                    np.vstack([np.hstack(frames[start:start + 4]) for start in range(0, 16, 4)]))
                png(output / f"{stem}-dusk-przed-po.png", np.hstack([frames[0], frames[15], frames[16], frames[17]]))
                if tier == "High":
                    # WORKING_VALUE comparative conditions, as in the B-085 offline study.
                    for name, ev, ambient in (("clear", 15.0, 6.0), ("overcast", 12.0, 3.8)):
                        baseline = np.clip(reflected * ambient, 0, 1)
                        after = render(baseline, group_map, {4, 5, 6, 7, 9, 10, 14, 16}, 1 / (1.2 * 2 ** ev), False)
                        png(output / f"{stem}-{name}-przed-po.png", np.hstack([baseline, after]))


if __name__ == "__main__":
    run(Path(sys.argv[sys.argv.index("--") + 1]))
