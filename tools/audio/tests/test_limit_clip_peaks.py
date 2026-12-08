"""Exercise the peak corrector with an isolated PCM16 bank and its audit."""
import csv
import hashlib
import io
import json
import stat
import sys
from pathlib import Path

import numpy as np
import pytest
import soundfile as sf
from scipy.signal import resample_poly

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
        return limiter.main()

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


@pytest.mark.parametrize(
    "gps_path, missing_el",
    [("Voice/Gps/first.wav", False), ("Voice/Gps/first.wav", True), ("Voice/Gps/../Gps/first.wav", False)],
)
def test_unique_targets_report_each_correction_and_update_gps_manifest(audit_bank, capsys, gps_path, missing_el):
    clips, manifest, rows, run = audit_bank
    before = [sha(path) for path in clips]
    rows[0]["path"] = gps_path
    missing = {"path": "ElevenLabs/Clips/sfx/missing.wav", "el_manifest_status": "missing"}
    run([*rows, missing] if missing_el else rows)

    report = list(csv.DictReader(io.StringIO(capsys.readouterr().out)))
    assert [row["path"] for row in report] == [row["path"] for row in rows]
    for row, path, original_sha in zip(report, clips, before, strict=True):
        assert sha(path) != original_sha
        assert float(row["true_peak_dbtp"]) <= limiter.CEILING_DBTP
        assert float(row["true_peak_16x_dbtp"]) <= limiter.CEILING_DBTP
    assert json.loads(manifest.read_text(encoding="utf-8"))["clips"][0]["sha256"] == sha(clips[0])


@pytest.mark.parametrize(
    "path, family, manifest_family",
    [
        ("Voice/Gps/first.wav", "synth", "gps"),
        ("Voice/Gps/../Gps/first.wav", "synth", "gps"),
        ("Effects/second.wav", "gps", "non-gps (no GPS manifest record)"),
    ],
)
def test_conflicting_family_refuses_entire_audit(audit_bank, capsys, path, family, manifest_family):
    clips, manifest, rows, run = audit_bank
    gps, effect = rows
    row, valid = (effect, gps) if family == "gps" else (gps, effect)
    before = [sha(asset) for asset in (*clips, manifest)]

    with pytest.raises(SystemExit) as exc:
        run([valid, dict(row, path=path, family=family)])

    assert exc.value.code == 2
    output = capsys.readouterr()
    assert output.out == ""
    assert f"{path!r}: audit family={family!r} conflicts with manifest family={manifest_family}" in output.err
    assert [sha(asset) for asset in (*clips, manifest)] == before


def test_unlisted_effect_can_be_corrected_without_changing_manifest(audit_bank, capsys):
    (gps, effect), manifest, rows, run = audit_bank
    before = sha(gps), sha(manifest), sha(effect)

    run([rows[1]])

    report, = csv.DictReader(io.StringIO(capsys.readouterr().out))
    assert report["method"] == "gain"
    assert sha(gps) == before[0]
    assert sha(manifest) == before[1]
    assert sha(effect) != before[2]


