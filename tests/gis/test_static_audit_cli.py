"""Regression tests for Python CLIs, using only temporary fixtures."""

import json
import runpy
import sys
from pathlib import Path

import numpy as np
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
    assert "sky_band_sigma" not in frame
    assert row["mean"]["sky_band_sigma"] is None


def test_light_metrics_measures_a_narrow_image_with_one_sky_row(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    frames.mkdir()
    image = Image.new("RGB", (5, 16))
    for x in range(image.width):
        image.putpixel((x, 0), (255, 255, 255))
    image.save(frames / "narrow.png")
    report = tmp_path / "metrics.json"
    script = SCRIPTS / "light-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(frames), "--json", str(report)])
    runpy.run_path(str(script), run_name="__main__")

    [row] = json.loads(report.read_text(encoding="utf-8"))
    assert row["frames"]["narrow"]["sky_px"] == 6.25
    assert row["frames"]["narrow"]["sky_top"] == row["frames"]["narrow"]["sky_hor"] == 100.0
    assert row["frames"]["narrow"]["sky_band_sigma"] == 0.0


def test_light_metrics_distinguishes_sky_bands_from_a_gradient_after_resizing(tmp_path, monkeypatch, capsys):
    frames = tmp_path / "frames"
    frames.mkdir()
    sky_profiles = {
        "flat": [192] * 96,
        "gradient": [168 + y // 2 for y in range(96)],
        "bands": [168] * 32 + [192] * 32 + [216] * 32,
    }
    for name, profile in sky_profiles.items():
        image = Image.new("RGB", (320, 192), (32, 32, 32))
        for y, level in enumerate(profile):
            image.paste((level,) * 3, (0, y, image.width, y + 1))
        image.save(frames / f"{name}.png")
        image.resize((1280, 768), Image.Resampling.NEAREST).save(frames / f"{name}-wide.png")

    report = tmp_path / "metrics.json"
    script = SCRIPTS / "light-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(frames), "--json", str(report)])
    runpy.run_path(str(script), run_name="__main__")

    [row] = json.loads(report.read_text(encoding="utf-8"))
    metrics = row["frames"]
    assert metrics["flat"]["sky_band_sigma"] == 0.0
    assert metrics["gradient"]["sky_band_sigma"] < 0.2
    # Bilinear resizing blends the last sky row with the ground in these fixtures.
    assert metrics["flat-wide"]["sky_band_sigma"] < 0.75
    assert metrics["gradient-wide"]["sky_band_sigma"] < 0.75
    for suffix in ("", "-wide"):
        assert metrics["bands" + suffix]["sky_band_sigma"] > 2.0
        assert metrics["bands" + suffix]["sky_sigma"] == 0.0
    assert metrics["bands"]["sky_band_sigma"] == pytest.approx(metrics["bands-wide"]["sky_band_sigma"], abs=0.15)
    assert row["mean"]["sky_band_sigma"] > 0.0
    assert "sky_band_sigma=" in capsys.readouterr().out

    monkeypatch.setattr(sys, "argv", [str(script), "scan", str(frames)])
    runpy.run_path(str(script), run_name="__main__")
    scan = capsys.readouterr().out
    assert "overcast candidates: 6" in scan
    assert "sky_band_sigma=" in next(line for line in scan.splitlines() if "bands.png " in line)
    assert "median sky_band_sigma =" in scan


@pytest.mark.parametrize("args, diagnostic", [
    ([], "mode"),
    (["frame", "{dir}", "--require-sky", "--json", "{report}"], "invalid choice"),
    (["frames", "--json", "{report}"], "directory"),
    (["frames", "", "--json", "{report}"], "directory"),
    (["scan", "--top", "1"], "directory"),
    (["frames", "{dir}", "--require-sk", "--json", "{report}"], "--require-sk"),
    (["frames", "{dir}", "--top", "1", "--json", "{report}"], "--top"),
    (["scan", "{dir}", "--json", "{report}"], "--json"),
    (["scan", "{dir}", "--require-sky"], "--require-sky"),
    (["frames", "{dir}", "--json"], "--json"),
    (["frames", "{dir}", "--json="], "--json"),
    (["frames", "{dir}", "--json", "--require-sky"], "--json"),
    (["scan", "{dir}", "--top"], "--top"),
    (["scan", "{dir}", "--top", "many"], "--top"),
])
@pytest.mark.parametrize("existing", [False, True])
def test_light_metrics_rejects_usage_errors_before_processing(args, diagnostic, existing, tmp_path, monkeypatch, capsys):
    directory = tmp_path / "frames"
    directory.mkdir()
    Image.new("RGB", (64, 64), (192,) * 3).save(directory / "route-a.png")
    report = tmp_path / "metrics.json"
    previous = b'[{"previous": true}]\n'
    if existing:
        report.write_bytes(previous)
    argv = [arg.format(dir=directory, report=report) for arg in args]
    monkeypatch.setattr(sys, "argv", [str(SCRIPTS / "light-metrics.py"), *argv])

    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPTS / "light-metrics.py"), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert not result.out
    assert diagnostic in result.err.split("error: ", 1)[1]
    if existing:
        assert report.read_bytes() == previous
    else:
        assert not report.exists()


def test_light_metrics_scan_top_accepts_options_between_directories(tmp_path, monkeypatch, capsys):
    first, second = tmp_path / "first", tmp_path / "second"
    for directory in (first, second):
        directory.mkdir()
        Image.new("RGB", (64, 64), (192,) * 3).save(directory / "reference.png")
    script = SCRIPTS / "light-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "scan", str(first), "--top", "1", str(second)])

    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert not result.err
    assert "overcast candidates: 2" in result.out
    assert str(first / "reference.png") in result.out
    assert str(second / "reference.png") not in result.out


@pytest.mark.parametrize("script_name, mode", [("light-metrics.py", "scan"), ("road-sky-metrics.py", "photos")])
def test_photo_scan_reports_unreadable_image_and_keeps_good_photo(script_name, mode, tmp_path, monkeypatch, capsys):
    Image.new("RGB", (64, 64), (192, 192, 192)).save(tmp_path / "valid.png")
    (tmp_path / "broken.png").write_bytes(b"not an image")
    script = SCRIPTS / script_name
    monkeypatch.setattr(sys, "argv", [str(script), mode, str(tmp_path)])
    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert "Skipping" in result.err and "broken.png" in result.err
    assert ("overcast candidates: 1" if mode == "scan" else f"{tmp_path}: n=1") in result.out


def test_road_sky_photos_accept_same_stem(tmp_path, monkeypatch, capsys):
    image = Image.new("RGB", (64, 64), (192, 192, 192))
    for suffix in ("png", "jpg"):
        image.save(tmp_path / f"reference.{suffix}")
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "photos", str(tmp_path)])
    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert f"{tmp_path}: n=2" in result.out
    assert not result.err


