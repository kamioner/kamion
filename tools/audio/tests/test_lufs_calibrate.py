"""ADR 0313: cab loudness calibration decision (lufs_calibrate.plan) and BS.1770 level of a known signal."""
import json
import sys

import numpy as np
import pytest
import soundfile as sf

import lufs_calibrate
import pc_capture


@pytest.mark.parametrize("gain_args", [
    ["--current-db", "99"],
    ["--current-db", "-12.01"],
    ["--current-db", "12.01"],
    ["--current-db", "NaN"],
    ["--current-db", "inf"],
    ["--current-db", "-inf"],
    ["--current-db=-inf"],
])
def test_cli_refuses_invalid_current_gain(gain_args, tmp_path, monkeypatch, capsys):
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(tmp_path / "missing.wav"), "--seg", "cab:0:2", "--out", str(out), *gain_args,
    ])

    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()

    captured = capsys.readouterr()
    assert exc.value.code == 2
    assert "--current-db" in captured.err
    assert "[-12, +12]" in captured.err
    assert not captured.out
    assert not out.exists()


@pytest.mark.parametrize("option", ["--target", "--tol", "--ceiling"])
@pytest.mark.parametrize("value", ["nan", "inf", "-inf"])
def test_cli_refuses_nonfinite_thresholds(option, value, tmp_path, monkeypatch, capsys):
    assert_invalid_threshold(option, value, "finite", tmp_path, monkeypatch, capsys)


def test_cli_refuses_negative_tolerance(tmp_path, monkeypatch, capsys):
    assert_invalid_threshold("--tol", "-1", "non-negative", tmp_path, monkeypatch, capsys)


def assert_invalid_threshold(option, value, reason, tmp_path, monkeypatch, capsys):
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(tmp_path / "missing.wav"), "--seg", "cab:0:2", "--current-db", "0",
        "--out", str(out), f"{option}={value}",
    ])

    def unexpected_read(*args, **kwargs):
        pytest.fail("WAV read before threshold validation")

    monkeypatch.setattr(lufs_calibrate.sf, "read", unexpected_read)

    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()

    captured = capsys.readouterr()
    assert exc.value.code == 2
    message = captured.err.splitlines()[-1]
    assert f"{option} must be" in message
    assert reason in message
    assert not captured.out
    assert not out.exists()

    out.mkdir()
    report = out / "calib_calib.json"
    original = b'{"previous": true}\n'
    report.write_bytes(original)
    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()
    assert exc.value.code == 2
    assert report.read_bytes() == original


@pytest.mark.parametrize(("gain", "threshold_args"), [
    (-12, []), (0, []), (12, []), (0, ["--tol=0", "--target=-17.9"]),
])
def test_cli_accepts_current_gain_at_target(gain, threshold_args, tmp_path, monkeypatch):
    fs = 48000
    t = np.arange(fs * 2) / fs
    tone = 0.18 * np.sin(2 * np.pi * 997 * t)
    wav = tmp_path / "cab.wav"
    sf.write(wav, tone, fs)
    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", lambda *args: None)
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(wav), "--seg", "cab:0:2", "--out", str(tmp_path), "--current-db", str(gain),
        *threshold_args,
    ])

    assert lufs_calibrate.main() == 0
    report = json.loads((tmp_path / "calib_calib.json").read_text(encoding="utf-8"))
    assert report["plan"]["new_gain_db"] == gain


@pytest.mark.parametrize(("rate", "frames", "parts", "minimum"), [
    (48000, 19199, 1, 19200),
    (48000, 9600, 1, 19200),
    (48000, 4800, 2, 19200),
    (48000, 19200, 1, 19200),
    (48000, 9600, 2, 19200),
    (44100, 17639, 1, 17640),
    (44100, 17640, 1, 17640),
])
def test_cli_requires_full_loudness_block_after_trimming(
    rate, frames, parts, minimum, tmp_path, monkeypatch, capsys,
):
    wavefiles = []
    start = rate // 10
    for index in range(parts):
        wav = tmp_path / f"part-{index}.wav"
        # A long capture with a short selected window and phase continuity across windows.
        t = (np.arange(rate) - start + index * frames) / rate
        sf.write(wav, 0.18 * np.sin(2 * np.pi * 997 * t), rate, subtype="FLOAT")
        wavefiles.append(str(wav))
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", *wavefiles, "--seg", f"cab:{start / rate}:{(start + frames + 0.5) / rate}",
        "--current-db", "0", "--out", str(out),
    ])
    report = out / "calib_calib.json"
    programme_frames = frames * parts

    if programme_frames >= minimum:
        monkeypatch.setattr(lufs_calibrate.shutil, "which", lambda name: None)
        assert lufs_calibrate.main() == 0
        result = json.loads(report.read_bytes())
        assert result["bs1770"]["lufs_integrated"] == pytest.approx(-17.90, abs=0.01)
        assert result["plan"]["new_gain_db"] == 0
        assert result["ffmpeg_ebur128"] is None
        return

    def unexpected_measure(*args, **kwargs):
        pytest.fail("Loudness measured before programme length validation")

    monkeypatch.setattr(lufs_calibrate.pc_capture, "measure", unexpected_measure)
    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", unexpected_measure)
    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()
    assert exc.value.code == 2
    captured = capsys.readouterr()
    assert f"{programme_frames} frames" in captured.err
    assert f"{minimum} frames" in captured.err
    assert "400 ms" in captured.err
    assert not captured.out
    assert not out.exists()

    out.mkdir()
    previous = b'{"previous": true}\n'
    report.write_bytes(previous)
    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()
    assert exc.value.code == 2
    assert report.read_bytes() == previous


