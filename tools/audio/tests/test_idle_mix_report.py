import json
import sys
from hashlib import sha256

import numpy as np
import pytest
import soundfile as sf

import idle_mix_report
import idle_render


@pytest.mark.parametrize("existing", [False, True], ids=["new", "existing"])
@pytest.mark.parametrize(
    ("frame_count", "has_pull", "missing", "condition"),
    [
        (600, True, "coast window", "> 6.00 s"),
        (400, True, "coast phase", "phase=coast"),
        (900, False, "pull window", "> 0.50 s"),
    ],
    ids=["interrupted-coast", "no-coast", "no-pull"],
)
def test_incomplete_capture_preserves_report(
    tmp_path, monkeypatch, capsys, frame_count, has_pull, missing, condition, existing
):
    capture = tmp_path / "interrupted.csv"
    rows = ["sources;engCabFixture", "fields"]
    for frame in range(frame_count):
        phase = ("pull" if has_pull else "idle") if frame < 400 else "coast"
        rows.append(f"{frame / 100:.2f};{phase};1100;0;0;0;0;9;36;11|0;-")
    capture.write_text("\n".join(rows) + "\n", encoding="utf-8")
    out = tmp_path / "report"
    if existing:
        out.mkdir()
        for product in ("mix.wav", "levels.json", "spectra.png"):
            (out / product).write_bytes(product.encode("ascii"))
    before = {p.name: sha256(p.read_bytes()).hexdigest() for p in out.glob("*")}
    monkeypatch.setattr(sys, "argv", ["idle_mix_report.py", str(capture), str(out)])

    with pytest.raises(SystemExit) as exc:
        idle_mix_report.main()

    assert exc.value.code == 2
    error = capsys.readouterr().err
    assert capture.name in error
    assert missing in error
    assert condition in error
    assert out.exists() == existing
    assert {p.name: sha256(p.read_bytes()).hexdigest() for p in out.glob("*")} == before


def test_stereo_reference_matches_pcm_downmix_in_both_windows(tmp_path, monkeypatch):
    fs = idle_render.FS
    t = np.arange(25 * fs) / fs
    carrier = np.sin(2 * np.pi * 92 * t)
    left = np.rint(1600 * (1 + 0.3 * np.sin(2 * np.pi * 14 * t)) * carrier).astype(np.int16)
    right = np.rint(800 * (1 + 0.6 * np.sin(2 * np.pi * 23 * t)) * carrier).astype(np.int16)

    clip_name = "b567_engine"
    sf.write(tmp_path / f"{clip_name}.wav", left[:fs], fs)
    capture = tmp_path / "capture.csv"
    rows = ["sources;engCabFixture", "fields"]
    for frame in range(900):
        phase = "pull" if frame < 400 else "coast"
        rows.append(f"{frame / 100:.2f};{phase};1100;0;0;0;0;9;36;11|0;{clip_name}|0.3|1|1|0|0")
    capture.write_text("\n".join(rows) + "\n", encoding="utf-8")
    monkeypatch.setattr(idle_render, "DIRS", [tmp_path])
    monkeypatch.setattr(idle_render, "_cache", {})

    outputs = {}
    for name, samples in {
        "mono": left + right,
        "stereo": np.column_stack((2 * left, 2 * right)),
    }.items():
        owner = tmp_path / f"{name}.wav"
        out = tmp_path / name
        sf.write(owner, samples, fs)
        monkeypatch.setattr(sys, "argv", ["idle_mix_report.py", str(capture), str(out), "--owner", str(owner)])
        idle_mix_report.main()
        outputs[name] = {product.name: product.read_bytes() for product in out.iterdir()}

    assert outputs["stereo"].keys() == {"mix.wav", "levels.json", "spectra.png"}
    assert outputs["stereo"] == outputs["mono"]
    assert json.loads(outputs["stereo"]["levels.json"])["owner"].keys() == {"gas_am", "lift_am"}


@pytest.mark.parametrize(
    ("engine_on_coast", "turbo_on_coast"),
    [(True, True), (True, False), (False, False)],
    ids=["active", "silent-turbo", "silent-mix"],
)
def test_am_reports_no_frequency_for_silent_windows(
    tmp_path, monkeypatch, capsys, engine_on_coast, turbo_on_coast
):
    fs = idle_render.FS
    t = np.arange(25 * fs) / fs
    tone = 0.2 * (1 + 0.4 * np.sin(2 * np.pi * 14 * t)) * np.sin(2 * np.pi * 92 * t)
    sf.write(tmp_path / "tone.wav", tone[:fs], fs)
    tone[17 * fs:] = 0
    owner = tmp_path / "owner.wav"
    sf.write(owner, tone, fs)

    capture = tmp_path / "capture.csv"
    rows = ["sources;engCabFixture;turboFixture", "fields"]
    for frame in range(900):
        pulling = frame < 400
        phase = "pull" if pulling else "coast"
        engine = f"tone|{0.3 if pulling or engine_on_coast else 0}|1|1|0|0"
        turbo = f"tone|{0.3 if pulling or turbo_on_coast else 0}|1|1|0|0"
        rows.append(f"{frame / 100:.2f};{phase};1100;0;0;0;0;9;36;11|0;{engine};{turbo}")
    capture.write_text("\n".join(rows) + "\n", encoding="utf-8")
    monkeypatch.setattr(idle_render, "DIRS", [tmp_path])
    monkeypatch.setattr(idle_render, "_cache", {})

    out = tmp_path / "report"
    monkeypatch.setattr(sys, "argv", ["idle_mix_report.py", str(capture), str(out), "--owner", str(owner)])
    idle_mix_report.main()

    assert {product.name for product in out.iterdir()} == {"mix.wav", "levels.json", "spectra.png"}
    report = json.loads((out / "levels.json").read_text())
    assert json.loads(capsys.readouterr().out) == report
    json.dumps(report, allow_nan=False)
    assert report["mix"]["pull_am"][1] == 14.16015625
    assert report["owner"]["gas_am"][1] == 14.16015625
    for group, active in (("mix", engine_on_coast), ("turbo", turbo_on_coast)):
        if active:
            assert report[group]["coast_am"][1] == 14.16015625
        else:
            assert report[group]["coast_db"] == -240.0
            assert report[group]["coast_am"] == [0.0, None]
    assert report["owner"]["lift_am"] == [0.0, None]
