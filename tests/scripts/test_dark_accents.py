import json
import runpy
import sys
import warnings
from pathlib import Path

from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "dark-accents.py"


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

    report = json.loads(output.read_text(encoding="utf-8"))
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
