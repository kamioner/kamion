"""Strict JSON, partial reports and mono PCM16 WAV input in the ADPCM simulation."""

import json
import math
import struct
import sys
import wave

import numpy as np
import pytest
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
    sf.write(tone, 0.25 * np.sin(2 * np.pi * 6000 * np.arange(rate) / rate), rate,
             format="WAVEX", subtype="PCM_16")
    wavex = bytearray(tone.read_bytes())
    wavex[12:12] = b"JUNK" + struct.pack("<I", 3) + b"abc\0"
    wavex.extend(b"JUNK" + struct.pack("<I", 3) + b"xyz\0")
    struct.pack_into("<I", wavex, 4, len(wavex) - 8)
    tone.write_bytes(wavex)
    low_rate = 8000
    sf.write(low_rate_tone, 0.25 * np.sin(2 * np.pi * 1000 * np.arange(low_rate) / low_rate),
             low_rate, subtype="PCM_16")
    out = tmp_path / "report"
    monkeypatch.setattr(pc_adpcm_sim, "ROOT", tmp_path)
    monkeypatch.setattr(pc_adpcm_sim, "CLIPS", {
        "cisza PCM16 (48 kHz)": silence,
        "ton 6 kHz (48 kHz)": tone,
        "ton 1 kHz (8 kHz)": low_rate_tone,
        "brak pliku": tmp_path / "missing.wav",
        "brak dopasowania": None,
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
    assert clips["brak dopasowania"] == "missing"
    assert (out / "adpcm_sim_spectra.png").is_file()


@pytest.mark.parametrize("invalid", [
    "zero-frames", "decoder-error", "stereo-left", "stereo-right", "dual-mono",
    "PCM_24", "FLOAT", "AIFF",
    "truncated-riff", "truncated-data", "truncated-one-byte",
    "trailing-chunk-overrun", "trailing-chunk-header", "trailing-chunk-pad",
])
def test_invalid_wav_replaces_previous_report(tmp_path, monkeypatch, capsys, invalid):
    replaced = tmp_path / "replaced.wav"
    valid = tmp_path / "valid.wav"
    rate = 48000
    tone = 0.25 * np.sin(2 * np.pi * 6000 * np.arange(4096) / rate)
    for path in (replaced, valid):
        sf.write(path, tone, rate, subtype="PCM_16")
    out = tmp_path / "report"
    monkeypatch.setattr(pc_adpcm_sim, "ROOT", tmp_path)
    monkeypatch.setattr(pc_adpcm_sim, "CLIPS", {"podmieniony klip": replaced, "poprawny klip": valid})
    monkeypatch.setattr(sys, "argv", ["pc_adpcm_sim.py", str(out)])

    assert pc_adpcm_sim.main() == 0
    control = json.loads(capsys.readouterr().out, parse_constant=reject_non_json_constant)
    spectrum = out / "adpcm_sim_spectra.png"
    previous_png = spectrum.read_bytes()
    if invalid == "zero-frames":
        with wave.open(str(replaced), "wb") as stream:
            stream.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        expected_error = "0 ramek"
    elif invalid == "decoder-error":
        replaced.write_bytes(b"fixture without a WAV header\n")
        expected_error = None
    elif invalid in {"PCM_24", "FLOAT"}:
        source, _ = sf.read(valid, dtype="float64")
        sf.write(replaced, source, rate, subtype=invalid)
        np.testing.assert_array_equal(sf.read(replaced, dtype="float64")[0], source)
        expected_error = f"WAV / {invalid}"
    elif invalid == "AIFF":
        sf.write(replaced, tone, rate, format="AIFF", subtype="PCM_16")
        expected_error = "AIFF / PCM_16"
    elif invalid.startswith("trailing-chunk-"):
        tail, expected_error = {
            "trailing-chunk-overrun": (
                struct.pack("<4sI", b"JUNK", 64) + b"abcd",
                "JUNK chunk declares 64 bytes, 4 bytes available in RIFF",
            ),
            "trailing-chunk-header": (b"JUNK\0", "chunk header requires 8 bytes, 5 bytes available"),
            "trailing-chunk-pad": (
                struct.pack("<4sI", b"JUNK", 3) + b"abc",
                "JUNK chunk declares 3 bytes and requires a pad byte",
            ),
        }[invalid]
        wav = bytearray(replaced.read_bytes() + tail)
        struct.pack_into("<I", wav, 4, len(wav) - 8)
        replaced.write_bytes(wav)
    elif invalid.startswith("truncated-"):
        full = replaced.read_bytes()
        assert full[36:40] == b"data"
        removed = 1 if invalid == "truncated-one-byte" else 4096
        prefix = bytearray(full[:-removed])
        if invalid == "truncated-data":
            struct.pack_into("<I", prefix, 4, len(prefix) - 8)
        replaced.write_bytes(prefix)
        declared_data = len(full) - 44
        actual_data = len(prefix) - 44
        expected_error = f"data chunk declares {declared_data} bytes, {actual_data} bytes available"
        if invalid != "truncated-data":
            expected_riff_error = f"RIFF declares {len(full)} bytes including its header, file has {len(prefix)} bytes"
    else:
        silence = np.zeros_like(tone)
        stereo = {
            "stereo-left": (tone, silence),
            "stereo-right": (silence, tone),
            "dual-mono": (tone, tone),
        }
        sf.write(replaced, np.column_stack(stereo[invalid]), rate, subtype="PCM_16")
        expected_error = "wykryto 2 kanałów"

    assert pc_adpcm_sim.main() == 1
    captured = capsys.readouterr()
    report = json.loads((out / "adpcm_sim.json").read_text(encoding="utf-8"),
                        parse_constant=reject_non_json_constant)
    assert json.loads(captured.out, parse_constant=reject_non_json_constant) == report
    failed = report["clips"]["podmieniony klip"]
    assert failed["status"] == "invalid"
    assert failed["file"] == replaced.name
    assert failed["error"]
    assert "snr_db" not in failed
    if expected_error is not None:
        assert expected_error in failed["error"]
    if invalid in {"truncated-riff", "truncated-one-byte"}:
        assert expected_riff_error in failed["error"]
    assert "podmieniony klip" in captured.err
    assert str(replaced) in captured.err
    assert failed["error"] in captured.err
    assert "Traceback" not in captured.err
    assert report["clips"]["poprawny klip"] == control["clips"]["poprawny klip"]
    assert spectrum.read_bytes() != previous_png
