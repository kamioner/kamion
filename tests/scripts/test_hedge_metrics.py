import json
import runpy
import shutil
import sys
from pathlib import Path

import numpy as np
import pytest
from PIL import Image, ImageDraw
from PIL.PngImagePlugin import PngInfo


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "hedge-metrics.py"


def write_pair(directory, camera, mask_size, hedge_area=None, *, frame_size=(128, 64), color=(90, 60, 50)):
    Image.new("RGB", frame_size, color).save(directory / f"{camera}.png")
    mask = Image.new("RGB", mask_size)
    if hedge_area is not None:
        ImageDraw.Draw(mask).rectangle(hedge_area, fill=(255, 0, 255))
    mask.save(directory / f"{camera}_mask.png")


def run_cli(directory, monkeypatch, *args, exit_code=0):
    output = directory / "metrics.json"
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(directory), "--json", str(output), *args])
    if exit_code:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(SCRIPT), run_name="__main__")
        assert exc.value.code == exit_code
    else:
        runpy.run_path(str(SCRIPT), run_name="__main__")
    return json.loads(output.read_text(encoding="utf-8"))


@pytest.mark.parametrize("strict", [False, True])
def test_dimension_mismatch_keeps_later_camera_measurements(tmp_path, monkeypatch, capsys, strict):
    write_pair(tmp_path, "bad", (128, 32), (0, 0, 127, 31))
    write_pair(tmp_path, "bad_same_aspect", (64, 32))
    write_pair(tmp_path, "sparse", (128, 64), (62, 31, 62, 31))
    write_pair(tmp_path, "valid", (128, 64), (8, 8, 119, 55))
    flags = ["--strict"] if strict else []
    report = run_cli(tmp_path, monkeypatch, "bad", "bad_same_aspect", "sparse", "valid", *flags,
                     exit_code=2 if strict else 0)
    for camera, size in [("bad", [128, 32]), ("bad_same_aspect", [64, 32])]:
        assert report[camera] == {"status": "dimension_mismatch", "frame_size": [128, 64], "mask_size": size}
    assert report["sparse"] == ({"status": "insufficient_pixels", "px": 16, "min_px": 50} if strict else {"px": 16})
    assert report["valid"] == {"px": 338960, "share": 64.65, "p50": 25.7,
                               "sigma": 0.0, "r_b": 15.7, "sat": 44.4}

    captured = capsys.readouterr()
    assert ("bad: {'status': 'dimension_mismatch'" in captured.err) if strict else not captured.err
    diagnostic, *_ = captured.out.splitlines()
    assert "bad" in diagnostic.split()
    assert "dimension_mismatch" in diagnostic
    assert "[128, 64]" in diagnostic and "[128, 32]" in diagnostic


@pytest.mark.parametrize(("role", "name"), [("frame", "bad_first.png"), ("mask", "bad_first_mask.png")])
@pytest.mark.parametrize("damage", ["invalid_header", "truncated_pixels"])
@pytest.mark.parametrize("strict", [False, True])
def test_unreadable_png_keeps_later_camera_measurements(tmp_path, monkeypatch, capsys, role, name, damage, strict):
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "bad_first", (128, 64), area)
    write_pair(tmp_path, "valid_next", (128, 64), area, color=(70, 47, 42))
    damaged = tmp_path / name
    if damage == "truncated_pixels":
        damaged.write_bytes(damaged.read_bytes()[:48])
        with Image.open(damaged) as image:
            assert image.size == (128, 64)
            with pytest.raises(OSError):
                image.load()
    else:
        damaged.write_bytes(b"invalid PNG header")

    flags = ["--strict"] if strict else []
    report = run_cli(tmp_path, monkeypatch, "bad_first", *flags, "valid_next", exit_code=2 if strict else 0)
    assert report["bad_first"]["status"] == "invalid_image"
    assert report["bad_first"]["role"] == role
    assert report["bad_first"]["file"] == name
    assert report["bad_first"]["error"]
    assert report["valid_next"] == {"px": 221200, "share": 42.19, "p50": 20.2,
                                    "sigma": 0.0, "r_b": 11.0, "sat": 40.0}
    captured = capsys.readouterr()
    assert ("bad_first: {'status': 'invalid_image'" in captured.err) if strict else not captured.err
    diagnostic, *_ = captured.out.splitlines()
    assert "bad_first" in diagnostic.split()
    assert f"'role': '{role}'" in diagnostic
    assert name in diagnostic


