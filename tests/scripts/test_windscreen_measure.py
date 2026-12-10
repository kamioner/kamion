from hashlib import sha256
import struct
import sys
import zlib

import numpy as np
from PIL import Image, PngImagePlugin
import pytest

from tools.rendering import windscreen_measure


def write_frame(root, case, camera, size, gray=96):
    path = root / case / f"{camera}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.new("RGB", size, (gray, gray, gray)).save(path)
    return path


def reencode_grayscale_16bit(source, target):
    with Image.open(source) as image:
        native = np.asarray(image.convert("L"), dtype=np.uint16) * 257
    Image.fromarray(native).save(target)


def test_native_grayscale_16bit_rounds_to_nearest_8bit_level(tmp_path):
    path = tmp_path / "gray16.png"
    native = np.array([[0, 1, 128, 129, 255, 256, 32767, 32768, 65535]], dtype=np.uint16)
    Image.fromarray(native).save(path)

    expected_gray = np.array([[0, 0, 0, 1, 1, 1, 127, 128, 255]], dtype=np.uint8)
    expected = Image.fromarray(expected_gray).convert("RGB")
    _, fingerprint = windscreen_measure.png_info(path, fingerprint_pixels=True, require_opaque=True)
    assert fingerprint == sha256(expected.tobytes()).digest()
    np.testing.assert_array_equal(windscreen_measure.load(path), np.asarray(expected, dtype=np.float32) / 255)


@pytest.mark.parametrize("side", ["before", "after", "both"])
def test_acceptance_grayscale_16bit_matches_8bit(tmp_path, monkeypatch, side):
    before, after, control, result = (tmp_path / name for name in ("before", "after", "control", "result"))
    lighting = ("clear", "overcast")
    cameras = ("cab-driver", "cab-dash")
    for side_index, root in enumerate((before, after)):
        for light_index, light in enumerate(lighting):
            for camera_index, camera in enumerate(cameras):
                path = write_frame(root, f"High-{light}", camera, (192, 108))
                y, x = np.indices((108, 192))
                gray = ((x + y) % 40 + 60 + 12 * light_index + 4 * camera_index + side_index)
                Image.fromarray(gray.astype(np.uint8)).save(path)
    args = ["windscreen_measure", str(before), str(after), str(control), "--tier", "High",
            "--lighting", *lighting, "--cameras", *cameras]
    monkeypatch.setattr(sys, "argv", args)
    windscreen_measure.main()

    for root in (before, after):
        if side in (root.name, "both"):
            for light in lighting:
                path = root / f"High-{light}" / "cab-driver.png"
                reencode_grayscale_16bit(path, path)
    monkeypatch.setattr(sys, "argv", [*args[:3], str(result), *args[4:]])
    windscreen_measure.main()

    expected = {path.name: path.read_bytes() for path in control.iterdir()}
    assert len(expected) == 9
    assert {path.name: path.read_bytes() for path in result.iterdir()} == expected


