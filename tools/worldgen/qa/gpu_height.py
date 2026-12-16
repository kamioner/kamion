"""Opt-in experiment. Never promote unchecked GPU results into tile products."""
import warnings

import numpy as np


def quantize(z, offset, scale):
    import cupy as cp

    free, total = cp.cuda.runtime.memGetInfo()
    if z.dtype != np.float64 or total - free + 8 * z.nbytes + 256 * 2**20 > 7_000_000_000:
        raise MemoryError("outside GPU experiment budget or unsupported dtype")
    values = cp.asarray(z)
    values -= offset
    values /= scale
    cp.rint(values, out=values)
    values[cp.isnan(values)] = 0
    return cp.asnumpy(cp.clip(values, 0, 65535).astype(cp.uint16))


def checked_encode(cpu, z):
    expected, meta = cpu(z)
    try:
        actual = quantize(z, meta["offset_m"], meta["scale_m_per_unit"])
        if actual.dtype != expected.dtype or not np.array_equal(expected, actual):
            raise ValueError("R16 mismatch")
    except Exception as exc:
        warnings.warn(f"CPU fallback: {exc}", RuntimeWarning)
        return expected, meta, False
    return actual, meta, True
