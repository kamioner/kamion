import runpy
import sys
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf


SCRIPT = Path(__file__).resolve().parents[1] / "idle_spec.py"
FS = 48_000


@pytest.fixture
def tones(tmp_path):
    t = np.arange(FS) / FS
    wav = tmp_path / "tones.wav"
    sf.write(wav, np.concatenate([0.2 * np.sin(2 * np.pi * hz * t) for hz in (94, 141, 188)]), FS)
    return wav


def run_spec(monkeypatch, wav, output, *bounds):
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(wav), str(output), *bounds])
    runpy.run_path(str(SCRIPT), run_name="__main__")


@pytest.mark.parametrize(("bounds", "diagnosis"), [
    (("-1", "3"), "within the WAV"),
    (("2", "4"), "within the WAV"),
    (("2",), "both"),
    (("2", "3", "4"), "both"),
    (("3", "2"), "within the WAV"),
    (("2", "2"), "within the WAV"),
    (("nan", "3"), "finite"),
    (("2", "inf"), "finite"),
    (("0", "0.00001"), "0 samples"),
    (("0.25", "0.26"), "480 samples; spectrogram requires at least 7713 samples"),
])
def test_invalid_or_short_range_exits_without_png(
    tmp_path, monkeypatch, capsys, tones, bounds, diagnosis
):
    output = tmp_path / "spectrum.png"
    with pytest.raises(SystemExit) as exc:
        run_spec(monkeypatch, tones, output, *bounds)

    assert exc.value.code == 2
    assert diagnosis in capsys.readouterr().err
    assert not output.exists()


def test_range_ending_at_eof_matches_standalone_last_second(tmp_path, monkeypatch, tones):
    full = tmp_path / "full.png"
    segment = tmp_path / "segment.png"
    reference = tmp_path / "reference.png"
    last_second = tmp_path / "last-second.wav"
    samples, _ = sf.read(tones, dtype="int16", start=2 * FS)
    sf.write(last_second, samples, FS)

    run_spec(monkeypatch, tones, full)
    run_spec(monkeypatch, tones, segment, "2", "3")
    run_spec(monkeypatch, last_second, reference)

    assert full.read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
    assert segment.read_bytes() != full.read_bytes()
    assert segment.read_bytes() == reference.read_bytes()


@pytest.mark.parametrize("length", [7713, 7722])
def test_short_supported_wav_matches_its_explicit_full_range(tmp_path, monkeypatch, length):
    wav = tmp_path / "short.wav"
    t = np.arange(length) / FS
    sf.write(wav, 0.2 * np.sin(2 * np.pi * 188 * t), FS)
    full = tmp_path / "full.png"
    segment = tmp_path / "segment.png"

    run_spec(monkeypatch, wav, full)
    run_spec(monkeypatch, wav, segment, "0", str(length / FS))

    assert segment.read_bytes() == full.read_bytes()
