"""Exercise the peak corrector with an isolated PCM16 bank and its audit."""
import csv
import hashlib
import io
import json
import sys

import numpy as np
import pytest
import soundfile as sf

import clip_audit
import limit_clip_peaks as limiter


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


@pytest.fixture
def audit_bank(tmp_path, monkeypatch):
    audio = tmp_path / "Audio"
    gps = audio / "Voice/Gps/first.wav"
    effect = audio / "Effects/second.wav"
    rate = 48000
    tone = 0.97 * np.sin(2 * np.pi * 1000 * np.arange(rate // 2) / rate)
    rows = []
    for path, family in ((gps, "gps"), (effect, "synth")):
        path.parent.mkdir(parents=True)
        sf.write(path, tone, rate, subtype="PCM_16")
        samples, _ = sf.read(path, always_2d=True)
        peak = clip_audit.db(max(np.abs(samples).max(), clip_audit.true_peak(samples)))
        assert peak > limiter.CEILING_DBTP
        rows.append({
            "path": path.relative_to(audio).as_posix(),
            "playback": "one_shot",
            "family": family,
            "true_peak_dbtp": peak,
            "sha256": sha(path),
        })

    manifest = audio / "Voice/gps_manifest.json"
    manifest.write_text(json.dumps({"clips": [{"file": "Gps/first.wav", "sha256": sha(gps)}]}), encoding="utf-8")
    audit = tmp_path / "audit.csv"
    monkeypatch.setattr(limiter, "AUDIO", audio)
    monkeypatch.setattr(sys, "argv", ["limit_clip_peaks.py", str(audit)])

    def run(input_rows):
        with audit.open("w", newline="", encoding="utf-8") as stream:
            fields = list(dict.fromkeys(key for row in input_rows for key in row))
            writer = csv.DictWriter(stream, fieldnames=fields)
            writer.writeheader()
            writer.writerows(input_rows)
        limiter.main()

    return (gps, effect), manifest, rows, run


@pytest.mark.parametrize("duplicate_path", ["Effects/second.wav", "Effects/../Effects/second.wav"])
def test_duplicate_target_refuses_entire_audit(audit_bank, duplicate_path, capsys):
    clips, manifest, rows, run = audit_bank
    before = [sha(path) for path in (*clips, manifest)]

    with pytest.raises(SystemExit) as exc:
        run([*rows, dict(rows[1], path=duplicate_path)])

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert "duplicate correction target" in output.err
    assert "Effects/second.wav" in output.err
    assert duplicate_path in output.err
    assert [sha(path) for path in (*clips, manifest)] == before


@pytest.mark.parametrize("missing_el", [False, True])
def test_unique_targets_report_each_correction_and_update_gps_manifest(audit_bank, capsys, missing_el):
    clips, manifest, rows, run = audit_bank
    before = [sha(path) for path in clips]
    missing = {"path": "ElevenLabs/Clips/sfx/missing.wav", "el_manifest_status": "missing"}
    run([*rows, missing] if missing_el else rows)

    report = list(csv.DictReader(io.StringIO(capsys.readouterr().out)))
    assert [row["path"] for row in report] == [row["path"] for row in rows]
    for row, path, original_sha in zip(report, clips, before, strict=True):
        assert sha(path) != original_sha
        assert float(row["true_peak_dbtp"]) <= limiter.CEILING_DBTP
        assert float(row["true_peak_16x_dbtp"]) <= limiter.CEILING_DBTP
    assert json.loads(manifest.read_text(encoding="utf-8"))["clips"][0]["sha256"] == sha(clips[0])
