import json
import struct
import subprocess
import sys
import zlib
from pathlib import Path

import numpy as np
import pytest
from PIL import Image

from scripts.wire_gaps import measure

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "wire_gaps.py"


def run_cli(folders, *cameras):
    return subprocess.run(
        [sys.executable, str(SCRIPT), *map(str, folders), *cameras], capture_output=True, text=True
    )


def measure_frames(tmp_path, expected, drawn, *, background=180, solid_darkening=50):
    off = np.broadcast_to(np.asarray(background, dtype=np.uint8), expected.shape)
    solid = off.copy()
    solid[expected] -= solid_darkening
    on = off - drawn
    paths = [tmp_path / f"{name}.png" for name in ("on", "off", "solid")]
    for path, frame in zip(paths, (on, off, solid)):
        Image.fromarray(frame).save(path)
    return measure(*paths)


@pytest.mark.parametrize(
    ("layout", "gap_length", "wire_px", "gaps"),
    [
        ("parallel", 10, 80, 1),
        ("parallel", 0, 80, 0),
        ("single", 10, 40, 1),
        ("single", 2, 40, 0),
        ("crossing", 0, 78, 0),
        ("crossing", 20, 78, 1),
        ("diagonal", 10, 40, 1),
    ],
)
@pytest.mark.parametrize("rotate", [False, True])
def test_wire_gaps(tmp_path, layout, gap_length, wire_px, gaps, rotate):
    expected = np.zeros((48, 48), dtype=bool)
    if layout == "crossing":
        rows, cols = np.arange(4, 44), np.full(40, 22)
        expected[21, 4:44] = True
    else:
        rows = np.arange(4, 44) if layout == "diagonal" else np.full(40, 21)
        cols = np.arange(4, 44)
    expected[rows, cols] = True
    if layout == "parallel":
        expected[23, cols] = True
    drawn = expected.astype(np.uint8) * 50
    start = 20 if layout == "crossing" else 12
    drawn[rows[start:start + gap_length], cols[start:start + gap_length]] = 0
    if rotate:
        expected, drawn = np.rot90(expected), np.rot90(drawn)

    result = measure_frames(tmp_path, expected, drawn)

    assert result["wire_px"] == wire_px
    assert result["gaps_gt2px"] == result["gaps_alpha"] == result["gaps_bright_bg"] == gaps
    assert result["gaps_per_100px"] == round(100 * gaps / wire_px, 3)
    assert result["coverage_pct"] == round(100 * np.count_nonzero(drawn) / expected.sum(), 1)


@pytest.mark.parametrize("rotations", [0, 1])
def test_wire_gaps_reports_thick_crossing_overlap(tmp_path, rotations):
    expected = np.zeros((60, 90), dtype=bool)
    expected[25:28, 4:84] = expected[4:54, 37:40] = True
    drawn = expected.astype(np.uint8) * 50
    drawn[31:51, 37:40] = 0
    drawn[25:28, 37:40] = 0

    result = measure_frames(tmp_path, np.rot90(expected, rotations), np.rot90(drawn, rotations))

    assert result["wire_px"] == result["bright_bg_wire_px"] == 124
    assert result["gaps_gt2px"] == result["gaps_alpha"] == result["gaps_bright_bg"] == 1
    overlap = [25, 50, 28, 53] if rotations else [37, 25, 40, 28]
    assert result["uncertain_regions"] == [{"reason": "shared_overlap", "bounds_px": overlap}]


def test_wire_gaps_reports_unresolved_component(tmp_path):
    expected = np.zeros((50, 90), dtype=bool)
    expected[10:30, 20] = expected[29, 8:80] = expected[29:45, 50] = True
    drawn = expected.astype(np.uint8) * 50
    drawn[11:20, 20] = 0

    result = measure_frames(tmp_path, expected, drawn)

    assert result["sample_status"] == "measured"
    assert result["coverage_pct"] < 100
    assert result["uncertain_regions"] == [
        {"reason": "unresolved_component", "bounds_px": [8, 10, 80, 45]},
    ]


@pytest.mark.parametrize("transpose", [False, True])
@pytest.mark.parametrize(
    ("bright_sections", "holes", "bright_metrics", "overall_gaps"),
    [
        ([(8, 88)], [(42, 46), (58, 62)], (80, 2), 2),
        ([(12, 32), (40, 48), (56, 64)], [(42, 46), (58, 62)], (36, 2), 2),
        ([(40, 48), (56, 64)], [(42, 46), (58, 62)], (16, 2), 2),
        ([(12, 32), (40, 48), (56, 64)], [], (36, 0), 0),
        ([(40, 42), (43, 45)], [(40, 45)], (4, 0), 1),
        ([(40, 42), (43, 46)], [(40, 46)], (5, 1), 1),
    ],
)
def test_mixed_background_projects_bright_steps(tmp_path, transpose, bright_sections, holes, bright_metrics, overall_gaps):
    background = np.full((48, 96), 99, dtype=np.uint8)
    expected = np.zeros_like(background, dtype=bool)
    expected[24, 8:88] = True
    drawn = expected.astype(np.uint8) * 18
    for start, end in bright_sections:
        background[:, start:end] = 100
    for start, end in holes:
        drawn[24, start:end] = 0
    if transpose:
        expected, drawn, background = expected.T, drawn.T, background.T

    result = measure_frames(tmp_path, expected, drawn, background=background)

    assert (result["bright_bg_wire_px"], result["gaps_bright_bg"]) == bright_metrics
    assert result["sample_status"] == "measured"
    assert result["wire_px"] == 80
    assert result["gaps_gt2px"] == result["gaps_alpha"] == overall_gaps
    assert result["coverage_pct"] == round(100 * np.count_nonzero(drawn) / 80, 1)


