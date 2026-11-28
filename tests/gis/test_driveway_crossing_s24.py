"""axis-driveway-s24 (critic build #10 pkt 7): driveway crossings of rural verges - square to the road over a filled
ditch, surface from the plot, no verge flora on them."""
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import shapely
from shapely.geometry import Polygon

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
from roads import network as NW                 # noqa: E402
from roads.geom import Polyline                 # noqa: E402
from streetscape import plots as PLT            # noqa: E402


def _chain(length=200.0, hw=3.5, depth=0.6):
    n = int(length / 0.5) + 1
    line = Polyline(np.column_stack([np.linspace(0.0, length, n), np.zeros(n)]))
    side = {"kind": np.full(n, NW.RURAL), "h": np.full(n, depth), "w": np.zeros(n), "depth": np.full(n, 0.3),
            "mat": np.zeros(n, int)}
    return SimpleNamespace(id="c1", meta={}, line=line, t_a=0.0, t_b=0.0, length=float(line.length), bridge=np.zeros(n, bool),
                           idx=lambda s: int(np.clip(round(float(s) / 0.5), 0, n - 1)),
                           hw_at=lambda s: np.full(np.shape(s), hw) if np.ndim(s) else hw,
                           side={"L": dict(side), "R": dict(side)})


def _carriage(length=200.0, hw=3.5):
    return Polygon([(0, -hw), (length, -hw), (length, hw), (0, hw)])


def test_oblique_gate_crosses_the_ditch_square_to_the_road():
    c = _chain()
    net = SimpleNamespace(chains=[c])
    m = np.array([100.0, 3.5 + 9.0])                        # gate 9 m off the edge, normal 41 deg off the road normal
    a = np.radians(41.0)
    n = np.array([-np.sin(a), -np.cos(a)])
    acc, drop = PLT.gate_access(m, n, 3.5, net, _carriage())
    assert acc is not None and acc["ok"] and acc.get("cross") is not None
    pe, q = acc["cross"]
    edge = 3.5 + NW.side_profile(NW.RURAL, 0.6, 0.0, 0.3, 0)[-1][2]
    assert abs(pe[1] - edge) < 0.3                          # leaves the gate ray at the footprint edge
    assert abs(q[1] - 3.5) < 1e-6 and abs(q[0] - pe[0]) < 1e-6   # square to the carriageway edge
    assert abs(drop["s"] - pe[0]) < 1e-6                    # the ditch is filled where the crossing is
    s_ray = m[0] + n[0] * (9.0 / np.cos(a))
    assert abs(drop["s"] - s_ray) > 3.0                     # (not where the diagonal met the asphalt)


def test_square_gate_keeps_the_straight_crossing():
    c = _chain()
    acc, drop = PLT.gate_access(np.array([100.0, 12.0]), np.array([0.0, -1.0]), 3.5, SimpleNamespace(chains=[c]), _carriage())
    assert acc["ok"] and acc.get("cross") is None and abs(drop["s"] - 100.0) < 0.5


def test_driveway_ramp_reuses_continuous_shoulder_in_both_meshes():
    from roads import meshing as M
    from roads.xsec import Shoulder

    c = _chain()
    c.side["L"]["mat"] = np.full(len(c.line.s), Shoulder("ground", 0.08, 1.0, "test").code)
    net = SimpleNamespace(chains=[c])
    c.interp = lambda arr, s: np.interp(s, c.line.s, arr)
    c.crossfall_z = lambda s, lat: np.full_like(s, 100.0)
    mid, half = 101.25, 2.15
    assert PLT.apply_drops(net, [{"chain": c.id, "side": "L", "s": mid, "half": half, "plot": "p1"}]) == 1
    for coarse in (False, True):
        s = M.stations(c, 90.0, 112.0, coarse)
        mouth = np.flatnonzero(np.isclose(s, mid + half))[0]
        outside = np.flatnonzero(np.isclose(s, mid + half + PLT.DROP_RAMP_M))[0]
        p = c.line.point(s)
        buf = M.MeshBuf()
        M.build_side_strip(buf, c, s, "L", 1.0, p, c.line.frame(s)[1], c.hw_at(s), np.zeros(len(s), bool), coarse)
        asphalt, gravel = buf.parts[:2]
        assert asphalt.mat == ("collision_asphalt" if coarse else "road_asphalt")
        np.testing.assert_allclose(asphalt.V[1::2], gravel.V[0::2])
        np.testing.assert_allclose(asphalt.V[0::2, 1:], np.tile([3.5, 100.0], (len(s), 1)))
        np.testing.assert_allclose(asphalt.V[2 * mouth + 1, 1:], [3.80, 99.964])
        np.testing.assert_allclose(asphalt.V[2 * outside + 1, 1:], [3.58, 99.9984])
        np.testing.assert_allclose(gravel.V[1::2, 1], 4.58)


