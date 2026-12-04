"""Regression coverage for B-343: keep all inputs in the selected bank."""

import json
import sys

import numpy as np
import pytest
import soundfile as sf

import el_verify


def write_bank(root, manifest_path, label, peak, add_harmonic=False):
    sample_rate = 48_000
    time = (np.arange(3 * sample_rate) + 0.5) / sample_rate
    rpm_grid = [600, 900]
    clips = []
    for perspective in ("ext", "cab"):
        for layer in ("off", "on"):
            for rpm in rpm_grid:
                cell = f"{perspective}_{layer}_{rpm}"
                path = f"Clips/{cell}.wav"
                tone = np.cos(2 * np.pi * rpm / 20 * time)
                if add_harmonic and rpm == 900:
                    tone += 0.4 * np.cos(2 * np.pi * 6 * rpm / 20 * time)
                (root / path).parent.mkdir(parents=True, exist_ok=True)
                sf.write(root / path, peak * tone / np.abs(tone).max(), sample_rate, subtype="FLOAT")
                clips.append(dict(kind="engine", perspective=perspective, layer=layer,
                                  name=f"{label}_{cell}", file=path, rpm=rpm, rpm_exact=rpm,
                                  source="test", pitch_ratio=1.0))

    sfx_path = "Clips/loop.wav"
    sf.write(root / sfx_path, peak * np.cos(2 * np.pi * 60 * time), sample_rate, subtype="FLOAT")
    manifest = root / manifest_path
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps(dict(clips=clips, rpm_grid=rpm_grid,
                                        sfx=[dict(name=f"{label}_loop", file=sfx_path, loop=True)])),
                        encoding="utf-8")
    return {root / clip["file"] for clip in clips} | {root / sfx_path}


def test_full_report_reads_only_the_selected_root(tmp_path, monkeypatch):
    default = tmp_path / "default"
    alternative = tmp_path / "alternative"
    manifest_path = el_verify.MAN.relative_to(el_verify.ROOT)
    default_files = write_bank(default, manifest_path, "default", 0.95)
    alternative_files = write_bank(alternative, manifest_path, "alternative", 0.1, add_harmonic=True)
    monkeypatch.setattr(el_verify, "ROOT", default)
    monkeypatch.setattr(el_verify, "MAN", default / manifest_path)

    read_wav = sf.read
    reads = set()

    def record_read(path, *args, **kwargs):
        reads.add(path)
        return read_wav(path, *args, **kwargs)

    monkeypatch.setattr(sf, "read", record_read)

    def verify(label, *args):
        out = tmp_path / label
        monkeypatch.setattr(el_verify, "OUT", out)
        monkeypatch.setattr(sys, "argv", ["el_verify.py", *args])
        reads.clear()
        code = el_verify.main()
        rows = json.loads((out / "verify.json").read_text(encoding="utf-8"))
        timbre = json.loads((out / "timbre.json").read_text(encoding="utf-8"))
        for perspective in ("ext", "cab"):
            assert (out / f"grid_{perspective}.png").stat().st_size > 0
        assert len(rows) == 9
        assert all(row["name"].startswith(f"{label}_") for row in rows)
        print(f"{label}: exit={code}, engine_peak={rows[0]['peak_dbfs']:.2f} dBFS, "
              f"sfx_peak={rows[-1]['peak_dbfs']:.2f} dBFS, "
              f"timbre_ext_off={timbre['ext_off']['mean_db']:.2f} dB, "
              f"wav_roots={sorted({path.relative_to(tmp_path).parts[0] for path in reads})}")
        return code, rows, timbre, reads.copy()

    default_code, default_rows, default_timbre, default_reads = verify("default")
    alt_code, alt_rows, alt_timbre, alt_reads = verify("alternative", "--root", str(alternative))

    assert default_reads == default_files
    assert alt_reads == alternative_files
    assert default_code == 1
    assert alt_code == 0
    assert [row["peak_dbfs"] for row in default_rows] == pytest.approx([-0.4455] * 9, abs=0.01)
    assert [row["peak_dbfs"] for row in alt_rows] == pytest.approx([-20] * 9, abs=0.01)
    assert alt_timbre["ext_off"]["mean_db"] > default_timbre["ext_off"]["mean_db"]
