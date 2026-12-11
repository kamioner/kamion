"""Frame-exposure check of scripts/gate3_evidence.py (r6 W-N10): frames inside geometry / with black holes must FAIL.

    uv run --project tools/worldgen --with pillow --with pytest pytest tests/gate3 -q
"""
from __future__ import annotations

import importlib.util
import json
from pathlib import Path
import subprocess
import sys

import numpy as np
import pytest

PIL = pytest.importorskip("PIL.Image")
PngInfo = pytest.importorskip("PIL.PngImagePlugin").PngInfo
REPO = Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("gate3_evidence", REPO / "scripts" / "gate3_evidence.py")
ge = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ge)


def frame(path: Path, base: int, black_frac: float = 0.0):
    a = np.full((100, 200, 3), base, np.uint8)
    n = int(round(100 * black_frac))
    if n:
        a[:n] = 0
    PIL.fromarray(a).save(path)
    return path


def test_normal_frame_passes():
    r = ge.frame_exposure(np.full((50, 50, 3), 120, np.uint8))
    assert r["ok"] and r["dark_frac"] == 0.0


def test_black_box_inside_geometry_fails():
    r = ge.frame_exposure(np.zeros((50, 50, 3), np.uint8))
    assert not r["ok"] and r["p50"] == 0.0


def test_dim_frame_p50_boundary():
    # sRGB grey 38 -> luma 0.149 (<= 15 %) fails, 39 -> 0.153 passes
    assert not ge.frame_exposure(np.full((10, 10, 3), 38, np.uint8))["ok"]
    assert ge.frame_exposure(np.full((10, 10, 3), 39, np.uint8))["ok"]


def test_black_hole_share_boundary():
    def img(frac):
        n = int(100 * frac)
        return np.vstack([np.zeros((n, 20, 3), np.uint8), np.full((100 - n, 20, 3), 150, np.uint8)])

    assert ge.frame_exposure(img(0.20))["ok"]       # exactly 20 % black is allowed
    assert not ge.frame_exposure(img(0.21))["ok"]    # more than 20 % black fails even with a bright median


def test_check_aggregates_and_names_failures(tmp_path):
    good = frame(tmp_path / "good.png", 130)
    hole = frame(tmp_path / "hole.png", 150, black_frac=0.3)
    dark = frame(tmp_path / "dark.png", 10)
    res = ge.check_frame_exposure({"good": good, "hole": hole, "dark": dark})
    assert res["verdict"] == "FAIL" and res["frames_checked"] == 3
    assert {r["frame"] for r in res["failing"]} == {"hole", "dark"}
    assert ge.check_frame_exposure({"good": good})["verdict"] == "PASS"


def test_unreadable_frame_fails(tmp_path):
    bad = tmp_path / "bad.png"
    bad.write_bytes(b"not a png")
    assert ge.check_frame_exposure({"bad": bad})["verdict"] == "FAIL"


def test_no_frames_is_not_a_pass():
    assert ge.check_frame_exposure({})["verdict"] == "FAIL"


def test_interior_frames_use_the_dark_share_rule_only(tmp_path):
    # dim but not black cab view: p50 < 15 % would fail a world frame, an interior frame only needs <= 8 % black pixels
    dim = frame(tmp_path / "dim.png", 30)
    assert ge.check_frame_exposure({"world": dim})["verdict"] == "FAIL"
    assert ge.check_frame_exposure({"phone cab-dash_overcast.png": dim})["verdict"] == "PASS"
    holes = frame(tmp_path / "holes.png", 30, black_frac=0.3)
    res = ge.check_frame_exposure({"phone cab-dash_lowsun.png": holes})
    assert res["verdict"] == "FAIL" and res["failing"][0]["interior"] is True


def test_phone_subfolders_do_not_change_interior_classification(tmp_path):
    dim = frame(tmp_path / "dim.png", 30)
    assert ge.check_frame_exposure({"phone run/cab-dash.png": dim})["verdict"] == "PASS"
    assert ge.check_frame_exposure({"phone cab-dash-run/road.png": dim})["verdict"] == "FAIL"


