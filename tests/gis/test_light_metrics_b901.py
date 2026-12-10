"""Regression test for grayscale PNG16 in lighting metrics."""

import runpy
from pathlib import Path

import numpy as np
from PIL import Image

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "light-metrics.py"


def test_gray16_rounds_all_native_samples_before_scaling(tmp_path):
    native = np.arange(65536, dtype=np.uint16).reshape(64, 1024)
    l16 = tmp_path / "gray16.png"
    Image.fromarray(native).save(l16)

    # The end buckets each cover half a step, including the endpoint.
    bucket_sizes = [129] + [257] * 254 + [129]
    expected_gray = np.repeat(np.arange(256, dtype=np.uint8), bucket_sizes).reshape(native.shape)
    l8 = tmp_path / "gray8.png"
    Image.fromarray(expected_gray).save(l8)

    metrics = runpy.run_path(str(SCRIPT))
    with metrics["load_rgb"](l16) as rgb:
        assert rgb.mode == "RGB"
        for channel in rgb.split():
            np.testing.assert_array_equal(channel, expected_gray)
    np.testing.assert_array_equal(metrics["load"](l16), metrics["load"](l8))