@pytest.mark.parametrize("options", [[], ["--only", "bokiny-cab-east,missing-camera"]])
def test_road_sky_rejects_unknown_mode_before_opening_directory(options, tmp_path, monkeypatch, capsys):
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frame", *options, str(tmp_path / "missing")])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.err == "Unknown mode 'frame': expected frames or photos\n"
    assert not result.out


def test_road_sky_reports_missing_mode(monkeypatch, capsys):
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.err == "Missing mode: expected frames or photos\n"
    assert not result.out


@pytest.mark.parametrize("box_args", [
    ["0.7,0.62,0.3,0.92"], ["0.3,0.92,0.7,0.62"], ["0.3,0.62,0.3,0.92"],
    ["nan,0.62,0.7,0.92"], ["0.3,0.62,0.7,inf"], ["-inf,0.62,0.7,0.92"],
    ["-0.1,0.62,0.7,0.92"], ["0.3,0.62,1.1,0.92"],
    ["0.3,0.62,0.7"], ["a,0.62,0.7,0.92"], [],
])
def test_road_sky_rejects_invalid_box_before_opening_directory(box_args, tmp_path, monkeypatch, capsys):
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(tmp_path / "missing"), "--box", *box_args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "--box: expected four finite coordinates" in result.err
    assert not result.out


def test_road_sky_measures_full_box_on_single_pixel(tmp_path, monkeypatch, capsys):
    Image.new("RGB", (1, 1), (80, 80, 80)).save(tmp_path / "tiny.png")
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(tmp_path), "--box", "0,0,1,1"])
    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert "median road RGB 80/80/80" in result.out
    assert not result.err


def _write_road_sky_frame(path, sky, horizon=130):
    image = Image.new("RGB", (400, 200), (80,) * 3)
    image.paste(sky, (0, 0, 400, horizon))
    image.paste((20, 90, 15), (0, horizon, 400, horizon + 4))
    image.save(path)


