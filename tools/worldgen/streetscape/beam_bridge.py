"""Steel girder bridge on a generated road deck, with authored span proportions."""

import numpy as np
from shapely import Polygon

from roads import meshing as M
from roads.network import DENSE
from . import buildings_mesh as BM, hero_bridge as HB, paved
from .truss_bridge import _member, _strip

KIND = "beam_bridge"
LAYERS = ("buildings", "buildings_low")
CONCRETE = "bridge_concrete"
GIRDER = "steel_painted_grey"
RAIL = "truss_steel"
UP = np.array([0.0, 0.0, 1.0])
# WORKING_VALUE: cross-section of the rebuilt steel superstructure.
GIRDER_DEPTH = 1.18
GIRDER_OFFSETS = (-2.85, 0.0, 2.85)
# WORKING_VALUE: sample the conformed 1 m terrain on a finer grid and retain embedment.
FOUNDATION_STEP_M = 0.25
FOUNDATION_EMBEDMENT_M = 0.65


def plan(net, overrides):
    """Resolve each override once. A missing or fragmented span keeps the generic bridge."""
    targets = {}
    report = []
    for override in overrides:
        if override.get("kind") != KIND:
            continue
        ways = {str(w) for w in override["target"]["osm_way"]}
        chains = HB._chains(net, ways)
        if len(chains) == 1:
            c = chains[0]
            # mark_walled_ramps also sets c.bridge on retained approaches. Match the
            # load-bearing span, as the generic support generator does.
            open_bridge = c.bridge & ~c.meta.get("walled", np.zeros_like(c.bridge))
            samples = np.flatnonzero(open_bridge)
            runs = [r for r in np.split(samples, np.flatnonzero(np.diff(samples) > 1) + 1) if len(r) > 1]
            sections = {i for i, sec in enumerate(net.sec_list) if sec.bridge and
                        str(sec.edge_id).split(":")[0].lstrip("w") in ways}
            match = [r for r in runs if np.isin(c.sec_idx[r], list(sections)).all()]
            if len(match) == 1:
                start = max(float(c.line.s[match[0][0]]), c.t_a)
                end = min(float(c.line.s[match[0][-1]]), c.length - c.t_b)
                # WORKING_VALUE: allow sampling at tag boundaries but reject an unrelated bridge run.
                if abs((end - start) / override["reference_run_m"] - 1) <= 0.05:
                    if c.id in targets:
                        raise ValueError(f"bridge chain {c.id}: competing replacements "
                                         f"{targets[c.id][0]['id']} and {override['id']}")
                    # The design span sequence is authored west to east, regardless of chain direction.
                    ends = (start, end) if c.line.point(start)[0] < c.line.point(end)[0] else (end, start)
                    targets[c.id] = (override, ends)
                    continue
        net.overrides_stale.append(override["id"])
        report.append({"id": override["id"], "status": "stale", "why": "expected one full elevated run"})
    return targets, report


class Deck:
    def __init__(self, chain, ends):
        self.chain = chain
        self.start, end = ends
        self.direction = np.sign(end - self.start)
        self.length = abs(end - self.start)

    def at(self, x):
        s = self.start + self.direction * x
        row = HB._station(self.chain, s)
        left, right = np.array(row["l"]), np.array(row["r"])
        t, n = self.chain.line.frame(s)
        along = np.append(t * self.direction, 0.0)
        north = np.append(n * np.sign(n[1]), 0.0)
        south, north_edge = (right, left) if n[1] > 0 else (left, right)
        center = np.array(row["c"])
        return center, along, north, south, north_edge


def _level_box(acc, layer, material, center, along, north, half_l, half_w, bottom, top):
    p = center.copy()
    p[2] = (bottom + top) / 2
    acc.box(layer, material, p, along * half_l, north * half_w, UP * (top - bottom) / 2)


def _ground_min(zground, center, along, north, half_l, half_w):
    # Include the corners and all four edges, as well as depressions inside the footprint.
    longitudinal = np.linspace(-half_l, half_l, int(np.ceil(2 * half_l / FOUNDATION_STEP_M)) + 1)
    lateral = np.linspace(-half_w, half_w, int(np.ceil(2 * half_w / FOUNDATION_STEP_M)) + 1)
    return min(float(zground(*(center[:2] + u * along[:2] + v * north[:2])))
               for u in longitudinal for v in lateral)


