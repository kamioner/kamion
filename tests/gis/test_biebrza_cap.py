"""B-153: the western north wing follows the tapered DK65 ribbon."""
import numpy as np
import pytest

from roads import pipeline
from streetscape import beam_bridge
from test_beam_bridge_dw678 import build_sample


@pytest.mark.parametrize("reverse", [False, True])
def test_west_wing_follows_actual_soffit(monkeypatch, reverse):
    overrides = pipeline.load_overrides("dk65-grajewo-09")
    world, chain = build_sample(overrides, monkeypatch, reverse, length=82.51, way=58806560)
    world.origin = np.array([741131., 631039.])
    targets, report = beam_bridge.plan(world.net, overrides)
    deck = beam_bridge.Deck(chain, targets[chain.id][1])
    center, along, north, _, _ = deck.at(0)
    # Reproduce the narrowing and grade change from the OSM/NMT crop.
    soffit, = [p for p in world.buf.parts if p.layer == "bridge" and p.src == chain.id + ":soffit"]
    pairs = soffit.V.reshape(-1, 2, 3)[::int(deck.direction)]
    edge = pairs[:, np.argmax((pairs[0] - center) @ north)]
    edge[0] -= north * .38
    edge[0, 2] += .075
    original = soffit.V.copy()
    beam_bridge.apply(world, targets, report, lambda e, n: 1.)
    np.testing.assert_array_equal(original, soffit.V)
    for layer in beam_bridge.LAYERS:
        concrete = np.vstack([p.V for p in world.buf.parts if p.layer == layer
                              and p.src.startswith("beam:") and p.mat == "bridge_concrete_formed"])
        for point in edge[(edge - center) @ along < 3.5]:
            top = point - north * .04 + beam_bridge.UP * .04
            assert np.min(np.linalg.norm(concrete - top, axis=1)) < 1e-4
            assert np.min(np.linalg.norm(concrete - (top - north * .44), axis=1)) < 1e-4
    assert report[0]["tris"]["collision"] == 140


@pytest.mark.parametrize("origin", [(741131., 631039.), np.array([741131., 631039.])], ids=["tuple", "numpy"])
def test_active_span_only_mast_clearance_and_ballast(origin):
    overrides = pipeline.load_overrides("dk65-grajewo-09")
    config = next(o["set"]["rail_approaches"] for o in overrides if o.get("kind") == "beam_bridge")
    assert config["span"]["osm_way"] == 1039136843
    acc = beam_bridge.BM.Acc()
    buf = beam_bridge.M.MeshBuf()
    beam_bridge._rail_approaches(acc, config, origin, lambda x, y: 111.3)
    acc.flush(buf, "test")
    low, = [p for p in buf.parts if p.layer == "buildings_low"]
    gravel, = [p for p in buf.parts if p.mat == "shoulder_gravel"]
    assert sum(len(p.T) for p in buf.parts if p.layer == "buildings") + 1976 <= 13000
    assert len(low.T) + 776 <= 800
    for point, toward, station, offset in [
        ([741256.03, 630330.01], [740523.23, 630715.87], 36., 3.),
        ([741313.14, 630300.42], [741626.16, 630130.8], 29., 2.75),
    ]:
        axis = np.subtract(toward, point)
        axis /= np.linalg.norm(axis)
        north = np.array([-axis[1], axis[0]]) * np.sign(axis[0])
        delta = low.V[:, :2] + origin - point
        mast = delta[delta @ axis > 0]
        assert (mast @ axis).mean() == pytest.approx(station)
        assert min(mast @ north) == pytest.approx(offset - .11)
        assert min(mast @ north) > 1.435 / 2 + .072
        bed = gravel.V[:, :2] + origin - point
        assert np.max(bed @ axis) == pytest.approx(station)
        assert np.min(np.linalg.norm(bed, axis=1)) == pytest.approx(1.75)