@pytest.mark.parametrize("length", [11, 12])
def test_mixed_background_still_filters_short_full_trace(tmp_path, length):
    background = np.full((8, 40), 99, dtype=np.uint8)
    background[5, 4:4 + length] = 100
    expected = np.zeros_like(background, dtype=bool)
    expected[2, 4:36] = expected[5, 4:4 + length] = True
    drawn = expected.astype(np.uint8) * 18
    drawn[5, 8:11] = 0

    result = measure_frames(tmp_path, expected, drawn, background=background)

    bright_metrics = (0, None) if length == 11 else (12, 1)
    assert (result["bright_bg_wire_px"], result["gaps_bright_bg"]) == bright_metrics
    assert result["wire_px"] == 32 + bright_metrics[0]
    assert result["gaps_gt2px"] == int(length == 12)


def test_full_trace_axis_and_bright_coverage(tmp_path):
    background = np.full((24, 44), 99, dtype=np.uint8)
    background[3:15, 20] = 100
    background[15, 26:29] = 100
    expected = np.zeros_like(background, dtype=bool)
    expected[3:15, 20] = expected[15:17, 2:42] = True
    drawn = expected.astype(np.uint8) * 18
    drawn[3:15, 20] = 0
    drawn[15, 26:29] = 0

    result = measure_frames(tmp_path, expected, drawn, background=background)

    assert result["wire_px"] == 51
    assert result["gaps_gt2px"] == result["gaps_alpha"] == 1
    assert (result["bright_bg_wire_px"], result["gaps_bright_bg"]) == (15, 2)


@pytest.mark.parametrize(
    ("background", "darkening", "gaps"),
    [(180, 2, (1, 1, 1)), (180, 4, (0, 1, 0)), (90, 2, (1, 1, None))],
)
def test_contrast_conditions(tmp_path, background, darkening, gaps):
    expected = np.zeros((48, 48), dtype=bool)
    expected[21, 4:44] = True
    drawn = expected.astype(np.uint8) * 50
    drawn[21, 16:26] = darkening

    result = measure_frames(tmp_path, expected, drawn, background=background)

    assert tuple(result[key] for key in ("gaps_gt2px", "gaps_alpha", "gaps_bright_bg")) == gaps
    assert result["sample_status"] == "measured"
    assert result["wire_px"] == 40
    assert result["bright_bg_wire_px"] == (40 if background >= 100 else 0)
    assert result["coverage_pct"] == (75.0 if darkening < 3 else 100.0)


@pytest.mark.parametrize("background", [153, 154])
@pytest.mark.parametrize("darkening", [2, 3, 4])
def test_gray_contrast_threshold(tmp_path, background, darkening):
    expected = np.zeros((48, 96), dtype=bool)
    expected[24, 8:88] = True
    drawn = expected.astype(np.uint8) * darkening

    result = measure_frames(tmp_path, expected, drawn, background=background)

    assert result["wire_px"] == result["bright_bg_wire_px"] == 80
    assert result["coverage_pct"] == (0.0 if darkening == 2 else 100.0)
    assert result["gaps_gt2px"] == result["gaps_bright_bg"] == int(darkening == 2)
    assert result["gaps_alpha"] == 1
    assert result["contrast_p50"] == result["contrast_p10"] == darkening


@pytest.mark.parametrize(
    ("wire_rgb", "gap"), [
        ((186, 140, 148), 1),  # Rec.709 contrast 2.9998
        ((151, 150, 152), 0),  # Rec.709 contrast 3.0000
        ((116, 160, 156), 0),  # Rec.709 contrast 3.0002
    ],
)
def test_rgb_contrast_threshold(tmp_path, wire_rgb, gap):
    background = (154, 153, 155)
    paths = [tmp_path / f"{name}.png" for name in ("on", "off", "solid")]
    for path, line in zip(paths, (wire_rgb, background, (104, 103, 105))):
        frame = Image.new("RGB", (96, 48), background)
        frame.paste(line, (8, 24, 88, 25))
        frame.save(path)

    result = measure(*paths)

    assert result["wire_px"] == result["bright_bg_wire_px"] == 80
    assert result["gaps_gt2px"] == result["gaps_bright_bg"] == gap
    assert result["coverage_pct"] == (0.0 if gap else 100.0)
    assert result["gaps_alpha"] == 1
    assert result["contrast_p50"] == result["contrast_p10"] == 3.0


@pytest.mark.parametrize("background", [99, 100, 101])
@pytest.mark.parametrize("darkening", [2, 3, 4])
def test_bright_background_and_alpha_thresholds(tmp_path, background, darkening):
    expected = np.zeros((48, 96), dtype=bool)
    expected[24, 8:88] = True
    drawn = expected.astype(np.uint8) * darkening

    result = measure_frames(tmp_path, expected, drawn, background=background, solid_darkening=30)

    assert result["wire_px"] == 80
    assert result["bright_bg_wire_px"] == (0 if background == 99 else 80)
    assert result["gaps_bright_bg"] == (None if background == 99 else int(darkening == 2))
    assert result["gaps_alpha"] == int(darkening == 2)


@pytest.mark.parametrize(
    ("background", "solid_darkening", "wire_px"), [(50, 12, 0), (50, 13, 80), (150, 30, 0), (150, 31, 80)]
)
def test_solid_darkening_strict_thresholds(tmp_path, background, solid_darkening, wire_px):
    expected = np.zeros((48, 96), dtype=bool)
    expected[24, 8:88] = True
    drawn = expected.astype(np.uint8) * solid_darkening

    result = measure_frames(tmp_path, expected, drawn, background=background, solid_darkening=solid_darkening)

    assert result["wire_px"] == wire_px
    assert result["sample_status"] == ("measured" if wire_px else "no_wire_sample")


