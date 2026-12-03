"""B-141. Compare the rubber and wet mask from the TRAKT driver's eye in Blender.

blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/exterior/check_wiper_sweep.py -- OUTPUT
"""
import csv
import math
from pathlib import Path
import re
import sys

import bpy
import numpy as np
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import a6_export as export


ROOT = Path(export.REPO)
RUNTIME = ROOT / "game/Assets/_Project/Vehicle/Runtime"
PHASES = (0.125, 0.25, 0.5, 0.75, 0.875)
# Mask endpoints at the B-141 base 2ce5f728f, in (-local X, local Z).
BASE = (((0.05822, 0.13212), (0.84908, 0.14737)),
        ((0.05996, 0.13212), (0.87967, 0.14737)))
W, H = 480, 208


def override(source, name):
    values = re.search(rf"\b{name}\s*=\s*new Vector3\(([^)]+)\)", source)[1]
    return Vector(tuple(float(v.strip().removesuffix("f")) for v in values.split(",")))


def smooth(lo, hi, value):
    t = np.clip((value - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def stroke(phase):
    return 0.5 - 0.5 * math.cos(2 * math.pi * phase)


def to_world(value, frame):
    x, y, z = frame
    return value.x * x + value.y * y + value.z * z


class Blade:
    def __init__(self, index, corrected, depsgraph):
        body = export.B
        self.side = ("Left", "Right")[index]
        drive = (RUNTIME / "WiperDrive.cs").read_text(encoding="utf-8")
        binding = (RUNTIME / "WindscreenWipe.cs").read_text(encoding="utf-8")
        self.sweep = float(re.search(rf"{self.side}SweepDegrees\s*=\s*([\d.]+)f", drive)[1])
        boss = bpy.data.objects[f"wiper_pivot{index}"]
        lo, hi = export.bbox(export.world_verts(boss))
        self.pivot = (lo + hi) / 2
        n = body.CAB.normal_front(body.WS_Z0, self.pivot.x)
        up = Vector((0, -n.z, n.y)).normalized()
        frame = (up.cross(n).normalized(), n, up)
        axis_local = override(drive, f"{self.side}SweepAxis").normalized() if corrected else Vector((0, 1, 0))
        self.axis = to_world(axis_local, frame)
        # Match FromToRotation(axis, +Y) in the Unity binder.
        align = axis_local.rotation_difference(Vector((0, 1, 0)))
        self.x = to_world(align.inverted() @ Vector((-1, 0, 0)), frame)
        self.y = to_world(align.inverted() @ Vector((0, 0, 1)), frame)
        if corrected:
            ends = [align @ override(binding, f"k_{self.side}{end}") for end in ("Start", "Tip")]
            start, tip = (Vector((-p.x, p.z)) for p in ends)
        else:
            start, tip = map(Vector, BASE[index])
        along = (tip - start).normalized()
        across = Vector((-along.y, along.x))
        self.rows = np.array([along.x * self.x + along.y * self.y, across.x * self.x + across.y * self.y])
        self.offset = start.dot(across)
        self.inner2, self.outer2 = start.length_squared, tip.length_squared
        self.mask_tip = self.pivot + self.x * tip.x + self.y * tip.y
        rubber = bpy.data.objects[f"wiper_blade{index}"]
        self.mesh = BVHTree.FromObject(rubber, depsgraph)
        # wiper_blade() emits five vertices per ring, the first two are the foot.
        self.contacts = [(rubber.data.vertices[i].co + rubber.data.vertices[i + 1].co) / 2
                         for i in range(0, len(rubber.data.vertices), 5)]

    def rotation(self, phase):
        # Blender A2 frame and the Unity FBX pivot frame have opposite handedness.
        return Quaternion(self.axis, -math.radians(self.sweep * stroke(phase)))

    def measure(self, pane, eye, phase):
        rotation = self.rotation(phase)
        tip = self.pivot + rotation @ (self.contacts[-1] - self.pivot)
        virtual_tip = self.pivot + rotation @ (self.mask_tip - self.pivot)
        visible = pane.ray_cast(eye, (tip - eye).normalized())[0]
        mask = pane.ray_cast(virtual_tip - self.axis, self.axis)[0]
        if visible is None or mask is None:
            raise ValueError(f"{self.side} tip outside glass at phase {phase}")
        gaps = []
        for parked in self.contacts:
            posed = self.pivot + rotation @ (parked - self.pivot)
            hit = pane.ray_cast(Vector((posed.x, 3, posed.z)), Vector((0, -1, 0)))[0]
            if hit is None:
                raise ValueError(f"{self.side} rubber ring outside glass at phase {phase}")
            gaps.append((posed.y - hit.y) * 1000)
        return (visible - mask).length * 1000, min(gaps), max(gaps)

    def cleared(self, pane_points, phase):
        # TruckGlass.shader ClearedByBlade, full path, first 1.2 s cycle, rq_wet=1.
        x, y = ((pane_points - self.pivot[:]) @ self.rows.T).T
        r2 = x * x + y * y
        radial = smooth(self.inner2 - 0.005, self.inner2 + 0.005, r2)
        radial *= 1 - smooth(self.outer2 - 0.018, self.outer2 + 0.018, r2)
        park_x = np.sqrt(np.maximum(r2 - self.offset**2, 0))
        angle = np.degrees(np.arctan2(park_x * y - self.offset * x, park_x * x + self.offset * y + 1e-8))
        f, edge = angle / self.sweep, 2 / self.sweep
        sector = smooth(-edge, edge, f) * (1 - smooth(1 - edge, 1 + edge, f))
        along = np.clip(f, 0, 1)
        crossing = np.arccos(1 - 2 * along) / (2 * np.pi)
        returning = phase >= 0.5
        out = smooth(-edge, 0, (1 if returning else stroke(phase)) - along)
        back = smooth(-edge, 0, along - stroke(phase)) * returning * min((1 - stroke(phase)) / edge, 1)
        refill = 0.55 * 1.2
        return radial * sector * np.maximum(out * (1 - np.maximum(0, phase - crossing) * refill),
                                            back * (1 - np.maximum(0, phase - 1 + crossing) * refill))

    def silhouette(self, eye, rays, glass_pixels, phase):
        inverse = self.rotation(phase).inverted()
        origin = self.pivot + inverse @ (eye - self.pivot)
        return np.array([self.mesh.ray_cast(origin, inverse @ ray)[0] is not None
                         for ray, on_glass in zip(rays, glass_pixels) if on_glass])


def save_sheet(path, panels):
    # Middle gutter separates before/after, horizontal gutters separate phases.
    rows = []
    for before, after in panels:
        rows.append(np.hstack((before, np.ones((H, 4, 4)), after)))
        rows.append(np.ones((4, 2 * W + 4, 4)))
    sheet = np.vstack(rows[:-1])
    image = bpy.data.images.new("Wiper sweep diagnostic", width=sheet.shape[1], height=sheet.shape[0])
    image.pixels.foreach_set(np.float32(sheet[::-1]).ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()


def main(output):
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    export.G.STATE["coll"] = bpy.context.scene.collection
    # Keep this probe geometry-only. The normal material library bakes truck textures.
    material = bpy.data.materials.new("B-141 geometry probe")
    export.G.mat = lambda _: material
    export.B.cab_shell()
    export.B.glazing()
    export.B.wipers()
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    pane = BVHTree.FromObject(bpy.data.objects["windscreen"], depsgraph)
    eye = export.G.EYE
    versions = {name: [Blade(i, name == "after", depsgraph) for i in range(2)]
                for name in ("before", "after")}
    with (output / "sweep.csv").open("w", newline="", encoding="utf-8") as file:
        csv_out = csv.writer(file)
        csv_out.writerow(("version", "side", "phase", "tip_error_mm", "min_depth_mm", "max_depth_mm"))
        for name, blades in versions.items():
            for blade in blades:
                measurements = []
                for i in range(401):
                    phase = i / 400
                    values = blade.measure(pane, eye, phase)
                    csv_out.writerow((name, blade.side, phase, *(round(x, 4) for x in values)))
                    measurements.append(values)
                worst = max(measurements)
                print(f"{name} {blade.side}: max tip error {worst[0]:.2f} mm, "
                      f"depth {min(v[1] for v in measurements):+.2f} to {max(v[2] for v in measurements):+.2f} mm")
                # WORKING_VALUE, offline guard for the projection at the design eye.
                if name == "after" and worst[0] > 15:
                    raise ValueError(f"{blade.side} exceeds the 15 mm tip-error limit")

    # Rays from the design eye through an image plane parallel to the cab front.
    rays = [(Vector((x, 1.35, z)) - eye).normalized()
            for z in np.linspace(2.94, 1.92, H) for x in np.linspace(-1.22, 1.22, W)]
    hits = [pane.ray_cast(eye, ray)[0] for ray in rays]
    pixels = np.array([hit is not None for hit in hits])
    points = np.array([hit[:] for hit in hits if hit is not None])
    panels = []
    for phase in PHASES:
        pair = []
        for blades in versions.values():
            cleared = np.maximum(*(blade.cleared(points, phase) for blade in blades))
            solid = np.logical_or(*(blade.silhouette(eye, rays, pixels, phase) for blade in blades))
            img = np.ones((W * H, 4))
            img[:, :3] = (0.10, 0.11, 0.13)
            colors = np.array((0.26, 0.36, 0.44)) + cleared[:, None] * np.array((0.64, 0.53, 0.32))
            colors[solid] = (0.93, 0.37, 0.19)
            img[pixels, :3] = colors
            pair.append(img.reshape(H, W, 4))
        panels.append(pair)
    save_sheet(output / "blender-before-after.png", panels)


if __name__ == "__main__":
    main(Path(sys.argv[sys.argv.index("--") + 1]).resolve())
