import json
import os
from pathlib import Path
from statistics import median
from time import perf_counter

import numpy as np
from gpu_height import quantize


def cpu(z, offset, scale):
    rounded = np.rint((z - offset) / scale)
    return np.clip(np.nan_to_num(rounded, nan=0), 0, 65535).astype("<u2")



if os.name == "nt":
    dll = os.add_dll_directory(str(Path(".gpu/lib/nvidia/cuda_nvrtc/bin").resolve()))
for tile in ("bialystok-bojary", "dk65-01"):
    base = Path(".gpu") / (tile + "-cpu")
    meta = json.loads((base / "Data/Regions" / tile / "terrain.json").read_text())["encoding"]
    offset, scale = meta["offset_m"], meta["scale_m_per_unit"]
    expected = np.fromfile(base / meta["file"], "<u2").reshape(2049, 2049)
    z = offset + scale * expected
    for name in ("cpu", "gpu"):
        samples = []
        for i in range(11):
            start = perf_counter()
            q = cpu(z, offset, scale) if name == "cpu" else quantize(z, offset, scale)
            samples.append(1000 * (perf_counter() - start))
            np.testing.assert_array_equal(q, expected)
        print(tile, name, "median_ms", median(samples[1:]), "samples_ms", samples)
