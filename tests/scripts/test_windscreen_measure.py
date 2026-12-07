import sys

import numpy as np
from PIL import Image, PngImagePlugin
import pytest

from tools.rendering import windscreen_measure


def write_frame(root, case, camera, size, gray=96):
    path = root / case / f"{camera}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.new("RGB", size, (gray, gray, gray)).save(path)
    return path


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
        ("corrupt", "cannot read PNG"),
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
    else:
        metadata = PngImagePlugin.PngInfo()
        metadata.add_text("probe", "same RGB frame")
        with Image.open(clear) as source:
            frame = source.convert("RGBA" if encoding == "rgba" else "RGB")
            if encoding == "rgba":
                frame.putalpha(32)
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
