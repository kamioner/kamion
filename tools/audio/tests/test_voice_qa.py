"""Regression coverage for the GPS voice QA report and its PNG index."""
import json
import sys
from pathlib import Path

import numpy as np
import pytest

from gps import voice_qa


@pytest.mark.parametrize("names", [("take.mp3", "take.wav"), ("take.wav", "take.mp3")])
def test_spectrogram_index_preserves_input_identity(tmp_path, monkeypatch, capsys, names):
    source = tmp_path / "takes"
    source.mkdir()
    files = [source / name for name in names]
    for path in files:
        path.touch()
    iterdir = Path.iterdir
    monkeypatch.setattr(Path, "iterdir", lambda path: iter(files) if path == source else iterdir(path))
    monkeypatch.setattr(voice_qa, "analyse", lambda path, chars: {"file": path.name})

    def render(path, output):
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_text(path.name, encoding="utf-8")

    monkeypatch.setattr(voice_qa, "spectrogram_png", render)
    monkeypatch.chdir(tmp_path)
    report = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", ["voice_qa.py", str(source), "--png", "plots", "--out-json", str(report)])

    assert voice_qa.main() == 0

    rows = json.loads(report.read_text(encoding="utf-8"))
    assert rows == [json.loads(line) for line in capsys.readouterr().out.splitlines()]
    assert [row["file"] for row in rows] == sorted(names)
    assert {output.name for output in (tmp_path / "plots").glob("*.png")} == {"take.mp3.png", "take.wav.png"}
    for row in rows:
        output = tmp_path / "plots" / f"{row['file']}.png"
        assert Path(row["spectrogram_png"]) == output
        assert output.read_text(encoding="utf-8") == row["file"]


def test_analysis_without_spectrogram_keeps_report_shape(tmp_path, monkeypatch, capsys):
    source = tmp_path / "take.wav"
    monkeypatch.setattr(voice_qa, "analyse", lambda path, chars: {"file": path.name})
    monkeypatch.setattr(sys, "argv", ["voice_qa.py", str(source)])

    assert voice_qa.main() == 0
    assert json.loads(capsys.readouterr().out) == {"file": "take.wav"}


@pytest.mark.parametrize("mixed", [False, True])
def test_silent_wav_is_skipped_and_fails_the_run(tmp_path, monkeypatch, capsys, mixed):
    source = tmp_path / "takes"
    source.mkdir()
    silent = source / "silence.wav"
    silent.touch()
    samples = np.arange(26460)
    if mixed:
        (source / "tone.wav").touch()
    signals = {
        "silence.wav": np.zeros_like(samples, dtype=float),
        "tone.wav": 0.25 * np.sin(2 * np.pi * 220 * samples / voice_qa.SR),
    }
    monkeypatch.setattr(voice_qa, "decode", lambda path: signals[path.name])
    chars = tmp_path / "chars.json"
    chars.write_text(json.dumps(dict.fromkeys(signals, 24)), encoding="utf-8")
    report = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source if mixed else silent),
        "--chars-json", str(chars), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1

    output = capsys.readouterr()
    assert output.err == "silence.wav: no measurable signal\n"
    rows = json.loads(report.read_text(encoding="utf-8"))
    assert rows == [json.loads(line) for line in output.out.splitlines()]
    assert [row["file"] for row in rows] == (["tone.wav"] if mixed else [])
    if mixed:
        assert rows[0]["centroid_hz"] == 220
        assert rows[0]["chars_per_s"] == 40
        assert np.isfinite(rows[0]["hf_above_8k_db"])
