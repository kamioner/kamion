"""Offline tests for the ElevenLabs bank verifier."""

import json
import sys

import numpy as np
import pytest
import soundfile as sf


@pytest.mark.parametrize("second_rate", [48000, 44100])
def test_timbre_only_assigns_tone_to_same_band(tmp_path, monkeypatch, capsys, second_rate):
    monkeypatch.syspath_prepend("tools/audio")
    import el_verify

    clips = []
    for perspective in ("ext", "cab"):
        for layer in ("off", "on"):
            for rpm in (600, 900, 1200, 1500, 1800, 2100):
                fs = second_rate if rpm == 900 else 48000
                path = f"{perspective}_{layer}_{rpm}.wav"
                tone = 0.1 * np.sin(2 * np.pi * 1080 * np.arange(fs) / fs)
                sf.write(tmp_path / path, tone, fs, subtype="PCM_16")
                clips.append(dict(kind="engine", perspective=perspective, layer=layer,
                                  rpm=rpm, file=path, source="synthetic"))

    manifest = tmp_path / el_verify.MAN.relative_to(el_verify.ROOT)
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps({"clips": clips}), encoding="utf-8")
    measured = []
    band_levels = el_verify.band_levels

    def record_peak_band(samples, fs, *, clip):
        levels = band_levels(samples, fs, clip=clip)
        measured.append(int(np.argmax(levels)))
        return levels

    monkeypatch.setattr(el_verify, "band_levels", record_peak_band)
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(tmp_path), "--timbre-only"])

    assert el_verify.main() == 0
    # 1080 Hz is below the 1122 Hz upper edge of the 1000 Hz band (index 13).
    assert measured == [13] * len(clips)
    if second_rate == 48000:
        report = json.loads(capsys.readouterr().out.split(": ", 1)[1])
        assert report["ext_on"]["steps_db"] == [0.0] * 5
