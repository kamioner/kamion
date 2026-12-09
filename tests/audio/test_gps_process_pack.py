"""Offline GPS bank publication tests using generated takes and an isolated bank."""
import json
import sys
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf

from tools.audio.gps import process_pack as gps


def write_take(path, *tones, amplitudes=None):
    parts = [np.zeros(gps.SR)]
    for (hz, seconds), amplitude in zip(tones, amplitudes if amplitudes is not None else [0.2] * len(tones),
                                        strict=True):
        t = np.arange(round(seconds * gps.SR)) / gps.SR
        parts += [amplitude * np.sin(2 * np.pi * hz * t), np.zeros(gps.SR)]
    sf.write(path, np.concatenate(parts), gps.SR, subtype="FLOAT" if amplitudes is not None else "PCM_16")


def snapshot(bank):
    return {p.relative_to(bank).as_posix(): gps.sha256(p) for p in bank.rglob("*") if p.is_file()}


@pytest.fixture
def bank(tmp_path, monkeypatch):
    raw = tmp_path / "raw"
    raw.mkdir()
    bank = tmp_path / "bank"
    demo = tmp_path / "demo"
    monkeypatch.setattr(gps, "OUT_DIR", bank / "Gps")
    monkeypatch.setattr(gps, "MANIFEST", bank / "gps_manifest.json")
    monkeypatch.setattr(gps, "PACK", {1: [(1, "W prawo.")], 2: [(1, "Jedź prosto."), (2, "Skręć w lewo.")],
                                      3: [(1, "Cel.")]})
    monkeypatch.setattr(gps, "TAKES", {b: (f"b{b}.wav", f"test-{b}") for b in gps.PACK})
    monkeypatch.setattr(gps, "TAKE_OVERRIDES", {})
    monkeypatch.setattr(gps, "DEMOS", [("test", ["GPS_B01_01", "GPS_B03_01"])])

    def run(*args):
        monkeypatch.setattr(sys, "argv", ["process_pack.py", "--raw", str(raw), "--demo", str(demo), *args])
        return gps.main()

    write_take(raw / "b1.wav", (220, 1))
    write_take(raw / "b2.wav", (260, 1), (300, 1))
    write_take(raw / "b3.wav", (340, 1))
    assert run() == 0
    (gps.OUT_DIR / "GPS_B01_01.wav.meta").write_text("test meta", encoding="utf-8")
    return bank, raw, demo, run


@pytest.mark.parametrize("selection", [(), ("--only", "1", "2")], ids=["full", "partial"])
@pytest.mark.parametrize("bad_take,message", [
    (((520, 1),), "B02: 1 segments, want 2"),
    (((520, 1), (560, 0.1)), "GPS_B02_02: 30.0 syl/s"),
], ids=["segment-count", "speech-rate"])
def test_rejected_take_keeps_bank_and_retry_publishes(bank, selection, bad_take, message, capsys):
    directory, raw, demo, run = bank
    before = snapshot(directory)
    demo_before = snapshot(demo)
    old_manifest = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    write_take(raw / "b1.wav", (480, 1))
    write_take(raw / "b2.wav", *bad_take)
    write_take(raw / "b3.wav", (600, 1))

    assert run(*selection) == 1
    assert message in capsys.readouterr().out
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before

    write_take(raw / "b2.wav", (520, 1), (560, 1))
    assert run(*selection) == 0
    after = snapshot(directory)
    assert after.keys() == before.keys()
    clips = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))["clips"]
    assert len(clips) == 4
    assert [c["key"] for c in clips] == ["GPS_B01_01", "GPS_B02_01", "GPS_B02_02", "GPS_B03_01"]
    for clip in clips:
        assert after[clip["file"]] == clip["sha256"]
        if selection and clip["block"] == 3:
            assert clip == old_manifest["clips"][-1]
            assert after[clip["file"]] == before[clip["file"]]
        else:
            assert after[clip["file"]] != before[clip["file"]]
    assert after["Gps/GPS_B01_01.wav.meta"] == before["Gps/GPS_B01_01.wav.meta"]
    assert after["gps_manifest.json"] != before["gps_manifest.json"]
    assert snapshot(demo) != demo_before


