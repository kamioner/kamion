"""Regression tests for the opaque-frame lighting gate."""

import runpy
import struct
import sys
import zlib
from pathlib import Path

import numpy as np
import pytest
from PIL import Image, ImageDraw

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def run_cli(monkeypatch, *args):
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), *map(str, args)])
    runpy.run_path(str(SCRIPT), run_name="__main__")


@pytest.fixture
def frame(tmp_path):
    directory = tmp_path / "High-clear"
    directory.mkdir()
    path = directory / "route-s0783.png"
    image = Image.new("RGB", (800, 100), (20, 20, 20))
    ImageDraw.Draw(image).rectangle((0, 0, 799, 39), fill=(220, 220, 220))
    image.save(path)
    return path, image


def test_opaque_rgb_and_rgba_keep_same_metrics(monkeypatch, tmp_path, frame, capsys):
    path, image = frame
    report = tmp_path / "metrics.json"
    args = ("frames", path.parent, "--require-same-cameras", "--require-sky", "--json", report)
    run_cli(monkeypatch, *args)
    expected = report.read_bytes()
    expected_output = capsys.readouterr().out

    for mode in ("RGB", "RGBA"):
        image.convert(mode).save(path)
        run_cli(monkeypatch, *args, "--require-opaque")
        assert report.read_bytes() == expected
        assert capsys.readouterr().out == expected_output


@pytest.mark.parametrize("kind", ["zero", "half", "one-pixel", "palette", "rgb-key", "gray16-key"])
def test_strict_gate_rejects_transparency_before_publishing(
    monkeypatch, tmp_path, frame, capsys, kind,
):
    source_path, image = frame
    directory = tmp_path / "High-overcast"
    directory.mkdir()
    path = directory / source_path.name
    if kind == "palette":
        image = image.quantize()
        index = image.getpixel((799, 99))
        image.save(path, transparency=bytes(128 if i == index else 255 for i in range(index + 1)))
    elif kind == "rgb-key":
        image.save(path, transparency=(20, 20, 20))
    elif kind == "gray16-key":
        Image.new("I;16", image.size, 2000).save(path, transparency=2000)
    else:
        image = image.convert("RGBA")
        if kind == "one-pixel":
            image.putpixel((799, 99), (20, 20, 20, 254))
        else:
            image.putalpha(0 if kind == "zero" else 128)
        image.save(path)
    report = tmp_path / "metrics.json"
    args = ("frames", source_path.parent, directory, "--require-same-cameras",
            "--require-sky", "--require-opaque", "--json", report)

    for previous in (None, b'[{"previous": true}]'):
        if previous is not None:
            report.write_bytes(previous)
        with pytest.raises(SystemExit) as exc:
            run_cli(monkeypatch, *args)
        assert str(exc.value.code) == (
            f"{directory}: camera 'route-s0783': "
            "frame contains transparent or translucent pixels (route-s0783.png)"
        )
        assert capsys.readouterr().out == ""
        assert (report.read_bytes() if report.exists() else None) == previous


def test_scan_still_measures_transparent_photos(monkeypatch, frame, capsys):
    path, image = frame
    run_cli(monkeypatch, "scan", path.parent)
    expected = capsys.readouterr().out
    assert "overcast candidates: 1" in expected

    image.putalpha(0)
    image.save(path)
    run_cli(monkeypatch, "scan", path.parent)
    assert capsys.readouterr().out == expected


def save_png16(path, samples, *, color_key=None):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    height, width, channels = samples.shape
    header = struct.pack(">IIBBBBB", width, height, 16, 6 if channels == 4 else 2, 0, 0, 0)
    transparency = chunk(b"tRNS", struct.pack(">3H", *color_key)) if color_key else b""
    data = zlib.compress(b"".join(b"\0" + row.tobytes() for row in samples))
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + transparency
                     + chunk(b"IDAT", data) + chunk(b"IEND", b""))


@pytest.mark.parametrize("alpha", [65535, 65534, 65279, 0])
@pytest.mark.parametrize("gate", ["light", "road"])
def test_native_rgba16_opacity(alpha, gate, monkeypatch, tmp_path, frame, capsys):
    path, image = frame
    other = image.copy()
    other.paste((80, 80, 80), (0, 40, image.width, image.height))
    other.save(path.with_name("route-s0470.png"))
    samples = np.full((image.height, image.width, 4), 65535, dtype=">u2")
    samples[..., :3] = np.asarray(image, dtype=np.uint16) * 257
    samples[-1, -1, 3] = alpha
    save_png16(path, samples)

    if gate == "light":
        report = tmp_path / "metrics.json"
        args = ("frames", path.parent, "--require-sky", "--json", report)
        run_cli(monkeypatch, *args)
        expected = report.read_bytes()
        capsys.readouterr()
        if alpha == 65535:
            run_cli(monkeypatch, *args, "--require-opaque")
        else:
            with pytest.raises(SystemExit, match="transparent or translucent pixels") as exc:
                run_cli(monkeypatch, *args, "--require-opaque")
            assert str(path.parent) in str(exc.value)
            assert path.name in str(exc.value)
            assert not capsys.readouterr().out
        assert report.read_bytes() == expected
    else:
        script = SCRIPT.with_name("road-sky-metrics.py")
        monkeypatch.setattr(sys, "argv", [str(script), "frames", str(path.parent),
                                          "--only", "route-s0470,route-s0783", "--require-road"])
        if alpha == 65535:
            runpy.run_path(str(script), run_name="__main__")
            result = capsys.readouterr()
            assert "n=2)" in next(line for line in result.out.splitlines() if "median road RGB" in line)
            assert not result.err
        else:
            with pytest.raises(SystemExit) as exc:
                runpy.run_path(str(script), run_name="__main__")
            assert exc.value.code == 2
            result = capsys.readouterr()
            assert str(path.parent) in result.err
            assert path.name in result.err
            assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out


@pytest.mark.parametrize("key_matches", [True, False])
def test_native_rgb16_transparency_key(key_matches, frame):
    path, image = frame
    samples = np.asarray(image, dtype=">u2") * 257
    samples = samples.astype(">u2")
    samples[-1, -1] = (5120, 5121, 5122)
    color_key = (5120, 5121, 5122 if key_matches else 5123)
    save_png16(path, samples, color_key=color_key)

    load_rgb = runpy.run_path(str(SCRIPT))["load_rgb"]
    if key_matches:
        with pytest.raises(SystemExit, match="transparent or translucent pixels"):
            load_rgb(path, require_opaque=True)
    else:
        assert load_rgb(path, require_opaque=True).tobytes() == load_rgb(path).tobytes()
