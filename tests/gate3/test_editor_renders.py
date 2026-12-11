"""Gate 3 CLI verdicts follow coverage of required editor renders."""
import json
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import zlib

import numpy as np
from PIL import Image, PngImagePlugin
import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/gate3_evidence.py"
REQUIRED = "main-camera:High-overcast"
EXTRA = "High-overcast/other.png"
DUPLICATE = "High-overcast/Main_Camera.png"


@pytest.mark.parametrize(
    "overcast, reused, code, covered, missing, extras, collisions, id_collisions",
    [
        (["Main_Camera.png"], [], 0, 4, [], [], [], []),
        (["other.png"], [], 1, 3, [REQUIRED], [EXTRA], [], []),
        (["main-camera.png", "other.png"], [], 0, 4, [], [EXTRA], [], []),
        (["main-camera.png", "Main_Camera.png"], [], 1, 3, [], [],
         [{"key": REQUIRED, "files": [DUPLICATE, "High-overcast/main-camera.png"]}], []),
        (["main-camera.png"], ["Main_Camera"], 1, 0, [], [], [], [["main-camera", "Main_Camera"]]),
    ],
    ids=["complete", "same-count-replacement", "extra", "filename-collision", "camera-id-collision"],
)
@pytest.mark.usefixtures("valid_audit")
def test_required_editor_renders(tmp_path, overcast, reused, code, covered, missing, extras, collisions, id_collisions):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text(json.dumps({
        "cameras": [{"id": "main-camera"}],
        "reuse_from_control_cameras": reused,
    }), encoding="utf-8")
    for folder, files in {
        "Low-clear": ["main-camera.png"],
        "Low-overcast": ["main-camera.png"],
        "High-clear": ["main-camera.png"],
        "High-overcast": overcast,
    }.items():
        target = tmp_path / "renders" / folder
        target.mkdir(parents=True)
        for name in files:
            color = "black" if name == "other.png" else "gray"
            if name != "other.png" and folder in ("Low-overcast", "High-clear"):
                color = "silver"
            Image.new("RGB", (4, 4), color).save(target / name)

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "Low,High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    check = result["checks"]["editor_renders_complete"]
    assert check["verdict"] == result["overall"] == ("PASS" if code == 0 else "FAIL")
    assert (check["rendered"], check["expected"]) == (covered, 4)
    assert check["missing"] == missing
    assert check["extras"] == extras
    assert check["collisions"] == collisions
    assert check["camera_id_collisions"] == id_collisions
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert f"{covered}/4 required renders." in report
    for key in missing:
        assert f"missing `{key}`" in report
    for path in extras:
        assert f"extra PNG `{path}`" in report
    if collisions:
        assert f"render name collision for `{REQUIRED}` (`{DUPLICATE}`," in report
    if id_collisions:
        assert "camera ID collision (`main-camera`, `Main_Camera`)" in report


