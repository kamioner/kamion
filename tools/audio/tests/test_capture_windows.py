"""B-307: validate WAV measurement windows before producing reports."""

import json
import sys

import numpy as np
import pytest
import soundfile as sf

import lufs_calibrate
import pc_capture


RATE = 48_000


def write_wave(path, frames):
    tone = 0.125 * np.sin(2 * np.pi * 997 * np.arange(frames) / RATE)
    sf.write(path, tone, RATE, subtype="FLOAT")
    return path


@pytest.fixture
def capture(tmp_path):
    return write_wave(tmp_path / "capture.wav", 4 * RATE)


@pytest.mark.parametrize("tool", [pc_capture, lufs_calibrate])
@pytest.mark.parametrize("spec", [
    "cab:-1:4", "cab:2:2", "cab:3:2", "cab:6:8", "cab:3:5", "cab:0:4.00000001",
    "cab:nan:2", "cab:1:inf", "cab:0:0.000001", "cab:0",
])
def test_invalid_window_has_diagnostic_and_no_output(tool, spec, capture, tmp_path, monkeypatch, capsys):
    out = tmp_path / "out"
    args = [str(capture), str(out), "--seg", "valid:0:4"] if tool is pc_capture else [
        str(capture), "--out", str(out), "--current-db", "0",
    ]
    monkeypatch.setattr(sys, "argv", [tool.__name__, *args, "--seg", spec])
    monkeypatch.setattr(pc_capture, "measure", lambda *_: pytest.fail("measured an invalid request"))

    with pytest.raises(SystemExit) as exc:
        tool.main()

    assert exc.value.code == 2
    diagnostic = capsys.readouterr().err
    assert "cab" in diagnostic
    if spec != "cab:0":
        assert capture.name in diagnostic
    if spec == "cab:0:4.00000001":
        assert "[0.0, 4.00000001) s" in diagnostic
    assert not out.exists()


def test_calibration_checks_every_capture(capture, tmp_path, monkeypatch, capsys):
    shorter = write_wave(tmp_path / "short.wav", 2 * RATE)
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(capture), str(shorter), "--seg", "cab:0:4", "--current-db", "0", "--out", str(out),
    ])
    monkeypatch.setattr(pc_capture, "measure", lambda *_: pytest.fail("measured an invalid programme"))

    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()

    assert exc.value.code == 2
    assert f"{shorter}: segment 'cab' [0.0, 4.0) s" in capsys.readouterr().err
    assert not out.exists()


def test_valid_full_capture(capture, tmp_path, monkeypatch):
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", ["pc_capture", str(capture), str(out), "--seg", "cab:0:4"])

    assert pc_capture.main() == 0

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"))
    assert report["segments"]["cab"] == report["whole"]
    assert report["whole"]["seconds"] == 4.0
    assert (out / "capture_spectrogram.png").is_file()


def test_calibration_uses_same_frames_for_independent_measurement(capture, tmp_path, monkeypatch):
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(capture), "--seg", "cab:0.0001:4", "--current-db", "0", "--out", str(out),
    ])
    calls = []
    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", lambda *args: calls.append(args))

    assert lufs_calibrate.main() == 1

    report = json.loads((out / "calib_calib.json").read_text(encoding="utf-8"))
    audio, _ = sf.read(capture, always_2d=True)
    assert report["bs1770"] == pc_capture.measure(audio[4:], RATE, round_true_peak=False)
    assert calls == [(capture, 4, 4 * RATE)]


def test_short_capture_includes_last_frame(tmp_path, monkeypatch):
    wav = write_wave(tmp_path / "short.wav", 27)
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", ["pc_capture", str(wav), str(out)])

    assert pc_capture.segment_frames(("all", 0.0, 27 / RATE), wav, 27, RATE) == (0, 27)
    assert pc_capture.main() == 0

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"))
    assert report["segments"]["all"] == report["whole"]
    assert (out / "capture_spectrogram.png").is_file()