@pytest.mark.parametrize("sky_level", [210, 180])
def test_road_sky_excludes_masked_sky_from_full_road_box(sky_level, tmp_path, monkeypatch, capsys):
    _write_road_sky_frame(tmp_path / "route-a.png", (sky_level,) * 3)
    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(tmp_path), "--only", "route-a", "--require-road", "--box"]

    monkeypatch.setattr(sys, "argv", [*args, "0.30,0.35,0.70,0.85"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    horizon = capsys.readouterr()
    expected_error = f"{tmp_path}: frame 'route-a': road: 36% qualifying pixels (requires > 50%)"
    if sky_level == 210:
        expected_error += "; 36.000000% native nonblack pixels with saturation < 14% and luma < 200"
    assert horizon.err.strip() == expected_error
    assert "median road RGB - (n=0)" in horizon.out
    assert f"median sky RGB {sky_level}/{sky_level}/{sky_level}" in horizon.out

    monkeypatch.setattr(sys, "argv", [*args, "0.30,0.70,0.70,0.90"])
    runpy.run_path(str(script), run_name="__main__")
    asphalt = capsys.readouterr()
    assert not asphalt.err
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in asphalt.out


def test_road_sky_keeps_other_frames_with_the_same_box(tmp_path, monkeypatch, capsys):
    _write_road_sky_frame(tmp_path / "route-a.png", (180,) * 3)
    _write_road_sky_frame(tmp_path / "route-b.png", (180,) * 3, horizon=60)
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--only", "route-a,route-b",
        "--require-road", "--box", "0.30,0.35,0.70,0.85",
    ])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.err.strip() == f"{tmp_path}: frame 'route-a': road: 36% qualifying pixels (requires > 50%)"
    assert f"{tmp_path}: n=2" in result.out
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out
    assert "median sky RGB 180/180/180 (mean 180, B-R +0, n=2)" in result.out


@pytest.mark.parametrize(
    "sky_level, qualifying_width",
    [(0, 0), (180, 0), (180, 50), (180, 51)],
    ids=["black-frame", "black-box", "exactly-half", "majority"],
)
def test_road_sky_strict_excludes_black_from_asphalt_candidates(
    sky_level, qualifying_width, tmp_path, monkeypatch, capsys,
):
    image = Image.new("RGB", (100, 100))
    image.paste((sky_level,) * 3, (0, 0, 100, 50))
    if qualifying_width:
        image.paste((1, 1, 1), (0, 50, qualifying_width, 100))
    image.save(tmp_path / "route-a.png")
    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(tmp_path), "--only", "route-a", "--require-road", "--box", "0,0.5,1,1"]
    monkeypatch.setattr(sys, "argv", args)

    if qualifying_width <= 50:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(script), run_name="__main__")
        assert exc.value.code == 2
        result = capsys.readouterr()
        assert "median road RGB - (n=0)" in result.out
        assert f"frame 'route-a': road: {qualifying_width}% qualifying pixels (requires > 50%)" in result.err
        assert f"RGB 0/0/0 excluded ({100 - qualifying_width:.6f}% of road box)" in result.err
        dark_share = 50.0 if sky_level else 100.0
        assert f"lt16 {dark_share:.1f}" in result.out
    else:
        runpy.run_path(str(script), run_name="__main__")
        result = capsys.readouterr()
        assert "median road RGB 1/1/1 (mean 1, B-R +0, n=1)" in result.out
        assert not result.err
    if sky_level:
        assert "median sky RGB 180/180/180" in result.out


def test_road_sky_strict_preserves_valid_camera_with_black_box_in_batch(tmp_path, monkeypatch, capsys):
    _write_road_sky_frame(tmp_path / "route-b.png", (180,) * 3, horizon=60)
    with Image.open(tmp_path / "route-b.png") as image:
        image.paste((0, 0, 0), (0, 120, 400, 200))
        image.save(tmp_path / "route-a.png")
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--only", "route-a,route-b", "--require-road",
    ])

    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "frame 'route-a': road: 0% qualifying pixels" in result.err
    assert "route-b" not in result.err
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out
    assert "median sky RGB 180/180/180 (mean 180, B-R +0, n=2)" in result.out


@pytest.mark.parametrize("nonblack", [(0, 4), (0, 2, 4, 6), (0, 2, 4, 6, 7)],
                         ids=["minority", "half", "majority"])
def test_road_sky_caps_filtered_coverage_at_native_roi(nonblack, tmp_path, monkeypatch, capsys):
    image = Image.new("RGB", (1280, 720), (80,) * 3)
    tile = Image.new("RGB", (8, 180))
    for column in nonblack:
        tile.paste((8,) * 3, (column, 0, column + 1, tile.height))
    # Nonblack pixels outside every edge of the ROI must not count.
    for x in range(320, 960, tile.width):
        image.paste(tile, (x, 360))
    image.save(tmp_path / "route-a.png")

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--only", "route-a", "--require-road",
        "--box", "0.25,0.5,0.75,0.75",
    ])
    native_share = len(nonblack) / tile.width
    if native_share <= 0.5:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(script), run_name="__main__")
        assert exc.value.code == 2
        result = capsys.readouterr()
        assert "median road RGB - (n=0)" in result.out
        assert f"{tmp_path}: frame 'route-a': road: {native_share:.0%} qualifying pixels" in result.err
        assert f"RGB 0/0/0 excluded ({1 - native_share:.6%} of road box)" in result.err
        assert f"{native_share:.6%} native nonblack pixels with saturation < 14% and luma < 200" in result.err
    else:
        runpy.run_path(str(script), run_name="__main__")
        result = capsys.readouterr()
        assert "median road RGB 5/5/5 (mean 5, B-R +0, n=1)" in result.out
        assert not result.err