def test_strict_complete_pairs_keep_review_medians(tmp_path, monkeypatch, capsys):
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "hedge-a", (128, 64), area)
    write_pair(tmp_path, "hedge-b", (128, 64), (21, 12, 108, 51), color=(70, 47, 42))

    report = run_cli(tmp_path, monkeypatch, "--strict", "hedge-a", "hedge-b")

    assert list(report) == ["hedge-a", "hedge-b"]
    assert [(result["px"], result["p50"]) for result in report.values()] == [(221200, 25.7), (221200, 20.2)]
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("copy_kind", ["bytes", "rgba", "metadata", "background"])
def test_strict_rejects_identical_mask_regions_and_keeps_independent_camera(
        tmp_path, monkeypatch, capsys, copy_kind):
    size = (128, 64)
    write_pair(tmp_path, "side", size, (20, 12, 107, 51))
    write_pair(tmp_path, "approach", size, (21, 12, 108, 51), color=(70, 47, 42))
    write_pair(tmp_path, "independent", size, (22, 12, 109, 51), color=(30, 50, 70))
    cameras = ("side", "approach", "independent")
    control = run_cli(tmp_path, monkeypatch, "--strict", *cameras)
    assert capsys.readouterr().err == ""
    source = tmp_path / "approach_mask.png"
    target = tmp_path / "side_mask.png"
    if copy_kind == "bytes":
        shutil.copyfile(source, target)
    else:
        with Image.open(source) as image:
            mask = image.convert("RGBA" if copy_kind == "rgba" else "RGB")
        metadata = PngInfo()
        if copy_kind == "metadata":
            metadata.add_text("camera", "side")
        elif copy_kind == "background":
            mask.putpixel((0, 0), (255, 38, 229))
        mask.save(target, pnginfo=metadata)
        assert target.read_bytes() != source.read_bytes()

    assert run_cli(tmp_path, monkeypatch, *cameras) == control
    assert capsys.readouterr().err == ""
    report = run_cli(tmp_path, monkeypatch, "--strict", *cameras, exit_code=2)
    for camera in cameras[:2]:
        assert report[camera] == {
            "status": "duplicate_mask", "file": str(tmp_path / f"{camera}_mask.png"),
            "camera_ids": ["side", "approach"],
        }
    assert report["independent"] == control["independent"]
    stderr = capsys.readouterr().err
    assert "duplicate hedge masks" in stderr
    assert f"side ({target})" in stderr and f"approach ({source})" in stderr
    assert "independent" not in stderr


def test_strict_distinguishes_masks_before_resizing(tmp_path, monkeypatch, capsys):
    size = (2048, 128)
    area = (128, 32, 511, 95)
    write_pair(tmp_path, "side", size, area, frame_size=size)
    write_pair(tmp_path, "approach", size, area, frame_size=size, color=(70, 47, 42))
    path = tmp_path / "approach_mask.png"
    with Image.open(path) as image:
        mask = image.copy()
    mask.putpixel((0, 0), (255, 0, 255))
    mask.save(path)
    report = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach")
    assert report["side"]["px"] == report["approach"]["px"]
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize(("role", "filename"), [("frame", "side.png"), ("mask", "side_mask.png")])
@pytest.mark.parametrize("bad_crc_chunk", [None, "IEND", "IDAT"])
def test_strict_png_structure_preserves_only_valid_pair(tmp_path, monkeypatch, capsys, role, filename,
                                                       bad_crc_chunk):
    size = (128, 64)
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "side", size, area)
    write_pair(tmp_path, "approach", size, (21, 12, 108, 51), color=(70, 47, 42))
    control = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach")
    assert capsys.readouterr().err == ""

    path = tmp_path / filename
    contents = bytearray(path.read_bytes())
    if bad_crc_chunk is None:
        del contents[-12:]
        reason = "missing PNG IEND chunk"
    else:
        chunk_type = contents.index(bad_crc_chunk.encode("ascii"))
        length = int.from_bytes(contents[chunk_type - 4:chunk_type], "big")
        contents[chunk_type + 4 + length] ^= 1
        reason = f"PNG {bad_crc_chunk} chunk CRC mismatch"
    path.write_bytes(contents)

    assert run_cli(tmp_path, monkeypatch, "side", "approach") == control
    assert capsys.readouterr().err == ""
    assert run_cli(tmp_path, monkeypatch, "--strict", "side", "approach", exit_code=2) == {
        "side": {"status": "invalid_image", "role": role, "file": filename, "error": reason},
        "approach": control["approach"],
    }
    stderr = capsys.readouterr().err
    assert "side:" in stderr and "invalid_image" in stderr
    assert role in stderr and filename in stderr and reason in stderr