@pytest.mark.parametrize("first, second, encoding", [
    (0, 140, None), (140, 0, None), (140, 140, None), (140, 180, None),
    (140, 140, "text"), (140, 140, "compression"),
], ids=["black-first", "black-last", "duplicate", "distinct", "png-text", "png-compression"])
@pytest.mark.usefixtures("valid_audit")
def test_phone_frames_with_same_basename(tmp_path, first, second, encoding):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "road"}]}', encoding="utf-8")
    for light, value in [("clear", 172), ("overcast", 128)]:
        render = tmp_path / "renders" / f"High-{light}" / "road.png"
        render.parent.mkdir(parents=True)
        frame(render, value)

    phone = tmp_path / "phone"
    phone_paths = [phone / "a/road.png", phone / "b/road.png"]
    for path, value in zip(phone_paths, (first, second)):
        path.parent.mkdir(parents=True)
        frame(path, value)
    if encoding:
        with PIL.open(phone_paths[0]) as source:
            if encoding == "text":
                metadata = PngInfo()
                metadata.add_text("Description", "Lossless copy")
                source.save(phone_paths[1], pnginfo=metadata)
            else:
                source.save(phone_paths[1], compress_level=0)
        assert phone_paths[0].read_bytes() != phone_paths[1].read_bytes()

    cli = subprocess.run(
        [sys.executable, "-B", ge.__file__, "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(phone), "--region", "test", "--tiers", "High", "--lightings", "clear,overcast"],
        capture_output=True, text=True, check=False,
    )
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    checks = result["checks"]
    exposure = checks["frame_exposure"]
    unique = checks["unique_phone_frames"]
    failures = [label for label, value in zip(["phone a/road.png", "phone b/road.png"], (first, second)) if value == 0]
    duplicate = first == second
    assert result["sheets"]["road"]["phone"] == [str(path) for path in phone_paths]
    assert checks["editor_renders_complete"]["rendered"] == 2
    assert checks["unique_editor_frames"]["verdict"] == "PASS"
    assert checks["editor_weather_pairs"]["verdict"] == "PASS"
    assert exposure["frames_checked"] == 4
    assert exposure["verdict"] == ("FAIL" if failures else "PASS")
    assert exposure["failing_count"] == len(failures)
    assert [row["frame"] for row in exposure["failing"]] == failures
    assert unique["frames_checked"] == 2
    assert unique["duplicate_groups"] == int(duplicate)
    assert [row["frames"] for row in unique["duplicates"]] == (
        [["phone a/road.png", "phone b/road.png"]] if duplicate else []
    )
    assert cli.returncode == int(bool(failures) or duplicate), cli.stderr
    report = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    for label in failures:
        assert f"FAIL {label}:" in report
    if duplicate:
        assert "phone a/road.png, phone b/road.png" in report


@pytest.mark.parametrize("capture", ["a", "b", "extra"], ids=["first", "second", "unmatched"])
@pytest.mark.parametrize("damage, diagnosis", [
    ("truncated", "image file is truncated"),
    ("unrecognized", "cannot identify image file"),
    ("missing-iend", "missing PNG IEND chunk"),
    ("iend-crc", "PNG IEND chunk CRC mismatch"),
])
@pytest.mark.parametrize("retry", [False, True], ids=["fresh", "after-pass"])
@pytest.mark.usefixtures("valid_audit")
def test_unreadable_phone_capture_refreshes_report(tmp_path, capture, damage, diagnosis, retry):
    camera = "Route_A"
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text(json.dumps({"cameras": [{"id": camera}]}), encoding="utf-8")
    for light, value in [("clear", 172), ("overcast", 128)]:
        render = tmp_path / "renders" / f"High-{light}" / "route-a.png"
        render.parent.mkdir(parents=True)
        frame(render, value)
    phone = tmp_path / "phone"
    for folder, value in [("a", 145), ("b", 190)]:
        path = phone / folder / ("dashboard.png" if capture == "extra" and folder == "b" else "route-a.png")
        path.parent.mkdir(parents=True)
        frame(path, value)

    args = [sys.executable, "-B", ge.__file__, "--repo", str(tmp_path), "--out", str(tmp_path),
            "--phone-dir", str(phone), "--region", "test", "--tiers", "High", "--lightings", "clear,overcast"]
    json_path = tmp_path / "gate3-evidence.json"
    md_path = tmp_path / "gate3-evidence.md"
    sheet_path = tmp_path / "sheets" / f"{camera}.png"
    if retry:
        cli = subprocess.run(args, capture_output=True, text=True, check=False)
        assert cli.returncode == 0, cli.stderr
        assert json.loads(json_path.read_text(encoding="utf-8"))["overall"] == "PASS"
        assert "Overall: **PASS**" in md_path.read_text(encoding="utf-8")
        previous_sheet = sheet_path.read_bytes()
    else:
        assert not any(path.exists() for path in (json_path, md_path, sheet_path))

    relative = "b/dashboard.png" if capture == "extra" else f"{capture}/route-a.png"
    damaged = phone / relative
    data = damaged.read_bytes()
    if damage == "truncated":
        # Keep the header and cut inside the IDAT payload so Image.open still succeeds.
        damaged.write_bytes(data[:data.index(b"IDAT") + 6])
        with PIL.open(damaged) as image, pytest.raises(OSError, match=diagnosis):
            image.load()
    elif damage == "unrecognized":
        damaged.write_bytes(b"not an image")
    else:
        payload = data[:-12] if damage == "missing-iend" else data[:-1] + bytes([data[-1] ^ 1])
        damaged.write_bytes(payload)
        with PIL.open(damaged) as image:
            assert image.getpixel((0, 0)) == ((145,) * 3 if capture == "a" else (190,) * 3)

    cli = subprocess.run(args, capture_output=True, text=True, check=False)
    assert cli.returncode == 1, cli.stdout + cli.stderr
    assert "Traceback" not in cli.stderr
    result = json.loads(json_path.read_text(encoding="utf-8"))
    assert result["overall"] == "FAIL"
    checks = result["checks"]
    assert checks["editor_renders_complete"]["rendered"] == checks["editor_renders_complete"]["expected"] == 2
    assert checks["editor_weather_pairs"]["pairs_checked"] == 1
    exposure = checks["frame_exposure"]
    assert exposure["frames_checked"] == 4
    assert exposure["failing_count"] == 1
    failure, = exposure["failing"]
    assert failure["cameras"] == ([] if capture == "extra" else [camera])
    assert failure["relative_path"] == relative
    assert failure["frame"] == f"phone {relative}"
    assert diagnosis in failure["error"]
    assert failure["p50"] is None and failure["dark_frac"] is None
    unique = checks["unique_phone_frames"]
    assert unique["verdict"] == "FAIL"
    assert unique["frames_checked"] == 1
    assert unique["duplicate_groups"] == 0
    assert unique["read_errors"] == [{"path": relative, "error": failure["error"]}]
    assert len(result["sheets"][camera]["phone"]) == (1 if capture == "extra" else 2)
    assert sum(row["ok"] for row in exposure["worst_p50"]) == 3
    report = md_path.read_text(encoding="utf-8")
    assert "Overall: **FAIL**" in report
    assert all(value in report for value in (camera, relative, diagnosis))
    with PIL.open(sheet_path) as sheet:
        assert sheet.getpixel((190, 550)) == (172,) * 3
        assert sheet.getpixel((560, 550)) == (128,) * 3
        assert sheet.getpixel((1100, 250)) == ((40,) * 3 if capture == "a" else (145,) * 3)
    if retry and capture == "a":
        assert sheet_path.read_bytes() != previous_sheet


def test_find_phone_matches_prefixed_and_suffixed_names(tmp_path):
    for n in ("a16_low_g3a_eye_s0012.png", "a16_low_g3a_eye_s0062.png", "cab-dash_lowsun.png", "g3a_eye_s0012_1024.jpg"):
        frame(tmp_path / n, 100)
    (tmp_path / "small").mkdir()
    frame(tmp_path / "small" / "a16_low_g3a_eye_s0012.png", 100)
    names = sorted(f.name for f in ge.find_phone(tmp_path, "g3a_eye_s0012"))
    assert names == ["a16_low_g3a_eye_s0012.png", "g3a_eye_s0012_1024.jpg"]
    assert [f.name for f in ge.find_phone(tmp_path, "g3a_eye_s001")] == []   # no partial id match


@pytest.mark.parametrize("case", [
    "shared", "reversed-name", "reversed-spec", "shared-with-alternative", "distinct", "editor-only",
])
@pytest.mark.usefixtures("valid_audit")
def test_phone_path_assigns_to_at_most_one_camera(tmp_path, case):
    a, b, independent = "route-a", "route-b", "junction"
    cameras = [a, b, independent]
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    spec_order = cameras[::-1] if case == "reversed-spec" else cameras
    (region / "gate3_cameras.json").write_text(
        json.dumps({"cameras": [{"id": cam} for cam in spec_order]}), encoding="utf-8"
    )
    renders = tmp_path / "renders/High-clear"
    renders.mkdir(parents=True)
    for cam, value in zip(cameras, (120, 130, 140)):
        frame(renders / f"{cam}.png", value)

    phone = tmp_path / "phone"
    expected = {}
    if case != "editor-only":
        (phone / "run").mkdir(parents=True)
        expected[independent] = ("run/junction.png", 170)
    if case in ("distinct", "shared-with-alternative"):
        expected[a] = ("run/route-a.png", 180)
    if case == "distinct":
        expected[b] = ("run/route-b.png", 190)
    for relative, value in expected.values():
        frame(phone / relative, value)
    shared = case in ("shared", "reversed-name", "reversed-spec", "shared-with-alternative")
    if shared:
        relative = f"run/{b}_{a}.png" if case == "reversed-name" else f"run/{a}_{b}.png"
        frame(phone / relative, 110)

    cli = subprocess.run(
        [sys.executable, "-B", ge.__file__, "--repo", str(tmp_path), "--out", str(tmp_path),
         "--phone-dir", str(phone), "--region", "test", "--tiers", "High", "--lightings", "clear"],
        capture_output=True, text=True, check=False,
    )
    assert cli.returncode == int(shared), cli.stdout + cli.stderr
    result = json.loads((tmp_path / "gate3-evidence.json").read_text(encoding="utf-8"))
    checks = result["checks"]
    assert result["overall"] == ("FAIL" if shared else "PASS")
    assert set(result["phone_screencaps_missing_for"]) == set(cameras) - expected.keys()
    md = (tmp_path / "gate3-evidence.md").read_text(encoding="utf-8")
    assert f"Phone screencaps: {len(expected)}/3" in md
    for cam in cameras:
        assert result["sheets"][cam]["phone"] == ([str(phone / expected[cam][0])] if cam in expected else [])
        with PIL.open(tmp_path / "sheets" / f"{cam}.png") as sheet:
            assert sheet.getpixel((1100, 250)) == (expected[cam][1] if cam in expected else 40,) * 3

    exposure = checks["frame_exposure"]
    assert exposure["verdict"] == "PASS"
    assert exposure["frames_checked"] == 3 + len(expected) + int(shared)
    if case != "editor-only":
        assert checks["unique_phone_frames"]["verdict"] == "PASS"
        assignment = checks["unambiguous_phone_assignments"]
        assert assignment["verdict"] == ("FAIL" if shared else "PASS")
        assert assignment["conflicts"] == ([{"path": relative, "cameras": [a, b]}] if shared else [])
    else:
        assert "unambiguous_phone_assignments" not in checks
    if shared:
        assert f"phone frame `{relative}` matches cameras `{a}`, `{b}`" in md
        assert any(row["frame"] == f"phone {relative}" and row["ok"] for row in exposure["worst_p50"])


def test_spawn_camera_is_out_of_the_truck():
    d = json.loads((REPO / "Data/Regions/bialystok-industrial-c/gate3_cameras.json").read_text(encoding="utf-8"))
    c = next(c for c in d["cameras"] if c["id"] == "g3a_eye_s0012")
    assert c["s_m"] >= 12.0 + 12.0, "camera at the truck spawn (s=12 m) sits inside the cab (W-N10)"
