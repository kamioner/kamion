"""Regression tests for Python CLIs, using only temporary fixtures."""

import json
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image

SCRIPTS = Path(__file__).resolve().parents[2] / "scripts"


@pytest.mark.parametrize("step", ["0", "-1", "nan", "inf", "-inf"])
def test_export_route_rejects_invalid_step_before_loading_region(step, monkeypatch, capsys):
    script = SCRIPTS / "export-route.py"
    monkeypatch.setattr(sys, "path", sys.path.copy())
    monkeypatch.setattr(sys, "argv", [str(script), "--region", "no-data-needed", f"--step={step}"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    assert "--step: expected a finite positive distance" in capsys.readouterr().err


def test_light_metrics_exports_missing_grass_sigma_as_null(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    frames.mkdir()
    image = Image.new("RGB", (64, 64))
    for y in range(30, 64):
        for x in range(y % 2, 64, 2):
            image.putpixel((x, y), (32, 160, 32))
    image.save(frames / "patches.png")
    report = tmp_path / "metrics.json"
    script = SCRIPTS / "light-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(frames), "--json", str(report)])
    runpy.run_path(str(script), run_name="__main__")

    def reject_constant(value):
        pytest.fail(f"Invalid JSON constant: {value}")

    [row] = json.loads(report.read_text(encoding="utf-8"), parse_constant=reject_constant)
    frame = row["frames"]["patches"]
    assert frame["grass_sat"] > 0
    assert frame["grass_sigma"] is None
    assert row["mean"]["grass_sigma"] is None
