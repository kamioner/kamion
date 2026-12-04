import numpy as np
import pytest
from PIL import Image

from scripts.wire_gaps import measure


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
