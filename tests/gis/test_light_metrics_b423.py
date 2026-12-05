"""Regression tests for input validation in the lighting report."""

import json
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def save_frame(path, shade):
    Image.new("RGB", (64, 64), (shade, shade, shade)).save(path)


@pytest.mark.parametrize("existing_report", [False, True])
def test_frames_reject_duplicate_stems_before_reporting(tmp_path, monkeypatch, capsys, existing_report):
    valid = tmp_path / "clear"
    collision = tmp_path / "overcast"
    valid.mkdir()
    collision.mkdir()
    save_frame(valid / "front.png", 192)
    bright = collision / "front.png"
    dark = collision / "front.JPG"
    save_frame(bright, 192)
    save_frame(dark, 32)
    report = tmp_path / "metrics.json"
    if existing_report:
        report.write_bytes(b"[]\n")

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "frames", str(valid), str(collision), "--json", str(report)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert str(bright) in str(exc.value.code)
    assert str(dark) in str(exc.value.code)
    assert capsys.readouterr().out == ""
    if existing_report:
        assert report.read_bytes() == b"[]\n"
    else:
        assert not report.exists()


@pytest.mark.parametrize("kind", ["masks", "empty", "missing", "file", "image_named_directory"])
@pytest.mark.parametrize("existing_report", [False, True])
def test_frames_reject_unusable_directory_before_reporting(tmp_path, monkeypatch, capsys, kind, existing_report):
    clear = tmp_path / "clear"
    clear.mkdir()
    # A qualifying filename that fails if stats runs before overcast is validated.
    (clear / "front.png").touch()
    overcast = tmp_path / "overcast"
    if kind == "file":
        overcast.touch()
    elif kind != "missing":
        overcast.mkdir()
        if kind == "masks":
            save_frame(overcast / "front_mask.png", 0)
        elif kind == "image_named_directory":
            (overcast / "front.png").mkdir()
    report = tmp_path / "metrics.json"
    previous_json = b'[{"previous": true}]\n'
    if existing_report:
        report.write_bytes(previous_json)

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "frames", str(clear), str(overcast), "--json", str(report)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert str(overcast) in str(exc.value.code)
    assert capsys.readouterr().out == ""
    if existing_report:
        assert report.read_bytes() == previous_json
    else:
        assert not report.exists()


def test_frames_keep_stem_keys_and_average_both_formats_in_any_order(tmp_path, monkeypatch):
    single = tmp_path / "single"
    png_first = tmp_path / "png-first"
    jpg_first = tmp_path / "jpg-first"
    for directory in (single, png_first, jpg_first):
        directory.mkdir()
    save_frame(single / "front.png", 192)
    save_frame(single / "front_mask.png", 0)
    save_frame(single / "front_mask.jpg", 0)
    save_frame(png_first / "a.png", 192)
    save_frame(png_first / "b.jpg", 32)
    save_frame(jpg_first / "a.jpg", 32)
    save_frame(jpg_first / "b.png", 192)
    report = tmp_path / "metrics.json"

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "frames", str(single), str(png_first), str(jpg_first),
                                     "--json", str(report)])
    runpy.run_path(str(SCRIPT), run_name="__main__")

    one, first, second = json.loads(report.read_text(encoding="utf-8"))
    assert one["n"] == 1
    assert list(one["frames"]) == ["front"]
    assert one["mean"]["p50"] == 75.29
    assert first["n"] == second["n"] == 2
    assert list(first["frames"]) == list(second["frames"]) == ["a", "b"]
    assert first["mean"] == second["mean"]
    assert first["mean"]["p50"] == 43.92
    assert first["frames"]["a"] == second["frames"]["b"] == one["frames"]["front"]
    assert first["frames"]["b"] == second["frames"]["a"]
