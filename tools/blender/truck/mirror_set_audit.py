"""Sample the six R46 mirror roles on the straight, parked TRAKT set (Blender).

Run from the repo root:
    blender -b --factory-startup --python-exit-code 1 -P tools/blender/truck/mirror_set_audit.py -- --report OUTPUT.json

The exterior LOD0 manifest must declare each of the six mirror roles once.

Frustum follows MirrorFieldOfVisionTests and the builder's adjustment. Two
visibility estimates cast rays from the virtual camera and from the reflective
surface against the three LOD0 FBXs, excluding glazing, colliders and the mirror
glass itself. The latter follows the approximation in mirror_field.py.

comparison_grid uses the same ground samples and orientation as grid.
Within the frustum, "." is clear by both methods, "C" only by the camera,
"A" only from the aperture (glass), and "#" is blocked by both.
"o" marks samples outside the frustum and a space marks excluded points.
joint_unoccluded counts the samples clear by both methods.
"""
import argparse
from collections import Counter
import json
import math
from pathlib import Path
import re
import sys

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import check_fit as CF
from mirror_field import u2a

ROOT = Path(CF.REPO)
ART = ROOT / "art-source/truck"
EXT = ART / "exterior/export"
N = 41
MIRROR_ROLES = {
    "MIRROR_MainL", "MIRROR_MainR", "MIRROR_WideL", "MIRROR_WideR",
    "MIRROR_Kerb", "MIRROR_Front",
}
VISIBILITY_SYMBOLS = {
    (True, True): ".",
    (True, False): "C",
    (False, True): "A",
    (False, False): "#",
}


def build_bvh(vehicles):
    vertices, faces, owners = [], [], []
    bounds = {}
    for label, path, offset, skip in vehicles:
        objects = CF.import_fbx(str(path), offset)
        bpy.context.view_layer.update()
        for obj in objects:
            if obj.type != "MESH" or obj.name.startswith(("COL_", *skip)):
                continue
            mesh = obj.data
            mesh.calc_loop_triangles()
            name = obj.name.split("_LOD")[0]
            points = [obj.matrix_world @ v.co for v in mesh.vertices]
            if name.startswith("MIRROR_"):
                bounds[name] = points
                continue
            offset_index = len(vertices)
            vertices.extend(points)
            for triangle in mesh.loop_triangles:
                mat = mesh.materials[triangle.material_index].name if mesh.materials else ""
                if "Glass" in mat:
                    continue
                faces.append([offset_index + i for i in triangle.vertices])
                owners.append(f"{label}/{name}")
    return BVHTree.FromPolygons(vertices, faces, all_triangles=True), owners, bounds


def mirror_view(role, part, eye, wheelbase, aims, adjust_limit, points):
    glass = u2a(part["pivot_unity_vehicle"]) - Vector((0, wheelbase, 0))
    normal = u2a(part["normal_unity_vehicle"]).normalized()
    glass_up = u2a(part["axes_unity_vehicle"]["Y"]).normalized()
    angle = 0.0
    if role in aims:
        yaw, pitch = (math.radians(v) for v in aims[role])
        axis = Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
        target = (axis - (glass - eye).normalized()).normalized()
        turn = normal.rotation_difference(target)
        angle = math.degrees(turn.angle)
        if angle > adjust_limit:
            raise ValueError(f"{role}: builder adjustment {angle:.2f} exceeds {adjust_limit:.2f} deg")
        normal, glass_up = turn @ normal, turn @ glass_up
        points = [glass + turn @ (p - glass) for p in points]
    camera = eye - 2 * (eye - glass).dot(normal) * normal
    forward = (glass - camera).normalized()
    right = forward.cross(glass_up).normalized()
    up = right.cross(forward).normalized()
    width, height = part["size_m"]
    radius = 1.8 if "Main" in role else 0.35 if "Wide" in role else 0.3
    distance = (glass - camera).length
    half_angles = [math.atan(size / (2 * distance)) + size / radius for size in (width, height)]
    near = 0.1
    if "Main" in role or "Wide" in role:
        # NearClipBeyondGlass projects the world AABB, including its empty corners.
        bound_corner = Vector((max if f > 0 else min)(p[i] for p in points) for i, f in enumerate(forward))
        near = max(0.1, (bound_corner - camera).dot(forward) + 0.02)
    # Keep the aperture basis on the adjusted glass, with signs matching the camera axes.
    glass_right = normal.cross(glass_up).normalized()
    if glass_right.dot(right) < 0:
        glass_right.negate()
    if glass_up.dot(up) < 0:
        glass_up.negate()
    aperture = (glass, glass_right * (width / 2), glass_up * (height / 2))
    return camera, forward, right, up, half_angles, near, angle, aperture


def regions(role, eye, side, front):
    if role.endswith(("L", "R")):
        s = 1 if role.endswith("R") else -1
        strips = (("bliskie", 1, 4, 30), ("dalekie", 5, 30, 60)) if "Main" in role else (
            ("bliskie", 4.5, 1.5, 10), ("dalekie", 15, 10, 25))
        return [(name, s * side, s * (side + width), eye.y - far, eye.y - near)
                for name, width, near, far in strips]
    if role == "MIRROR_Kerb":
        return [("pobocze", side, side + 2, eye.y - 1.75, min(eye.y + 1, front))]
    return [("przód", -side, side + 2, front, front + 2)]


