"""Regression coverage for the GPS voice QA report and its PNG index."""
import json
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
import pytest
from scipy.io import wavfile

from gps import voice_qa


@pytest.mark.parametrize(("sample_count", "frame_count"), [
    (1763, 0), (1764, 1), (1765, 1), (2205, 2), (2206, 2),
])
def test_f0_track_includes_every_complete_frame(sample_count, frame_count):
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(sample_count) / voice_qa.SR)

    assert len(voice_qa.f0_track(tone)) == frame_count


@pytest.mark.skipif(shutil.which("ffmpeg") is None, reason="ffmpeg is required to decode the WAV fixture")
@pytest.mark.parametrize(("channels", "peaks", "counts"), [
    (("clipped", "clean"), [0.0, -16.48], [12432, 0]),
    (("clean", "clipped"), [-16.48, 0.0], [0, 12432]),
    (("clean", "clean"), [-16.48, -16.48], [0, 0]),
    (("clipped",), [0.0], [12432]),
    (("clean", "silent"), [-16.48, None], [0, 0]),
])
def test_source_channels_are_measured_before_mix_and_resampling(tmp_path, channels, peaks, counts):
    tone = np.sin(2 * np.pi * 220 * np.arange(26460) / 48000)
    clipped = np.rint(tone * 0.7 * 32767).astype(np.int16)
    clipped[:12432] = np.where(clipped[:12432] < 0, -32768, 32767)
    clean = np.rint(tone * 0.15 * 32767).astype(np.int16)
    signals = {"clipped": clipped, "clean": clean, "silent": np.zeros_like(clean)}
    path = tmp_path / "source.wav"
    wavfile.write(path, 48000, np.column_stack([signals[channel] for channel in channels]))

    row = voice_qa.analyse(path)

    assert [channel["peak_dbfs"] for channel in row["source_channels"]] == peaks
    assert [channel["clip_samples"] for channel in row["source_channels"]] == counts
    mono = voice_qa.decode(path)
    assert len(mono) != len(tone)
    assert row["peak_dbfs"] == round(20 * np.log10(np.max(np.abs(mono)) + 1e-12), 2)
    assert row["clip_samples"] == np.count_nonzero(np.abs(mono) >= 0.999)
    json.dumps(row, allow_nan=False)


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


@pytest.mark.parametrize(("contents", "reason"), [
    (b'{"a.wav": 24,', "Expecting property name"),
    (b'[{"a.wav": 24}]', "expected a top-level JSON object"),
    (b'null', "expected a top-level JSON object"),
    (b'12', "expected a top-level JSON object"),
    (b'true', "expected a top-level JSON object"),
    (b'"a.wav"', "expected a top-level JSON object"),
    (bytes([255]), "invalid start byte"),
    (None, "No such file or directory"),
])
def test_invalid_metadata_file_keeps_the_audio_audit(tmp_path, monkeypatch, capsys, contents, reason):
    source = tmp_path / "takes"
    source.mkdir()
    files = [source / name for name in ("a.wav", "b.wav")]
    for path in files:
        path.touch()
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    monkeypatch.setattr(voice_qa, "decode", lambda path: tone)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])

    chars = tmp_path / "chars.json"
    if contents is not None:
        chars.write_bytes(contents)
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    rendered = []
    monkeypatch.setattr(voice_qa, "spectrogram_png", lambda path, output: rendered.append((path, output)))
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--chars-json", str(chars), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1

    output = capsys.readouterr()
    diagnostics = output.err.splitlines()
    assert len(diagnostics) == 1
    assert diagnostics[0].startswith(f"{chars}: invalid character metadata: ")
    assert reason in diagnostics[0]
    expected_plots = [(path, plots / f"{path.name}.png") for path in files]
    expected_rows = [
        {**voice_qa.analyse(path), "spectrogram_png": str(plot)} for path, plot in expected_plots
    ]
    assert rendered == expected_plots
    assert [json.loads(line) for line in output.out.splitlines()] == expected_rows
    assert json.loads(report.read_text(encoding="utf-8")) == expected_rows