def _north_wing_profile(buf, deck, mid, along, north):
    """Follow the actual ribbon rows (including the transition before the bridge tag)."""
    west = (deck.at(0)[0] - mid) @ along
    for part in buf.parts:
        if part.src != deck.chain.id + ":soffit" or part.layer != "bridge":
            continue
        # meshing.build_ribbon stores pairs of opposite edges, in chain order.
        pairs = part.V.reshape(-1, 2, 3)
        stations = (pairs.mean(axis=1) - mid) @ along
        if stations[0] > stations[-1]:
            stations, pairs = stations[::-1], pairs[::-1]
        if stations[0] <= west and stations[-1] >= -0.15:
            break
    else:
        raise ValueError("Missing west approach soffit for " + deck.chain.id)
    # End inside the abutment body, at the same recess as the standard wing.
    start = np.searchsorted(stations, west, side="right") - 1
    stop = np.searchsorted(stations, -0.15)
    rows = pairs[start:stop + 1]
    edge = rows[np.arange(len(rows)), np.argmax((rows - mid) @ north, axis=1)]
    x, y = stations[stop - 1:stop + 1]
    edge[-1] = edge[-2] + (edge[-1] - edge[-2]) * ((-0.15 - x) / (y - x))
    # WORKING_VALUE: recess the face and seat the top by the usual 4 cm.
    return edge - north * 0.04 + UP * 0.04


def _wing_mesh(acc, concrete, outer, north, bottom):
    inner = outer - north * 0.44
    foot = outer.copy()
    foot[:, 2] = bottom
    inside = foot - north * 0.44
    for layer in LAYERS:
        for i in range(len(outer) - 1):
            j = i + 1
            acc.quad(layer, concrete, foot[i], outer[i], outer[j], foot[j])
            acc.quad(layer, concrete, inside[i], inside[j], inner[j], inner[i])
            acc.quad(layer, concrete, inner[i], inner[j], outer[j], outer[i])
            acc.quad(layer, concrete, inside[i], foot[i], foot[j], inside[j])
        acc.quad(layer, concrete, inside[0], inner[0], outer[0], foot[0])
        acc.quad(layer, concrete, inside[-1], foot[-1], outer[-1], inner[-1])