@pytest.mark.parametrize(
    "case, code, pairs_checked",
    [("different", 0, 1), ("copy", 1, 1), ("reencoded", 1, 1), ("l8-l16-copy", 1, 1),
     ("l16-native-difference", 0, 1), ("dark-l16", 1, 1),
     ("dimensions-copy", 1, 0), ("dimensions-different", 1, 0), ("dimensions-different-reversed", 1, 0),
     ("missing", 1, 0), ("unreadable", 1, 0), ("clear_only", 0, None), ("overcast_only", 0, None)],
)
@pytest.mark.usefixtures("valid_audit")
def test_editor_weather_evidence(tmp_path, case, code, pairs_checked):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "Route_A"}]}', encoding="utf-8")
    paths = {light: tmp_path / "renders" / f"High-{light}" / "route-a.png" for light in ("clear", "overcast")}
    clear, overcast = paths.values()
    for path in paths.values():
        path.parent.mkdir(parents=True)
    Image.new("RGB", (4, 4), "gray").save(clear)
    if case == "copy":
        shutil.copyfile(clear, overcast)
    elif case == "reencoded":
        metadata = PngImagePlugin.PngInfo()
        metadata.add_text("Description", "Re-encoded copy")
        with Image.open(clear) as image:
            image.convert("RGBA").save(overcast, compress_level=0, pnginfo=metadata)
        assert clear.read_bytes() != overcast.read_bytes()
    elif case in ("l8-l16-copy", "l16-native-difference"):
        Image.new("L", (4, 4), 128).save(clear)
        offset = int(case == "l16-native-difference")
        Image.new("I;16", (4, 4), 128 * 257 + offset).save(overcast)
    elif case == "dark-l16":
        Image.new("I;16", (4, 4), 10 * 257).save(overcast)
    elif case.startswith("dimensions"):
        Image.new("RGB", (2, 8), "gray" if case == "dimensions-copy" else "silver").save(overcast)
    elif case == "unreadable":
        overcast.write_bytes(b"broken PNG")
    elif case != "missing":
        Image.new("RGB", (4, 4), "silver").save(overcast)

    lights = case.removesuffix("_only") if case.endswith("_only") else "clear,overcast"
    if case.endswith("-reversed"):
        lights = "overcast,clear"
    if pairs_checked is None:
        # A matching file for an unrequested weather must have no effect.
        shutil.copyfile(clear, overcast)
    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", lights],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert result["overall"] == ("FAIL" if code else "PASS")
    checks = result["checks"]
    assert checks["editor_renders_complete"]["verdict"] == ("FAIL" if case == "missing" else "PASS")
    assert checks["frame_exposure"]["verdict"] == ("FAIL" if case in ("unreadable", "dark-l16") else "PASS")
    assert (tmp_path / result["sheets"]["Route_A"]["sheet"]).is_file()
    if pairs_checked is None:
        assert "editor_weather_pairs" not in checks
        return
    check = checks["editor_weather_pairs"]
    assert check["pairs_checked"] == pairs_checked
    pair = {
        "camera": "Route_A", "tier": "High",
        "clear": "High-clear/route-a.png", "overcast": "High-overcast/route-a.png",
    }
    if case in ("copy", "reencoded", "l8-l16-copy"):
        assert check["verdict"] == "FAIL"
        assert check["duplicates"] == [pair]
        assert check["dimension_mismatches"] == []
        assert "no independent weather evidence" in report
        assert all(f"`{path}`" in report for path in ("High-clear/route-a.png", "High-overcast/route-a.png"))
    elif case.startswith("dimensions"):
        assert check["verdict"] == "FAIL"
        assert check["duplicates"] == []
        assert check["dimension_mismatches"] == [dict(pair, clear_size=[4, 4], overcast_size=[2, 8])]
        assert "`Route_A:High`: different native dimensions" in report
        assert "`High-clear/route-a.png` (4 × 4)" in report
        assert "`High-overcast/route-a.png` (2 × 8)" in report
        assert result["sheets"]["Route_A"]["editor_renders"] == 2
        assert checks["frame_exposure"]["frames_checked"] == 2
    else:
        assert check["verdict"] == "PASS"
        assert check["duplicates"] == []
        assert check["dimension_mismatches"] == []
    if case in ("l8-l16-copy", "l16-native-difference"):
        assert {row["p50"] for row in checks["frame_exposure"]["worst_p50"]} == {0.502}
    elif case == "dark-l16":
        failure, = checks["frame_exposure"]["failing"]
        assert failure["p50"] == 0.0392
        assert Path(failure["path"]) == overcast
        assert f"FAIL editor High-overcast Route_A: p50 0.0392, dark 0.0 (`{overcast}`)" in report


@pytest.mark.usefixtures("valid_audit")
def test_gray_png16_plan_and_exposure_match_rgb8(tmp_path):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "Route_A"}]}', encoding="utf-8")
    # Straddle a rounding boundary and include both endpoints of the sample range.
    rgb8 = {
        "clear": np.tile(np.array([0, 128, 128, 129, 128, 255], dtype=np.uint8), (6, 1)),
        "overcast": np.full((6, 6), 192, dtype=np.uint8),
    }
    native = {light: samples.astype(np.uint32) * 257 for light, samples in rgb8.items()}
    native["clear"][:, 2] += 128
    native["clear"][:, 3] -= 128
    outcomes = []
    for mode in ("RGB", "L", "I;16"):
        out = tmp_path / mode.replace(";", "")
        for light, samples in rgb8.items():
            path = out / f"renders/High-{light}/route-a.png"
            path.parent.mkdir(parents=True)
            image = Image.fromarray(native[light].astype(np.uint16) if mode == "I;16" else samples)
            if mode == "RGB":
                image = image.convert("RGB")
            image.save(path)
        shutil.copyfile(tmp_path / "audit_raw.json", out / "audit_raw.json")
        cli = subprocess.run(
            [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(out),
             "--phone-dir", str(tmp_path / "phone"), "--region", "test",
             "--tiers", "High", "--lightings", "clear,overcast"],
            capture_output=True, text=True, check=False,
        )
        assert cli.returncode == 0, cli.stdout + cli.stderr
        result = json.loads((out / "gate3-evidence.json").read_text(encoding="utf-8"))
        assert result["overall"] == "PASS"
        checks = result["checks"]
        rows = [{key: value for key, value in row.items() if key != "path"}
                for row in checks["frame_exposure"]["worst_p50"]]
        outcomes.append((rows, (out / "sheets/Route_A.png").read_bytes()))
    assert outcomes[0] == outcomes[1] == outcomes[2]


