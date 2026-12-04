"""Regression coverage for splitting offline GPS takes (B-304)."""
import sys
from subprocess import CalledProcessError

import numpy as np
import pytest

from gps import process_pack
from gps.split_take import FRAME_S, speech_segments


SR = process_pack.SR
FRAME = int(FRAME_S * SR)


def voiced_signal(samples):
    """Two harmonics with a changing envelope, without a recorded voice."""
    t = np.arange(samples) / SR
    envelope = 0.6 + 0.3 * np.sin(2 * np.pi * 4 * t)
    return envelope * (0.25 * np.sin(2 * np.pi * 200 * t) + 0.10 * np.sin(2 * np.pi * 400 * t))


@pytest.mark.parametrize("samples", [0, FRAME // 2, 2 * SR])
def test_silence_has_no_segments(samples):
    assert speech_segments(np.zeros(samples), SR) == []


def test_voiced_input_shorter_than_a_frame():
    signal = voiced_signal(FRAME // 2)
    assert speech_segments(signal, SR) == [(0, len(signal))]


def test_two_sentences_with_active_partial_frame():
    first = voiced_signal(SR // 2)
    second = voiced_signal(SR // 2 + FRAME // 2)
    lead = np.zeros(2 * FRAME)
    gap = np.zeros(SR)
    signal = np.concatenate((lead, first, gap, second))
    start_second = len(lead) + len(first) + len(gap)
    assert speech_segments(signal, SR) == [
        (len(lead), len(lead) + len(first)),
        (start_second, len(signal)),
    ]


def test_inactive_partial_frame_does_not_extend_segment():
    signal = np.concatenate((voiced_signal(SR // 2), np.zeros(FRAME // 2)))
    assert speech_segments(signal, SR) == [(0, SR // 2)]


@pytest.mark.parametrize(("samples", "reason"), [
    (0, "no audio samples"),
    (2 * SR, "no speech segments"),
    (None, "could not decode"),
])
@pytest.mark.parametrize("override", [False, True], ids=["batch", "override"])
def test_pack_reports_unusable_take(tmp_path, monkeypatch, capsys, samples, reason, override):
    source = "input.wav"
    monkeypatch.setattr(sys, "argv", ["process_pack", "--raw", str(tmp_path)])
    monkeypatch.setattr(process_pack, "PACK", {1: [(1, "Prosto.")]})
    monkeypatch.setattr(process_pack, "TAKES", {} if override else {1: (source, "synthetic")})
    monkeypatch.setattr(process_pack, "TAKE_OVERRIDES",
                        {"GPS_B01_01": (source, "synthetic", 0, 1)} if override else {})
    out = tmp_path / "Gps"
    manifest = tmp_path / "gps_manifest.json"
    manifest.write_text('{"clips": []}\n', encoding="utf-8")
    monkeypatch.setattr(process_pack, "OUT_DIR", out)
    monkeypatch.setattr(process_pack, "MANIFEST", manifest)

    def decode(path):
        assert path == tmp_path / source
        if samples is None:
            raise CalledProcessError(1, ["ffmpeg"])
        return np.zeros(samples)

    monkeypatch.setattr(process_pack, "decode", decode)
    assert process_pack.main() == 1
    diagnostic = capsys.readouterr().out
    assert source in diagnostic and reason in diagnostic
    assert list(out.glob("*.wav")) == []
    assert manifest.read_text(encoding="utf-8") == '{"clips": []}\n'