def _supports(acc, buf, deck, joints, depth, zground, src, style):
    concrete = style.get("support_material", CONCRETE)
    rows = []
    for i, x in enumerate(joints):
        center, along, north, south, edge = deck.at(x)
        slab = min(south[2], edge[2]) - depth
        bearing = slab - GIRDER_DEPTH
        abutment = i in (0, len(joints) - 1)
        mid = (south + edge) / 2 if abutment else center
        half_w = np.linalg.norm(edge[:2] - south[:2]) / 2 if abutment else style.get("pier_half_width_m", 3.32)
        half_l = 0.82 if abutment else 0.72
        foundations = []

        def part(material, center, length, width, bottom, top, collision_top=None):
            for layer in LAYERS:
                _level_box(acc, layer, material, center, along, north, length, width, bottom, top)
            M.box(buf, "collision", "collision_building", center[:2], along[:2], length, width,
                  bottom, top if collision_top is None else collision_top, src + ":support")

        def seat(name, ground, max_bottom):
            bottom = min(ground - FOUNDATION_EMBEDMENT_M, max_bottom)
            foundations.append({"part": name, "ground_m": round(ground, 2), "bottom_m": round(bottom, 2)})
            return bottom

        if abutment:
            ground = _ground_min(zground, mid, along, north, half_l, half_w)
            bottom = seat("body", ground, bearing - FOUNDATION_EMBEDMENT_M)
            part(concrete, mid, half_l, half_w, bottom, slab + 0.04, collision_top=slab)
            outward = -along if i == 0 else along
            for side, name in ((-1, "south_wing"), (1, "north_wing")):
                wing = mid + outward * 1.65 + north * side * (half_w - 0.18)
                ground = _ground_min(zground, wing, along, north, 1.50, 0.22)
                if i == 0 and side == 1 and style.get("fit_west_north_wing"):
                    outer = _north_wing_profile(buf, deck, mid, along, north)
                    for a, b in zip(outer, outer[1:]):
                        center = (a + b) / 2 - north * 0.22
                        length = np.linalg.norm(b[:2] - a[:2])
                        ground = min(ground, _ground_min(zground, center, (b - a) / length, north, length / 2, 0.22))
                    bottom = seat(name, ground, bearing - FOUNDATION_EMBEDMENT_M)
                    _wing_mesh(acc, concrete, outer, north, bottom)
                    # Preserve the existing collision envelope below the carriageway.
                    M.box(buf, "collision", "collision_building", wing[:2], along[:2], 1.50, 0.22,
                          bottom, slab, src + ":support")
                    continue
                bottom = seat(name, ground, bearing - FOUNDATION_EMBEDMENT_M)
                part(concrete, wing, 1.50, 0.22, bottom, slab + 0.04, collision_top=slab)
        elif "wall_pier" in style:
            # WORKING_VALUE: wall stem, cantilevered head and a sheet-pile collar at water level.
            wall = style["wall_pier"]
            footing_top = min(wall["footing_top_m"], bearing - 0.70)
            # Include the High ribs in the seated envelope, which also sets the Low/collision base.
            ground = _ground_min(zground, mid, along, north, 1.18 + .085, 3.12)
            footing_bottom = seat("collar", ground, footing_top - 0.95)
            part("bridge_steel_oxide", mid, 1.18, 3.12, footing_bottom, footing_top)
            for side in (-1, 1):
                for offset in np.linspace(-2.95, 2.95, 17):
                    rib = mid + along * side * 1.18 + north * offset
                    _level_box(acc, "buildings", "bridge_steel_oxide", rib, along, north,
                               .085, .075, footing_bottom, footing_top - .035)
            part(concrete, mid, 1.06, 3.0, footing_top - 0.08, footing_top + 0.06)
            part(concrete, mid, half_l, wall["stem_half_width_m"], footing_top, bearing - 0.18)
            for layer in LAYERS:
                # A shallow taper under the head makes the wall pier legible from the bank.
                for sign in (-1, 1):
                    inner = mid + north * sign * (wall["stem_half_width_m"] - 0.08)
                    nose = mid + north * sign * half_w
                    p = [inner.copy(), inner.copy(), nose.copy()]
                    p[0][2], p[1][2], p[2][2] = bearing - 0.68, bearing, bearing
                    front, back = (np.array(p) + s * half_l * along for s in (-1, 1))
                    if sign < 0:
                        front, back = front[::-1], back[::-1]
                    acc.add(layer, concrete, front, [[0, 1, 2]])
                    acc.add(layer, concrete, back, [[2, 1, 0]])
                    acc.quad(layer, concrete, front[0], front[2], back[2], back[0])
            part(concrete, mid, half_l, half_w, bearing - 0.18, bearing + 0.02, collision_top=bearing)
        else:
            footing = style.get("pier_footing")
            if footing:
                ground = _ground_min(zground, mid, along, north, .81, 2.68)
                stem_base = min(max(ground, footing["water_level_m"]) + footing["rise_m"], bearing - .55)
                bottom = seat("footing", ground, stem_base - FOUNDATION_EMBEDMENT_M)
                part("bridge_concrete_damp", mid, .81, 2.68, bottom, stem_base)
            else:
                ground = _ground_min(zground, mid, along, north, .59, 2.42)
                stem_base = seat("stem", ground, bearing - FOUNDATION_EMBEDMENT_M)
            part(concrete, mid, .59, 2.42, stem_base, bearing - 0.46)
            part(concrete, mid, half_l, half_w, bearing - 0.46, bearing + 0.02, collision_top=bearing)
            for offset in GIRDER_OFFSETS:
                pad = mid + north * offset
                _level_box(acc, "buildings", GIRDER, pad, along, north, 0.38, 0.42, bearing, bearing + 0.11)
        rows.append({"kind": "abutment" if abutment else "pier", "station_m": round(float(x), 2),
                     "ground_m": min(p["ground_m"] for p in foundations),
                     "bottom_m": min(p["bottom_m"] for p in foundations), "foundations": foundations})
    return rows


