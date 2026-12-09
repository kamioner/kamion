"""Exercise the loudness report with decoded PCM16 clips and a known target."""

import csv
import json
import shutil
import struct
import sys
import wave
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf

import clip_audit


RATE = 48_000


@pytest.mark.parametrize("bank", ["Voice/Gps", "Generated/Clips/sfx", "ElevenLabs/Clips/engine/ext"])
def test_android_import_policy_csv(tmp_path, monkeypatch, bank):
    audio = tmp_path / "Audio"
    gps = bank == "Voice/Gps"
    clip = audio / bank / ("probe.wav" if gps else "probe_loop.wav")
    clip.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir(exist_ok=True)
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    time = np.arange(RATE // 10) / RATE
    sf.write(clip, 0.1 * np.sin(2 * np.pi * 1000 * time), RATE, subtype="PCM_16")
    meta = clip.with_suffix(".wav.meta")
    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output), "--strict"])

    def settings(indent, load, codec, quality):
        return "".join(" " * indent + line + "\n" for line in (
            "sampleRateSetting: 0", "preloadAudioData: 1", f"loadType: {load}",
            f"compressionFormat: {codec}", f"quality: {quality}",
        ))

    default_values = (0, 1, 0.6) if gps else (1, 2, 1)

    def run(android=None, default=default_values, pc_codec=0):
        meta.write_text(
            "AudioImporter:\n  defaultSettings:\n" + settings(4, *default)
            + "  platformSettingOverrides:\n    Standalone:\n" + settings(6, 0, pc_codec, 1)
            + ("    Android:\n" + settings(6, *android) if android is not None else "")
            + "  forceToMono: 1\n  loadInBackground: 0\n",
            encoding="utf-8",
        )
        clip_audit.main()
        with output.open(encoding="utf-8-sig", newline="") as stream:
            row, = csv.DictReader(stream)
        return row

    inherited = run()
    assert inherited["import_check"] == "ok"
    assert run(pc_codec=2)["import_check"] == "pc.compressionFormat=2 (expected 0)"
    if gps:
        assert run(android=(0, 1, 0.6)) == inherited
        assert run(android=(0, 1, 0.6), default=(1, 2, 1))["import_check"] == "ok"
        assert run(default=(0, 1, 0.4))["import_check"] == "Android.quality=0.4 (expected 0.6)"
        assert run(android=(0, 1, 0.4))["import_check"] == "Android.quality=0.4 (expected 0.6)"
        bad = run(android=(1, 2, 0.6))
        assert bad.pop("import_check") == (
            "Android.loadType=1 (expected 0) | Android.compressionFormat=2 (expected 1)"
        )
        inherited.pop("import_check")
        assert bad == inherited
    else:
        message = "Android override present (expected inheritance from defaultSettings)"
        assert run(android=default_values)["import_check"] == message
        assert run(android=(0, 1, 1))["import_check"] == (
            "Android.loadType=0 (expected 1) | Android.compressionFormat=1 (expected 2) | " + message
        )


@pytest.mark.parametrize("section", ["defaultSettings", "Android", "Standalone"])
@pytest.mark.parametrize("field,expected,other", [
    ("compressionFormat", "1", "2"),
    ("loadType", "0", "1"),
    ("sampleRateSetting", "0", "1"),
    ("preloadAudioData", "1", "0"),
    ("quality", "0.6", "0.4"),
])
@pytest.mark.parametrize("order", ["forward", "reverse", "identical"])
def test_gps_import_duplicate_settings(tmp_path, monkeypatch, capsys, section, field, expected, other, order):
    if section == "Standalone":
        expected = {"compressionFormat": "0", "quality": "1"}.get(field, expected)
    values = {"forward": (expected, other), "reverse": (other, expected), "identical": (expected, expected)}[order]
    check_gps_import_duplicate(tmp_path, monkeypatch, capsys, section, field, values)


@pytest.mark.parametrize("section,field,override,strict,ambiguous", [
    ("defaultSettings", "compressionFormat", True, True, False),
    ("Standalone", "sampleRateOverride", True, True, False),
    ("Android", "compressionFormat", True, False, True),
])
def test_gps_import_duplicate_scope(tmp_path, monkeypatch, capsys, section, field, override, strict, ambiguous):
    check_gps_import_duplicate(tmp_path, monkeypatch, capsys, section, field, ("2", "1"),
                               override=override, strict=strict, ambiguous=ambiguous)