@pytest.mark.parametrize(("amplitudes", "target"), [
    ((0.0,), -18),
    ((0.0,), -99),
    ((0.00018,), -90),
    ((0.0, 0.00018), -18),
])
def test_cli_refuses_programme_below_absolute_gate(amplitudes, target, tmp_path, monkeypatch, capsys):
    fs = 48000
    tone = np.sin(2 * np.pi * 997 * np.arange(2 * fs) / fs)
    wavefiles = []
    for index, amplitude in enumerate(amplitudes):
        wav = tmp_path / f"part-{index}.wav"
        sf.write(wav, tone * amplitude, fs, subtype="FLOAT")
        wavefiles.append(str(wav))
    out = tmp_path / "out"
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", *wavefiles, "--seg", "cab:0:2", "--current-db", "0",
        "--target", str(target), "--out", str(out),
    ])

    def unexpected_call(*args, **kwargs):
        pytest.fail("A programme below the gate must be rejected before FFmpeg and gain planning")

    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", unexpected_call)
    monkeypatch.setattr(lufs_calibrate, "plan", unexpected_call)

    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()
    assert exc.value.code == 2
    captured = capsys.readouterr()
    assert "absolute loudness gate" in captured.err
    assert not captured.out
    assert not out.exists()

    out.mkdir()
    report = out / "calib_calib.json"
    previous = b'{"previous": true}\n'
    report.write_bytes(previous)
    with pytest.raises(SystemExit) as exc:
        lufs_calibrate.main()
    assert exc.value.code == 2
    assert report.read_bytes() == previous


@pytest.mark.parametrize("ffmpeg_fails", [False, True])
def test_cli_preserves_existing_wav_and_cleans_up_programme(ffmpeg_fails, tmp_path, monkeypatch):
    fs = 48000
    t = np.arange(fs * 2) / fs
    first_wav = tmp_path / "kabina_concat.wav"
    second_wav = tmp_path / "second.wav"
    sf.write(first_wav, 0.18 * np.sin(2 * np.pi * 997 * t), fs, subtype="FLOAT")
    sf.write(second_wav, 0.18 * np.sin(2 * np.pi * 701 * t), fs, subtype="FLOAT")
    inputs = [first_wav, second_wav]
    original = [wav.read_bytes() for wav in inputs]
    programme_paths = []

    def ffmpeg(wav, first, stop):
        programme_paths.append(wav)
        assert wav not in inputs
        assert (first, stop) == (0, len(t) * 2)
        assert sf.info(wav).subtype == "FLOAT"
        if ffmpeg_fails:
            raise OSError("FFmpeg failed to start")
        return None

    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", ffmpeg)
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(first_wav), str(second_wav), "--seg", "cab:0:2",
        "--current-db", "0", "--out", str(tmp_path), "--label", "kabina",
    ])

    report_path = tmp_path / "kabina_calib.json"
    if ffmpeg_fails:
        with pytest.raises(OSError, match="FFmpeg failed to start"):
            lufs_calibrate.main()
        assert not report_path.exists()
    else:
        assert lufs_calibrate.main() == 0
        report = json.loads(report_path.read_text(encoding="utf-8"))
        assert report["files"] == [str(wav) for wav in inputs]
        assert report["bs1770"]["seconds"] == 4.0
    assert [wav.read_bytes() for wav in inputs] == original
    assert len(programme_paths) == 1
    assert not programme_paths[0].parent.exists()


