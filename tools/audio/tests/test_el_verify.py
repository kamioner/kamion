"""Offline checks for grid completeness and bank isolation."""

import json
import math
import sys

import numpy as np
import pytest
import soundfile as sf
from scipy import signal

import el_verify


def write_bank(root, manifest_path, label, peak, add_harmonic=False):
    sample_rate = 48_000
    time = (np.arange(3 * sample_rate) + 0.5) / sample_rate
    rpm_grid = list(el_verify.GRID)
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
    loop_count = 4 * len(el_verify.GRID) + 1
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
        assert len(rows) == loop_count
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
    assert [row["peak_dbfs"] for row in default_rows] == pytest.approx([-0.4455] * loop_count, abs=0.01)
    assert [row["peak_dbfs"] for row in alt_rows] == pytest.approx([-20] * loop_count, abs=0.01)
    assert alt_timbre["ext_off"]["mean_db"] > default_timbre["ext_off"]["mean_db"]


def test_full_report_replaces_previous_report_for_unmeasurable_sfx(tmp_path, monkeypatch, capsys):
    root = tmp_path / "bank"
    out = tmp_path / "verify"
    clip = root / "Clips/loop.wav"
    write_bank(root, el_verify.MAN.relative_to(el_verify.ROOT), "test", 0.1)
    monkeypatch.setattr(el_verify, "OUT", out)
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(root)])
    verify = out / "verify.json"

    def reject_constant(value):
        pytest.fail(f"Invalid JSON constant: {value}")

    assert el_verify.main() == 0
    valid_report = verify.read_bytes()
    control = json.loads(valid_report, parse_constant=reject_constant)
    assert len(control) == 25 and all(row["pass"] for row in control)
    samples, rate = sf.read(clip)
    nonfinite = samples.copy()
    nonfinite[rate // 2] = np.nan
    cases = (
        (np.zeros_like(samples), "requires a varying signal"),
        (np.full_like(samples, 0.1), "requires a varying signal"),
        (nonfinite, "requires finite samples"),
    )
    for invalid, reason in cases:
        verify.write_bytes(valid_report)
        sf.write(clip, invalid, rate, subtype="FLOAT")
        assert el_verify.main() == 1
        rows = json.loads(verify.read_bytes(), parse_constant=reject_constant)
        assert rows[:-1] == control[:-1]
        assert rows[-1] == {
            "name": "test_loop",
            "file": "Clips/loop.wav",
            "pass": False,
            "error": f"loop analysis {reason}",
        }
        diagnostic = capsys.readouterr().err
        assert "test_loop" in diagnostic and str(clip) in diagnostic and reason in diagnostic

    # A varying signal can have zero HF energy in the wrap window.
    samples[:rate] = samples[2 * rate:] = 0
    sf.write(clip, samples, rate, subtype="FLOAT")
    assert el_verify.main() == 0
    rows = json.loads(verify.read_bytes(), parse_constant=reject_constant)
    assert rows[-1]["pass"] and rows[-1]["seam_hf_spike_db"] is None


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


FS = 48_000


def tone(hz):
    t = np.arange(FS) / FS
    return 0.2 * np.sin(2 * np.pi * hz * t)


def test_band_levels_preserves_mono_third_octaves():
    samples = tone(630) + tone(2000)
    frequencies, power = signal.welch(samples, FS, nperseg=1 << 14)
    edges = 1000 * 2 ** ((np.arange(26) - 13.5) / 3)
    energy = [power[(frequencies >= low) & (frequencies < high)].sum()
              for low, high in zip(edges[:-1], edges[1:])]
    expected = 10 * np.log10(np.array(energy) + 1e-20)
    np.testing.assert_array_equal(el_verify.band_levels(samples, FS), expected - expected.mean())


@pytest.mark.parametrize(
    "value,reason",
    [(0.0, "a varying signal"), (0.25, "a varying signal"), (np.nan, "finite samples"), (np.inf, "finite samples")],
    ids=["silence", "dc", "nan", "inf"],
)
@pytest.mark.parametrize("options", [[], ["--timbre-only"]], ids=["full", "timbre-only"])
def test_invalid_spectrum_reports_only_affected_row(tmp_path, monkeypatch, capsys, engine_clips, value, reason, options):
    baseline = el_verify.timbre_steps({"clips": engine_clips}, tmp_path)
    cell = next(clip for clip in engine_clips
                if (clip["perspective"], clip["layer"], clip["rpm"]) == ("ext", "on", 1200))
    bad_clip = tmp_path / "invalid-spectrum.wav"
    sf.write(bad_clip, np.full(FS, value), FS, subtype="FLOAT")
    cell["file"] = bad_clip.name
    manifest = tmp_path / el_verify.MAN.relative_to(el_verify.ROOT)
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps({"clips": engine_clips, "sfx": []}), encoding="utf-8")
    output = tmp_path / "verify"
    monkeypatch.setattr(el_verify, "OUT", output)
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(tmp_path), *options])
    prior_report = json.dumps(baseline)
    timbre_path = output / "timbre.json"
    if not options:
        output.mkdir()
        timbre_path.write_text(prior_report, encoding="utf-8")

    assert el_verify.main() == 1
    captured = capsys.readouterr()
    report = json.loads(captured.out.split(": ", 1)[1])
    row = report.pop("ext_on")
    baseline.pop("ext_on")
    assert report == baseline
    assert row["status"] == "error"
    assert row["steps_db"] == []
    assert row["mean_db"] is None
    assert row["error"] == f"ext_on/1200 rpm: {bad_clip}: timbre analysis requires {reason}"
    assert captured.err == f"FAIL: {row['error']}\n"
    if options:
        assert not output.exists()
    else:
        assert list(output.iterdir()) == [timbre_path]
        assert timbre_path.read_text(encoding="utf-8") == prior_report


@pytest.mark.parametrize("samples,rate", [(np.tile([-1.0, 1.0], 8192), 64), (tone(630) * 1e200, FS)],
                         ids=["below-bands", "spectral-overflow"])
def test_band_levels_requires_measurable_band_energy(samples, rate):
    with pytest.raises(el_verify.TimbreSpectrumError, match="finite, positive energy in the measured bands"):
        el_verify.band_levels(samples, rate)


@pytest.mark.parametrize("right_hz", [630, 2000], ids=["identical", "different"])
@pytest.mark.parametrize("options", [[], ["--timbre-only"]], ids=["full", "timbre-only"])
def test_stereo_reports_clip_and_returns_failure(tmp_path, monkeypatch, capsys, engine_clips, right_hz, options):
    clip = tmp_path / "engine-stereo.wav"
    sf.write(clip, np.column_stack((tone(630), tone(right_hz))), FS)
    manifest = tmp_path / el_verify.MAN.relative_to(el_verify.ROOT)
    manifest.parent.mkdir(parents=True)
    engine_clips[0]["file"] = clip.name
    manifest.write_text(json.dumps({"clips": engine_clips}), encoding="utf-8")
    output = tmp_path / "verify"
    monkeypatch.setattr(el_verify, "OUT", output)
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(tmp_path), *options])

    assert el_verify.main() == 1
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err == f"FAIL: {clip}: timbre analysis requires mono (sample shape: (48000, 2))\n"
    assert not output.exists()