@pytest.mark.parametrize(("metadata", "expected_rate", "invalid_value"), [
    ({"a.wav": 24}, 40.0, None),
    ({}, None, None),
    ({"a.wav": -24}, None, "-24"),
    ({"a.wav": True}, None, "true"),
    ({"a.wav": "24"}, None, '"24"'),
    ({"a.wav": 2.5}, None, "2.5"),
    ({"a.wav": 0}, None, "0"),
    ({"a.wav": None}, None, "null"),
    ({"a.wav": 24.0}, None, "24.0"),
    ({"a.wav": {"count": 24}}, None, '{"count": 24}'),
])
def test_character_counts_only_affect_the_rate(tmp_path, monkeypatch, capsys, metadata, expected_rate, invalid_value):
    source = tmp_path / "takes"
    source.mkdir()
    files = [source / name for name in ("a.wav", "b.wav")]
    for path in files:
        path.touch()
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    monkeypatch.setattr(voice_qa, "decode", lambda path: tone)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])

    chars = tmp_path / "chars.json"
    chars.write_text(json.dumps({**metadata, "b.wav": 24}), encoding="utf-8")
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    rendered = []
    monkeypatch.setattr(voice_qa, "spectrogram_png", lambda path, output: rendered.append((path, output)))
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--chars-json", str(chars), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == int(invalid_value is not None)

    output = capsys.readouterr()
    expected_error = (
        f"{chars}: a.wav: expected a positive JSON integer, got {invalid_value}\n"
        if invalid_value is not None else ""
    )
    assert output.err == expected_error
    expected_rows = []
    for path, rate in zip(files, (expected_rate, 40.0)):
        row = voice_qa.analyse(path)
        row["spectrogram_png"] = str(plots / f"{path.name}.png")
        if rate is not None:
            row["chars_per_s"] = rate
        expected_rows.append(row)
    assert [json.loads(line) for line in output.out.splitlines()] == expected_rows
    assert json.loads(report.read_text(encoding="utf-8")) == expected_rows
    assert rendered == [(path, plots / f"{path.name}.png") for path in files]


@pytest.mark.parametrize(("entries", "duplicate", "with_png"), [
    ('"a.wav": 24', False, True),
    ('"a.wav": 48, "a.wav": 24', True, True),
    ('"a.wav": 24, "a.wav": 48', True, True),
    ('"a.wav": 24, "a.wav": 24', True, True),
    (r'"a.wav": 24, "\u0061.wav": 24', True, True),
    ('"a.wav": "24", "a.wav": 24', True, True),
    ('"a.wav": 48, "a.wav": 24', True, False),
])
def test_duplicate_character_counts_do_not_choose_a_rate(
    tmp_path, monkeypatch, capsys, entries, duplicate, with_png,
):
    source = tmp_path / "takes"
    source.mkdir()
    files = [source / name for name in ("a.wav", "b.wav")]
    for path in files:
        path.touch()
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    monkeypatch.setattr(voice_qa, "decode", lambda path: tone)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])

    chars = tmp_path / "chars.json"
    chars.write_text('{' + entries + ', "b.wav": 18}', encoding="utf-8")
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    rendered = []
    monkeypatch.setattr(voice_qa, "spectrogram_png", lambda path, output: rendered.append((path, output)))
    args = ["voice_qa.py", str(source), "--chars-json", str(chars), "--out-json", str(report)]
    if with_png:
        args.extend(["--png", str(plots)])
    monkeypatch.setattr(sys, "argv", args)

    assert voice_qa.main() == int(duplicate)

    output = capsys.readouterr()
    assert output.err == (f"{chars}: a.wav: duplicate clip name\n" if duplicate else "")
    expected_rows = [voice_qa.analyse(path) for path in files]
    if not duplicate:
        expected_rows[0]["chars_per_s"] = 40.0
    expected_rows[1]["chars_per_s"] = 30.0
    expected_plots = []
    if with_png:
        for path, row in zip(files, expected_rows):
            plot = plots / f"{path.name}.png"
            row["spectrogram_png"] = str(plot)
            expected_plots.append((path, plot))
    assert rendered == expected_plots
    assert [json.loads(line) for line in output.out.splitlines()] == expected_rows
    assert json.loads(report.read_text(encoding="utf-8")) == expected_rows