@pytest.mark.parametrize("extra_pixel", [False, True], ids=["half", "one-pixel-majority"])
def test_road_sky_requires_native_low_saturation_majority(extra_pixel, tmp_path, monkeypatch, capsys):
    # Both colors have exactly 14% saturation. After downsampling, the entire
    # box passes the RGB tests and is dark enough to stay outside the sky mask.
    gray = (47, 47, 47)
    tile = np.array([[gray, gray, (50, 43, 43), (43, 50, 50)]], dtype=np.uint8)
    pixels = np.tile(tile, (360, 480, 1))
    if extra_pixel:
        pixels[0, 2] = gray
    Image.fromarray(pixels).save(tmp_path / "route-a.png")
    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(tmp_path), "--only", "route-a", "--box", "0,0,1,1"]
    monkeypatch.setattr(sys, "argv", args)
    runpy.run_path(str(script), run_name="__main__")
    control = capsys.readouterr()
    assert "median road RGB 47/47/47" in control.out
    assert not control.err

    monkeypatch.setattr(sys, "argv", [*args, "--require-road"])
    if extra_pixel:
        runpy.run_path(str(script), run_name="__main__")
        result = capsys.readouterr()
        assert result.out == control.out
        assert not result.err
    else:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(script), run_name="__main__")
        assert exc.value.code == 2
        result = capsys.readouterr()
        assert "median road RGB - (n=0)" in result.out
        assert result.err.strip() == (
            f"{tmp_path}: frame 'route-a': road: 50% qualifying pixels (requires > 50%); "
            "50.000000% native nonblack pixels with saturation < 14% and luma < 200"
        )


