import json
import subprocess
import sys
from pathlib import Path

import numpy as np
import pytest
from PIL import Image

from scripts.wire_gaps import measure

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "wire_gaps.py"


def run_cli(folders, *cameras):
    return subprocess.run(
        [sys.executable, str(SCRIPT), *map(str, folders), *cameras], capture_output=True, text=True
    )


def measure_frames(tmp_path, expected, drawn, *, background=180):
    off = np.full(expected.shape, background, dtype=np.uint8)
    solid = off.copy()
    solid[expected] -= 50
    on = off - drawn
    paths = [tmp_path / f"{name}.png" for name in ("on", "off", "solid")]
    for path, frame in zip(paths, (on, off, solid)):
        Image.fromarray(frame).save(path)
    return measure(*paths)


@pytest.mark.parametrize(
    ("layout", "gap_length", "wire_px", "gaps"),
    [
        ("parallel", 10, 80, 1),
        ("parallel", 0, 80, 0),
        ("single", 10, 40, 1),
        ("single", 2, 40, 0),
        ("crossing", 0, 40, 0),
        ("diagonal", 10, 40, 1),
    ],
)
@pytest.mark.parametrize("transpose", [False, True])
def test_wire_gaps(tmp_path, layout, gap_length, wire_px, gaps, transpose):
    expected = np.zeros((48, 48), dtype=bool)
    rows = np.arange(4, 44) if layout == "diagonal" else np.full(40, 21)
    cols = np.arange(4, 44)
    expected[rows, cols] = True
    if layout == "parallel":
        expected[23, cols] = True
    elif layout == "crossing":
        expected[cols, 22] = True
    drawn = expected.astype(np.uint8) * 50
    drawn[rows[12:12 + gap_length], cols[12:12 + gap_length]] = 0
    if transpose:
        expected, drawn = expected.T, drawn.T

    result = measure_frames(tmp_path, expected, drawn)

    assert result["wire_px"] == wire_px
    assert result["gaps_gt2px"] == result["gaps_alpha"] == result["gaps_bright_bg"] == gaps
    assert result["gaps_per_100px"] == round(100 * gaps / wire_px, 3)
    assert result["coverage_pct"] == round(100 * np.count_nonzero(drawn) / expected.sum(), 1)


@pytest.mark.parametrize(
    ("background", "darkening", "gaps"),
    [(180, 2, (1, 1, 1)), (180, 4, (0, 1, 0)), (90, 2, (1, 1, 0))],
)
def test_contrast_conditions(tmp_path, background, darkening, gaps):
    expected = np.zeros((48, 48), dtype=bool)
    expected[21, 4:44] = True
    drawn = expected.astype(np.uint8) * 50
    drawn[21, 16:26] = darkening

    result = measure_frames(tmp_path, expected, drawn, background=background)

    assert tuple(result[key] for key in ("gaps_gt2px", "gaps_alpha", "gaps_bright_bg")) == gaps


@pytest.mark.parametrize(
    ("role", "wrong_size"), [("on", (96, 1)), ("off", (95, 48)), ("solid", (96, 47))]
)
def test_cli_rejects_mismatched_frames_and_measures_valid_camera(tmp_path, role, wrong_size):
    off = np.full((48, 96), 180, dtype=np.uint8)
    solid = off.copy()
    solid[24, 8:88] = 40
    on = solid.copy()
    on[24, 38:48] = 180
    frames = {"on": on, "off": off, "solid": solid}
    folders = [tmp_path / name for name in frames]
    for folder, frame in zip(folders, frames.values()):
        folder.mkdir()
        Image.fromarray(frame).save(folder / "b-good.png")
        bad_frame = Image.fromarray(frame)
        if folder.name == role:
            if wrong_size == (96, 1):
                bad_frame = Image.fromarray(solid[24:25])
            else:
                bad_frame = bad_frame.crop((0, 0, *wrong_size))
        bad_frame.save(folder / "a-bad.png")

    result = run_cli(folders)

    assert result.returncode == 1
    assert "a-bad:" in result.stderr
    for name in frames:
        width, height = wrong_size if name == role else (96, 48)
        assert f"{name}={width}x{height}" in result.stderr
    (line,) = result.stdout.splitlines()
    camera, metrics = line.split(maxsplit=1)
    assert camera == "b-good"
    metrics = json.loads(metrics)
    assert (metrics["gaps_gt2px"], metrics["wire_px"], metrics["coverage_pct"]) == (1, 80, 87.5)


@pytest.fixture
def camera_folders(tmp_path):
    off = np.full((48, 96), 180, dtype=np.uint8)
    solid = off.copy()
    solid[24, 8:88] = 40
    on = solid.copy()
    on[24, 38:48] = 180
    folders = {}
    for role, frame in (("on", on), ("off", off), ("solid", solid)):
        folder = tmp_path / role
        folder.mkdir()
        Image.fromarray(frame).save(folder / "a-gap.png")
        Image.fromarray(solid if role == "on" else frame).save(folder / "b-good.png")
        folders[role] = folder
    return folders


@pytest.mark.parametrize("role", ["on", "off", "solid"])
def test_cli_reports_missing_frame_and_keeps_complete_metrics(camera_folders, role):
    full = run_cli(camera_folders.values())
    assert full.returncode == 0
    assert full.stderr == ""
    gap_line, good_line = full.stdout.splitlines()
    for line, camera, coverage, gaps in (
        (gap_line, "a-gap", 87.5, 1),
        (good_line, "b-good", 100.0, 0),
    ):
        name, payload = line.split(maxsplit=1)
        assert name == camera
        metrics = json.loads(payload)
        assert (metrics["wire_px"], metrics["coverage_pct"], metrics["gaps_bright_bg"]) == (80, coverage, gaps)

    missing = camera_folders[role] / "a-gap.png"
    missing.unlink()
    result = run_cli(camera_folders.values())

    assert result.returncode == 1
    assert result.stdout.splitlines() == [good_line]
    assert result.stderr.splitlines() == [f"a-gap: missing {role} PNG: {missing}"]


def test_cli_checks_only_explicit_cameras(camera_folders):
    missing = camera_folders["solid"] / "a-gap.png"
    missing.unlink()

    good = run_cli(camera_folders.values(), "b-good")
    assert good.returncode == 0
    assert good.stderr == ""
    assert [line.split()[0] for line in good.stdout.splitlines()] == ["b-good"]

    bad = run_cli(camera_folders.values(), "a-gap", "absent")
    assert bad.returncode == 1
    assert bad.stdout == ""
    assert bad.stderr.splitlines() == [f"a-gap: missing solid PNG: {missing}"] + [
        f"absent: missing {role} PNG: {folder / 'absent.png'}" for role, folder in camera_folders.items()
    ]


@pytest.mark.parametrize("present_role", ["off", "solid"])
def test_cli_discovers_camera_in_just_one_directory(camera_folders, present_role):
    for role, folder in camera_folders.items():
        (folder / "b-good.png").unlink()
        if role != present_role:
            (folder / "a-gap.png").unlink()

    result = run_cli(camera_folders.values())

    assert result.returncode == 1
    assert result.stdout == ""
    assert result.stderr.splitlines() == [
        f"a-gap: missing {role} PNG: {folder / 'a-gap.png'}"
        for role, folder in camera_folders.items()
        if role != present_role
    ]


def test_cli_reports_empty_automatic_selection(tmp_path):
    folders = [tmp_path / role for role in ("on", "off", "solid")]
    for folder in folders:
        folder.mkdir()

    result = run_cli(folders)

    assert result.returncode == 1
    assert result.stdout == ""
    assert "No camera PNGs found" in result.stderr