@pytest.mark.parametrize(
    "size, preview_size, crop_size",
    [
        ((2340, 1080), (960, 443), (1006, 260)),
        ((1170, 540), (960, 443), (506, 130)),
        ((960, 540), (960, 540), (416, 130)),
        ((480, 270), (960, 540), (212, 65)),
    ],
)
def test_native_crops_and_measurement(tmp_path, monkeypatch, size, preview_size, crop_size):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for camera in ("cab-driver", "cab-dash"):
        write_frame(before, "High-clear", camera, size)
        write_frame(after, "High-clear", camera, size, gray=128)
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out)])

    windscreen_measure.main()

    report = (out / "measure.txt").read_text(encoding="utf-8")
    assert report.count("road mean 37.6->50.2") == 2
    assert report.count("hp-sigma 0.00->0.00 (ratio undefined, zero baseline)") == 4
    for camera in ("cab-driver", "cab-dash"):
        with Image.open(out / f"diff_High-clear_{camera}.jpg") as diff:
            assert diff.size == preview_size
        with Image.open(out / f"pair_High-clear_{camera}.jpg") as pair:
            assert pair.size == crop_size
            width, height = pair.size
            assert pair.getpixel((width // 4, height // 2)) == (96, 96, 96)
            assert pair.getpixel((3 * width // 4, height // 2)) == (128, 128, 128)


def test_box_matches_direct_edge_replicated_average_for_low_contrast():
    y, x = np.indices((19, 30))
    checker = (120 + (x + y) % 2).astype(np.float32) / 255
    padded = np.pad(checker.astype(np.float64), 3, mode="edge")
    windows = np.lib.stride_tricks.sliding_window_view(padded, (7, 7))

    np.testing.assert_allclose(windscreen_measure.box(checker, 3),
                               windows.mean(axis=(-2, -1)), atol=1e-12, rtol=0)


@pytest.mark.parametrize(
    "problem, expected",
    [
        ("mismatch", "size mismatch (before 160x90, after 320x180)"),
        ("aspect", "unsupported aspect ratio (160x100)"),
        ("tiny", "image too small (16x9)"),
        ("missing", "missing paired PNG"),
        ("corrupt", "incomplete PNG IDAT chunk payload"),
    ],
)
def test_invalid_later_pair_leaves_no_partial_output(tmp_path, monkeypatch, capsys, problem, expected):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        write_frame(root, "High-clear", "cab-driver", (160, 90))
    size = {"aspect": (160, 100), "tiny": (16, 9)}.get(problem, (160, 90))
    write_frame(before, "High-overcast", "cab-dash", size)
    if problem != "missing":
        path = write_frame(after, "High-overcast", "cab-dash", (320, 180) if problem == "mismatch" else size)
        if problem == "corrupt":
            path.write_bytes(path.read_bytes()[:50])
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out)])

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    assert "High-overcast" in stderr and "cab-dash" in stderr
    assert expected in stderr
    assert not out.exists()


@pytest.mark.parametrize(
    "omitted",
    [
        (),
        (("after", "overcast", "cab-dash"),),
        (("before", "overcast", "cab-dash"), ("after", "overcast", "cab-dash")),
        tuple((side, "overcast", cam) for side in ("before", "after") for cam in ("cab-driver", "cab-dash")),
    ],
    ids=("complete", "missing-one-side", "missing-both-sides", "missing-weather"),
)
def test_acceptance_requires_full_matrix(tmp_path, monkeypatch, capsys, omitted):
    cameras = ("cab-driver", "cab-dash")
    lighting = ("clear", "overcast")
    out = tmp_path / "out"
    expected_outputs = {"measure.txt"}
    for light in lighting:
        for cam in cameras:
            expected_outputs.update(f"{kind}_High-{light}_{cam}.jpg" for kind in ("pair", "diff"))
            for side in ("before", "after"):
                if (side, light, cam) not in omitted:
                    gray = (96 if light == "clear" else 128) + cameras.index(cam)
                    write_frame(tmp_path / side, f"High-{light}", cam, (192, 108), gray=gray)
    monkeypatch.setattr(
        sys, "argv",
        ["windscreen_measure", str(tmp_path / "before"), str(tmp_path / "after"), str(out),
         "--tier", "High", "--lighting", *lighting, "--cameras", *cameras],
    )

    if not omitted:
        windscreen_measure.main()
        assert {file.name for file in out.iterdir()} == expected_outputs
        rows = (out / "measure.txt").read_text(encoding="utf-8").splitlines()[1:]
        assert [row.split()[:2] for row in rows] == [
            [f"High-{light}", cam] for light in lighting for cam in cameras
        ]
        assert all("pane added p50 0.00 p95 0.00 p99 0.00 max 0.00" in row for row in rows)
        return

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()
    assert error.value.code == 2
    stderr = capsys.readouterr().err
    for side, light, cam in omitted:
        path = tmp_path / side / f"High-{light}" / f"{cam}.png"
        assert f"High-{light}/{cam}: missing paired PNG ({side}): {path}" in stderr
    assert stderr.count("missing paired PNG") == len(omitted)
    assert not out.exists()


def test_acceptance_output_directory_rejects_reuse(tmp_path, monkeypatch, capsys):
    before, after, out, empty, foreign = (
        tmp_path / name for name in ("before", "after", "out", "empty", "foreign")
    )
    cameras = ("cab-driver", "cab-dash")
    lighting = ("clear", "overcast")
    for light_index, light in enumerate(lighting):
        for camera_index, camera in enumerate(cameras):
            for root in (before, after):
                write_frame(root, f"High-{light}", camera, (192, 108),
                            gray=96 + 2 * light_index + camera_index)

    def run(destination, lights, selected_cameras):
        monkeypatch.setattr(sys, "argv", [
            "windscreen_measure", str(before), str(after), str(destination),
            "--tier", "High", "--lighting", *lights, "--cameras", *selected_cameras,
        ])
        windscreen_measure.main()

    run(out, lighting, cameras)
    original = {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()}
    assert len(original) == 9
    assert len(capsys.readouterr().out.splitlines()[1:]) == 4

    empty.mkdir()
    run(empty, lighting, cameras[:1])
    assert len(list(empty.iterdir())) == 5
    assert len(capsys.readouterr().out.splitlines()[1:]) == 2

    for lights, selected_cameras in ((lighting, cameras[:1]), (lighting[:1], cameras), (lighting, cameras)):
        with pytest.raises(SystemExit) as error:
            run(out, lights, selected_cameras)
        assert error.value.code == 2
        captured = capsys.readouterr()
        assert not captured.out
        assert "empty" in captured.err and str(out) in captured.err
        assert {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()} == original

    foreign.mkdir()
    note = foreign / "note.txt"
    note.write_bytes(b"foreign file")
    with pytest.raises(SystemExit) as error:
        run(foreign, lighting, cameras)
    assert error.value.code == 2
    assert str(foreign) in capsys.readouterr().err
    assert set(foreign.iterdir()) == {note}
    assert note.read_bytes() == b"foreign file"


def test_ad_hoc_output_directory_can_be_reused(tmp_path, monkeypatch):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        write_frame(root, "High-clear", "cab-driver", (192, 108))
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out)])
    windscreen_measure.main()

    report = out / "measure.txt"
    original = report.read_bytes()
    write_frame(after, "High-clear", "cab-driver", (192, 108), gray=128)
    windscreen_measure.main()

    assert len(list(out.iterdir())) == 3
    assert report.read_bytes() != original


