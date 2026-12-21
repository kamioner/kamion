"""Szew KTL–scena: zamek wysokości, DRIVABLE, brak bufora 8 m (karta q4-05)."""
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import LineString, box

ROOT = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(ROOT / "tools" / "worldgen"), str(ROOT / "tools" / "worldgen" / "ktl")]

from ktl import seam
from ktl.seam import pack_graph


def _grid(fill=100.0):
    return np.full((2049, 2049), fill, dtype=np.float64)


def test_lock_east_edge_matches_scene_conformed():
    ktl = _grid(120.0)
    scene = _grid(120.0)
    scene[:, 0] = 119.65
    locked = seam.lock_edge(ktl, scene, "east", taper_m=16)
    stats = seam.edge_stats(locked[:, -1], scene[:, 0])
    assert stats["max_abs_m"] == 0.0
    assert stats["over_5cm"] == 0
    # 1 m inland still carries most of the cut; 16 m inland is back to raw.
    assert abs(locked[100, -2] - 119.65) < 0.03
    assert locked[100, -17] == 120.0
    assert locked[100, 0] == 120.0


def test_raw_edge_without_lock_fails_5cm():
    ktl = _grid(120.0)
    scene = _grid(120.0)
    scene[10, 0] = 119.60
    stats = seam.edge_stats(ktl[:, -1], scene[:, 0])
    assert stats["over_5cm"] == 1
    assert stats["max_abs_m"] > seam.THRESH_M


def test_pack_graph_drops_track_and_does_not_enter_scene():
    bbox = (756491.0, 611583.0, 758539.0, 613631.0)
    roads = [
        {"osm_id": 1, "highway": "unclassified",
         "geometry": LineString([(758500.0, 612000.0), (758560.0, 612000.0)])},
        {"osm_id": 2, "highway": "track",
         "geometry": LineString([(758500.0, 612100.0), (758560.0, 612100.0)])},
        {"osm_id": 3, "highway": "residential",
         "geometry": LineString([(758530.0, 612200.0), (758547.0, 612200.0)])},
    ]
    raw, count = pack_graph(roads, bbox)
    assert raw.startswith(b"GRF1")
    payload = raw[4:]
    import json
    doc = json.loads(payload)
    ids = {edge["id"] for edge in doc["edges"]}
    assert ids == {1, 3}
    assert count == 2
    east_cm4 = int(round((bbox[2] - bbox[0]) * 25))
    for edge in doc["edges"]:
        xs = [pt[0] for pt in edge["coords_cm4"]]
        assert max(xs) <= east_cm4
        # bufor 8 m dałby współrzędne za wschodnią krawędzią kafla
        assert max(xs) < east_cm4 + 8 * 25


def test_drivable_matches_scene_graph_classes():
    roads = [
        {"highway": "unclassified"},
        {"highway": "track"},
        {"highway": "path"},
        {"highway": "footway"},
        {"highway": "service"},
    ]
    kept = {rec["highway"] for rec in seam.drivable_roads(roads)}
    assert kept == {"unclassified", "service"}


def test_closed_clip_keeps_axis_on_shared_edge():
    bbox = (756491.0, 611583.0, 758539.0, 613631.0)
    line = LineString([(758500.0, 612006.535), (758560.0, 612006.535)])
    clipped = line.intersection(box(*bbox))
    xs = [c[0] for c in clipped.coords]
    assert min(xs) >= bbox[0]
    assert max(xs) == bbox[2]

def test_scene_collision_profiles(monkeypatch):
    from ktl.grid import bbox_of

    profile = np.arange(513, dtype=float) / 100 + 115
    monkeypatch.setattr(seam, "collision_rows", lambda world, side: [profile])
    raw = _grid(115.)
    for tile, side in (("podlaskie-092-092", "north"), ("podlaskie-090-108", "east")):
        locked, info = seam.lock_tile(tile, raw, bbox_of(tile))
        assert info["side"] == side and info["max_abs_m"] == 0
        rows = locked if side == "north" else locked.T[::-1]
        np.testing.assert_array_equal(rows[0, ::4], profile)
        np.testing.assert_allclose(rows[0, 2::4], (profile[:-1] + profile[1:]) / 2)
        np.testing.assert_allclose(rows[8], (rows[0] + 115) / 2)
        assert np.all(rows[16:] == 115)
    assert np.all(raw == 115)