def _superstructure(acc, deck, joints, depth, material):
    for layer in LAYERS:
        detailed = layer == "buildings"
        step = 5.0 if detailed else 12.0
        xs = np.unique(np.r_[joints, np.linspace(0, deck.length, int(np.ceil(deck.length / step)) + 1)])
        rows = [deck.at(x) for x in xs]
        normals = np.array([row[2] for row in rows])
        axis = np.array([np.r_[c[:2], min(s[2], n[2]) - depth] for c, _, _, s, n in rows])
        for offset in GIRDER_OFFSETS:
            points = axis + normals * offset
            if detailed:
                _strip(acc, layer, material, points - UP * 0.05, normals, 0.64, 0.05)
                _strip(acc, layer, material, points - UP * (GIRDER_DEPTH / 2), normals, 0.16, GIRDER_DEPTH / 2 - 0.08)
                _strip(acc, layer, material, points - UP * (GIRDER_DEPTH - 0.07), normals, 0.76, 0.07)
            else:
                _strip(acc, layer, material, points - UP * GIRDER_DEPTH / 2, normals, 0.64, GIRDER_DEPTH / 2)
        if detailed:
            _strip(acc, layer, "steel_galv", axis - normals * 3.8 - UP * 0.18, normals, 0.20, 0.10)
            for x in (joints[:-1] + joints[1:]) / 2:
                c, t, n, s, e = deck.at(x)
                z = min(s[2], e[2]) - depth - 0.59
                _level_box(acc, layer, material, c, t, n, 0.12, 2.89, z - 0.22, z + 0.22)


def _railings(acc, deck, material, post_spacing, handrail):
    # WORKING_VALUE: three horizontal rails above a flanged post and a simplified distant profile.
    for layer in LAYERS:
        detailed = layer == "buildings"
        step = 4.0 if detailed else 12.0
        rows = [deck.at(x) for x in np.linspace(0, deck.length, int(np.ceil(deck.length / step)) + 1)]
        for side, index in ((1, 3), (-1, 4)):
            normals = np.array([row[2] for row in rows])
            points = np.array([row[index] + row[2] * side * 0.13 for row in rows])
            rails = ((1.10, 0.072), (0.72, 0.044), (0.38, 0.044)) if detailed else ((1.10, 0.072), (0.52, 0.060))
            for height, width in rails:
                mat = handrail if height == 1.10 else material
                _strip(acc, layer, mat, points + UP * height, normals, width, width / 2)
            spacing = post_spacing if detailed else 6.0
            for x in np.linspace(0.06, deck.length - 0.06, int(np.ceil(deck.length / spacing)) + 1):
                row = deck.at(x)
                p = row[index] + row[2] * side * 0.13
                _member(acc, layer, material, p - UP * 0.02, p + UP * 1.11, row[2], 0.054, 0.074)


def _finger_joint(buf, c, center, width, src):
    def point(s, side, segment, fraction):
        half = c.hw_at(s)
        if segment is None:
            lateral = side * fraction * half
            z = c.crossfall_z(s, lateral)
        else:
            u0, z0, u1, z1, _ = M.side_profile(*M.side_params(c, "L" if side > 0 else "R", s))[segment]
            lateral = side * (half + u0 + fraction * (u1 - u0))
            z = c.crossfall_z(s, side * half) + z0 + fraction * (z1 - z0)
        return np.r_[c.line.offset_point(s, lateral), z + .018]

    surfaces = {(1, None): 12, (-1, None): 12}
    for side in (-1, 1):
        surfaces.update({(side, 0): 1, (side, 2): 1, (side, 3): 8})
    for (side, segment), count in surfaces.items():
        parts = {"bokiny_joint_steel": [], "bokiny_joint_gap": []}
        # Connect the alternately offset slots with short diagonals between teeth.
        shifts = .038 * (-1) ** np.arange(count)
        positions = [(0, shifts[0]), *((i + d, shift) for i, shift in enumerate(shifts) for d in (.12, .88)),
                     (count, shifts[-1])]
        for (u, a), (v, b) in zip(positions, positions[1:]):
            left = center + np.array([-width / 2, a - .018, a + .018, width / 2])
            right = center + np.array([-width / 2, b - .018, b + .018, width / 2])
            for i, mat in enumerate(("bokiny_joint_steel", "bokiny_joint_gap", "bokiny_joint_steel")):
                parts[mat].extend(point(s, side, segment, fraction)
                                  for s, fraction in ((left[i], u / count), (right[i], v / count),
                                                      (left[i + 1], u / count), (right[i + 1], v / count)))
        for mat, rows in parts.items():
            vertices = np.asarray(rows)
            triangles = np.concatenate([M.grid_tris(2, 2, flip=side < 0) + j
                                        for j in range(0, len(vertices), 4)])
            buf.add("markings", mat, vertices, vertices[:, :2], triangles, src=src + ":joint")


