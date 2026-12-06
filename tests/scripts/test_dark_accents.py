import json
import runpy
import sys
import warnings
from pathlib import Path

import pytest
from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "dark-accents.py"


def reject_nonfinite(value):
    pytest.fail(f"Invalid JSON constant: {value}")


def test_report_includes_empty_sets_and_preserves_world_metrics(tmp_path, monkeypatch, capsys):
    empty, cab_only, mixed = (tmp_path / name for name in ("empty", "cab_only", "mixed"))
    for folder in (empty, cab_only, mixed):
        folder.mkdir()

    excluded = Image.new("RGB", (32, 32), "white")
    excluded.save(cab_only / "cab-driver.png")
    for name in ("cab-driver", "truck-rear", "hedge_close", "road_mask", "world-envcube"):
        excluded.save(mixed / f"{name}.png")
    Image.new("RGB", (32, 32), (64, 64, 64)).save(mixed / "road.png")

    output = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", list(map(str, [SCRIPT, empty, cab_only, mixed, "--json", output])))
    with warnings.catch_warnings():
        warnings.simplefilter("error", RuntimeWarning)
        runpy.run_path(str(SCRIPT), run_name="__main__")

    report = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    stdout = capsys.readouterr().out
    for folder, row in zip((empty, cab_only), report[:2], strict=True):
        assert row == {
            "dir": str(folder), "n": 0, "frames": {},
            "mean": {"p05": None, "p10": None, "p50": None, "lt28": None, "sat50": None,
                     "grass_sat": None, "grass_frames": 0},
            "p50_min": None, "p50_max": None,
        }
        assert f"{folder}: n=0 (no eligible world camera frames)" in stdout

    world = report[2]
    assert world["n"] == 1
    assert list(world["frames"]) == ["road"]
    assert world["mean"] == {
        "p05": 25.1, "p10": 25.1, "p50": 25.1, "lt28": 100.0,
        "sat50": 0.0, "grass_sat": None, "grass_frames": 0,
    }
    assert world["p50_min"] == world["p50_max"] == 25.1
    assert f"{mixed}: n=1 mean" in stdout


def test_report_preserves_luminance_and_grass_sampling_in_mixed_set(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    frames.mkdir()
    gray, green = (64, 64, 64), (32, 160, 32)
    Image.new("RGB", (64, 64), gray).save(frames / "gray.png")
    Image.new("RGB", (64, 64), green).save(frames / "green.png")
    for count in (400, 401):
        image = Image.new("RGB", (200, 110), gray)
        for i in range(count):
            image.putpixel((i % image.width, 60 + i // image.width), green)
        image.save(frames / f"grass-{count}.png")

    output = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", list(map(str, [SCRIPT, frames, "--json", output])))
    runpy.run_path(str(SCRIPT), run_name="__main__")

    [report] = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    assert report["n"] == 4
    gray_frame = report["frames"]["gray"]
    assert gray_frame["grass_sat"] is None
    assert gray_frame["grass_px"] == 0.0
    assert gray_frame["p05"] == gray_frame["p10"] == gray_frame["p50"] == 25.1
    green_frame = report["frames"]["green"]
    assert green_frame["grass_sat"] == 80.0
    assert green_frame["grass_px"] == 56.25
    assert green_frame["p05"] == green_frame["p10"] == green_frame["p50"] == 48.45
    assert report["frames"]["grass-400"]["grass_sat"] is None
    assert report["frames"]["grass-401"]["grass_sat"] == 80.0
    assert report["frames"]["grass-401"]["grass_px"] == 1.82
    assert report["mean"]["grass_sat"] == 80.0
    assert report["mean"]["grass_frames"] == 1


def test_report_excludes_vehicle_cameras_from_world_aggregates(tmp_path):
    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]
    world, mixed, vehicles = (tmp_path / name for name in ("world", "mixed", "vehicles"))
    for folder in (world, mixed, vehicles):
        folder.mkdir()

    gray = Image.new("RGB", (32, 32), (64, 64, 64))
    for name in ("route-approach", "edge-bridge", "bokiny-cab-east", "chaseway"):
        for folder in (world, mixed):
            gray.save(folder / f"{name}.png")
    black = Image.new("RGB", (32, 32), "black")
    for name in ("chase", "chase-hud", "lamp-trailer", "plate-trailer", "trailer-side"):
        for folder in (mixed, vehicles):
            black.save(folder / f"{name}.png")

    world_report, mixed_report, vehicles_report = map(set_stats, (world, mixed, vehicles))
    assert mixed_report == world_report | {"dir": str(mixed)}
    assert mixed_report["n"] == 4
    assert set(mixed_report["frames"]) == {"route-approach", "edge-bridge", "bokiny-cab-east", "chaseway"}
    assert mixed_report["mean"]["p10"] == 25.1
    assert all(frame["grass_sat"] is None for frame in mixed_report["frames"].values())
    assert vehicles_report == {
        "dir": str(vehicles), "n": 0, "frames": {},
        "mean": {"p05": None, "p10": None, "p50": None, "lt28": None, "sat50": None,
                 "grass_sat": None, "grass_frames": 0},
        "p50_min": None, "p50_max": None,
    }