@pytest.mark.parametrize("selection", [(), ("--only", "2")], ids=["full", "partial"])
@pytest.mark.parametrize("levels,bad_keys", [
    ((-85, -85), ("GPS_B02_01", "GPS_B02_02")),
    ((-50, -85), ("GPS_B02_02",)),
], ids=["below-gate", "mixed"])
def test_unmeasurable_segment_keeps_bank_and_demos_until_retry(bank, selection, levels, bad_keys, capsys):
    directory, raw, demo, run = bank
    before, demo_before = snapshot(directory), snapshot(demo)
    take = raw / "b2.wav"
    write_take(take, (520, 1), (560, 1), amplitudes=[10 ** (db / 20) for db in levels])
    capsys.readouterr()

    assert run(*selection) == 1
    diagnostics = capsys.readouterr().out.splitlines()
    assert [line.split(":")[0].strip() for line in diagnostics if "loudness gate" in line] == list(bad_keys)
    assert all(str(take) in line for line in diagnostics if "loudness gate" in line)
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before

    write_take(take, (520, 1), (560, 1))
    assert run(*selection) == 0
    after = snapshot(directory)
    clips = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))["clips"]
    assert len(clips) == 4
    assert all(after[c["file"]] == c["sha256"] for c in clips)
    for clip in (c for c in clips if c["block"] == 2):
        assert clip["lufs"] == -16.0
        assert after[clip["file"]] != before[clip["file"]]


def test_publish_error_restores_existing_files_and_removes_new_ones(bank, monkeypatch, capsys):
    directory, raw, demo, run = bank
    gps.PACK[1].append((2, "W lewo."))
    write_take(raw / "b1.wav", (480, 1), (500, 1))
    before = snapshot(directory)
    demo_before = snapshot(demo)
    replace = Path.replace

    def fail_manifest_replace(source, target):
        if target == gps.MANIFEST:
            raise PermissionError("test: manifest locked")
        return replace(source, target)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", fail_manifest_replace)
        assert run("--only", "1") == 1
    assert "test: manifest locked" in capsys.readouterr().err
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1") == 0
    clips = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))["clips"]
    assert len(clips) == 5
    assert {c["file"]: c["sha256"] for c in clips} == {
        p: digest for p, digest in snapshot(directory).items() if p.endswith(".wav")
    }


@pytest.mark.parametrize("damage,diagnostic", [("missing", "WAV missing"), ("replaced", "SHA-256 mismatch")])
def test_partial_checks_retained_wav_before_publishing(bank, monkeypatch, capsys, damage, diagnostic):
    directory, raw, demo, run = bank
    retained = gps.OUT_DIR / "GPS_B03_01.wav"
    meta = retained.with_suffix(".wav.meta")
    meta.write_text("test meta for retained clip", encoding="utf-8")
    if damage == "missing":
        retained.unlink()
    else:
        write_take(retained, (720, 1))
    write_take(raw / "b1.wav", (480, 1))
    before = snapshot(directory)
    demo_before = snapshot(demo)
    capsys.readouterr()

    hash_file = gps.sha256

    def hash_under_lock(path):
        if path == retained:
            assert (directory / ".gps-pack-publishing").is_dir()
        return hash_file(path)

    with monkeypatch.context() as patch:
        patch.setattr(gps, "sha256", hash_under_lock)
        assert run("--only", "1") == 1
    output = capsys.readouterr()
    assert diagnostic in output.err
    assert "GPS_B03_01" in output.err and str(retained) in output.err
    assert "Traceback" not in output.err
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1", "3") == 0
    after = snapshot(directory)
    clips = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))["clips"]
    assert len(clips) == 4
    assert all(after[c["file"]] == c["sha256"] for c in clips)
    assert after["Gps/GPS_B03_01.wav.meta"] == before["Gps/GPS_B03_01.wav.meta"]
    assert snapshot(demo) != demo_before


