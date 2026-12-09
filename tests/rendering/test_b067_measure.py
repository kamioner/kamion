import csv
import hashlib
import subprocess
import sys
from pathlib import Path

import pytest
from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "tools/lamp-check/b067-measure.py"


@pytest.fixture
def inputs(tmp_path):
    captures = tmp_path / "captures"
    # Create overcast first so the expected CSV order tests sorting.
    for weather in ("overcast", "clear"):
        frame = captures / "High" / weather / "matrix" / "lamp-truck.png"
        frame.parent.mkdir(parents=True)
        image = Image.new("RGB", (4, 2), (255, 0, 0))
        image.paste((255, 255, 255), (2, 0, 4, 2))
        image.save(frame)
    return captures, tmp_path / "rois.csv", tmp_path / "measurements.csv"


def write_rois(path, *, camera="lamp-truck", width=2):
    path.write_text(
        "tier,camera,chamber,x,y,width,height\n"
        "High,lamp-truck,red,0,0,2,2\n"
        f"High,{camera},white,2,0,{width},2\n",
        encoding="utf-8",
    )


def measure(captures, rois, output):
    return subprocess.run(
        [sys.executable, "-X", "utf8", str(SCRIPT), str(captures), str(rois), str(output)],
        capture_output=True,
        encoding="utf-8",
    )


def fingerprint(path):
    return hashlib.sha256(path.read_bytes()).hexdigest(), path.stat().st_mtime_ns


def test_complete_measurement_preserves_csv_format_and_order(inputs):
    captures, rois, output = inputs
    write_rois(rois)
    output.write_text("previous report", encoding="utf-8")

    result = measure(*inputs)

    assert result.returncode == 0, result.stderr
    with output.open(newline="", encoding="utf-8") as source:
        assert list(csv.reader(source)) == [
            ["tier", "weather", "case", "camera", "chamber", "pixels",
             "r_srgb8", "g_srgb8", "b_srgb8", "y709", "near_white_pixels", "clipped_pixels"],
            ["High", "clear", "matrix", "lamp-truck", "red", "4", "255.000", "0.000", "0.000", "0.212600", "0", "4"],
            ["High", "overcast", "matrix", "lamp-truck", "red", "4", "255.000", "0.000", "0.000", "0.212600", "0", "4"],
            ["High", "clear", "matrix", "lamp-truck", "white", "4", "255.000", "255.000", "255.000", "1.000000", "4", "4"],
            ["High", "overcast", "matrix", "lamp-truck", "white", "4", "255.000", "255.000", "255.000", "1.000000", "4", "4"],
        ]
    assert set(output.parent.iterdir()) == {captures, rois, output}


@pytest.mark.parametrize("existing", [False, True], ids=["new", "repeat"])
@pytest.mark.parametrize("failure", ["bounds", "no-frames", "decode"])
def test_failed_measurement_does_not_publish_partial_csv(inputs, failure, existing):
    captures, rois, output = inputs
    write_rois(rois)
    if existing:
        result = measure(*inputs)
        assert result.returncode == 0, result.stderr
        previous = fingerprint(output)

    camera = "lamp-truck"
    width = 2
    if failure == "bounds":
        width = 4
        diagnostic = "invalid rectangle"
        path = captures / "High" / "clear" / "matrix" / "lamp-truck.png"
    elif failure == "no-frames":
        camera = "lamp-trailer"
        diagnostic = "No frames"
        path = captures / "High" / "*" / "*" / "lamp-trailer.png"
    else:
        camera = "lamp-trailer"
        diagnostic = "image file is truncated"
        for weather in ("clear", "overcast"):
            directory = captures / "High" / weather / "matrix"
            original = (directory / "lamp-truck.png").read_bytes()
            path = directory / "lamp-trailer.png"
            # Keep the header readable and truncate the image data in the later frame.
            path.write_bytes(original if weather == "clear" else original[:45])
    write_rois(rois, camera=camera, width=width)

    result = measure(*inputs)

    assert result.returncode == 1, result.stderr
    if existing:
        assert fingerprint(output) == previous
    else:
        assert not output.exists()
    assert "ROI row 2" in result.stderr
    assert camera in result.stderr
    assert "white" in result.stderr
    assert f"x=2, y=0, width={width}, height=2" in result.stderr
    assert str(path) in result.stderr
    assert diagnostic in result.stderr
    expected = {captures, rois, output} if existing else {captures, rois}
    assert set(output.parent.iterdir()) == expected
