"""Regression tests for requiring complete sky measurements."""

import json
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image, ImageDraw

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def save_set(directory, second_shade=160):
    directory.mkdir()
    for name, shade in (("route-a", 220), ("route-b", second_shade)):
        image = Image.new("RGB", (100, 100), (20, 20, 20))
        ImageDraw.Draw(image).rectangle((0, 0, 99, 39), fill=(shade,) * 3)
        image.save(directory / f"{name}.png")
    return directory


def run_frames(monkeypatch, report, *dirs, require_sky=False):
    args = [str(SCRIPT), "frames", *map(str, dirs), "--require-same-cameras", "--json", str(report)]
    if require_sky:
        args.append("--require-sky")
    monkeypatch.setattr(sys, "argv", args)
    runpy.run_path(str(SCRIPT), run_name="__main__")


def test_complete_sets_keep_measurements_and_report_coverage(tmp_path, monkeypatch, capsys):
    dirs = [save_set(tmp_path / name) for name in ("before", "after")]
    report = tmp_path / "metrics.json"
    run_frames(monkeypatch, report, *dirs)
    permissive = report.read_bytes()
    capsys.readouterr()

    run_frames(monkeypatch, report, *dirs, require_sky=True)

    assert report.read_bytes() == permissive
    for row in json.loads(permissive):
        assert row["sky_coverage"] == {"measured": 2, "total": 2}
        assert row["mean"]["sky_top"] == 74.51
    assert capsys.readouterr().out.count("sky_coverage=2/2") == 2


@pytest.mark.parametrize("second_shades", [(160, 160, 20), (20, 20)])
def test_incomplete_sets_fail_even_with_matching_ids(tmp_path, monkeypatch, capsys, second_shades):
    dirs = [save_set(tmp_path / f"set-{i}", shade) for i, shade in enumerate(second_shades)]
    report = tmp_path / "metrics.json"
    run_frames(monkeypatch, report, *dirs)
    previous = report.read_bytes()
    for row, shade in zip(json.loads(previous), second_shades):
        assert row["sky_coverage"] == {"measured": 1 if shade == 20 else 2, "total": 2}
        assert row["mean"]["sky_top"] == (86.27 if shade == 20 else 74.51)
    capsys.readouterr()

    with pytest.raises(SystemExit) as exc:
        run_frames(monkeypatch, report, *dirs, require_sky=True)

    assert str(exc.value.code).splitlines() == [
        f"{directory}: sky_coverage=1/2; incomplete sky metrics: route-b (sky_px=0%)"
        for directory, shade in zip(dirs, second_shades) if shade == 20
    ]
    assert capsys.readouterr().out == ""
    assert report.read_bytes() == previous


@pytest.mark.parametrize("sky_pixels, mask_pct, measured", [
    (399, "3.99", False), (400, "4", False), (401, "4.01", True),
])
def test_coverage_follows_stats_at_mask_threshold(
    tmp_path, monkeypatch, sky_pixels, mask_pct, measured
):
    directory = save_set(tmp_path / "border")
    image = Image.new("RGB", (100, 100))
    image.putdata([(220,) * 3] * sky_pixels + [(20,) * 3] * (10_000 - sky_pixels))
    image.save(directory / "route-b.png")
    report = tmp_path / "metrics.json"

    if measured:
        run_frames(monkeypatch, report, directory, require_sky=True)
        [row] = json.loads(report.read_bytes())
        assert row["sky_coverage"] == {"measured": 2, "total": 2}
        assert row["frames"]["route-b"]["sky_px"] == float(mask_pct)
    else:
        with pytest.raises(SystemExit, match=rf"sky_coverage=1/2.*route-b \(sky_px={mask_pct}%\)"):
            run_frames(monkeypatch, report, directory, require_sky=True)
        assert not report.exists()