def field(view, region, role, side, front, bvh, owners):
    camera, forward, right, up, angles, near, _, aperture = view
    centre, axis_x, axis_y = aperture
    tan_h, tan_v = map(math.tan, angles)
    name, x0, x1, y0, y1 = region
    total, projected = 0, 0
    blockers, aperture_blockers = Counter(), Counter()
    grid, comparison_grid = [], []
    for j in range(N):
        y = y1 + (y0 - y1) * j / (N - 1)
        row, comparison_row = "", ""
        for i in range(N):
            x = x0 + (x1 - x0) * i / (N - 1)
            if role == "MIRROR_Front" and x > side and math.hypot(x - side, y - front) > 2:
                row += " "
                comparison_row += " "
                continue
            total += 1
            ground = Vector((x, y, 0))
            ray = ground - camera
            depth = ray.dot(forward)
            if depth <= near:
                row += "o"
                comparison_row += "o"
                continue
            u, v = ray.dot(right) / (tan_h * depth), ray.dot(up) / (tan_v * depth)
            if abs(u) > 1 or abs(v) > 1:
                row += "o"
                comparison_row += "o"
                continue
            projected += 1
            start = ray * (near / depth)
            _, _, index, _ = bvh.ray_cast(camera + start, ray.normalized(), (ray - start).length - 1e-4)
            camera_clear = index is None
            if camera_clear:
                row += "."
            else:
                blockers[owners[index]] += 1
                row += "#"
            surface = centre + axis_x * u + axis_y * v
            reflected = ground - surface
            direction = reflected.normalized()
            # Start 20 mm past the glass and stop 10 mm above the target segment end (mirror_field.py).
            _, _, index, _ = bvh.ray_cast(surface + direction * 0.02, direction, reflected.length - 0.03)
            aperture_clear = index is None
            if not aperture_clear:
                aperture_blockers[owners[index]] += 1
            comparison_row += VISIBILITY_SYMBOLS[camera_clear, aperture_clear]
        grid.append(row)
        comparison_grid.append(comparison_row)
    return {"region": name, "bounds_m": [x0, x1, y0, y1], "samples": total, "in_frustum": projected,
            "unoccluded": projected - sum(blockers.values()), "blockers": dict(blockers.most_common()), "grid": grid,
            "aperture_unoccluded": projected - sum(aperture_blockers.values()),
            "aperture_blockers": dict(aperture_blockers.most_common()),
            "comparison_grid": comparison_grid,
            "joint_unoccluded": sum(row.count(".") for row in comparison_grid)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--exterior", type=Path, default=EXT / "SM_TruckExterior_LOD0.fbx")
    parser.add_argument("--trailer", type=Path, default=ART / "trailer/export/SM_Trailer_LOD0.fbx")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    manifest = args.exterior.with_name("truck_exterior_manifest.json")
    lod = json.loads(manifest.read_text(encoding="utf-8"))["lods"]["LOD0"]
    mirrors = [part for part in lod["objects"].values() if part["role"].startswith("MIRROR_")]
    counts = Counter(part["role"] for part in mirrors)
    problems = []
    for label, roles in (
        ("missing", MIRROR_ROLES - counts.keys()),
        ("duplicate", [role for role, count in counts.items() if count > 1]),
        ("unexpected", counts.keys() - MIRROR_ROLES),
    ):
        if roles:
            problems.append(f"{label} roles: {', '.join(sorted(roles))}")
    if problems:
        parser.error(f"{manifest} (LOD0): " + "; ".join(problems))

    dims = json.loads((ART / "dims.json").read_text(encoding="utf-8"))["values"]
    wheelbase = dims["wheelbase_m"]["value"]
    front = dims["front_overhang_m"]["value"]
    side = dims["max_width_m"]["value"] / 2
    hitch = dims["fifth_wheel_lead_m"]["value"] - wheelbase
    eye = u2a(lod["empties"]["EYE_POINT"]["position_unity_vehicle"]) - Vector((0, wheelbase, 0))
    code = (ROOT / "game/Assets/_Project/Editor/Setup/TruckAssetBuilder.cs").read_text(encoding="utf-8")
    aims = {key: (float(yaw), float(pitch)) for key, yaw, pitch in
            re.findall(r'\{ "(MIRROR_\w+)", \((-?[\d.]+)f, (-?[\d.]+)f\) \}', code)}
    adjust_limit = float(re.search(r"AdjustRangeDeg = ([\d.]+)f;", code)[1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bvh, owners, bounds = build_bvh([
        ("ciągnik", args.exterior, (0, -wheelbase, 0), ()),
        ("kabina", ART / "interior/export/SM_CabInterior_LOD0.fbx", CF.CAB_MOUNT_A2, CF.INT_SKIP),
        ("naczepa", args.trailer, (0, hitch, 0), ()),
    ])
    results = {}
    for part in mirrors:
        role = part["role"]
        view = mirror_view(role, part, eye, wheelbase, aims, adjust_limit, bounds[role])
        cone = [round(math.degrees(2 * a), 2) for a in view[4]]
        measures = [field(view, r, role, side, front, bvh, owners) for r in regions(role, eye, side, front)]
        results[role] = {"fov_hv_deg": cone, "adjustment_deg": round(view[6], 2), "fields": measures}
        for row in measures:
            print(role, row["region"], cone, row["in_frustum"], row["unoccluded"], row["aperture_unoccluded"],
                  "/", row["samples"], row["blockers"], row["aperture_blockers"])
    args.report.write_text(json.dumps(results, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
