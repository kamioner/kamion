"""Offline acceptance of the recorded engine grid (B-342)."""

import json
import math
import sys

import numpy as np
import pytest
import soundfile as sf

import el_verify


RPM_GRID = [600, 900, 1200, 1500, 1800, 2100]
ROWS = ("ext_off", "ext_on", "cab_off", "cab_on")


@pytest.fixture
def engine_clips(tmp_path):
    time = np.arange(48000) / 48000
    for rpm in RPM_GRID:
        sf.write(tmp_path / f"{rpm}.wav", 0.1 * np.sin(2 * np.pi * rpm / 20 * time), 48000)
    return [
        {"kind": "engine", "perspective": perspective, "layer": layer, "rpm": rpm,
         "source": "synthetic", "file": f"{rpm}.wav"}
        for perspective in ("ext", "cab")
        for layer in ("off", "on")
        for rpm in reversed(RPM_GRID)
    ]


def run_verify(tmp_path, monkeypatch, capsys, clips, rpm_grid, *args):
    manifest = tmp_path / el_verify.MAN.relative_to(el_verify.ROOT)
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps({"clips": clips, "rpm_grid": rpm_grid, "sfx": []}), encoding="utf-8")
    monkeypatch.setattr(el_verify, "OUT", tmp_path / "verify")
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(tmp_path), *args])

    def reject_constant(value):
        pytest.fail(f"Invalid JSON constant: {value}")

    code = el_verify.main()
    _, payload = capsys.readouterr().out.split(": ", 1)
    assert not el_verify.OUT.exists()
    return code, json.loads(payload, parse_constant=reject_constant)


@pytest.mark.parametrize("args", [("--timbre-only",), ()], ids=["timbre", "full"])
def test_empty_grid_reports_all_missing_rpms(tmp_path, monkeypatch, capsys, args):
    code, report = run_verify(tmp_path, monkeypatch, capsys, [], [], *args)
    assert code == 1
    assert tuple(report) == ROWS
    for row in report.values():
        assert row["status"] == "incomplete"
        assert row["missing_rpms"] == RPM_GRID
        assert row["steps_db"] == []
        assert row["mean_db"] is None


def test_partial_grid_reports_missing_row_and_cell(tmp_path, monkeypatch, capsys, engine_clips):
    clips = [
        clip for clip in engine_clips
        if (clip["perspective"], clip["layer"]) != ("cab", "on")
        and (clip["perspective"], clip["layer"], clip["rpm"]) != ("ext", "off", 1200)
    ]
    declared = [rpm for rpm in RPM_GRID if rpm != 1200]
    code, report = run_verify(tmp_path, monkeypatch, capsys, clips, declared, "--timbre-only")
    assert code == 1
    assert report["ext_off"]["missing_rpms"] == [1200]
    assert report["ext_off"]["mean_db"] is None
    assert report["ext_off"]["steps_db"] == []
    assert report["cab_on"]["missing_rpms"] == RPM_GRID
    assert report["cab_off"]["status"] == "complete"
    assert len(report["cab_off"]["steps_db"]) == 5


def test_duplicate_and_extra_rpms_are_reported(tmp_path, monkeypatch, capsys, engine_clips):
    clip = engine_clips[0]
    clips = [*engine_clips, clip, dict(clip, rpm=2200)]
    code, report = run_verify(tmp_path, monkeypatch, capsys, clips, RPM_GRID, "--timbre-only")
    assert code == 1
    assert report["ext_off"]["status"] == "incomplete"
    assert report["ext_off"]["missing_rpms"] == []
    assert report["ext_off"]["duplicate_rpms"] == [clip["rpm"]]
    assert report["ext_off"]["unexpected_rpms"] == [2200]


def test_complete_grid_keeps_all_timbre_steps(tmp_path, monkeypatch, capsys, engine_clips):
    code, report = run_verify(tmp_path, monkeypatch, capsys, engine_clips, RPM_GRID, "--timbre-only")
    assert code == 0
    for row in report.values():
        assert row["status"] == "complete"
        assert row["missing_rpms"] == []
        assert len(row["steps_db"]) == 5
        assert math.isfinite(row["mean_db"])