def test_rural_driveway_joins_at_final_asphalt_toe():
    from roads.meshing import MeshBuf

    carriage = _carriage(hw=3.8)
    roads = _carriage(hw=8.0)
    gate = {"m": np.array([100.0, 9.0]), "n": np.array([0.0, -1.0]), "w": 3.5}
    plot = {"lay": {"gate": gate}, "access": {"d_cw": 5.42, "kind": NW.RURAL}, "surface": "gravel"}
    surf = SimpleNamespace(top=lambda e, n: 99.964 - 0.03 * (n - 3.8))
    buf = MeshBuf()
    assert PLT._verge_overlay(buf, plot, surf, "drive", lambda p: surf.top(*p), roads, carriage) == 1
    overlay = next(p for p in buf.parts if p.src == "drive:verge")
    # The join follows the widened asphalt edge, with clearance for the footprint
    # grid and enough height to resolve depth ordering over the shoulder.
    assert 3.8 < overlay.V[:, 1].min() < 3.82
    toe = overlay.V[np.isclose(overlay.V[:, 1], overlay.V[:, 1].min())]
    lift = toe[:, 2] - np.array([surf.top(e, n) for e, n in toe[:, :2]])
    assert np.all((lift > 0.0) & (lift < 0.005))


def test_drive_material_follows_the_plot_surface():
    assert PLT.drive_mat({"surface": "gravel"}) == PLT.DRIVE_GRAVEL_MAT
    assert PLT.drive_mat({"surface": "paving"}) == PLT.DRIVE_MAT
    assert PLT.drive_mat({}) == PLT.DRIVE_MAT
    from streetscape import materials as MT
    assert PLT.DRIVE_GRAVEL_MAT in MT.M and MT.M[PLT.DRIVE_GRAVEL_MAT].get("texture_set")


def test_crossing_edging_runs_along_the_sides_only():
    class B:
        def __init__(self):
            self.parts = []

        def add(self, layer, mat, V, UV, T, src=None, **kw):
            self.parts.append(SimpleNamespace(layer=layer, mat=mat, V=np.asarray(V), T=np.asarray(T)))
    poly = Polygon([(98.25, 3.52), (101.75, 3.52), (101.75, 8.0), (98.25, 8.0)])
    V = np.array([[x, y, 100.0] for x, y in poly.exterior.coords[:-1]])
    b = B()
    nt = PLT._crossing_edging(b, poly, V, np.zeros((0, 3), int), np.array([0.0, -1.0]), _carriage(), "t")
    assert nt > 0 and b.parts[0].mat == "curb_concrete"
    P = b.parts[0].V
    assert P[:, 1].min() >= 3.5 + PLT.CROSS_EDGE_ROAD_CLEAR_M - 0.8 - 1e-6      # never on the asphalt edge
    xs = np.unique(np.round(P[:, 0], 2))
    assert all(min(abs(x - 98.25), abs(x - 101.75)) <= 0.081 for x in xs)        # only along the two long sides
    assert shapely.Point(100.0, 3.6).within(poly)


def test_crossing_sides_reach_the_ground():
    """the crossing ramps over a filled ditch: paving edging and gravel batter run down to the ground beside it"""
    class B:
        def __init__(self):
            self.parts = []

        def add(self, layer, mat, V, UV, T, src=None, **kw):
            self.parts.append(SimpleNamespace(layer=layer, mat=mat, V=np.asarray(V), UV=np.asarray(UV), T=np.asarray(T)))
    poly = Polygon([(98.25, 3.52), (101.75, 3.52), (101.75, 8.0), (98.25, 8.0)])
    V = np.array([[x, y, 100.0] for x, y in poly.exterior.coords[:-1]])
    zf = lambda q: 99.2                                   # noqa: E731  ground 0.8 m under the crossing
    for mat, emat in ((PLT.DRIVE_MAT, "curb_concrete"), (PLT.DRIVE_GRAVEL_MAT, PLT.DRIVE_GRAVEL_MAT)):
        b = B()
        assert PLT._crossing_edging(b, poly, V, np.zeros((0, 3), int), np.array([0.0, -1.0]), _carriage(), "t", mat=mat, zf=zf) > 0
        p = b.parts[0]
        assert p.mat == emat and p.V[:, 2].min() <= 99.2 + 1e-6 and p.UV.shape == (len(p.V), 2)


def test_no_edging_on_the_seam_with_the_apron():
    class B:
        def __init__(self):
            self.parts = []

        def add(self, layer, mat, V, UV, T, src=None, **kw):
            self.parts.append(SimpleNamespace(V=np.asarray(V)))
    poly = Polygon([(98.25, 3.52), (101.75, 3.52), (101.75, 8.0), (98.25, 8.0)])
    V = np.array([[x, y, 100.0] for x, y in poly.exterior.coords[:-1]])
    apron = Polygon([(101.8, 5.0), (106.0, 5.0), (106.0, 12.0), (101.8, 12.0)])   # beside the east side, from 5 m on
    b = B()
    PLT._crossing_edging(b, poly, V, np.zeros((0, 3), int), np.array([0.0, -1.0]), _carriage(), "t", apron=apron)
    P = b.parts[0].V
    east = P[np.abs(P[:, 0] - 101.75) < 0.1]
    assert len(east) and east[:, 1].max() < 5.0 - 0.2      # the east edging stops where the apron begins
    assert (np.abs(P[:, 0] - 98.25) < 0.1).sum() > 0        # the free west side keeps it


