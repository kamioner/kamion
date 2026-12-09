"""Offline coverage of the GPS pack CLI selector (B-303)."""
from __future__ import annotations

import json
import sys

import numpy as np
import pytest

from gps import process_pack


@pytest.fixture
def gps_bank(monkeypatch, tmp_path):
    out = tmp_path / "Gps"
    manifest = tmp_path / "gps_manifest.json"
    demo = tmp_path / "demo"
    raw = tmp_path / "raw"
    monkeypatch.setattr(process_pack, "OUT_DIR", out)
    monkeypatch.setattr(process_pack, "MANIFEST", manifest)
    monkeypatch.setattr(process_pack, "PACK", {1: [(1, "Raz.")], 15: [(1, "Dwa.")]})
    monkeypatch.setattr(process_pack, "TAKES", {1: ("batch", "batch")})
    monkeypatch.setattr(process_pack, "TAKE_OVERRIDES", {"GPS_B15_01": ("single", "single", 0, 1)})
    monkeypatch.setattr(process_pack, "DEMOS", [])
    time = np.arange(process_pack.SR) / process_pack.SR
    seed = tmp_path / "seed.wav"
    process_pack.sf.write(seed, np.sin(2 * np.pi * 220 * time) * 0.1, process_pack.SR)
    seed_bytes = seed.read_bytes()
    decoded_paths = []

    def decode(path):
        decoded_paths.append(path)
        frequency = {"batch": 330, "single": 440}[path.name]
        return np.sin(2 * np.pi * frequency * time) * 0.1

    monkeypatch.setattr(process_pack, "decode", decode)
    out.mkdir()
    entries = []
    for block in (1, 15):
        key = process_pack.key(block, 1)
        wav = out / f"{key}.wav"
        wav.write_bytes(seed_bytes)
        entries.append({"block": block, "index": 1, "key": key, "text": process_pack.PACK[block][0][1],
                        "file": f"Gps/{key}.wav",
                        "sha256": process_pack.sha256(wav)})
    manifest.write_text(json.dumps({"clips": entries}), encoding="utf-8")
    return out, manifest, demo, raw, decoded_paths


@pytest.mark.parametrize(
    ("selector", "diagnostic"),
    [
        (["--only", "99"], "99"),
        (["--only", "1", "99"], "99"),
        (["--only"], "expected at least one argument"),
        (["--only", "99", "--only", "1"], "99"),
    ],
    ids=["unknown", "mixed", "empty", "repeated-with-unknown"],
)
def test_invalid_selector_leaves_bank_untouched(gps_bank, monkeypatch, capsys, selector, diagnostic):
    out, manifest, demo, raw, decoded_paths = gps_bank
    paths = [manifest, *sorted(out.glob("*.wav"))]
    original = {p: (p.read_bytes(), p.stat().st_mtime_ns) for p in paths}
    monkeypatch.setattr(sys, "argv", ["process_pack.py", "--raw", str(raw), "--demo", str(demo), *selector])

    try:
        exit_code = process_pack.main()
    except SystemExit as exc:
        exit_code = exc.code

    changed = [p.name for p in paths if (p.read_bytes(), p.stat().st_mtime_ns) != original[p]]
    assert (exit_code, changed, demo.exists(), decoded_paths) == (2, [], False, [])
    assert sorted(out.glob("*.wav")) == paths[1:]
    assert diagnostic in capsys.readouterr().err


def test_invalid_selector_does_not_create_output_directory(gps_bank, monkeypatch, tmp_path):
    _, _, _, raw, decoded_paths = gps_bank
    missing = tmp_path / "missing" / "Gps"
    monkeypatch.setattr(process_pack, "OUT_DIR", missing)
    monkeypatch.setattr(sys, "argv", ["process_pack.py", "--raw", str(raw), "--only", "99"])

    with pytest.raises(SystemExit) as exc:
        process_pack.main()

    assert exc.value.code == 2
    assert not missing.parent.exists()
    assert not decoded_paths


@pytest.mark.parametrize(
    ("selector", "updated"),
    [(["--only", "15"], {15}), ([], {1, 15})],
    ids=["single-override-block", "full-pack"],
)
def test_valid_selector_updates_expected_clips(gps_bank, monkeypatch, selector, updated):
    out, manifest, _, raw, decoded_paths = gps_bank
    before = json.loads(manifest.read_text(encoding="utf-8"))["clips"]
    before_writes = {path.name: path.stat().st_mtime_ns for path in out.glob("*.wav")}
    monkeypatch.setattr(sys, "argv", ["process_pack.py", "--raw", str(raw), *selector])

    assert process_pack.main() == 0

    after = json.loads(manifest.read_text(encoding="utf-8"))
    assert after["clip_count"] == len(before)
    assert [entry["key"] for entry in after["clips"]] == [entry["key"] for entry in before]
    for old, new in zip(before, after["clips"]):
        wav = out / f"{old['key']}.wav"
        assert new["sha256"] == process_pack.sha256(wav)
        if old["block"] in updated:
            assert new["sha256"] != old["sha256"]
        else:
            assert new == old
            assert wav.stat().st_mtime_ns == before_writes[wav.name]
    assert [p.name for p in decoded_paths] == (["batch", "single"] if 1 in updated else ["single"])
