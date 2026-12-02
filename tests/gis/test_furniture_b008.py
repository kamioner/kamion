"""B-008 dimensions above the model origin, in metres (P9/M50)."""
from types import SimpleNamespace

import numpy as np
import pytest
from pyproj import Transformer
from shapely.geometry import box

from roads import standards as S
from streetscape import chain_bollards as CB
from streetscape import furniture as FU
from streetscape import gate3_landmarks as G3
from streetscape import props as PP
from streetscape import sources as SRC


def _vertices(mesh):
    return np.concatenate([p["V"] for p in mesh.out()])


def test_pole_and_hydrant_height_in_both_lods_and_collision():
    for build, height in ((PP.signal_pole, 4.30), (PP.power_pole, 12.0), (PP.fire_hydrant, 0.65)):
        for mesh in build():
            assert _vertices(mesh)[:, 2].max() == pytest.approx(height)
    for mesh in PP.power_pole()[:2]:
        rings = mesh.prims["concrete_pole"][0][0]
        assert np.ptp(rings[rings[:, 2] == -0.5, 0]) == pytest.approx(0.398)
        assert np.ptp(rings[rings[:, 2] == 12.0, 0]) == pytest.approx(0.218)
    lod0 = PP.fire_hydrant()[0]
    assert np.ptp(lod0.prims["paint_ral3020"][0][0][:, 0]) == pytest.approx(0.1016)


def test_stainless_rack_envelope_in_both_lods_and_collision():
    for mesh in PP.bike_rack():
        v = _vertices(mesh)
        assert np.ptp(v[:, 0]) == pytest.approx(0.80)
        assert np.ptp(v[:, 1]) == pytest.approx(0.0483)
        assert v[:, 2].max() == pytest.approx(0.80)


@pytest.mark.parametrize("name,width,depth,height", [
    ("street_cabinet", 0.90, 0.40, 1.40),
    ("street_cabinet_gas", 0.60, 0.25, 0.60),
    ("street_cabinet_telecom", 0.865, 0.66, 1.523),
])
def test_cabinet_envelope(name, width, depth, height):
    args = () if name == "street_cabinet" else (name, width, depth)
    for mesh in PP.street_cabinet(*args):
        assert np.ptp(_vertices(mesh), axis=0) == pytest.approx((width, depth, height))
    assert S.ground_prop_height(name) == height


def test_existing_red_white_post_matches_m50():
    lod0, lod1, collision = CB.prototypes()[CB.PROTO_POST]
    assert [b - a for a, b, _ in CB.BANDS[:-1]] == [0.25] * 4
    assert [red for _, _, red in CB.BANDS] == [False, True, False, True, False]
    assert CB.BANDS[-1][1] == pytest.approx(1.10)
    for mesh in (lod0, lod1):
        assert _vertices(mesh)[:, 2].max() == pytest.approx(1.11)
    assert _vertices(collision)[:, 2].max() == pytest.approx(1.10)


def test_authored_cantilever_clears_road_crown_under_both_heads():
    # A narrow high point under the second head, away from the head centre and the footprint corners.
    road = SimpleNamespace(layer="road", mat="road_asphalt", V=np.array([
        [0, -2, 100], [10, -2, 100], [10, 2, 100], [0, 2, 100], [8.44, -0.21, 100.58],
    ]), T=np.array([[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4]]))
    pl = FU.Placer(lambda e, n: np.full_like(e, 100.0), road_surface=FU.SurfaceTop([road]))
    overrides = [{"id": "test", "kind": "gate3_signal", "at_en": [0.0, 0.0], "travel_bearing_deg": 0,
                  "arm_bearing_deg": 90, "arm_m": 8.8, "arm_heads_m": [5.5, 8.3], "pole_head": False}]
    report = {}
    G3.build(pl, None, {"nodes": []}, overrides, (0, 0), {}, report)
    mast, first, second = pl.items
    assert mast["p"] == "signal_mast_9m"
    assert mast["z"] == 100
    assert mast["sz"] > 1
    assert first["z"] == second["z"]
    assert second["z"] - mast["z"] == pytest.approx(
        S.SIGNAL_HEAD_CENTER_H + (S.SIGNAL_MAST_H - S.SIGNAL_ARM_DROP_M) * (mast["sz"] - 1), abs=0.0005)
    for mesh in PP.signal_head("red")[:2]:
        clearance = second["z"] + _vertices(mesh)[:, 2].min() - 100.58
        assert 5.50 <= clearance <= 5.53