def test_grey_driveway_mesh_joins_oblique_sidewalk_on_its_outline():
    from shapely.geometry import LineString, box
    from roads.meshing import MeshBuf
    from roads.profile import Heightfield
    from streetscape import paved as PV

    sidewalk_edge = LineString([(0, 5.15), (12, 6.8)])
    roads = Polygon([(0, -4), (12, -4), *list(sidewalk_edge.coords)[::-1]])
    gate = {"m": np.array([6., 9.]), "n": np.array([0., -1.]), "w": 3.5}
    plot = {
        "id": "test", "key": "test", "poly": box(2, 9, 10, 18), "age": "new",
        "lay": {"gate": gate, "garage": box(3, 15, 9, 18), "wicket": None, "wickets": []},
        "access": {"d_cw": 5.5, "kind": NW.URBAN, "walk": "sidewalk_paving", "kerbed": True},
    }
    items = PLT.paved_items({"plots": [plot]}, roads, Polygon(), [])
    apron, = [item for item in items if item["id"].startswith("plot:test:drive")]
    mesh = shapely.union_all(shapely.polygons(PV.triangulate(apron["poly"])))
    assert mesh.intersection(roads).area < 1e-9
    # The material boundary deviates by at most 1 cm (footprint grid resolution).
    expected_seam = sidewalk_edge.intersection(box(4.30, 5, 7.70, 7))
    assert mesh.boundary.buffer(0.01).covers(expected_seam)
    grid = np.full((21, 21), 100.)
    hf = Heightfield(grid, [0., 0., 20., 20.], [0., 0.])
    # Simulate an actual sidewalk edge shifted slightly inward from the rounded footprint.
    walk = roads.buffer(-0.005)
    height = lambda e, n: 100.12 + e * 0.01
    top = SimpleNamespace(top=lambda e, n: height(e, n) if walk.covers(shapely.Point(e, n)) else np.nan)
    ground = MeshBuf()
    PV.build_meshes(ground, [apron], grid, hf, roads_poly=roads, road_surface=top)
    for part in (p for p in ground.parts if p.src == apron["id"]):
        seam = shapely.dwithin(shapely.points(part.V[:, :2]), sidewalk_edge, 1e-6)
        assert seam.any()
        np.testing.assert_allclose(part.V[seam, 2], height(*part.V[seam, :2].T), atol=0.002, rtol=0.)
    buf = MeshBuf()
    assert PLT._verge_overlay(buf, plot, SimpleNamespace(top=lambda e, n: 0.),
                              "test", lambda q: 0., roads, box(0, -4, 12, 3.5)) == 0
    assert not buf.parts


def test_mixed_junction_kerb_tapers_to_rural_gutter(monkeypatch):
    from roads import meshing as M
    from roads import standards as S

    points = np.column_stack([np.arange(9, dtype=float), np.zeros(9)])
    tags = [("end", 0, 1.), *[("segment",)] * 7, ("end", 1, -1.)]
    arms = [SimpleNamespace(chain=SimpleNamespace(kind=kind, side={"L": {}, "R": {}}), end="a", s=float)
            for kind in (NW.URBAN, NW.RURAL)]
    j = SimpleNamespace(id="test", arms=arms, trims=[0., 0.])
    monkeypatch.setattr(M, "_outward", lambda *args: np.array([0., -1.]))
    monkeypatch.setattr(M, "side_params", lambda chain, *_: (chain.kind, S.KERB_HEIGHT, 0., S.FLANGE_DEPTH, 0))
    monkeypatch.setattr(M, "_corner_gaps", lambda *args: (np.full(9, np.inf), np.zeros(9)))
    for reverse in (False, True):
        ordered = points[::-1] if reverse else points
        j.arms = arms[::-1] if reverse else arms
        for coarse in (False, True):
            buf = M.MeshBuf()
            M.build_corner_strips(buf, None, j, list(zip(ordered, tags)), np.full(9, 100.), coarse)
            kerbs = [p for p in buf.parts if p.mat == ("collision_curb" if coarse else "curb_concrete")]
            assert kerbs
            vertices = np.concatenate([p.V for p in kerbs])
            np.testing.assert_allclose(vertices[vertices[:, 0] == 8.], [[8., 0., 100.]] * (2 * len(kerbs)))
            assert vertices[vertices[:, 0] == 6., 2].max() == 100. + 0.5 * S.KERB_HEIGHT
