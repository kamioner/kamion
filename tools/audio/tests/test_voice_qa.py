"""Regression coverage for the GPS voice QA report and its PNG index."""
import json
import sys
from pathlib import Path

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
