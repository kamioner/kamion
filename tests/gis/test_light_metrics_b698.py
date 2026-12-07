"""Regression tests for duplicate frames in strict weather comparisons."""

import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def run_frames(monkeypatch, report, *dirs):
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "frames", *map(str, dirs),
                                      "--require-distinct-frames", "--json", str(report)])
    runpy.run_path(str(SCRIPT), run_name="__main__")


def test_duplicate_checks_all_sets_by_camera_after_lossless_reencoding(tmp_path, monkeypatch, capsys):
    clear, overcast, replay = (tmp_path / name for name in ("clear", "overcast", "replay"))
    for directory in (clear, overcast, replay):
        directory.mkdir()
    image = Image.new("RGB", (800, 100), (180, 180, 180))
    source = overcast / "route-a.png"
    image.save(source)
    image.save(clear / "route-b.png")
    Image.new("RGB", image.size, (210, 210, 210)).save(clear / source.name)
    copy = replay / source.name
    image.convert("RGBA").save(copy, compress_level=0)
    assert copy.read_bytes() != source.read_bytes()
    report = tmp_path / "metrics.json"
    before = b'[{"previous": true}]'
    report.write_bytes(before)

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, clear, overcast, replay)

    assert str(exc.value.code) == f"camera 'route-a': identical frames: {source} and {copy}"
    assert report.read_bytes() == before
    assert capsys.readouterr().out == ""


@pytest.mark.parametrize("change", ["dimensions", "native-pixel", "alpha"])
def test_distinct_frames_uses_native_dimensions_and_colors_after_opacity(tmp_path, monkeypatch, change):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    clear.mkdir()
    overcast.mkdir()
    source = Image.new("RGB", (1280, 100), (180, 180, 180))
    source.save(clear / "route-a.png")
    if change == "dimensions":
        candidate = Image.frombytes("RGB", (640, 200), source.tobytes())
    elif change == "native-pixel":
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