def test_active_publisher_blocks_second_publish(bank, capsys):
    directory, raw, demo, run = bank
    write_take(raw / "b1.wav", (480, 1))
    lock = directory / ".gps-pack-publishing"
    lock.mkdir()
    before = snapshot(directory)
    demo_before = snapshot(demo)

    assert run("--only", "1") == 1
    assert lock.is_dir()
    assert ".gps-pack-publishing" in capsys.readouterr().err
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before

    lock.rmdir()
    assert run("--only", "1") == 0
    assert snapshot(directory)["Gps/GPS_B01_01.wav"] != before["Gps/GPS_B01_01.wav"]


@pytest.mark.parametrize("damage", ["swapped", "shared"])
def test_partial_checks_retained_path_before_publishing(bank, capsys, damage):
    directory, raw, demo, run = bank
    data = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    first, second = [clip for clip in data["clips"] if clip["block"] == 2]
    invalid = first if damage == "swapped" else second
    expected = invalid["file"]
    for field in ("file", "sha256"):
        if damage == "swapped":
            first[field], second[field] = second[field], first[field]
        else:
            second[field] = first[field]
    assert all(gps.sha256(directory / clip["file"]) == clip["sha256"] for clip in data["clips"])
    gps.MANIFEST.write_text(json.dumps(data), encoding="utf-8")
    write_take(raw / "b1.wav", (480, 1))
    write_take(raw / "b2.wav", (520, 1), (560, 1))
    bank_before, demo_before = snapshot(directory), snapshot(demo)

    assert run("--only", "1") == 1
    stderr = capsys.readouterr().err
    assert all(value in stderr for value in (invalid["key"], invalid["file"], expected))
    assert snapshot(directory) == bank_before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1", "2") == 0
    clips = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))["clips"]
    assert len(clips) == 4
    for clip in clips:
        assert clip["file"] == f"Gps/{clip['key']}.wav"
        assert gps.sha256(directory / clip["file"]) == clip["sha256"]
        if clip["block"] == 2:
            assert clip["sha256"] != bank_before[clip["file"]]


@pytest.mark.parametrize("damage,diagnostics", [
    ("missing", ["missing keys: GPS_B03_01"]),
    ("duplicate", ["duplicate keys: GPS_B03_01"]),
    ("unexpected", ["missing keys: GPS_B03_01", "unexpected keys: GPS_B03_99"]),
    ("unexpected-selected-block", ["missing keys: GPS_B03_01", "unexpected keys: GPS_B03_99"]),
])
def test_partial_checks_merged_manifest_before_publishing(bank, capsys, damage, diagnostics):
    directory, raw, demo, run = bank
    data = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    retained = data["clips"][-1]
    assert retained["key"] == "GPS_B03_01"
    if damage == "missing":
        data["clips"].pop()
    elif damage == "duplicate":
        data["clips"].append(retained)
    else:
        retained["key"] = "GPS_B03_99"
        if damage == "unexpected-selected-block":
            retained["block"] = 1
    data["clip_count"] = len(data["clips"])
    gps.MANIFEST.write_text(json.dumps(data), encoding="utf-8")
    write_take(raw / "b1.wav", (480, 1))
    before = snapshot(directory)
    demo_before = snapshot(demo)

    assert run("--only", "1") == 1
    stderr = capsys.readouterr().err
    assert all(message in stderr for message in diagnostics)
    assert snapshot(directory) == before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1", "3") == 0
    repaired = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    assert repaired["clip_count"] == 4
    assert [clip["key"] for clip in repaired["clips"]] == [
        "GPS_B01_01", "GPS_B02_01", "GPS_B02_02", "GPS_B03_01",
    ]
    assert all(gps.sha256(directory / clip["file"]) == clip["sha256"] for clip in repaired["clips"])


