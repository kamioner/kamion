"""ADR 0190 (review REVIEW-2026-11-13-s19-0180-r2 P2-3 / P2-4 / P2-5): the tower by the Kwadrat lane - light band
windows under a dark lintel line on the white SE wall, white-framed clear-glass windows in the gable column, authored
roof masts (override `roof_masts`); both LODs draw the same windows, lintels and masts; no new material."""
import numpy as np
import pytest
import shapely

from test_buildings_0167 import TOWER, _build, _loaded
from test_buildings_0180 import SE, SW, _on_wall, _rule


def _normal(b, bearing):
    """Exact outward normal of the longest footprint edge looking to the bearing (rad) and its plane offset."""
    n0 = np.array([np.sin(bearing), np.cos(bearing)])
    c = np.asarray(b["poly"].exterior.coords)
    cen = np.asarray(b["poly"].centroid.coords[0])
    best = None
    for p, q in zip(c[:-1], c[1:]):
        d = q - p
        L = float(np.hypot(*d))
        for n in (np.array([d[1], -d[0]]) / L, np.array([-d[1], d[0]]) / L):
            if n @ n0 > 0.97 and p @ n > cen @ n and (best is None or L > best[0]):
                best = (L, n, float(p @ n))
    return best[1], best[2]


def _fr():
    from streetscape import frontage as FR
    return FR


def test_band_lights_are_hashed_white_joinery_windows():
    from streetscape import facade_atlas as FA
    FR = _fr()
    assert sum(s for s, _, _ in FR.BAND_LIGHTS) == 100
    li = FR.band_lights("k", 400)
    assert li == FR.band_lights("k", 400) and li != FR.band_lights("k2", 400)            # deterministic, keyed
    var = [None if r == FR.BLIND_ROW else FA.FAR_ROWS["office"][r][b][1] for r, b, _ in li]
    assert set(var) == {None, 2, 4}                               # white blind / white frames: no beige blind (0)
    assert all(b in (0, 1) for r, b, _ in li if r == FR.BLIND_ROW) and all(c == 0.0 for _, _, c in li)
    light = var.count(None) / len(li)
    assert 0.5 < light < 0.75 and 0.03 < var.count(2) / len(li) < 0.2, (light, var.count(2))
    # the blind is the inside of the white sheet cell, the same piece on both LODs (atlas metres / far-row metres)
    kind, v_, (f0, f1), w = FR.BLIND_CELL
    cu, cv, cw, ch = FA.cell(kind, v_)
    for piece in (0, 1):
        u0, v0, rw, rh = FR.blind_rect(piece)
        assert cu + 0.05 < u0 and u0 + rw < cu + cw - 0.05 and cv < v0 and v0 + rh < cv + ch and rw == w
        uv = FR.blind_far_uv(piece)
        vf = FA.far_row_v(f"balcony_{v_}", 0) + 0.02
        assert uv[1][0] - uv[0][0] == pytest.approx(w) and uv[0][1] == pytest.approx(vf + (v0 - cv))
        assert uv[2][1] == pytest.approx(vf + (v0 - cv) + rh) and 0.2 < uv[0][0] and uv[1][0] < 2.8


def test_far_uv_crop_cuts_the_bottom_of_the_window():
    from streetscape import facade_atlas as FA
    FR = _fr()
    v = FA.far_row_v("office", 1)
    full, crop = FR.far_uv((0, 1.5, 0, 1.3, "office", 1, 2)), FR.far_uv((0, 1.5, 0, 1.3, "office", 1, 2, None), 0.36)
    assert full[0][1] == pytest.approx(v + 0.9) and full[2][1] == pytest.approx(v + 2.5)
    assert crop[0][1] == pytest.approx(v + 0.9 + 0.36 * 1.6) and crop[2][1] == full[2][1]
    assert [q[0] for q in crop] == [q[0] for q in full]


