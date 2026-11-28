"""Checks for shed door alignment, exclusions and chunk material budget."""

from types import SimpleNamespace

import numpy as np
import shapely

from roads import build_world as BW
from roads.meshing import MeshBuf
from streetscape import barn_yards as BY, verge_flora as VF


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