def _joints(buf, deck, support_ends, src, finger_width=None):
    c = deck.chain
    for end in support_ends:
        # Two abutment joints; span heads share the continuous deck. Follow the road crown.
        center = deck.start + deck.direction * np.clip(end, 0.66, deck.length - 0.66)
        if finger_width:
            _finger_joint(buf, c, center, finger_width, src)
            continue
        ss = np.array([center - 0.07, center + 0.07])
        normals = c.line.frame(ss)[1]
        widths = c.hw_at(ss) + 0.24
        lat = widths[:, None] * np.array([-1.0, 0.0, 1.0])
        xy = c.line.point(ss)[:, None, :] + normals[:, None, :] * lat[:, :, None]
        z = c.crossfall_z(np.repeat(ss, 3), lat.ravel()).reshape(2, 3) + 0.016
        vertices = np.dstack((xy, z)).reshape(-1, 3)
        buf.add("markings", "steel_painted", vertices, vertices[:, :2], M.grid_tris(2, 3), src=src + ":joint")


def _revetments(acc, polygons, origin, zground, material):
    for outline in polygons:
        polygon = Polygon(np.asarray(outline) - origin)
        for layer, cell in zip(LAYERS, (1.0, 2.5)):
            xy = paved.triangulate(polygon, cell=cell).reshape(-1, 2)
            # WORKING_VALUE: seat the plate just above the conformed ground mesh.
            z = np.array([zground(e, n) + 0.10 for e, n in xy])
            acc.add(layer, material, np.column_stack((xy, z)), np.arange(len(xy)).reshape(-1, 3))


def _replace_parapet(buf, chain, ends):
    start, end = sorted(ends)
    walled = chain.meta.get("walled")
    approach_start, approach_end = (False, False) if walled is None else (
        chain.interp(walled.astype(float), start - 3 * DENSE) > 0.5,
        chain.interp(walled.astype(float), end + 3 * DENSE) > 0.5,
    )
    removed = 0
    kept, posts = [], []
    coverage = {False: [], True: []}
    for part in buf.parts:
        if part.src != chain.id + ":parapet":
            kept.append(part)
            continue
        # A long ribbon may extend onto a retained approach. Posts and shorter
        # ribbons can be handled without projecting each triangle.
        if len(part.V) == 20 and len(part.T) == 10:  # generic parapet posts from meshing.box
            posts.append(part)
            continue
        a, b = sorted(chain.line.project(part.V[i, :2])[0] for i in (0, -1))
        if b < start or a > end:
            kept.append(part)
            coverage[chain.line.project(part.V[0, :2])[1] > 0].append((a, b))
            continue
        on_approach = (approach_start and a < start - 3 * DENSE) or (approach_end and b > end + 3 * DENSE)
        if len(part.V) > 24 and on_approach:
            centres = part.V[part.T, :2].mean(axis=1)
            before = len(part.T)
            s = np.array([chain.line.project(xy)[0] for xy in centres])
            part.T = part.T[(s < start) | (s > end)]
            removed += before - len(part.T)
            if len(part.T):
                kept.append(part)
                side = chain.line.project(part.V[0, :2])[1] > 0
                for s0, s1 in ((s[s < start], start), (s[s > end], end)):
                    if len(s0):
                        coverage[side].append((min(float(s0.min()), s1), max(float(s0.max()), s1)))
        else:
            removed += len(part.T)
    for part in posts:
        station, lat = chain.line.project(part.V[:, :2].mean(axis=0))[:2]
        if not start <= station <= end and any(a - .08 <= station <= b + .08 for a, b in coverage[lat > 0]):
            kept.append(part)
        else:
            removed += len(part.T)
    buf.parts[:] = kept
    return removed


