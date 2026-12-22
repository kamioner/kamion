#!/usr/bin/env python3
"""Regresja bezstratnej spójności pośrednich plików chunk_*.low.glb z chunk_*.glb.
Bez compact=True nie pojawia się stratna podwójna kwantyzacja NORMAL (int8) i COLOR_0 (uint8),
dzięki czemu deduplikacja siatek Low <-> High przy imporcie Unity łapie 100 % wspólnych warstw.
"""
from __future__ import annotations

import json
import struct
import sys
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from terrain_mesh.gltf import GLB  # noqa: E402


def _parse_glb_json(data: bytes) -> dict:
    magic, _, _ = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67
    jlen, _ = struct.unpack_from("<II", data, 12)
    return json.loads(data[20 : 20 + jlen].decode("utf-8"))


def test_low_glb_non_compact_matches_high_attribute_types():
    mats = {"terrain_grass": {"color": [0.2, 0.3, 0.1], "rough": 0.9, "metal": 0.0}}
    prim = {
        "V": np.array([[0.0, 0.0, 0.0], [4.0, 0.0, 0.3], [0.0, 4.0, 0.7]], dtype=np.float64),
        "T": np.array([[0, 1, 2]], dtype=np.int64),
        "N": np.array([[0.1234, -0.2345, 0.9642], [0.0111, 0.0222, 0.9997], [-0.0555, 0.1111, 0.9922]], dtype=np.float64),
        "COL": np.array([[0.25, 0.50, 0.75, 1.0], [0.12, 0.34, 0.56, 1.0], [0.89, 0.67, 0.45, 1.0]], dtype=np.float64),
        "UV": np.array([[0.0, 0.0], [1.0, 0.0], [0.0, 1.0]], dtype=np.float64),
        "mat": "terrain_grass",
    }
    g_hi = GLB(mats, compact=False)
    g_hi.add_mesh("terrain_lod2", [prim])
    b_hi = g_hi.bytes({"variant": "high"})

    g_lo = GLB(mats, compact=False)
    g_lo.add_mesh("terrain_lod2", [prim])
    b_lo = g_lo.bytes({"variant": "low"})

    j_hi = _parse_glb_json(b_hi)
    j_lo = _parse_glb_json(b_lo)
    assert "KHR_mesh_quantization" not in j_lo.get("extensionsRequired", [])
    a_hi = j_hi["meshes"][0]["primitives"][0]["attributes"]
    a_lo = j_lo["meshes"][0]["primitives"][0]["attributes"]
    assert j_lo["accessors"][a_lo["NORMAL"]]["componentType"] == 5126
    assert j_lo["accessors"][a_lo["COLOR_0"]]["componentType"] == 5123
    assert j_lo["accessors"][a_lo["NORMAL"]]["componentType"] == j_hi["accessors"][a_hi["NORMAL"]]["componentType"]
    assert j_lo["accessors"][a_lo["COLOR_0"]]["componentType"] == j_hi["accessors"][a_hi["COLOR_0"]]["componentType"]
    # Bufory wierzchołków i indeksów identyczne co do bajtu
    assert b_lo[20 + struct.unpack_from("<I", b_lo, 12)[0] :] == b_hi[20 + struct.unpack_from("<I", b_hi, 12)[0] :]


def test_build_world_exports_non_compact_low_glb():
    src = (ROOT / "tools" / "worldgen" / "roads" / "build_world.py").read_text(encoding="utf-8")
    assert "glb_lo = GLB(glb_materials(w.region), compact=False)" in src
    assert "glb_lo = GLB(glb_materials(w.region), compact=True)" not in src