@pytest.mark.parametrize(
    "tiers, lights, copied_lights, third_render, copy_mode",
    [
        ("High", "clear,overcast", (), None, None),
        ("High", "clear,overcast", ("clear",), None, "RGBA"),
        ("High", "clear,overcast", ("overcast",), None, "RGBA"),
        ("High", "clear,overcast", ("clear", "overcast"), None, "RGBA"),
        ("High", "overcast", ("overcast",), "different", "RGBA"),
        ("High", "overcast", ("overcast",), "copy", "RGBA"),
        ("High", "clear,overcast", ("clear", "overcast"), None, "I;16"),
        ("High", "overcast", ("overcast",), None, "I;16"),
        ("High", "clear", (), "dimensions", None),
        ("High", "clear", (), "transparent", None),
        ("High", "clear", (), "unreadable", None),
        ("Low,High", "clear", (), None, None),
    ],
)
@pytest.mark.usefixtures("valid_audit")
def test_unique_editor_frames(tmp_path, tiers, lights, copied_lights, third_render, copy_mode):
    cameras = ["Route_A", "Route_B"] + (["Route_C"] if third_render else [])
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text(json.dumps({
        "cameras": [{"id": camera} for camera in cameras],
    }), encoding="utf-8")
    for tier in tiers.split(","):
        for light in lights.split(","):
            folder = tmp_path / "renders" / f"{tier}-{light}"
            folder.mkdir(parents=True)
            shade = 128 if light == "clear" else 196
            original = Image.new("RGB", (4, 4), (shade,) * 3)
            original.save(folder / "route-a.png")
            if light in copied_lights:
                copy = (Image.new("I;16", (4, 4), shade * 257) if copy_mode == "I;16"
                        else original.convert(copy_mode))
                copy.save(folder / "route-b.png", compress_level=0)
            else:
                Image.new("RGB", (4, 4), (shade + 15,) * 3).save(folder / "route-b.png")
            third = folder / "route-c.png"
            if third_render == "unreadable":
                third.write_bytes(b"broken PNG")
            elif third_render == "transparent":
                Image.new("RGBA", (4, 4), (shade, shade, shade, 254)).save(third)
            elif third_render == "dimensions":
                Image.new("RGB", (2, 8), (shade,) * 3).save(third)
            elif third_render == "copy":
                original.save(third)
            elif third_render == "different":
                Image.new("RGB", (4, 4), (shade + 30,) * 3).save(third)

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", tiers, "--lightings", lights],
        capture_output=True, text=True, check=False,
    )
    skipped = third_render in ("transparent", "unreadable")
    assert cli.returncode == int(bool(copied_lights) or skipped), cli.stdout + cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    checks = result["checks"]
    expected_count = len(cameras) * len(lights.split(",")) * len(tiers.split(","))
    assert checks["editor_renders_complete"]["rendered"] == expected_count
    assert checks["editor_renders_opaque"]["verdict"] == ("FAIL" if third_render == "transparent" else "PASS")
    assert checks["frame_exposure"]["verdict"] == ("FAIL" if third_render == "unreadable" else "PASS")
    if "clear,overcast" == lights:
        assert checks["editor_weather_pairs"]["pairs_checked"] == len(cameras)
        assert checks["editor_weather_pairs"]["verdict"] == "PASS"
    else:
        assert "editor_weather_pairs" not in checks
    assert all((tmp_path / result["sheets"][camera]["sheet"]).is_file() for camera in cameras)

    check = checks["unique_editor_frames"]
    assert check["frames_checked"] == expected_count - int(skipped)
    assert check["verdict"] == ("FAIL" if copied_lights else "PASS")
    assert check["cross_lighting_duplicates"] == []
    duplicate_ids = cameras if third_render == "copy" else cameras[:2]
    assert check["duplicates"] == [
        {"tier": "High", "lighting": light, "size": [4, 4], "frames": [
            {"camera": camera, "path": f"High-{light}/{camera.lower().replace('_', '-')}.png"}
            for camera in duplicate_ids
        ]}
        for light in copied_lights
    ]
    for light in copied_lights:
        line, = [line for line in report.splitlines() if f"FAIL `High-{light}`: identical RGB" in line]
        for camera in duplicate_ids:
            path = f"High-{light}/{camera.lower().replace('_', '-')}.png"
            assert f"`{camera}` (`{path}`)" in line
        if third_render == "different":
            assert "Route_C" not in line