@pytest.mark.parametrize("lighting, resized_weather, resized_camera", [
    (("clear", "overcast"), "overcast", None),
    (("clear",), "clear", "cab-dash"),
])
def test_acceptance_rejects_mixed_frame_sizes(
    tmp_path, monkeypatch, capsys, lighting, resized_weather, resized_camera
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    cameras = ("cab-driver", "cab-dash")
    for root in (before, after):
        for light_index, light in enumerate(lighting):
            for camera_index, cam in enumerate(cameras):
                resized = light == resized_weather and resized_camera in (None, cam)
                size = (96, 54) if resized else (192, 108)
                write_frame(root, f"High-{light}", cam, size, gray=96 + 32 * light_index + camera_index)
    monkeypatch.setattr(
        sys, "argv",
        ["windscreen_measure", str(before), str(after), str(out),
         "--tier", "High", "--lighting", *lighting, "--cameras", *cameras],
    )

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    resized_case = f"High-{resized_weather}"
    resized_cam = resized_camera or "cab-driver"
    assert f"High-clear/cab-driver (192x108): {before / 'High-clear/cab-driver.png'}" in stderr
    assert f"{resized_case}/{resized_cam} (96x54): {before / resized_case / f'{resized_cam}.png'}" in stderr
    assert not out.exists()


@pytest.mark.parametrize("side, encoding", [
    ("after", "copy"),
    ("after", "metadata"),
    ("before", "rgba"),
    ("before", "gray16"),
    ("after", "gray16"),
])
def test_acceptance_rejects_repeated_rgb_frames(tmp_path, monkeypatch, capsys, side, encoding):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    paths = {}
    for root in (before, after):
        paths[root.name, "clear"] = write_frame(root, "High-clear", "cab-driver", (192, 108))
        paths[root.name, "overcast"] = write_frame(root, "High-overcast", "cab-driver", (192, 108), gray=128)
    clear, overcast = (paths[side, light] for light in ("clear", "overcast"))
    if encoding == "copy":
        overcast.write_bytes(clear.read_bytes())
    elif encoding == "gray16":
        reencode_grayscale_16bit(clear, overcast)
    else:
        metadata = PngImagePlugin.PngInfo()
        metadata.add_text("probe", "same RGB frame")
        with Image.open(clear) as source:
            frame = source.convert("RGBA" if encoding == "rgba" else "RGB")
            frame.save(overcast, pnginfo=metadata)
        assert clear.read_bytes() != overcast.read_bytes()
    argv = ["windscreen_measure", str(before), str(after), str(out)]
    acceptance = ["--tier", "High", "--lighting", "clear", "overcast", "--cameras", "cab-driver"]
    monkeypatch.setattr(sys, "argv", [*argv, *acceptance])

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    assert f"duplicate RGB frame across lighting presets ({side}, cab-driver)" in stderr
    assert str(clear) in stderr and str(overcast) in stderr
    assert not out.exists()

    monkeypatch.setattr(sys, "argv", argv)
    windscreen_measure.main()
    previous_outputs = {path.name: path.read_bytes() for path in out.iterdir()}
    assert len(previous_outputs) == 5

    monkeypatch.setattr(sys, "argv", [*argv, *acceptance])
    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()
    assert error.value.code == 2
    assert {path.name: path.read_bytes() for path in out.iterdir()} == previous_outputs


def write_16bit_frame(path, size, samples, *, alpha=False, color_key=None):
    def chunk(name, data):
        return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))

    width, height = size
    header = struct.pack(">IIBBBBB", width, height, 16, 6 if alpha else 2, 0, 0, 0)
    trns = chunk(b"tRNS", struct.pack(">3H", *color_key)) if color_key else b""
    pixel = struct.pack(f">{len(samples)}H", *samples)
    pixels = zlib.compress((b"\x00" + pixel * width) * height)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + trns
                     + chunk(b"IDAT", pixels) + chunk(b"IEND", b""))


