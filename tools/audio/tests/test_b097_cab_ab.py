"""Synthetic controls for the OD-043 measurements, independent of imported WAVs."""
import numpy as np
import pytest

from b097_cab_ab import DURATION, FS, coast_rpm, coast_windows, fixed_metrics


@pytest.mark.parametrize(("fundamental", "octave_low"), [(90.0, False), (45.0, True)])
def test_unloaded_1800_rpm_distinguishes_octave_from_firing_line(fundamental, octave_low):
    t = np.arange(FS) / FS
    audio = 0.1 * np.sin(2 * np.pi * fundamental * t) + 0.04 * np.sin(2 * np.pi * 90 * t)

    measured = fixed_metrics(audio, 1800, 1800)

    assert measured["firing_hz"] == 90
    assert measured["yin_hz"] == pytest.approx(fundamental, abs=1)
    assert measured["line_db"] > 8  # the line at 90 Hz alone would approve both loops
    assert measured["half_octave_candidate"] is octave_low
    assert measured["octave_low"] is octave_low


def test_descent_detects_line_loss_while_audio_level_stays_comparable():
    t = np.arange(int(DURATION * FS)) / FS
    phase = 2 * np.pi * np.cumsum(coast_rpm(t) / (20 * FS))
    noise = np.random.default_rng(42).standard_normal(len(t))
    healthy = 0.06 * np.sin(phase) + 0.01 * noise
    broken = np.where((t >= 5) & (t < 7), 0.06 * np.sin(phase / 2) + 0.01 * noise, healthy)

    intact = coast_windows(healthy)
    measured = coast_windows(broken)

    assert coast_rpm(0) == 2100 and coast_rpm(DURATION) == 1500
    assert all(not row["line_loss"] for row in intact)
    flagged = [row for row in measured if row["line_loss"]]
    assert flagged
    assert all(4.75 <= row["time_s"] <= 7.25 for row in flagged)
    clean_center = next(row for row in intact if row["time_s"] == 6)
    broken_center = next(row for row in flagged if row["time_s"] == 6)
    assert broken_center["rms_dbfs"] == pytest.approx(clean_center["rms_dbfs"], abs=0.5)