@pytest.mark.parametrize(
    "counter_json, reason",
    [
        (None, "required field is missing"),
        ("null", "must be a JSON integer"),
        ("true", "must be a JSON integer"),
        ("false", "must be a JSON integer"),
        ('"0"', "must be a JSON integer"),
        ("0.5", "must be a JSON integer"),
        ("0.0", "must be a JSON integer"),
        ("-1", "must be between 0 and mesh_summary.checked (1)"),
        ("2", "must be between 0 and mesh_summary.checked (1)"),
    ],
)
def test_missing_uv0_counter_replaces_pass(tmp_path, valid_audit, counter_json, reason):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light, colour in (("clear", "gray"), ("overcast", "silver")):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), colour).save(render)

    args = [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
            "--phone-dir", str(tmp_path / "phone"), "--region", "test",
            "--tiers", "High", "--lightings", "clear,overcast"]
    json_report = tmp_path / "gate3-evidence.json"
    md_report = tmp_path / "gate3-evidence.md"
    baseline = subprocess.run(args, capture_output=True, text=True, check=False)
    assert baseline.returncode == 0, baseline.stderr
    assert json.loads(json_report.read_text(encoding="utf-8"))["overall"] == "PASS"
    assert "Overall: **PASS**" in md_report.read_text(encoding="utf-8")

    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    summary = audit["mesh_summary"]
    if counter_json is None:
        del summary["missing_uv0"]
    else:
        summary["missing_uv0"] = json.loads(counter_json)
    valid_audit.write_text(json.dumps(audit), encoding="utf-8")

    cli = subprocess.run(args, capture_output=True, text=True, check=False)
    assert cli.returncode == 1, cli.stdout + cli.stderr
    assert "Traceback" not in cli.stderr
    result = json.loads(json_report.read_text(encoding="utf-8"))
    report = md_report.read_text(encoding="utf-8")
    assert result["overall"] == "FAIL"
    assert "Overall: **FAIL**" in report
    meshes = result["checks"]["meshes_normals_uv"]
    assert meshes["verdict"] == "FAIL"
    assert meshes["missing_uv0_total"] is None
    diagnostic = f"mesh_summary.missing_uv0: {reason}"
    assert meshes["missing_uv0_error"] == diagnostic
    assert diagnostic in report
    renders = result["checks"]["editor_renders_complete"]
    assert (renders["verdict"], renders["rendered"], renders["expected"]) == ("PASS", 2, 2)
    assert result["sheets"]["eye"]["editor_renders"] == 2
    assert "2/2 required renders." in report