@pytest.mark.parametrize("extra_pixel", [False, True], ids=["half", "one-pixel-majority"])
def test_road_sky_requires_native_luma_below_200(extra_pixel, tmp_path, monkeypatch, capsys):
    # Exactly half of the native road pixels qualify. Resizing blends 200 and
    # the saturated pixels into the neighboring grayscale pixels below 200.
    tile = np.array([[(199,) * 3, (199,) * 3, (200,) * 3, (40, 0, 0)]], dtype=np.uint8)
    road = np.tile(tile, (100, 320, 1))
    if extra_pixel:
        road[0, 2] = (199,) * 3
    image = Image.new("RGB", (1280, 200), (30,) * 3)
    image.paste(Image.fromarray(road), (0, 100))
    image.save(tmp_path / "route-a.png")
    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(tmp_path), "--box", "0,0.5,1,1", "--only", "route-a"]

    monkeypatch.setattr(sys, "argv", args)
    runpy.run_path(str(script), run_name="__main__")
    control = capsys.readouterr()
    assert "median road RGB " in control.out
    assert "median road RGB -" not in control.out
    assert not control.err

    monkeypatch.setattr(sys, "argv", [*args, "--require-road"])
    if extra_pixel:
        runpy.run_path(str(script), run_name="__main__")
        result = capsys.readouterr()
        assert result.out == control.out
        assert not result.err
        return

    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "median road RGB - (n=0)" in result.out
    diagnostic = (
        f"{tmp_path}: frame 'route-a': road: 50% qualifying pixels (requires > 50%); "
        "50.000000% native nonblack pixels with saturation < 14% and luma < 200"
    )
    assert result.err.strip() == diagnostic

    _write_road_sky_frame(tmp_path / "route-b.png", (180,) * 3, horizon=60)
    monkeypatch.setattr(sys, "argv", [*args[:-1], "route-a,route-b", "--require-road"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out
    assert result.err.strip() == diagnostic


@pytest.mark.parametrize("kind", ["zero", "half", "palette", "one-pixel"])
def test_road_sky_requires_native_frame_opacity(kind, tmp_path, monkeypatch, capsys):
    bad = tmp_path / "route-a.png"
    image = Image.new("RGB", (1920, 360), (80,) * 3)
    if kind == "palette":
        image.quantize().save(bad, transparency=0)
    else:
        image = image.convert("RGBA")
        if kind == "one-pixel":
            # This corner becomes fully opaque when resized to the measurement width.
            image.putpixel((0, 0), (80, 80, 80, 254))
            assert image.resize((640, 120), Image.BILINEAR).getchannel("A").getextrema() == (255, 255)
        else:
            image.putalpha(0 if kind == "zero" else 128)
        image.save(bad)

    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(tmp_path), "--require-road", "--only"]
    monkeypatch.setattr(sys, "argv", [*args, "route-a"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert str(tmp_path) in result.err
    assert "route-a" in result.err
    assert "transparent or translucent pixels" in result.err
    assert f"{tmp_path}: n=0" in result.out
    assert "median road RGB - (n=0)" in result.out

    Image.new("RGBA", (400, 200), (120, 120, 120, 255)).save(tmp_path / "route-b.png")
    monkeypatch.setattr(sys, "argv", [*args, "route-a,route-b"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert f"{tmp_path}: n=1" in result.out
    assert "median road RGB 120/120/120 (mean 120, B-R +0, n=1)" in result.out


def test_road_sky_photos_preserves_overcast_selection_and_sky_measurement(tmp_path, monkeypatch, capsys):
    photos = tmp_path / "nested"
    photos.mkdir()
    _write_road_sky_frame(photos / "overcast-horizon.png", (180,) * 3)
    _write_road_sky_frame(photos / "overcast-road.png", (210,) * 3, horizon=60)
    with Image.open(photos / "overcast-road.png") as original:
        transparent_photo = original.convert("RGBA")
    transparent_photo.putalpha(0)
    transparent_photo.save(photos / "overcast-road.png")
    _write_road_sky_frame(photos / "clear.png", (80, 140, 210))
    _write_road_sky_frame(photos / "little-sky.png", (220,) * 3, horizon=20)
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "photos", str(tmp_path), "--box", "0.30,0.35,0.70,0.85",
    ])
    runpy.run_path(str(script), run_name="__main__")
    result = capsys.readouterr()
    assert not result.err
    assert f"{tmp_path}: n=2" in result.out
    assert "median sky RGB 195/195/195 (mean 195, B-R +0, n=2)" in result.out
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out


@pytest.mark.filterwarnings("error::RuntimeWarning")
def test_road_sky_reports_empty_box_and_continues_batch(tmp_path, monkeypatch, capsys):
    Image.new("RGB", (1, 1), (80, 80, 80)).save(tmp_path / "a-tiny.png")
    Image.new("RGB", (160, 90), (80, 80, 80)).save(tmp_path / "b-normal.png")
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(tmp_path)])
    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert "a-tiny.png: road: empty ROI after rounding" in result.err
    assert "b-normal.png" not in result.err
    assert f"{tmp_path}: n=2" in result.out
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out


@pytest.mark.parametrize("road_gate", [[], ["--require-road"]], ids=["regular", "strict"])
@pytest.mark.parametrize("problem", ["missing", "corrupt", "oversized", "missing directory"])
def test_road_sky_requires_requested_frames_in_each_directory(problem, road_gate, tmp_path, monkeypatch, capsys):
    complete = tmp_path / "complete"
    complete.mkdir()
    Image.new("RGB", (160, 90), (80, 80, 80)).save(complete / "route-a.png")
    Image.new("RGB", (160, 90), (140, 140, 140)).save(complete / "route-b.png")
    Image.new("RGB", (160, 90), (180, 180, 180)).save(complete / "unrequested.png")

    script = SCRIPTS / "road-sky-metrics.py"
    selection = ["--only", "route-a,route-b", *road_gate]
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(complete), *selection])
    runpy.run_path(str(script), run_name="__main__")
    full = capsys.readouterr()
    assert f"{complete}: n=2" in full.out
    assert "median road RGB 110/110/110" in full.out
    assert not full.err

    partial = tmp_path / "partial"
    if problem != "missing directory":
        partial.mkdir()
        Image.new("RGB", (160, 90), (80, 80, 80)).save(partial / "route-a.png")
    if problem == "corrupt":
        (partial / "route-b.png").write_bytes(b"not an image")
    if problem == "oversized":
        Image.new("RGB", (320, 180), (140, 140, 140)).save(partial / "route-b.png")
        monkeypatch.setattr(Image, "MAX_IMAGE_PIXELS", 160 * 90)

    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(partial), str(complete), *selection])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert str(complete) not in result.err
    assert f"{complete}: n=2" in result.out
    assert "median road RGB 110/110/110" in result.out
    if problem == "missing directory":
        assert f"{partial}: could not list frames (route-a, route-b)" in result.err
        assert f"{partial}: n=0" in result.out
    else:
        reason = "missing" if problem == "missing" else "could not read route-b.png"
        assert f"{partial}: frame 'route-b': {reason}" in result.err
        assert f"{partial}: n=1" in result.out
        assert "median road RGB 80/80/80" in result.out


