import json
from types import SimpleNamespace

import numpy as np
import pytest

from roads.geom import Polyline
from roads.network import load
from roads.pipeline import load_overrides
from roads.profile import apply_seam_crossfall, build_profiles, load_heightfield
from terrain import sample
from conftest import REPO


def test_south_and_east_nmt_samples_use_the_inclusive_grid():
    bbox = (780924, 591103, 780925, 591104)
    z = np.array([[np.nan, 142.0], [140.0, 141.0]])
    assert sample(z, bbox, 780924.717, 591103.0) == pytest.approx(140.717)
    assert sample(z, bbox, 780925.0, 591103.5) == pytest.approx(141.5)
    assert sample(z, bbox, 780925.0, 591103.0) == 141
    assert np.isnan(sample(z, bbox, 780925.001, 591103.0))
    assert np.isnan(sample(z, bbox, 780924.5, 591103.5))


@pytest.mark.parametrize("reverse", [False, True])
def test_seam_crossfall_prescribes_the_same_eastward_slope_in_both_chain_directions(reverse):
    p = np.array([[0, 0], [10, -5], [30, -15]], dtype=float)
    if reverse:
        p = p[::-1]
    chain = SimpleNamespace(line=Polyline(p), e=np.full(len(p), .02),
                            node_a="interior" if reverse else "cut",
                            node_b="cut" if reverse else "interior")
    chain.length = chain.line.length
    east = np.array([1., 0.])
    net = SimpleNamespace(chains=[chain], nodes={
        "cut": {"seam_u": east, "override": {"seam_crossfall": .009}},
        "interior": {},
    })
    apply_seam_crossfall(net)
    end = -1 if reverse else 0
    _, n = chain.line.frame(chain.line.s[end])
    assert chain.e[end] / (east @ n) == pytest.approx(.009)
    assert chain.e[0 if reverse else -1] == .02


def test_jeroniki_short_stub_distributes_grade_over_incident_roads():
    tile = "dk8-s8-jeroniki"
    region = REPO / "Data" / "Regions" / tile
    metadata = json.loads((region / "terrain.json").read_bytes())
    if not (REPO / metadata["encoding"]["file"]).is_file():
        pytest.skip("pinned Jeroniki heightfield missing")
    graph = json.loads((region / "roads.graph.json").read_bytes())
    interior = "n10951775659"
    graph["edges"] = [e for e in graph["edges"] if interior in (e["from"], e["to"])]
    ids = {e[end] for e in graph["edges"] for end in ("from", "to")}
    graph["nodes"] = [n for n in graph["nodes"] if n["id"] in ids]
    origin = (770827, 594414)
    net = load(graph, origin, load_overrides(tile))
    profiles = build_profiles(net, load_heightfield(metadata, REPO, origin))
    assert len(net.chains) == 3
    seam = "Bw1178788226:10951775659-10951775657:0e"
    chain = next(c for c in net.chains if seam in (c.node_a, c.node_b))
    assert chain.z[0 if chain.node_a == seam else -1] == pytest.approx(123.915)
    for stats in profiles["chains"].values():
        assert stats["max_grade"] <= .12


def test_mickiewicza_service_road_has_a_sample_and_matches_dojlidy():
    tile = "bialystok-mickiewicza"
    region = REPO / "Data" / "Regions" / tile
    metadata = json.loads((region / "terrain.json").read_bytes())
    if not (REPO / metadata["encoding"]["file"]).is_file():
        pytest.skip("pinned Mickiewicza heightfield missing")
    graph = json.loads((region / "roads.graph.json").read_bytes())
    graph["edges"] = [e for e in graph["edges"] if e["osm_way"] == 1525885356]
    ids = {e[end] for e in graph["edges"] for end in ("from", "to")}
    graph["nodes"] = [n for n in graph["nodes"] if n["id"] in ids]
    seam = next(n for n in graph["nodes"] if n.get("boundary"))
    assert seam["z_terrain"] == pytest.approx(140.54)
    origin = (780925, 591103)
    net = load(graph, origin, load_overrides(tile))
    profiles = build_profiles(net, load_heightfield(metadata, REPO, origin))
    chain, = net.chains
    assert chain.z[0 if chain.node_a == seam["id"] else -1] == pytest.approx(140.296)
    assert profiles["chains"][chain.id]["max_grade"] <= .12