@pytest.mark.parametrize(
    "case, audit_status, code",
    [
        ("valid", None, 0),
        ("no_mesh_coverage", None, 1),
        ("unreadable_mesh", None, 1),
        ("missing_normals", None, 1),
        ("missing_normals_without_row", None, 1),
        ("nan", None, 1),
        ("nan_without_row", None, 1),
        ("partial_mesh_rows", None, 1),
        ("flat_without_uv", None, 0),
        ("textured_without_uv", None, 1),
        ("keys_in_distinct_list_objects", None, 0),
        ("duplicate_normals_1_0", "invalid", 1),
        ("duplicate_normals_0_1", "invalid", 1),
        ("duplicate_normals_0_0", "invalid", 1),
        ("duplicate_uv0", "invalid", 1),
        ("duplicate_section", "invalid", 1),
        ("missing", "missing", 1),
        ("bad_json", "invalid", 1),
        ("bad_encoding", "invalid", 1),
        ("wrong_structure", "invalid", 1),
        ("unreadable", "unreadable", 1),
    ],
)
def test_audit_input_with_complete_editor_renders(tmp_path, valid_audit, case, audit_status, code):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    for light in ("clear", "overcast"):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), "gray" if light == "clear" else "silver").save(render)

    expected_gaps = {}
    duplicate_key = None
    if audit_status is None:
        audit = json.loads(valid_audit.read_text(encoding="utf-8"))
        summary = audit["mesh_summary"]
        mesh = audit["meshes"].pop()  # The exporter lists only problematic meshes.
        if case == "no_mesh_coverage":
            summary["checked"] = 0
        elif case == "unreadable_mesh":
            summary["unreadable_by_api"] = 1
        elif case in ("missing_normals", "missing_normals_without_row", "partial_mesh_rows"):
            summary["missing_normals"] = 1
            if case == "missing_normals_without_row":
                expected_gaps = {"missing_normals": 1}
            else:
                audit["meshes"].append(dict(mesh, has_normals=False))
            if case == "partial_mesh_rows":
                summary.update(checked=2, missing_normals=2, nan=1)
                expected_gaps = {"missing_normals": 1, "nan": 1}
        elif case in ("nan", "nan_without_row"):
            summary["nan"] = 1
            if case == "nan_without_row":
                expected_gaps = {"nan": 1}
            else:
                audit["meshes"].append(dict(mesh, nan_vertices=3))
        elif case in ("flat_without_uv", "textured_without_uv"):
            summary["missing_uv0"] = 1
            audit["meshes"].append(dict(mesh, has_uv0=False, textured_without_uv0=case == "textured_without_uv"))
        elif case == "keys_in_distinct_list_objects":
            summary["checked"] = 2
            audit["meshes"] = [mesh, dict(mesh, name="wall", path="wall.asset")]
        valid_audit.write_text(json.dumps(audit), encoding="utf-8")
    elif case.startswith("duplicate_"):
        raw = valid_audit.read_text(encoding="utf-8")
        if case == "duplicate_section":
            duplicate_key = "mesh_summary"
            summary = json.dumps(json.loads(raw)[duplicate_key])
            raw = raw[:-1] + f', "mesh_summary": {summary}}}'
        elif case == "duplicate_uv0":
            duplicate_key = "missing_uv0"
            raw = raw.replace('"missing_uv0": 0', '"missing_uv0": 0, "missing_uv0": 0', 1)
        else:
            duplicate_key = "missing_normals"
            first, second = case.rsplit("_", 2)[-2:]
            raw = raw.replace('"missing_normals": 0',
                              rf'"missing_normals": {first}, "missing\u005fnormals": {second}', 1)
        valid_audit.write_text(raw, encoding="utf-8")
    elif case in ("missing", "unreadable"):
        valid_audit.unlink()
        if case == "unreadable":
            valid_audit.mkdir()
    elif case == "bad_json":
        valid_audit.write_text("{", encoding="utf-8")
    elif case == "bad_encoding":
        valid_audit.write_bytes(b"\xff")
    elif case == "wrong_structure":
        valid_audit.write_text("{}", encoding="utf-8")

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == code, cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    overall = "FAIL" if code else "PASS"
    assert result["overall"] == overall
    assert f"Overall: **{overall}**" in report
    checks = result["checks"]
    assert checks["editor_renders_complete"]["verdict"] == "PASS"
    assert checks["editor_renders_complete"]["rendered"] == 2
    assert checks["editor_renders_opaque"]["verdict"] == "PASS"
    assert checks["frame_exposure"]["verdict"] == "PASS"
    assert checks["frame_exposure"]["frames_checked"] == 2
    assert "2/2 required renders." in report
    sheet = result["sheets"]["eye"]
    assert sheet["editor_renders"] == 2
    assert (tmp_path / sheet["sheet"]).is_file()
    if audit_status:
        assert checks["audit_input"]["status"] == audit_status
        assert checks["audit_input"]["path"] == str(valid_audit)
        assert result["verdicts"]["audit_input"] == "FAIL"
        assert "meshes_normals_uv" not in checks
        assert "## audit_input: FAIL" in report
        assert f"`{valid_audit}`: **{audit_status}**" in report
        assert "Geometry and material checks were not run." in report
        if duplicate_key:
            detail = f"duplicate key {duplicate_key!r}"
            assert checks["audit_input"]["detail"] == detail
            assert detail in report
            assert str(valid_audit) in cli.stderr
            assert detail in cli.stderr
    else:
        assert "audit_input" not in checks
        mesh_check = checks["meshes_normals_uv"]
        assert mesh_check["verdict"] == overall
        assert len(checks) == 10
        assert mesh_check["meshes_checked"] == summary["checked"]
        assert mesh_check["missing_normals"] == summary["missing_normals"]
        assert mesh_check["missing_uv0_total"] == summary["missing_uv0"]
        assert mesh_check["missing_uv0_error"] is None
        assert mesh_check["nan"] == summary["nan"]
        assert mesh_check.get("missing_detail_rows", {}) == expected_gaps
        assert report.count("without matching detail rows") == len(expected_gaps)
        for field, count in expected_gaps.items():
            assert f"`mesh_summary.{field}` reports {count} affected mesh(es) without matching detail rows." in report
        if case in ("missing_normals", "nan", "partial_mesh_rows", "textured_without_uv"):
            assert [row["name"] for row in mesh_check["failing"]] == ["post"]
        if case == "flat_without_uv":
            assert mesh_check["note_flat_colour_without_uv0"] == ["post"]
        if case == "no_mesh_coverage":
            assert "No mesh audit coverage" in mesh_check["coverage_error"]
            assert mesh_check["coverage_error"] in report


