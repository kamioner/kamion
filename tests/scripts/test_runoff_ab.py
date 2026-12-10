import json
import struct
import subprocess
import sys
import zlib
from pathlib import Path

import numpy as np
import pytest
from PIL import Image, ImageDraw


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "runoff_ab.py"


def visible_direction(horizontal, vertical, ratio):
    return {
        "visible_horizontal_energy": horizontal,
        "visible_vertical_energy": vertical,
        "visible_vert_ratio": ratio,
    }


@pytest.mark.parametrize("transpose", [False, True])
@pytest.mark.parametrize(
    ("background_delta", "full_ratio", "transposed_full_ratio"),
    [(0, 10.0, 0.1), (-10, 0.08, 11.85), (2, 0.34, 2.98)],
    ids=["control", "brightening", "below-threshold"],
)
def test_runoff_cli_direction_ignores_subthreshold_background(
    tmp_path, transpose, background_delta, full_ratio, transposed_full_ratio
):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    delta = np.zeros((172, 280), dtype=np.int16)
    delta[26:146, 22:34] = 20
    for row in range(14, 154, 8):
        delta[row:row + 4, 62:266] = background_delta
    if transpose:
        delta = delta.T
    Image.fromarray((150 - delta).astype(np.uint8)).save(on / "probe.png")
    Image.new("L", delta.shape[::-1], 150).save(off / "probe.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "probe"],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == "probe"
    assert json.loads(payload) == {
        "px_ge3": 1440,
        "p99_dark": 20.0,
        "vert_ratio": transposed_full_ratio if transpose else full_ratio,
        "top_share": 0.5,
        **(visible_direction(480, 4800, 0.1) if transpose else visible_direction(4800, 480, 10.0)),
    }


def test_runoff_cli_direction_is_undefined_for_uniform_visible_darkening(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    Image.new("L", (8, 8), 120).save(on / "probe.png")
    Image.new("L", (8, 8), 140).save(off / "probe.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "probe"],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    assert json.loads(result.stdout.split(" ", 1)[1]) == {
        "px_ge3": 64, "p99_dark": 20.0, "vert_ratio": 0.0, "top_share": 0.5,
        **visible_direction(0, 0, None),
    }


@pytest.mark.parametrize("background", [153, 154])
@pytest.mark.parametrize(
    ("delta_rgb", "expected_pixels", "expected_p99"),
    [
        ((2, 2, 2), 0, 0.0),
        ((3, 3, 3), 60, 3.0),
        ((4, 4, 4), 60, 4.0),
        ((-32, 13, 7), 0, 0.0),  # Rec.709 numerator 29_998.
        ((38, -7, -1), 60, 3.0),  # Rec.709 numerator 30_002.
    ],
    ids=["gray-2", "gray-3", "gray-4", "rgb-below", "rgb-above"],
)
def test_runoff_cli_uses_exact_luminance_threshold(tmp_path, background, delta_rgb,
                                                 expected_pixels, expected_p99):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    frame = Image.new("RGB", (48, 36), (background,) * 3)
    frame.save(off / "probe.png")
    color = tuple(background - delta for delta in delta_rgb)
    ImageDraw.Draw(frame).rectangle((21, 5, 23, 24), fill=color)
    frame.save(on / "probe.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "probe"],
        capture_output=True, text=True, check=True,
    )
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == "probe"
    assert result.stderr == ""
    delta = (2126 * delta_rgb[0] + 7152 * delta_rgb[1] + 722 * delta_rgb[2]) * 257
    assert json.loads(payload) == {
        "px_ge3": expected_pixels,
        "p99_dark": expected_p99,
        "vert_ratio": 6.67,
        "top_share": 0.5 if expected_pixels else 0.0,
        **(visible_direction(40 * delta / 2_570_000, 6 * delta / 2_570_000, 6.67)
           if expected_pixels else visible_direction(0, 0, None)),
    }


@pytest.mark.parametrize(
    ("camera", "streak", "ratio", "top_share", "horizontal", "vertical"),
    [
        ("interior_horizontal", (2, 3, 4, 3), 0.33, 1.0, 40, 120),
        ("interior_vertical", (3, 2, 3, 4), 3.0, 0.67, 120, 40),
        ("bottom_edge", (2, 7, 4, 7), 0.67, 1.0, 40, 60),
        ("right_edge", (7, 2, 7, 4), 1.5, 0.67, 60, 40),
        ("zero_vertical_energy", (7, 0, 7, 7), 160_000_000.0, 0.5, 160, 0),
        ("zero_horizontal_energy", (0, 7, 7, 7), 0.0, 1.0, 0, 160),
    ],
)
def test_runoff_cli_measures_all_in_frame_neighbors(
    tmp_path, camera, streak, ratio, top_share, horizontal, vertical
):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    frame = Image.new("L", (8, 8), 140)
    frame.save(off / f"{camera}.png")
    ImageDraw.Draw(frame).line(streak, fill=120)
    frame.save(on / f"{camera}.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), camera],
        capture_output=True, text=True, check=True,
    )
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == camera
    assert result.stderr == ""
    assert json.loads(payload) == {
        "px_ge3": 8 if not (horizontal and vertical) else 3,
        "p99_dark": 20.0,
        "vert_ratio": ratio,
        "top_share": top_share,
        **visible_direction(horizontal, vertical, ratio if vertical else None),
    }


def test_runoff_top_share_is_invariant_when_disjoint_streaks_share_columns(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    base = Image.new("RGB", (48, 36), (140, 140, 140))
    for camera, lower_x, corner in [("offset", 29, 139), ("aligned", 12, 140)]:
        frame = base.copy()
        frame.putpixel((0, 0), (corner,) * 3)
        frame.save(off / f"{camera}.png")
        draw = ImageDraw.Draw(frame)
        draw.rectangle((12, 6, 14, 7), fill=(120, 120, 120))
        draw.rectangle((lower_x, 20, lower_x + 2, 25), fill=(120, 120, 120))
        frame.save(on / f"{camera}.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True, check=True,
    )
    expected = {
        "px_ge3": 24, "p99_dark": 20.0, "vert_ratio": 1.33, "top_share": 0.50,
        **visible_direction(320, 240, 1.33),
    }
    assert result.stderr == ""
    assert [line.split(" ", 1)[0] for line in result.stdout.splitlines()] == ["aligned", "offset"]
    for line in result.stdout.splitlines():
        assert json.loads(line.split(" ", 1)[1]) == expected


@pytest.mark.parametrize(
    ("darkening", "expected_top_share"),
    [
        ([3, 9, 18], 0.40),
        ([3, 9, 18, 2, 6], 0.50),
    ],
    ids=["odd-length-includes-middle", "subthreshold-gap-isolates-single-pixel"],
)
def test_runoff_top_share_weights_each_run_by_darkening(tmp_path, darkening, expected_top_share):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    base = Image.new("L", (3, len(darkening)), 140)
    base.save(off / "probe.png")
    for y, level in enumerate(darkening):
        base.putpixel((1, y), 140 - level)
    base.save(on / "probe.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "probe"],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    metrics = json.loads(result.stdout.split(" ", 1)[1])
    assert metrics["px_ge3"] == sum(level >= 3 for level in darkening)
    assert metrics["top_share"] == expected_top_share


@pytest.fixture
def runoff_pair(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    camera = "photo_P11-094"
    frame = Image.new("RGB", (100, 60), (135, 131, 117))
    frame.save(off / f"{camera}.png")
    draw = ImageDraw.Draw(frame)
    for x, end in [(22, 26), (31, 40), (65, 34)]:
        draw.rectangle((x, 5, x + 2, end), fill=(110, 106, 92))
    frame.save(on / f"{camera}.png")
    return on, off, camera


@pytest.mark.parametrize(
    ("on_contents", "off_contents"),
    [("empty", "empty"), ("text", "text"), ("missing", "missing"), ("empty", "missing")],
    ids=["empty", "text-only", "both-missing", "one-missing"],
)
def test_runoff_cli_rejects_empty_camera_discovery(tmp_path, on_contents, off_contents):
    on, off = tmp_path / "on", tmp_path / "off"
    for path, contents in ((on, on_contents), (off, off_contents)):
        if contents != "missing":
            path.mkdir()
        if contents == "text":
            (path / "capture.txt").write_text("no images", encoding="utf-8")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True,
    )

    assert result.returncode == 1
    assert result.stdout == ""
    assert "no camera PNGs found" in result.stderr
    assert str(on) in result.stderr
    assert str(off) in result.stderr


@pytest.mark.parametrize("explicit", [True, False], ids=["explicit", "auto"])
def test_runoff_cli_reports_missing_sides_and_keeps_valid_metrics(runoff_pair, explicit):
    on, off, camera = runoff_pair
    cmd = [sys.executable, "-B", str(SCRIPT), str(on), str(off)]
    valid = subprocess.run(cmd + [camera], capture_output=True, text=True, check=True)
    name, payload = valid.stdout.strip().split(" ", 1)
    metrics = json.loads(payload)
    assert name == camera
    assert metrics["px_ge3"] == 264
    assert metrics["p99_dark"] == 25.0
    assert valid.stderr == ""

    (on / "only_on.png").write_bytes((on / f"{camera}.png").read_bytes())
    (off / "only_off.png").write_bytes((off / f"{camera}.png").read_bytes())
    selected = ["only_off", "only_on", "neither", camera] if explicit else []
    mixed = subprocess.run(cmd + selected, capture_output=True, text=True)
    assert mixed.returncode == 1
    assert mixed.stdout == valid.stdout
    expected = ["only_off: missing on PNG", "only_on: missing off PNG"]
    if explicit:
        expected.append("neither: missing on and off PNGs")
    assert mixed.stderr.splitlines() == expected


@pytest.mark.parametrize("side", ["on", "off"])
@pytest.mark.parametrize("order", ["auto", "broken-first", "broken-last"])
@pytest.mark.parametrize("cut", [24, 50], ids=["header", "image-data"])
def test_runoff_cli_reports_corrupt_path_and_keeps_valid_metrics(runoff_pair, side, order, cut):
    on, off, camera = runoff_pair
    broken = "a-przerwana"
    for folder in (on, off):
        data = (folder / f"{camera}.png").read_bytes()
        (folder / f"{broken}.png").write_bytes(data[:cut] if folder.name == side else data)
    selection = {
        "auto": [],
        "broken-first": [broken, camera],
        "broken-last": [camera, broken],
    }[order]

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), *selection],
        capture_output=True, text=True,
    )
    assert result.returncode == 1
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == camera
    assert json.loads(payload) == {
        "px_ge3": 264, "p99_dark": 25.0, "vert_ratio": 9.78, "top_share": 0.5,
        **visible_direction(4400, 450, 9.78),
    }
    diagnostic, = result.stderr.splitlines()
    bad_path = on.parent / side / f"{broken}.png"
    assert diagnostic.startswith(f"{broken}: cannot read {side} PNG {bad_path}: ")


@pytest.mark.parametrize("role", ["on", "off"])
@pytest.mark.parametrize(
    ("defect", "reason"),
    [
        ("missing-iend", "missing PNG IEND chunk"),
        ("iend-crc", "PNG IEND chunk CRC mismatch"),
        ("idat-crc", "PNG IDAT chunk CRC mismatch"),
        ("bmp", "invalid signature"),
    ],
)
def test_runoff_cli_checks_png_structure_and_keeps_valid_pair(runoff_pair, role, defect, reason):
    on, off, camera = runoff_pair
    cmd = [sys.executable, "-B", str(SCRIPT), str(on), str(off)]
    control = subprocess.run(cmd, capture_output=True, text=True, check=True)
    assert control.stderr == ""

    broken = "photo_P11-063"
    for folder in (on, off):
        source = folder / f"{camera}.png"
        target = folder / f"{broken}.png"
        data = bytearray(source.read_bytes())
        if folder.name == role:
            if defect == "bmp":
                with Image.open(source) as image:
                    image.save(target, format="BMP")
                continue
            if defect == "missing-iend":
                del data[-12:]
            elif defect == "iend-crc":
                data[-1] ^= 1
            else:
                offset = 8
                while True:
                    length, chunk = struct.unpack_from(">I4s", data, offset)
                    offset += length + 12
                    if chunk == b"IDAT":
                        data[offset - 1] ^= 1
                        break
        target.write_bytes(data)

    result = subprocess.run(cmd, capture_output=True, text=True)
    assert result.returncode == 1
    assert result.stdout == control.stdout
    diagnostic, = result.stderr.splitlines()
    bad_path = on.parent / role / f"{broken}.png"
    assert diagnostic.startswith(f"{broken}: cannot read {role} PNG {bad_path}: ")
    assert reason in diagnostic


def test_runoff_cli_checks_dimensions_and_keeps_valid_metrics(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    Image.new("L", (16, 1), 80).save(on / "a_mismatch.png")
    Image.new("L", (16, 4), 100).save(off / "a_mismatch.png")
    # Same pixel count, different width and height.
    Image.new("L", (4, 8), 80).save(on / "b_transposed.png")
    Image.new("L", (8, 4), 100).save(off / "b_transposed.png")

    # The first column is below the threshold, the second is exactly at it.
    frame = Image.new("L", (3, 2))
    frame.putdata([98, 97, 96, 100, 103, 90])
    frame.save(on / "c_valid.png")
    Image.new("L", frame.size, 100).save(off / "c_valid.png")

    # Darkening rows [2, 3, 4] and [0, -3, 10]: horizontal 1+1+3+13, vertical 2+6+6.
    expected = {
        "px_ge3": 3, "p99_dark": 9.9, "vert_ratio": 1.29, "top_share": 0.41,
        **visible_direction(14, 9, 1.56),
    }
    valid = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "c_valid"],
        capture_output=True, text=True, check=True,
    )
    camera, metrics = valid.stdout.strip().split(" ", 1)
    assert camera == "c_valid"
    assert json.loads(metrics) == expected
    assert valid.stderr == ""

    mixed = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True,
    )
    assert mixed.returncode != 0
    assert mixed.stdout == valid.stdout
    first, second = mixed.stderr.splitlines()
    assert all(value in first for value in ("a_mismatch", "16x1", "16x4"))
    assert all(value in second for value in ("b_transposed", "4x8", "8x4"))


