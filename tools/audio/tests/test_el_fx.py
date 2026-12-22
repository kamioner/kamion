"""GR-N (mistral-naprawy-audio-narzedzia-s25): el_fx.py must exit non-zero when any clip FAILs its check,
and a FAIL clip must not be left as importer input (no WAV in Clips/sfx, no entry in el_manifest.json —
VehicleAudioImporter copies exactly the files listed in the manifest).

main() is run with the heavy IO monkeypatched: one authored FX entry whose process() result is fully
synthesised in-process, empty REGEN-03 picks, and procedural turbo loops replaced by a clean synthetic
loop. No ElevenLabs file is read, no new recording is generated.
Without the fix main() returns None (always exit 0) and the FAIL WAV + manifest entry stay behind.
"""

import json
import sys
from pathlib import Path

import numpy as np
import pytest

import el_fx
import el_prepare
import turbo2

FS = el_prepare.FS


def _quiet_loop() -> np.ndarray:
    # 100 Hz sine + small noise floor (so the 4 kHz seam-spike metric has a real floor), length 2 s + 1 sample
    rng = np.random.default_rng(11)
    t = np.arange(int(2 * FS) + 1) / FS
    return 0.05 * np.sin(2 * np.pi * 100.0 * t) + 0.002 * rng.standard_normal(len(t))


def _failing_oneshot() -> np.ndarray:
    rng = np.random.default_rng(3)
    return 0.5 * rng.standard_normal(int(FS))  # hard start: check() edge_start > 0.01 -> FAIL


def _passing_oneshot() -> np.ndarray:
    t = np.arange(int(FS)) / FS
    x = 0.05 * np.sin(2 * np.pi * 440.0 * t)
    x[:480] *= np.linspace(0, 1, 480)   # fade-in: edge_start < 0.01
    x[-480:] = 0.0                      # edge_end = 0
    return x


def _install(tmp_path, monkeypatch, process_fn):
    src = tmp_path / "src"
    src.mkdir()
    (src / "generation-manifest.json").write_text("[]", encoding="utf-8")
    out = tmp_path / "out"
    out.mkdir()
    (out / "el_manifest.json").write_text(json.dumps({"sfx": [], "prompts": {}}), encoding="utf-8")
    art = tmp_path / "art"
    monkeypatch.setattr(el_fx, "OUT", out)
    monkeypatch.setattr(el_prepare, "OUT", out)      # write() resolves OUT in el_prepare's globals
    monkeypatch.setattr(el_prepare, "ROOT", tmp_path)  # write() returns p.relative_to(ROOT)
    monkeypatch.setattr(el_fx, "ART", art)
    monkeypatch.setattr(el_fx, "synth_lufs", lambda: {})
    monkeypatch.setattr(el_fx, "regen03_fx", lambda src: [])
    monkeypatch.setattr(el_fx, "process", process_fn)
    monkeypatch.setattr(el_fx, "FX", [{"name": "el_test_clip", "src": "TEST (1).wav", "kind": "oneshot",
                                       "persp": "both", "target": -30.0}])
    monkeypatch.setattr(el_fx, "TURBO", {"whine": None, "rush": None})
    monkeypatch.setattr(el_fx, "TURBO_LUFS", {"whine": -60.0, "rush": -60.0})
    monkeypatch.setattr(turbo2, "whine_loop", _quiet_loop)
    monkeypatch.setattr(turbo2, "rush_loop", _quiet_loop)
    monkeypatch.setattr(el_fx, "cab_filter", lambda y, loop, prof: y)
    monkeypatch.setattr(sys, "argv", ["el_fx.py", "--src", str(src)])
    return out, art


def _manifest_names(out: Path) -> list[str]:
    man = json.loads((out / "el_manifest.json").read_text(encoding="utf-8"))
    return [s["name"] for s in man["sfx"]]


def test_main_returns_1_and_leaves_no_fail_input(tmp_path, monkeypatch, capsys):
    out, art = _install(tmp_path, monkeypatch, lambda src, c: (_failing_oneshot(), {}))

    rc = el_fx.main()

    assert rc == 1
    # the FAIL WAV is not left in Clips/ and not listed in the manifest (importer input)
    assert not (out / "Clips" / "sfx" / "el_test_clip.wav").exists()
    names = _manifest_names(out)
    assert "el_test_clip" not in names
    assert "el_turbo_whine_loop" in names  # passing clips are still written and listed
    # the report is still written and marks the FAIL
    fx_txt = (art / "fx.txt").read_text(encoding="utf-8")
    assert "el_test_clip" in fx_txt and "FAIL" in fx_txt
    rows = json.loads((art / "fx.json").read_text(encoding="utf-8"))
    row = next(r for r in rows if r["name"] == "el_test_clip")
    assert row["ok"] is False
    out_txt = capsys.readouterr().out
    assert "FAIL" in out_txt


def test_main_returns_0_when_all_clips_pass(tmp_path, monkeypatch, capsys):
    out, art = _install(tmp_path, monkeypatch, lambda src, c: (_passing_oneshot(), {}))

    rc = el_fx.main()

    assert rc == 0
    assert (out / "Clips" / "sfx" / "el_test_clip.wav").exists()
    assert "el_test_clip" in _manifest_names(out)
    capsys.readouterr()


def test_dunder_main_exits_with_main_status():
    src = Path(el_fx.__file__).read_text(encoding="utf-8")
    assert "sys.exit(main())" in src


if __name__ == "__main__":
    sys.exit(pytest.main([__file__, "-q"]))
