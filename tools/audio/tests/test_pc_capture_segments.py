"""B-308: each named capture window stays distinct in the CLI report."""

import json
import sys

import numpy as np
import pytest
import soundfile as sf

import pc_capture


@pytest.fixture
def capture(tmp_path):
    rate = 48000
    time = np.arange(4 * rate) / rate
    tone = np.where(time < 1, 0.1, 0.2) * np.sin(2 * np.pi * 997 * time)
    samples = tone[:, None]
    wav = tmp_path / "capture.wav"
    sf.write(wav, samples, rate, subtype="DOUBLE")
    return wav, samples, rate


def test_duplicate_segment_name_is_rejected_without_output(capture, tmp_path, monkeypatch, capsys):
    wav, _, _ = capture
    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", [
        "pc_capture.py", str(wav), str(out), "--seg", "cab:0:1",
        "--seg", "chase:1:2", "--seg", "cab:1:4",
    ])

    with pytest.raises(SystemExit) as exc:
        pc_capture.main()

    assert exc.value.code == 2
    assert "duplicate --seg name 'cab'" in capsys.readouterr().err
    assert not out.exists()


def test_unique_segment_names_keep_order_and_metrics(capture, tmp_path, monkeypatch):
    wav, samples, rate = capture
    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", [
        "pc_capture.py", str(wav), str(out), "--seg", "z_cab:0:1", "--seg", "a_chase:1:4",
    ])

    assert pc_capture.main() == 0

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"))
    assert list(report["segments"]) == ["z_cab", "a_chase"]
    assert report["segments"]["z_cab"] == pc_capture.measure(samples[:rate], rate)
    assert report["segments"]["a_chase"] == pc_capture.measure(samples[rate:], rate)
    assert (out / "capture_spectrogram.png").is_file()