@pytest.mark.parametrize("side", ["on", "off"])
def test_runoff_cli_rejects_non_opaque_frames_and_keeps_valid_pairs(runoff_pair, side):
    on, off, camera = runoff_pair
    cases = ("a-zero", "b-partial", "c-palette", "d-color-key")
    for folder in (on, off):
        source = folder / f"{camera}.png"
        with Image.open(source) as frame:
            if folder.name != side:
                for case in cases:
                    (folder / f"{case}.png").write_bytes(source.read_bytes())
                continue
            rgba = frame.convert("RGBA")
            rgba.putalpha(0)
            rgba.save(folder / "a-zero.png")
            rgba.putalpha(255)
            rgba.putpixel((0, 0), (*frame.getpixel((0, 0)), 254))
            rgba.save(folder / "b-partial.png")
            palette = frame.quantize()
            palette.save(folder / "c-palette.png", transparency=palette.getpixel((0, 0)))
            frame.save(folder / "d-color-key.png", transparency=frame.getpixel((0, 0)))

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True,
    )
    assert result.returncode == 1
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == camera
    assert json.loads(payload) == {
        "px_ge3": 264, "p99_dark": 25.0, "vert_ratio": 9.78, "top_share": 0.5,
        **visible_direction(4400, 450, 9.78),
    }
    assert result.stderr.splitlines() == [
        f"{case}: non-opaque {side} PNG {on.parent / side / (case + '.png')}: "
        "expected a fully opaque frame"
        for case in cases
    ]


