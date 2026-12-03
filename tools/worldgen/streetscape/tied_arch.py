"""Tied-arch superstructure using the generated DW676 deck as its datum."""
import numpy as np

from roads import meshing as M
from .truss_bridge import BOARD, CONC, STEEL, _facing, _member, _strip

UP = np.array([0., 0., 1.])
REVETMENT = "bridge_concrete_revetment"


def bank_apron(acc, deck, x, direction, half_depth, half_width, crest_z, zground, shape):
    """Fan a revetment out from the river face of the retaining wall to the local ground."""
    st = deck.at(x)
    along = direction * st["t"]
    across = st["n"]
    face = st["c"] + half_depth * along
    face[2] = crest_z
    angles = np.linspace(-np.pi / 2, np.pi / 2, 9)
    offsets = np.sin(angles)[:, None] * across
    crest = face + half_width * offsets
    toe_run = 1.0 + (shape["run_m"] - 1.0) * np.cos(angles)
    toe = face + (half_width + shape["flare_m"]) * offsets + toe_run[:, None] * along
    for p in toe:
        p[2] = zground(*p[:2]) - .10  # bury the toe in the terrain
    toe_back = toe[[0, -1]] - (1.0 + 2 * half_depth) * along
    for p in toe_back:
        p[2] = zground(*p[:2]) - .10
    for layer, stride in (("buildings", 1), ("buildings_low", 2)):
        for i in range(0, len(angles) - 1, stride):
            j = i + stride
            acc.quad(layer, REVETMENT, *_facing([crest[i], crest[j], toe[j], toe[i]], UP))
        for i, back in zip((0, -1), toe_back):
            rear = crest[i] - 2 * half_depth * along
            acc.quad(layer, REVETMENT, *_facing([rear, crest[i], toe[i], back], UP))
    center = len(angles) // 2
    return {"crest_en_z": crest[center].tolist(), "toe_en_z": toe[center].tolist(),
            "toe_ground_z": float(toe[center, 2] + .10), "toe_width_m": 2 * (half_width + shape["flare_m"])}


def _east_rail_return(acc, layer, deck, east, stations, width_at, run):
    """Take the top rail into the slab with a quarter-ellipse at each landing."""
    length = deck.L
    body = stations[(stations > run) & (stations < length - run)]
    angle = np.linspace(0, np.pi / 2, 7 if layer == "buildings" else 4)
    ends = run * (1 - np.sin(angle))
    heights = 1.12 - 1.22 * (1 - np.cos(angle))
    rail_x = np.r_[ends[::-1], body, length - ends]
    rail_z = np.r_[heights[::-1], np.full(len(body), 1.12), heights]
    points = [deck.edge(x, east, width_at(x) - .07, h) for x, h in zip(rail_x, rail_z)]
    normals = [deck.at(x)["n"] * east for x in rail_x]
    _strip(acc, layer, STEEL, points, normals, .08, .036)
    posts = np.linspace(0, length, 29 if layer == "buildings" else 15)
    posts = np.r_[run, posts[(posts > run) & (posts < length - run)], length - run]
    for x in posts:
        q = deck.edge(x, east, width_at(x) - .07)
        _member(acc, layer, STEEL, q, q + 1.12 * UP, deck.at(x)["n"], .065, .065)
    if layer == "buildings":
        body_points = np.asarray(points[len(ends) - 1:1 - len(ends)])
        body_normals = normals[len(ends) - 1:1 - len(ends)]
        for dz in (.38, .78):
            _strip(acc, layer, STEEL, body_points + (dz - 1.12) * UP, body_normals, .05, .025)
        return [{"full_height_en_z": points[i].tolist(), "tip_en_z": points[j].tolist(),
                 "tip_z_above_cap_m": float(rail_z[j])}
                for i, j in ((len(ends) - 1, 0), (-len(ends), -1))]
    return None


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
    taper = options["landing_taper_m"]
    rail_return = options.get("rail_return_m")
    stations = np.union1d(np.linspace(0, length, 16), deck.ribbon_stations())
    slab_stations = stations
    if rail_return is not None:
        if not 0 < rail_return <= taper < length / 2:
            raise ValueError(f"{src}: require 0 < rail_return_m <= landing_taper_m < half the deck")
        slab_stations = np.union1d(stations, [taper, length - taper])

    def width_at(x):
        return walk * np.clip(np.minimum(x, length - x) / taper, 0, 1)

    offsets = width_at(slab_stations)
    sides = [deck.at(x)["n"] * east for x in slab_stations]
    slab = [deck.edge(x, east, w / 2, -.15) for x, w in zip(slab_stations, offsets)]
    east_rail_ends = None
    for layer in ("buildings", "buildings_low"):
        _strip(acc, layer, CONC, slab, sides, offsets, .15, faces=(0, 1, 2))
        if rail_return is not None:
            ends = _east_rail_return(acc, layer, deck, east, slab_stations, width_at, rail_return)
            if ends is not None:
                east_rail_ends = ends
        rails = [(-east, np.zeros_like(stations))]
        if rail_return is None:
            rails.insert(0, (east, offsets))
        for sign, out in rails:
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
    info = {"arch_m": round(span, 2), "rise_m": rise, "hanger_pairs": len(panels),
            "x_bays": len(panels) - 1 if cross_braced else 0, "clearance_lower_bound_m": round(clear_m, 2)}
    if east_rail_ends is not None:
        info["east_rail_ends"] = east_rail_ends
    return info
