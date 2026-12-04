"""B-271 fixture: ribbon, trim and island in one synthetic street."""
from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from qa.crossing_access_b271 import Sections, approach, surfaces
from roads import geom, markings, meshing, network, standards
from streetscape import pavements, plots


def test_crossing_access_ribbon_trim_and_island():
    s = np.arange(121) * 0.5
    line = geom.Polyline(np.column_stack([s, np.zeros(len(s))]))
    sides = {side: {"kind": np.full(len(s), network.URBAN), "mat": np.ones(len(s), dtype=int),
                    "h": np.full(len(s), standards.KERB_HEIGHT), "w": np.full(len(s), 2.0),
                    "depth": np.full(len(s), 0.3)} for side in "LR"}
    c = SimpleNamespace(id="fixture", line=line, length=60., meta={}, t_a=8., t_b=0., bridge=None,
                        side=sides, hw_at=lambda _: 4., z=np.zeros(len(s)),
                        interp=lambda a, x: float(np.interp(x, s, a)), idx=lambda x: round(x / 0.5))
    net = SimpleNamespace(chains=[c])
    rules = [{"kind": "pavement_rules", "crossing_kerb_drops": True, "crossing_tactile": True}]
    points = [dict(kind="highway=crossing", osm_node=node, e=station, n=0.)
              for node, station in ((1, 25.), (2, 8.5), (3, 3.))]
    decisions = {}
    drops = pavements.crossing_drops(net, points, rules, decisions=decisions)
    assert [decisions[node]["reason"] for node in (1, 2, 3)] == ["planned", "near_trim", "inside_trim"]
    assert plots.apply_drops(net, drops) == 2

    buf = meshing.MeshBuf()

    def quad(vertices, src, mat, layer="road"):
        v = np.array(vertices)
        buf.add(layer, mat, v, v[:, :2], [[0, 1, 2], [0, 2, 3]], src=src)

    quad([(0., -4., 0.), (60., -4., 0.), (60., 4., 0.), (0., 4., 0.)], "fixture", "road_asphalt")
    for x, node in ((25., 1), (8.5, 2), (3., 3)):
        for side, sign in (("L", 1), ("R", -1)):
            h = c.side[side]["h"][c.idx(x)]
            y, top, far = sign * np.array([4., 4.15, 6.15])
            quad([(x-2., y, 0.), (x+2., y, 0.), (x+2., y, h), (x-2., y, h)], f"edge:{node}:{side}", "curb_concrete")
            quad([(x-2., top, h), (x+2., top, h), (x+2., far, h), (x-2., far, h)],
                 f"walk:{node}:{side}", "sidewalk_paving")
        z = standards.MARKING_LIFT
        for y in (-3.5, -2.5, -1.5, -0.25, 1., 2., 3.):
            quad([(x-2., y, z), (x+2., y, z), (x+2., y+0.5, z), (x-2., y+0.5, z)],
                 f"P-10@{node}", "marking_white", "markings")

    quad([(0.9, -0.5, 0.13), (5.1, -0.5, 0.13), (5.1, 0.5, 0.13), (0.9, 0.5, 0.13)], "island:test", "paving")
    markings.clip_zebras(buf)
    w = SimpleNamespace(net=net, buf=buf, plot_plan={"drops": drops})
    assert pavements.crossing_tactile_strips(w, rules)["strips"] == 2
    terrain = Sections(surfaces(buf.parts))
    normal = np.array([0., 1.])
    for x, expected in ((25., pavements.CROSSING_KERB_M), (8.5, standards.KERB_HEIGHT),
                        (3., standards.KERB_HEIGHT)):
        section = terrain.cut(np.array([x, 0.]), normal, 8.)
        for sign in (-1, 1):
            side = approach(section, sign, 3.5, 0.)
            assert side["gutter_z_m"] == pytest.approx(0.)
            assert side["step_m"] == pytest.approx(expected)
    ink = [p for p in buf.parts if p.src == "P-10@3"]
    middle = Sections(("paint", p) for p in ink).cut(np.array([3., 0.]), normal, 8.)
    assert {int(np.sign(r[2])) for r in middle} == {-1, 1}
    assert all(r[4] <= -0.5 or r[2] >= 0.5 for r in middle)

    for p in (p for p in buf.parts if p.mat == pavements.TACTILE_MAT):
        side = p.src.rsplit(":", 1)[1]
        assert p.src == f"crossing:n1:tactile:{side}"
        path = next(q for q in buf.parts if q.src == f"walk:1:{side}")
        assert shapely.Polygon(path.V[:, :2]).covers(shapely.union_all(shapely.polygons(p.V[p.T, :2])))
        assert p.V[:, 2] == pytest.approx(pavements.CROSSING_KERB_M + pavements.TACTILE_LIFT_M)
        assert np.min(np.abs(p.V[:, 1])) == pytest.approx(4. + standards.KERB_TOP_W + pavements.TACTILE_SETBACK_M)