@pytest.mark.parametrize("alpha", [False, True], ids=["rgb16", "rgba16"])
def test_native_color_16bit_rounds_each_channel(tmp_path, alpha):
    path = tmp_path / "color.png"
    samples = (129, 32768, 65535)
    write_16bit_frame(path, (2, 1), (*samples, 65535) if alpha else samples, alpha=alpha)

    expected = np.array([[[1, 128, 255], [1, 128, 255]]], dtype=np.uint8)
    _, fingerprint = windscreen_measure.png_info(path, fingerprint_pixels=True, require_opaque=True)
    assert fingerprint == sha256(expected.tobytes()).digest()
    np.testing.assert_array_equal(windscreen_measure.load(path), expected.astype(np.float32) / 255)


@pytest.mark.parametrize("source_light,target_light", [("clear", "overcast"), ("overcast", "clear")])
@pytest.mark.parametrize("alpha", [False, True], ids=["rgb16", "rgba16"])
def test_acceptance_normalizes_color_and_grayscale_png16(
    tmp_path, monkeypatch, capsys, source_light, target_light, alpha
):
    before, after, out, fresh, equivalent = (
        tmp_path / name for name in ("before", "after", "out", "fresh", "equivalent")
    )
    size = (192, 108)
    lighting = ("clear", "overcast")
    cameras = ("cab-driver", "cab-dash")
    samples = {light: gray * 257 - 100 for light, gray in zip(lighting, (96, 128))}
    for light in lighting:
        for root in (before, after):
            driver = write_frame(root, f"High-{light}", "cab-driver", size)
            sample = samples[light] + (514 if root == before and light == source_light else 0)
            Image.fromarray(np.full(size[::-1], sample, dtype=np.uint16)).save(driver)
            write_frame(root, f"High-{light}", "cab-dash", size, gray=150 + lighting.index(light))

    args = ["windscreen_measure", str(before), str(after), str(out), "--tier", "High",
            "--lighting", *lighting, "--cameras", *cameras]
    monkeypatch.setattr(sys, "argv", args)
    windscreen_measure.main()
    baseline = {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()}
    assert len(baseline) == 9
    assert len((out / "measure.txt").read_text(encoding="utf-8").splitlines()) == 5

    target = after / f"High-{target_light}" / "cab-driver.png"
    opacity = (65535,) if alpha else ()
    write_16bit_frame(target, size, (samples[target_light],) * 3 + opacity, alpha=alpha)
    monkeypatch.setattr(sys, "argv", [*args[:3], str(equivalent), *args[4:]])
    windscreen_measure.main()
    assert {path.name: sha256(path.read_bytes()).digest() for path in equivalent.iterdir()} == baseline
    capsys.readouterr()

    source = after / f"High-{source_light}" / "cab-driver.png"
    write_16bit_frame(target, size, (samples[source_light],) * 3 + opacity, alpha=alpha)
    for destination in (fresh, out):
        monkeypatch.setattr(sys, "argv", [*args[:3], str(destination), *args[4:]])
        with pytest.raises(SystemExit) as error:
            windscreen_measure.main()
        assert error.value.code == 2
        captured = capsys.readouterr()
        assert not captured.out
        assert "duplicate RGB frame across lighting presets (after, cab-driver)" in captured.err
        assert str(source) in captured.err and str(target) in captured.err
        assert not fresh.exists()
        assert {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()} == baseline


