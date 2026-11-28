"""Checks for shed door alignment, exclusions and chunk material budget."""

from itertools import permutations
from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from roads import build_world as BW
from roads.meshing import MeshBuf
from streetscape import barn_yards as BY, buildings_mesh as BM, verge_flora as VF
from terrain_mesh.chunks import lod_grids, sample_surface


def test_apron_links_to_open_access_without_painting_fields_or_road():
    building = shapely.box(0, 0, 14, 8)
    road = shapely.box(-8, -21, 23, -19)
    field = shapely.box(11, -19, 23, 0)
    door = (5, 8)
    wall = (np.array([0, 0]), np.array([1, 0]), np.array([0, -1]), 14, [door])
    walls = {"barn": [wall]}
    tile = shapely.box(-24, -24, 28, 24)
    hard = [building, road, field]
    paint, cards, report = BY.plan(walls, tile, hard, [road])
    assert report == {"aprons": 1, "access_paths": 1}
    apron = paint[0][0]
    assert -6 <= apron.bounds[1] <= -3
    assert apron.covers(shapely.Point(np.mean(door), -1))
    assert len(paint) == 3
    assert all(g.intersection(shapely.union_all(hard)).area == 0 for g, _ in paint)
    assert all(not shapely.MultiPoint(xy).convex_hull.intersects(shapely.union_all(hard)) for xy, *_ in cards)
    assert BY.plan(walls, tile, hard + [shapely.box(-24, -12, 28, -11)], [road])[2] == {
        "aprons": 1, "access_paths": 0,
    }
    assert not apron.equals(BY.plan({"other": [wall]}, tile, hard, [road])[0][0][0])
    hf = SimpleNamespace(x0=-24, y1=24)
    color = np.zeros((49, 53, 4), np.float32)
    blocked = np.zeros(color.shape[:2], bool)
    blocked[25, 30] = True
    assert BY.paint_ground(color, hf, paint, blocked)["soil_nodes"] > 0
    assert color[25, 30, 3] == 0
    assert np.count_nonzero(color[..., :3]) == 0


@pytest.mark.parametrize("left_id,right_id,expected_side", [(None, None, -1), ("b", "a", 1), ("a", "a", -1)])
def test_equidistant_access_targets_are_independent_of_order(left_id, right_id, expected_side):
    wall = (np.array([0, 0]), np.array([1, 0]), np.array([0, -1]), 14, [(5, 8)])
    tip = np.array([6.5 + BM.hfloat("barn:0:0", "offset") - .5,
                    -(3. + 3. * BM.hfloat("barn:0:0", "depth"))])
    left = shapely.Point(tip + [-6, -8])
    right = shapely.Point(tip + [6, -8])
    assert shapely.Point(tip).distance(left) == shapely.Point(tip).distance(right) == 10
    targets = [left, right] if left_id is None else [(left_id, left), (right_id, right)]

    ruts = []
    for order in permutations(targets):
        paint, _, stats = BY.plan({"barn": [wall]}, shapely.box(-30, -30, 30, 30),
                                  [shapely.box(0, 0, 14, 8)], order)
        assert stats == {"aprons": 1, "access_paths": 1}
        ruts.append([g for g, _ in paint[1:]])
    for first, second in zip(*ruts, strict=True):
        assert first.equals_exact(second, 0)
        assert (first.centroid.x - tip[0]) * expected_side > 0


def test_weed_cards_reuse_existing_atlas_primitive_and_follow_ground():
    buf = MeshBuf()
    vf = (VF.LAYER, VF.MAT)
    buf.add(*vf, [[-1, 1, 0], [-1, 2, 0], [-1, 1, 1]], [[0, 0]] * 3, [[0, 1, 2]])

    def keys():
        return {(chunk, layer, p["mat"]) for chunk, layers in BW.assemble(buf.parts, BW.LAYERS, 256).items()
                for layer, ps in layers.items() for p in ps}

    before = keys()
    hf = SimpleNamespace(x0=-256, y1=256)
    zc = np.full((513, 513), 100.)
    xy = np.array([[-2, 4], [-1.5, 4], [-2, 4.05], [-1.5, 4.05]])
    cards = [(xy + [x, 0], .8, "dock", np.array([0, 1])) for x in (0, 5)]
    stats = BY.emit_cards(buf, cards, zc, hf, lambda e, n: BW.chunk_of(e, n, 256))
    assert stats == {"weed_candidates": 2, "weed_cards": 1, "weed_tris": 2}
    assert keys() == before
    np.testing.assert_allclose(buf.parts[-1].V[:, 2], [100 - VF.SINK_M] * 2 + [100.8] * 2)


def test_weed_feet_reach_each_lod_and_keep_tips_on_fine_height():
    zc = np.full((9, 9), 100.)
    zc[4, 4] = 100.6
    mask = np.zeros_like(zc, dtype=bool)
    mask[4, 3] = True
    grids = lod_grids(zc, mask)
    buf = MeshBuf()
    buf.add(VF.LAYER, VF.MAT, [[0, 0, 100], [1, 0, 100], [1, 0, 101]], [[0, 0]] * 3, [[0, 1, 2]])
    xy = np.array([[4., 4.], [4., 4.2], [4.1, 4.], [4.1, 4.2]])
    hf = SimpleNamespace(x0=0, y1=8)
    BY.emit_cards(buf, [(xy, .8, "dock", np.array([1, 0]))], zc, hf,
                  lambda e, n: (np.zeros_like(e), np.zeros_like(n)), grids=grids)
    vertices = buf.parts[-1].V
    np.testing.assert_allclose(vertices[2:, 2], [101.4, 101.28])
    for s in (1, 2, 4):
        surface = sample_surface(grids[s], 0, 8, *xy[:2].T, s)
        assert np.maximum(vertices[:2, 2] - surface, 0).max() <= .15
