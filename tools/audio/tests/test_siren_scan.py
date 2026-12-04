import numpy as np
import pytest

import siren_scan


PERIOD_S = 3.0


def modulated_tone(duration_s):
    samples = np.arange(duration_s * siren_scan.FS) / siren_scan.FS
    envelope = 0.55 + 0.4 * np.cos(2 * np.pi * samples / PERIOD_S)
    noise = np.random.default_rng(388).normal(0, 0.015, samples.size)
    return envelope * np.sin(2 * np.pi * 600 * samples) + noise


@pytest.mark.parametrize(
    ("peak_frame", "expected_s"),
    [(29, None), (30, 1.5), (60, 3.0), (160, 8.0), (161, None)],
)
def test_search_window_and_reported_period_follow_stft_clock(monkeypatch, peak_frame, expected_s):
    stft = siren_scan.signal.stft

    def observe_stft(*args, **kwargs):
        frequency, time, spectrum = stft(*args, **kwargs)
        assert time[peak_frame] - time[0] == pytest.approx(peak_frame * 0.05)
        return frequency, time, spectrum

    def controlled_acf(_spectrum, length):
        acf = np.zeros(length)
        acf[0], acf[peak_frame] = 1, 0.9
        return acf

    monkeypatch.setattr(siren_scan.signal, "stft", observe_stft)
    monkeypatch.setattr(siren_scan.np.fft, "irfft", controlled_acf)
    result = siren_scan.scan(modulated_tone(18))
    if expected_s is None:
        assert result["env_acf"] == 0
    else:
        assert result["env_acf"] == pytest.approx(0.9)
        assert result["env_period_s"] == pytest.approx(expected_s)


@pytest.mark.parametrize(("duration_s", "expected_s"), [(2, 0), (3, 1.5)])
def test_search_window_stops_at_half_the_circular_track(monkeypatch, duration_s, expected_s):
    def controlled_acf(_spectrum, length):
        acf = np.zeros(length)
        acf[0], acf[length // 2], acf[length // 2 + 1] = 1, 0.6, 0.9
        return acf

    monkeypatch.setattr(siren_scan.np.fft, "irfft", controlled_acf)
    result = siren_scan.scan(modulated_tone(duration_s))
    assert result["env_period_s"] == pytest.approx(expected_s)
    assert result["env_acf"] == pytest.approx(0.6 if expected_s else 0)


def test_detects_tone_modulated_by_sample_clock():
    # Half of this track contains one full period but excludes its second multiple.
    result = siren_scan.scan(modulated_tone(9))
    assert result["env_period_s"] == pytest.approx(PERIOD_S, abs=0.05)
    assert result["env_acf"] > 0.45
    assert result["tonal_share"] > 0.3


def test_silence_has_no_tonal_period():
    result = siren_scan.scan(np.zeros(4 * siren_scan.FS))
    assert result["tonal_share"] == result["env_acf"] == result["env_period_s"] == 0