@pytest.mark.parametrize("lights", ["clear,overcast", "overcast,clear"], ids=["tile", "primary"])
@pytest.mark.parametrize("reuse_output", [False, True], ids=["fresh", "after-pass"])
@pytest.mark.parametrize("damage, diagnosis", [
    ("truncated", "truncated"),
    ("missing-iend", "missing PNG IEND chunk"),
    ("iend-crc", "PNG IEND chunk CRC mismatch"),
])
@pytest.mark.usefixtures("valid_audit")
def test_unreadable_editor_render_produces_fresh_evidence(tmp_path, lights, reuse_output, damage, diagnosis):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "Route_A"}]}', encoding="utf-8")
    clear_color = (166, 162, 149)
    overcast_color = (124, 137, 147)
    for light, color in [("clear", clear_color), ("overcast", overcast_color)]:
        render = tmp_path / "renders" / f"High-{light}" / "route-a.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (280, 128), color).save(render)
    overcast = tmp_path / "renders/High-overcast/route-a.png"
    report_json = tmp_path / "gate3-evidence.json"
    report_md = tmp_path / "gate3-evidence.md"
    sheet = tmp_path / "sheets/Route_A.png"
    cmd = [
        sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
        "--phone-dir", str(tmp_path / "phone"), "--region", "test",
        "--tiers", "High", "--lightings", lights,
    ]

    if reuse_output:
        cli = subprocess.run(cmd, capture_output=True, text=True, check=False)
        assert cli.returncode == 0, cli.stderr
        assert json.loads(report_json.read_text(encoding="utf-8"))["overall"] == "PASS"
        assert "Overall: **PASS**" in report_md.read_text(encoding="utf-8")
        (tmp_path / "sheet-pass.png").write_bytes(sheet.read_bytes())

    data = overcast.read_bytes()
    if damage == "truncated":
        overcast.write_bytes(data[:45])
    else:
        damaged = data[:-12] if damage == "missing-iend" else data[:-1] + bytes([data[-1] ^ 1])
        overcast.write_bytes(damaged)
        with Image.open(overcast) as image:
            assert image.getpixel((0, 0)) == overcast_color
    cli = subprocess.run(cmd, capture_output=True, text=True, check=False)
    assert cli.returncode == 1, cli.stderr
    assert "Traceback" not in cli.stderr
    result = json.loads(report_json.read_text(encoding="utf-8"))
    assert result["overall"] == "FAIL"
    assert result["checks"]["editor_renders_complete"]["verdict"] == "PASS"
    assert result["checks"]["editor_renders_complete"]["rendered"] == 2
    assert result["checks"]["editor_weather_pairs"]["pairs_checked"] == 0
    assert result["sheets"]["Route_A"]["editor_renders"] == 2
    exposure = result["checks"]["frame_exposure"]
    assert exposure["verdict"] == "FAIL"
    assert exposure["frames_checked"] == 2
    assert exposure["failing_count"] == 1
    failure, = exposure["failing"]
    assert failure["frame"] == "editor High-overcast Route_A"
    assert failure["path"] == str(overcast)
    assert diagnosis in failure["error"]
    assert failure["p50"] is None and failure["dark_frac"] is None
    report = report_md.read_text(encoding="utf-8")
    assert "Overall: **FAIL**" in report
    assert failure["frame"] in report and failure["path"] in report and failure["error"] in report

    with Image.open(sheet) as image:
        # Sample an unobstructed pixel in each tile and in the primary panel.
        first_tile, second_tile = (image.getpixel((x, 530)) for x in (100, 472))
        primary = image.getpixel((100, 250))
    if lights.startswith("overcast"):
        assert (first_tile, second_tile) == ((40, 40, 40), clear_color)
        assert primary == (40, 40, 40)
    else:
        assert (first_tile, second_tile) == (clear_color, (40, 40, 40))
        assert primary == clear_color