@pytest.mark.parametrize(
    ("role", "wrong_size"), [("on", (96, 1)), ("off", (95, 48)), ("solid", (96, 47))]
)
def test_cli_rejects_mismatched_frames_and_measures_valid_camera(tmp_path, role, wrong_size):
    off = np.full((48, 96), 180, dtype=np.uint8)
    solid = off.copy()
    solid[24, 8:88] = 40
    on = solid.copy()
    on[24, 38:48] = 180
    frames = {"on": on, "off": off, "solid": solid}
    folders = [tmp_path / name for name in frames]
    for folder, frame in zip(folders, frames.values()):
        folder.mkdir()
        Image.fromarray(frame).save(folder / "b-good.png")
        bad_frame = Image.fromarray(frame)
        if folder.name == role:
            if wrong_size == (96, 1):
                bad_frame = Image.fromarray(solid[24:25])
            else:
                bad_frame = bad_frame.crop((0, 0, *wrong_size))
        bad_frame.save(folder / "a-bad.png")

    result = run_cli(folders)

    assert result.returncode == 1
    assert "a-bad:" in result.stderr
    for name in frames:
        width, height = wrong_size if name == role else (96, 48)
        assert f"{name}={width}x{height}" in result.stderr
    (line,) = result.stdout.splitlines()
    camera, metrics = line.split(maxsplit=1)
    assert camera == "b-good"
    metrics = json.loads(metrics)
    assert (metrics["gaps_gt2px"], metrics["wire_px"], metrics["coverage_pct"]) == (1, 80, 87.5)


@pytest.fixture
def camera_folders(tmp_path):
    off = np.full((48, 96), 180, dtype=np.uint8)
    solid = off.copy()
    solid[24, 8:88] = 40
    on = solid.copy()
    on[24, 38:48] = 180
    full_line = off.copy()
    full_line[24, 8:88] = 80
    folders = {}
    for role, frame in (("on", on), ("off", off), ("solid", solid)):
        folder = tmp_path / role
        folder.mkdir()
        Image.fromarray(frame).save(folder / "a-gap.png")
        Image.fromarray(full_line if role == "on" else frame).save(folder / "b-good.png")
        folders[role] = folder
    return folders


@pytest.mark.parametrize("role", ["on", "off", "solid"])
def test_cli_reports_missing_frame_and_keeps_complete_metrics(camera_folders, role):
    full = run_cli(camera_folders.values())
    assert full.returncode == 0
    assert full.stderr == ""
    gap_line, good_line = full.stdout.splitlines()
    for line, camera, coverage, gaps in (
        (gap_line, "a-gap", 87.5, 1),
        (good_line, "b-good", 100.0, 0),
    ):
        name, payload = line.split(maxsplit=1)
        assert name == camera
        metrics = json.loads(payload)
        assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (80, coverage, gaps)

    missing = camera_folders[role] / "a-gap.png"
    missing.unlink()
    result = run_cli(camera_folders.values())

    assert result.returncode == 1
    assert result.stdout.splitlines() == [good_line]
    assert result.stderr.splitlines() == [f"a-gap: missing {role} PNG: {missing}"]


@pytest.mark.parametrize("role", ["on", "off", "solid"])
@pytest.mark.parametrize("cameras", [(), ("a-gap", "b-good")], ids=["auto", "explicit"])
@pytest.mark.parametrize("damage", ["truncated", "unrecognized"])
def test_cli_reports_unreadable_frame_and_keeps_other_camera(camera_folders, role, cameras, damage):
    path = camera_folders[role] / "a-gap.png"
    if damage == "truncated":
        path.write_bytes(path.read_bytes()[:48])
        with Image.open(path) as frame:
            assert frame.size == (96, 48)
            with pytest.raises(OSError, match="truncated"):
                frame.load()
        reason = "incomplete PNG IDAT chunk payload"
    else:
        path.write_bytes(b"not an image")
        reason = "invalid signature"

    result = run_cli(camera_folders.values(), "--require-wire", *cameras)

    assert result.returncode == 1
    (diagnostic,) = result.stderr.splitlines()
    assert diagnostic.startswith(f"a-gap: cannot read {role} PNG: {path}:")
    assert reason in diagnostic
    (line,) = result.stdout.splitlines()
    camera, payload = line.split(maxsplit=1)
    assert camera == "b-good"
    metrics = json.loads(payload)
    assert (metrics["wire_px"], metrics["gaps_gt2px"], metrics["coverage_pct"]) == (80, 0, 100.0)