@pytest.mark.parametrize("kind", ["hidden_magenta", "hidden_black", "partial_alpha", "rgb_trns", "palette_trns",
                                 "gray16_trns"])
def test_strict_rejects_non_opaque_mask_and_keeps_other_camera(tmp_path, monkeypatch, capsys, kind):
    size = (128, 64)
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "side", size, area)
    write_pair(tmp_path, "approach", size, (21, 12, 108, 51), color=(70, 47, 42))
    control = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach")
    capsys.readouterr()

    path = tmp_path / "side_mask.png"
    with Image.open(path) as original:
        mask = original.copy()
    if kind == "rgb_trns":
        mask.save(path, transparency=(0, 0, 0))
    elif kind == "palette_trns":
        palette = mask.convert("P")
        palette.save(path, transparency=palette.getpixel((0, 0)))
    elif kind == "gray16_trns":
        Image.new("I;16", size, 1024).save(path, transparency=1024)
    else:
        fill = {"hidden_magenta": (255, 0, 255, 0), "hidden_black": (0, 0, 0, 0),
                "partial_alpha": (0, 0, 0, 254)}[kind]
        mask = mask.convert("RGBA")
        ImageDraw.Draw(mask).rectangle((0, 0, 127, 9), fill=fill)
        mask.save(path)

    report = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach", exit_code=2)
    assert report == {
        "side": {"status": "non_opaque_mask", "role": "mask", "file": path.name},
        "approach": control["approach"],
    }
    stderr = capsys.readouterr().err
    assert "side:" in stderr and path.name in stderr and "non_opaque_mask" in stderr

    if kind == "hidden_black":
        assert run_cli(tmp_path, monkeypatch, "side", "approach") == control
        assert capsys.readouterr().err == ""


@pytest.mark.parametrize("kind", ["opaque_rgba", "unused_rgb_trns"])
def test_strict_accepts_mask_with_only_opaque_pixels(tmp_path, monkeypatch, capsys, kind):
    write_pair(tmp_path, "side", (128, 64), (20, 12, 107, 51))
    control = run_cli(tmp_path, monkeypatch, "--strict", "side")
    path = tmp_path / "side_mask.png"
    with Image.open(path) as original:
        mask = original.copy()
    if kind == "opaque_rgba":
        mask.convert("RGBA").save(path)
    else:
        mask.save(path, transparency=(1, 2, 3))

    assert run_cli(tmp_path, monkeypatch, "--strict", "side") == control
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("kind", ["hidden_rgb", "hidden_white", "partial_alpha", "used_rgb_trns",
                                 "opaque_rgba", "unused_rgb_trns"])