def test_rule_fields_are_validated():
    r = _rule(windows="ribbon", glazing="light", lintel_m=0.15, reveal_m=0.06)
    assert r["lintel_m"] == 0.15 and r["reveal_m"] == 0.06 and _rule(windows="ribbon")["lintel_m"] == 0.0
    for bad in ({"lintel_m": 0.8}, {"reveal_m": 0.01}, {"lintel_m": -0.1},
                {"bright_blinds": True}, {"wall_tint": [0.8, 0.8]}, {"ac_from_top": [4, 5]}):
        with pytest.raises(ValueError):
            _rule(windows="ribbon", **bad)
    FR = _fr()
    wins = FR.facade_windows(r, 10.0, 0.0, 0.45, 3.5, 8.5, 2, "k")
    lin = FR.facade_lintels(r, wins)
    assert len(lin) == len(wins) == 2 and all(l[2] == w[3] and l[3] == pytest.approx(w[3] + 0.15) and l[0] < w[0]
                                              and l[1] > w[1] for l, w in zip(lin, wins))
    assert all(len(w) == 8 and len(w[7]) == FR.ribbon_lights(w[1] - w[0]) for w in wins)
    assert FR.facade_lintels(_rule(windows="ribbon"), wins) == []


def test_tower_se_wall_has_a_dark_lintel_over_every_band_on_both_lods():
    FR = _fr()
    b = _loaded({TOWER})[TOWER]
    buf = _build(b)
    n, wall = _normal(b, SE)
    for layer, proud, quads in (("buildings", FR.LINTEL_PROUD_M[0], 1), ("buildings_low", FR.LINTEL_PROUD_M[1], 1)):
        tri = _on_wall(buf, layer, FR.LINTEL_MAT, SE, -1e9)
        tri = tri[(np.abs(np.ptp(tri[:, :, 2], axis=1) - 0.15) < 1e-6)                   # the 0.15 m front faces,
                  & (np.abs(tri[:, :, :2] @ n - (wall + proud)).max(1) < 5e-3)]          # proud of the wall: no z-fight
        assert len(tri) == 22 * 2 * quads, (layer, len(tri))                             # 11 storeys x 2 runs
    # the lintel sits right on the band head, on both LODs at the same height
    zs = []
    for layer, proud in (("buildings", FR.LINTEL_PROUD_M[0]), ("buildings_low", FR.LINTEL_PROUD_M[1])):
        zs.append(sorted({round(float(t[:, 2].min()), 3) for t in _on_wall(buf, layer, FR.LINTEL_MAT, SE, -1e9)
                          if abs(np.ptp(t[:, 2]) - 0.15) < 1e-6 and np.abs(t[:, :2] @ n - (wall + proud)).max() < 5e-3}))
    assert zs[0] == zs[1] and len(zs[0]) == 11


def test_tower_se_band_cells_are_the_light_variants_on_both_lods():
    from streetscape import facade_atlas as FA
    FR = _fr()
    b = _loaded({TOWER})[TOWER]
    buf = _build(b)
    near = {FA.cell(FA.BRIGHT_OFFICE, i)[:2] for i in range(2)}
    far = set(FA.BRIGHT_OFFICE_FAR)
    dark_near = FA.cell("off", 2)[:2]
    n, wall = _normal(b, SE)
    counts = {}
    for layer, material in (("buildings", "facade_atlas"), ("buildings_low", "plaster_white__far_ribbon")):
        panes = {}
        for p in (p for p in buf.parts if p.layer == layer and p.mat == material):
            tri, uv = p.V[p.T], p.UV[p.T]
            normal = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
            on_wall = (normal[:, :2] @ n > 0) & (np.abs(tri[:, :, :2] @ n - wall).max(1) < 0.005)
            for coords, tx in zip(tri[on_wall], uv[on_wall]):
                if abs(np.ptp(coords[:, 2]) - 1.55) > 1e-6:
                    continue
                cell = tuple(np.round(tx.min(0), 5))
                bright = cell in (near if layer == "buildings" else far)
                if layer == "buildings":
                    assert bright or cell == dark_near, cell
                elif not bright:
                    assert cell[1] >= FA.far_row_v("office", 0), cell
                panes[tuple(np.round(coords.min(0), 5))] = bright
        counts[layer] = panes
    assert counts["buildings"] == counts["buildings_low"]
    bright = list(counts["buildings"].values())
    assert len(bright) == 19 * 11 and 0.80 < sum(bright) / len(bright) < 1

    # A stronger dark share exercises the cap independently of this building's seed or pane count.
    lights = FR.band_lights("cap", 400, (50, 0, 50), bright_blinds=True)
    dark = [row != FR.BRIGHT_BLIND_ROW for row, _, _ in lights]
    assert 20 < sum(dark) < 200
    assert not any(a and b and c for a, b, c in zip(dark, dark[1:], dark[2:]))