def test_full_audit_selects_16x_crossing_and_preserves_gps_loudness(audit_bank, monkeypatch, capsys):
    (gps, effect), manifest, _, _ = audit_bank
    rate = 48000
    t = np.arange(rate // 2, dtype=float)
    distance = t - (len(t) // 2 + 0.375)
    pulse = np.sinc(distance * 0.8) * np.exp(-(distance / 8) ** 2)
    peak_4x = clip_audit.true_peak(pulse[:, None])
    peak_16x = np.abs(resample_poly(pulse, 16, 1)).max()
    scale = limiter.amplitude(limiter.CEILING_DBTP) / ((peak_4x + peak_16x) / 2)
    tone = np.sin(2 * np.pi * 1000 * t / rate)
    tone[np.abs(distance) < 128] = 0
    tone_lufs = clip_audit.integrated(clip_audit.k_weight(tone[:, None], rate), rate)
    sf.write(gps, scale * pulse + tone * limiter.amplitude(-16.49 - tone_lufs), rate, subtype="PCM_16")
    sf.write(effect, 0.98 * scale * pulse, rate, subtype="PCM_16")
    loop = effect.with_name("test_loop.wav")
    cycle = effect.with_name("wiper_test.wav")
    pcm24 = effect.with_name("pcm24.wav")
    for path in (loop, cycle, pcm24):
        sf.write(path, 0.99 * tone, rate, subtype="PCM_24" if path == pcm24 else "PCM_16")
    bank = limiter.AUDIO
    missing = (bank / "ElevenLabs/missing.wav").relative_to(bank.parent).as_posix()
    el_manifest = bank / "ElevenLabs/el_manifest.json"
    el_manifest.parent.mkdir()
    el_manifest.write_text(json.dumps({"clips": [], "sfx": [{"file": missing}]}), encoding="utf-8")
    monkeypatch.setattr(clip_audit, "ROOT", bank.parent)
    monkeypatch.setattr(clip_audit, "AUDIO", bank)
    table = bank.parent / "full.csv"
    monkeypatch.setattr(sys, "argv", ["clip_audit.py", "--output", str(table)])
    clip_audit.main()
    capsys.readouterr()

    with table.open(encoding="utf-8-sig", newline="") as stream:
        rows = {row["path"]: row for row in csv.DictReader(stream)}
    assert float(rows["Voice/Gps/first.wav"]["true_peak_dbtp"]) <= limiter.CEILING_DBTP
    samples, _ = sf.read(gps, always_2d=True)
    assert limiter.measure_peaks(samples)[1] > limiter.CEILING_DBTP
    assert float(rows["Voice/Gps/first.wav"]["lufs_i"]) < limiter.GPS_MIN_LUFS + 0.05
    for path in (loop, cycle, pcm24):
        assert float(rows[path.relative_to(bank).as_posix()]["true_peak_dbtp"]) > limiter.CEILING_DBTP
    assert rows["ElevenLabs/missing.wav"]["el_manifest_status"] == "missing"
    untouched = {path: sha(path) for path in (effect, loop, cycle, pcm24)}
    gps_before = sha(gps)

    monkeypatch.setattr(sys, "argv", ["limit_clip_peaks.py", str(table)])
    limiter.main()

    result, = csv.DictReader(io.StringIO(capsys.readouterr().out))
    assert result["path"] == "Voice/Gps/first.wav"
    assert float(result["lufs_i"]) >= limiter.GPS_MIN_LUFS
    assert float(result["true_peak_dbtp"]) <= limiter.CEILING_DBTP
    assert float(result["true_peak_16x_dbtp"]) <= limiter.CEILING_DBTP
    assert sf.info(gps).frames == 24000
    assert sha(gps) != gps_before
    assert sha(gps) == json.loads(manifest.read_text(encoding="utf-8"))["clips"][0]["sha256"]
    assert {path: sha(path) for path in untouched} == untouched


def test_stale_sha_below_audit_ceiling_refuses_before_writing(audit_bank):
    clips, manifest, rows, run = audit_bank
    before = [sha(path) for path in (*clips, manifest)]
    stale = dict(rows[1], true_peak_dbtp=-1.05, sha256="0" * 64)

    with pytest.raises(ValueError, match="clip differs from input audit"):
        run([rows[0], stale])

    assert [sha(path) for path in (*clips, manifest)] == before


@pytest.mark.parametrize(
    "failure", ["manifest_readonly", "manifest_write", "manifest_replace", "second_wav_write", "second_wav_replace"]
)
def test_publication_failure_preserves_bank_and_allows_retry(audit_bank, monkeypatch, capsys, failure):
    clips, manifest, rows, run = audit_bank
    files = (*clips, manifest)
    original = {path: path.read_bytes() for path in files}
    target = manifest if failure.startswith("manifest") else clips[1]
    original_write = Path.write_bytes
    original_replace = Path.replace

    def write(path, data):
        if path.name == target.name:
            raise PermissionError("test write denied")
        return original_write(path, data)

    def replace(path, destination):
        if destination == target:
            raise PermissionError("test replace denied")
        return original_replace(path, destination)

    with monkeypatch.context() as blocked:
        if failure == "manifest_readonly":
            mode = target.stat().st_mode
            target.chmod(stat.S_IREAD)
            try:
                status = run(rows)
            finally:
                target.chmod(mode)
        else:
            if failure.endswith("_write"):
                blocked.setattr(Path, "write_bytes", write)
            else:
                blocked.setattr(Path, "replace", replace)
            status = run(rows)

    assert {path: path.read_bytes() for path in files} == original
    output = capsys.readouterr()
    assert status == 1
    assert target.name in output.err
    assert not output.out
    assert run(rows) == 0
    for path in clips:
        before = original[path]
        assert path.read_bytes() != before
        assert sf.info(path).frames == sf.info(io.BytesIO(before)).frames
    assert json.loads(manifest.read_text(encoding="utf-8"))["clips"][0]["sha256"] == sha(clips[0])


def test_corrector_respects_gps_publisher_lock(audit_bank, capsys):
    clips, manifest, rows, run = audit_bank
    files = (*clips, manifest)
    original = [path.read_bytes() for path in files]
    lock = manifest.parent / ".gps-pack-publishing"
    lock.mkdir()

    assert run(rows) == 1
    assert lock.name in capsys.readouterr().err
    assert lock.is_dir()
    assert [path.read_bytes() for path in files] == original
    lock.rmdir()
    assert run(rows) == 0