def test_strict_frame_opacity_preserves_other_camera_and_regular_mode(tmp_path, monkeypatch, capsys, kind):
    size = (128, 64)
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "side", size, area)
    write_pair(tmp_path, "approach", size, (21, 12, 108, 51), color=(70, 47, 42))
    control = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach")
    capsys.readouterr()

    path = tmp_path / "side.png"
    color = (90, 60, 50)
    if kind.endswith("_trns"):
        key = color if kind == "used_rgb_trns" else (1, 2, 3)
        Image.new("RGB", size, color).save(path, transparency=key)
    else:
        frame = Image.new("RGBA", size, (*color, 255))
        if kind.startswith("hidden_"):
            fill = (255, 255, 255) if kind == "hidden_white" else color
            ImageDraw.Draw(frame).rectangle(area, fill=(*fill, 0))
        elif kind == "partial_alpha":
            # Even a pixel outside of the hedge samples makes the input non-opaque.
            frame.putpixel((0, 0), (*color, 254))
        frame.save(path)

    accepted = kind in {"opaque_rgba", "unused_rgb_trns"}
    report = run_cli(tmp_path, monkeypatch, "--strict", "side", "approach", exit_code=0 if accepted else 2)
    stderr = capsys.readouterr().err
    if accepted:
        assert report == control
        assert stderr == ""
    else:
        assert report == {
            "side": {"status": "non_opaque_frame", "role": "frame", "file": path.name},
            "approach": control["approach"],
        }
        assert "side:" in stderr and path.name in stderr and "non_opaque_frame" in stderr

    regular = run_cli(tmp_path, monkeypatch, "side", "approach")
    if kind == "hidden_white":
        assert regular["side"] == {**control["side"], "p50": 100.0, "r_b": 0.0, "sat": 0.0}
        assert regular["approach"] == control["approach"]
    else:
        assert regular == control
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("strict", [False, True])
def test_missing_frame_mask_or_both_without_any_measurements(tmp_path, monkeypatch, capsys, strict):
    Image.new("RGB", (128, 64)).save(tmp_path / "no-frame_mask.png")
    Image.new("RGB", (128, 64)).save(tmp_path / "no-mask.png")
    missing = {
        "no-frame": ["no-frame.png"],
        "no-mask": ["no-mask_mask.png"],
        "no-pair": ["no-pair.png", "no-pair_mask.png"],
    }

    flags = ["--strict"] if strict else []
    report = run_cli(tmp_path, monkeypatch, *missing, *flags, exit_code=2 if strict else 0)

    stderr = capsys.readouterr().err
    if strict:
        for camera, files in missing.items():
            assert report[camera] == {"status": "missing_files", "missing_files": files}
            assert camera + ":" in stderr and all(name in stderr for name in files)
    else:
        assert report == dict.fromkeys(missing)
        assert stderr == ""


def test_strict_threshold_uses_the_eroded_mask(tmp_path, monkeypatch, capsys):
    size = (1024, 64)  # Native measurement width so resizing leaves exact pixel counts.
    write_pair(tmp_path, "empty", size, frame_size=size)
    write_pair(tmp_path, "below", size, (10, 10, 20, 20), frame_size=size)  # 11x11 -> 7x7
    write_pair(tmp_path, "minimum", size, (10, 10, 18, 23), frame_size=size)  # 9x14 -> 5x10

    report = run_cli(tmp_path, monkeypatch, "empty", "below", "minimum", "--strict", exit_code=2)

    assert report["empty"] == {"status": "insufficient_pixels", "px": 0, "min_px": 50}
    assert report["below"] == {"status": "insufficient_pixels", "px": 49, "min_px": 50}
    assert report["minimum"]["px"] == 50 and report["minimum"]["p50"] == 25.7
    assert capsys.readouterr().err.splitlines() == [
        "empty: 0 pixels after erosion (minimum 50)",
        "below: 49 pixels after erosion (minimum 50)",
    ]

    report = run_cli(tmp_path, monkeypatch, "minimum", "--strict")
    assert report["minimum"]["px"] == 50