@pytest.mark.parametrize(("stderr", "reason"), [
    (b"Invalid data found when processing input\r\n", "Invalid data found when processing input"),
    (b"", "exit code 1"),
])
def test_decode_failure_keeps_valid_report(tmp_path, monkeypatch, capsys, stderr, reason):
    source = tmp_path / "takes"
    source.mkdir()
    names = ("a-ton.wav", "m-broken.wav", "z-ton.wav")
    for name in names:
        (source / name).touch()

    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)

    def run(command, *, check, capture_output):
        if Path(command[command.index("-i") + 1]).name == "m-broken.wav":
            raise subprocess.CalledProcessError(1, command, stderr=stderr)
        if command[-1] != "-":
            wavfile.write(command[-1], voice_qa.SR, tone)
        return subprocess.CompletedProcess(command, 0, stdout=tone.astype(np.float32).tobytes())

    rendered = []
    monkeypatch.setattr(voice_qa.subprocess, "run", run)
    monkeypatch.setattr(voice_qa, "spectrogram_png", lambda path, output: rendered.append((path, output)))
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1

    output = capsys.readouterr()
    assert output.err == f"m-broken.wav: ffmpeg decode failed: {reason}\n"
    rows = json.loads(report.read_text(encoding="utf-8"))
    assert rows == [json.loads(line) for line in output.out.splitlines()]
    valid_names = ("a-ton.wav", "z-ton.wav")
    assert [row["file"] for row in rows] == list(valid_names)
    assert [row["spectrogram_png"] for row in rows] == [str(plots / f"{name}.png") for name in valid_names]
    assert rendered == [(source / name, plots / f"{name}.png") for name in valid_names]


@pytest.mark.skipif(shutil.which("ffmpeg") is None, reason="ffmpeg is required to decode the WAV fixtures")
def test_truncated_wav_is_skipped_but_identical_valid_pcm_is_measured(tmp_path, monkeypatch, capsys):
    source = tmp_path / "takes"
    source.mkdir()
    full = source / "a-full.wav"
    truncated = source / "b-truncated.WAV"
    short = source / "c-short.wav"
    time = np.arange(2 * voice_qa.SR) / voice_qa.SR
    noise = np.random.default_rng(758).integers(-8, 9, size=time.size)
    tone = np.rint(10000 * np.sin(2 * np.pi * 220 * time) + noise).astype(np.int16)
    wavfile.write(full, voice_qa.SR, tone)
    wavfile.write(short, voice_qa.SR, tone[:voice_qa.SR])
    truncated.write_bytes(full.read_bytes()[:short.stat().st_size])
    assert truncated.read_bytes()[44:] == short.read_bytes()[44:]

    chars = tmp_path / "chars.json"
    chars.write_text(json.dumps({path.name: 40 for path in source.iterdir()}), encoding="utf-8")
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--chars-json", str(chars), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1
    output = capsys.readouterr()
    assert output.err == "b-truncated.WAV: truncated WAV data: header declares 176400 bytes, only 88200 available\n"
    rows = json.loads(report.read_text(encoding="utf-8"))
    assert rows == [json.loads(line) for line in output.out.splitlines()]
    assert [(row["file"], row["dur_s"], row["chars_per_s"]) for row in rows] == [
        (full.name, 2.0, 20.0), (short.name, 1.0, 40.0),
    ]
    assert {path.name for path in plots.iterdir()} == {f"{full.name}.png", f"{short.name}.png"}
    for row in rows:
        assert row["source_channels"] == [{"peak_dbfs": row["peak_dbfs"], "clip_samples": 0}]
        assert Path(row["spectrogram_png"]).read_bytes().startswith(b"\x89PNG\r\n\x1a\n")


@pytest.mark.parametrize("extract", ["mono", "channels", "spectrogram"])
def test_wav_truncated_at_packet_boundary_is_rejected_by_each_extraction(tmp_path, extract):
    path = tmp_path / "partial.wav"
    samples = np.zeros(88200, dtype=np.int16)
    wavfile.write(path, voice_qa.SR, samples)

    # An odd-sized metadata chunk (with padding) precedes the data chunk.
    original = path.read_bytes()
    metadata = b"JUNK\x03\x00\x00\x00abc\x00"
    riff_size = int.from_bytes(original[4:8], "little") + len(metadata)
    header = original[:4] + riff_size.to_bytes(4, "little") + original[8:36] + metadata + original[36:44]
    path.write_bytes(header + original[44:44 + 81920])
    output = tmp_path / "partial.png"

    with pytest.raises(voice_qa.TruncatedWavData, match="only 81920 available"):
        if extract == "mono":
            voice_qa.decode(path)
        elif extract == "channels":
            voice_qa.source_channel_metrics(path)
        else:
            voice_qa.spectrogram_png(path, output)
    assert not output.exists()


