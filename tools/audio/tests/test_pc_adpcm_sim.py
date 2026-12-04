"""B-369: a mixed ADPCM report is readable as strict JSON."""

import json
import math
import sys

import numpy as np
import soundfile as sf

import pc_adpcm_sim


def reject_non_json_constant(value):
    raise ValueError(f"Invalid JSON constant: {value}")


def test_silence_and_tones_in_full_report(tmp_path, monkeypatch, capsys):
    rate = 48000
    silence = tmp_path / "silence.wav"
    tone = tmp_path / "tone.wav"
    low_rate_tone = tmp_path / "low_rate_tone.wav"
    sf.write(silence, np.zeros(rate), rate, subtype="PCM_16")
    sf.write(tone, 0.25 * np.sin(2 * np.pi * 6000 * np.arange(rate) / rate), rate, subtype="PCM_16")
    low_rate = 8000
    sf.write(low_rate_tone, 0.25 * np.sin(2 * np.pi * 1000 * np.arange(low_rate) / low_rate),
             low_rate, subtype="PCM_16")
    out = tmp_path / "report"
    monkeypatch.setattr(pc_adpcm_sim, "ROOT", tmp_path)
    monkeypatch.setattr(pc_adpcm_sim, "CLIPS", {
        "cisza PCM16 (48 kHz)": silence,
        "ton 6 kHz (48 kHz)": tone,
        "ton 1 kHz (8 kHz)": low_rate_tone,
        "brak pliku": None,
    })
    monkeypatch.setattr(sys, "argv", ["pc_adpcm_sim.py", str(out)])

    assert pc_adpcm_sim.main() == 0

    report = json.loads((out / "adpcm_sim.json").read_text(encoding="utf-8"),
                        parse_constant=reject_non_json_constant)
    assert json.loads(capsys.readouterr().out, parse_constant=reject_non_json_constant) == report
    clips = report["clips"]
    assert clips["cisza PCM16 (48 kHz)"]["snr_db"] is None
    assert clips["cisza PCM16 (48 kHz)"]["snr_above_4k_db"] is None
    tone_metrics = clips["ton 6 kHz (48 kHz)"]
    for measurement in (tone_metrics["snr_db"], tone_metrics["snr_above_4k_db"],
                        clips["ton 1 kHz (8 kHz)"]["snr_db"]):
        assert isinstance(measurement, (int, float)) and math.isfinite(measurement)
    assert clips["ton 1 kHz (8 kHz)"]["snr_above_4k_db"] is None
    assert clips["brak pliku"] == "missing"
    assert (out / "adpcm_sim_spectra.png").is_file()