def test_tower_gable_windows_are_white_framed_clear_glass_with_a_shallow_reveal():
    from streetscape import facade_atlas as FA
    b = _loaded({TOWER})[TOWER]
    assert b["ovr"]["facades"][0]["variants"] == [2] and b["ovr"]["facades"][0]["reveal_m"] == 0.06
    buf = _build(b)
    n, wall = _normal(b, SW)
    tri = _on_wall(buf, "buildings", "facade_atlas", SW, 238.0)
    panes = tri[np.abs(np.ptp(tri[:, :, 2], axis=1) - 1.6) < 1e-6]
    assert len(panes) == 20 and np.allclose(panes[:, :, :2] @ n, wall - 0.06, atol=5e-3)
    u0, v0, w, h = FA.cell("off", 2)
    units = []
    for p in buf.parts:
        if p.layer == "buildings" and p.mat == "facade_atlas":
            t, uv = p.V[p.T], p.UV[p.T]
            sel = (np.abs(np.ptp(t[:, :, 2], axis=1) - 1.6) < 1e-6) & (np.abs((t[:, :, :2] @ n).mean(1) - (wall - 0.06)) < 5e-3)
            c = uv[sel].mean(1)
            assert ((c[:, 0] > u0) & (c[:, 0] < u0 + w) & (c[:, 1] > v0) & (c[:, 1] < v0 + h)).all()
            front = t[np.abs((t[:, :, :2] @ n).mean(1) - (wall + 0.35)) < 5e-3]
            units.extend(front[np.isclose(np.ptp(front[:, :, 2], axis=1), 0.60)])
    units = np.asarray(units)
    assert len(units) == 4  # two faces, two triangles each
    sills = np.unique(np.round(panes[:, :, 2].min(1), 6))[::-1]
    assert sorted(set(np.round(units[:, :, 2].max(1), 6))) == pytest.approx(sorted(sills[3:5] - 0.12))
    tangent = np.array([n[1], -n[0]])
    assert np.mean(units[:, :, :2] @ tangent) == pytest.approx(np.mean(panes[:, :, :2] @ tangent))