@pytest.mark.parametrize(("container", "byte_order"), [(b"RIFF", "little"), (b"RIFX", "big")])
def test_oversized_wav_container_is_rejected_before_decode(tmp_path, monkeypatch, container, byte_order):
    source = tmp_path / "oversized.wav"
    source.write_bytes(
        container + (180440 - 8).to_bytes(4, byte_order) + b"WAVE"
        + b"JUNK" + (176424).to_bytes(4, byte_order) + bytes(176424)
    )
    monkeypatch.setattr(voice_qa.subprocess, "run", lambda *args, **kwargs: pytest.fail("FFmpeg started"))

    with pytest.raises(voice_qa.TruncatedWavData, match="declares 180440 bytes, file has 176444 bytes"):
        voice_qa.decode(source)


@pytest.mark.skipif(shutil.which("ffmpeg") is None, reason="ffmpeg is required to decode the WAV fixtures")
def test_voice_audit_keeps_valid_wavs_after_container_and_frame_errors(tmp_path, monkeypatch, capsys):
    source = tmp_path / "takes"
    source.mkdir()
    control = source / "kontrola.wav"
    tone = np.rint(10000 * np.sin(2 * np.pi * 220 * np.arange(voice_qa.SR) / voice_qa.SR)).astype(np.int16)
    wavfile.write(control, voice_qa.SR, np.column_stack((tone, tone)))
    wav = control.read_bytes()
    oversized = source / "uciety-riff.wav"
    oversized.write_bytes(wav[:4] + (180440 - 8).to_bytes(4, "little") + wav[8:])

    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--png", str(plots), "--out-json", str(report),
    ])
    assert voice_qa.main() == 1
    result = capsys.readouterr()
    assert result.err == "uciety-riff.wav: RIFF declares 180440 bytes, file has 176444 bytes\n"
    rows = json.loads(report.read_text(encoding="utf-8"))
    assert rows == [json.loads(result.out)]
    assert [row["file"] for row in rows] == [control.name]
    assert {path.name for path in plots.iterdir()} == {"kontrola.wav.png"}

    # Keep the actual data length aligned with the declared length but end mid-PCM frame.
    half_frame = source / "pol-ramki.wav"
    half_frame.write_bytes(
        wav[:4] + (len(wav) - 10).to_bytes(4, "little") + wav[8:40]
        + (len(wav) - 46).to_bytes(4, "little") + wav[44:-2]
    )
    metadata = b"JUNK\x03\x00\x00\x00abc\x00"
    with_chunk = source / "z-chunkiem.wav"
    with_chunk.write_bytes(
        wav[:4] + (len(wav) - 8 + len(metadata)).to_bytes(4, "little")
        + wav[8:36] + metadata + wav[36:]
    )
    streamed = source / "strumien.wav"
    stream_control = tmp_path / "strumien-z-dlugoscia.wav"
    # End on a full FFmpeg packet so its existing -xerror mode accepts unknown lengths.
    wavfile.write(stream_control, voice_qa.SR, np.column_stack((tone[:40960], tone[:40960])))
    stream_wav = stream_control.read_bytes()
    unknown = b"\xff" * 4
    streamed.write_bytes(stream_wav[:4] + unknown + stream_wav[8:40] + unknown + stream_wav[44:])

    assert voice_qa.main() == 1
    result = capsys.readouterr()
    assert "pol-ramki.wav: ffmpeg decode failed:" in result.err
    rows = json.loads(report.read_text(encoding="utf-8"))
    assert [row["file"] for row in rows] == [control.name, streamed.name, with_chunk.name]
    assert {path.name for path in plots.iterdir()} == {f"{row['file']}.png" for row in rows}
    for row, reference in zip(rows, (rows[0], voice_qa.analyse(stream_control), rows[0]), strict=True):
        assert row == {**reference, "file": row["file"], "spectrogram_png": row["spectrogram_png"]}


@pytest.mark.parametrize("sample_count", [441, 881])
def test_incomplete_rms_frame_keeps_valid_report(tmp_path, monkeypatch, capsys, sample_count):
    source = tmp_path / "takes"
    source.mkdir()
    short = source / "a-short.wav"
    valid = source / "b-valid.wav"
    short.touch()
    valid.touch()
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    monkeypatch.setattr(voice_qa, "decode", lambda path: tone[:sample_count] if path == short else tone)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])
    baseline = voice_qa.analyse(valid)
    rendered = []
    monkeypatch.setattr(voice_qa, "spectrogram_png", lambda path, output: rendered.append((path, output)))
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1

    output = capsys.readouterr()
    image = plots / "b-valid.wav.png"
    expected = {**baseline, "spectrogram_png": str(image)}
    assert output.err == "a-short.wav: no complete RMS frame (20 ms)\n"
    assert json.loads(output.out) == expected
    assert json.loads(report.read_text(encoding="utf-8")) == [expected]
    assert rendered == [(valid, image)]


