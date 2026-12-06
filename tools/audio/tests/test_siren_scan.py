import json

import numpy as np
import pytest
import soundfile as sf

import siren_scan


PERIOD_S = 3.0


def modulated_tone(duration_s, rate=siren_scan.FS):
    samples = np.arange(round(duration_s * rate)) / rate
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


@pytest.mark.parametrize(("synth_rate", "el_rate"), [(48000, 44100), (44100, 48000)])
def test_reports_frequency_and_period_for_both_banks(tmp_path, monkeypatch, synth_rate, el_rate):
    synth = tmp_path / "art-source/audio/generated/manifest.json"
    el = tmp_path / "game/Assets/_Project/Audio/ElevenLabs/el_manifest.json"
    for manifest, name, rate in ((synth, "synth_loop", synth_rate), (el, "el_tone", el_rate)):
        manifest.parent.mkdir(parents=True)
        wav = tmp_path / f"{name}.wav"
        sf.write(wav, modulated_tone(9, rate), rate)
        manifest.write_text(json.dumps({"sfx": [{"name": name, "file": wav.name, "loop": True}]}),
                            encoding="utf-8")
    sf.write(tmp_path / "short.wav", modulated_tone(1.9, 44100), 44100)
    el.write_text(json.dumps({"sfx": [
        {"name": "el_tone", "file": "el_tone.wav", "loop": True},
        {"name": "el_short", "file": "short.wav", "loop": True},
    ]}), encoding="utf-8")
    monkeypatch.setattr(siren_scan, "MAIN", tmp_path)
    monkeypatch.setattr(siren_scan, "ROOT", tmp_path)

    scan = siren_scan.scan
    lengths = []

    def observe_scan(samples):
        lengths.append(len(samples))
        return scan(samples)

    monkeypatch.setattr(siren_scan, "scan", observe_scan)
    siren_scan.main()

    report = tmp_path / "artifacts/audio-fx/siren_scan.txt"
    synth_row, el_row, short_row = report.read_text(encoding="utf-8").splitlines()
    for row, bank_and_name in ((synth_row, ["synth", "synth_loop"]), (el_row, ["el", "el_tone"])):
        fields = row.split()
        assert fields[:3] == ["SIREN?", *bank_and_name]
        assert float(fields[6]) == pytest.approx(600, abs=siren_scan.FS / 4096 + 0.5)
        assert float(fields[-2]) == pytest.approx(PERIOD_S, abs=0.05)
    assert "el_short" in short_row
    # 1.9 s becomes three copies to prepare the short loop, then two wraps for analysis.
    assert lengths == [9 * 48000 * 2, 9 * 48000 * 2, 91200 * 3 * 2]
