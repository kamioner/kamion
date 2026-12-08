"""Validate capture inputs and the resulting named windows in the CLI report."""

import json
import struct
import sys

import numpy as np
import pytest
import soundfile as sf

import pc_capture


def reject_nonfinite_json(token):
    raise ValueError(f"Non-finite JSON constant: {token}")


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

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"),
                        parse_constant=reject_nonfinite_json)
    assert list(report["segments"]) == ["z_cab", "a_chase"]
    assert report["segments"]["z_cab"] == pc_capture.measure(samples[:rate], rate)
    assert report["segments"]["a_chase"] == pc_capture.measure(samples[rate:], rate)
    assert (out / "capture_spectrogram.png").is_file()


@pytest.mark.parametrize(("amplitudes", "events"), [
    ((0.0, 0.0), []),
    ((0.4, 0.0), [1.0]),
    ((0.0, 0.4), [1.0]),
    ((0.4, 0.4), [1.0]),
    ((0.4, -0.4), [1.0]),
    ((0.4, -0.399), [1.0]),
    ((0.4,), [1.0]),
])
def test_click_detection_is_independent_of_channel_polarity(amplitudes, events):
    rate = 48000
    time = np.arange(4 * rate) / rate
    tone = 0.1 * np.sin(2 * np.pi * 997 * time)
    samples = np.repeat(tone[:, None], len(amplitudes), axis=1)
    samples[rate] += amplitudes

    assert pc_capture.clicks(samples, rate) == events


def test_clicks_use_each_channels_local_median():
    rate = 48000
    time = np.arange(4 * rate) / rate
    samples = np.column_stack((0.1 * np.sin(2 * np.pi * 997 * time), 0.1 * np.sin(2 * np.pi * 15000 * time)))
    samples[rate, 0] += 0.4
    samples[2 * rate, 0] += 0.001  # Clears the relative threshold, but falls below -70 dBFS RMS.

    assert pc_capture.clicks(samples, rate) == [1.0]
    assert pc_capture.clicks(samples, rate, floor_db=-100) == [1.0, 2.0]


def test_click_times_merge_across_channels_and_remain_segment_relative(tmp_path, monkeypatch):
    rate = 48000
    time = np.arange(4 * rate) / rate
    tone = 0.1 * np.sin(2 * np.pi * 997 * time)
    samples = np.repeat(tone[:, None], 2, axis=1)
    samples[rate, 0] += 0.4
    samples[rate + 6 * 128, 1] -= 0.4  # 16 ms after the first hit.
    samples[2 * rate] += (0.4, -0.4)
    wav = tmp_path / "capture.wav"
    sf.write(wav, samples, rate, subtype="FLOAT")
    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", [
        "pc_capture.py", str(wav), str(out), "--seg", "early:0.2:1.6", "--seg", "late:1.6:4",
    ])

    assert pc_capture.main() == 0

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"))
    assert report["whole"]["click_events_s"] == [1.0, 2.0]
    assert report["segments"]["early"]["click_events_s"] == [0.8]
    assert report["segments"]["late"]["click_events_s"] == [0.4]


def player_wave(payload, *, data_size=None, riff_size=None, metadata=b""):
    """Build the stereo float32 layout used by PcAudioRuntime."""
    data_size = len(payload) if data_size is None else data_size
    riff_size = 36 + len(metadata) + data_size if riff_size is None else riff_size
    fmt = struct.pack("<4sIHHIIHH", b"fmt ", 16, 3, 2, 48000, 48000 * 8, 8, 32)
    return (
        struct.pack("<4sI4s", b"RIFF", riff_size, b"WAVE") + fmt + metadata
        + struct.pack("<4sI", b"data", data_size) + payload
    )


@pytest.mark.parametrize(("payload_size", "data_size", "riff_size", "available", "reason"), [
    (768000, 1536000, None, 768000, "exceeds RIFF or file bounds"),
    (1535999, 1536000, None, 1535999, "exceeds RIFF or file bounds"),
    (1536000, 1536000, 36 + 768000, 768000, "exceeds RIFF or file bounds"),
    (767999, 767999, None, 767999, "whole 8-byte frames"),
])
def test_invalid_float32_data_is_rejected_before_decode(
    payload_size, data_size, riff_size, available, reason, tmp_path, monkeypatch, capsys,
):
    wav = tmp_path / "capture.wav"
    wav.write_bytes(player_wave(bytes(payload_size), data_size=data_size, riff_size=riff_size))
    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", ["pc_capture.py", str(wav), str(out)])
    monkeypatch.setattr(sf, "read", lambda *_, **__: pytest.fail("decoded an invalid WAV"))

    with pytest.raises(SystemExit) as exc:
        pc_capture.main()

    assert exc.value.code == 2
    error = capsys.readouterr().err
    assert str(wav) in error
    assert f"declares {data_size} bytes, {available} bytes available" in error
    assert reason in error
    assert not out.exists()


def test_player_capture_with_padded_metadata_keeps_measurements(tmp_path, monkeypatch):
    rate = 48000
    tone = (0.1 * np.sin(2 * np.pi * 997 * np.arange(2 * rate) / rate)).astype("<f4")
    samples = np.repeat(tone[:, None], 2, axis=1)
    wav = tmp_path / "capture.wav"
    wav.write_bytes(player_wave(samples.tobytes(), metadata=b"JUNK\x01\x00\x00\x00x\x00"))
    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", ["pc_capture.py", str(wav), str(out)])

    assert pc_capture.main() == 0

    report = json.loads((out / "capture_report.json").read_text(encoding="utf-8"))
    assert report["whole"] == pc_capture.measure(samples.astype(np.float64), rate)


@pytest.mark.parametrize(("sample", "channel"), [(np.nan, 0), (np.inf, 1), (-np.inf, 1)])
@pytest.mark.parametrize("rerun", [False, True])
def test_nonfinite_capture_is_rejected_before_measurement(
    sample, channel, rerun, capture, tmp_path, monkeypatch, capsys,
):
    wav, mono, rate = capture
    stereo = np.repeat(mono, 2, axis=1)
    stereo[rate, channel] = sample
    stereo[rate + 1, 0] = np.nan
    sf.write(wav, stereo, rate, subtype="FLOAT")
    out = tmp_path / "report"
    previous = {"capture_report.json": b"previous JSON", "capture_spectrogram.png": b"previous PNG"}
    if rerun:
        out.mkdir()
        for name, content in previous.items():
            (out / name).write_bytes(content)
    monkeypatch.setattr(sys, "argv", ["pc_capture.py", str(wav), str(out), "--seg", "start:0:1"])
    monkeypatch.setattr(pc_capture, "measure", lambda *_: pytest.fail("measured a non-finite WAV"))

    with pytest.raises(SystemExit) as exc:
        pc_capture.main()

    assert exc.value.code == 2
    error = capsys.readouterr().err
    assert str(wav) in error
    assert f"frame {rate}, channel {channel}" in error
    assert "non-finite sample" in error
    if rerun:
        assert {file.name: file.read_bytes() for file in out.iterdir()} == previous
    else:
        assert not out.exists()
