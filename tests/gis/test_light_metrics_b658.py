"""Regression tests for the opaque-frame lighting gate."""

import runpy
import sys
from pathlib import Path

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
