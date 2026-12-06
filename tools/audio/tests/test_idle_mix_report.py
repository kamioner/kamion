import json
import sys

import numpy as np
import soundfile as sf

import idle_mix_report
import idle_render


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