@pytest.mark.parametrize("role", ["on", "off", "solid"])
@pytest.mark.parametrize("mode", [(), ("--require-wire",)], ids=["default", "required"])
@pytest.mark.parametrize(
    ("damage", "reason"),
    [
        ("missing-iend", "missing PNG IEND chunk"),
        ("iend-crc", "PNG IEND chunk CRC mismatch"),
        ("idat-crc", "PNG IDAT chunk CRC mismatch"),
        ("truncated-idat", "incomplete PNG IDAT chunk payload"),
    ],
)
def test_cli_requires_complete_png_chunks(camera_folders, role, mode, damage, reason):
    folders = camera_folders.values()
    full = run_cli(folders, *mode)
    assert full.returncode == 0
    assert full.stderr == ""
    gap_line, good_line = full.stdout.splitlines()
    camera, payload = gap_line.split(maxsplit=1)
    assert camera == "a-gap"
    metrics = json.loads(payload)
    assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (80, 87.5, 1)

    path = camera_folders[role] / "a-gap.png"
    data = bytearray(path.read_bytes())
    assert data[-8:-4] == b"IEND"
    idat_length, kind = struct.unpack_from(">I4s", data, 33)
    assert kind == b"IDAT" and idat_length > 1
    if damage == "missing-iend":
        del data[-12:]
    elif damage == "iend-crc":
        data[-1] ^= 1
    elif damage == "idat-crc":
        data[41 + idat_length] ^= 1
    else:
        del data[41 + idat_length // 2:]
    path.write_bytes(data)

    result = run_cli(folders, *mode)

    assert result.returncode == 1
    assert result.stdout.splitlines() == [good_line]
    assert result.stderr.splitlines() == [f"a-gap: cannot read {role} PNG: {path}: {reason}"]


@pytest.mark.parametrize(("role", "alpha"), [("on", 0), ("off", 254), ("solid", 128)])
def test_cli_rejects_non_opaque_rgba_and_keeps_other_camera(camera_folders, role, alpha):
    folders = camera_folders.values()
    good = run_cli(folders, "--require-wire", "b-good")
    assert good.returncode == 0
    path = camera_folders[role] / "a-gap.png"
    if role == "on":
        path.write_bytes((camera_folders[role] / "b-good.png").read_bytes())
    with Image.open(path) as frame:
        rgba = frame.convert("RGBA")
    opacity = rgba.getchannel("A")
    opacity.paste(alpha, (38, 24, 48, 25))
    rgba.putalpha(opacity)
    rgba.save(path)

    result = run_cli(folders, "--require-wire")

    assert result.returncode == 1
    assert result.stdout == good.stdout
    assert result.stderr.splitlines() == [
        f"a-gap: non-opaque {role} PNG: {path} (expected a fully opaque frame)"
    ]


@pytest.mark.parametrize("palette_alpha", [b"\xff\xff\x00", b"\xff\xff\xfe"])
def test_cli_checks_used_palette_entries(camera_folders, palette_alpha):
    folders = camera_folders.values()
    path = camera_folders["on"] / "a-gap.png"
    indices = np.zeros((48, 96), dtype=np.uint8)
    indices[24, 8:88] = 1
    indices[24, 38:48] = 0
    colors = [180, 180, 180, 40, 40, 40, 40, 40, 40]

    def save_indexed():
        frame = Image.fromarray(indices)
        frame.putpalette(colors)
        frame.save(path, transparency=palette_alpha)

    before = run_cli(folders, "--require-wire")
    assert before.returncode == 0
    gap_line, good_line = before.stdout.splitlines()
    metrics = json.loads(gap_line.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["gaps_gt2px"], metrics["coverage_pct"]) == (80, 1, 87.5)

    save_indexed()
    opaque = run_cli(folders, "--require-wire")
    assert opaque.returncode == 0
    assert opaque.stderr == ""
    assert opaque.stdout == before.stdout

    indices[24, 38:48] = 2
    save_indexed()
    transparent = run_cli(folders, "--require-wire")
    assert transparent.returncode == 1
    assert transparent.stdout.splitlines() == [good_line]
    assert transparent.stderr.splitlines() == [
        f"a-gap: non-opaque on PNG: {path} (expected a fully opaque frame)"
    ]


def test_cli_opaque_rgba_matches_rgb(camera_folders):
    folders = camera_folders.values()
    paths = [folder / camera for folder in folders for camera in ("a-gap.png", "b-good.png")]
    for path in paths:
        with Image.open(path) as frame:
            rgb = frame.convert("RGB")
        rgb.save(path)
    rgb_result = run_cli(folders, "--require-wire")
    assert rgb_result.returncode == 0
    assert rgb_result.stderr == ""

    for path in paths:
        with Image.open(path) as frame:
            rgba = frame.convert("RGBA")
        rgba.save(path)
    rgba_result = run_cli(folders, "--require-wire")

    assert rgba_result.returncode == 0
    assert rgba_result.stderr == ""
    assert rgba_result.stdout == rgb_result.stdout


def save_png16(path, samples, *, color_key=None):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    height, width, channels = samples.shape
    header = struct.pack(">IIBBBBB", width, height, 16, 6 if channels == 4 else 2, 0, 0, 0)
    trns = chunk(b"tRNS", struct.pack(">3H", *color_key)) if color_key is not None else b""
    pixels = b"".join(b"\x00" + row.tobytes() for row in samples.astype(">u2"))
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + trns
        + chunk(b"IDAT", zlib.compress(pixels)) + chunk(b"IEND", b"")
    )


@pytest.mark.parametrize("role", ["on", "off", "solid"])
@pytest.mark.parametrize("alpha", [65535, 65534, 65279])
def test_cli_checks_native_alpha_in_each_role(camera_folders, role, alpha):
    folders = camera_folders.values()
    control = run_cli(folders, "--require-wire")
    assert control.returncode == 0
    _, good_line = control.stdout.splitlines()
    path = camera_folders[role] / "a-gap.png"
    with Image.open(path) as frame:
        samples = np.asarray(frame.convert("RGBA"), dtype=np.uint16) * 257
    samples[24, 38:48, 3] = alpha
    save_png16(path, samples)

    result = run_cli(folders, "--require-wire")
    if alpha == 65535:
        assert result.returncode == 0
        assert result.stderr == ""
        assert result.stdout == control.stdout
    else:
        assert result.returncode == 1
        assert result.stdout.splitlines() == [good_line]
        assert result.stderr.splitlines() == [
            f"a-gap: non-opaque {role} PNG: {path} (expected a fully opaque frame)"
        ]


