"""B-069 offline camera comparison. Run with Blender from the repository root."""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path("tools/blender/truck/interior").resolve()))
import build_interior as cab


def sae_eye(seat, heel, torso_deg, population):
    # J1516 DEC1998 eq. 4–6, followed by J941 MAR2010 Appendix E eq. E1–E6.
    base, height_factor, aft, aft_angle_factor, up, up_angle_factor = population
    h30_mm = (seat.z - heel.z) * 1000
    atrp = Vector((seat.x, heel.y - (base - height_factor * h30_mm) / 1000, seat.z))
    eye = atrp + Vector((0, (aft_angle_factor * torso_deg - aft) / 1000,
                        (up - up_angle_factor * torso_deg) / 1000))
    return atrp, eye


def main():
    args = cab.parse_args()
    output = Path(args.out).resolve()
    output.mkdir(parents=True, exist_ok=True)
    interior = Path("art-source/truck/interior/export/cab_interior_manifest.json")
    exterior = Path("art-source/truck/exterior/export/truck_exterior_manifest.json")
    int_data = json.loads(interior.read_text(encoding="utf-8"))
    ext_data = json.loads(exterior.read_text(encoding="utf-8"))
    mount = Vector(int_data["origin"]["unity_vehicle"])
    wheelbase = cab.D("wheelbase_m")
    points = {}
    for key in ("EYE_POINT", "H_POINT", "WHEEL_CENTRE"):
        a2 = {"EYE_POINT": cab.EYE, "H_POINT": cab.HPT, "WHEEL_CENTRE": cab.WHEEL_C}[key]
        vehicle = Vector((a2.x, a2.z, a2.y + wheelbase))
        for lod in int_data["lods"].values():
            local = Vector(lod["empties_unity_local"][key])
            assert (local + mount - vehicle).length < 0.00001, (key, local, vehicle)
        points[key] = {"a2": list(a2), "unity_vehicle": list(vehicle), "unity_cab": list(vehicle - mount)}
    eye = Vector(ext_data["lods"]["LOD0"]["empties"]["EYE_POINT"]["position_unity_vehicle"])
    assert (eye - Vector(points["EYE_POINT"]["unity_vehicle"])).length < 0.00001
    assert (Vector(cab.D("driver_h_point_m")) - cab.HPT).length < 0.00001
    assert abs((cab.EYE - cab.HPT).z - cab.D("driver_eye_above_h_point_m")) < 0.00001

    # Read the accelerator's front plane directly from the generator's geometry arguments.
    pedal = {}
    original_panel = cab.panel

    def capture_panel(name, profile, center, normal, up, *args, **kwargs):
        if name == "accel_pad":
            pedal.update(center=center.copy(), normal=normal.copy())
        return original_panel(name, profile, center, normal, up, *args, **kwargs)

    cab.panel = capture_panel
    try:
        cab.build(args)
    finally:
        cab.panel = original_panel
    center, normal = pedal["center"], pedal["normal"]
    heel = Vector((center.x, center.y - normal.z * (cab.FLOOR - center.z) / normal.y, cab.FLOOR))
    back_up = bpy.data.objects["drv_backrest"].matrix_world.to_3x3() @ Vector((0, 0, 1))
    torso = math.degrees(math.atan2(-back_up.y, back_up.z))
    populations = {
        "50:50": (798.74, 0.446, 175.26, 12.68, 691.09, 3.57),
        "75:25": (822.44, 0.460, 201.05, 13.65, 699.66, 3.82),
        "90:10–95:5": (855.31, 0.509, 184.44, 12.23, 707.52, 4.17),
    }
    scenarios = []
    for label, coefficients in populations.items():
        for angle in (torso - 5, torso, torso + 5):
            atrp, eye = sae_eye(cab.HPT, heel, angle, coefficients)
            scenarios.append({"mix": label, "A40_deg": angle, "ATRP_a2_m": list(atrp),
                              "eye_a2_m": list(eye), "eye_delta_a2_mm": list((eye - cab.EYE) * 1000)})
    _, hypothesis = sae_eye(cab.HPT, heel, torso, populations["50:50"])

    pitch_path = Path("game/Assets/_Project/Camera/DriverHead.cs")
    fov_path = Path("game/Assets/_Project/Input/ControlSettings.cs")
    pitch = float(pitch_path.read_text(encoding="utf-8").split("RestPitchDownDeg = ")[1].split("f;")[0])
    vfov = float(fov_path.read_text(encoding="utf-8").split("DefaultCabFovDeg = ")[1].split("f;")[0])
    width, height = (int(value) for value in args.res.split("x"))
    hfov = math.degrees(2 * math.atan(math.tan(math.radians(vfov / 2)) * width / height))
    payload = {"points_m": points, "heel_plane_floor_a2_m": list(heel),
               "H30_mm": (cab.HPT.z - heel.z) * 1000, "torso_proxy_deg": torso, "sensitivity": scenarios,
               "pitch_down_deg": pitch, "vertical_fov_deg": vfov, "horizontal_fov_deg": hfov}
    (output / "pomiary.json").write_text(json.dumps(payload, indent=2, ensure_ascii=False) + chr(10), encoding="utf-8")

    cab.setup_render(args)
    scene = bpy.context.scene
    scene.render.image_settings.file_format = "PNG"
    for weather in ("clear", "overcast"):
        cab.set_lighting("overcast" if weather == "overcast" else "lowsun")
        if weather == "clear":
            # Use the cab generator's directional light and sky with a daytime sun.
            elevation = math.radians(40)
            sky = next(node for node in scene.world.node_tree.nodes if node.type == "TEX_SKY")
            sky.sun_elevation = elevation
            sun = bpy.data.objects["sun"]
            direction = sun.rotation_euler.to_matrix() @ Vector((0, 0, 1))
            direction.z = math.hypot(direction.x, direction.y) * math.tan(elevation)
            sun.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
            sun.data.color = (1.0, 0.95, 0.9)
            scene.view_settings.exposure = 0.5
        for label, eye in (("przed", cab.EYE), ("po-proba-sae", hypothesis)):
            gaze = Vector((0, 1, -math.tan(math.radians(pitch))))
            camera = cab.look_cam("b069", eye, eye + gaze, hfov)
            camera.data.clip_start = 0.05
            scene.camera = camera
            scene.render.filepath = str(output / f"{label}-{weather}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
