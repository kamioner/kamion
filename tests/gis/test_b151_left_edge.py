"""B-151: actual travel-left positions, independent of the QA pair ordering."""
import sys
from pathlib import Path

import numpy as np
import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen"))
from qa import seams
from roads import standards


def test_b151_left_edge(monkeypatch):
    monkeypatch.setattr(standards, "GAMEPLAY_LANE_WIDEN_M", standards.GAMEPLAY_LANE_WIDEN_DEFAULT_M)
    tiles = [seams.load_tile(key) for key in ("s8-05", "s8-06")]
    pairs = seams.adjacent_pairs(tiles)
    nets = seams.build_nets(tiles, pairs, trims=True)
    # EPSG:2180, fixed OSM cut and travel-left normal of w251431118.
    cut = np.array([759826.615, 595199.000])
    normal = np.array([-0.308887, 0.951099])
    for tile in tiles:
        net = nets[tile.id]
        crossing, = [x for x in seams.crossings(tile, pairs[0][2], net) if x.osm_way == 251431118]
        params = crossing.params
        chain, = [c for c in net.chains if c.id == crossing.chain]
        end = min((0, -1), key=lambda i: np.linalg.norm(chain.line.p[i] + tile.origin - cut))
        axis = (chain.line.p[end] + tile.origin - cut) @ normal
        sec = net.sec_list[int(chain.sec_idx[end])]
        hw = float(chain.hw[end])
        direction = int(chain.dirn[end])
        lines = seams.MK.edge_lines(sec, hw, direction, chain.edge_line_spacing_delta_at(chain.line.s[end]))
        paint = sorted(axis + direction * float(lat) for lat, kind in lines if kind == "P-7b")
        assert direction in (-1, 1)
        assert axis == pytest.approx(-0.875, abs=0.002)
        assert np.dot(chain.line.t[end] * direction, [normal[1], -normal[0]]) > 0.99999
        assert hw == pytest.approx(4.975)
        assert paint == pytest.approx([-3.22, 3.78], abs=0.002)
        assert sec.lanes == 2
        assert np.diff(sec.lane_edges_at(hw)) == pytest.approx([3.5, 3.5])
        # QA labels refer to the direction from tile A to B.
        left, right = ("L", "P") if pairs[0][2]["normal_ab"][1] > 0 else ("P", "L")
        assert axis + params[f"krawędź asfaltu {left} [m od osi]"][0] == pytest.approx(4.60, abs=0.002)
        assert axis - params[f"krawędź asfaltu {right} [m od osi]"][0] == pytest.approx(-5.90, abs=0.002)
        assert seams.ST.shoulder_at(chain, "R" if direction > 0 else "L", end) == pytest.approx([0.05, 1.0])
