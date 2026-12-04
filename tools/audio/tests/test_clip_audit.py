"""Exercise the loudness report with decoded PCM16 clips and a known target."""

import csv
import sys
import wave

import numpy as np
import pytest

import clip_audit


RATE = 48_000


@pytest.mark.parametrize("channels", [1, 2], ids=["mono", "stereo"])
@pytest.mark.parametrize(
    ("amplitude", "seconds", "window", "lufs_range"),
    [
        (0.0, 1.0, "silence", None),
        (0.0002, 1.0, "below_gate", None),
        (0.00055, 1.0, "400ms", (-69, -64)),
        (0.00055, 0.2, "short_estimate", (-69, -64)),
    ],
    ids=["silence", "below_gate", "quiet", "short_quiet"],
)
def test_loudness_csv(tmp_path, monkeypatch, channels, amplitude, seconds, window, lufs_range):
    audio = tmp_path / "Audio"
    clip = audio / "Voice/Gps/test.wav"
    clip.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    # Use actual PCM conversion, including quantization near the gate. Opposite
    # polarity in stereo also catches accidental averaging before measurement.
    time = np.arange(round(seconds * RATE)) / RATE
    tone = np.rint(amplitude * 32768 * np.sin(2 * np.pi * 1000 * time))
    samples = tone if channels == 1 else np.column_stack((tone, -tone))
    with wave.open(str(clip), "wb") as stream:
        stream.setparams((channels, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(samples.astype("<i2").tobytes())

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output)])
    clip_audit.main()
    with output.open(encoding="utf-8-sig", newline="") as stream:
        row, = csv.DictReader(stream)

    assert row["channels"] == str(channels)
    assert float(row["target_lufs"]) == -16
    assert row["loudness_window"] == window
    flags = row["flags"].split(";")
    if lufs_range is None:
        assert row["lufs_i"] == row["delta_lu"] == ""
        assert "lufs_low" not in flags and "lufs_high" not in flags
    else:
        lufs = float(row["lufs_i"])
        assert lufs_range[0] < lufs < lufs_range[1]
        assert float(row["delta_lu"]) == pytest.approx(lufs + 16, abs=1e-6)
        assert "lufs_low" in flags and "lufs_high" not in flags