def test_cli_checks_native_rgb_color_key(camera_folders):
    folders = camera_folders.values()
    control = run_cli(folders, "--require-wire")
    assert control.returncode == 0
    _, good_line = control.stdout.splitlines()
    path = camera_folders["off"] / "a-gap.png"
    with Image.open(path) as frame:
        samples = np.asarray(frame.convert("RGB"), dtype=np.uint16) << 8
    color_key = (180 << 8, 180 << 8, (180 << 8) + 1)
    save_png16(path, samples, color_key=color_key)
    unused = run_cli(folders, "--require-wire")
    assert unused.returncode == 0
    assert unused.stderr == ""
    assert unused.stdout == control.stdout

    samples[24, 38:48] = color_key
    save_png16(path, samples, color_key=color_key)
    used = run_cli(folders, "--require-wire")
    assert used.returncode == 1
    assert used.stdout.splitlines() == [good_line]
    assert used.stderr.splitlines() == [
        f"a-gap: non-opaque off PNG: {path} (expected a fully opaque frame)"
    ]


def test_cli_checks_only_explicit_cameras(camera_folders):
    missing = camera_folders["solid"] / "a-gap.png"
    missing.unlink()

    good = run_cli(camera_folders.values(), "b-good")
    assert good.returncode == 0
    assert good.stderr == ""
    assert [line.split()[0] for line in good.stdout.splitlines()] == ["b-good"]

    bad = run_cli(camera_folders.values(), "a-gap", "absent")
    assert bad.returncode == 1
    assert bad.stdout == ""
    assert bad.stderr.splitlines() == [f"a-gap: missing solid PNG: {missing}"] + [
        f"absent: missing {role} PNG: {folder / 'absent.png'}" for role, folder in camera_folders.items()
    ]


@pytest.mark.parametrize("present_role", ["off", "solid"])
def test_cli_discovers_camera_in_just_one_directory(camera_folders, present_role):
    for role, folder in camera_folders.items():
        (folder / "b-good.png").unlink()
        if role != present_role:
            (folder / "a-gap.png").unlink()

    result = run_cli(camera_folders.values())

    assert result.returncode == 1
    assert result.stdout == ""
    assert result.stderr.splitlines() == [
        f"a-gap: missing {role} PNG: {folder / 'a-gap.png'}"
        for role, folder in camera_folders.items()
        if role != present_role
    ]


def test_cli_reports_empty_automatic_selection(tmp_path):
    folders = [tmp_path / role for role in ("on", "off", "solid")]
    for folder in folders:
        folder.mkdir()

    result = run_cli(folders)

    assert result.returncode == 1
    assert result.stdout == ""
    assert "No camera PNGs found" in result.stderr


@pytest.mark.parametrize("empty_sample", ["solid-off", "short"])
def test_cli_reports_no_wire_sample_and_keeps_other_results(camera_folders, empty_sample):
    with Image.open(camera_folders["off"] / "a-gap.png") as frame:
        off = frame.copy()
    if empty_sample == "short":
        off.paste(40, (8, 24, 19, 25))  # 11 connected pixels
    off.save(camera_folders["solid"] / "a-gap.png")

    folders = camera_folders.values()
    normal = run_cli(folders)
    strict = run_cli(folders, "a-gap", "--require-wire", "b-good")

    assert normal.returncode == 0
    assert normal.stderr == ""
    assert strict.returncode == 1
    assert strict.stderr.splitlines() == ["a-gap: no measurable wire sample (wire_px=0)"]
    assert strict.stdout == normal.stdout
    (empty_name, empty_metrics), (good_name, good_metrics) = (
        line.split(maxsplit=1) for line in strict.stdout.splitlines()
    )
    assert empty_name == "a-gap"
    assert json.loads(empty_metrics) == {
        "sample_status": "no_wire_sample",
        "wire_px": 0,
        "gaps_gt2px": None,
        "gaps_per_100px": None,
        "coverage_pct": None,
        "contrast_p50": None,
        "contrast_p10": None,
        "gaps_alpha": None,
        "bright_bg_wire_px": 0,
        "gaps_bright_bg": None,
    }
    assert good_name == "b-good"
    measured = json.loads(good_metrics)
    assert measured["sample_status"] == "measured"
    assert measured["wire_px"] == measured["bright_bg_wire_px"] == 80
    assert measured["coverage_pct"] == 100.0
    assert measured["gaps_gt2px"] == measured["gaps_bright_bg"] == 0


