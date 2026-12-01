"""Tied-arch superstructure using the generated DW676 deck as its datum."""
import numpy as np

from roads import meshing as M
from .truss_bridge import BOARD, CONC, STEEL, _facing, _member, _strip

UP = np.array([0., 0., 1.])


def build(acc, buf, deck, options, east, src):
    """Emit the two ribs, hangers, overhead X bays and the cantilevered east walk."""
    length = deck.L
    start = length * (1 - options["arch_span_fraction"]) / 2
    end = length - start
    width = options["arch_width_m"]
    depth = options["arch_depth_m"]
    rise = options["arch_rise_m"]
    outward = options["truss_out_m"]
    tie_depth = options["bottom_d_m"]
    clearance = options["headroom_m"]
    span = end - start

    def rib(x, sign):
        u = (x - start) / span
        return deck.edge(x, sign, outward, depth / 2 + 4 * rise * u * (1 - u))

    # Eight vertical hanger pairs. Their outer stations are also the portals;
    # all seven X bays are entirely within the checked clearance envelope.
    panels = np.linspace(start + span * .17, end - span * .17, 8)
    tops = [[rib(x, sign) for x in panels] for sign in (1, -1)]
    road_max = max(deck.at(x)["c"][2] for x in np.linspace(panels[0], panels[-1], 35))
    clear_m = min(p[2] for row in tops for p in row) - .36 - road_max
    cross_braced = clear_m >= clearance
    for layer, segments in (("buildings", 32), ("buildings_low", 16)):
        stations = np.linspace(start, end, segments + 1)
        for sign, nodes in zip((1, -1), tops):
            lateral = lambda x: deck.at(x)["n"] * sign
            _strip(acc, layer, STEEL, [rib(x, sign) for x in stations],
                   [lateral(x) for x in stations], width, depth / 2)
            tie_x = np.unique(np.r_[0., start, panels, end, length])
            _strip(acc, layer, STEEL, [deck.edge(x, sign, outward, -tie_depth / 2) for x in tie_x],
                   [lateral(x) for x in tie_x], width * .78, tie_depth / 2)
            for x, top in zip(panels, nodes):
                a = deck.edge(x, sign, outward, .07)
                _member(acc, layer, STEEL, a, top, lateral(x), .115, .115)
                if layer == "buildings":
                    _member(acc, layer, STEEL, a, a + .46 * UP, lateral(x), .23, .29, skip=())
            for x, direction in ((start, -1), (end, 1)):
                st = deck.at(x)
                a = deck.edge(x, sign, outward, .58) + st["t"] * direction * .22
                _member(acc, layer, STEEL, a - .56 * UP, a + .62 * UP, lateral(x), .23, .20, skip=())
                sides = lateral(x) * .19
                a += st["t"] * direction * .11
                acc.quad(layer, BOARD, *_facing([a-sides-.38*UP, a+sides-.38*UP,
                                                 a+sides+.47*UP, a-sides+.47*UP], st["t"] * direction))
        if cross_braced:
            for k, (a, b) in enumerate(zip(*tops)):
                if layer == "buildings" or k in (0, len(panels) - 1):
                    _member(acc, layer, STEEL, a - .15 * UP, b - .15 * UP, UP, .28, .23)
            for k in range(len(panels) - 1):
                for left, right in ((0, 1), (1, 0)):
                    _member(acc, layer, STEEL, tops[left][k], tops[right][k + 1], UP, .13, .13)

    # Guard the steel at road height. The lane mesh and its collision are retained.
    for sign in (1, -1):
        for x0, x1 in zip(np.linspace(0, length, 9)[:-1], np.linspace(0, length, 9)[1:]):
            a, b = [deck.edge(x, sign, outward) for x in (x0, x1)]
            mid = (a + b) / 2
            st = deck.at((x0 + x1) / 2)
            M.box(buf, "collision", "collision_steel", mid[:2], st["t"][:2], (x1 - x0) / 2,
                  width / 2, min(a[2], b[2]) - tie_depth, max(a[2], b[2]) + .85, src + ":tie")

    walk = options["walk_out_m"]
    stations = np.union1d(np.linspace(0, length, 16), deck.ribbon_stations())
    offsets = walk * np.clip(np.minimum(stations, length - stations) / options["landing_taper_m"], 0, 1)
    sides = [deck.at(x)["n"] * east for x in stations]
    slab = [deck.edge(x, east, w / 2, -.15) for x, w in zip(stations, offsets)]
    for layer in ("buildings", "buildings_low"):
        _strip(acc, layer, CONC, slab, sides, offsets, .15, faces=(0, 1, 2))
        for sign, out in ((east, offsets), (-east, np.zeros_like(offsets))):
            points = [deck.edge(x, sign, w - .07, 1.12) for x, w in zip(stations, out)]
            normals = [deck.at(x)["n"] * sign for x in stations]
            _strip(acc, layer, STEEL, points, normals, .08, .036)
            for i, x in enumerate(np.linspace(0, length, 29)):
                if layer == "buildings_low" and i % 2:
                    continue
                q = deck.edge(x, sign, float(np.interp(x, stations, out)) - .07)
                _member(acc, layer, STEEL, q, q + 1.12 * UP, deck.at(x)["n"], .065, .065)
            if layer == "buildings":
                for dz in (.38, .78):
                    _strip(acc, layer, STEEL, np.array(points) + (dz - 1.12) * UP, normals, .05, .025)
    for x in panels:
        a = deck.edge(x, east, outward, -.64)
        b = deck.edge(x, east, walk - .10, -.29)
        _member(acc, "buildings", STEEL, a, b, deck.at(x)["t"], .18, .24)
    return {"arch_m": round(span, 2), "rise_m": rise, "hanger_pairs": len(panels),
            "x_bays": len(panels) - 1 if cross_braced else 0, "clearance_lower_bound_m": round(clear_m, 2)}
