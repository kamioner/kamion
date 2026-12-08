import sys

import numpy as np
import pytest
import soundfile as sf

import idle_diag


def test_short_wav_rejects_default_lift_before_analysis(tmp_path, monkeypatch):
    sample_rate = 48_000
    wav = tmp_path / "short.wav"
    sf.write(wav, np.zeros(23 * sample_rate, dtype=np.int16), sample_rate)
    out = tmp_path / "diag"
    monkeypatch.setattr(sys, "argv", ["idle_diag.py", str(wav), str(out)])

    def unexpected_analysis(*args):
        pytest.fail("All windows must be validated before the first spectrum")

    monkeypatch.setattr(idle_diag, "welch_db", unexpected_analysis)
    with pytest.raises(SystemExit) as exc:
        idle_diag.main()

    assert "lift: requested range 16.5–26.0 s" in str(exc.value)
    assert "23 s (1104000 samples at 48000 Hz)" in str(exc.value)
    assert not out.exists()