def test_tower_sw_storefront_uses_the_same_footprint_and_awning_on_both_lods():
    FR = _fr()
    b = _loaded({TOWER})[TOWER]
    buf = _build(b)
    normal, wall = _normal(b, SW)
    bearing = float(np.arctan2(normal[0], normal[1]))
    tangent = np.array([normal[1], -normal[0]])
    widths = []
    for layer, glass, offset in (("buildings", FR.GLASS, -FR.GLASS_DEPTH),
                                 ("buildings_low", FR.FRAME, FR.LOD1_PANE_PROUD_M)):
        panes = _on_wall(buf, layer, glass, bearing, wall - 0.2)
        panes = panes[(panes[:, :, 2].max(1) < 103.4)
                      & np.all(np.isclose(panes[:, :, :2] @ normal - wall, offset, atol=0.005), axis=1)]
        widths.append(np.ptp(panes[:, :, :2] @ tangent))
        assert panes[:, :, 2].min() == pytest.approx(100.2)
        assert panes[:, :, 2].max() == pytest.approx(102.75)
        trim = _on_wall(buf, layer, FR.FRAME, bearing, wall - 0.2)
        trim_offset = -0.07 if layer == "buildings" else FR.LOD1_PANE_PROUD_M + 0.01
        assert ((np.ptp(trim[:, :, 2], axis=1) > 1.95) & (trim[:, :, 2].max(1) < 103)
                & np.all(np.isclose(trim[:, :, :2] @ normal - wall, trim_offset, atol=0.005), axis=1)).sum() == 14
        shade = np.concatenate([p.V[p.T] for p in buf.parts if p.layer == layer and p.mat == FR.FRAME])
        shade = shade[(shade[:, :, :2] @ normal).max(1) > wall + 1.7]
        assert len(shade) == 6 and (shade[:, :, :2] @ normal).max() - wall == pytest.approx(1.75)
        assert shade[:, :, 2].max() == pytest.approx(103.27)
    assert widths[0] == pytest.approx(widths[1]) and 13 < widths[0] < 15
    with pytest.raises(ValueError, match="storefront"):
        _rule(windows="column", storefront={"awning_depth_m": 1.75})


def test_roof_mast_specs_are_validated():
    FR = _fr()
    assert FR.roof_mast_specs(None) is None and FR.roof_mast_specs([]) is None
    s = FR.roof_mast_specs([{"kind": "lattice", "facing": "SW", "height_m": 9.5, "sectors": 3}])[0]
    assert s["side_m"] == 0.5 and s["material"] == FR.ROOF_MAST_MAT and s["panel_material"] == FR.ROOF_PANEL_MAT
    for bad in ({"kind": "tower", "facing": "SW"}, {"kind": "pole", "facing": "up"}, {"kind": "pole", "facing": "S", "height_m": 40},
                {"kind": "pole", "facing": "S", "u": 1.5}, {"kind": "pole", "facing": "S", "sectors": 9},
                {"kind": "pole", "facing": "S", "material": "no_such_material"}):
        with pytest.raises(ValueError):
            FR.roof_mast_specs([bad])


def test_tower_roof_carries_the_authored_masts_on_both_lods():
    FR = _fr()
    b = _loaded({TOWER})[TOWER]
    specs = b["ovr"]["roof_masts"]
    # ADR 0200: + the middle mast (11 m) and the lattice masts of the N and E corners
    assert len(specs) == 10 and sum(s["kind"] == "lattice" for s in specs) == 5
    buf = _build(b)
    low_walls = [p for p in buf.parts if p.layer == "buildings_low" and "__far_" in p.mat]
    zwall = max(float(p.V[:, 2].max()) for p in low_walls)
    hull = b["poly"].buffer(0.9)
    tops = {}
    for layer in ("buildings", "buildings_low"):
        V = [p.V[p.T].reshape(-1, 3) for p in buf.parts if p.layer == layer and p.mat in (FR.ROOF_MAST_MAT, FR.ROOF_PANEL_MAT)]
        V = np.concatenate(V)
        V = V[V[:, 2] > zwall + 0.5]                             # above the attic: only masts reach there
        assert len(V) > 300, (layer, len(V))
        assert shapely.contains_xy(hull, V[:, 0], V[:, 1]).all()     # nothing hangs out over the street
        tops[layer] = float(V[:, 2].max())
        # the five lattice masts and the five poles: tops cluster at 10 distinct plan positions
        top_pts = {(round(float(x), 0), round(float(y), 0)) for x, y, z in V if z > zwall + 1.8}
        assert len(top_pts) >= 10, (layer, len(top_pts))
    assert tops["buildings"] == pytest.approx(tops["buildings_low"])                    # same silhouette height
    assert tops["buildings"] == pytest.approx(zwall - 0.3 + 11.0 + 1.2, abs=0.4)         # middle mast + spike (ADR 0200)
    # no material the tower did not draw before (galvanised steel + white render, both LODs)
    assert FR.ROOF_MAST_MAT in buf.mats("buildings") and FR.ROOF_MAST_MAT in buf.mats("buildings_low")
    assert not any(m.startswith("frontage_") or m == "window_frame" for m in buf.mats("buildings_low"))