@pytest.mark.parametrize("addresses,invalid", [
    (((2, 2), (2, 1)), 0),
    (((2, 1), (2, 1)), 1),
    (((2, 1), (3, 2)), 1),
    (((2, 1), (1, 2)), 1),
    (((2.0, 1), (2, 2)), 0),
    (((2, True), (2, 2)), 0),
    (((2, "1"), (2, 2)), 0),
    (((None, 1), (2, 2)), 0),
], ids=["swapped", "shared", "other-block", "selected-block", "float", "bool", "string", "null"])
def test_partial_checks_retained_address_before_publishing(bank, capsys, addresses, invalid):
    directory, raw, demo, run = bank
    data = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    retained = [clip for clip in data["clips"] if clip["block"] == 2]
    for clip, (block, index) in zip(retained, addresses):
        clip.update(block=block, index=index)
    gps.MANIFEST.write_text(json.dumps(data), encoding="utf-8")
    write_take(raw / "b1.wav", (480, 1))
    write_take(raw / "b2.wav", (520, 1), (560, 1))
    bank_before, demo_before = snapshot(directory), snapshot(demo)

    assert run("--only", "1") == 1
    stderr = capsys.readouterr().err
    assert (f"{retained[invalid]['key']}: retained playback address {addresses[invalid]!r}, "
            f"expected {(2, invalid + 1)!r}") in stderr
    assert snapshot(directory) == bank_before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1", "2") == 0
    repaired = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    assert repaired["clip_count"] == 4
    assert [(clip["block"], clip["index"], clip["key"]) for clip in repaired["clips"]] == [
        (block, index, gps.key(block, index))
        for block, items in gps.PACK.items() for index, _ in items
    ]
    for clip in repaired["clips"]:
        assert clip["file"] == f"Gps/{clip['key']}.wav"
        assert gps.sha256(directory / clip["file"]) == clip["sha256"]


@pytest.mark.parametrize("damage,found", [
    ("pack", "'Cel.'"),
    ("missing", "<missing>"),
    ("empty", "''"),
    ("spaces", "'  '"),
    ("null", "None"),
    ("number", "42"),
])
def test_partial_checks_retained_text_before_publishing(bank, capsys, damage, found):
    directory, raw, demo, run = bank
    data = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    retained = next(clip for clip in data["clips"] if clip["key"] == "GPS_B03_01")
    expected_text = "Cel."
    if damage == "pack":
        expected_text = "Jesteś u celu."
        gps.PACK[3] = [(1, expected_text)]
        write_take(raw / "b3.wav", (640, 1))
    else:
        if damage == "missing":
            del retained["text"]
        else:
            retained["text"] = {"empty": "", "spaces": "  ", "null": None, "number": 42}[damage]
        gps.MANIFEST.write_text(json.dumps(data), encoding="utf-8")
    write_take(raw / "b1.wav", (480, 1))
    bank_before, demo_before = snapshot(directory), snapshot(demo)

    assert run("--only", "1") == 1
    assert f"GPS_B03_01: retained text {found}, expected {expected_text!r}" in capsys.readouterr().err
    assert snapshot(directory) == bank_before
    assert snapshot(demo) == demo_before
    assert sorted(p.name for p in directory.iterdir()) == ["Gps", "gps_manifest.json"]

    assert run("--only", "1", "3") == 0
    repaired = json.loads(gps.MANIFEST.read_text(encoding="utf-8"))
    assert {clip["key"]: clip["text"] for clip in repaired["clips"]} == {
        gps.key(block, index): text for block, items in gps.PACK.items() for index, text in items
    }
    assert all(gps.sha256(directory / clip["file"]) == clip["sha256"] for clip in repaired["clips"])
    if damage == "pack":
        assert gps.sha256(gps.OUT_DIR / "GPS_B03_01.wav") != bank_before["Gps/GPS_B03_01.wav"]