def save_rgb_png16(path, color, variant):
    def chunk(name, data):
        return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))

    if variant in ("rgb16-exact", "rgb16-near"):
        rgb = tuple(value * 257 + int(variant == "rgb16-near") for value in color)
    else:
        rgb = tuple(value * 256 + 17 for value in color)
    has_alpha = variant.startswith("rgba16")
    header = struct.pack(">IIBBBBB", 4, 4, 16, 6 if has_alpha else 2, 0, 0, 0)
    if has_alpha:
        pixel = struct.pack(">4H", *rgb, 65535)
        key = b""
    else:
        pixel = struct.pack(">3H", *rgb)
        key = b""
        if variant.startswith("rgb16-trns"):
            key_samples = rgb if variant == "rgb16-trns-hit" else tuple(value * 257 for value in color)
            key = chunk(b"tRNS", struct.pack(">3H", *key_samples))
    scanline = b"\0" + pixel * 4
    data = scanline * 4
    if variant == "rgba16-one-pixel":
        data = data[:-2] + struct.pack(">H", 65534)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + key
                     + chunk(b"IDAT", zlib.compress(data)) + chunk(b"IEND", b""))


@pytest.mark.parametrize(
    "mode, copied_lights, requested_lights, group_count",
    [("RGB", (), ("clear", "overcast"), 0),
     ("RGBA", ("clear",), ("clear", "overcast"), 1),
     ("RGBA", ("overcast",), ("clear", "overcast"), 1),
     ("RGBA", ("clear", "overcast"), ("clear", "overcast"), 2),
     ("rgb16-exact", ("clear",), ("clear", "overcast"), 1),
     ("rgb16-exact", ("overcast",), ("clear", "overcast"), 1),
     ("rgb16-exact", ("clear", "overcast"), ("clear", "overcast"), 2),
     ("rgb16-near", ("clear", "overcast"), ("clear", "overcast"), 0),
     ("RGBA", ("clear",), ("clear",), 0)],
)
@pytest.mark.usefixtures("valid_audit")
def test_unique_editor_frames_across_cameras_and_cross_lighting(
        tmp_path, mode, copied_lights, requested_lights, group_count):
    cameras = ("route-a", "route-b")
    lights = ("clear", "overcast")
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text(json.dumps({
        "cameras": [{"id": camera} for camera in cameras],
    }), encoding="utf-8")
    colors = {"clear": (104, 120, 136), "overcast": (152, 168, 184)}
    preview_colors = {}
    for light, opposite in zip(lights, reversed(lights)):
        folder = tmp_path / "renders" / f"High-{light}"
        folder.mkdir(parents=True)
        Image.new("RGB", (4, 4), colors[light]).save(folder / "route-a.png")
        copy = light in copied_lights
        color = colors[opposite] if copy else tuple(value + 8 for value in colors[light])
        target = folder / "route-b.png"
        if copy and mode.startswith("rgb16"):
            save_rgb_png16(target, color, mode)
        else:
            Image.new("RGBA" if mode == "RGBA" else "RGB", (4, 4), color).save(target)
        preview_colors["route-a", light] = colors[light]
        preview_colors["route-b", light] = color

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", ",".join(requested_lights)],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == int(bool(group_count)), cli.stdout + cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert result["overall"] == ("FAIL" if group_count else "PASS")
    checks = result["checks"]
    expected_count = len(cameras) * len(requested_lights)
    assert checks["editor_renders_complete"]["rendered"] == expected_count
    assert checks["frame_exposure"]["frames_checked"] == expected_count
    if requested_lights == lights:
        assert checks["editor_weather_pairs"]["pairs_checked"] == len(cameras)
        assert checks["editor_weather_pairs"]["verdict"] == "PASS"
    else:
        assert "editor_weather_pairs" not in checks
    check = checks["unique_editor_frames"]
    assert check["frames_checked"] == expected_count
    assert check["duplicates"] == []
    assert len(check["cross_lighting_duplicates"]) == group_count
    diagnostic_lines = [line for line in report.splitlines() if "across cameras and lightings" in line]
    assert len(diagnostic_lines) == group_count
    if group_count:
        expected_pairs = {
            ((cameras[0], opposite), (cameras[1], light))
            for light, opposite in zip(lights, reversed(lights)) if light in copied_lights
        }
        actual_pairs = set()
        for group, line in zip(check["cross_lighting_duplicates"], diagnostic_lines):
            assert group["tier"] == "High"
            assert group["size"] == [4, 4]
            assert "`High`" in line
            actual_pairs.add(tuple((frame["camera"], frame["lighting"]) for frame in group["frames"]))
            for frame in group["frames"]:
                camera, light = frame["camera"], frame["lighting"]
                assert frame["path"] == f"High-{light}/{camera}.png"
                assert f"`{camera}` / `{light}` (`{frame['path']}`)" in line
        assert actual_pairs == expected_pairs
    for camera in cameras:
        assert result["sheets"][camera]["editor_renders"] == len(requested_lights)
        with Image.open(tmp_path / result["sheets"][camera]["sheet"]) as sheet:
            for index, light in enumerate(requested_lights):
                assert sheet.getpixel((196 + index * 372, 530)) == preview_colors[camera, light]


