import json
import sys

import numpy as np
import pytest
import soundfile as sf
from scipy import signal

import el_verify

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


@pytest.mark.parametrize("right_hz", [630, 2000], ids=["identical", "different"])
@pytest.mark.parametrize("options", [[], ["--timbre-only"]], ids=["full", "timbre-only"])
def test_stereo_reports_clip_and_returns_failure(tmp_path, monkeypatch, capsys, right_hz, options):
    clip = tmp_path / "engine-stereo.wav"
    sf.write(clip, np.column_stack((tone(630), tone(right_hz))), FS)
    manifest = tmp_path / el_verify.MAN.relative_to(el_verify.ROOT)
    manifest.parent.mkdir(parents=True)
    manifest.write_text(json.dumps({"clips": [{
        "kind": "engine", "perspective": "ext", "layer": "off", "rpm": 600,
        "file": clip.name, "source": "synthetic",
    }]}), encoding="utf-8")
    output = tmp_path / "verify"
    monkeypatch.setattr(el_verify, "OUT", output)
    monkeypatch.setattr(sys, "argv", ["el_verify.py", "--root", str(tmp_path), *options])

    assert el_verify.main() == 1
    captured = capsys.readouterr()
    assert captured.out == ""
    assert captured.err == f"FAIL: {clip}: timbre analysis requires mono (sample shape: (48000, 2))\n"
    assert not output.exists()