@pytest.mark.parametrize(("damage", "reason"), [
    ("missing IEND", "missing PNG IEND chunk"),
    ("IEND", "PNG IEND chunk CRC mismatch"),
    ("IDAT", "PNG IDAT chunk CRC mismatch"),
])
@pytest.mark.parametrize("mixed", [False, True], ids=["single", "mixed"])
def test_road_sky_requires_png_structure(damage, reason, mixed, tmp_path, monkeypatch, capsys):
    damaged = tmp_path / "route-a.PNG"
    Image.new("RGB", (160, 90), (80,) * 3).save(damaged)
    data = bytearray(damaged.read_bytes())
    if damage == "missing IEND":
        del data[-12:]
    else:
        chunk_type = data.index(damage.encode("ascii"))
        payload_length = int.from_bytes(data[chunk_type - 4:chunk_type], "big")
        data[chunk_type + 7 + payload_length] ^= 1
    damaged.write_bytes(data)
    if mixed:
        Image.new("RGB", (160, 90), (140,) * 3).save(tmp_path / "route-b.png")

    script = SCRIPTS / "road-sky-metrics.py"
    selection = "route-a,route-b" if mixed else "route-a"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(tmp_path),
                                     "--only", selection, "--require-road"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert f"frame 'route-a': could not read {damaged.name}: {reason} ({damaged})" in result.err
    assert "route-a" not in result.out
    if mixed:
        assert "route-b" in result.out
        assert "median road RGB 140/140/140 (mean 140, B-R +0, n=1)" in result.out
    else:
        assert "median road RGB - (n=0)" in result.out


def test_road_sky_strict_accepts_jpeg(tmp_path, monkeypatch, capsys):
    Image.new("RGB", (160, 90), (80,) * 3).save(tmp_path / "route-a.jpg")
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(tmp_path),
                                     "--only", "route-a", "--require-road"])
    runpy.run_path(str(script), run_name="__main__")
    result = capsys.readouterr()
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in result.out
    assert not result.err


@pytest.mark.parametrize("case", ["complete", "empty", "empty second", "corrupt", "mixed", "missing first"])
def test_road_sky_unfiltered_frames_report_incomplete_directories(case, tmp_path, monkeypatch, capsys):
    complete = tmp_path / "complete"
    complete.mkdir()
    Image.new("RGB", (160, 90), (80,) * 3).save(complete / "route-a.png")
    Image.new("RGB", (160, 90), (140,) * 3).save(complete / "route-b.png")

    problem = tmp_path / "problem"
    if case != "missing first":
        problem.mkdir()
    if case in {"corrupt", "mixed"}:
        for filename in ("route-b.png", "route-c.jpg"):
            (problem / filename).write_bytes(b"not an image")
    if case == "mixed":
        Image.new("RGB", (160, 90), (80,) * 3).save(problem / "route-a.png")

    directories = {
        "complete": [complete],
        "empty second": [complete, problem],
        "missing first": [problem, complete],
    }.get(case, [problem])
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", *map(str, directories)])

    if case == "complete":
        runpy.run_path(str(script), run_name="__main__")
    else:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(script), run_name="__main__")
        assert exc.value.code == 2
    result = capsys.readouterr()

    if complete in directories:
        assert f"{complete}: n=2" in result.out
        assert "median road RGB 110/110/110" in result.out
        assert str(complete) not in result.err
    if problem in directories:
        count = 1 if case == "mixed" else 0
        assert f"{problem}: n={count}" in result.out
        if case == "missing first":
            assert f"{problem}: could not list frames" in result.err
        elif not count:
            assert f"{problem}: no frames measured" in result.err
        else:
            assert "no frames measured" not in result.err
            assert "median road RGB 80/80/80" in result.out
    if case in {"corrupt", "mixed"}:
        assert f"{problem}: frame 'route-b': could not read route-b.png" in result.err
        assert f"{problem}: frame 'route-c': could not read route-c.jpg" in result.err
    if case == "complete":
        assert not result.err


