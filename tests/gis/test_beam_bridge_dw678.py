"""DW678 gets a single seven-span bridge on the real road mesh and cap profiles."""

from copy import deepcopy
from types import SimpleNamespace

import numpy as np
import pytest

from roads import geom, meshing, network, pipeline
from streetscape import beam_bridge, furniture


@pytest.fixture
def overrides():
    return pipeline.load_overrides("dw678-09")


def build_sample(overrides, monkeypatch, reverse=False, length=213.23, way=87573970, points=None, bridge=None):
    styles = {str(w): o["set"] for o in overrides if o.get("kind") == "bridge_style" for w in o["target"]["osm_way"]}
    monkeypatch.setattr(meshing, "BRIDGE_STYLES", styles)
    # Local synthetic profile, at the surveyed length; both possible chain directions are exercised.
    if points is None:
        stations = np.r_[np.arange(0, length, network.DENSE), length]
        points = np.column_stack((stations, -0.17 * stations)) / np.hypot(1, 0.17)
    if bridge is None:
        bridge = np.ones(len(points), bool)
    if reverse:
        points = points[::-1]
        bridge = bridge[::-1]
    edge = f"w{way}:1-2"
    chain = network.Chain(f"c:{edge}", "1", "2", [(edge, reverse)], points, [], line=geom.Polyline(points),
                          sec_idx=np.zeros(len(points), int), hw=np.full(len(points), 3.40),
                          dirn=np.zeros(len(points), int), bridge=bridge,
                          z=8.1 + points[:, 0] * 0.0004, e=np.full(len(points), np.nan))
    for side in ("L", "R"):
        raw = {k: np.zeros(len(points)) for k in ("w", "h", "depth")}
        chain.side[side] = {"raw": raw, "mat": np.zeros(len(points), int), "kind": np.zeros(len(points), int)}
    network.structure_sides(chain, chain.bridge)
    section = network.EdgeSection(edge, "secondary", "G", False, 2, 1, 1, 3.3, 0.10, 6.8, "fixture",
                                  "road_asphalt", True, 1, False, 90, None, None)
    nodes = {k: {"deg": 1, "boundary": False} for k in ("1", "2")}
    net = network.Network(nodes, {edge: section}, [section], [chain], (0.0, 0.0))
    world = SimpleNamespace(net=net, buf=meshing.MeshBuf(), bridges=[], origin=np.array([763659.0, 583935.0]))
    for coarse in (False, True):
        meshing.build_ribbon(world.buf, net, chain, coarse=coarse)
    return world, chain


@pytest.mark.parametrize("heading", ["east-west", "north-south", "meridian-bend"])
def test_bridge_frame_and_finger_joints_follow_the_same_physical_sides(overrides, monkeypatch, heading):
    s = np.linspace(0, 100, 201)
    east, north = {
        "east-west": (s, np.zeros_like(s)),
        "north-south": (np.zeros_like(s), s),
        "meridian-bend": (0.018 * (s - 45) ** 2, s),
    }[heading]
    points = geom.resample(np.column_stack((east, north)), network.DENSE)
    span = np.ones(len(points), bool)
    span[:10] = span[-10:] = False
    authored = deepcopy(overrides)
    beam = next(o for o in authored if o.get("kind") == "beam_bridge")
    beam["reference_run_m"] = geom.Polyline(points[span]).length
    beam["set"].pop("revetments_en")
    beam["set"]["abutment_inset_m"] = 4.0
    samples, joint_parts = [], []
    for reverse in (False, True):
        world, chain = build_sample(authored, monkeypatch, reverse, points=points, bridge=span)
        targets, report = beam_bridge.plan(world.net, authored)
        _, ends = targets[chain.id]
        deck = beam_bridge.Deck(chain, ends)
        center, along, lateral, right, left = np.array(
            [deck.at(x) for x in np.linspace(0, deck.length, 201)]
        ).transpose(1, 0, 2)
        assert np.allclose(center[[0, -1], :2], points[span][[0, -1]], atol=0.005)
        assert np.allclose(np.linalg.norm(lateral, axis=1), 1)
        assert np.allclose(np.cross(along, lateral), [0, 0, 1])
        assert np.min(np.sum(lateral[:-1] * lateral[1:], axis=1)) > 0.99
        left_width = np.sum((left - center) * lateral, axis=1)
        right_width = np.sum((center - right) * lateral, axis=1)
        assert np.all(left_width > 3.4) and np.all(right_width > left_width)
        # The caps taper at approaches; check their full asymmetric widths in the middle.
        assert left_width[100] == pytest.approx(4.3, abs=0.015)
        assert right_width[100] == pytest.approx(7.4, abs=0.015)
        samples.append((center, along, lateral, right, left))

        beam_bridge.apply(world, targets, report, lambda e, n: 1.0)
        assert report[0]["status"] == "applied"
        assert all(np.isfinite(p.V).all() for p in world.buf.parts if p.src.startswith("beam:"))
        parts = [p for p in world.buf.parts if p.src.endswith(":joint")]
        assert {p.mat for p in parts} == {"bokiny_joint_gap", "bokiny_joint_steel"}
        triangles = np.concatenate([p.V[p.T] for p in parts])
        up = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])[:, 2]
        assert np.any(up > 0) and np.all(up >= -1e-10)
        joint_parts.append(parts)

    np.testing.assert_allclose(*samples, atol=1e-8)
    for forward, reverse in zip(*joint_parts, strict=True):
        assert forward.mat == reverse.mat
        np.testing.assert_allclose(forward.V, reverse.V, atol=1e-8)
        np.testing.assert_array_equal(forward.T, reverse.T)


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
    assert row["tris"]["collision"] == 240  # Two three-part abutments and six three-part piers.
    for p in world.buf.parts[len(road_before):]:
        assert np.isfinite(p.V).all() and np.isfinite(p.UV).all()
    rail = [p for p in world.buf.parts if p.mat == "bokiny_handrail_oxide"]
    assert {p.layer for p in rail} == {"buildings", "buildings_low"}
    joints = [p for p in world.buf.parts if p.src.endswith(":joint")]
    assert {p.mat for p in joints} == {"bokiny_joint_gap", "bokiny_joint_steel"}
    for stop in (0, chain.length):
        on_end = [p.V[:, :2] for p in joints if abs(chain.line.project(p.V[0, :2])[0] - stop) < 1]
        lateral = [chain.line.project(xy)[1] for xy in np.concatenate(on_end)]
        assert np.ptp(lateral) == pytest.approx(11.7, abs=.05)
    assert any(p.mat == "bridge_concrete_damp" for p in world.buf.parts)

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


