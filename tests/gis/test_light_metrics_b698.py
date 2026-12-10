"""Regression tests for strict weather comparisons."""

import hashlib
import json
import runpy
import sys
import warnings
from pathlib import Path

import numpy as np
import pytest
from PIL import Image

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def run_frames(monkeypatch, report, *dirs, strict=True):
    flags = ["--require-distinct-frames"] if strict else []
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "frames", *map(str, dirs),
                                      *flags, "--json", str(report)])
    runpy.run_path(str(SCRIPT), run_name="__main__")


def test_duplicate_checks_all_sets_by_camera_after_lossless_reencoding(tmp_path, monkeypatch, capsys):
    clear, overcast, replay = (tmp_path / name for name in ("clear", "overcast", "replay"))
    for directory in (clear, overcast, replay):
        directory.mkdir()
    image = Image.new("RGB", (800, 100), (180, 180, 180))
    source = overcast / "route-a.png"
    image.save(source)
    Image.new("RGB", image.size, (210, 210, 210)).save(clear / source.name)
    copy = replay / source.name
    image.convert("RGBA").save(copy, compress_level=0)
    assert copy.read_bytes() != source.read_bytes()
    report = tmp_path / "metrics.json"
    before = b'[{"previous": true}]'
    report.write_bytes(before)

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, clear, overcast, replay)

    assert str(exc.value.code) == f"identical frames: camera 'route-a' ({source}) and camera 'route-a' ({copy})"
    assert report.read_bytes() == before
    assert capsys.readouterr().out == ""


@pytest.mark.parametrize("swapped", [False, True])
@pytest.mark.parametrize("reverse", [False, True])
def test_distinct_frames_rejects_cross_camera_copies(tmp_path, monkeypatch, capsys, swapped, reverse):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    first = Image.new("RGB", (800, 100), (180, 180, 180))
    second = Image.new("RGB", first.size, (210, 210, 210))
    first.save(clear / "route-a.png")
    second.save(clear / "route-b.png")
    second.save(overcast / "route-a.png", compress_level=0)
    if swapped:
        first.save(overcast / "route-b.png")
    else:
        Image.new("RGB", first.size, (230, 230, 230)).save(overcast / "route-b.png")
    assert (clear / "route-b.png").read_bytes() != (overcast / "route-a.png").read_bytes()
    report = tmp_path / "metrics.json"
    before = b'[{"previous": true}]'
    report.write_bytes(before)
    dirs = (overcast, clear) if reverse else (clear, overcast)

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, *dirs)

    pairs = [(clear / "route-b.png", overcast / "route-a.png")]
    if swapped:
        pairs.append((clear / "route-a.png", overcast / "route-b.png"))
    messages = []
    for source, copy in pairs:
        if reverse:
            source, copy = copy, source
        messages.append(f"identical frames: camera {source.stem!r} ({source}) and camera {copy.stem!r} ({copy})")
    assert sorted(str(exc.value.code).splitlines()) == sorted(messages)
    assert report.read_bytes() == before
    assert capsys.readouterr().out == ""
    run_frames(monkeypatch, report, *dirs, strict=False)
    assert report.read_bytes() != before


@pytest.mark.parametrize("layout", ["single", "clear-first", "clear-last", "overcast-first", "overcast-last"])
@pytest.mark.parametrize("reencode", [False, True])
def test_distinct_frames_rejects_copies_in_one_directory(tmp_path, monkeypatch, capsys, layout, reencode):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    for directory, values in ((clear, (180, 190)), (overcast, (210, 220))):
        for camera, value in zip(("route-a", "route-b"), values):
            Image.new("RGB", (800, 100), (value,) * 3).save(directory / f"{camera}.png")
    affected = overcast if layout.startswith("overcast") else clear
    dirs = (affected, overcast if affected == clear else clear)
    if layout == "single":
        dirs = (affected,)
    elif layout.endswith("last"):
        dirs = dirs[::-1]
    source, copy = affected / "route-a.png", affected / "route-b.png"
    if reencode:
        with Image.open(source) as image:
            image.save(copy, compress_level=0)
        assert source.read_bytes() != copy.read_bytes()
    else:
        copy.write_bytes(source.read_bytes())
    report = tmp_path / "metrics.json"
    before = b'[{"previous": true}]'
    report.write_bytes(before)

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, *dirs)

    assert str(exc.value.code) == f"identical frames: camera 'route-a' ({source}) and camera 'route-b' ({copy})"
    assert report.read_bytes() == before
    assert capsys.readouterr().out == ""