@pytest.mark.parametrize("selection", [
    [], ["--only", "route-a,route-b"], ["--only", "route-a,route-b", "--require-road"],
], ids=["all", "only", "strict"])
def test_road_sky_excludes_duplicate_frame_inputs_per_directory(selection, tmp_path, monkeypatch, capsys):
    clear = tmp_path / "clear"
    overcast = tmp_path / "overcast"
    for directory in (clear, overcast):
        directory.mkdir()
        Image.new("RGB", (160, 90), (80, 80, 80)).save(directory / "route-a.png")
        Image.new("RGB", (160, 90), (140, 140, 140)).save(directory / "route-b.JPG")
        for stem in ("route-a_mask", "route-a-envcube", "cab-front"):
            for suffix in ("png", "jpg"):
                (directory / f"{stem}.{suffix}").write_bytes(b"ignored auxiliary image")
        (directory / "route-a.txt").write_text("ignored extension", encoding="utf-8")
        if selection:
            for suffix in ("png", "jpg"):
                (directory / f"unrequested.{suffix}").write_bytes(b"ignored by --only")

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [str(script), "frames", str(clear), str(overcast), *selection])
    runpy.run_path(str(script), run_name="__main__")
    control = capsys.readouterr()
    assert not control.err
    assert f"{clear}: n=2" in control.out
    assert f"{overcast}: n=2" in control.out
    assert control.out.count("median road RGB 110/110/110") == 2

    duplicate = clear / "route-a.jpg"
    Image.new("RGB", (160, 90), (40, 40, 40)).save(duplicate)
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "frame 'route-a': duplicate inputs" in result.err
    assert str(duplicate) in result.err and str(clear / "route-a.png") in result.err
    assert "missing" not in result.err
    assert str(overcast) not in result.err
    assert f"{clear}: n=1" in result.out
    assert f"{overcast}: n=2" in result.out
    assert "median road RGB 140/140/140" in result.out
    assert result.out.count("median road RGB 110/110/110") == 1
    assert sum(line.startswith("  route-a ") for line in result.out.splitlines()) == 1


@pytest.mark.parametrize("encoding", ["copy", "rgba", "jpeg"])
def test_road_sky_rejects_repeated_pixels_only_in_the_affected_directory(
    encoding, tmp_path, monkeypatch, capsys,
):
    clear = tmp_path / "clear"
    overcast = tmp_path / "overcast"
    for directory in (clear, overcast):
        directory.mkdir()
        for camera, level in (("route-a", 80), ("route-b", 100), ("route-c", 140)):
            Image.new("RGB", (1920, 360), (level,) * 3).save(directory / f"{camera}.png")
    original = overcast / "route-a.png"
    duplicate = overcast / "route-b.png"
    if encoding == "jpeg":
        original.unlink()
        duplicate.unlink()
        original = original.with_suffix(".jpg")
        duplicate = duplicate.with_suffix(".jpeg")
        Image.new("RGB", (1920, 360), (80,) * 3).save(original)
    if encoding == "rgba":
        with Image.open(original) as image:
            image.convert("RGBA").save(duplicate)
    else:
        duplicate.write_bytes(original.read_bytes())

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(clear), str(overcast), "--only", "route-c,route-b,route-a",
        "--require-road",
    ])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.err.strip() == (
        f"{overcast}: road: identical frame pixels for different camera IDs: "
        f"'route-a' ({original}), 'route-b' ({duplicate})"
    )
    assert f"{clear}: n=3\n  median road RGB 100/100/100 (mean 100, B-R +0, n=3)" in result.out
    assert f"{overcast}: n=3\n  median road RGB 140/140/140 (mean 140, B-R +0, n=1)" in result.out


@pytest.mark.parametrize("variant, duplicate", [
    ("low-bit", False),
    ("byte-copy", True),
    ("reencoded", True),
    ("expanded-rgb8", True),
    ("different-from-rgb8", False),
])
def test_road_sky_compares_native_rgb16(variant, duplicate, tmp_path, monkeypatch, capsys):
    import warnings

    import numpy as np
    import rasterio
    from rasterio.errors import NotGeoreferencedWarning

    first, second = (tmp_path / f"route-{camera}.png" for camera in ("a", "b"))
    color = (80, 84, 88)
    samples = np.empty((3, 64, 64), dtype=np.uint16)
    samples[:] = np.asarray(color, dtype=np.uint16)[:, None, None] * 257

    def write_rgb16(path, compression):
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", NotGeoreferencedWarning)
            with rasterio.open(path, "w", driver="PNG", width=64, height=64,
                               count=3, dtype="uint16", zlevel=compression) as image:
                image.write(samples)

    if variant in ("expanded-rgb8", "different-from-rgb8"):
        Image.new("RGB", (64, 64), color).save(first)
    else:
        samples[0, 0, 0] += 1
        write_rgb16(first, 1)

    if variant == "byte-copy":
        second.write_bytes(first.read_bytes())
    else:
        if variant in ("low-bit", "different-from-rgb8"):
            samples[0, 0, 0] += 1
        write_rgb16(second, 9)
        assert first.read_bytes() != second.read_bytes()

    with Image.open(first) as a, Image.open(second) as b:
        assert a.convert("RGB").tobytes() == b.convert("RGB").tobytes()

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--only", "route-a,route-b", "--require-road",
    ])
    if duplicate:
        with pytest.raises(SystemExit) as exc:
            runpy.run_path(str(script), run_name="__main__")
        assert exc.value.code == 2
        result = capsys.readouterr()
        assert f"identical frame pixels for different camera IDs: 'route-a' ({first}), 'route-b' ({second})" in result.err
        assert "median road RGB - (n=0)" in result.out
    else:
        runpy.run_path(str(script), run_name="__main__")
        result = capsys.readouterr()
        assert not result.err
        assert "median road RGB 80/84/88 (mean 84, B-R +8, n=2)" in result.out