def test_plan_raises_quiet_mix_to_target():
    p = lufs_calibrate.plan(-20.8, -6.6, 0.0, -18.0, 1.0, -1.0)
    assert p["code"] == 1
    assert abs(p["new_gain_db"] - 2.8) < 1e-6
    assert abs(p["predicted_lufs"] + 18.0) < 1e-6
    assert abs(p["predicted_true_peak_dbtp"] + 3.8) < 1e-6


def test_plan_within_tolerance_keeps_gain():
    p = lufs_calibrate.plan(-18.4, -1.2, 2.5, -18.0, 1.0, -1.0)
    assert p == {"delta_db": 0.0, "new_gain_db": 2.5, "predicted_lufs": -18.4,
                 "predicted_true_peak_dbtp": -1.2, "code": 0}


def test_plan_within_tolerance_accepts_true_peak_at_ceiling():
    assert lufs_calibrate.plan(-18.0, -1.0, 0.0, -18.0, 1.0, -1.0)["code"] == 0


def test_plan_at_target_refuses_true_peak_above_ceiling():
    p = lufs_calibrate.plan(-18.0, 0.0, 0.0, -18.0, 1.0, -1.0)
    assert p["code"] == 2
    assert p["predicted_true_peak_dbtp"] == 0.0


def test_plan_checks_measured_peak_before_any_within_tolerance_attenuation():
    p = lufs_calibrate.plan(-17.5, -0.8, 2.5, -18.0, 1.0, -1.0)
    assert p["code"] == 2
    assert p["predicted_true_peak_dbtp"] == -0.8


def test_plan_refuses_gain_that_breaks_true_peak_ceiling():
    assert lufs_calibrate.plan(-22.0, -3.0, 0.0, -18.0, 1.0, -1.0)["code"] == 2


@pytest.mark.parametrize(("measured_i", "measured_tp", "gain", "code"), [
    (-19.511, -2.509, 1.51, 1),
    (-19.514, -2.516, 1.52, 2),
])
def test_plan_checks_peak_at_recommended_gain(measured_i, measured_tp, gain, code):
    current_gain = 0.002
    p = lufs_calibrate.plan(measured_i, measured_tp, current_gain, -18.0, 1.0, -1.0)
    assert p["new_gain_db"] == gain
    assert p["delta_db"] == gain - current_gain
    assert p["predicted_true_peak_dbtp"] == measured_tp + p["delta_db"]
    assert p["code"] == code


@pytest.mark.parametrize(("peak_dbtp", "code"), [(-1.004, 0), (-0.996, 2)])
def test_cli_checks_unrounded_measured_peak(peak_dbtp, code, tmp_path, monkeypatch):
    fs = 48000
    t = np.arange(fs * 2) / fs
    tone = 0.16 * np.sin(2 * np.pi * 997 * t)
    impulse = np.zeros_like(tone)
    impulse[fs] = 1.0
    tone[fs] = 10 ** (peak_dbtp / 20) / pc_capture.true_peak(impulse)
    wav = tmp_path / "cab.wav"
    sf.write(wav, tone, fs, subtype="FLOAT")
    monkeypatch.setattr(lufs_calibrate, "ffmpeg_ebur128", lambda *args: None)
    monkeypatch.setattr(sys, "argv", [
        "lufs_calibrate", str(wav), "--seg", "cab:0:2", "--current-db", "0", "--out", str(tmp_path),
    ])

    assert lufs_calibrate.main() == code
    report = json.loads((tmp_path / "calib_calib.json").read_text(encoding="utf-8"))
    assert report["plan"]["new_gain_db"] == 0
    assert report["plan"]["code"] == code
    assert report["bs1770"]["true_peak_dbtp"] == pytest.approx(peak_dbtp, abs=1e-6)
    assert report["plan"]["predicted_true_peak_dbtp"] == report["bs1770"]["true_peak_dbtp"]


def test_plan_refuses_gain_outside_range():
    assert lufs_calibrate.plan(-40.0, -30.0, 0.0, -18.0, 1.0, -1.0)["code"] == 2


def test_gain_shifts_measured_loudness_by_same_db():
    fs = 48000
    t = np.arange(fs * 10) / fs
    x = (0.1 * np.sin(2 * np.pi * 997 * t))[:, None].repeat(2, axis=1)
    a = pc_capture.measure(x, fs)["lufs_integrated"]
    b = pc_capture.measure(x * 10 ** (2.8 / 20), fs)["lufs_integrated"]
    assert abs((b - a) - 2.8) < 0.02
