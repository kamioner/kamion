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