def test_road_sky_accepts_native_differences_lost_in_scaling(tmp_path, monkeypatch, capsys):
    original = Image.new("RGB", (1920, 360), (80,) * 3)
    original.save(tmp_path / "route-a.png")
    original.resize((640, 120), Image.BILINEAR).save(tmp_path / "route-b.png")
    changed = original.copy()
    changed.putpixel((0, 0), (81, 80, 80))
    changed.save(tmp_path / "route-c.png")
    assert changed.resize((640, 120), Image.BILINEAR).tobytes() == (
        original.resize((640, 120), Image.BILINEAR).tobytes()
    )

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--only", "route-a,route-b,route-c", "--require-road",
    ])
    runpy.run_path(str(script), run_name="__main__")

    result = capsys.readouterr()
    assert not result.err
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=3)" in result.out


def test_road_sky_requires_a_road_sample_for_every_requested_frame(tmp_path, monkeypatch, capsys):
    complete = tmp_path / "complete"
    mixed = tmp_path / "mixed"
    for directory in (complete, mixed):
        directory.mkdir()
        for name, color in (("route-a", (80,) * 3), ("route-b", (140,) * 3)):
            image = Image.new("RGB", (640, 360), (220,) * 3)
            image.paste((0,) * 3, (0, 180, 640, 200))
            image.paste(color, (0, 200, 640, 360))
            image.save(directory / f"{name}.png")
    image.paste((140, 80, 60), (0, 200, 640, 360))
    image.save(mixed / "route-b.png")

    script = SCRIPTS / "road-sky-metrics.py"
    args = [str(script), "frames", str(complete), str(mixed), "--only", "route-a,route-b"]
    monkeypatch.setattr(sys, "argv", args)
    runpy.run_path(str(script), run_name="__main__")
    regular = capsys.readouterr()
    assert not regular.err
    assert "road -" in regular.out
    assert "median road RGB 110/110/110 (mean 110, B-R +0, n=2)" in regular.out
    assert "median road RGB 80/80/80 (mean 80, B-R +0, n=1)" in regular.out
    assert regular.out.count("median sky RGB 220/220/220") == 2

    monkeypatch.setattr(sys, "argv", [*args, "--require-road"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    strict = capsys.readouterr()
    assert strict.out == regular.out
    assert strict.err.strip() == (
        f"{mixed}: frame 'route-b': road: 0% qualifying pixels (requires > 50%); "
        "0.000000% native nonblack pixels with saturation < 14% and luma < 200"
    )


@pytest.mark.filterwarnings("error::RuntimeWarning")
@pytest.mark.parametrize("empty_roi", [True, False], ids=["empty-roi", "exactly-half"])
def test_road_sky_reports_zero_road_samples_in_strict_mode(empty_roi, tmp_path, monkeypatch, capsys):
    if empty_roi:
        image = Image.new("RGB", (1, 1), (80,) * 3)
        reason = "empty ROI after rounding"
    else:
        image = Image.new("RGB", (640, 360), (140, 80, 60))
        image.paste((80,) * 3, (0, 0, 320, 360))
        reason = ("50% qualifying pixels (requires > 50%); "
                  "50.000000% native nonblack pixels with saturation < 14% and luma < 200")
    image.save(tmp_path / "route-b.png")

    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), "frames", str(tmp_path), "--require-road", "--only", "route-b",
    ])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.err.strip() == f"{tmp_path}: frame 'route-b': road: {reason}"
    assert "median road RGB - (n=0)" in result.out
    assert f"{tmp_path}: n=1" in result.out
    assert "lt16: p25/p50/p75" in result.out


@pytest.mark.parametrize("mode, selection", [
    ("photos", ["--only", "route-a"]), ("frames", []), ("frames", ["--only", "route-a,"]),
])
def test_road_sky_strict_mode_requires_selected_frames(mode, selection, tmp_path, monkeypatch, capsys):
    script = SCRIPTS / "road-sky-metrics.py"
    monkeypatch.setattr(sys, "argv", [
        str(script), mode, str(tmp_path), *selection, "--require-road",
    ])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(script), run_name="__main__")
    assert exc.value.code == 2
    result = capsys.readouterr()
    assert "--require-road: expected frames with --only" in result.err
    assert not result.out