@pytest.mark.parametrize("size", [(320, 80), (1920, 480)])
def test_rgb_resampling_ignores_background_and_thin_gaps(tmp_path, monkeypatch, size):
    width, height = size
    mask = Image.new("L", size)
    draw = ImageDraw.Draw(mask)
    draw.rectangle((8, 8, width - 9, height - 9), fill=255)
    for x in range(12, width - 9, 12):
        draw.line((x, 8, x, height - 9), fill=0)
    black = Image.new("L", size)
    mask_rgb = Image.merge("RGB", (mask, black, mask))

    backgrounds = {"black": (0, 0, 0), "white": (255, 255, 255), "red": (255, 0, 0)}
    for camera, background in backgrounds.items():
        frame = Image.new("RGB", size, background)
        frame.paste((25, 55, 30), (0, 0, width, height), mask)
        frame.save(tmp_path / f"{camera}.png")
        mask_rgb.save(tmp_path / f"{camera}_mask.png")

    frame.paste((55, 25, 30), (0, 0, width, height), mask)
    frame.save(tmp_path / "changed.png")
    mask_rgb.save(tmp_path / "changed_mask.png")
    write_pair(tmp_path, "full", size, (0, 0, width - 1, height - 1),
               frame_size=size, color=(25, 55, 30))

    report = run_cli(tmp_path, monkeypatch, *backgrounds, "changed", "full")
    assert report["black"] == report["white"] == report["red"]
    assert report["changed"]["px"] == report["black"]["px"]
    assert report["changed"]["p50"] == 12.4
    assert report["changed"]["r_b"] == 9.8
    for camera in ("black", "full"):
        assert report[camera]["p50"] == 18.4
        assert report[camera]["sigma"] == 0.0
        assert report[camera]["r_b"] == -2.0
        assert report[camera]["sat"] == 54.5
    assert report["full"]["px"] == (1024 - 4) * (256 - 4)


@pytest.mark.parametrize("copy_kind", ["frame_only", "rgb_pair", "rgba_pair"])
def test_strict_rejects_all_duplicate_frames_keeps_independent_camera(
        tmp_path, monkeypatch, capsys, copy_kind):
    size = (128, 64)
    duplicates = ["side", "approach", "third"]
    write_pair(tmp_path, "side", size, (20, 12, 107, 51))
    write_pair(tmp_path, "third", size, (21, 12, 108, 51))
    write_pair(tmp_path, "approach", size, (10, 10, 50, 50))
    if copy_kind != "frame_only":
        shutil.copyfile(tmp_path / "side_mask.png", tmp_path / "approach_mask.png")
    if copy_kind == "rgba_pair":
        with Image.open(tmp_path / "side.png") as original:
            original.convert("RGBA").save(tmp_path / "approach.png", compress_level=0)

    write_pair(tmp_path, "independent", size, (22, 12, 109, 51))
    # This pixel is outside the hedge. The image differs, the statistics do not.
    with Image.open(tmp_path / "independent.png") as original:
        independent = original.copy()
    independent.putpixel((0, 0), (0, 0, 0))
    independent.save(tmp_path / "independent.png")
    # A bad mask retains its existing status even if the frame belongs to the group.
    write_pair(tmp_path, "bad", (128, 32))
    cameras = ["side", "independent", "approach", "bad", "third", "side"]
    regular = run_cli(tmp_path, monkeypatch, *cameras)
    assert regular["side"] == regular["independent"]
    assert capsys.readouterr().err == ""
    assert run_cli(tmp_path, monkeypatch, "--strict", "side", "side") == {"side": regular["side"]}

    report = run_cli(tmp_path, monkeypatch, "--strict", *cameras, exit_code=2)
    assert list(report) == list(dict.fromkeys(cameras))
    assert report["independent"] == regular["independent"]
    assert report["bad"] == regular["bad"] == {
        "status": "dimension_mismatch", "frame_size": [128, 64], "mask_size": [128, 32],
    }
    stderr = capsys.readouterr().err
    for camera in duplicates:
        expected = {"status": "duplicate_frame", "file": str(tmp_path / f"{camera}.png"),
                    "camera_ids": duplicates}
        if copy_kind != "frame_only" and camera != "third":
            expected["duplicate_mask"] = {"status": "duplicate_mask", "file": str(tmp_path / f"{camera}_mask.png"),
                                          "camera_ids": ["side", "approach"]}
            assert expected["duplicate_mask"]["file"] in stderr
        assert report[camera] == expected
        assert camera in stderr
        assert str(tmp_path / f"{camera}.png") in stderr
    assert "independent" not in stderr