def test_distinct_frames_accepts_same_rgb_bytes_with_different_native_shapes(tmp_path, monkeypatch):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    image = Image.new("RGB", (80, 100), (180, 180, 180))
    image.save(clear / "route-a.png")
    reshaped = Image.new("RGB", (100, 80), (180, 180, 180))
    assert reshaped.tobytes() == image.tobytes()
    reshaped.save(overcast / "route-c.png")
    report = tmp_path / "metrics.json"

    run_frames(monkeypatch, report, clear, overcast)

    assert report.exists()


@pytest.mark.parametrize("size", [(320, 100), (1280, 25), (320, 25)])
def test_distinct_frames_requires_matching_native_dimensions(tmp_path, monkeypatch, capsys, size):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    source, candidate = clear / "route-a.png", overcast / "route-a.png"
    Image.new("RGB", (1280, 100), (210, 210, 210)).save(source)
    Image.new("RGB", size, (180, 180, 180)).save(candidate)
    report = tmp_path / "metrics.json"
    before = b'[{"previous": true}]'
    report.write_bytes(before)

    with monkeypatch.context() as patch:
        patch.setattr(Image.Image, "resize", lambda *args: pytest.fail("resampling before validation"))
        with pytest.raises(SystemExit) as exc:
            run_frames(patch, report, clear, overcast)

    width, height = size
    assert str(exc.value.code) == (
        f"camera 'route-a': native frame dimensions differ: "
        f"{source} (1280x100) and {candidate} ({width}x{height})"
    )
    assert report.read_bytes() == before
    assert capsys.readouterr().out == ""
    run_frames(monkeypatch, report, clear, overcast, strict=False)
    assert report.read_bytes() != before


@pytest.mark.parametrize("change", ["native-pixel", "alpha"])
def test_distinct_frames_uses_native_colors_after_opacity(tmp_path, monkeypatch, change):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    clear.mkdir()
    overcast.mkdir()
    source = Image.new("RGB", (1280, 100), (180, 180, 180))
    source.save(clear / "route-a.png")
    if change == "native-pixel":
        candidate = source.copy()
        candidate.putpixel((1279, 99), (181, 180, 180))
        assert candidate.resize((640, 50), Image.BILINEAR).tobytes() == source.resize(
            (640, 50), Image.BILINEAR).tobytes()
    else:
        candidate = source.convert("RGBA")
        candidate.putpixel((1279, 99), (180, 180, 180, 254))
    candidate.save(overcast / "route-a.png")
    report = tmp_path / "metrics.json"

    if change == "alpha":
        with pytest.raises(SystemExit, match="transparent or translucent pixels"):
            run_frames(monkeypatch, report, clear, overcast)
        assert not report.exists()
    else:
        run_frames(monkeypatch, report, clear, overcast)
        assert report.exists()