def test_supports_reach_the_ground_inside_and_around_their_footprints():
    # A rotated frame with an off-axis ditch inside the first pier's footing and
    # a second depression near the tip of the west abutment's south wing.
    along = np.array([.8, .6, 0.])
    north = np.array([-.6, .8, 0.])

    def ground(e, n):
        x, y = np.array([along[:2], north[:2]]) @ [e, n]
        ditch = max(0., 1. - abs(x - 10.6) / .55 - abs(y - 1.2) / .70)
        bank = max(0., 1. - abs(x + 2.85) / .75 - abs(y + 3.9) / .6)
        return 2. + .10 * x + .08 * y - 2.4 * ditch - 2. * bank

    def section(x):
        center = along * x + [0., 0., 9.]
        return center, along, north, center - 4. * north, center + 4. * north

    acc = beam_bridge.BM.Acc()
    buf = meshing.MeshBuf()
    style = {"pier_footing": {"water_level_m": 2., "rise_m": .32}}
    rows = beam_bridge._supports(acc, buf, SimpleNamespace(at=section), [0., 10., 20.],
                                 .48, ground, "fixture", style)
    collision = list(buf.parts)
    acc.flush(buf, "fixture")
    for row, name, collider in ((rows[0], "south_wing", collision[1]), (rows[1], "footing", collision[3])):
        base = next(part for part in row["foundations"] if part["part"] == name)
        z = collider.V[:, 2].min()
        assert base["bottom_m"] == round(z, 2)
        xy = np.unique(collider.V[:, :2], axis=0)
        u, v = xy @ along[:2], xy @ north[:2]
        points = [s * along[:2] + t * north[:2]
                  for s in np.linspace(u.min(), u.max(), 101) for t in np.linspace(v.min(), v.max(), 101)]
        assert min(ground(*p) for p in points) - z > .15
        for layer in beam_bridge.LAYERS:
            rendered = np.concatenate([p.V for p in buf.parts if p.layer == layer])
            bottom = rendered[np.isclose(rendered[:, 2], z), :2]
            assert all(np.isclose(bottom, p).all(axis=1).any() for p in xy)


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
    assert {"bridge_steel_oxide", "biebrza_rail_blue", "bridge_concrete_formed"} <= {p.mat for p in authored_parts}
    collar = [p for p in authored_parts if p.mat == "bridge_steel_oxide"]
    assert max(p.V[:, 2].max() for p in collar) == pytest.approx(107.40)
    assert sum(len(p.T) for p in collar if p.layer == "buildings") > 24
    assert sum(len(p.T) for p in collar if p.layer == "buildings_low") == 24


def test_generic_posts_need_a_remaining_parapet_ribbon(monkeypatch, overrides):
    world, c = build_sample(overrides, monkeypatch)
    world.buf.parts.clear()
    src = c.id + ":parapet"
    for lateral in (-4.2, 4.2):
        for station in (6.0, 9.5, 12.0):
            meshing.box(world.buf, "bridge", "barrier_steel", c.line.offset_point(station, lateral),
                        c.line.frame(station)[0], .04, .03, 1, 2, src)
        s = np.linspace(2, 8, 15)
        xy = c.line.offset_point(s, lateral)
        verts = np.column_stack((np.repeat(xy, 2, axis=0), np.tile([1.8, 1.9], len(s))))
        world.buf.add("bridge", "barrier_steel", verts, verts[:, :2], meshing.grid_tris(len(s), 2), src=src)
    assert beam_bridge._replace_parapet(world.buf, c, (10, 200)) == 40
    posts = [p for p in world.buf.parts if len(p.V) == 20]
    assert len(posts) == 2
    assert [c.line.project(p.V[:, :2].mean(axis=0))[0] for p in posts] == pytest.approx([6, 6])