def test_strict_includes_native_dimensions_in_frame_identity(tmp_path, monkeypatch):
    sizes = {"wide": (128, 64), "tall": (64, 128)}
    for name, size in sizes.items():
        write_pair(tmp_path, name, size, (0, 0, size[0] - 1, size[1] - 1), frame_size=size)
    assert run_cli(tmp_path, monkeypatch, "--strict", *sizes) == run_cli(tmp_path, monkeypatch, *sizes)


@pytest.mark.parametrize("strict", [False, True])
def test_gray16_measurement_rounds_to_equivalent_gray8_and_rgb8(tmp_path, monkeypatch, strict):
    size = (128, 64)
    area = (20, 12, 107, 51)
    write_pair(tmp_path, "side", size, area)
    write_pair(tmp_path, "approach", size, (21, 12, 108, 51), color=(30, 50, 70))
    frame = tmp_path / "side.png"
    flags = ["--strict"] if strict else []
    for sample, rounded in [(128, 0), (129, 1), (64 * 257, 64), (65406, 254), (65407, 255), (65535, 255)]:
        gray8 = Image.new("L", size, rounded)
        gray8.save(frame)
        expected = run_cli(tmp_path, monkeypatch, *flags, "side", "approach")
        gray8.convert("RGB").save(frame)
        assert run_cli(tmp_path, monkeypatch, *flags, "side", "approach") == expected
        Image.fromarray(np.full(size[::-1], sample, dtype=np.uint16)).save(frame)
        assert run_cli(tmp_path, monkeypatch, *flags, "side", "approach") == expected


def test_strict_gray16_uses_native_identity_not_rounded_measurement(tmp_path, monkeypatch):
    size = (128, 64)
    cameras = ("rgb8", "expanded", "different_low_bit")
    for offset, camera in enumerate(cameras):
        write_pair(tmp_path, camera, size, (20 + offset, 12, 107 + offset, 51), color=(64, 64, 64))
    for camera, sample in [("expanded", 64 * 257), ("different_low_bit", 64 * 257 + 1)]:
        Image.fromarray(np.full(size[::-1], sample, dtype=np.uint16)).save(tmp_path / f"{camera}.png")

    expected = run_cli(tmp_path, monkeypatch, "--strict", "rgb8")
    report = run_cli(tmp_path, monkeypatch, "--strict", *cameras, exit_code=2)
    for camera in cameras[:-1]:
        assert report[camera]["status"] == "duplicate_frame"
        assert report[camera]["camera_ids"] == list(cameras[:-1])
    assert report["different_low_bit"] == expected["rgb8"]


@pytest.mark.filterwarnings("ignore::rasterio.errors.NotGeoreferencedWarning")
@pytest.mark.parametrize("mixed_depth", [False, True])
def test_strict_compares_full_precision_of_16bit_rgb(tmp_path, monkeypatch, mixed_depth):
    import rasterio

    size = (128, 64)
    names = ("rgb", "rgba", "different_low_bit")
    if mixed_depth:
        names = ("rgb8", *names)
    for offset, name in enumerate(names):
        write_pair(tmp_path, name, size, (20 + offset, 12, 107 + offset, 51))
        if name == "rgb8":
            continue
        scale = 257 if mixed_depth else 256
        bands = [90 * scale, 60 * scale, 50 * scale]
        if name == "rgba":
            bands.append(65535)
        if name == "different_low_bit":
            bands[0] += 1
        with rasterio.open(tmp_path / f"{name}.png", "w", driver="PNG", dtype="uint16",
                           width=size[0], height=size[1], count=len(bands)) as png:
            png.write(np.broadcast_to(np.array(bands, dtype=np.uint16)[:, None, None],
                                      (len(bands), size[1], size[0])))
    regular = run_cli(tmp_path, monkeypatch, *names)
    assert all(regular[name] == regular["rgb"] for name in names)
    report = run_cli(tmp_path, monkeypatch, "--strict", *names, exit_code=2)
    duplicates = list(names[:-1])
    for name in duplicates:
        assert report[name] == {"status": "duplicate_frame", "file": str(tmp_path / f"{name}.png"),
                                "camera_ids": duplicates}
    assert report["different_low_bit"] == regular["different_low_bit"]