@pytest.mark.parametrize("weather", ["clear", "overcast"])
@pytest.mark.parametrize(("damage", "extension", "reason"), [
    ("missing IEND", ".PNG", "missing PNG IEND chunk"),
    ("missing IEND", ".jpg", "missing PNG IEND chunk"),
    ("missing IEND", ".jpeg", "missing PNG IEND chunk"),
    ("IEND", ".PNG", "PNG IEND chunk CRC mismatch"),
    ("IEND", ".jpg", "PNG IEND chunk CRC mismatch"),
    ("IEND", ".jpeg", "PNG IEND chunk CRC mismatch"),
    ("IDAT", ".PNG", "PNG IDAT chunk CRC mismatch"),
    ("BMP", ".PNG", "expected a PNG image (invalid signature)"),
])
def test_distinct_frames_rejects_bad_png_before_measurement(
        tmp_path, monkeypatch, capsys, weather, damage, extension, reason):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    for directory, value in ((clear, 180), (overcast, 210)):
        directory.mkdir()
        Image.new("RGB", (800, 100), (value,) * 3).save(directory / "route-a.PNG")
    frame = tmp_path / weather / "route-a.PNG"
    if damage == "BMP":
        Image.new("RGB", (800, 100), (180,) * 3).save(frame, format="BMP")
    else:
        data = bytearray(frame.read_bytes())
        if damage == "missing IEND":
            del data[-12:]
        else:
            kind = data.index(damage.encode(), 12)
            length = int.from_bytes(data[kind - 4:kind], "big")
            data[kind + 4 + length] ^= 1
        frame.write_bytes(data)
    if frame.suffix != extension:
        frame = frame.rename(frame.with_suffix(extension))
    previous = tmp_path / "previous.json"
    previous.write_bytes(b'[{"previous": true}]')
    digest = hashlib.sha256(previous.read_bytes()).digest()
    fresh = tmp_path / "fresh.json"

    def unexpected_resize(*args):
        pytest.fail("resampling before validation")

    monkeypatch.setattr(Image.Image, "resize", unexpected_resize)
    for report in (previous, fresh):
        with pytest.raises(SystemExit) as exc:
            run_frames(monkeypatch, report, clear, overcast)
        assert exc.value.code == f"camera 'route-a': {frame}: {reason}"
    assert hashlib.sha256(previous.read_bytes()).digest() == digest
    assert not fresh.exists()
    assert capsys.readouterr().out == ""


def test_distinct_frames_preserves_jpeg_metrics(tmp_path, monkeypatch, capsys):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    for directory, value in ((clear, 180), (overcast, 210)):
        directory.mkdir()
        Image.new("RGB", (800, 100), (value,) * 3).save(directory / "route-a.jpeg")
    report = tmp_path / "metrics.json"

    run_frames(monkeypatch, report, clear, overcast, strict=False)
    baseline = report.read_bytes()
    stdout = capsys.readouterr().out
    run_frames(monkeypatch, report, clear, overcast)

    assert report.read_bytes() == baseline
    assert capsys.readouterr().out == stdout


@pytest.mark.parametrize("layout", ["same-weather", "cross-weather"])
@pytest.mark.parametrize("variant", ["low-bit", "reencoded", "expanded-rgb8", "mixed-low-bit"])
def test_distinct_frames_compares_native_rgb16(tmp_path, monkeypatch, layout, variant):
    import rasterio
    from rasterio.errors import NotGeoreferencedWarning

    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    first = clear / "route-a.png"
    second = (clear if layout == "same-weather" else overcast) / "route-b.png"
    color = (180, 191, 203)
    samples = np.empty((3, 64, 64), dtype=np.uint16)
    samples[:] = np.asarray(color, dtype=np.uint16)[:, None, None] * 257

    def write_rgb16(path, compression):
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", NotGeoreferencedWarning)
            with rasterio.open(path, "w", driver="PNG", width=64, height=64,
                               count=3, dtype="uint16", zlevel=compression) as image:
                image.write(samples)

    if variant in ("expanded-rgb8", "mixed-low-bit"):
        Image.new("RGB", (64, 64), color).save(first)
    else:
        samples[0, 0, 0] ^= 1
        write_rgb16(first, 1)
    if variant in ("low-bit", "mixed-low-bit"):
        samples[0, 0, 0] ^= 1
    write_rgb16(second, 9)

    assert first.read_bytes() != second.read_bytes()
    with Image.open(first) as a, Image.open(second) as b:
        assert a.convert("RGB").tobytes() == b.convert("RGB").tobytes()

    dirs = (clear,) if layout == "same-weather" else (clear, overcast)
    report = tmp_path / "metrics.json"
    run_frames(monkeypatch, report, *dirs, strict=False)
    baseline = report.read_bytes()
    if variant in ("reencoded", "expanded-rgb8"):
        with pytest.raises(SystemExit) as exc:
            run_frames(monkeypatch, report, *dirs)
        assert str(exc.value.code) == (
            f"identical frames: camera 'route-a' ({first}) and camera 'route-b' ({second})"
        )
    else:
        report.unlink()
        run_frames(monkeypatch, report, *dirs)
        for row in json.loads(report.read_bytes()):
            assert row["sky_coverage"] == {"measured": row["n"], "total": row["n"]}
    assert report.read_bytes() == baseline