def test_tower_has_no_external_downpipes():
    """ADR 0190: the pair of galvanised pipes 0.7 m apart in the NW wall and the pairs at the corners (ADR 0184 par. 4)
    are gone on both LODs - every `downpipe` triangle of the tower is a roof mast now."""
    FR = _fr()
    b = _loaded({TOWER})[TOWER]
    assert b["ovr"]["downpipes"] is False
    buf = _build(b)
    zwall = max(float(p.V[:, 2].max()) for p in buf.parts if p.layer == "buildings_low" and "__far_" in p.mat)
    for layer in ("buildings", "buildings_low"):
        for p in buf.parts:
            if p.layer == layer and p.mat == FR.ROOF_MAST_MAT:
                tri = p.V[p.T]
                below = tri[tri[:, :, 2].min(1) < zwall - 0.5]          # AC brackets, the entrance canopy: small
                assert len(below) == 0 or float(np.ptp(below[:, :, 2], axis=1).max()) < 3.0, layer   # no pipe run


def test_roof_mast_faces_look_outwards():
    FR = _fr()

    class Acc:
        def __init__(self):
            self.t = []

        def add(self, layer, mat, V, T, UV=None, UV1=None):
            V = np.asarray(V, float)
            self.t += [(layer, mat, V[list(t)]) for t in np.asarray(T).reshape(-1, 3)]

        def quad(self, layer, mat, a, b, c, d, uv=None, uv1=None):
            self.add(layer, mat, [a, b, c, d], [[0, 1, 2], [0, 2, 3]])

        def box(self, layer, mat, c, ax, ay, az, skip=()):
            from streetscape.buildings_mesh import Acc as A
            A.box(self, layer, mat, c, ax, ay, az, skip)
    acc = Acc()
    spec = FR.roof_mast_specs([{"kind": "pole", "facing": "S", "height_m": 3.0, "dishes": 1, "sectors": 1}])
    c = [np.array(q) for q in ((0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0))]       # outward normal = right of travel
    edges = [(c[i], c[(i + 1) % 4]) for i in range(4)]
    out = FR.roof_masts(acc, spec, edges, 20.0)
    assert out[0]["placed"] and out[0]["n"] == pytest.approx(1.0) and out[0]["e"] == pytest.approx(5.0)
    for layer in ("buildings", "buildings_low"):
        # ADR 0200: the drum is galvanised like the pole and hangs below the panel; the panel is the light radome
        pan = np.array([t for la, m, t in acc.t if la == layer and m == FR.ROOF_PANEL_MAT])
        gal = np.array([t for la, m, t in acc.t if la == layer and m == FR.ROOF_MAST_MAT])
        drum = gal[np.abs(gal.mean(1)[:, 1] - 1.0) > 0.12]                                   # off the pole axis (n = 1)
        if layer == "buildings":                                    # LOD0 bracket arms: thin, between pole and panel
            drum = drum[np.ptp(drum[:, :, 2], axis=1) > 0.05]
        assert len(pan) >= 10 and float(drum[:, :, 2].max()) < float(pan[:, :, 2].min()) + 1e-6
        # drum and panel are convex solids away from the pole: every face normal points away from its solid's centre
        for grp in (pan, drum):
            assert len(grp) >= 6
            cen = grp.reshape(-1, 3).mean(0)
            nn = np.cross(grp[:, 1] - grp[:, 0], grp[:, 2] - grp[:, 0])
            assert ((nn * (grp.mean(1) - cen)).sum(1) > -1e-9).all(), layer