@pytest.mark.parametrize("encoding, side, accepted", [
    ("hidden-black", "after", False),
    ("hidden-white", "after", False),
    ("partial-alpha", "before", False),
    ("used-trns", "after", False),
    ("unused-trns", "after", True),
    ("opaque-rgba", "after", True),
    ("alpha16-below-full", "after", False),
    ("alpha16-full", "after", True),
    ("used-trns16", "after", False),
    ("unused-trns16-same-high-byte", "after", True),
    ("used-gray16-key", "before", False),
    ("unused-gray16-key-same-normalized-value", "after", True),
])
def test_acceptance_png_opacity(tmp_path, monkeypatch, capsys, encoding, side, accepted):
    before, after, out, fresh = (tmp_path / name for name in ("before", "after", "out", "fresh"))
    size = (192, 108)
    lighting = ("clear", "overcast")
    cameras = ("cab-driver", "cab-dash")
    for root in (before, after):
        for light_index, light in enumerate(lighting):
            for camera_index, camera in enumerate(cameras):
                gray = 96 + 32 * light_index + camera_index
                write_frame(root, f"High-{light}", camera, size, gray=gray)
    args = ["windscreen_measure", str(before), str(after), str(out), "--tier", "High",
            "--lighting", *lighting, "--cameras", *cameras]
    monkeypatch.setattr(sys, "argv", args)
    windscreen_measure.main()
    capsys.readouterr()
    baseline = {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()}
    assert len(baseline) == 9
    assert len((out / "measure.txt").read_text(encoding="utf-8").splitlines()[1:]) == 4

    path = tmp_path / side / "High-overcast" / "cab-driver.png"
    color = (128, 128, 128)
    native_color = (0x8080,) * 3
    if "gray16-key" in encoding:
        sample = 128 * 257
        key = sample if encoding == "used-gray16-key" else sample + 1
        Image.fromarray(np.full(size[::-1], sample, dtype=np.uint16)).save(path, transparency=key)
    elif encoding.startswith("alpha16"):
        alpha = 65534 if encoding == "alpha16-below-full" else 65535
        write_16bit_frame(path, size, (*native_color, alpha), alpha=True)
    elif encoding.endswith("trns16") or encoding == "unused-trns16-same-high-byte":
        key = native_color if encoding == "used-trns16" else (0x8081,) * 3
        write_16bit_frame(path, size, native_color, color_key=key)
    elif encoding.endswith("-trns"):
        key = color if encoding == "used-trns" else (129, 128, 128)
        Image.new("RGB", size, color).save(path, transparency=key)
    else:
        frame = Image.new("RGBA", size, (*color, 255))
        altered_pixel = {"hidden-black": (0, 0, 0, 0), "hidden-white": (255, 255, 255, 0),
                         "partial-alpha": (*color, 254), "opaque-rgba": (*color, 255)}
        frame.putpixel((91, 61), altered_pixel[encoding])
        frame.save(path)

    destinations = (fresh,) if accepted else (fresh, out)
    for destination in destinations:
        monkeypatch.setattr(sys, "argv", [*args[:3], str(destination), *args[4:]])
        if accepted:
            windscreen_measure.main()
            assert {p.name: sha256(p.read_bytes()).digest() for p in destination.iterdir()} == baseline
        else:
            with pytest.raises(SystemExit) as error:
                windscreen_measure.main()
            assert error.value.code == 2
            assert (f"High-overcast/cab-driver: PNG must be fully opaque ({side}): {path}"
                    in capsys.readouterr().err)
            assert not fresh.exists()
            assert {p.name: sha256(p.read_bytes()).digest() for p in out.iterdir()} == baseline