def test_routine_cantilever_clears_level_road():
    chain = SimpleNamespace(t_a=0.0, idx=lambda s: 0, bridge=[False],
                            section=lambda s, sections: SimpleNamespace(lanes_fwd=2, lanes_bwd=2, oneway=False))
    arm = SimpleNamespace(chain=chain, L=20, end="a", s=lambda d: d, is_ring=lambda: False,
                          inbound_dirn=lambda: 0, gutter=lambda d, sign, extra: np.array([0., 0.]),
                          direction=lambda d: np.array([0., 1.]))
    junction = SimpleNamespace(id="test", signalized=True, arms=[arm])
    pl = FU.Placer(lambda e, n: np.full_like(e, 100.0))
    FU.signals(pl, SimpleNamespace(sec_list=[]), [junction], {})
    mast, head, side = pl.items
    assert mast["p"] == "signal_mast"
    assert head["z"] + _vertices(PP.signal_head("red")[0])[:, 2].min() >= 105.50
    assert side["z"] == 102.9


def test_clearance_is_refit_after_mast_moves_and_heads_follow_removal():
    pl = FU.Placer(lambda e, n: np.where(e > 5.0, 100.3, 100.0))
    arm, face = np.array([1., 0.]), np.array([0., 1.])
    pl.add_signal_mast("signal_mast", np.array([0., 0.]), arm, face, [np.array([5., 0.])], "red", "moved")
    pl.add_signal_mast("signal_mast", np.array([0., 4.]), arm, face, [np.array([5., 4.])], "red", "removed")
    pl.items.pop(2)
    FU.clear_carriageway(pl, box(-2, -2, 0.1, 2), pl.zsurf, {})
    pl.refit_moved_signal_masts()
    pl.refit_moved_signal_masts()  # a second pass after the deck checks must not move the head again
    mast, head = pl.items
    assert mast["e"] == pytest.approx(0.9)
    assert head["e"] - mast["e"] == pytest.approx(5.)
    assert head["z"] + _vertices(PP.signal_head("red")[0])[:, 2].min() >= 105.80


def test_osm_refresh_and_placement(tmp_path):
    tags = [
        {"man_made": "street_cabinet", "street_cabinet": "gas"},
        {"man_made": "street_cabinet", "street_cabinet": "telecom"},
        {"man_made": "street_cabinet"},
        {"emergency": "fire_hydrant", "fire_hydrant:type": "pillar"},
        {"emergency": "fire_hydrant", "fire_hydrant:type": "underground"},
        {"amenity": "bicycle_parking", "bicycle_parking": "stands"},
        {"amenity": "bicycle_parking", "bicycle_parking": "wall_loops"},
        {"amenity": "bench"},
    ]
    osm = tmp_path / "furniture.osm"
    osm.write_text('<osm version="0.6">' + ''.join(
        f'<node id="{i}" lat="53" lon="{23 + i * 0.0001}">'
        + ''.join(f'<tag k="{k}" v="{v}"/>' for k, v in t.items()) + '</node>'
        for i, t in enumerate(tags, 1)) + '</osm>', encoding="utf-8")
    e, n = Transformer.from_crs(4326, 2180, always_xy=True).transform(23, 53)
    region = {"bbox": dict(xmin=e - 10, ymin=n - 10, xmax=e + 100, ymax=n + 10)}
    legacy = {"osm_node": 42, "tags": {"amenity": "bench"}, "geometry": {"coordinates": [e, n]}}
    data = {"osm": {"nodes": [legacy], "areas": [], "ways": []}, "bdot10k": {"OT_OIKM_P": []}}
    refreshed = SRC.refresh_furniture_nodes(region, data, osm)
    assert refreshed == SRC.refresh_furniture_nodes(region, refreshed, osm)
    assert refreshed["osm"]["nodes"][-1] == legacy
    assert [nd["osm_node"] for nd in refreshed["osm"]["nodes"]] == [1, 2, 3, 4, 5, 6, 7, 42]

    pl, report = FU.Placer(lambda e, n: np.zeros_like(e)), {}
    FU.misc_points(pl, None, refreshed, (e, n), report, set())
    assert [it["p"] for it in pl.items] == [
        "street_cabinet_gas", "street_cabinet_telecom", "street_cabinet", "fire_hydrant", "bike_rack", "bench",
    ]