def _rail_approaches(acc, config, origin, zground):
    """Short scenery at the two portals of the active span, up to the first masts."""
    from . import rail

    span = config["span"]
    crown = rail.SLEEPER_L / 2 + rail.BALLAST_SHOULDER
    for end, xy, z in zip(config["ends"], span["ends_en"], span["deck_z_m"], strict=True):
        xy = np.asarray(xy, dtype=float)
        direction = np.asarray(end["toward_en"]) - xy
        along = np.r_[direction / np.linalg.norm(direction), 0.]
        side = np.cross(UP, along)
        north = side * np.sign(side[1])
        start = np.r_[xy - origin, z]
        length = end["station_m"]
        mast = start + length * along + end["north_m"] * north
        # WORKING_VALUE sections and height from the silhouette in biebrza_04/06.
        mast[2] = zground(*mast[:2])
        for layer in LAYERS:
            acc.box(layer, "steel_galv", mast + UP * 4., along * .11, north * .11,
                    UP * 4.5, skip=(0,))
        arm = mast + UP * 6.2
        tip = arm - north * end["north_m"]
        _member(acc, "buildings", "steel_galv", arm, tip, along, .10, .10, skip=(4,))
        _member(acc, "buildings", "steel_galv", mast + UP * 7.6, tip, along, .07, .07)

        # The NMT drops into the river at the portal. Tie the crown to the deck
        # there and bury both toes independently on the sloping bank.
        # WORKING_VALUE: sample at <= 2 m and taper the last row into the NMT.
        previous = None
        for distance in np.linspace(0, length, int(np.ceil(length / 2)) + 1):
            center = start + along * distance
            center[2] = max(z, zground(*center[:2]) + rail.BED_LIFT)
            row = []
            for sign in (-1, 1):
                edge = center + side * sign * crown
                if distance == length:
                    edge[2] = zground(*edge[:2]) - rail.BED_LIFT
                toe = edge + side * sign * rail.BALLAST_SLOPE * rail.SKIRT_M
                toe[2] = min(edge[2] - rail.SKIRT_M, zground(*toe[:2]) - rail.BED_LIFT)
                row.extend((toe, edge) if sign < 0 else (edge, toe))
            if previous is not None:
                for k in range(3):
                    acc.quad("buildings", "shoulder_gravel", previous[k], row[k], row[k + 1], previous[k + 1])
            previous = row


def apply(w, targets, report, zground, log=lambda *args: None):
    for c in w.net.chains:
        if c.id not in targets:
            continue
        override, ends = targets[c.id]
        deck = Deck(c, ends)
        depth = float(M.bridge_style(c)["deck_depth_m"])
        style = override.get("set", {})
        spans = np.asarray(override["spans_m"], float)
        inset = float(style.get("abutment_inset_m", 0.0))
        joints = np.r_[0.0, np.cumsum(spans) / spans.sum()] * (deck.length - 2 * inset) + inset
        joints[-1] = deck.length - inset
        removed = _replace_parapet(w.buf, c, ends)
        src = f"beam:{override['id']}"
        acc = BM.Acc()
        _superstructure(acc, deck, joints, depth, style.get("girder_material", GIRDER))
        rail = style.get("railing_material", RAIL)
        _railings(acc, deck, rail, style.get("railing_post_spacing_m", 2.35), style.get("handrail_material", rail))
        supports = _supports(acc, w.buf, deck, joints, depth, zground, src, style)
        if style.get("revetments_en"):
            _revetments(acc, style["revetments_en"], w.origin, zground,
                        style.get("revetment_material", "truss_concrete"))
        _joints(w.buf, deck, (joints[0], joints[-1]), src, style.get("finger_joint_width_m"))
        if style.get("rail_approaches"):
            _rail_approaches(acc, style["rail_approaches"], w.origin, zground)
        acc.flush(w.buf, src)
        tris = {layer: sum(len(p.T) for p in w.buf.parts if p.src.startswith(src) and p.layer == layer)
                for layer in (*LAYERS, "markings", "collision")}
        w.net.overrides_applied.append({"id": override["id"], "targets": [f"w{x}" for x in override["target"]["osm_way"]]})
        w.bridges.append({"chain": c.id, "span_m": round(deck.length, 2), "piers": len(supports) - 2,
                          "confidence": "medium", "note": f"beam_bridge override {override['id']}"})
        row = {"id": override["id"], "status": "applied", "chain": c.id, "run_m": round(deck.length, 2),
               "span_m": np.diff(joints).round(2).tolist(), "supports": supports, "tris": tris,
               "generic_parapet_tris_removed": removed}
        report.append(row)
        log("beam bridge", override["id"], row)