@pytest.mark.parametrize("side", ["before", "after"])
@pytest.mark.parametrize("acceptance", [False, True], ids=["single-pair", "matrix"])
@pytest.mark.parametrize("problem, diagnostic", [
    ("idat-crc", "PNG IDAT chunk CRC mismatch"),
    ("missing-iend", "missing PNG IEND chunk"),
])
def test_invalid_png_preserves_outputs(tmp_path, monkeypatch, capsys, side, acceptance, problem, diagnostic):
    before, after, out, fresh = (tmp_path / name for name in ("before", "after", "out", "fresh"))
    lighting = ("clear", "overcast") if acceptance else ("overcast",)
    cameras = ("cab-driver", "cab-dash") if acceptance else ("cab-driver",)
    for root in (before, after):
        for light_index, light in enumerate(lighting):
            for camera_index, camera in enumerate(cameras):
                gray = 96 + 32 * light_index + camera_index
                write_frame(root, f"High-{light}", camera, (192, 108), gray=gray)
    args = ["windscreen_measure", str(before), str(after), str(out)]
    if acceptance:
        args += ["--tier", "High", "--lighting", *lighting, "--cameras", *cameras]
    monkeypatch.setattr(sys, "argv", args)
    windscreen_measure.main()
    capsys.readouterr()
    baseline = {path.name: sha256(path.read_bytes()).digest() for path in out.iterdir()}
    assert len(baseline) == (9 if acceptance else 3)

    path = tmp_path / side / "High-overcast" / "cab-driver.png"
    data = bytearray(path.read_bytes())
    if problem == "idat-crc":
        # write_frame emits IHDR (25 bytes including framing), then IDAT.
        length, kind = struct.unpack_from(">I4s", data, 33)
        assert kind == b"IDAT"
        data[41 + length] ^= 1
    else:
        del data[-12:]
    path.write_bytes(data)

    for destination in (fresh, out):
        monkeypatch.setattr(sys, "argv", [*args[:3], str(destination), *args[4:]])
        with pytest.raises(SystemExit) as error:
            windscreen_measure.main()
        assert error.value.code == 2
        captured = capsys.readouterr()
        assert not captured.out
        assert f"High-overcast/cab-driver: {diagnostic} ({side}): {path}" in captured.err
        assert not fresh.exists()
        assert {p.name: sha256(p.read_bytes()).digest() for p in out.iterdir()} == baseline


@pytest.mark.parametrize("problem, diagnostic", [
    ("incomplete-iend", "incomplete PNG IEND chunk CRC"),
    ("iend-crc", "PNG IEND chunk CRC mismatch"),
    ("nonempty-iend", "PNG IEND must be empty"),
    ("after-iend", "unexpected data after PNG IEND chunk"),
    ("undecodable", "cannot read PNG"),
])
def test_png_structure_and_decoding(tmp_path, problem, diagnostic):
    path = write_frame(tmp_path, "High-clear", "cab-driver", (192, 108))
    data = bytearray(path.read_bytes())
    if problem == "incomplete-iend":
        del data[-1:]
    elif problem == "iend-crc":
        data[-1] ^= 1
    elif problem == "nonempty-iend":
        data[-12:] = struct.pack(">I", 1) + b"IEND\0" + struct.pack(">I", zlib.crc32(b"IEND\0"))
    elif problem == "after-iend":
        data += b"extra"
    else:
        length, kind = struct.unpack_from(">I4s", data, 33)
        assert kind == b"IDAT"
        data[41:41 + length] = bytes(length)
        struct.pack_into(">I", data, 41 + length, zlib.crc32(data[37:41 + length]))
    path.write_bytes(data)
    with pytest.raises(ValueError, match=diagnostic):
        windscreen_measure.png_info(path, fingerprint_pixels=False, require_opaque=True)