@pytest.mark.parametrize("lighting, lights", [
    ("clear", "clear,overcast"), ("overcast", "clear,overcast"), ("overcast", "overcast"),
])
@pytest.mark.parametrize("variant, min_alpha", [
    ("rgb", 255), ("rgba", 255), ("rgba-zero", 0), ("rgba-half", 128),
    ("rgba-one-pixel", 254), ("rgb-trns", 0), ("palette-trns", 128), ("unused-trns", 255),
    ("rgb16-trns-hit", 0), ("rgb16-trns-miss", 65535),
    ("l16-trns-hit", 0), ("l16-trns-miss", 65535),
    ("rgba16-full", 65535), ("rgba16-one-pixel", 65534),
])
@pytest.mark.usefixtures("valid_audit")
def test_required_editor_render_opacity(tmp_path, lighting, lights, variant, min_alpha):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "Route_A"}]}', encoding="utf-8")
    for light in lights.split(","):
        path = tmp_path / "renders" / f"High-{light}" / "route-a.png"
        path.parent.mkdir(parents=True)
        color = (128, 128, 128) if light == "clear" else (192, 192, 192)
        if light == lighting and variant.startswith(("rgb16", "rgba16")):
            save_rgb_png16(path, color, variant)
            continue
        if light == lighting and variant.startswith("l16"):
            sample = color[0] * 257
            key = sample + int(variant == "l16-trns-miss")
            Image.new("I;16", (4, 4), sample).save(path, transparency=key)
            continue
        image = Image.new("RGB", (4, 4), color)
        options = {}
        if light == lighting:
            if variant.startswith("rgba"):
                image = image.convert("RGBA")
                if variant == "rgba-one-pixel":
                    image.putpixel((3, 3), (*color, min_alpha))
                else:
                    image.putalpha(min_alpha)
            elif variant == "rgb-trns":
                options["transparency"] = color
            elif variant in ("palette-trns", "unused-trns"):
                image = Image.new("P", (4, 4), int(variant == "unused-trns"))
                image.putpalette([*color, *color])
                options["transparency"] = bytes([128, 255])
        image.save(path, **options)

    cli = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(tmp_path / "phone"), "--region", "test",
         "--tiers", "High", "--lightings", lights],
        capture_output=True, text=True, check=False,
    )
    max_alpha = 65535 if variant.startswith(("rgb16", "rgba16", "l16")) else 255
    rejected = min_alpha < max_alpha
    assert cli.returncode == int(rejected), cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    verdict = "FAIL" if rejected else "PASS"
    checks = result["checks"]
    assert result["overall"] == checks["editor_renders_opaque"]["verdict"] == verdict
    assert checks["editor_renders_complete"]["verdict"] == "PASS"
    assert checks["editor_renders_complete"]["rendered"] == len(lights.split(","))
    exposure = checks["frame_exposure"]
    assert exposure["frames_checked"] == len(lights.split(",")) - int(rejected)
    if "," in lights:
        assert checks["editor_weather_pairs"]["pairs_checked"] == int(not rejected)
        assert checks["editor_weather_pairs"]["verdict"] == "PASS"
        if rejected:
            other_light = "overcast" if lighting == "clear" else "clear"
            measured, = exposure["worst_p50"]
            assert measured["frame"] == f"editor High-{other_light} Route_A"
            assert measured["p50"] is not None
    else:
        assert "editor_weather_pairs" not in checks

    failures = checks["editor_renders_opaque"]["failures"]
    if rejected:
        relative_path = f"High-{lighting}/route-a.png"
        reason = "non-opaque editor render"
        expected = {"camera": "Route_A", "tier": "High", "lighting": lighting,
                    "path": relative_path, "reason": reason, "min_alpha": min_alpha}
        if max_alpha != 255:
            expected["max_alpha"] = max_alpha
        assert failures == [expected]
        assert f"FAIL `Route_A:High-{lighting}`: {reason} `{relative_path}` (minimum alpha {min_alpha}/{max_alpha})" in report
    else:
        assert failures == []