def test_one_complete_rms_frame_is_measured(monkeypatch):
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(882) / voice_qa.SR)
    monkeypatch.setattr(voice_qa, "decode", lambda path: tone)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])

    row = voice_qa.analyse(Path("tone.wav"))

    json.dumps(row, allow_nan=False)
    assert row["dur_s"] == 0.02
    assert np.isfinite(row["noise_floor_db"])


@pytest.mark.parametrize(("ending", "tail", "rate"), [
    ("full-silence", 0.120, 40.0),
    ("partial-active", 0.0, 32.88),
    ("padded-active", 0.0, 32.43),
    ("partial-silence", 0.130, 40.0),
])
def test_final_rms_frame_sets_silence_and_rate(monkeypatch, ending, tail, rate):
    tone = 0.25 * np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    signal = np.pad(tone, (0, 5292))
    if ending in ("partial-active", "padded-active"):
        signal = np.concatenate((signal, tone[:441]))
    if ending in ("padded-active", "partial-silence"):
        signal = np.pad(signal, (0, 441))
    monkeypatch.setattr(voice_qa, "decode", lambda path: signal)
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])

    row = voice_qa.analyse(Path("tone.wav"), chars=24)

    assert row["tail_sil_s"] == tail
    assert row["chars_per_s"] == rate


def test_partial_rms_uses_only_available_samples():
    signal = np.r_[np.full(882, 0.5), 0.5]

    assert voice_qa.frame_rms_db(signal) == pytest.approx([-6.0206, -6.0206])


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
    monkeypatch.setattr(voice_qa, "source_channel_metrics", lambda path: [])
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


@pytest.mark.skipif(shutil.which("ffmpeg") is None, reason="ffmpeg is required to decode the WAV fixtures")
@pytest.mark.parametrize("stereo", [True, False], ids=["stereo-cancellation", "quiet-mono"])
def test_absolute_loudness_gate_omits_only_unmeasurable_clips(tmp_path, monkeypatch, capsys, stereo):
    source = tmp_path / "takes"
    source.mkdir()
    valid = source / "a-valid.wav"
    below_gate = source / "b-below-gate.wav"
    silence = source / "c-antiphase.wav"
    tone = np.sin(2 * np.pi * 220 * np.arange(26460) / voice_qa.SR)
    if stereo:
        left = np.rint(10000 * tone).astype(np.int16)
        right = -left.copy()
        right[np.argmin(right)] += 1
        wavfile.write(valid, voice_qa.SR, np.column_stack((left, left)))
        wavfile.write(below_gate, voice_qa.SR, np.column_stack((left, right)))
        wavfile.write(silence, voice_qa.SR, np.column_stack((left, -left)))
    else:
        wavfile.write(valid, voice_qa.SR, np.rint(18 * tone).astype(np.int16))
        wavfile.write(below_gate, voice_qa.SR, np.rint(9 * tone).astype(np.int16))

    decoded = voice_qa.decode(below_gate)
    assert decoded.shape == tone.shape
    assert np.any(decoded)
    assert voice_qa.integrated_lufs(decoded, voice_qa.SR) == -99.0
    chars = tmp_path / "chars.json"
    chars.write_text(json.dumps({valid.name: 24, below_gate.name: 24, silence.name: 24}), encoding="utf-8")
    report = tmp_path / "report.json"
    plots = tmp_path / "plots"
    monkeypatch.setattr(sys, "argv", [
        "voice_qa.py", str(source), "--chars-json", str(chars), "--png", str(plots), "--out-json", str(report),
    ])

    assert voice_qa.main() == 1

    output = capsys.readouterr()
    errors = [f"{below_gate.name}: no mono block above the absolute loudness gate (-70 LUFS)"]
    if stereo:
        errors.append(f"{silence.name}: no measurable signal")
    assert output.err.splitlines() == errors
    row = json.loads(output.out)
    assert json.loads(report.read_text(encoding="utf-8")) == [row]
    assert row["file"] == valid.name
    assert row["lufs"] == round(voice_qa.integrated_lufs(voice_qa.decode(valid)), 2)
    assert row["lufs"] > -70
    assert row["chars_per_s"] == 40
    image = plots / f"{valid.name}.png"
    assert Path(row["spectrogram_png"]) == image
    assert list(plots.iterdir()) == [image]