@pytest.mark.parametrize("mode", ["RGBA", "P"])
def test_runoff_cli_accepts_opaque_rgba_and_unused_palette_transparency(runoff_pair, mode):
    on, off, camera = runoff_pair
    for folder in (on, off):
        path = folder / f"{camera}.png"
        with Image.open(path) as frame:
            converted = frame.convert("RGBA") if mode == "RGBA" else frame.quantize()
        options = {"transparency": 255} if mode == "P" else {}
        converted.save(path, **options)

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), camera],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == camera
    assert json.loads(payload) == {
        "px_ge3": 264, "p99_dark": 25.0, "vert_ratio": 9.78, "top_share": 0.5,
        **visible_direction(4400, 450, 9.78),
    }


def save_png16(path, samples, *, color_key=None):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    height, width, channels = samples.shape
    header = struct.pack(">IIBBBBB", width, height, 16, 6 if channels == 4 else 2, 0, 0, 0)
    transparency = chunk(b"tRNS", struct.pack(">3H", *color_key)) if color_key else b""
    pixels = b"".join(b"\x00" + row.tobytes() for row in samples.astype(">u2"))
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + transparency
        + chunk(b"IDAT", zlib.compress(pixels)) + chunk(b"IEND", b"")
    )


@pytest.mark.parametrize(("on_bits", "off_bits"), [(16, 16), (16, 8), (8, 16)])
@pytest.mark.parametrize("delta", [0, 770, 771, 772, (774, 770, 772)])
def test_runoff_cli_measures_native_samples(runoff_pair, on_bits, off_bits, delta):
    on, off, independent = runoff_pair
    rgb_on = np.full((96, 96, 3), 117 * 257, dtype=np.uint16)
    rgb_off = rgb_on.copy()
    if on_bits == 8:
        rgb_off[12:84, 39:57] += np.asarray(delta, dtype=np.uint16)
    else:
        rgb_on[:] = rgb_off[:] = 120 * 257
        rgb_on[12:84, 39:57] -= np.asarray(delta, dtype=np.uint16)

    for folder, bits, rgb in ((on, on_bits, rgb_on), (off, off_bits, rgb_off)):
        path = folder / "panel.png"
        if bits == 16:
            save_png16(path, rgb)
        else:
            Image.fromarray((rgb // 257).astype(np.uint8)).save(path)

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "panel", independent],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    panel, second = result.stdout.splitlines()
    name, payload = panel.split(" ", 1)
    assert name == "panel"
    # The unequal-channel case has a Rec.709 numerator of 7_709_948.
    accepted = delta in (771, 772)
    assert json.loads(payload) == {
        "px_ge3": 1296 if accepted else 0,
        "p99_dark": 3.0 if accepted else 0.0,
        "vert_ratio": 4.0 if delta else 0.0,
        "top_share": 0.5 if accepted else 0.0,
        **(visible_direction(144 * delta / 257, 36 * delta / 257, 4.0)
           if accepted else visible_direction(0, 0, None)),
    }
    assert second.split(" ", 1)[0] == independent
    assert json.loads(second.split(" ", 1)[1]) == {
        "px_ge3": 264, "p99_dark": 25.0, "vert_ratio": 9.78, "top_share": 0.5,
        **visible_direction(4400, 450, 9.78),
    }


@pytest.mark.parametrize("low_byte_difference", [0, 1])
@pytest.mark.parametrize("cross_role", [False, True], ids=["same-role", "cross-role"])
def test_runoff_cli_checks_duplicates_on_common_sample_scale(runoff_pair, low_byte_difference, cross_role):
    on, off, independent = runoff_pair
    Image.new("RGB", (4, 8), (117, 118, 119)).save(on / "rgb8.png")
    expanded = np.broadcast_to(np.array([117, 118, 119], dtype=np.uint16) * 257, (8, 4, 3)).copy()
    expanded[0, 0, 0] += low_byte_difference
    native_folder, counterpart_folder = (off, on) if cross_role else (on, off)
    save_png16(native_folder / "rgb16.png", expanded)
    Image.new("L", (4, 8), 130).save(off / "rgb8.png")
    Image.new("L", (4, 8), 140).save(counterpart_folder / "rgb16.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "rgb8", "rgb16", independent],
        capture_output=True, text=True,
    )
    cameras = [line.split(" ", 1)[0] for line in result.stdout.splitlines()]
    if low_byte_difference:
        assert result.returncode == 0
        assert result.stderr == ""
        assert cameras == ["rgb8", "rgb16", independent]
    else:
        assert result.returncode == 1
        prefix = "duplicate RGB frames across roles:" if cross_role else "duplicate on RGB frames:"
        assert result.stderr.startswith(prefix)
        assert cameras == [independent]


def test_runoff_cli_measures_native_grayscale_samples(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    baseline = np.full((2, 2), 50001, dtype=np.uint16)
    Image.fromarray(baseline).save(off / "gray.png")
    baseline[0] -= np.array([770, 771], dtype=np.uint16)
    Image.fromarray(baseline).save(on / "gray.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    metrics = json.loads(result.stdout.split(" ", 1)[1])
    assert metrics["px_ge3"] == 1
    assert metrics["visible_horizontal_energy"] == metrics["visible_vertical_energy"] == 3.0
    assert metrics["visible_vert_ratio"] == 1.0


@pytest.mark.parametrize("side", ["on", "off"])
@pytest.mark.parametrize("alpha", [65535, 65534, 65279, 0])
def test_runoff_cli_checks_native_alpha_in_each_role(runoff_pair, side, alpha):
    on, off, independent = runoff_pair
    Image.new("RGB", (32, 24), (100, 100, 100)).save(off / "panel.png")
    frame = Image.new("RGB", (32, 24), (100, 100, 100))
    ImageDraw.Draw(frame).rectangle((10, 5, 15, 16), fill=(80, 80, 80))
    frame.save(on / "panel.png")
    command = [sys.executable, "-B", str(SCRIPT), str(on), str(off), "panel", independent]
    control = subprocess.run(command, capture_output=True, text=True, check=True)
    panel_line, independent_line = control.stdout.splitlines()
    assert json.loads(panel_line.split(" ", 1)[1])["px_ge3"] == 72

    path = on.parent / side / "panel.png"
    with Image.open(path) as image:
        samples = np.asarray(image.convert("RGBA"), dtype=np.uint16) * 257
    samples[5:17, 10:16, 3] = alpha
    save_png16(path, samples)

    result = subprocess.run(command, capture_output=True, text=True)
    if alpha == 65535:
        assert result.returncode == 0
        assert result.stderr == ""
        assert result.stdout == control.stdout
    else:
        assert result.returncode == 1
        assert result.stdout.splitlines() == [independent_line]
        assert result.stderr.splitlines() == [
            f"panel: non-opaque {side} PNG {path}: expected a fully opaque frame"
        ]


@pytest.mark.parametrize(("key", "status"), [(20561, 0), (20560, 1)])
def test_runoff_cli_checks_native_rgb_color_key(tmp_path, key, status):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    samples = np.full((24, 32, 3), 100 * 257, dtype=np.uint16)
    samples[5:17, 10:16] = 80 * 257
    path = on / "panel.png"
    save_png16(path, samples, color_key=(key, key, key))
    Image.new("RGB", (32, 24), (100, 100, 100)).save(off / "panel.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "panel"],
        capture_output=True, text=True,
    )
    assert result.returncode == status
    if status == 0:
        camera, metrics = result.stdout.split(" ", 1)
        assert camera == "panel"
        assert json.loads(metrics)["px_ge3"] == 72
        assert result.stderr == ""
    else:
        assert result.stdout == ""
        assert result.stderr.splitlines() == [
            f"panel: non-opaque on PNG {path}: expected a fully opaque frame"
        ]


@pytest.mark.parametrize("copied_sides", [("on",), ("off",), ("on", "off")])
@pytest.mark.parametrize("rgba", [False, True], ids=["copy", "rgba"])
@pytest.mark.parametrize("explicit", [False, True], ids=["auto", "explicit"])
def test_runoff_cli_rejects_all_cameras_sharing_a_frame(runoff_pair, copied_sides, rgba, explicit):
    on, off, camera = runoff_pair
    duplicate = "photo_P11-063"
    independent = "independent"
    for folder in (on, off):
        source = folder / f"{camera}.png"
        target = folder / f"{duplicate}.png"
        if folder.name not in copied_sides:
            Image.new("RGB", (100, 60), (135, 120, 115)).save(target)
        elif rgba:
            with Image.open(source) as frame:
                frame.convert("RGBA").save(target)
            assert target.read_bytes() != source.read_bytes()
        else:
            target.write_bytes(source.read_bytes())
        # An unchanged on/off pair is legitimate for one camera.
        Image.new("RGB", (100, 60), (50, 60, 70)).save(folder / f"{independent}.png")

    cmd = [sys.executable, "-B", str(SCRIPT), str(on), str(off)]
    selection = [camera, independent, duplicate] if explicit else []
    result = subprocess.run(cmd + selection, capture_output=True, text=True)
    assert result.returncode == 1
    name, payload = result.stdout.strip().split(" ", 1)
    assert name == independent
    assert json.loads(payload) == {
        "px_ge3": 0, "p99_dark": 0.0, "vert_ratio": 0.0, "top_share": 0.0,
        **visible_direction(0, 0, None),
    }
    diagnostics = result.stderr.splitlines()
    assert len(diagnostics) == len(copied_sides)
    for side, diagnostic in zip(copied_sides, diagnostics):
        assert diagnostic.startswith(f"duplicate {side} RGB frames:")
        for cam in (camera, duplicate):
            assert f"{cam} ({on.parent / side / (cam + '.png')})" in diagnostic


@pytest.mark.parametrize("target_role", ["on", "off"])
@pytest.mark.parametrize("mode", ["RGB", "RGBA"])
@pytest.mark.parametrize("explicit", [False, True], ids=["auto", "explicit"])
def test_runoff_cli_rejects_cross_role_copies(runoff_pair, target_role, mode, explicit):
    on, off, camera = runoff_pair
    copied_camera = "photo_P11-063"
    independent = "independent"
    source_folder, target_folder = (off, on) if target_role == "on" else (on, off)
    source = source_folder / f"{camera}.png"
    target = target_folder / f"{copied_camera}.png"
    with Image.open(source) as frame:
        frame.convert(mode).save(target)
    Image.new("RGB", (100, 60), (135, 120, 115)).save(source_folder / target.name)
    for folder in (on, off):
        Image.new("RGB", (100, 60), (50, 60, 70)).save(folder / f"{independent}.png")

    selection = [camera, independent, copied_camera] if explicit else []
    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), *selection],
        capture_output=True, text=True,
    )
    assert result.returncode == 1
    [line] = result.stderr.splitlines()
    assert f"{source_folder.name} {camera} ({source})" in line
    assert f"{target_role} {copied_camera} ({target})" in line
    [row] = result.stdout.splitlines()
    name, payload = row.split(" ", 1)
    assert name == independent
    assert json.loads(payload) == {
        "px_ge3": 0, "p99_dark": 0.0, "vert_ratio": 0.0, "top_share": 0.0,
        **visible_direction(0, 0, None),
    }


def test_runoff_cli_scopes_duplicates_by_native_dimensions(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    for camera, size, gray_on, gray_off in [
        ("a", (4, 8), 60, 120),
        ("b", (4, 8), 121, 180),
        ("c", (8, 4), 120, 60),
    ]:
        Image.new("L", size, gray_on).save(on / f"{camera}.png")
        Image.new("L", size, gray_off).save(off / f"{camera}.png")

    result = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "b", "c", "a", "a"],
        capture_output=True, text=True, check=True,
    )
    assert result.stderr == ""
    assert [line.split(" ", 1)[0] for line in result.stdout.splitlines()] == ["b", "c", "a", "a"]
