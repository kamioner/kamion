"""B-095: distinguish relative harmonic phases from a shift of the whole window."""

import numpy as np
import pytest

import el_analyze
import legacy_comb
from synth_helpers import FS


@pytest.mark.parametrize("seed", [1, 7, 42])
@pytest.mark.parametrize("dominant", [2, 1], ids=["second", "fundamental"])
def test_octave_across_window_starts(seed, dominant):
    f0 = 37.5
    starts = (0, 137, 509)  # Samples within one 1280-sample period.
    length = 6 * FS
    t = np.arange(length + max(starts)) / FS
    phases = np.random.default_rng(seed).uniform(-np.pi, np.pi, 24)
    signal = np.zeros_like(t)
    for k, phase in enumerate(phases, start=1):
        amplitude = 0.08 if k % 2 else 1 / k
        if k == dominant:
            amplitude = 3.0
        signal += amplitude * np.sin(2 * np.pi * k * f0 * t + phase)
    signal *= 0.7 / np.abs(signal).max()

    legacy_octaves = 0
    for start in starts:
        window = signal[start:start + length]
        current = el_analyze.comb_estimate(window, FS)["comb_f"]
        legacy = legacy_comb.comb_estimate(window, FS)["comb_f"]
        print(f"seed={seed} k={dominant} start={start} "
              f"current={current - f0:+.6f} Hz legacy={legacy - f0:+.6f} Hz")
        assert abs(current - f0) / f0 < 0.03, (start, current)
        if dominant == 1:
            assert abs(legacy - f0) / f0 < 0.03, (start, legacy)
        elif abs(legacy - 2 * f0) / (2 * f0) < 0.03:
            legacy_octaves += 1

    if dominant == 2:
        assert legacy_octaves > 0, "Signal did not reproduce the legacy octave error"
