import json
import subprocess
import sys
from pathlib import Path

from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "runoff_ab.py"


def test_runoff_cli_checks_dimensions_and_keeps_valid_metrics(tmp_path):
    on, off = tmp_path / "on", tmp_path / "off"
    on.mkdir()
    off.mkdir()
    Image.new("L", (16, 1), 80).save(on / "a_mismatch.png")
    Image.new("L", (16, 4), 100).save(off / "a_mismatch.png")
    # Same pixel count, different width and height.
    Image.new("L", (4, 8), 80).save(on / "b_transposed.png")
    Image.new("L", (8, 4), 100).save(off / "b_transposed.png")

    # The first column is below the threshold, the second is exactly at it.
    frame = Image.new("L", (3, 2))
    frame.putdata([98, 97, 96, 100, 103, 90])
    frame.save(on / "c_valid.png")
    Image.new("L", frame.size, 100).save(off / "c_valid.png")

    expected = {"px_ge3": 3, "p99_dark": 9.9, "vert_ratio": 0.25, "top_share": 0.41}
    valid = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off), "c_valid"],
        capture_output=True, text=True, check=True,
    )
    camera, metrics = valid.stdout.strip().split(" ", 1)
    assert camera == "c_valid"
    assert json.loads(metrics) == expected
    assert valid.stderr == ""

    mixed = subprocess.run(
        [sys.executable, "-B", str(SCRIPT), str(on), str(off)],
        capture_output=True, text=True,
    )
    assert mixed.returncode != 0
    assert mixed.stdout == valid.stdout
    first, second = mixed.stderr.splitlines()
    assert all(value in first for value in ("a_mismatch", "16x1", "16x4"))
    assert all(value in second for value in ("b_transposed", "4x8", "8x4"))