@pytest.mark.parametrize("encoding", ["copy", "recompressed", "rgba"])
def test_require_wire_rejects_duplicate_rgb_and_keeps_other_camera(camera_folders, encoding):
    folders = camera_folders.values()
    on = camera_folders["on"] / "a-gap.png"
    solid = camera_folders["solid"] / "a-gap.png"
    good = run_cli(folders, "--require-wire")
    assert good.returncode == 0
    gap_line, full_line = good.stdout.splitlines()
    for line, expected in ((gap_line, (80, 87.5, 1)), (full_line, (80, 100.0, 0))):
        metrics = json.loads(line.split(maxsplit=1)[1])
        assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == expected

    if encoding == "copy":
        solid.write_bytes(on.read_bytes())
    else:
        with Image.open(on) as frame:
            reencoded = frame.convert("RGBA") if encoding == "rgba" else frame
            reencoded.save(solid, compress_level=0)
        assert solid.read_bytes() != on.read_bytes()

    result = run_cli(folders, "--require-wire")
    assert result.returncode == 1
    assert result.stdout.splitlines() == [full_line]
    assert result.stderr.splitlines() == [
        f"a-gap: identical decoded RGB in on PNG: {on} and solid PNG: {solid}"
    ]

    diagnostic = run_cli(folders, "a-gap")
    assert diagnostic.returncode == 0
    metrics = json.loads(diagnostic.stdout.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (70, 100.0, 0)


def test_require_wire_measures_invisible_wire(camera_folders):
    folders = camera_folders.values()
    on = camera_folders["on"] / "a-gap.png"
    off = camera_folders["off"] / "a-gap.png"
    on.write_bytes(off.read_bytes())

    result = run_cli(folders, "--require-wire", "a-gap")
    assert result.returncode == 0
    assert result.stderr == ""
    metrics = json.loads(result.stdout.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (80, 0.0, 1)


def test_require_wire_distinguishes_on_frame_dimensions(camera_folders):
    for camera, size in (("a-gap", (96, 48)), ("b-good", (48, 96))):
        on = Image.new("RGB", size, (180, 180, 180))
        solid = on.copy()
        solid.paste((40, 40, 40), (8, 24, 40, 25))
        for role, frame in (("on", on), ("off", on), ("solid", solid)):
            frame.save(camera_folders[role] / f"{camera}.png")

    result = run_cli(camera_folders.values(), "--require-wire")
    assert result.returncode == 0
    assert result.stderr == ""
    rows = dict(line.split(maxsplit=1) for line in result.stdout.splitlines())
    assert set(rows) == {"a-gap", "b-good"}
    for payload in rows.values():
        metrics = json.loads(payload)
        assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (32, 0.0, 1)


@pytest.mark.parametrize("encoding", ["copy", "rgba"])
@pytest.mark.parametrize("cameras", [(), ("b-good", "c-independent", "a-gap")])
def test_require_wire_rejects_shared_on_frame(camera_folders, encoding, cameras):
    folders = camera_folders.values()
    for role, folder in camera_folders.items():
        with Image.open(folder / "b-good.png") as frame:
            rgb = frame.convert("RGB")
        # Camera c shares only the off frame with b. In a, solid differs outside the wire.
        independent = rgb.copy()
        if role != "off":
            independent.putpixel((0, 0), (181, 181, 181))
        independent.save(folder / "c-independent.png")
        if role == "solid":
            rgb.putpixel((1, 0), (181, 181, 181))
            rgb.save(folder / "a-gap.png")

    control = run_cli(folders, "--require-wire", *cameras)
    assert control.returncode == 0
    assert control.stderr == ""
    control_metrics = dict(line.split(maxsplit=1) for line in control.stdout.splitlines())
    assert set(control_metrics) == {"a-gap", "b-good", "c-independent"}
    gap = json.loads(control_metrics["a-gap"])
    assert (gap["wire_px"], gap["coverage_pct"], gap["gaps_bright_bg"]) == (80, 87.5, 1)

    source = camera_folders["on"] / "b-good.png"
    target = camera_folders["on"] / "a-gap.png"
    if encoding == "copy":
        target.write_bytes(source.read_bytes())
    else:
        with Image.open(source) as frame:
            frame.convert("RGBA").save(target)

    result = run_cli(folders, "--require-wire", *cameras)
    assert result.returncode == 1
    assert result.stdout.splitlines() == [f"c-independent {control_metrics['c-independent']}"]
    (diagnostic,) = result.stderr.splitlines()
    assert "duplicate decoded RGB on frame across cameras" in diagnostic
    assert f"a-gap: on PNG: {target}" in diagnostic
    assert f"b-good: on PNG: {source}" in diagnostic
    assert "c-independent" not in diagnostic

    unrestricted = run_cli(folders, *cameras)
    assert unrestricted.returncode == 0
    assert unrestricted.stderr == ""
    metrics = dict(line.split(maxsplit=1) for line in unrestricted.stdout.splitlines())
    assert metrics == {**control_metrics, "a-gap": control_metrics["b-good"]}


@pytest.mark.parametrize(
    ("encoding", "cameras", "distinct_by"),
    [
        ("RGB", (), "role_order"),
        ("RGBA", ("c-independent", "a-gap", "b-good"), "rgb"),
    ],
)
def test_require_wire_rejects_duplicate_camera_triples(camera_folders, encoding, cameras, distinct_by):
    folders = camera_folders.values()
    for role, folder in camera_folders.items():
        source_role = {"on": "solid", "solid": "on"}.get(role, role) if distinct_by == "role_order" else role
        with Image.open(camera_folders[source_role] / "b-good.png") as frame:
            independent = frame.convert("RGB")
        if distinct_by == "rgb" and role == "on":
            # Change full RGB without changing the luma of this background pixel.
            independent.putpixel((0, 0), (197, 170, 229))
        independent.save(folder / "c-independent.png")
        for camera in ("a-gap", "b-good"):
            path = folder / f"{camera}.png"
            with Image.open(path) as frame:
                rgb = frame.convert("RGB")
            rgb.save(path)

    control = run_cli(folders, "--require-wire", *cameras)
    assert control.returncode == 0
    assert control.stderr == ""
    control_metrics = dict(line.split(maxsplit=1) for line in control.stdout.splitlines())
    assert set(control_metrics) == {"a-gap", "b-good", "c-independent"}
    gap = json.loads(control_metrics["a-gap"])
    assert (gap["wire_px"], gap["coverage_pct"], gap["gaps_bright_bg"]) == (80, 87.5, 1)

    for folder in folders:
        source = folder / "b-good.png"
        target = folder / "a-gap.png"
        if encoding == "RGB":
            target.write_bytes(source.read_bytes())
        else:
            with Image.open(source) as frame:
                frame.convert("RGBA").save(target)

    rejected = run_cli(folders, "--require-wire", *cameras)
    assert rejected.returncode == 1
    assert rejected.stdout.splitlines() == [f"c-independent {control_metrics['c-independent']}"]
    (diagnostic,) = rejected.stderr.splitlines()
    assert "duplicate decoded RGB on/off/solid triple across cameras" in diagnostic
    for camera in ("a-gap", "b-good"):
        assert f"{camera}:" in diagnostic
        for role, folder in camera_folders.items():
            assert f"{role} PNG: {folder / (camera + '.png')}" in diagnostic
    assert "c-independent" not in diagnostic

    diagnostic_mode = run_cli(folders, *cameras)
    assert diagnostic_mode.returncode == 0
    assert diagnostic_mode.stderr == ""
    assert len(diagnostic_mode.stdout.splitlines()) == 3


def test_require_wire_compares_rgb_even_when_full_frame_luma_matches(camera_folders):
    solid = camera_folders["solid"] / "b-good.png"
    with Image.open(solid) as frame:
        on = frame.convert("RGB")
    on.putpixel((0, 0), (197, 170, 229))  # Same Rec.709 luma as (180, 180, 180).
    on.save(camera_folders["on"] / "b-good.png")

    result = run_cli(camera_folders.values(), "--require-wire", "b-good")
    assert result.returncode == 0
    assert result.stderr == ""
    metrics = json.loads(result.stdout.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (80, 100.0, 0)


def test_require_wire_rejects_three_identical_frames(camera_folders):
    off = camera_folders["off"] / "a-gap.png"
    on = camera_folders["on"] / "a-gap.png"
    solid = camera_folders["solid"] / "a-gap.png"
    for path in (on, solid):
        path.write_bytes(off.read_bytes())

    result = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert result.returncode == 1
    assert result.stdout == ""
    assert result.stderr.splitlines() == [
        f"a-gap: identical decoded RGB in on PNG: {on} and solid PNG: {solid}"
    ]
    diagnostic = run_cli(camera_folders.values(), "a-gap")
    assert diagnostic.returncode == 0
    assert json.loads(diagnostic.stdout.split(maxsplit=1)[1])["sample_status"] == "no_wire_sample"


def test_require_wire_accepts_measurable_dark_wire(camera_folders):
    off = np.full((48, 96), 90, dtype=np.uint8)
    solid = off.copy()
    solid[24, 8:88] = 20
    on = solid.copy()
    on[24, 38:48] = 90
    for role, frame in (("on", on), ("off", off), ("solid", solid)):
        Image.fromarray(frame).save(camera_folders[role] / "a-gap.png")
    result = run_cli(camera_folders.values(), "--require-wire", "a-gap")

    assert result.returncode == 0
    assert result.stderr == ""
    camera, payload = result.stdout.split(maxsplit=1)
    assert camera == "a-gap"
    measured = json.loads(payload)
    assert measured["sample_status"] == "measured"
    assert measured["wire_px"] == 80
    assert measured["coverage_pct"] == 87.5
    assert measured["gaps_gt2px"] == measured["gaps_alpha"] == 1
    assert measured["bright_bg_wire_px"] == 0
    assert measured["gaps_bright_bg"] is None


@pytest.mark.parametrize("background", [150, 193], ids=["clear", "overcast"])
@pytest.mark.parametrize("comparison", ["on-on", "on-solid"])
def test_require_wire_uses_native_identity_for_camera_selection(camera_folders, background, comparison):
    folders = camera_folders.values()
    first = camera_folders["on"] / "a-gap.png"
    second = (
        camera_folders["on"] / "b-good.png" if comparison == "on-on"
        else camera_folders["solid"] / "a-gap.png"
    )
    with Image.open(first) as frame:
        rgb = frame.convert("RGB")
    rgb.putpixel((0, 0), (background, 180, 180))
    rgb.save(first)
    samples = np.asarray(rgb, dtype=np.uint16) * 257
    save_png16(second, samples)

    # Exact expansion of the RGB8 frame is still a copy.
    mixed = run_cli(folders, "--require-wire")
    assert mixed.returncode == 1
    assert str(first) in mixed.stderr and str(second) in mixed.stderr

    # An exact RGB16 copy is also rejected when neither frame is an RGB8 expansion.
    samples[0, 0, 0] ^= 1
    save_png16(first, samples)
    save_png16(second, samples)
    exact = run_cli(folders, "--require-wire")
    assert exact.returncode == 1
    assert exact.stderr == mixed.stderr
    assert exact.stdout == mixed.stdout

    samples[0, 0, 0] ^= 1
    save_png16(second, samples)
    plain = run_cli(folders)
    distinct = run_cli(folders, "--require-wire")
    assert plain.returncode == distinct.returncode == 0
    assert plain.stderr == distinct.stderr == ""
    assert len(distinct.stdout.splitlines()) == 2
    assert distinct.stdout == plain.stdout


@pytest.mark.parametrize("distinct_role", ["off", "solid"])
def test_require_wire_uses_native_identity_for_full_triple(camera_folders, distinct_role):
    for folder in camera_folders.values():
        source = folder / "a-gap.png"
        (folder / "b-good.png").write_bytes(source.read_bytes())
    folder = camera_folders[distinct_role]
    with Image.open(folder / "a-gap.png") as frame:
        samples = np.asarray(frame.convert("RGB"), dtype=np.uint16) * 257
    save_png16(folder / "b-good.png", samples)

    exact = run_cli(camera_folders.values(), "--require-wire")
    assert exact.returncode == 1
    assert "duplicate decoded RGB on/off/solid triple across cameras" in exact.stderr
    for role, role_folder in camera_folders.items():
        for camera in ("a-gap", "b-good"):
            assert f"{role} PNG: {role_folder / (camera + '.png')}" in exact.stderr

    samples[0, 0, 0] ^= 1
    save_png16(folder / "b-good.png", samples)
    distinct = run_cli(camera_folders.values(), "--require-wire")
    assert distinct.returncode == 1
    assert distinct.stdout == exact.stdout == ""
    assert distinct.stderr.strip() == (
        "duplicate decoded RGB on frame across cameras: "
        f"a-gap: on PNG: {camera_folders['on'] / 'a-gap.png'}; "
        f"b-good: on PNG: {camera_folders['on'] / 'b-good.png'}"
    )


@pytest.mark.parametrize("background", [180, 150], ids=["clear", "overcast"])
@pytest.mark.parametrize("formats", [
    ("L8", "L8", "L8"),
    ("RGB16", "RGB16", "RGB16"),
    ("L16", "L16", "L16"),
    ("L16", "L8", "L8"),
    ("L8", "L16", "L8"),
    ("L8", "L8", "L16"),
    ("L16", "L8", "RGB16"),
])
def test_wire_gaps_measures_equivalent_png_samples(camera_folders, background, formats):
    off = np.full((48, 96), background, dtype=np.uint8)
    on, solid = off.copy(), off.copy()
    on[24, 8:88] -= 10
    on[24, 40:50] = background
    solid[24, 8:88] -= 65
    paths = []
    for folder, samples, encoding in zip(camera_folders.values(), (on, off, solid), formats):
        path = folder / "a-gap.png"
        paths.append(path)
        if encoding == "L8":
            Image.fromarray(samples).save(path)
        else:
            native = samples.astype(np.uint16) * 257
            if encoding == "L16":
                Image.fromarray(native).save(path)
            else:
                save_png16(path, np.repeat(native[..., None], 3, axis=2))

    result = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert result.returncode == 0, result.stderr
    assert result.stderr == ""
    metrics = json.loads(result.stdout.split(maxsplit=1)[1])
    assert metrics == measure(*paths)
    assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_gt2px"], metrics["contrast_p50"]) == (
        80, 87.5, 1, 10.0,
    )


@pytest.mark.parametrize(("offset", "contrast", "coverage", "gaps"), [(128, 3.0, 100.0, 0), (129, 2.0, 0.0, 1)])
def test_l16_rounds_to_nearest_level_at_drawn_threshold(camera_folders, offset, contrast, coverage, gaps):
    on = camera_folders["on"] / "a-gap.png"
    samples = np.full((48, 96), 180 * 257, dtype=np.uint16)
    samples[24, 8:88] = 177 * 257 + offset
    Image.fromarray(samples).save(on)

    result = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert result.returncode == 0, result.stderr
    metrics = json.loads(result.stdout.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["contrast_p50"], metrics["coverage_pct"], metrics["gaps_gt2px"]) == (
        80, contrast, coverage, gaps,
    )


def test_require_wire_reports_l16_without_a_wire_sample(camera_folders):
    for role, value in (("on", 179), ("off", 180), ("solid", 180)):
        samples = np.full((48, 96), value * 257, dtype=np.uint16)
        Image.fromarray(samples).save(camera_folders[role] / "a-gap.png")

    result = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert result.returncode == 1
    assert result.stderr.strip() == "a-gap: no measurable wire sample (wire_px=0)"
    metrics = json.loads(result.stdout.split(maxsplit=1)[1])
    assert (metrics["wire_px"], metrics["sample_status"]) == (0, "no_wire_sample")


@pytest.mark.parametrize("comparison", ["on-on", "on-solid"])
def test_require_wire_keeps_native_l16_identity(camera_folders, comparison):
    first = camera_folders["on"] / "a-gap.png"
    if comparison == "on-on":
        second = camera_folders["on"] / "b-good.png"
    else:
        second = camera_folders["solid"] / "a-gap.png"
    with Image.open(first) as frame:
        native = np.asarray(frame, dtype=np.uint16) * 257
    Image.fromarray(native).save(second)
    exact_expansion = run_cli(camera_folders.values(), "--require-wire")
    assert exact_expansion.returncode == 1
    assert str(first) in exact_expansion.stderr and str(second) in exact_expansion.stderr

    native[0, 0] += 1
    Image.fromarray(native).save(first)
    distinct = run_cli(camera_folders.values(), "--require-wire")
    assert distinct.returncode == 0, distinct.stderr
    assert distinct.stderr == ""
    assert len(distinct.stdout.splitlines()) == 2

    Image.fromarray(native).save(second)
    exact_native = run_cli(camera_folders.values(), "--require-wire")
    assert exact_native.returncode == 1
    assert exact_native.stderr == exact_expansion.stderr
    assert exact_native.stdout == exact_expansion.stdout


@pytest.mark.parametrize("role", ["on", "off", "solid"])
def test_cli_checks_native_l16_color_key(camera_folders, role):
    path = camera_folders[role] / "a-gap.png"
    with Image.open(path) as frame:
        native = np.asarray(frame, dtype=np.uint16) * 257
    color_key = 180 * 257 + 1
    Image.fromarray(native).save(path, transparency=color_key)
    allowed = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert allowed.returncode == 0, allowed.stderr

    native[0, 0] = color_key
    Image.fromarray(native).save(path, transparency=color_key)
    rejected = run_cli(camera_folders.values(), "--require-wire", "a-gap")
    assert rejected.returncode == 1
    assert rejected.stdout == ""
    assert rejected.stderr.strip() == f"a-gap: non-opaque {role} PNG: {path} (expected a fully opaque frame)"
