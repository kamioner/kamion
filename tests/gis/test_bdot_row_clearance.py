"""B-028: final trunk clearance and ownership of BDOT stations (ADR 0222/0352)."""
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import shapely

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
from roads import pipeline  # noqa: E402,F401
from streetscape import vegetation as vg  # noqa: E402

ROW = "2BE4B432-49CD-1BF0-E053-CC2BA8C0D140:0"
# Synthetic bend, real feature seed. Coordinates in local metres.
LINE = shapely.LineString([(10, 50), (100, 50), (150, 100), (150, 190)])


def place(blocked, plan=None):
    row = {"id": ROW, "props": {"rodzaj": "rząd drzew"}, "geometry": {"coordinates": list(LINE.coords)}}
    layers = {key: [] for key in ("OT_PTLZ_A", "OT_PTRK_A", "OT_OIPR_P", "OT_PTNZ_A", "OT_PTTR_A")}
    layers["OT_OIPR_L"] = [row]
    return vg.place({"bdot10k": layers, "osm": {"nodes": []}}, (0, 0), SimpleNamespace(x0=0, y1=200),
                    np.zeros(blocked.shape, np.float32), blocked, {}, overrides=[], tree_rows=plan)[0]


def test_bend_checks_shifted_trunk_and_preserves_survivors():
    j, i = np.indices((201, 201))
    base, shifted, _, _ = vg.avenue_row_candidates(LINE, np.random.default_rng(vg._seed(ROW)))
    original = place(np.zeros(i.shape, bool))
    assert len(original) == len(base)
    # Synthetic road edge on the inside of the bend, including the clearance strip.
    road = shapely.LineString([(10, 55), (98, 55), (145, 102), (145, 190)]).buffer(4)
    blocked = shapely.intersects_xy(road, i, 200 - j)

    def rejected(points):
        x, y = np.rint(points).astype(int).T
        return blocked[200 - y, x]

    hit = rejected(shifted)
    assert np.any(hit & ~rejected(base))
    result = place(blocked)
    assert result == [t for t, drop in zip(original, hit) if not drop]
    assert result and result == place(blocked)


def test_taken_station_cannot_reappear_across_young_planting_boundary():
    blocked = np.zeros((201, 201), bool)
    original = place(blocked)
    base, shifted, _, young = vg.avenue_row_candidates(LINE, np.random.default_rng(vg._seed(ROW)))
    # Place the takeover boundary between a mature station and its displaced trunk.
    delta = shifted[:, 1] - base[:, 1]
    k = next(k for k, p in enumerate(base) if k > 0 and p[1] == 50 and abs(delta[k]) > 0.1 and young[k] is None)
    x = base[k, 0]
    # Oblique cut across the first straight. Keep the side containing the shifted trunk.
    boundary = x + delta[k] / 2
    zone = shapely.Polygon([(-300, -300), (boundary + 350, -300), (boundary - 250, 300), (-300, 300)])
    if delta[k] < 0:
        zone = shapely.box(-400, -400, 500, 500).difference(zone)
    assert zone.contains(shapely.Point(base[k])) and not zone.contains(shapely.Point(shifted[k]))
    plan = dict(handled=set(), fallback={"bdot:" + ROW: LINE.difference(zone)}, cuts=[],
                rows=[], height_m={}, report={})
    result = place(blocked, plan)
    assert original[k] not in result
    assert result and result == [t for t, p in zip(original, base) if not zone.contains(shapely.Point(p))]