def check_gps_import_duplicate(tmp_path, monkeypatch, capsys, section, field, values,
                               *, override=False, strict=True, ambiguous=True):
    audio = tmp_path / "Audio"
    clip = audio / "Voice/Gps/probe.wav"
    clip.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    tone = 0.1 * np.sin(2 * np.pi * 1000 * np.arange(RATE // 2) / RATE)
    sf.write(clip, tone, RATE, subtype="PCM_16")
    reference = clip.with_name("reference.wav")
    shutil.copyfile(clip, reference)

    def settings(name, indent, codec, quality, duplicate):
        fields = {"loadType": "0", "compressionFormat": codec, "quality": quality,
                  "sampleRateSetting": "0", "preloadAudioData": "1", "sampleRateOverride": "44100"}
        lines = []
        for key, value in fields.items():
            lines.extend(f"{' ' * (indent + 2)}{key}: {item}\n"
                         for item in (values if duplicate and key == field else (value,)))
        return f"{' ' * indent}{name}:\n" + "".join(lines)

    def metadata(duplicate):
        return (
            "AudioImporter:\n" + settings("defaultSettings", 2, "1", "0.6",
                                            duplicate and section == "defaultSettings")
            + "  platformSettingOverrides:\n"
            + settings("Standalone", 4, "0", "1", duplicate and section == "Standalone")
            + (settings("Android", 4, "1", "0.6", duplicate and section == "Android")
               if override or section == "Android" else "")
            + "  forceToMono: 1\n  loadInBackground: 0\n"
        )

    meta = clip.with_suffix(".wav.meta")
    meta.write_text(metadata(True), encoding="utf-8")
    reference.with_suffix(".wav.meta").write_text(metadata(False), encoding="utf-8")
    output = tmp_path / "audit.csv"
    output.write_text("stale CSV", encoding="utf-8")
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    args = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(sys, "argv", args + (["--strict"] if strict else []))
    if strict and ambiguous:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    stderr = capsys.readouterr().err
    with output.open(encoding="utf-8-sig", newline="") as stream:
        row, control = sorted(csv.DictReader(stream), key=lambda row: row["path"])
    assert row["path"] == "Voice/Gps/probe.wav"
    assert control["path"] == "Voice/Gps/reference.wav"
    assert control["import_check"] == "ok"
    assert row["frames"] == control["frames"] == str(RATE // 2)
    assert row["lufs_i"] == control["lufs_i"] and row["lufs_i"]
    assert row["sha256"] == control["sha256"] and row["sha256"]
    if ambiguous:
        diagnostic = f"Audio/Voice/Gps/probe.wav.meta: {section}.{field} repeated: {', '.join(values)}"
        assert diagnostic in stderr
        assert diagnostic in row["import_check"]
        assert row["import_meta_error"] == diagnostic
        assert not control["import_meta_error"]
    else:
        assert not stderr
        assert row["import_check"] == "ok"
        assert "import_meta_error" not in row


@pytest.mark.parametrize("channels", [1, 2], ids=["mono", "stereo"])
@pytest.mark.parametrize(
    ("amplitude", "seconds", "window", "lufs_range"),
    [
        (0.0, 1.0, "silence", None),
        (0.0002, 1.0, "below_gate", None),
        (0.00055, 1.0, "400ms", (-69, -64)),
        (0.00055, 0.2, "short_estimate", (-69, -64)),
    ],
    ids=["silence", "below_gate", "quiet", "short_quiet"],
)
def test_loudness_csv(tmp_path, monkeypatch, channels, amplitude, seconds, window, lufs_range):
    audio = tmp_path / "Audio"
    clip = audio / "Voice/Gps/test.wav"
    clip.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    # Use actual PCM conversion, including quantization near the gate. Opposite
    # polarity in stereo also catches accidental averaging before measurement.
    time = np.arange(round(seconds * RATE)) / RATE
    tone = np.rint(amplitude * 32768 * np.sin(2 * np.pi * 1000 * time))
    samples = tone if channels == 1 else np.column_stack((tone, -tone))
    with wave.open(str(clip), "wb") as stream:
        stream.setparams((channels, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(samples.astype("<i2").tobytes())

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output)])
    clip_audit.main()
    with output.open(encoding="utf-8-sig", newline="") as stream:
        row, = csv.DictReader(stream)

    assert row["channels"] == str(channels)
    assert float(row["target_lufs"]) == -16
    assert row["loudness_window"] == window
    flags = row["flags"].split(";")
    if lufs_range is None:
        assert row["lufs_i"] == row["delta_lu"] == ""
        assert "lufs_low" not in flags and "lufs_high" not in flags
    else:
        lufs = float(row["lufs_i"])
        assert lufs_range[0] < lufs < lufs_range[1]
        assert float(row["delta_lu"]) == pytest.approx(lufs + 16, abs=1e-6)
        assert "lufs_low" in flags and "lufs_high" not in flags


@pytest.mark.parametrize(
    ("with_clip", "with_sfx", "with_extra", "strict", "exit_code"),
    [
        (True, True, False, True, 0),
        (True, True, True, True, 0),
        (True, False, True, True, 1),
        (False, True, False, True, 1),
        (True, False, True, False, 0),
        (False, False, False, True, 1),
    ],
    ids=["full", "full-with-extra", "missing-sfx", "missing-loop", "informational", "all-missing"],
)
def test_el_manifest_coverage(tmp_path, monkeypatch, capsys, with_clip, with_sfx, with_extra, strict, exit_code):
    audio = tmp_path / "Audio"
    bank = audio / "ElevenLabs"
    clip = bank / "Clips/engine/ext/el_engine_ext_off_0600.wav"
    sfx = bank / "Clips/sfx/tone.wav"
    extra = bank / "Clips/sfx/extra.wav"
    bank.mkdir(parents=True)
    (bank / "el_manifest.json").write_text(json.dumps({
        "clips": [{"file": clip.relative_to(tmp_path).as_posix(), "target_lufs": -20}],
        "sfx": [{"file": sfx.relative_to(tmp_path).as_posix(), "loop": False}],
    }), encoding="utf-8")
    tone = 0.1 * np.sin(2 * np.pi * 1000 * np.arange(RATE // 10) / RATE)
    for path, enabled in ((clip, with_clip), (sfx, with_sfx), (extra, with_extra)):
        if enabled:
            path.parent.mkdir(parents=True, exist_ok=True)
            sf.write(path, tone, RATE, subtype="PCM_16")

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    argv = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(sys, "argv", argv + (["--strict"] if strict else []))
    if exit_code:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == exit_code
    else:
        clip_audit.main()

    present = with_clip + with_sfx
    assert f"EL manifest: {present}/2 present, {2 - present} missing" in capsys.readouterr().out
    with output.open(encoding="utf-8-sig", newline="") as stream:
        report = list(csv.DictReader(stream))
    rows = {row["path"]: row for row in report}
    assert len(rows) == len(report) == 2 + with_extra
    for path, enabled in ((clip, with_clip), (sfx, with_sfx)):
        row = rows[path.relative_to(audio).as_posix()]
        assert row["el_manifest_status"] == ("present" if enabled else "missing")
        if enabled:
            assert row["sha256"] and row["true_peak_dbtp"]
        else:
            assert row["flags"] == "missing_el_manifest_file"
            assert not row.get("sha256") and not row.get("true_peak_dbtp")
    if with_extra:
        row = rows[extra.relative_to(audio).as_posix()]
        assert row["el_manifest_status"] == "unlisted"
        assert row["sha256"] and row["true_peak_dbtp"]


@pytest.mark.parametrize(
    ("section", "declaration", "invalid_field", "playback", "has_target"),
    [
        ("sfx", '"loop": false, "target_lufs": -23', None, "one_shot", True),
        ("sfx", "", None, "loop", False),
        ("clips", '"loop": "false"', None, "loop", False),
        ("sfx", '"loop": "false", "target_lufs": -23', "loop", "", True),
        ("sfx", '"loop": 0, "target_lufs": -23', "loop", "", True),
        ("sfx", '"loop": null', "loop", "", False),
        ("sfx", '"loop": true, "target_lufs": "-23"', "target_lufs", "loop", False),
        ("sfx", '"loop": true, "target_lufs": true', "target_lufs", "loop", False),
        ("sfx", '"loop": true, "target_lufs": 1e309', "target_lufs", "loop", False),
        ("clips", '"target_lufs": "-23"', "target_lufs", "loop", False),
        ("clips", '"target_lufs": false', "target_lufs", "loop", False),
        ("clips", '"target_lufs": 1e309', "target_lufs", "loop", False),
        ("clips", '"target_lufs": null', "target_lufs", "loop", False),
    ],
)
@pytest.mark.parametrize("strict", [False, True])
def test_el_manifest_field_errors(
    tmp_path, monkeypatch, capsys, section, declaration, invalid_field, playback, has_target, strict,
):
    audio = tmp_path / "Audio"
    bank = audio / "ElevenLabs"
    probe = bank / "Clips/sfx/a_probe_loop.wav"
    reference = bank / "Clips/sfx/z_reference.wav"
    probe.parent.mkdir(parents=True)
    tone = 0.1 * np.sin(2 * np.pi * 440 * np.arange(RATE) / RATE)
    sf.write(probe, tone, RATE, subtype="PCM_16")
    shutil.copyfile(probe, reference)
    path_key = probe.relative_to(tmp_path).as_posix()
    probe_record = '{"file": ' + json.dumps(path_key) + (", " + declaration if declaration else "") + "}"
    reference_record = json.dumps({
        "file": reference.relative_to(tmp_path).as_posix(), "loop": True, "target_lufs": -23,
    })
    clips = probe_record if section == "clips" else ""
    sfx = f"{reference_record}, {probe_record}" if section == "sfx" else reference_record
    (bank / "el_manifest.json").write_text(f'{{"clips": [{clips}], "sfx": [{sfx}]}}', encoding="utf-8")

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    args = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(sys, "argv", args + (["--strict"] if strict else []))
    if strict and invalid_field:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    captured = capsys.readouterr()
    with output.open(encoding="utf-8-sig", newline="") as stream:
        row, other = csv.DictReader(stream)
    assert row["path"] == probe.relative_to(audio).as_posix()
    assert other["path"] == reference.relative_to(audio).as_posix()
    assert row["el_manifest_status"] == other["el_manifest_status"] == "present"
    for metric in ("lufs_i", "true_peak_dbtp", "rms_dbfs", "sha256", "rate_hz", "frames"):
        assert row[metric] and row[metric] == other[metric]
    assert other["playback"] == "loop" and other["delta_lu"] and other["seam_jump_ratio"]
    assert not other.get("el_manifest_field_error")
    assert row["playback"] == playback
    assert bool(row["seam_jump_ratio"]) == (playback == "loop")
    assert bool(row["target_lufs"]) == bool(row["target_source"]) == bool(row["delta_lu"]) == has_target

    if invalid_field:
        location = "sfx[2]" if section == "sfx" else "clips[1]"
        assert f"{path_key}: {location}.{invalid_field}:" in row["el_manifest_field_error"]
        assert row["el_manifest_field_error"] in captured.err
        assert "el_manifest_field_error" in row["flags"].split(";")
    else:
        assert captured.err == ""


@pytest.mark.parametrize(
    ("clips", "sfx", "locations", "exists"),
    [
        (["loop"], [], "", True),
        (["loop"], ["shot"], "clips[1], sfx[2]", True),
        (["loop", "loop"], [], "clips[1], clips[2]", True),
        ([], ["loop", "shot"], "sfx[2], sfx[3]", True),
        ([], ["shot", "loop"], "sfx[2], sfx[3]", True),
        (["loop"], ["shot"], "clips[1], sfx[2]", False),
    ],
    ids=["control", "cross-section", "identical", "same-section", "reversed", "missing-conflict"],
)
@pytest.mark.parametrize("strict", [False, True])
def test_el_manifest_repeated_path(tmp_path, monkeypatch, capsys, clips, sfx, locations, exists, strict):
    audio = tmp_path / "Audio"
    clip = audio / "ElevenLabs/Clips/engine/ext/probe.wav"
    file = clip.relative_to(tmp_path).as_posix()
    entries = {
        "loop": {"file": file, "loop": True, "target_lufs": -14},
        "shot": {"file": file, "loop": False, "target_lufs": -23},
    }
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir(parents=True)
    extra = audio / "ElevenLabs/Clips/sfx/extra.wav"
    manifest.write_text(json.dumps({
        "clips": [entries[key] for key in clips],
        "sfx": [{"file": extra.relative_to(tmp_path).as_posix(), "loop": False},
                *[entries[key] for key in sfx]],
    }), encoding="utf-8")
    tone = 0.1 * np.sin(2 * np.pi * 1000 * np.arange(RATE) / RATE)
    extra.parent.mkdir(parents=True)
    sf.write(extra, tone, RATE, subtype="PCM_16")
    if exists:
        clip.parent.mkdir(parents=True)
        sf.write(clip, tone, RATE, subtype="PCM_16")
        clip.with_suffix(".wav.meta").write_text(
            "  defaultSettings:\n    loadType: 1\n    compressionFormat: 2\n",
            encoding="utf-8",
        )

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    args = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(sys, "argv", args + (["--strict"] if strict else []))
    if strict and locations:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    captured = capsys.readouterr()
    assert f"EL manifest: {1 + exists}/2 present, {int(not exists)} missing" in captured.out
    if locations:
        assert f"{file} (1-based records: {locations})" in captured.err
        assert "1 conflicting paths" in captured.out
    else:
        assert captured.err == ""
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    assert len(rows) == 2
    rows_by_path = {row["path"]: row for row in rows}
    row = rows_by_path[clip.relative_to(audio).as_posix()]
    assert row.get("el_manifest_locations", "") == locations
    if not exists:
        assert row["el_manifest_status"] == "missing"
        assert row["flags"] == "missing_el_manifest_file;el_manifest_conflict"
        assert row["lufs_i"] == row["sha256"] == ""
        return

    reference = rows_by_path[extra.relative_to(audio).as_posix()]
    for field in ("lufs_i", "true_peak_dbtp", "rms_dbfs", "sha256", "rate_hz", "frames"):
        assert row[field] and row[field] == reference[field]
    assert row["default_load_type"] == "1"
    if locations:
        assert row["el_manifest_status"] == "conflict"
        assert row["flags"] == "el_manifest_conflict"
        assert row["import_check"] == "manifest_conflict"
        assert all(not row.get(field) for field in (
            "playback", "target_lufs", "delta_lu", "seam_jump_fs", "rms_head_dbfs",
        ))
    else:
        assert row["el_manifest_status"] == "present"
        assert row["playback"] == "loop"
        assert float(row["target_lufs"]) == -14
        assert row["seam_jump_fs"]
        assert "lufs_low" in row["flags"].split(";")


@pytest.mark.parametrize(
    ("variant", "errors"),
    [
        ("full", ()),
        ("short", ()),
        ("odd_chunk", ()),
        ("odd_chunk_after_data", ()),
        ("short_chunk_after_data", ("JUNK chunk declares 64 bytes, 4 bytes available in RIFF",)),
        ("short_header_after_data", ("chunk header requires 8 bytes, 5 bytes available",)),
        ("missing_pad_after_data", ("JUNK chunk declares 3 bytes and requires a pad byte",)),
        ("pad_outside_riff", ("JUNK chunk declares 3 bytes and requires a pad byte",)),
        ("truncated", ("RIFF declares 96044 bytes", "file has 48044 bytes",
                       "data chunk declares 96000 bytes", "48000 bytes available")),
        ("data_only", ("data chunk declares 96000 bytes", "48000 bytes available")),
        ("riff_only", ("RIFF declares 96056 bytes", "file has 96044 bytes")),
        ("header_only", ("RIFF declares 96044 bytes", "file has 12 bytes")),
    ],
)
def test_strict_wav_integrity(tmp_path, monkeypatch, capsys, variant, errors):
    audio = tmp_path / "Audio"
    bank = audio / "ElevenLabs"
    probe = bank / "Clips/sfx/a_probe.wav"
    reference = probe.with_name("z_reference.wav")
    ogg = probe.with_name("control.ogg")
    probe.parent.mkdir(parents=True)
    (bank / "el_manifest.json").write_text(json.dumps({
        "clips": [], "sfx": [{"file": p.relative_to(tmp_path).as_posix()} for p in (probe, reference)],
    }), encoding="utf-8")
    time = np.arange(RATE) / RATE
    tone = np.where(time < 0.5, 0.1, 0.5) * np.sin(2 * np.pi * 1000 * time)
    sf.write(reference, tone, RATE, subtype="PCM_16")
    sf.write(ogg, tone[:RATE // 2], RATE, subtype="VORBIS")
    wav = reference.read_bytes()
    if variant == "short":
        sf.write(probe, tone[:RATE // 2], RATE, subtype="PCM_16")
    else:
        if variant == "odd_chunk":
            # A three-byte ancillary chunk plus its pad before 'data'.
            wav = wav[:36] + struct.pack("<4sI", b"JUNK", 3) + b"abc\0" + wav[36:]
            wav = wav[:4] + struct.pack("<I", len(wav) - 8) + wav[8:]
        elif variant in ("truncated", "data_only"):
            wav = wav[:44 + RATE]
            if variant == "data_only":
                wav = wav[:4] + struct.pack("<I", len(wav) - 8) + wav[8:]
        elif variant == "riff_only":
            wav = wav[:4] + struct.pack("<I", len(wav) + 12 - 8) + wav[8:]
        elif variant == "header_only":
            wav = wav[:12]
        elif variant.endswith("_after_data") or variant == "pad_outside_riff":
            tail = {
                "odd_chunk_after_data": struct.pack("<4sI", b"JUNK", 3) + b"abc\0",
                "short_chunk_after_data": struct.pack("<4sI", b"JUNK", 64) + b"abcd",
                "short_header_after_data": b"JUNK\0",
                "missing_pad_after_data": struct.pack("<4sI", b"JUNK", 3) + b"abc",
                "pad_outside_riff": struct.pack("<4sI", b"JUNK", 3) + b"abc",
            }[variant]
            wav += tail
            wav = wav[:4] + struct.pack("<I", len(wav) - 8) + wav[8:]
            if variant == "pad_outside_riff":
                wav += b"\0"
        probe.write_bytes(wav)

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output), "--strict"])
    if errors:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    captured = capsys.readouterr()
    assert "EL manifest: 2/2 present, 0 missing" in captured.out
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = {Path(row["path"]).name: row for row in csv.DictReader(stream)}
    assert rows[ogg.name]["format"] == "VORBIS"
    assert rows[ogg.name]["frames"] == "24000"
    assert rows[reference.name]["frames"] == "48000"
    assert float(rows[reference.name]["true_peak_dbtp"]) == pytest.approx(-6.015, abs=0.01)
    row = rows[probe.name]
    assert row["el_manifest_status"] == "present"
    if errors:
        assert probe.relative_to(tmp_path).as_posix() in captured.err
        assert "Traceback" not in captured.err
        assert row["flags"] == "invalid_wav"
        assert all(error in captured.err and error in row["wav_integrity_error"] for error in errors)
        assert all(row[field] == "" for field in ("frames", "duration_s", "lufs_i", "true_peak_dbtp", "rms_dbfs", "sha256"))
    else:
        assert captured.err == ""
        short = variant == "short"
        assert row["frames"] == ("24000" if short else "48000")
        assert row["duration_s"] == ("0.500000" if short else "1.000000")
        assert float(row["true_peak_dbtp"]) == pytest.approx(-19.994 if short else -6.015, abs=0.01)


@pytest.mark.parametrize(
    ("wav_format", "subtype", "channels", "frames", "remainder", "bad_align", "error"),
    [
        ("WAV", "PCM_16", 1, 48000, 0, None, ""),
        ("WAV", "PCM_16", 2, 48000, 0, None, ""),
        ("WAV", "PCM_U8", 1, 47999, 0, None, ""),
        ("WAV", "PCM_16", 1, 48000, 1, None,
         "data chunk declares 96001 bytes, not a multiple of PCM frame size 2 bytes"),
        ("WAV", "PCM_16", 2, 48000, 2, None,
         "data chunk declares 192002 bytes, not a multiple of PCM frame size 4 bytes"),
        ("WAVEX", "PCM_16", 2, 48000, 2, None,
         "data chunk declares 192002 bytes, not a multiple of PCM frame size 4 bytes"),
        ("WAVEX", "PCM_24", 2, 48000, 0, None, ""),
        ("WAV", "PCM_16", 2, 48000, 2, 2,
         "fmt chunk declares a PCM frame size of 2 bytes, expected 4 bytes"),
        ("WAV", "PCM_16", 1, 48000, 0, 0,
         "fmt chunk declares a PCM frame size of 0 bytes, expected 2 bytes"),
        ("WAVEX", "FLOAT", 2, 48000, 0, None, ""),
    ],
)
def test_wav_pcm_frame_integrity(
    tmp_path, monkeypatch, capsys, wav_format, subtype, channels, frames, remainder, bad_align, error,
):
    audio = tmp_path / "Audio"
    probe = audio / "Generated/Clips/sfx/a_probe.wav"
    reference = probe.with_name("z_reference.wav")
    probe.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    sf.write(probe, np.zeros((frames, channels)), RATE, format=wav_format, subtype=subtype)
    sf.write(reference, np.zeros(RATE), RATE, subtype="PCM_16")
    wav = bytearray(probe.read_bytes())
    if remainder:
        data_offset = wav.index(b"data", 36)
        size = struct.unpack_from("<I", wav, data_offset + 4)[0] + remainder
        wav.extend(bytes(remainder + size % 2))
        struct.pack_into("<I", wav, data_offset + 4, size)
        struct.pack_into("<I", wav, 4, len(wav) - 8)
    if bad_align is not None:
        assert wav[12:16] == b"fmt "
        struct.pack_into("<H", wav, 32, bad_align)
    probe.write_bytes(wav)

    output = tmp_path / "audit.csv"
    args = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", args + ["--strict"])
    if error:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    captured = capsys.readouterr()
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = {Path(row["path"]).name: row for row in csv.DictReader(stream)}
    assert rows[reference.name]["frames"] == "48000"
    row = rows[probe.name]
    if error:
        assert f"{probe.relative_to(tmp_path).as_posix()}: {error}" in captured.err
        assert error in row["wav_integrity_error"]
        assert row["flags"] == "invalid_wav"
        assert all(not row[field] for field in ("frames", "duration_s", "true_peak_dbtp", "rms_dbfs", "sha256"))
    else:
        assert captured.err == ""
        assert row["frames"] == str(frames)

    if remainder and bad_align is None:
        monkeypatch.setattr(sys, "argv", args)
        clip_audit.main()
        assert capsys.readouterr().err == ""
        with output.open(encoding="utf-8-sig", newline="") as stream:
            row = next(csv.DictReader(stream))
        assert Path(row["path"]).name == probe.name
        assert row["frames"] == str(frames)
        assert "invalid_wav" not in row["flags"]


@pytest.mark.parametrize(
    ("failure", "strict", "stale_output", "with_reference"),
    [
        ("fmt", True, False, True),
        ("fmt", True, True, True),
        ("fmt", False, False, True),
        ("ogg", True, False, True),
        ("ogg", True, False, False),
        ("open", True, False, True),
        ("read", True, False, True),
    ],
)
def test_unreadable_clip_csv(tmp_path, monkeypatch, capsys, failure, strict, stale_output, with_reference):
    audio = tmp_path / "Audio"
    clip = audio / "ElevenLabs/Clips/sfx/a_probe.wav"
    if failure == "ogg":
        clip = clip.with_suffix(".ogg")
    reference = clip.with_name("z_control.wav")
    clip.parent.mkdir(parents=True)
    key = clip.relative_to(tmp_path).as_posix()
    (audio / "ElevenLabs/el_manifest.json").write_text(json.dumps({
        "clips": [], "sfx": [{"file": key}],
    }), encoding="utf-8")
    tone = 0.1 * np.sin(2 * np.pi * 1000 * np.arange(RATE) / RATE)
    if with_reference:
        sf.write(reference, tone, RATE, subtype="PCM_16")
    else:
        reference.write_bytes(b"Not audio")
    if failure == "ogg":
        clip.write_bytes(b"OggS damaged header")
    else:
        sf.write(clip, tone, RATE, subtype="PCM_16")
    if failure == "fmt":
        wav = bytearray(clip.read_bytes())
        assert wav[12:16] == b"fmt "
        struct.pack_into("<H", wav, 20, 0)
        clip.write_bytes(wav)
        assert clip_audit.wav_integrity_error(clip) is None
    elif failure == "open":
        original_open = Path.open

        def guarded_open(path, *args, **kwargs):
            if path == clip:
                raise PermissionError("test access denied")
            return original_open(path, *args, **kwargs)

        monkeypatch.setattr(Path, "open", guarded_open)
    elif failure == "read":
        original_read = sf.read

        def guarded_read(path, *args, **kwargs):
            if path == clip:
                raise sf.LibsndfileError(1, "test decoding failed")
            return original_read(path, *args, **kwargs)

        monkeypatch.setattr(sf, "read", guarded_read)

    output = tmp_path / "audit.csv"
    if stale_output:
        output.write_text("stale CSV", encoding="utf-8")
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    args = ["clip_audit.py", "--output", str(output)]
    monkeypatch.setattr(sys, "argv", args + (["--strict"] if strict else []))
    if strict:
        with pytest.raises(SystemExit) as exc:
            clip_audit.main()
        assert exc.value.code == 1
    else:
        clip_audit.main()

    captured = capsys.readouterr()
    assert "EL manifest: 1/1 present, 0 missing" in captured.out
    assert f"Audio decode error: {key}: " in captured.err
    assert "Traceback" not in captured.err
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    bad, other = rows
    assert bad["path"] == clip.relative_to(audio).as_posix()
    assert bad["el_manifest_status"] == "present"
    assert bad["flags"] == "decode_error"
    assert bad["audio_decode_error"] and bad["audio_decode_error"] in captured.err
    if failure == "fmt":
        assert "fmt" in bad["audio_decode_error"]
        assert str(clip) not in bad["audio_decode_error"]
    assert all(not bad.get(field) for field in ("frames", "lufs_i", "rms_dbfs", "sha256", "delta_lu"))
    if with_reference:
        assert other["frames"] == str(RATE)
        assert other["lufs_i"]
        assert other["audio_decode_error"] == ""
    else:
        assert other["path"] == reference.relative_to(audio).as_posix()
        assert other["flags"] == "decode_error"
        assert other["audio_decode_error"] in captured.err
        assert not other.get("frames")


@pytest.mark.parametrize("references", [(), ("ext",), ("cab",), ("ext", "cab")],
                         ids=["neither", "ext-only", "cab-only", "both"])
def test_surface_rms_csv(tmp_path, monkeypatch, references):
    audio = tmp_path / "Audio"
    clips = audio / "Generated/Clips/sfx"
    clips.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")

    tone = np.rint(1000 * np.sin(2 * np.pi * 1000 * np.arange(RATE) / RATE))
    for perspective, suffix in (("ext", "_loop.wav"), ("cab", "_cab_loop.wav")):
        waves = {"tyre_wet": 2}
        if perspective in references:
            waves["road_roll"] = 1 if perspective == "ext" else 4
        for stem, gain in waves.items():
            with wave.open(str(clips / (stem + suffix)), "wb") as stream:
                stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
                stream.writeframes((gain * tone).astype("<i2").tobytes())

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output)])
    clip_audit.main()
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = {row["path"]: row for row in csv.DictReader(stream)}

    prefix = "Generated/Clips/sfx/"
    for perspective, suffix, sign in (("ext", "_loop.wav", 1), ("cab", "_cab_loop.wav", -1)):
        row = rows[prefix + "tyre_wet" + suffix]
        surface_flags = [flag for flag in row["flags"].split(";") if flag.startswith("surface_rms_")]
        reference = prefix + "road_roll" + suffix
        if perspective in references:
            assert row["rms_comparison"] == "compared"
            assert row["rms_reference"] == reference
            assert float(row["rms_delta_db"]) == pytest.approx(sign * 20 * np.log10(2), abs=1e-6)
            assert surface_flags == ["surface_rms_high" if sign > 0 else "surface_rms_low"]
            assert rows[reference]["rms_comparison"] == ""
        else:
            assert row["rms_comparison"] == "missing_reference"
            assert row["rms_reference"] == reference
            assert row["rms_delta_db"] == ""
            assert surface_flags == ["surface_rms_missing_reference"]


def test_surface_rms_with_unreadable_reference(tmp_path, monkeypatch):
    audio = tmp_path / "Audio"
    surface = audio / "Generated/Clips/sfx/tyre_wet_loop.ogg"
    reference = surface.with_name("road_roll_loop.ogg")
    surface.parent.mkdir(parents=True)
    manifest = audio / "ElevenLabs/el_manifest.json"
    manifest.parent.mkdir()
    manifest.write_text('{"clips": [], "sfx": []}', encoding="utf-8")
    tone = 0.1 * np.sin(2 * np.pi * 1000 * np.arange(RATE) / RATE)
    sf.write(surface, tone, RATE, subtype="VORBIS")
    reference.write_bytes(b"OggS damaged header")

    output = tmp_path / "audit.csv"
    monkeypatch.setattr(clip_audit, "ROOT", tmp_path)
    monkeypatch.setattr(clip_audit, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(output), "--strict"])
    with pytest.raises(SystemExit) as exc:
        clip_audit.main()
    assert exc.value.code == 1
    with output.open(encoding="utf-8-sig", newline="") as stream:
        rows = {Path(row["path"]).name: row for row in csv.DictReader(stream)}
    assert rows[reference.name]["flags"] == "decode_error"
    row = rows[surface.name]
    assert row["frames"] == str(RATE)
    assert row["rms_dbfs"]
    assert row["rms_reference"] == reference.relative_to(audio).as_posix()
    assert row["rms_comparison"] == "missing_reference"
    assert row["rms_delta_db"] == ""