@pytest.mark.parametrize("side, source_light, target_light, single_weather, reencode", [
    ("after", "overcast", "overcast", False, False),
    ("after", "overcast", "overcast", False, True),
    ("before", "overcast", "overcast", False, False),
    ("after", "clear", "clear", True, False),
    ("after", "clear", "overcast", False, False),
])
def test_acceptance_rejects_repeated_rgb_across_cameras(
    tmp_path, monkeypatch, capsys, side, source_light, target_light, single_weather, reencode
):
    lighting = ("clear",) if single_weather else ("clear", "overcast")
    cameras = ("cab-driver", "cab-dash")
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        for light_index, light in enumerate(lighting):
            for camera_index, camera in enumerate(cameras):
                gray = 96 + 32 * light_index + camera_index
                write_frame(root, f"High-{light}", camera, (192, 108), gray=gray)
    source = tmp_path / side / f"High-{source_light}" / "cab-driver.png"
    target = tmp_path / side / f"High-{target_light}" / "cab-dash.png"
    if reencode:
        metadata = PngImagePlugin.PngInfo()
        metadata.add_text("probe", "same RGB frame, different PNG")
        with Image.open(source) as image:
            image.save(target, pnginfo=metadata, compress_level=0)
        assert source.read_bytes() != target.read_bytes()
    else:
        target.write_bytes(source.read_bytes())
    monkeypatch.setattr(
        sys, "argv",
        ["windscreen_measure", str(before), str(after), str(out),
         "--tier", "High", "--lighting", *lighting, "--cameras", *cameras],
    )

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    assert f"duplicate RGB frame across cameras ({side})" in stderr
    assert f"High-{source_light}/cab-driver: {source}" in stderr
    assert f"High-{target_light}/cab-dash: {target}" in stderr
    assert not out.exists()


@pytest.mark.parametrize("source_side, source_case, target_camera, reencode, diagnostic", [
    ("before", "High-clear", "cab-driver", False, "lighting presets"),
    ("after", "High-overcast", "cab-dash", True, "cameras"),
])
def test_acceptance_rejects_repeated_rgb_across_ab(
    tmp_path, monkeypatch, capsys, source_side, source_case, target_camera, reencode, diagnostic
):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    lighting = ("clear", "overcast")
    cameras = ("cab-driver", "cab-dash")
    for side_index, root in enumerate((before, after)):
        for light_index, light in enumerate(lighting):
            for camera_index, camera in enumerate(cameras):
                gray = 96 + 64 * side_index + 16 * light_index + camera_index
                write_frame(root, f"High-{light}", camera, (192, 108), gray=gray)
    source_root, target_root = (before, after) if source_side == "before" else (after, before)
    source = source_root / source_case / "cab-driver.png"
    target = target_root / "High-overcast" / f"{target_camera}.png"
    if reencode:
        with Image.open(source) as image:
            image.convert("RGBA").save(target)
        assert source.read_bytes() != target.read_bytes()
    else:
        target.write_bytes(source.read_bytes())
    monkeypatch.setattr(
        sys, "argv",
        ["windscreen_measure", str(before), str(after), str(out),
         "--tier", "High", "--lighting", *lighting, "--cameras", *cameras],
    )

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    stderr = capsys.readouterr().err
    assert f"duplicate RGB frame across {diagnostic}" in stderr
    assert str(source) in stderr and str(target) in stderr
    assert not out.exists()


@pytest.mark.parametrize("acceptance", [[], ["--tier", "High", "--lighting", "clear", "--cameras", "cab-dash"]])
def test_single_pair(tmp_path, monkeypatch, acceptance):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        write_frame(root, "High-clear", "cab-dash", (192, 108))
    if acceptance:
        write_frame(before, "High-clear", "cab-driver", (192, 108))
        write_frame(before, "High-overcast", "cab-dash", (192, 108))
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out), *acceptance])

    windscreen_measure.main()

    assert {file.name for file in out.iterdir()} == {
        "measure.txt", "pair_High-clear_cab-dash.jpg", "diff_High-clear_cab-dash.jpg"
    }
    assert "pane added p50 0.00 p95 0.00 p99 0.00 max 0.00" in (
        out / "measure.txt"
    ).read_text(encoding="utf-8")


def test_partial_acceptance_options_are_rejected(tmp_path, monkeypatch, capsys):
    before, after, out = (tmp_path / name for name in ("before", "after", "out"))
    for root in (before, after):
        write_frame(root, "High-clear", "cab-dash", (192, 108))
    monkeypatch.setattr(sys, "argv", ["windscreen_measure", str(before), str(after), str(out), "--tier", "High"])

    with pytest.raises(SystemExit) as error:
        windscreen_measure.main()

    assert error.value.code == 2
    assert "acceptance requires --tier, --lighting and --cameras together" in capsys.readouterr().err
    assert not out.exists()
