"""Regression cases from the Podlasie seam audit."""
import json
from pathlib import Path
import sys

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from roads import seam_taper as st
from build_region import apply_seam_profile
from terrain import sample


def test_corner_and_interior_junction():
    east = dict(axis="x", at=717579, lo=570623, hi=572671)
    north = dict(axis="y", at=572671, lo=715531, hi=717579)
    cut = (717578.966, 572671)
    assert st.on_seam(cut, north)
    assert not st.on_seam(cut, east)
    next_north = dict(north, at=574719)
    assert not st.on_seam((717462.297, 574719.046), next_north)
    assert st.on_seam((717463.493, 574719), next_north)


def test_paired_profiles_reproduce_graph():
    profiles = json.loads((ROOT / "Data/Overrides/nmt_seams.authored.json").read_bytes())
    for row in profiles:
        samples = []
        for tile in row["tiles"]:
            graph = json.loads((ROOT / "Data/Regions" / tile / "roads.graph.json").read_bytes())
            grid = np.full((2049, 2049), np.nan)
            assert row["way"] in apply_seam_profile(tile, graph["bbox"], grid)
            node, = [n for n in graph["nodes"] if n["id"].startswith(f"Bw{row['way']}:")
                     and n["y"] == row["northing"]]
            height = sample(grid, graph["bbox"], node["x"], node["y"])
            assert round(height, 2) == node["z_terrain"]
            samples.append((node["x"], height))
        assert samples[0] == samples[1]
