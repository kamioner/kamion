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

def test_scene_collision_profiles(monkeypatch, tmp_path):
    from ktl.grid import bbox_of

    profile = np.arange(513, dtype=float) / 100 + 115
    monkeypatch.setattr(seam, "collision_rows", lambda world, side: [profile])
    raw = _grid(115.)
    for tile, side in (("podlaskie-092-092", "north"), ("podlaskie-090-108", "east")):
        locked, info = seam.lock_tile(tile, raw, bbox_of(tile), derived_root=tmp_path)
        assert info["side"] == side and info["max_abs_m"] == 0
        rows = locked if side == "north" else locked.T[::-1]
        np.testing.assert_array_equal(rows[0, ::4], profile)
        np.testing.assert_allclose(rows[0, 2::4], (profile[:-1] + profile[1:]) / 2)
        np.testing.assert_allclose(rows[8], (rows[0] + 115) / 2)
        assert np.all(rows[16:] == 115)
    assert np.all(raw == 115)


def test_scene_locks_discovered_from_data_multi_side(tmp_path):
    from ktl.grid import bbox_of

    east_world = tmp_path / "dw671-jezewo-01" / "world"
    south_world = tmp_path / "s8-12" / "world"
    east_world.mkdir(parents=True)
    south_world.mkdir(parents=True)
    east_conf = _grid(140.0)
    east_conf[:, 0] = 139.55
    south_conf = _grid(140.0)
    south_conf[0, :] = 139.35
    south_conf[0, -1] = 139.55  # shared SE corner matches east scene
    np.save(east_world / "terrain_conformed.npy", east_conf)
    np.save(south_world / "terrain_conformed.npy", south_conf)

    tile = "podlaskie-086-099"
    specs = seam.scene_locks_for_tile(tile, bbox_of(tile), derived_root=tmp_path, refresh=True)
    assert [(s["side"], s["scene"], s["collision"]) for s in specs] == [
        ("south", "s8-12", False),
        ("east", "dw671-jezewo-01", False),
    ]

    raw = _grid(140.0)
    locked, report = seam.lock_tile(tile, raw, bbox_of(tile), derived_root=tmp_path)
    assert report is not None and len(report["locks"]) == 2
    assert {r["scene"] for r in report["locks"]} == {"dw671-jezewo-01", "s8-12"}
    assert all(r["max_abs_m"] == 0.0 and r["over_5cm"] == 0 for r in report["locks"])
    np.testing.assert_array_equal(locked[:, -1], east_conf[:, 0])
    np.testing.assert_array_equal(locked[-1, :], south_conf[0, :])
    assert locked[1000, 1000] == 140.0
    assert np.all(raw == 140.0)


def test_collision_rows_all_four_sides(monkeypatch, tmp_path):
    from qa import route_obstacles

    calls = []

    def fake_read_glb(path, nodes):
        calls.append(path.name)
        name = path.stem.split("_")
        ci, cj = int(name[1]), int(name[2])
        x0, x1 = -1024 + ci * 256, -1024 + (ci + 1) * 256
        n0, n1 = 1024 - (cj + 1) * 256, 1024 - cj * 256
        verts = []
        for e in np.arange(x0, x1 + 1, 4, dtype=float):
            for n in (n0, n0 + 4, n1 - 4, n1):
                h = 100.0 + (e + 1024) * 0.001 + (1024 - n) * 0.002
                verts.append((e, n, h))
                verts.append((e, n, h - 10.0))  # skirt below surface must be ignored
        for n in np.arange(n0, n1 + 1, 4, dtype=float):
            for e in (x0, x0 + 4, x1 - 4, x1):
                h = 100.0 + (e + 1024) * 0.001 + (1024 - n) * 0.002
                verts.append((e, n, h))
                verts.append((e, n, h - 10.0))
        return [("terrain_lod2", "m", np.array(verts), np.zeros((0, 3), int))]

    monkeypatch.setattr(route_obstacles, "read_glb", fake_read_glb)
    grid_pos = np.arange(0, 2049, 4, dtype=float)

    rows_n = seam.collision_rows(tmp_path, "north")
    np.testing.assert_allclose(rows_n[0], 100.0 + grid_pos * 0.001 + 2048 * 0.002)
    np.testing.assert_allclose(rows_n[1], 100.0 + grid_pos * 0.001 + 2044 * 0.002)

    rows_s = seam.collision_rows(tmp_path, "south")
    np.testing.assert_allclose(rows_s[0], 100.0 + grid_pos * 0.001)
    np.testing.assert_allclose(rows_s[1], 100.0 + grid_pos * 0.001 + 4 * 0.002)

    rows_e = seam.collision_rows(tmp_path, "east")
    np.testing.assert_allclose(rows_e[0], 100.0 + grid_pos * 0.002)
    np.testing.assert_allclose(rows_e[1], 100.0 + 4 * 0.001 + grid_pos * 0.002)

    rows_w = seam.collision_rows(tmp_path, "west")
    np.testing.assert_allclose(rows_w[0], 100.0 + 2048 * 0.001 + grid_pos * 0.002)
    np.testing.assert_allclose(rows_w[1], 100.0 + 2044 * 0.001 + grid_pos * 0.002)


def test_real_derived_discovery_includes_086_099_and_092_106():
    if not seam.DERIVED_ROOT.is_dir():
        return
    s_086 = seam.scene_locks_for_tile("podlaskie-086-099")
    assert {(s["side"], s["scene"]) for s in s_086} == {
        ("east", "dw671-jezewo-01"),
        ("south", "s8-12"),
    }
    assert all(s["collision"] for s in s_086)
    s_092 = seam.scene_locks_for_tile("podlaskie-092-106")
    assert {(s["side"], s["scene"]) for s in s_092} == {
        ("east", "dk65-10"),
        ("north", "knyszyn-s"),
        ("west", "dw671-tykocin-02"),
    }
    assert all(s["collision"] for s in s_092)
