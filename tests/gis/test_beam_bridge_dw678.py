"""DW678 gets a single seven-span bridge on the real road mesh and cap profiles."""

from types import SimpleNamespace

import numpy as np
import pytest

from roads import geom, meshing, network, pipeline
from streetscape import beam_bridge, furniture


@pytest.fixture
def overrides():
    return pipeline.load_overrides("dw678-09")


def build_sample(overrides, monkeypatch, reverse=False, length=213.23, way=87573970):
    styles = {str(w): o["set"] for o in overrides if o["kind"] == "bridge_style" for w in o["target"]["osm_way"]}
    monkeypatch.setattr(meshing, "BRIDGE_STYLES", styles)
    # Local synthetic profile, at the surveyed length; both possible chain directions are exercised.
    stations = np.r_[np.arange(0, length, network.DENSE), length]
    points = np.column_stack((stations, -0.17 * stations)) / np.hypot(1, 0.17)
    if reverse:
        points = points[::-1]
    edge = f"w{way}:1-2"
    chain = network.Chain(f"c:{edge}", "1", "2", [(edge, reverse)], points, [], line=geom.Polyline(points),
                          sec_idx=np.zeros(len(points), int), hw=np.full(len(points), 3.40),
                          dirn=np.zeros(len(points), int), bridge=np.ones(len(points), bool),
                          z=8.1 + points[:, 0] * 0.0004, e=np.full(len(points), np.nan))
    for side in ("L", "R"):
        raw = {k: np.zeros(len(points)) for k in ("w", "h", "depth")}
        chain.side[side] = {"raw": raw, "mat": np.zeros(len(points), int), "kind": np.zeros(len(points), int)}
    network.structure_sides(chain, chain.bridge)
    section = network.EdgeSection(edge, "secondary", "G", False, 2, 1, 1, 3.3, 0.10, 6.8, "fixture",
                                  "road_asphalt", True, 1, False, 90, None, None)
    nodes = {k: {"deg": 1, "boundary": False} for k in ("1", "2")}
    net = network.Network(nodes, {edge: section}, [section], [chain], (0.0, 0.0))
    world = SimpleNamespace(net=net, buf=meshing.MeshBuf(), bridges=[])
    for coarse in (False, True):
        meshing.build_ribbon(world.buf, net, chain, coarse=coarse)
    return world, chain


@pytest.mark.parametrize("reverse", [False, True])
def test_bridge_replaces_only_the_generic_dressing(overrides, monkeypatch, reverse):
    world, chain = build_sample(overrides, monkeypatch, reverse)
    generic_rail = chain.id + ":parapet"
    assert any(p.src == generic_rail for p in world.buf.parts)
    road_before = [p for p in world.buf.parts if p.src != generic_rail]
    targets, report = beam_bridge.plan(world.net, overrides)
    beam_bridge.apply(world, targets, report, lambda e, n: 1.0)
    assert not any(p.src == generic_rail for p in world.buf.parts)
    assert [id(p) for p in world.buf.parts[:len(road_before)]] == [id(p) for p in road_before]
    row, = report
    supports = row["supports"]
    assert row["status"] == "applied" and row["run_m"] == 213.23
    assert supports[0]["kind"] == supports[-1]["kind"] == "abutment"
    assert sum(p["kind"] == "pier" for p in supports) == 6
    assert supports[0]["station_m"] == 0 and supports[-1]["station_m"] == row["run_m"]
    assert all(p["bottom_m"] < p["ground_m"] for p in supports)
    assert sum(row["span_m"]) == pytest.approx(row["run_m"], abs=0.07)
    assert 0 < row["tris"]["buildings"] + row["tris"]["markings"] <= 14000
    assert 0 < row["tris"]["buildings_low"] + row["tris"]["markings"] <= 5000
    assert len([p for p in world.buf.parts if p.src.endswith(":support")]) == 8
    for p in world.buf.parts[len(road_before):]:
        assert np.isfinite(p.V).all() and np.isfinite(p.UV).all()

    south = "L" if reverse else "R"
    north = "R" if reverse else "L"
    s = chain.length / 2
    assert meshing.side_extent(*network.side_params(chain, south, s)) + chain.hw_at(s) == pytest.approx(7.4)
    assert meshing.side_extent(*network.side_params(chain, north, s)) + chain.hw_at(s) == pytest.approx(4.3)
    assert any(p.mat == "path_asphalt" for p in road_before)
    assert any(p.mat == "collision_paving" for p in road_before)

    zground = lambda e, n: np.zeros_like(e)
    rails = {}
    furniture.guardrails(furniture.Lin(world.buf, zground), world.net, zground, rails)
    assert len(rails["guardrail_runs"]) == 2, rails["guardrails_m"]
    for side in (north, south):
        run = next(r for r in rails["guardrail_runs"] if r["key"] == f"{chain.id}:{side}:bridge")
        off = abs(chain.line.project(run["pts"][len(run["pts"]) // 2][:2])[1])
        assert 3.8 < off < (4.2 if side == north else 4.9)
    lights = SimpleNamespace(items=[], support_moves=[])
    report = {}
    furniture.lamps(lights, world.net, [], (0.0, 0.0), report, overrides)
    assert report["lamps"]["rule"] == 0


def test_fragment_leaves_a_stale_override(overrides, monkeypatch):
    world, chain = build_sample(overrides, monkeypatch, length=80)
    targets, report = beam_bridge.plan(world.net, overrides)
    assert chain.id not in targets
    assert report == [{"id": "dw678-bokiny-beam", "status": "stale", "why": "expected one full elevated run"}]
    assert world.net.overrides_stale == ["dw678-bokiny-beam"]


def test_biebrza_bridge_ignores_a_walled_approach(monkeypatch):
    authored = pipeline.load_overrides("dk65-grajewo-09")
    world, chain = build_sample(authored, monkeypatch, length=99.0, way=58806560)
    world.origin = np.array([741131.0, 631039.0])
    chain.z += 105
    chain.meta["walled"] = chain.line.s < 16.5
    targets, report = beam_bridge.plan(world.net, authored)
    beam_bridge.apply(world, targets, report, lambda e, n: 106.65)
    row, = report
    assert row["status"] == "applied"
    assert row["run_m"] == pytest.approx(82.51, abs=0.6)
    assert row["span_m"] == pytest.approx([21.0, 33.04, 21.0], abs=0.6)
    assert [s["kind"] for s in row["supports"]] == ["abutment", "pier", "pier", "abutment"]
    assert 0 < row["tris"]["buildings"] + row["tris"]["markings"] <= 6500
    assert 0 < row["tris"]["buildings_low"] + row["tris"]["markings"] <= 2200
    for p in world.buf.parts:
        if p.src == chain.id + ":parapet":
            assert max(chain.line.project(xy)[0] for xy in p.V[p.T, :2].mean(axis=1)) <= 17
    assert any(p.src == chain.id + ":parapet" for p in world.buf.parts)
    authored_parts = [p for p in world.buf.parts if p.src.startswith("beam:dk65-biebrza-beam")]
    assert {"bridge_steel_oxide", "truss_rail_blue", "bridge_concrete", "truss_concrete"} <= {
        p.mat for p in authored_parts}
