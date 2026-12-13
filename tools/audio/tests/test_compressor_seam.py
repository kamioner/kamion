"""B-144: default render_all compressor bank, before Unity import."""

import numpy as np
from scipy import signal

import sfx_layers as sl


def rms_db(x):
    return 10 * np.log10(np.mean(x ** 2))


def test_compressor_seam():
    # Match render_all: normalize exterior first, then filter and limit the cab.
    raw = sl.compressor_loop(seed=63)
    ext = raw * (10 ** (-6 / 20) / np.max(np.abs(raw)))
    cab = sl.cab_filter(ext, True, "mech")
    cab *= min(1, 10 ** (-1 / 20) / np.max(np.abs(cab)))

    # Baseline jump (PCM steps), absolute DC and whole-loop RMS at 5f2bc53ad.
    for name, samples, jump, dc, level in (
        ("ext", ext, 21, 0.008031176884969075, -19.989496),
        ("cab", cab, 20, 0.000015213330586751302, -18.404764),
    ):
        assert sl.FS == 48000 and samples.shape == (96000,), name
        # FLOAT -> PCM_16 as in the audited WAVs, without requiring libsndfile.
        x = np.floor(samples.astype(np.float32) * 32768).astype(float) / 32768
        window = sl.FS // 20
        # WORKING_VALUE tolerances for seam and full-clip level, respectively.
        assert abs(rms_db(x[:window]) - rms_db(x[-window:])) < 0.25, name
        assert abs(rms_db(x) - level) < 0.25, name
        assert abs(x[0] - x[-1]) <= jump / 32768, name
        assert abs(x.mean()) <= dc, name
        assert np.max(np.abs(signal.resample_poly(x, 4, 1))) <= 10 ** (-1 / 20), name
