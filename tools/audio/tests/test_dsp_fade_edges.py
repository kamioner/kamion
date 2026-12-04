import numpy as np
import pytest

from dsp import FS, fade_edges


@pytest.mark.parametrize(
    "length, attack, release, applied_attack, applied_release",
    [
        (240, 480, 0, 240, 0),
        (240, 0, 480, 0, 240),
        (240, 480, 720, 240, 240),
        (240, 240, 180, 240, 180),
        (2400, 480, 720, 480, 720),
        (0, 480, 720, 0, 0),
    ],
)
def test_fade_edges_applies_cosine_ramps_within_clip(
    length, attack, release, applied_attack, applied_release
):
    samples = np.ones(length, dtype=np.float32)

    actual = fade_edges(samples, attack / FS, release / FS)

    expected = np.ones(length)
    if applied_attack:
        expected[:applied_attack] = np.sin(np.linspace(0, np.pi / 2, applied_attack)) ** 2
    if applied_release:
        expected[-applied_release:] *= np.sin(np.linspace(np.pi / 2, 0, applied_release)) ** 2
    np.testing.assert_allclose(actual, expected, rtol=2e-7, atol=1e-10)
    np.testing.assert_array_equal(samples, np.ones_like(samples))
    assert actual.dtype == samples.dtype
    assert actual is not samples


@pytest.mark.parametrize("attack, release, gain", [(480, 0, 0), (0, 480, 1)])
def test_fade_edges_single_sample_uses_ramp_start(attack, release, gain):
    actual = fade_edges(np.ones(1), attack / FS, release / FS)

    np.testing.assert_array_equal(actual, [gain])
