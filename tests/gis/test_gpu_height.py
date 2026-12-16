"""Bitwise R16 controls and fail-closed optional CUDA experiment."""
import os
from pathlib import Path

import numpy as np
import pytest

import terrain
from qa import gpu_height


@pytest.mark.parametrize("failure", ["error", "mismatch"])
def test_gpu_fallback(monkeypatch, failure):
    def broken(z, offset, scale):
        if failure == "error":
            raise ImportError("no CuPy")
        return np.zeros_like(z, dtype="<u2")

    monkeypatch.setattr(gpu_height, "quantize", broken)
    z = np.array([[1., np.nan, -2.]])
    with pytest.warns(RuntimeWarning, match="CPU fallback"):
        q, meta, used = gpu_height.checked_encode(terrain.encode_u16, z)
    expected, encoding = terrain.encode_u16(z)
    assert not used and meta == encoding and q.tobytes() == expected.tobytes()


@pytest.mark.skipif(os.getenv("KAMION_GPU") != "1", reason="opt-in CUDA hardware")
def test_cuda_r16():
    if os.name == "nt" and Path(".gpu/lib/nvidia/cuda_nvrtc/bin").exists():
        dll = os.add_dll_directory(str(Path(".gpu/lib/nvidia/cuda_nvrtc/bin").resolve()))
    for z in [np.array([np.nan, -100., 0., 0.5, 1.5, 2.5, 65535.]),
              np.random.default_rng(42).normal(size=(2049, 2049))]:
        expected, encoding = terrain.encode_u16(z)
        q, meta, used = gpu_height.checked_encode(terrain.encode_u16, z)
        assert used and meta == encoding and q.tobytes() == expected.tobytes()
    assert gpu_height.quantize(z=np.array([.5, 1.5, 2.5]), offset=0., scale=1.).tolist() == [0, 2, 2]
