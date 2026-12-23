"""Road surface meshes: chain ribbons (carriageway + side strips), junction patches (polar
triangulation of the CCW patch polygon) with kerb corner strips, bridge decks/abutments/piers, and the
simplified collision mesh. Coordinates: local E, N, U (metres). Triangles CCW seen from outside.
"""

from __future__ import annotations

import math
import re
from dataclasses import dataclass, field

import numpy as np

from . import standards as S
from .geom import ear_clip, polygon_area
from .network import BRIDGE, FLUSH_FILL_MAX_M, ISLAND, MAT_FLUSH_ROAD, MEDIAN_RURAL, RURAL, URBAN, lane_w_of, side_extent, side_params, side_profile


@dataclass
class Part:
    layer: str          # "road", "bridge", "markings", "collision"
    mat: str
    V: np.ndarray       # (n, 3) E, N, U
    UV: np.ndarray      # (n, 2)
    T: np.ndarray       # (m, 3) int
    footprint: bool = False     # rasterised into the terrain conform (ground-level surfaces)
    src: str = ""
    UV1: np.ndarray | None = None   # (n, 2) second UV set (roads: lane coordinate, distance to edge)
    COL: np.ndarray | None = None   # (n, 4) per-vertex weathering masks (0..1)


@dataclass
class MeshBuf:
    parts: list = field(default_factory=list)

    def add(self, layer, mat, V, UV, T, footprint=False, src="", UV1=None, COL=None):
        V = np.asarray(V, float)
        T = np.asarray(T, np.int64).reshape(-1, 3)
        if len(T) == 0:
            return
        # drop degenerate triangles
        a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]
        area = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1)
        T = T[area > 1e-6]
        if len(T):
            self.parts.append(Part(layer, mat, V, np.asarray(UV, float), T, footprint, src,
                                   None if UV1 is None else np.asarray(UV1, float),
                                   None if COL is None else np.asarray(COL, float)))


def grid_tris(nr, nc, flip=False):
    """Triangles for an nr x nc vertex grid (row-major; rows = stations, cols = lateral)."""
    r, c = np.meshgrid(np.arange(nr - 1), np.arange(nc - 1), indexing="ij")
    a = (r * nc + c).ravel()
    b = ((r + 1) * nc + c).ravel()
    cc = ((r + 1) * nc + c + 1).ravel()
    d = (r * nc + c + 1).ravel()
    if not flip:
        t = np.concatenate([np.column_stack([a, b, cc]), np.column_stack([a, cc, d])])
    else:
        t = np.concatenate([np.column_stack([a, cc, b]), np.column_stack([a, d, cc])])
    return t


def stations(c, s0, s1, coarse=False):
    L = s1 - s0
    if L <= 0.05:
        if c.meta.get("seam_stub") and L > 1e-6:
            return np.array([s0, s1])
        return np.array([])
    base = 4.0 if coarse else 2.0
    ss = [s0]
    s = s0
    while s < s1 - 1e-6:
        k = abs(float(c.line.curvature(s)))
        step = base if k < 1 / 120 else (base / 2 if k < 1 / 40 else base / 4)
        s = min(s + step, s1)
        if s1 - s < step * 0.3:
            s = s1
        ss.append(s)
    # The existing 2 m / 4 m grid can miss both ends of a driveway ramp.
    # Insert its breakpoints into both meshes so the slope and kerb agree.
    knots = [x for d in c.side.values() for mid, half, run in d.get("driveway_ramps", ())
             for x in (mid - half - run, mid - half, mid + half, mid + half + run) if s0 < x < s1]
    if BRIDGE_STYLES and bridge_style(c).get("join_urban_walk"):
        elevated = c.line.s[c.bridge]
        if len(elevated):
            knots.extend(x for x in (elevated[0], elevated[-1]) if s0 < x < s1)
    return np.union1d(ss, knots) if knots else np.array(ss)


def lat_fracs(c, coarse=False):
    if coarse:
        return np.array([-1.0, 0.0, 1.0])
    return np.linspace(-1.0, 1.0, c.m_lat + 1)


SEAM_SHEAR_MAX_K = 2.5       # seam-knw-s24: |tan| of the seam cut against the square cut (68 deg); steeper = left square
SEAM_SHEAR_AUTHORED_MAX_K = 5.0  # WORKING_VALUE, see ADR 0319
SEAM_SHEAR_RAMP_SAFETY = 1.15  # ramp length >= this x (outer side extent x |k|), so no station row overtakes the next
SEAM_SHEAR_MIN_RAMP_M = 4.0


def seam_shear(net, c, st, T, N, hw):
    """seam-knw-s24: cross-section directions of a chain whose end lies on a tile seam (graph boundary node with a
    `seam_u`, network._seam_dir). A chain cut by the tile edge used to end with a cross-section square to its axis;
    where the road crosses the edge obliquely (Tykocka / DW671 west arm of the Knyszyn roundabout at 41 deg, DK65 at
    the same seam) each tile left a triangle of bare terrain on one side of the axis and pushed asphalt into the
    neighbour on the other - the neighbour's terrain covered it: grass triangles, a stepped asphalt edge and a cut
    footway on render rings-w-arm-top. Here the end row is laid along the seam line, N' = u / (u . N) (N' . N = 1:
    widths square to the axis are unchanged and both tiles put every lateral offset on the same point of the shared
    edge), blended in linearly over a ramp of >= SAFETY x outer extent x |k| (k = N' . T). On the side where the end row
    is pulled back into the tile the ramp must also keep each row behind the next one; a stub shorter than that
    (Knyszyn W arm: 6.6 m between the splitter node and the seam) gets only the shear that does not fold, its outer
    part reaches past the seam and the caller clips it on the tile edge (clip_parts_to_box). The height of a row stays
    that of its station (crossfall_z), the value the neighbour gives at the seam point.
    Returns (N_left, N_right, clip): directions for lat > 0 / lat < 0 (the input array itself when nothing applies)
    and whether a part of this chain may reach past the tile edge."""
    if len(st) < 2:
        return N, N, False
    s0, s1 = float(st[0]), float(st[-1])
    add = {1.0: None, -1.0: None}
    clip = False
    for end, node, i in (("a", c.node_a, 0), ("b", c.node_b, len(st) - 1)):
        nd = net.nodes.get(node) or {}
        u = nd.get("seam_u")
        if u is None or not nd.get("boundary") or abs((s0 if end == "a" else c.length - s1)) > 0.05:
            continue
        un = float(u @ N[i])
        if abs(un) < 1e-6:
            continue
        m = u / un                              # along the seam, m . N = 1
        k = float(m @ T[i])
        if abs(k) < 1e-3 or abs(k) > SEAM_SHEAR_AUTHORED_MAX_K:
            continue
        if abs(k) > SEAM_SHEAR_MAX_K and not any(net.sec_list[i].steep_seam_shear for i in c.sec_idx):
            continue
        other = c.node_b if end == "a" else c.node_a
        on = net.nodes.get(other) or {}
        span = s1 - s0
        if on.get("boundary") and on.get("seam_u") is not None:
            span *= 0.5                         # both ends on a seam: each ramp gets half the chain
        d = (st - s0) if end == "a" else (s1 - st)
        for sgn, sd in ((1.0, "L"), (-1.0, "R")):
            ext = float(hw[i]) + side_extent(*side_params(c, sd, float(st[i])))
            need = SEAM_SHEAR_RAMP_SAFETY * ext * abs(k)
            ramp = min(max(need, SEAM_SHEAR_MIN_RAMP_M), span)
            # rows pulled back towards the chain interior (end b: lat * k < 0, end a: lat * k > 0) fold when the ramp
            # is shorter than ext * |k|: limit the end shear there; the remainder overhangs the seam and is clipped
            back = (sgn * k < 0) if end == "b" else (sgn * k > 0)
            f_end = 1.0 if (not back or ramp >= need) else ramp / need
            if f_end < 1.0:
                clip = True
            f = f_end * np.clip(1.0 - d / max(ramp, 1e-6), 0.0, 1.0)
            if add[sgn] is None:
                add[sgn] = np.zeros_like(N)
            add[sgn] += (f * k)[:, None] * T
    nl = N if add[1.0] is None else N + add[1.0]
    nr = N if add[-1.0] is None else N + add[-1.0]
    return nl, nr, clip


def _clip_poly(poly, axis, val, keep_below):
    """Sutherland-Hodgman against x[axis] <= val (keep_below) / >= val; poly = list of (V(3), attrs(k)) vertices."""
    out = []
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        da = (a[0][axis] - val) * (1 if keep_below else -1)
        db = (b[0][axis] - val) * (1 if keep_below else -1)
        if da <= 0:
            out.append(a)
        if (da < 0 < db) or (db < 0 < da):
            t = da / (da - db)
            out.append((a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1])))
    return out


def clip_layer_to_box(buf: MeshBuf, layer: str, box, tol=1e-3) -> dict:
    """All parts of one layer (markings), see clip_parts_to_box."""
    return clip_parts_to_box(buf, box, lambda p: p.layer == layer, tol)


def seam_clip_pred(net, junctions=()):
    """Parts of the chains seam_shear could not shear fully onto the seam line (Chain.meta["seam_clip"]): ribbon,
    side strips, collision; src = chain id or chain id + ':' + suffix.
    fix-b4-s24: also the patches of the junctions those stubs end at (src = junction id [+ ':' suffix]). The stub
    is short because its junction lies a few metres from the seam, so the patch's arm-end row crosses the tile edge
    too; clipping only the ribbon left the patch overhanging into the neighbour and split the shared arm-end edge on
    the tile edge (T-junction: test_world_roads::test_junction_seams_are_watertight, 5 open seams on C). Both sides
    are now cut by the same box, so the cut vertex on the shared edge is the same point."""
    cids = {c.id for c in net.chains if c.meta.get("seam_clip")}
    if not cids:
        return None
    jids = [j.id for j in junctions if any(a.chain.id in cids for a in j.arms)]
    ids = tuple(sorted(cids)) + tuple(jids)
    return lambda p: p.layer in ("road", "bridge", "collision") and any(
        p.src == i or p.src.startswith(i + ":") for i in ids)


def clip_parts_to_box(buf: MeshBuf, box, pred, tol=1e-3) -> dict:
    """seam-knw-s24: cut the triangles of `layer` at the tile box (xmin, ymin, xmax, ymax, local metres). Paint that a
    chain lays square to its axis at a seam point overhung the tile edge once the asphalt ends ON the seam line
    (seam_shear): the decal floated past this tile's surface (road_consistency marking_off_carriageway) and doubled
    the neighbour's own paint. Triangles inside stay untouched; crossing ones are clipped (V, UV, UV1, COL
    interpolated) and fan-triangulated; outside ones are dropped."""
    x0, y0, x1, y1 = box
    rep = {"clipped": 0, "dropped": 0}
    for p in buf.parts:
        if not len(p.T) or not pred(p):
            continue
        V = p.V
        out_x = (V[:, 0] < x0 - tol) | (V[:, 0] > x1 + tol) | (V[:, 1] < y0 - tol) | (V[:, 1] > y1 + tol)
        bad = out_x[p.T].any(1)
        if not bad.any():
            continue
        attrs = [a for a in (p.UV, p.UV1, p.COL) if a is not None]
        widths = [a.shape[1] for a in attrs]
        A = np.concatenate(attrs, axis=1) if attrs else np.zeros((len(V), 0))
        newV, newA, newT = [], [], []
        base = len(V)
        for t in p.T[bad]:
            poly = [(V[k].astype(float), A[k].astype(float)) for k in t]
            for axis, val, below in ((0, x1, True), (0, x0, False), (1, y1, True), (1, y0, False)):
                if not poly:
                    break
                poly = _clip_poly(poly, axis, val, below)
            if len(poly) < 3:
                rep["dropped"] += 1
                continue
            rep["clipped"] += 1
            i0 = base + len(newV)
            for v, a in poly:
                newV.append(v); newA.append(a)
            for k in range(1, len(poly) - 1):
                newT.append((i0, i0 + k, i0 + k + 1))
        T = p.T[~bad]
        if newV:
            V = np.concatenate([V, np.array(newV)])
            A = np.concatenate([A, np.array(newA).reshape(len(newV), -1)])
            T = np.concatenate([T, np.array(newT, np.int64)]) if newT else T
        p.V, p.T = V, T
        k = wi = 0
        for name in ("UV", "UV1", "COL"):
            if getattr(p, name) is not None:
                setattr(p, name, A[:, k:k + widths[wi]])
                k += widths[wi]
                wi += 1
    return rep


# ---------------------------------------------------------------------------------------------
LANE_WEAR_BLEND_M = 10.0  # WORKING_VALUE: feather the UV phase where an authored single lane meets a wider section.


def _follow_single_lane_wear(c, sections, st, lat, coord):
    """Keep the wheel paths in the single lane of an authored width profile on a mixed chain."""
    local = [i for i in np.unique(c.sec_idx)
             if sections[i].lane_follow and sections[i].oneway and sections[i].lanes == 1
             and not sections[i].lane_edges]
    if not local:
        return coord
    result = coord.reshape(lat.shape).copy()
    boundaries = np.r_[0, np.flatnonzero(np.diff(c.sec_idx)) + 1, len(c.sec_idx)]
    for a, b in zip(boundaries[:-1], boundaries[1:]):
        index = c.sec_idx[a]
        if index not in local:
            continue
        start = 0.5 * (c.line.s[a - 1] + c.line.s[a]) if a else 0.0
        end = 0.5 * (c.line.s[b - 1] + c.line.s[b]) if b < len(c.sec_idx) else c.length
        rows = (st >= start) & (st <= end)
        if not rows.any():
            continue
        stations = st[rows]
        weight = np.ones_like(stations)
        if a:
            weight = np.minimum(weight, (stations - start) / LANE_WEAR_BLEND_M)
        if b < len(c.sec_idx):
            weight = np.minimum(weight, (end - stations) / LANE_WEAR_BLEND_M)
        weight = weight * weight * (3.0 - 2.0 * weight)
        hw = c.hw_at(stations)
        section = sections[index]
        # frac(UV1.x) repeats per lane. Use the same integer phase as the nearest old lane during the blend.
        center = result[rows, lat.shape[1] // 2]
        lane = np.floor(np.median(center))
        target = lane + section.lane_coord(lat[rows], hw[:, None])
        result[rows] += (target - result[rows]) * weight[:, None]
    return result.ravel()


def build_ribbon(buf: MeshBuf, net, c, coarse=False):
    if c.meta.get("absorbed"):
        return
    if c.bridge.any():
        # roadgraph marks synthetic cuts only. A real OSM endpoint can lie
        # exactly on the same bbox line. Keep this topology for the later
        # support pass, which receives the chain without its network.
        cuts = tuple(bool(net.nodes[node].get("boundary")) for node in (c.node_a, c.node_b))
        c.meta["bridge_cuts"] = cuts
        for i, cut in zip((0, -1), cuts):
            if not cut or not c.bridge[i]:
                continue
            # Smoothing can see an approach on only one tile. Use the
            # designed cap section at the cut; side_params still applies
            # shared-carriageway limits on both sides.
            for side in c.side.values():
                if side["kind"][i] == BRIDGE:
                    for key in ("h", "w", "depth"):
                        side[key][i] = side["raw"][key][i]
    s0, s1 = c.t_a, c.length - c.t_b
    st = stations(c, s0, s1, coarse)
    if len(st) < 2:
        return
    layer = "collision" if coarse else "road"
    P = c.line.point(st)
    Tn, N = c.line.frame(st)
    hw = c.hw_at(st)
    NL, NR, seam_clip = seam_shear(net, c, st, Tn, N, hw)
    if seam_clip:
        c.meta["seam_clip"] = True              # seam-knw-s24: build_world clips this chain's parts on the tile edge
    br = c.interp(c.bridge.astype(float), st) > 0.5
    q = lat_fracs(c, coarse)
    lat = hw[:, None] * q[None, :]
    NQ = np.where((q >= 0.0)[None, :, None], NL[:, None, :], NR[:, None, :])
    XY = P[:, None, :] + NQ * lat[..., None]
    Z = c.crossfall_z(np.repeat(st, len(q)), lat.ravel()).reshape(len(st), len(q))
    V = np.concatenate([XY, Z[..., None]], axis=2).reshape(-1, 3)
    UV = V[:, :2].copy()
    T = grid_tris(len(st), len(q))
    sec_mid = c.section(0.5 * (s0 + s1), net.sec_list)
    secmat = S.surface_material(c, sec_mid)
    UV1 = None
    if not coarse:
        lw = max(sec_mid.lane_w, 2.0)
        latv = lat.ravel()
        hwv = np.repeat(hw, len(q))
        if getattr(sec_mid, "lane_follow", False):
            lw = np.maximum(lane_w_of(sec_mid, hwv), 2.0)      # ADR 0233: wheel paths follow the local lane width
        if secmat == "road_concrete":
            # concrete pavement (ADR 0019): UV1 = (metres along the chain, lane-scaled metres across) so the 5 m
            # sawn joints of concrete_cast_5m_joints run across the road and longitudinal joints sit on the lane
            # lines (one 5 m texture slab = one lane width)
            UV1 = np.column_stack([np.repeat(st, len(q)), (latv + hwv - sec_mid.edge_strip) / lw * 5.0])
        else:
            # UV1 = (lane coordinate, distance to the nearer carriageway edge) for wheel-path / gutter weathering
            if getattr(sec_mid, "lane_edges", None):
                lanec = sec_mid.lane_coord(latv, hwv, int(c.dirn[c.idx(0.5 * (s0 + s1))]) or 1)
            elif sec_mid.oneway or sec_mid.roundabout:
                lanec = (latv + hwv - sec_mid.edge_strip) / lw
            else:
                lanec = np.abs(latv) / lw
            lanec = _follow_single_lane_wear(c, net.sec_list, st, lat, lanec)
            UV1 = np.column_stack([lanec, hwv - np.abs(latv)])
    # split carriageway into ground / bridge parts so bridges are not rasterised into the terrain
    tri_station = np.minimum(T.min(1) // len(q), len(st) - 2)      # station row of each quad
    on_bridge = br[tri_station] | br[np.minimum(tri_station + 1, len(st) - 1)]
    # ADR 0330 (banks2-s24): the surface follows the section of every station, not the chain's middle one. A chain
    # merged over several OSM ways (Tykocin: sett street - asphalt bridge - sett street, 565 m, middle on the setts)
    # laid granite setts over the whole DW671 bridge (OSM surface=asphalt; Commons "Tykocin Most drogowy 08").
    if coarse:
        tri_mat = np.full(len(T), "collision_asphalt", dtype=object)
    else:
        st_mat = np.array([S.surface_material(c, c.section(float(x), net.sec_list)) for x in st], dtype=object)
        tri_mat = st_mat[tri_station]
    for mat in sorted(set(tri_mat.tolist())):
        sel = tri_mat == mat
        uv1 = UV1
        if not coarse and mat == "road_concrete" and secmat != "road_concrete":
            uv1 = np.column_stack([np.repeat(st, len(q)), (lat.ravel() + np.repeat(hw, len(q)) - sec_mid.edge_strip)
                                   / max(sec_mid.lane_w, 2.0) * 5.0])
        elif not coarse and mat != "road_concrete" and secmat == "road_concrete":
            latv, hwv = lat.ravel(), np.repeat(hw, len(q))
            uv1 = np.column_stack([np.abs(latv) / max(sec_mid.lane_w, 2.0), hwv - np.abs(latv)])
        buf.add(layer, mat, V, UV, T[sel & ~on_bridge], footprint=not coarse, src=c.id, UV1=uv1)
        buf.add("collision" if coarse else "bridge", mat, V, UV, T[sel & on_bridge], footprint=False, src=c.id, UV1=uv1)
    # sides
    for side, sgn in (("L", 1.0), ("R", -1.0)):
        build_side_strip(buf, c, st, side, sgn, P, NL if sgn > 0 else NR, hw, br, coarse,
                         kerb_landings=getattr(net, "kerb_landings", ()))
    if not coarse:
        build_bridge_extras(buf, c, st, P, NL, NR, hw, br)
    # dead-end skirts (not at tile-boundary cuts)
    for end, s in (("a", s0), ("b", s1)):
        node = c.node_a if end == "a" else c.node_b
        if net.nodes[node]["deg"] == 1 and not net.nodes[node]["boundary"] and not coarse:
            i = 0 if end == "a" else len(st) - 1
            top = V.reshape(len(st), len(q), 3)[i]
            bot = top.copy()
            bot[:, 2] -= S.FLANGE_DEPTH
            VV = np.concatenate([top, bot])
            n = len(q)
            tt = [(k, n + k, n + k + 1) for k in range(n - 1)] + [(k, n + k + 1, k + 1) for k in range(n - 1)]
            tt = np.array(tt)
            if end == "b":
                tt = tt[:, [0, 2, 1]]
            buf.add("road", "curb_concrete", VV, VV[:, :2], tt, src=c.id + ":deadend")


def _profile_rows(kind, h, w, depth, mat, coarse, driveway):
    prof = side_profile(kind, h, w, depth, mat, driveway)
    if coarse:
        prof = prof[:-1]          # no flange in collision
    return prof


def _lower_crossing_landings(G, params, landings):
    """Apply the same crossing grade to ground kerbs on ribbons and junction corners."""
    for drop in landings:
        near = np.any(np.linalg.norm(G[:, None] - drop.landings, axis=2) < drop.landing_radius, axis=1)
        for i in np.flatnonzero(near):
            kind, h, width, depth, mat = params[i]
            if kind == URBAN and mat != MAT_FLUSH_ROAD:
                params[i] = (kind, min(h, drop.height_at(G[i])), width, depth, mat)


def build_side_strip(buf, c, st, side, sgn, P, N, hw, br, coarse, *, kerb_landings=()):
    params = [side_params(c, side, s) for s in st]
    driveway = np.zeros(len(st))
    for mid, half, run in c.side[side].get("driveway_ramps", ()):
        driveway = np.maximum(driveway, 1.0 - np.clip((np.abs(st - mid) - half) / run, 0.0, 1.0))
    _wl = c.meta.get("walled")      # ADR 0146: stations of the spans proper (coated cap), not of the walled ramps
    capm = np.asarray(br, bool) if br is not None else np.zeros(len(st), bool)
    if _wl is not None:
        capm = capm & ~(c.interp(_wl.astype(float), st) > 0.5)
    kinds = {p[0] for p in params}
    # inner side of curves: compress the profile so it does not fold
    kap = c.line.curvature(st) * sgn
    zg = c.crossfall_z(st, sgn * hw)
    G = P + N * (sgn * hw)[:, None]
    _lower_crossing_landings(G, params, kerb_landings)
    # flush edge shared with another carriageway (asphalt, no kerb): its own strip, like a profile family
    if not coarse and c.side[side].get("verge") is not None:
        vg = c.side[side]["verge"]
        wl = c.meta.get("walled")
        vw = np.array([float(c.interp(vg, s)) if (p[0] == URBAN and p[2] < 0.05 and p[4] == 0 and p[1] > 0.05) else 0.0
                       for s, p in zip(st, params)])
        if br is not None:
            vw[br] = 0.0
        if wl is not None:
            vw[c.interp(wl.astype(float), st) > 0.01] = 0.0
        _emit_verge(buf, G, N * sgn, zg, np.array([p[1] for p in params]), vw, kap, hw, side == "R",
                    f"{c.id}:{side}:vg")
        nofl = vw > 0.05
    else:
        nofl = None
    kl = [(p[0], p[4] == MAT_FLUSH_ROAD) for p in params]
    if len(set(kl)) > 1 and (len(kinds - {URBAN, ISLAND}) > 0 or any(k[1] for k in kl)):
        # rural/urban mix (e.g. a bridge on a rural road): one strip per run of the same profile family,
        # sharing the boundary station so the strips meet
        cuts = [0] + [i for i in range(1, len(kl)) if kl[i] != kl[i - 1]] + [len(kl)]
        style = bridge_style(c)
        join_bridge = style.get("join_urban_walk")
        for r, (a, b) in enumerate(zip(cuts, cuts[1:])):
            lo, hi = max(0, a - 1) if r else a, b
            sl = slice(lo, hi)
            kr, fl = kl[a]
            if r and join_bridge and {kl[a - 1], kl[a]} == {(URBAN, False), (BRIDGE, False)}:
                pair = slice(a - 1, a + 1)
                _join_bridge_walk(buf, G[pair], N[pair] * sgn, zg[pair], params[pair],
                                  driveway[pair], side == "R", coarse, f"{c.id}:{side}:walk_joint",
                                  on_grade=style.get("walk_joint_on_grade", False))
                lo, sl = a, slice(a, hi)
            if kr == BRIDGE and kl[lo] != kl[a]:
                # Never borrow a flush/shared-carriageway station into a raised
                # bridge run: that would restore a kerb over the neighbouring lane.
                lo, sl = a, slice(a, hi)
            prm = [(kr, p[1], p[2], p[3], MAT_FLUSH_ROAD if fl else (0 if p[4] == MAT_FLUSH_ROAD else p[4]))
                   for p in params[lo:hi]]
            if r and kr == RURAL and len(prm) > 1 and prm[0][4] != prm[1][4]:
                # ADR 0272 (REVIEW #138 P2-1): the borrowed station carries the `mat` of the previous family (kerb /
                # bridge = legacy 1.00 m paved shoulder); with a coded shoulder that was a 0.92 m asphalt wedge over
                # one station. The run starts with its own shoulder widths.
                prm[0] = (*prm[0][:4], prm[1][4])
            if r and c.meta.get("gore_flush") and len(prm) > 1:
                # the station borrowed from the previous run carries the height of ANOTHER profile family. Next to
                # a paved gore (ADR 0077) that is the dropped kerb (-0.06, which side_profile reads as "default
                # ditch 0.6 m": a 0.2 m swale jumped to 0.6 m over one station = 0.5-0.7 m steep grass faces at
                # E 786 N -831, E 321 N -603, E 48 N -460) or a ditch depth used as a kerb height (a concrete fin
                # where the hidden kerb starts). The borrowed station continues this run's own height instead.
                prm[0] = (kr, prm[1][1], *prm[0][2:])
            uclip = None
            if (r and not coarse and kr in (RURAL, MEDIAN_RURAL) and _wl is not None and params[lo][0] == URBAN
                    and c.interp(_wl.astype(float), st[lo]) > 0.5):
                # c-p2-s23 (REVIEW s23 c-p1 P2, g3b_ext34_s1482): the station borrowed from a walled ramp is a deck
                # station - the rural shoulder + ditch must not reach beyond its cap edge = the wall line. It stood
                # 1.3 m in front of the wall face at the height of the painted band (E -387.65 N -102.12, z 132.79:
                # the green zigzag across the red band).
                uclip = np.full(hi - lo, np.inf)
                uclip[0] = side_extent(*params[lo])
            _emit_strip(buf, G[sl], (N * sgn)[sl], zg[sl], prm, kap[sl], hw[sl], side == "R",
                        br[sl] if br is not None else None, coarse, f"{c.id}:{side}:{r}",
                        noflange=None if nofl is None else nofl[sl], capm=capm[sl], uclip=uclip, driveway=driveway[sl])
        return
    _emit_strip(buf, G, N * sgn, zg, params, kap, hw, side == "R",
                br, coarse, c.id + ":" + side, noflange=nofl, capm=capm, driveway=driveway)


def _join_bridge_walk(buf, gutter, out, z, params, driveway, flip, coarse, src, *, on_grade=False):
    """Join the actual gutter, kerb and walk rows of an urban approach and a raised deck."""
    profiles = [_profile_rows(*p, coarse, ramp) for p, ramp in zip(params, driveway)]
    urban = next(i for i, p in enumerate(params) if p[0] == URBAN)
    # A bridge has a strip of asphalt between the gutter and kerb. It tapers to the urban gutter.
    profiles[urban].insert(0, (0.0, 0.0, 0.0, 0.0, "road_asphalt"))
    # The retaining walls below the truss landing supply the outside skirt.
    for k, pair in enumerate(zip(profiles[0][:4], profiles[1][:4])):
        lateral = np.array([[p[0], p[2]] for p in pair])
        level = z[:, None] + np.array([[p[1], p[3]] for p in pair])
        xy = gutter[:, None, :] + out[:, None, :] * lateral[:, :, None]
        v = np.concatenate((xy, level[:, :, None]), axis=2).reshape(-1, 3)
        mat = pair[urban][4]
        if coarse:
            mat = ("collision_asphalt", "collision_curb", "collision_curb", "collision_paving")[k]
        layer = "collision" if coarse else ("road" if on_grade else "bridge")
        buf.add(layer, mat, v, v[:, :2], grid_tris(2, 2, flip=flip), footprint=layer == "road", src=src)


def _emit_verge(buf, G, OUT, zg, H, VW, kap_toward, hw, flip, src, footprint=False):
    """ADR 0110: grass strip behind a kerb without a sidewalk, from the back of the kerb top at the kerb crown
    (rising SIDEWALK_CROSSFALL outward), VW m wide per station, ending in a battered grass skirt
    (1 : VERGE_SKIRT_SLOPE, FLANGE_DEPTH deep) instead of the kerb's vertical concrete flange. Visual only (the
    collision ground behind a kerb stays the terrain). Exported inside the terrain primitives of its chunk
    (build_world.merge_verge_into_terrain): same grass, no extra draw call."""
    n = len(G)
    VW = np.asarray(VW, float).copy()
    if n < 2 or VW.max() < 0.05:
        return
    VW[VW < 0.05] = 0.0
    along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(G, axis=0).T))])
    # ends: the strip and its skirt run out over 2 m (a strip that stopped within one station next to a dense corner
    # arc left a near-vertical grass face, terrain_walls b1)
    zero = np.where(VW <= 0.0)[0]
    dist = np.full(n, 1e9) if not len(zero) else np.abs(along[:, None] - along[zero][None, :]).min(1)
    VW = np.minimum(VW, 0.5 * dist)
    depth = np.minimum(S.FLANGE_DEPTH, 0.06 * dist)
    tw = S.KERB_TOP_W
    scale = np.ones(n)
    inside = kap_toward > 1e-6
    if inside.any():
        R = 1.0 / np.maximum(kap_toward[inside], 1e-6)
        allow = np.maximum(0.3, 0.9 * R - (hw[inside] if np.ndim(hw) else hw))
        scale[inside] = np.minimum(1.0, allow / np.maximum(tw + VW[inside] + S.FLANGE_DEPTH * S.VERGE_SKIRT_SLOPE, 1e-6))
    # The radius bound varies along a bend. Applying it independently at each
    # station made the outer edge turn almost parallel to OUT at the transition:
    # a nominal 1:2 skirt then triangulated into steep, overlapping grass faces.
    # Ease the entire footprint inward over a 1:4 width transition (WORKING_VALUE).
    # Both passes only reduce extent, so the radius clearance stays respected.
    full_extent = tw + VW + S.FLANGE_DEPTH * S.VERGE_SKIRT_SLOPE
    extent = np.where(scale < 1.0, full_extent * scale, np.inf)
    for i in range(1, n):
        extent[i] = min(extent[i], extent[i - 1] + 0.25 * (along[i] - along[i - 1]))
    for i in range(n - 2, -1, -1):
        extent[i] = min(extent[i], extent[i + 1] + 0.25 * (along[i + 1] - along[i]))
    scale = np.minimum(scale, extent / np.maximum(full_extent, 1e-6))
    on = VW > 0.0
    u0 = tw * scale
    u1 = (tw + VW) * scale
    depth = np.where(on, depth, 0.0) * scale          # squeezed on the inside of a curve: shallower, same 1:2 slope
    u2 = u1 + depth * S.VERGE_SKIRT_SLOPE
    z0 = zg + H
    z1 = z0 + S.SIDEWALK_CROSSFALL * VW
    z2 = z1 - depth
    P0 = np.column_stack([G + OUT * u0[:, None], z0])
    P1 = np.column_stack([G + OUT * u1[:, None], z1])
    P2 = np.column_stack([G + OUT * u2[:, None], z2])
    # straights: one quad per run (Douglas-Peucker on the three edge lines, 1-2 cm; the kerb beside it keeps every
    # station, the hairline between them is under the tolerance, 2.5 cm)
    from .geom import dp_keep
    kp = dp_keep(P0, 0.025) | dp_keep(P1, 0.025) | dp_keep(P2, 0.03)
    P0, P1, P2, u0, u1, u2, along = P0[kp], P1[kp], P2[kp], u0[kp], u1[kp], u2[kp], along[kp]
    n = len(P0)
    T = grid_tris(n, 2, flip=flip)
    for A, B, ua, ub, fp in ((P0, P1, u0, u1, True), (P1, P2, u1, u2, False)):
        V = np.concatenate([A[:, None, :], B[:, None, :]], axis=1).reshape(-1, 3)
        UV1 = np.column_stack([np.repeat(along, 2), np.column_stack([ua, ub]).ravel()])
        # not footprint: the conformed terrain under the strip stays as it was (road edge - 0.03 m, below the crown), so
        # the footprint mask the streetscape stage reads (plantings in island holes, yards, trees) is unchanged.
        # ADR 0227 D41 (e): `footprint=True` (compact-roundabout corners only) puts the top of the strip into the
        # conform as a soft footprint, so the terrain rises to the grass where the road stands on a fill
        buf.add("road", "verge_grass", V, V[:, :2].copy(), T, footprint=bool(footprint and fp), src=src, UV1=UV1)


# ADR 0100 (REVIEW s10-0095 P1-8): a concrete strip wider than a kerb top (walk material code 0 = curb_concrete, e.g.
# the 2 m strip north of DK8 at E -830...-770) got the kerb-top UV (u along, v across, 1 m joints) and read as streaks
# across the strip; rows wider than this are mapped in plan metres like every other horizontal surface.
KERB_TOP_UV_MAX_W = 0.4

# c-p1-s23 (REVIEW-2026-11-14-s20-gate3-phone P1-1, g3b_rondo_putry_approach): the back edge of a sidewalk ended in
# the strip's vertical FLANGE_DEPTH concrete flange; the conform keeps the ground TERRAIN_UNDER_ROAD (0.35 m) under the
# footprint, so on the grass side ~0.3-0.45 m of grey face stood bare: the sidewalk read as a slab hanging over the
# lawn (CC BY-SA Mapillary 1214202199936829 / 1911352299378570, 2024: paving meets the grass behind it at one level).
# Where nothing hard lies beyond that edge the face is cut to a concrete edging BACK_EDGE_FACE_M high and the rest of
# the depth becomes a grass batter 1 : VERGE_SKIRT_SLOPE (merged into the terrain like the verge strips, src ":vg").
BACK_WALK_MATS = ("sidewalk_paving", "apron_sett", "apron_paving_light")
BACK_EDGE_FACE_M = 0.06      # exposed edging (obrzeże) above the grass, WORKING_VALUE
BACK_PROBE_M = 1.2           # plan distance beyond the edge probed for a hard footprint (another paving / road)
BACK_FOLD_COS = 0.5          # batter foot segment must run within 60 deg of its edge segment (no fold at tight corners)
BACK_MIN_FOOT_RATIO = 0.5    # ... and keep >= half its length (concave radius >= ~2 x run; squeezed fans read as walls)


def back_flange_batter(buf, hard_mask, hf):
    """Turn tagged back-of-sidewalk flanges (Part.back_out, set in _emit_strip) into edging + grass batter where the
    terrain node BACK_PROBE_M beyond the edge is not in `hard_mask` (rasterised road + paved footprint) at both
    stations of a triangle pair. Returns counts. Visual only: the collision strip is built separately (coarse)."""
    H, W = hard_mask.shape
    rep = {"parts": 0, "stations": 0, "stations_battered": 0, "batter_tris": 0}
    for p in list(buf.parts):
        out = getattr(p, "back_out", None)
        if out is None or p.layer != "road":
            continue
        n = len(p.V) // 2
        if n < 2 or len(out) != n:
            continue
        rep["parts"] += 1
        rep["stations"] += n
        A, B = p.V[0::2], p.V[1::2]
        top = np.where((A[:, 2] >= B[:, 2])[:, None], A, B)
        bot = np.where((A[:, 2] >= B[:, 2])[:, None], B, A)
        ou = out / np.maximum(np.hypot(out[:, 0], out[:, 1]), 1e-9)[:, None]
        q = top[:, :2] + ou * BACK_PROBE_M
        ii = np.clip(np.round(q[:, 0] - hf.x0).astype(int), 0, W - 1)
        jj = np.clip(np.round(hf.y1 - q[:, 1]).astype(int), 0, H - 1)
        free = ~hard_mask[jj, ii]
        depth = top[:, 2] - bot[:, 2]
        free &= depth > BACK_EDGE_FACE_M + 0.02
        if not free.any():
            continue
        ts = np.minimum(p.T.min(1) // 2, n - 2)
        # grass batter from the edging foot outward down to the old flange foot; every station of a converted pair
        # gets its full run (a 0-run station made a vertical grass face, test_junctions_r4 verge ratchet)
        run = np.maximum(depth - BACK_EDGE_FACE_M, 0.0) * S.VERGE_SKIRT_SLOPE
        # the foot goes out square to the edge itself, on OUT's side: OUT of a junction corner / miter is oblique to
        # the back edge, and along it the 1 : 2 batter came out steeper than 1 : 1.33 (j:n2229796326:corner3,
        # verge ratchet). A pair where the edge and OUT disagree by more than ~60 deg keeps its flange (`ok` below).
        tg = np.gradient(top[:, :2], axis=0)
        en = np.column_stack([-tg[:, 1], tg[:, 0]])
        en /= np.maximum(np.hypot(en[:, 0], en[:, 1]), 1e-9)[:, None]
        cosq = (en * ou).sum(1)
        en *= np.where(cosq < 0, -1.0, 1.0)[:, None]
        square = np.abs(cosq) >= BACK_FOLD_COS
        g0 = np.column_stack([top[:, :2], top[:, 2] - BACK_EDGE_FACE_M])
        g1 = np.column_stack([top[:, :2] + en * run[:, None], bot[:, 2]])
        # a pair whose batter foot folds back (inside of a tight junction corner: the outward vectors converge)
        # stays a concrete flange - folded grass stood 0.86 m steep over the ground (j:n2229796326:corner3)
        dt = top[1:, :2] - top[:-1, :2]
        dg = g1[1:, :2] - g1[:-1, :2]
        lt, lg = np.hypot(*dt.T), np.hypot(*dg.T)
        ok = (((dt * dg).sum(1) > BACK_FOLD_COS * lt * lg) & (lg >= BACK_MIN_FOOT_RATIO * lt)
              & square[:-1] & square[1:])
        conv = (free[ts] | free[ts + 1]) & ok[ts]
        if not conv.any():
            continue
        cut = np.zeros(n, bool)
        cut[ts[conv]] = True
        cut[ts[conv] + 1] = True
        rep["stations_battered"] += int(cut.sum())
        # concrete: only the edging remains on the converted pairs; the other pairs keep the full flange
        Vc = p.V.copy()
        lo = np.where(A[:, 2] >= B[:, 2], 1, 0) + 2 * np.arange(n)       # index of the lower vertex per station
        Vc[lo[cut], 2] = top[cut, 2] - BACK_EDGE_FACE_M
        V0, T_keep = p.V, p.T[~conv]
        p.V, p.T = Vc, p.T[conv]
        if len(T_keep):
            buf.add(p.layer, p.mat, V0, p.UV, T_keep, footprint=p.footprint, src=p.src, UV1=p.UV1, COL=p.COL)
        Vg = np.empty((2 * n, 3))
        Vg[0::2], Vg[1::2] = g0, g1
        # same winding as the flange (it faces outward): rows keep the flange's top/bottom order
        swap = A[:, 2] < B[:, 2]
        Vg[0::2][swap], Vg[1::2][swap] = g1[swap], g0[swap]
        Tg = p.T                     # = the converted pairs (set above)
        before = len(buf.parts)
        buf.add("road", "verge_grass", Vg, Vg[:, :2].copy(), Tg, footprint=False, src=p.src + ":vg")
        if len(buf.parts) > before:
            rep["batter_tris"] += len(buf.parts[-1].T)
    return rep


def _emit_strip(buf, G, OUT, zg, params, kap_toward, hw, flip, br, coarse, src, noflange=None, capm=None, uclip=None,
                driveway=None, end_scale=None):
    """G: gutter points (n,2), OUT: unit outward vectors (n,2) (may be miter-scaled), zg gutter z,
    params: per-point side params, kap_toward: curvature toward this side (>0 = side is inside).
    uclip: per-point maximum lateral reach of the profile (inf = free); the skirt of a span next to a clipped point
    is not meshed (the retaining wall stands there, build_bridge_extras).
    end_scale: lateral taper of a kerb return to the rural gutter."""
    n = len(G)
    if n < 2:
        return
    kinds = [p[0] for p in params]
    # unify family: all points must share topology
    if len(set(kinds)) > 1:
        # ADR 0110: `h` of a rural station is its DITCH depth (0.2-0.6 m), not a kerb height: a corner between a kerbed
        # and a rural arm rose to a 0.6 m concrete wall (j:n1847317049:corner0, kerb_rise.py)
        params = [(URBAN, p[1] if p[0] == URBAN else S.KERB_HEIGHT, (p[2] if p[0] == URBAN else 0.0), p[3],
                   p[4] if p[0] == URBAN else 0) for p in params]
    if driveway is None:
        driveway = np.zeros(n)
    profs = [_profile_rows(*p, coarse, ramp) for p, ramp in zip(params, driveway)]
    nseg = len(profs[0])
    # fold protection
    umax = np.array([pr[-1][2] for pr in profs])
    scale = np.ones(n)
    inside = kap_toward > 1e-6
    if inside.any():
        R = 1.0 / np.maximum(kap_toward[inside], 1e-6)
        allow = np.maximum(0.3, 0.9 * R - hw[inside] if np.ndim(hw) else 0.9 * R - hw)
        scale[inside] = np.minimum(1.0, allow / np.maximum(umax[inside], 1e-6))
    if uclip is not None:
        scale = np.minimum(scale, np.asarray(uclip, float) / np.maximum(umax, 1e-6))
    if end_scale is not None:
        scale *= end_scale
    # rural ditch profiles squeezed on the inside of a curve keep their 1:1.5 slopes: depths shrink with the
    # widths (a shallower ditch), otherwise a 0.6 m ditch compressed to 40 % reads as a 55-60 deg green wall
    # (REVIEW r4 W-H5, Andersa slip lane, ADR 0033). The bottom skirt keeps its full depth.
    vscale = np.where(np.array([p[0] in (RURAL, MEDIAN_RURAL) for p in params]), scale, 1.0)
    layer = "collision" if coarse else "road"
    _w = re.search(r"w(\d+)", str(src))
    cap_mat = BRIDGE_STYLES.get(_w.group(1), {}).get("cap_mat") if _w else None
    prev_mat = None
    for k in range(nseg):
        mats = [pr[k][4] for pr in profs]
        # majority material; a tie goes to the one met first along the strip. `max(set(mats), ...)` broke ties by
        # str-hash order = PYTHONHASHSEED: kerb vs sidewalk flipped between runs (ADR 0096)
        mat = max(dict.fromkeys(mats), key=mats.count)
        rows = []
        # grass verge skirt: battered 1:EMBANKMENT_SLOPE outward instead of a vertical flange, so a terrain node
        # left lower than the verge edge shows a grass slope, not a green wall (REVIEW r4 W-H5). Plan footprint
        # and the carriageway profile are unchanged (the skirt is not rasterised into the conform).
        batter = (not coarse and k == nseg - 1 and mat == "verge_grass"
                  and abs(profs[0][k][2] - profs[0][k][0]) < 1e-6)
        for i in range(n):
            u0, d0, u1, d1, _ = profs[i][k]
            if vscale[i] < 1.0:
                vert = abs(u1 - u0) < 1e-6 and k == nseg - 1
                d0, d1 = d0 * vscale[i], (d0 * vscale[i] + (d1 - d0)) if vert else d1 * vscale[i]
            p0 = G[i] + OUT[i] * (u0 * scale[i])
            p1 = G[i] + OUT[i] * (u1 * scale[i])
            if batter and (br is None or not br[i]) and not (uclip is not None and np.isfinite(uclip[i])):
                p1 = p1 + OUT[i] * (abs(d1 - d0) * S.EMBANKMENT_SLOPE)
            rows.append([[p0[0], p0[1], zg[i] + d0], [p1[0], p1[1], zg[i] + d1]])
        V = np.array(rows).reshape(-1, 3)
        # UV: u = along (cumulative), v = across profile
        along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(G, axis=0).T))])
        rw = max(abs(pr[k][2] - pr[k][0]) for pr in profs)   # row width over ALL stations (ADR 0100)
        if rw < 1e-6:     # vertical segment (a walk row 0 m wide at the first station only is NOT one: strip N 82)
            v = np.tile([0.0, 1.0], n) * abs(profs[0][k][3] - profs[0][k][1])
            if end_scale is not None:
                v[1::2] = np.abs(V[1::2, 2] - V[0::2, 2])
            UV = np.column_stack([np.repeat(along, 2), v])
            if mat in ("sidewalk_paving", "apron_sett", "apron_paving_light", "verge_grass", "shoulder_gravel"):
                mat = "curb_concrete" if mat != "verge_grass" else "verge_grass"
        elif mat == "curb_concrete" and rw <= KERB_TOP_UV_MAX_W:
            # kerb top: u along (1 m segment joints)
            v = np.tile([0.0, 1.0], n) * abs(profs[0][k][2] - profs[0][k][0])
            if end_scale is not None:
                v[1::2] *= end_scale
            UV = np.column_stack([np.repeat(along, 2), v])
        else:
            UV = V[:, :2].copy()
            if mat == "curb_concrete":
                # a walk strip wider than a kerb top coded as concrete (walk mat 0): the kerb texture set has 1 m
                # joints and striations along u - mapped in plan metres it still reads as streaks across the strip
                # (render b6, N 82). Paving, as the strip was before ADR 0095 and as the orthophoto shows it.
                mat = "sidewalk_paving"
        # UV1 = (metres along the edge, metres from the gutter) -> joints, dirt bands, weeds at the kerb line
        # Road asphalt uses _ROADWEAR (UV1.x = lane count, UV1.y = edge/plate), never longitudinal metres;
        # flush asphalt shoulders outside the carriageway take (-1, 5) so frac(UV1.x) never stripes every 1 m.
        if mat in ("road_asphalt", "road_asphalt_new"):
            UV1 = np.tile([-1.0, 5.0], (2 * n, 1))
        else:
            UV1 = np.column_stack([np.repeat(along, 2),
                                   np.array([[profs[i][k][0] * scale[i], profs[i][k][2] * scale[i]] for i in range(n)]).ravel()])
        T = grid_tris(n, 2, flip=flip)
        vertical = rw < 1e-6
        if uclip is not None and vertical and k == nseg - 1 and len(T):
            ts = np.minimum(T.min(1) // 2, n - 2)
            cl = np.isfinite(np.asarray(uclip, float))
            T = T[~(cl[ts] | cl[ts + 1])]
        is_flange = vertical and k == nseg - 1 and not coarse
        if is_flange and noflange is not None and len(T):
            # ADR 0110: behind a verge strip (meshing._emit_verge) the buried flange is never seen - not meshed
            # (about half of all kerb triangles of the region were flanges of kerbs without a sidewalk)
            ts = np.minimum(T.min(1) // 2, n - 2)
            both = noflange[ts] & noflange[ts + 1]
            # ADR 0123 (REVIEW s10-0117 P1-6, the lone wall of r2_fork_link_eye, third round): where a verge strip
            # starts or ends (one station with the strip, the next without: a change of profile family, a dropped
            # kerb) the 0.5 m concrete flange stood bare above the lower ground beside the road (DK8 0.5-0.7 m above
            # the link to Rondo Putry at E -353 N -134). There the flange becomes a grass batter
            # (1 : VERGE_SKIRT_SLOPE), like the skirt of the verge strip it joins.
            one = noflange[ts] ^ noflange[ts + 1]
            if one.any():
                Vg = V.copy()
                dep = np.abs(Vg[0::2, 2] - Vg[1::2, 2])
                Vg[1::2, :2] += np.asarray(OUT, float) * (dep * S.VERGE_SKIRT_SLOPE)[:, None]
                buf.add("road", "verge_grass", Vg, Vg[:, :2].copy(), T[one], footprint=False, src=src + ":vg")     # ":vg" = merged into the terrain mesh
            T = T[~(both | one)]
        # ADR 0146: coated deck cap (bridge_style `cap_mat`) on the SPANS only (`capm`: bridge and not a walled ramp;
        # Mapillary 494288258686575 on the deck: red-brown coat, 810896133189484 on the ramp: bare light concrete).
        # Kerb and fascia stay concrete. The coat keeps a lighter road film (CAP_COAT_GRIME).
        groups = [(mat, T)]
        if not coarse and not vertical and mat == "bridge_concrete" and cap_mat and capm is not None and len(T):
            ts = np.minimum(T.min(1) // 2, n - 2)
            on = capm[ts] & capm[np.minimum(ts + 1, n - 1)]
            groups = [(cap_mat, T[on]), (mat, T[~on])]
        for mat, T in groups:
            cmat = ("collision_" + ("curb" if mat == "curb_concrete" else "asphalt" if mat.startswith("road_") else
                                    "paving" if mat in ("sidewalk_paving", "apron_sett", "apron_paving_light", "bridge_concrete",
                                                        "path_asphalt") else
                                    "grass")) if coarse else mat
            # ADR 0123 (REVIEW s10-0117 P1-3): the top of a bridge cap (kapa: the concrete strip behind the kerb of a
            # deck or a walled ramp) carries road film in COLOR_0.r (Kamion/World PBR _VERTEX_GRIME, manifest
            # `vertex_grime` of the material): heaviest at the kerb, where spray and grit land - no extra draw call
            COL = None
            if not coarse and not vertical and mat in ("bridge_concrete", cap_mat):
                g0, g1 = S.CAP_GRIME if mat == "bridge_concrete" else S.CAP_COAT_GRIME
                COL = np.zeros((2 * n, 4))
                COL[0::2, 0], COL[1::2, 0] = g0, g1
            if not len(T):
                continue
            if br is not None and np.any(br):
                tri_st = np.minimum(T.min(1) // 2, n - 2)
                onb = br[tri_st] | br[np.minimum(tri_st + 1, n - 1)]
                buf.add(layer, cmat, V, UV, T[~onb], footprint=(not coarse and not vertical), src=src, UV1=UV1, COL=COL)
                buf.add("collision" if coarse else "bridge", cmat, V, UV, T[onb], footprint=False, src=src, UV1=UV1,
                        COL=COL)
            else:
                n_before = len(buf.parts)
                buf.add(layer, cmat, V, UV, T, footprint=(not coarse and not vertical and not is_flange), src=src,
                        UV1=UV1, COL=COL)
                # c-p1-s23 (REVIEW s20 gate3-phone P1-1): the flange at the BACK of a sidewalk (outer edge of a walk
                # row) is tagged with its outward vectors; back_flange_batter() turns it into an edging + grass batter
                # where nothing hard lies beyond it (the 0.35 m concrete face stood bare over the grass)
                if is_flange and prev_mat in BACK_WALK_MATS and len(buf.parts) > n_before:
                    buf.parts[-1].back_out = np.asarray(OUT, float).copy()
        prev_mat = mat


# Per-bridge look from authored overrides `kind: bridge_style` (keyed by OSM way id, set by roads.pipeline):
#   fascia        painted deck-edge band colour (red / green / None = bare concrete)
#   pier_mat      material of the round piers (bridge_concrete, pier_yellow)
#   noise_screen  transparent noise-screen panels on the deck edge ("transparent") and their height
#   join_urban_walk  connect urban and deck sidewalk profiles (paired with truss landing foundations)
# Default: bare concrete, round grey piers, no screen. Ground truth: CC0 photos in docs/REFERENCES.md.
BRIDGE_STYLES = {}
FASCIA_BAND_H = 0.55        # WORKING_VALUE: painted band height read off the CC0 photos (vs ~1.1 m railing)
#   screen_side   "both" (default) or "travel_right": the screen stands only on the right-hand edge in the direction
#                 of travel (the outer edge of a one-way carriageway of a dual road); the other edge keeps the railing
DEFAULT_BRIDGE_STYLE = {"fascia": None, "pier_mat": "bridge_concrete", "noise_screen": None, "screen_h": 3.0,
                        "pier_r": 0.6, "screen_side": "both"}


SCREEN_POST_M = 2.0       # post spacing of deck noise screens (m), WORKING_VALUE read off Mapillary 494288258686575
SCREEN_POST_W = 0.22      # post width along the road (m), WORKING_VALUE (HEB 200-220 class)
SCREEN_END_POST_MIN_M = 0.3   # an end post is added when the screen runs this far past the last regular post


def screen_sides(c, style):
    """Deck edges ("L" / "R" of the chain direction) that carry the noise screen (ADR 0125)."""
    if not style.get("noise_screen"):
        return ()
    if style.get("screen_side", "both") != "travel_right":
        return ("L", "R")
    d = np.asarray(c.dirn)
    fwd = int(np.sum(d > 0)) >= int(np.sum(d < 0))        # travel runs with the chain direction
    return ("R",) if fwd else ("L",)


def bridge_style(c):
    for eid, _ in c.edges:
        w = str(eid).split(":")[0].lstrip("w")
        if w in BRIDGE_STYLES:
            return {**DEFAULT_BRIDGE_STYLE, **BRIDGE_STYLES[w]}
    return DEFAULT_BRIDGE_STYLE


def bridge_cap_w(c):
    """Width of the deck cap behind the kerb (ADR 0117): `cap_w` of the bridge_style override, else BRIDGE_CAP_W."""
    return float(bridge_style(c).get("cap_w") or S.BRIDGE_CAP_W)


def _strip(buf, layer, mat, A, B, src, both=True, v_abs=False):
    """Vertical strip between polylines A (bottom) and B (top), both windings (thin decorative parts).
    v_abs: v = absolute height, so the horizontal joints stay level as the ground rises."""
    n = len(A)
    V = np.concatenate([A, B])
    T = [(k, k + 1, n + k + 1) for k in range(n - 1)] + [(k, n + k + 1, n + k) for k in range(n - 1)]
    T = np.array(T)
    s_ = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(A[:, :2], axis=0).T))])
    if v_abs:
        UV = np.column_stack([np.tile(s_, 2), V[:, 2]])
    else:
        UV = np.column_stack([np.tile(s_, 2), np.concatenate([np.zeros(n), B[:, 2] - A[:, 2]])])
    buf.add(layer, mat, V, UV, T, src=src)
    if both:
        buf.add(layer, mat, V, UV, T[:, [0, 2, 1]], src=src)


def cylinder(buf, layer, mat, center_xy, r, z0, z1, src, seg=14):
    a = np.linspace(0, 2 * math.pi, seg + 1)
    ring = np.column_stack([np.cos(a), np.sin(a)]) * r + center_xy
    V = np.concatenate([np.column_stack([ring, np.full(seg + 1, z0)]), np.column_stack([ring, np.full(seg + 1, z1)])])
    n = seg + 1
    T = [(i, i + 1, n + i + 1) for i in range(seg)] + [(i, n + i + 1, n + i) for i in range(seg)]
    UV = np.column_stack([np.tile(a * r, 2), np.repeat([0.0, z1 - z0], n)])
    buf.add(layer, mat, V, UV, np.array(T), src=src)


WALL_CONE_GAP_M = 0.03      # the cone lies this far in front of the wall face (the wall strip stands 0.02 m out)


def wall_end_cone(rim, z_toe, wall_prev, out):
    """Quarter cone of the grass batter around the end of a retaining wall. rim: wall top end = shoulder rim (x, y, z),
    z_toe: foot of the batter, wall_prev: previous wall top point (direction of the wall line), out: unit outward
    normal at the end. Returns (V, T) with both windings, or None for a degenerate end (no fall)."""
    rim = np.asarray(rim, float)
    out = np.asarray(out, float)
    fall = float(rim[2] - z_toe)
    d = np.asarray(wall_prev, float)[:2] - rim[:2]
    seg = float(np.hypot(*d))
    if fall < 0.05 or seg < 1e-3:
        return None
    d /= seg
    run = fall * S.EMBANKMENT_SLOPE
    back = min(run, 0.9 * seg)
    a = np.array([rim[0] + out[0] * WALL_CONE_GAP_M, rim[1] + out[1] * WALL_CONE_GAP_M, rim[2]])
    b_ = np.append(rim[:2] + out * run, z_toe)
    m = out * run + d * back
    m_ = np.append(rim[:2] + m / max(float(np.hypot(*m)), 1e-9) * min(run, float(np.hypot(*m))), z_toe)
    c_ = np.append(rim[:2] + d * back + out * WALL_CONE_GAP_M, z_toe)
    V = np.array([a, b_, m_, c_])
    T = np.array([[0, 1, 2], [0, 2, 3], [0, 2, 1], [0, 3, 2]])
    return V, T


def build_bridge_extras(buf, c, st, P, NL, NR, hw, br):
    if not br.any():
        return
    style = bridge_style(c)
    idx = np.where(br)[0]
    # contiguous runs
    runs = np.split(idx, np.where(np.diff(idx) > 1)[0] + 1)
    # Split where a cap disappears at a shared carriageway. All dressing of that
    # edge (including railing/posts) must disappear with it, on both decks.
    active = {}
    for side in ("L", "R"):
        prm = [side_params(c, side, s) for s in st]
        active[side] = np.array([p[4] != MAT_FLUSH_ROAD and (p[0] != BRIDGE or p[2] >= 0.30) for p in prm])
    runs = [piece for run in runs for piece in np.split(
        run, np.where((np.diff(active["L"][run].astype(int)) != 0)
                      | (np.diff(active["R"][run].astype(int)) != 0))[0] + 1)]
    for run in runs:
        if len(run) < 2:
            continue
        i0, i1 = max(0, run[0] - 1), min(len(st) - 1, run[-1] + 1)
        for edge_active in active.values():
            if edge_active[i0] != edge_active[run[0]]:
                i0 = run[0]
            if edge_active[i1] != edge_active[run[-1]]:
                i1 = run[-1]
        sel = np.arange(i0, i1 + 1)
        ss = st[sel]
        outer = {}
        for side, sgn in (("L", 1.0), ("R", -1.0)):
            pts, tops = [], []
            # Match the side strips, including asymmetric shear on short cuts.
            normals = NL if side == "L" else NR
            for s, p, nn, h in zip(ss, P[sel], normals[sel], hw[sel]):
                kind, kh, w, depth, mat = side_params(c, side, s)
                prof = side_profile(kind, kh, w, depth, mat)
                u_end = prof[-1][2]
                zg = float(c.crossfall_z(s, sgn * h))
                q = p + nn * sgn * (h + u_end)
                bottom = -S.BRIDGE_DECK_THICKNESS if mat == MAT_FLUSH_ROAD else prof[-1][3]
                pts.append([q[0], q[1], zg + bottom])              # fascia bottom
                tops.append([q[0], q[1], zg + prof[-1][1]])         # cap outer top
            outer[side] = (np.array(pts), np.array(tops))
        # deck soffit: from right bottom to left bottom, facing down
        Lb, Rb = outer["L"][0], outer["R"][0]
        V = np.concatenate([Rb[:, None, :], Lb[:, None, :]], axis=1).reshape(-1, 3)
        Ts = grid_tris(len(ss), 2, flip=True)
        if c.meta.get("walled") is not None:      # no soffit over walled ramps (hidden between the walls)
            open_ = c.interp(c.meta["walled"].astype(float), ss) < 0.5
            Ts = Ts[open_[np.minimum(Ts // 2, len(ss) - 1)].any(axis=1)]
        hero = bool(c.meta.get("hero"))    # authored viaduct asset (streetscape.hero_bridge, ADR 0067): the asset
        # brings its own girder, cornice, railing and supports; only the ramp walls below stay generated
        if not hero:
            buf.add("bridge", "bridge_soffit", V, V[:, :2], Ts, src=c.id + ":soffit")
        tt0, nn0 = c.line.frame(ss)
        for side, sgn in (("L", 1.0), ("R", -1.0)):
            if not active[side][run[0]]:
                continue
            bot, top = outer[side]
            off = np.column_stack([nn0 * sgn * 0.015, np.zeros(len(ss))])
            if style["fascia"] and not hero:          # painted band at the cap edge (top FASCIA_BAND_H of the edge), 1.5 cm proud;
                # below it the bare concrete edge beam, as on both CC0 photos of the Andersa viaducts
                fb = np.column_stack([bot[:, :2], np.maximum(bot[:, 2], top[:, 2] - FASCIA_BAND_H)])
                _strip(buf, "bridge", f"bridge_fascia_{style['fascia']}", fb + off, top + off + [0, 0, 0.02],
                       c.id + ":fascia", both=False)
                # winding: the strip faces outward (left side reversed)
                if sgn > 0:
                    buf.parts[-1].T = buf.parts[-1].T[:, [0, 2, 1]]
                # ADR 0146 (REVIEW s14-0139 P2-3): `ramp_fascia` - the band on top of the retaining walls of the
                # ramps has its own colour (Mapillary 810525063224609 / 209622370971977: green on the spans over the
                # roundabout, red on the block-faced ramp walls)
                wl_ = c.meta.get("walled")
                if style.get("ramp_fascia") and wl_ is not None:
                    prt = buf.parts[-1]
                    wk = c.interp(wl_.astype(float), 0.5 * (ss[:-1] + ss[1:])) > 0.5
                    # c-p1-s23 (REVIEW s20 gate3-phone P1-2): the wall below runs one station past each walled run
                    # (wr below); the band follows it, else the last wall segment wore a green cap (g3b_ext34_s1482)
                    wk = wk | np.r_[wk[1:], False] | np.r_[False, wk[:-1]]
                    wt = np.tile(wk, 2)
                    if wt.any() and len(prt.T) == len(wt):
                        buf.add("bridge", f"bridge_fascia_{style['ramp_fascia']}", prt.V, prt.UV, prt.T[wt],
                                src=c.id + ":fascia")
                        if (~wt).any():
                            prt.T = prt.T[~wt]
                        else:
                            buf.parts.remove(prt)
            if side in screen_sides(c, style) and not hero:    # transparent noise screen on posts at the deck edge
                e = top - np.column_stack([nn0 * sgn * 0.05, np.zeros(len(ss))])
                _strip(buf, "bridge", "noise_glass_lined", e + [0, 0, 0.25], e + [0, 0, style["screen_h"]],
                       c.id + ":screen")
                # glass dust mask (Kamion/World Car Glass: film where max(|u|, |v|) > 0.58): v = 1 at the foot of the
                # sheet -> -0.25 at the top, so road spray covers the lowest ~0.9 m; u = 0 (posts hide the panel ends)
                for prt in buf.parts[-2:]:
                    k = len(prt.V) // 2
                    prt.UV = np.column_stack([np.zeros(2 * k), np.concatenate([np.ones(k), np.full(k, -0.25)])])
                run_len = float(ss[-1] - ss[0])
                # ADR 0127: H-section posts every SCREEN_POST_M, SCREEN_POST_W wide along the road (Mapillary
                # 494288258686575: ~12 posts per 25 m, flange about a quarter of the bay). Were 0.14 m every 3 m.
                s_posts = [float(ss[0]) + SCREEN_POST_M * k for k in range(int(run_len // SCREEN_POST_M) + 1)]
                # c-p1-s23 (REVIEW s20 gate3-phone P1-2): the last panel ended in the air up to SCREEN_POST_M past
                # the last post (g3b_ext34_s1482); a screen ends on a post
                if float(ss[-1]) - s_posts[-1] > SCREEN_END_POST_MIN_M:
                    s_posts.append(float(ss[-1]))
                for s_p in s_posts:
                    pi = np.interp(s_p, ss, np.arange(len(ss)))
                    p3 = np.array([np.interp(pi, np.arange(len(ss)), e[:, d]) for d in range(3)])
                    t_p, n_p = c.line.frame(s_p)
                    pm = style.get("screen_post_mat") or "barrier_steel"
                    z0p, z1p = p3[2] - 0.05, p3[2] + style["screen_h"] + 0.1
                    # B-031: complete the H-section from ADR 0146 (frame 494288258686575).
                    # Keep the existing 0.188 m envelope relative to the glass.
                    # The 16 mm flanges and 12 mm web are WORKING_VALUE.
                    for offset, half_l, half_w in ((-0.030, SCREEN_POST_W / 2, 0.008),
                                                   (0.056, 0.006, 0.078),
                                                   (0.142, SCREEN_POST_W / 2, 0.008)):
                        box(buf, "bridge", pm, p3[:2] + n_p * sgn * offset, t_p, half_l, half_w, z0p, z1p,
                            c.id + ":screen")
        # retaining walls of a walled ramp (profile.mark_walled_ramps): block-faced wall from the deck edge down to
        # 0.5 m below the NMT beside it, facing outward; also a collision wall
        wl = c.meta.get("walled")
        if wl is not None:
            wsel = c.interp(wl.astype(float), ss) > 0.5
            widx = np.where(wsel)[0]
            for wr in (np.split(widx, np.where(np.diff(widx) > 1)[0] + 1) if len(widx) else []):
                wr = np.arange(max(0, wr[0] - 1), min(len(ss) - 1, wr[-1] + 1) + 1)
                if len(wr) < 2:
                    continue
                for side, sgn in (("L", 1.0), ("R", -1.0)):
                    if not active[side][run[0]]:
                        continue
                    top = outer[side][1][wr].copy()
                    zg = c.interp(c.meta["walled_zg"][side], ss[wr]) - 0.5
                    bot = top.copy()
                    bot[:, 2] = np.minimum(zg, top[:, 2] - 0.3)
                    off = np.column_stack([nn0[wr] * sgn * 0.02, np.zeros(len(wr))])
                    # ADR 0146 r2: the block facing ends under the painted band of the cap edge. It ran up to the cap
                    # top 5 mm in front of the band, so the red band of `ramp_fascia` was never seen (slab section
                    # at E -428 N -79: ramp_wall_blocks to 135.24, bridge_fascia_red 134.69-135.26 behind it).
                    vtop = top.copy()
                    if style["fascia"] and not hero:
                        vtop[:, 2] -= FASCIA_BAND_H - 0.02
                    vbot = bot.copy()
                    vbot[:, 2] = np.minimum(vbot[:, 2], vtop[:, 2] - 0.05)
                    wall_mat = style.get("wall_mat") or "ramp_wall_blocks"
                    for layer, mat in (("bridge", wall_mat), ("collision", "collision_fence")):
                        vis = layer == "bridge"
                        _strip(buf, layer, mat, (vbot if vis else bot) + off, (vtop if vis else top) + off,
                               c.id + ":ramp_wall", both=False,
                               v_abs=vis and mat in {"ramp_wall_blocks", "ramp_wall_putry"})
                        if sgn > 0:
                            buf.parts[-1].T = buf.parts[-1].T[:, [0, 2, 1]]
                    # c-p2-s23 (REVIEW s23 c-p1 P2, g3b_ext34_s1482): where the wall ends beside a rural shoulder the
                    # grass batter of that shoulder started with an open end and the wall stood as a bare slab in
                    # front of it. The batter now turns around the wall end as a quarter cone (two facets,
                    # 1 : EMBANKMENT_SLOPE) lying against the wall face, so the exposed face runs out diagonally
                    # into the ground like a wing wall.
                    for r_, b_ in ((0, 1), (len(wr) - 1, len(wr) - 2)):
                        if wsel[wr[r_]] or side_params(c, side, float(ss[wr[r_]]))[0] not in (RURAL, MEDIAN_RURAL):
                            continue
                        cone = wall_end_cone(top[r_], float(outer[side][0][wr[r_]][2]), top[b_], nn0[wr[r_]] * sgn)
                        if cone is not None:
                            buf.add("bridge", "verge_grass", cone[0], cone[0][:, :2].copy(), cone[1], footprint=False,
                                    src=c.id + ":wall_cone")
        # balustrade on both cap edges (WORKING_VALUE geometry, low confidence): open steel railing =
        # handrail band at 1.0-1.1 m + mid rail at 0.45-0.60 m + posts every 2 m, set 0.15 m in from the edge
        tt, nn = c.line.frame(ss)
        # ADR 0110: no balustrade where a noise screen stands on the same edge (the screen is the edge protection; with
        # the barrier-railing that made three rail systems side by side, REVIEW s10-0100 P1-6 p0_lamp_w1101181473_eye)
        scr = screen_sides(c, style)                 # ADR 0125: an edge without a screen keeps its railing
        for side, sgn in (() if hero else tuple(x for x in (("L", 1.0), ("R", -1.0)) if x[0] not in scr)):
            if not active[side][run[0]]:
                continue
            top = outer[side][1].copy()
            top[:, :2] -= nn * sgn * 0.15
            for z0, z1, th in ((S.BRIDGE_PARAPET_H - 0.10, S.BRIDGE_PARAPET_H, 0.06), (0.45, 0.60, 0.04)):
                o = top.copy()
                i = top.copy()
                i[:, :2] -= nn * sgn * th
                for a, b in (((i, z0), (i, z1)), ((i, z1), (o, z1)), ((o, z1), (o, z0)), ((o, z0), (i, z0))):
                    A, B = a[0].copy(), b[0].copy()
                    A[:, 2] += a[1]
                    B[:, 2] += b[1]
                    V = np.concatenate([A[:, None, :], B[:, None, :]], axis=1).reshape(-1, 3)
                    buf.add("bridge", "barrier_steel", V, V[:, :2], grid_tris(len(ss), 2, flip=(side == "L")),
                            src=c.id + ":parapet")
            run_len = float(ss[-1] - ss[0])
            for k in range(int(run_len // 2.0) + 1):
                s_p = float(ss[0]) + 2.0 * k
                pi = np.interp(s_p, ss, np.arange(len(ss)))
                p3 = np.array([np.interp(pi, np.arange(len(ss)), top[:, d]) for d in range(3)])
                t2 = c.line.frame(s_p)[0]
                box(buf, "bridge", "barrier_steel", p3[:2] - c.line.frame(s_p)[1] * sgn * 0.03, t2, 0.04, 0.03,
                    p3[2], p3[2] + S.BRIDGE_PARAPET_H, c.id + ":parapet")


MEDIAN_FILL_SLOPE_MAX_H = 2.5    # WORKING_VALUE (ADR 0159): a fill end lower than this ends in a grass slope, not a wall
MEDIAN_FILL_END_SLOPE = 4.0      # ... of 1 : 4
MEDIAN_FILL_MAX_GAP_M = 14.0     # WORKING_VALUE: widest gap between the inner cap edges that is filled


def build_median_fills(buf, net):
    """ADR 0146: grass median between the two carriageways of a dual road on a shared retained embankment
    (`median_fill` of a profile tie, `<region>/profile_ties.json`). Each carriageway is its own walled ramp
    (profile.mark_walled_ramps); without the fill the median was a slot down to the NMT between two retaining walls,
    and from one carriageway the other stood on a wall (Mapillary 810896133189484: both carriageways level, grass
    median with a guardrail; orthophoto 0.08 m: grass from the abutment at E -462 to the junction).
    The strip joins the inner cap edges of both chains over the tied stretch where both are walled, with an end
    wall at each end. Returns the report rows."""
    out = []
    for tie in getattr(net, "profile_ties", []) or []:
        if not tie.get("median_fill"):
            continue
        c = next((x for x in net.chains if any(str(e) == tie["chain_edge"] for e, _ in x.edges)), None)
        g = next((x for x in net.chains if any(str(e) == tie["follow_edge"] for e, _ in x.edges)), None)
        wc = None if c is None else c.meta.get("walled")
        wg = None if g is None else g.meta.get("walled")
        if wc is None or wg is None:
            out.append({"id": tie.get("id"), "filled_m": 0.0, "why": "chain not found or not walled"})
            continue
        sa = c.line.project(np.asarray(tie["from_en"], float))[0]
        sb = c.line.project(np.asarray(tie["to_en"], float))[0]
        sa, sb = min(sa, sb), max(sa, sb)

        def edge(ch, s, sgn):
            side = "L" if sgn > 0 else "R"
            kind, kh, w, depth, mat = side_params(ch, side, s)
            prof = side_profile(kind, kh, w, depth, mat)
            h = float(ch.hw_at(s))
            q = ch.line.point(s) + ch.line.frame(s)[1] * sgn * (h + prof[-1][2])
            return np.array([q[0], q[1], float(ch.crossfall_z(s, sgn * h)) + prof[-1][1]])

        A, B, low = [], [], []
        span = {}                                  # ADR 0159: filled stations per chain side (streetscape.furniture)
        for s_c in np.arange(sa, sb + 1e-6, 2.0):
            if c.interp(wc.astype(float), s_c) < 0.5:
                continue
            p = c.line.point(s_c)
            s_g, lat = g.line.project(p)
            if not (0.0 < s_g < g.length) or g.interp(wg.astype(float), s_g) < 0.5:
                continue
            sg_c = 1.0 if c.line.project(g.line.point(s_g))[1] > 0 else -1.0      # side of c that faces g
            sg_g = 1.0 if lat > 0 else -1.0                                        # side of g that faces c
            a, b = edge(c, s_c, sg_c), edge(g, s_g, sg_g)
            if not (0.3 < np.hypot(*(a[:2] - b[:2])) < MEDIAN_FILL_MAX_GAP_M):
                continue
            A.append(a); B.append(b)
            for ch, sd, sv in ((c, "L" if sg_c > 0 else "R", float(s_c)), (g, "L" if sg_g > 0 else "R", float(s_g))):
                lo_, hi_ = span.get((id(ch), sd), (sv, sv))
                span[(id(ch), sd)] = (min(lo_, sv), max(hi_, sv))
                ch.meta.setdefault("median_fill_s", {})[sd] = span[(id(ch), sd)]
            low.append(min(float(c.interp(c.meta["walled_zg"]["L" if sg_c > 0 else "R"], s_c)),
                           float(g.interp(g.meta["walled_zg"]["L" if sg_g > 0 else "R"], s_g))) - 0.5)
        if len(A) < 2:
            out.append({"id": tie.get("id"), "filled_m": 0.0, "why": "no station where both chains are walled"})
            continue
        A, B = np.array(A), np.array(B)
        n = len(A)
        V = np.concatenate([A[:, None, :], B[:, None, :]], axis=1).reshape(-1, 3)
        up = np.cross(A[1] - A[0], B[0] - A[0])[2] > 0            # (A0, A1, B0) faces up?
        T = grid_tris(n, 2, flip=False)
        t0 = V[T[0]]
        if np.cross(t0[1] - t0[0], t0[2] - t0[0])[2] < 0:
            T = T[:, [0, 2, 1]]
        src = f"{c.id}:median_fill"
        buf.add("bridge", "verge_grass", V, V[:, :2].copy(), T, src=src)
        buf.add("collision", "collision_grass", V, V[:, :2].copy(), T, src=src)
        for k, o in ((0, -1.0), (n - 1, 1.0)):                    # end walls (both windings: seen from either side)
            a, b = A[k], B[k]
            zb = min(low[k], a[2] - 0.3, b[2] - 0.3)
            hgt = max(a[2], b[2]) - zb
            if hgt <= MEDIAN_FILL_SLOPE_MAX_H and n > 2:
                # ADR 0159 (REVIEW s14-0146 P1-1 / s16 P2 "jasny klin czola wypelnienia", 810896): where the ramps
                # come down to the ground the fill ends in a grass slope 1 : MEDIAN_FILL_END_SLOPE, not in a wall
                # across the median (orthophoto: the grass runs on unbroken to the median nose)
                kk = 1 if k == 0 else n - 2
                dv = (A[k][:2] + B[k][:2]) / 2 - (A[kk][:2] + B[kk][:2]) / 2
                dv /= max(float(np.hypot(*dv)), 1e-9)
                run = hgt * MEDIAN_FILL_END_SLOPE
                a2 = np.array([a[0] + dv[0] * run, a[1] + dv[1] * run, zb])
                b2 = np.array([b[0] + dv[0] * run, b[1] + dv[1] * run, zb])
                Vs = np.array([a, b, b2, a2])
                Ts = np.array([[0, 1, 2], [0, 2, 3]])
                if np.cross(Vs[1] - Vs[0], Vs[2] - Vs[0])[2] < 0:
                    Ts = Ts[:, [0, 2, 1]]
                buf.add("bridge", "verge_grass", Vs, Vs[:, :2].copy(), Ts, src=src + ":end_slope")
                buf.add("collision", "collision_grass", Vs, Vs[:, :2].copy(), Ts, src=src + ":end_slope")
                continue
            W = np.array([[a[0], a[1], zb], [b[0], b[1], zb], [b[0], b[1], b[2]], [a[0], a[1], a[2]]])
            wd = float(np.hypot(*(a[:2] - b[:2])))
            UVw = np.array([[0, 0], [wd, 0], [wd, b[2] - zb], [0, a[2] - zb]])
            buf.add("bridge", "ramp_wall_blocks", W, UVw, np.array([[0, 1, 2], [0, 2, 3], [0, 2, 1], [0, 3, 2]]),
                    src=src + ":end")
        L = float(np.hypot(*np.diff(A[:, :2], axis=0).T).sum())
        out.append({"id": tie.get("id"), "filled_m": round(L, 1), "stations": n,
                    "width_m": [round(float(np.hypot(*(A - B)[:, :2].T).min()), 2),
                                round(float(np.hypot(*(A - B)[:, :2].T).max()), 2)],
                    "dz_edges_max_m": round(float(np.abs(A[:, 2] - B[:, 2]).max()), 2)})
    return out


def box_corners(center_xy, along, half_l, half_w):
    a = np.asarray(along, float)
    n = np.array([-a[1], a[0]])
    c = np.asarray(center_xy, float)
    return np.array([c - a * half_l - n * half_w, c + a * half_l - n * half_w,
                     c + a * half_l + n * half_w, c - a * half_l + n * half_w])


def box(buf, layer, mat, center_xy, along, half_l, half_w, z0, z1, src):
    """Vertical box: footprint rectangle (along = unit vector), from z0 up to z1."""
    corners = box_corners(center_xy, along, half_l, half_w)
    V, T = [], []
    for i in range(4):
        p, q = corners[i], corners[(i + 1) % 4]
        b = len(V)
        V += [[p[0], p[1], z0], [q[0], q[1], z0], [q[0], q[1], z1], [p[0], p[1], z1]]
        T += [(b, b + 1, b + 2), (b, b + 2, b + 3)]
    b = len(V)
    V += [[p[0], p[1], z1] for p in corners]
    T += [(b, b + 1, b + 2), (b, b + 2, b + 3)]
    V = np.array(V)
    buf.add(layer, mat, V, np.column_stack([V[:, 0] + V[:, 2], V[:, 1] + V[:, 2]]), np.array(T), src=src)


def build_bridge_supports(buf, c, hf, ground_footprint, report, *, skip_run=None, carriageway_floor=None):
    """Abutments at physical span ends and rule-based piers (low confidence)."""
    if not c.bridge.any() or c.meta.get("absorbed"):
        return
    s = c.line.s
    wl = c.meta.get("walled")
    idx = np.where(c.bridge & ~wl if wl is not None else c.bridge)[0]      # walled ramps stand on their walls
    if not len(idx):
        return
    runs = np.split(idx, np.where(np.diff(idx) > 1)[0] + 1)
    for run in runs:
        sa, sb = s[run[0]], s[run[-1]]
        if skip_run is not None and sa <= max(skip_run) and sb >= min(skip_run):
            continue
        cut_a, cut_b = c.meta.get("bridge_cuts", (False, False))
        cut_a = cut_a and run[0] == 0
        cut_b = cut_b and run[-1] == len(s) - 1
        if sb - sa < 4 and not (cut_a or cut_b):
            continue
        hwmax = float(c.hw[run].max())
        width = 2 * (hwmax + S.KERB_TOP_W + bridge_cap_w(c))
        style = bridge_style(c)
        blocked_abutments = []
        for s_end, cut in ((sa, cut_a), (sb, cut_b)):
            if cut:
                continue
            p = c.line.point(s_end)
            t, _ = c.line.frame(s_end)
            zt = float(c.zc(s_end)) - S.BRIDGE_DECK_THICKNESS
            zg = float(hf.sample(p[0], p[1]))
            bottom = min(zg, zt) - 1.0
            if carriageway_floor is not None:
                # OSM span ends need not be abutment locations. A full-width
                # proxy at a span end can close a cut under the viaduct.
                floor = carriageway_floor(box_corners(p, t, 0.6, width / 2))
                if floor + 2.0 < zt and bottom < floor + S.BRIDGE_CLEARANCE:   # 2 m: distinct level, WORKING_VALUE
                    blocked_abutments.append(round(float(s_end), 2))
                    continue
            box(buf, "bridge", "bridge_concrete", p, t, 0.6, width / 2, bottom, zt, c.id + ":abutment")
        span = sb - sa
        npier = int(math.floor(span / S.BRIDGE_PIER_SPACING))
        placed = 0
        for k in range(1, npier + 1):
            s0 = sa + span * k / (npier + 1)
            for shift in (0, 4, -4, 8, -8, 12, -12):
                sp_ = s0 + shift
                p = c.line.point(sp_)
                t, nn = c.line.frame(sp_)
                cols = [p + nn * f * hwmax * 0.6 for f in (-1, 1)]
                if ground_footprint is not None and any(ground_footprint(q) for q in cols):
                    continue
                zt = float(c.zc(sp_)) - S.BRIDGE_DECK_THICKNESS
                for q in cols:          # round columns in pairs (CC0 photos of both Andersa viaducts)
                    zg = float(hf.sample(q[0], q[1]))
                    if zt - zg > 0.5:
                        cylinder(buf, "bridge", style["pier_mat"], q, style["pier_r"], zg - 0.5, zt, c.id + ":pier")
                placed += 1
                break
        report.append({"chain": c.id, "span_m": round(span, 1), "piers": placed, "confidence": "low",
                       "note": "deck height interpolated between abutments; piers placed by rule (no data)"})
        if blocked_abutments:
            report[-1]["abutments_skipped_over_cut_m"] = blocked_abutments


# ---------------------------------------------------------------------------------------------
class PatchHeight:
    """Height inside a junction patch: inverse-distance blend of the arms' end-section planes."""

    def __init__(self, j):
        self.arms = []
        for i, a in enumerate(j.arms):
            t = j.trims[i]
            s = float(a.s(t))
            c = a.chain
            P = c.line.point(s)
            d = a.direction(t)
            n = np.array([-d[1], d[0]])
            hw = float(c.hw_at(s))
            g = float(c.grade(s)) * a.lat_sign()
            self.arms.append((a, s, P, d, n, hw, g, float(c.zc(s))))
        self.internal = list(getattr(j, "internal", []))

    def on_arm(self, i, p):
        """(surface z, clear distance outside the carriageway) when p lies in the trimmed part of arm i (between the
        junction and the arm's end section, within 0.5 m of its carriageway), else None."""
        a, s, P, d, n, hw, g, z0 = self.arms[i]
        if float((p - P) @ d) >= 0.0:
            return None
        sp_, lat_ = a.chain.line.project(p)
        if not 1e-3 < sp_ < a.chain.length - 1e-3:     # beyond the chain end the projection is clamped
            return None
        hw_ = float(a.chain.hw_at(sp_))
        out = abs(lat_) - hw_
        if out >= 0.5:
            return None
        d_node = sp_ if a.end == "a" else a.chain.length - sp_          # distance from the junction node
        # The influence extends beyond the road edge, its crossfall does not:
        # extrapolating it here but clamping in arm_plane made a height step
        # where on_arm's 0.5 m influence ended.
        return float(a.chain.crossfall_z(sp_, float(np.clip(lat_, -hw_, hw_)))), out, d_node

    def arm_plane(self, i, p):
        on = self.on_arm(i, p)
        if on is not None:
            return on[0]
        a, s, P, d, n, hw, g, z0 = self.arms[i]
        v = p - P
        along = float(v @ d)
        if along < 0.0:
            # beside the trimmed part of the arm (the gore of a 45 m merge patch): the arm's own surface at its
            # nearest edge, not the end-section plane carried 15-40 m along a changing grade (0.18 m ridge between
            # the Putry viaduct ramp and its on-ramp, MA-012)
            sp_, lat_ = a.chain.line.project(p)
            if 1e-3 < sp_ < a.chain.length - 1e-3:
                hw_ = float(a.chain.hw_at(sp_))
                return float(a.chain.crossfall_z(sp_, float(np.clip(lat_, -hw_, hw_))))
        lat = float(np.clip(v @ n, -hw, hw))
        cf = float(a.chain.crossfall_z(s, lat * a.lat_sign())) - z0
        return z0 + g * along + cf

    def blend(self, p):
        """IDW of the arms' heights. Inside an arm's own (trimmed) carriageway that arm's surface dominates (weight
        from the depth inside its carriageway): long trims at forks (65-68 m at the DK8 / Putry ramp fork) and
        merges otherwise mixed the rising ramp into the through road (0.13 m step on route_start, s = 1478 m)."""
        num = den = 0.0
        for i, (a, s, P, d, n, hw, g, z0) in enumerate(self.arms):
            A, B = P - n * hw, P + n * hw
            ab = B - A
            t = np.clip(float((p - A) @ ab) / max(float(ab @ ab), 1e-9), 0, 1)
            dist2 = float(np.sum((p - (A + t * ab)) ** 2))
            w = 1.0 / (dist2 + 1e-6) ** 1.5
            z = self.arm_plane(i, p)
            on = self.on_arm(i, p)
            if on is not None:
                # weight grows with the depth inside the carriageway and falls to 0 at 0.5 m outside it (continuous);
                # where two arms overlap (fork / merge) the one whose axis is nearer wins, so a ramp's crossfall at
                # its edge does not lift the through lane
                # and fades out over the last 4 m before the node, so where the route passes from one arm to the next
                # through the node their surfaces (crossfall, banking) blend instead of stepping
                z, out, d_node = on
                # Fade an EXTRA road-surface influence into the same IDW
                # background. Replacing the background by a weight tending
                # to zero caused a discontinuity at out=0.5 (C route s=275).
                w += 50.0 * (0.5 - out) ** 4 * float(np.clip(d_node / 4.0, 0.02, 1.0)) ** 2
            num += w * z
            den += w
        for c in self.internal:          # absorbed chains (e.g. the 29 m slip w606396458 inside the Bieżeństwa merge)
            sp_, lat_ = c.line.project(p)
            if not 1e-3 < sp_ < c.length - 1e-3:
                continue
            out = abs(lat_) - float(c.hw_at(sp_))
            if out >= 0.5:
                continue
            w = 50.0 * (0.5 - out) ** 4
            num += w * float(c.crossfall_z(sp_, lat_))
            den += w
        return num / den

    def boundary_z(self, j, p, tag):
        if tag[0] == "end":
            _, i, q = tag
            a, s, P, d, n, hw, g, z0 = self.arms[i]
            return float(a.chain.crossfall_z(s, q * hw * a.lat_sign()))
        if tag[0] == "gutter":
            _, i, dd, side = tag
            a = j.arms[i]
            s = float(a.s(dd))
            hw = float(a.chain.hw_at(s))
            return float(a.chain.crossfall_z(s, side * hw * a.lat_sign()))
        return self.blend(p)


ARC_SPIKE_M = 0.05      # seams-fix-s23: an outline corner point this far off the running median is a spike (WORKING_VALUE)
ARC_SPIKE_HALF = 3      # half window of that median [stations]


ARC_GRADE_MAX = 0.15    # = the kerb-line limit of build_corner_strips above which a corner gets no grass


def despike_arcs(zb, tags, pts=None, tol=ARC_SPIKE_M, half=ARC_SPIKE_HALF):
    """Heights of the corner (`arc`) points of a junction outline with isolated spikes replaced by the running median
    of the closed outline (window 2 * half + 1). seams-fix-s23: on the compact roundabout of Knyszyn the IDW blend of
    PatchHeight put 1-3 corner points 0.13-0.17 m below their neighbours (a nearby arm surface taking over at
    `on_arm` weight) - a notch in the kerb foot, and build_corner_strips then laid NO grass along the whole corner
    (kerb line > 0.15 m/m), which left the 0.5 m drop behind the DK65 south-west kerb. A median keeps ramps and
    steps wider than the window; mouth (`end`) and `gutter` points keep the arm's exact section."""
    zb = np.asarray(zb, float)
    n = len(zb)
    if n < 2 * half + 1:
        return zb
    k = np.arange(-half, half + 1)
    med = np.median(zb[(np.arange(n)[:, None] + k[None, :]) % n], axis=1)
    arc = np.array([t[0] == "arc" for t in tags])
    bad = arc & (np.abs(zb - med) > tol)
    if pts is not None:
        pts = np.asarray(pts, float)
        ds = np.hypot(*(pts[(np.arange(n) + 1) % n] - pts).T)
    else:
        ds = np.ones(n)                       # no geometry: stations evenly spaced (index = distance)
    # distance along the closed outline to station i, unrolled over one extra lap on both sides
    cum = np.concatenate([[0.0], np.cumsum(ds)])
    perim = cum[-1]

    def _s(i):
        lap, r = divmod(int(i), n)
        return cum[r] + lap * perim

    if bad.any() and not bad.all():
        # flagged points: linear BY DISTANCE ALONG THE OUTLINE between the nearest good points on both sides (the
        # median itself is one rank off on a sloping corner). Codex review s24: interpolating by station index gave a
        # point 0.1 m from a good one half of a 10 m difference on unevenly sampled outlines (1 m/m instead of 0.02).
        zb = zb.copy()
        good = np.nonzero(~bad)[0]
        for i in np.nonzero(bad)[0]:
            lo = good[good < i][-1] if (good < i).any() else good[-1] - n
            hi = good[good > i][0] if (good > i).any() else good[0] + n
            span = _s(hi) - _s(lo)
            t = (_s(i) - _s(lo)) / span if span > 1e-9 else 0.5
            zb[i] = zb[lo % n] + (zb[hi % n] - zb[lo % n]) * t
    if pts is None:
        return zb
    # a step left between two arc points (two surfaces of the blend meeting: 0.16 m in 0.54 m on the DK65 south-west
    # corner) becomes a straight ramp over 2 * half + 1 outline segments of arc points (a corner only, never a mouth)
    for i in range(n):
        i1 = (i + 1) % n
        if abs(zb[i1] - zb[i]) / max(ds[i], 0.25) <= ARC_GRADE_MAX:
            continue
        idx = [(i + d) % n for d in range(-half, half + 2)]
        if not all(arc[q] for q in idx):
            continue
        along = np.concatenate([[0.0], np.cumsum([ds[q] for q in idx[:-1]])])
        za, zz = zb[idx[0]], zb[idx[-1]]
        for q, a_ in zip(idx[1:-1], along[1:-1]):
            zb[q] = za + (zz - za) * a_ / along[-1]
    return zb


def _kernel(poly):
    """Kernel of a CCW polygon (intersection of the inner half-planes of all edges), convex or empty."""
    lo, hi = poly.min(0) - 1, poly.max(0) + 1
    K = [np.array([lo[0], lo[1]]), np.array([hi[0], lo[1]]), np.array([hi[0], hi[1]]), np.array([lo[0], hi[1]])]
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        e = b - a
        if np.hypot(*e) < 1e-9:
            continue

        def side(p):
            return e[0] * (p[1] - a[1]) - e[1] * (p[0] - a[0])
        out = []
        m = len(K)
        for k in range(m):
            p, q = K[k], K[(k + 1) % m]
            sp_, sq = side(p), side(q)
            if sp_ >= 0:
                out.append(p)
            if (sp_ >= 0) != (sq >= 0):
                t = sp_ / (sp_ - sq)
                out.append(p + t * (q - p))
        K = out
        if len(K) < 3:
            return None
    return np.array(K)


def _star_center(poly):
    cands = []
    K = _kernel(poly)
    if K is not None and abs(polygon_area(K)) > 1e-4:
        cands.append(K.mean(axis=0))
    cands.append(poly.mean(axis=0))
    for c in cands:
        nxt = np.roll(poly, -1, axis=0)
        cr = (poly[:, 0] - c[0]) * (nxt[:, 1] - c[1]) - (poly[:, 1] - c[1]) * (nxt[:, 0] - c[0])
        if (cr > 1e-9).all():
            return c
    return None


def build_patch(buf, net, j, coarse=False, stats=None):
    bnd = j.boundary
    if len(bnd) < 3:
        return
    if coarse:
        keep = []
        for k, (p, tag) in enumerate(bnd):
            if tag[0] == "end" and abs(tag[2]) not in (0.0, 1.0):
                continue
            if tag[0] in ("gutter", "arc") and k % 2 == 1:
                continue
            keep.append((p, tag))
        bnd = keep
    ph = PatchHeight(j)
    poly = np.array([p for p, _ in bnd])
    zb = np.array([ph.boundary_z(j, p, tag) for p, tag in bnd])
    if getattr(j, "compact", None) is not None:
        zb = despike_arcs(zb, [tag for _, tag in bnd], np.array([p for p, _ in bnd]))
    mat = "collision_asphalt" if coarse else _patch_mat(net, j)
    layer = "collision" if coarse else ("bridge" if _patch_on_bridge(j) else "road")
    c = _star_center(poly)
    if c is not None and (coarse or getattr(j, "compact", None) is not None) \
            and float(np.max(np.hypot(*(poly - c).T))) > 15.0:
        # long collision patches (fork trims of 65-68 m): the polar fan from one centre gave long slivers whose
        # linear facets cut 5-8 cm under the blended surface (route_start s = 1422 m); boundary-conforming
        # Delaunay with interior points instead.
        # ADR 0274: the same for the render patch of a compact roundabout - its kerb-mode outline is star-shaped
        # about the ring centre (straight mouths) and 50 m long: one polar ring of all ~650 outline vertices every
        # 2.5 m was 25 194 triangles, the Delaunay fill 1 840
        c = None
    if c is not None:
        rmax = float(np.max(np.hypot(*(poly - c).T)))
        K = max(1, int(math.ceil(rmax / (S.PATCH_COLLISION_SPACING_M if coarse else 2.5))))
        V = [np.array([c[0], c[1], ph.blend(c)])]
        rings = []
        for k in range(1, K + 1):
            f = k / K
            ring = []
            for p, z in zip(poly, zb):
                q = c + (p - c) * f
                ring.append([q[0], q[1], z if k == K else ph.blend(q)])
            rings.append(ring)
        n = len(poly)
        V = np.array([V[0]] + [v for r in rings for v in r])
        T = []
        for i in range(n):
            T.append((0, 1 + i, 1 + (i + 1) % n))
        for k in range(K - 1):
            b0, b1 = 1 + k * n, 1 + (k + 1) * n
            for i in range(n):
                i1 = (i + 1) % n
                T.append((b0 + i, b1 + i, b1 + i1))
                T.append((b0 + i, b1 + i1, b0 + i1))
        buf.add(layer, mat, V, V[:, :2].copy(), np.array(T), footprint=(layer == "road" and not coarse), src=j.id,
                UV1=None if coarse else _patch_uv1(net, j, V, poly))
        if stats is not None:
            stats["polar"] = stats.get("polar", 0) + 1
    else:
        res = _delaunay_fill(poly, S.PATCH_COLLISION_SPACING_M if coarse else 2.5)
        if res is None:
            res = _repair_fill(poly, zb, ph, S.PATCH_COLLISION_SPACING_M if coarse else 2.5)
            if res is not None:
                V, T = res
                T = _drop_collinear_tris(V[:, :2], T)
                buf.add(layer, mat, V, V[:, :2].copy(), T, footprint=(layer == "road" and not coarse), src=j.id,
                UV1=None if coarse else _patch_uv1(net, j, V, poly))
                if stats is not None:
                    stats["repaired"] = stats.get("repaired", 0) + 1
                    stats.setdefault("repaired_ids", []).append(j.id)
                import shapely
                from shapely.geometry import Polygon
                outline = shapely.make_valid(Polygon(poly)).boundary
                build_corner_strips(buf, net, j, bnd, zb, coarse, outline=outline)
                return
        if res is not None:
            P2, T = res
            V = np.column_stack([P2, np.concatenate([zb, [ph.blend(q) for q in P2[len(poly):]]])])
            kind = "delaunay"
        else:
            # narrow patches (forks: no interior point survives the inset, boundary edges not recovered): constrained
            # Delaunay of the outline before ear clipping. Ear clipping fanned j:n1847044961 (Rondo Putry) into a
            # 23 m triangle through three near-collinear outline vertices at different heights: a 0.13 m fin standing
            # 0.2-0.45 m over the terrain (ADR 0033 v3.5.2 open point, fixed in ADR 0049)
            T = _cdt_fill(poly)
            kind = "cdt"
            if T is None:
                T = np.array(ear_clip(poly))
                kind = "earclip"
            V = np.column_stack([poly, zb])
        T = _drop_collinear_tris(V[:, :2], T)
        buf.add(layer, mat, V, V[:, :2].copy(), T, footprint=(layer == "road" and not coarse), src=j.id,
                UV1=None if coarse else _patch_uv1(net, j, V, poly))
        if stats is not None:
            stats[kind] = stats.get(kind, 0) + 1
            if kind == "earclip":
                stats.setdefault("earclip_ids", []).append(j.id)
    # kerb corner strips
    build_corner_strips(buf, net, j, bnd, zb, coarse)


COLLINEAR_2D_MIN_M = 1e-3    # WORKING_VALUE: 2 * area2D / longest_edge below 1 mm is a degenerate line triangle


def _drop_collinear_tris(P2, T, min_h=COLLINEAR_2D_MIN_M):
    """Drop patch triangles collapsed to a line in plan (2 * area2D / longest_edge < min_h).

    Near-collinear outline vertices at different heights (e.g. a make_valid intersection point on a
    self-intersecting junction patch like j:n5882095986 in dw669-wiadukt) otherwise form vertical
    zero-plan fins (h2d 0.06-0.45 mm, dz 0.218 m, reported as 6.899 m above the lower cutting).
    """
    T = np.asarray(T)
    if len(T) == 0:
        return T
    a, b, c = P2[T[:, 0]], P2[T[:, 1]], P2[T[:, 2]]
    cr2 = np.abs((b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0]))
    lmax = np.max(np.stack([np.hypot(*(b - a).T), np.hypot(*(c - b).T), np.hypot(*(a - c).T)]), axis=0)
    return T[cr2 >= min_h * np.maximum(lmax, 1e-9)]


def _delaunay_fill(poly, spacing):
    """Boundary-conforming fill of a non-star polygon: Delaunay of boundary + interior grid points,
    triangles kept if their centroid is inside. Returns None if any boundary edge is not recovered."""
    from scipy.spatial import Delaunay
    import shapely
    from shapely.geometry import Polygon
    pg = Polygon(poly)
    if not pg.is_valid or pg.area < 0.5:
        return None
    lo, hi = poly.min(0), poly.max(0)
    gx = np.arange(lo[0] + spacing / 2, hi[0], spacing)
    gy = np.arange(lo[1] + spacing / 2, hi[1], spacing)
    G = np.array([(x, y) for y in gy for x in gx]) if len(gx) and len(gy) else np.zeros((0, 2))
    if len(G):
        inner = pg.buffer(-0.6 * spacing)
        m = shapely.contains_xy(inner, G[:, 0], G[:, 1]) if not inner.is_empty else np.zeros(len(G), bool)
        G = G[m]
    P2 = np.vstack([poly, G]) if len(G) else poly.copy()
    try:
        tri = Delaunay(P2)
    except Exception:
        return None
    T = tri.simplices
    cen = P2[T].mean(1)
    keep = shapely.contains_xy(pg.buffer(1e-6), cen[:, 0], cen[:, 1])
    T = T[keep]
    # orientation CCW
    a, b, c = P2[T[:, 0]], P2[T[:, 1]], P2[T[:, 2]]
    cr = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
    T[cr < 0] = T[cr < 0][:, [0, 2, 1]]
    edges = set()
    for t in T:
        for u, v in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            edges.add((min(u, v), max(u, v)))
    n = len(poly)
    for i in range(n):
        u, v = i, (i + 1) % n
        if (min(u, v), max(u, v)) not in edges:
            return None
    return P2, T


def _cdt_fill(poly):
    """Constrained Delaunay of a simple outline (no Steiner points: the vertex set and heights stay the seam with the
    ribbons). Returns CCW triangles indexing `poly`, or None when the outline is invalid / a vertex is not reused."""
    import shapely
    from shapely.geometry import Polygon
    pg = Polygon(poly)
    if not pg.is_valid or pg.area < 0.05:
        return None
    try:
        g = shapely.constrained_delaunay_triangles(pg)
    except Exception:
        return None
    key = {(round(float(x), 5), round(float(y), 5)): i for i, (x, y) in enumerate(poly)}
    T = []
    for tri in getattr(g, "geoms", []):
        ids = [key.get((round(float(x), 5), round(float(y), 5))) for x, y in np.asarray(tri.exterior.coords)[:3]]
        if None in ids:
            return None
        T.append(ids)
    if not T:
        return None
    T = np.array(T)
    a, b, c = poly[T[:, 0]], poly[T[:, 1]], poly[T[:, 2]]
    cr = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
    T[cr < 0] = T[cr < 0][:, [0, 2, 1]]
    if abs(0.5 * np.abs(cr).sum() - pg.area) > 1e-3 * pg.area + 1e-3:
        return None
    return T


def _repair_fill(poly, zb, ph, spacing):
    """Self-intersecting patch outline (overlapping forks / dense clusters): fill the valid union of
    its lobes. Seam vertices that end up on the outline keep their exact heights; the rest overlaps the
    ribbons (no crack, possible overlap) and is listed in the QA report as `repaired`."""
    import shapely
    from shapely.geometry import Polygon
    fixed = shapely.make_valid(Polygon(poly))
    geoms = [g for g in getattr(fixed, "geoms", [fixed]) if g.geom_type == "Polygon" and g.area > 0.3]
    if not geoms:
        return None
    exact = {(round(p[0], 3), round(p[1], 3)): z for p, z in zip(poly, zb)}
    Vs, Ts, base = [], [], 0
    for g in sorted(geoms, key=lambda g: -g.area):
        ring = np.array(g.exterior.coords)[:-1]
        if polygon_area(ring) < 0:
            ring = ring[::-1]
        res = _delaunay_fill(ring, spacing)
        if res is None:
            T = _cdt_fill(ring)          # constrained Delaunay before ear clipping (no 23 m fins, ADR 0049)
            P2, T = ring, (T if T is not None else np.array(ear_clip(ring)))
        else:
            P2, T = res
        if len(T) == 0:
            continue
        z = np.array([exact.get((round(q[0], 3), round(q[1], 3)), None) for q in P2], dtype=object)
        z = np.array([float(v) if v is not None else ph.blend(q) for v, q in zip(z, P2)])
        Vs.append(np.column_stack([P2, z]))
        Ts.append(np.asarray(T) + base)
        base += len(P2)
    if not Vs:
        return None
    return np.vstack(Vs), np.vstack(Ts)


# ADR 0194 (REVIEW s19-0179 P2, route_s1066): inside a junction box traffic turns and weaves, so the lane-locked wheel
# paths of the arms smear out; drawn at full strength they read as dense parallel streaks across an unmarked plate.
# UV1.y (distance to the carriageway edge) of plate vertices with lane data carries this offset; the shader subtracts it
# (KamionRoadStains.hlsl, KamionPlateWear). Plate edges are <= ~12 m, so > 15 m is unambiguous.
# The smear grows from the plate outline (where the arms' lanes enter: no seam against the arm, ADR 0110) to full over
# PLATE_SPREAD_M inwards; linear in UV1.y so it interpolates smoothly across triangles:
#   UV1.y = PLATE_EDGE_FLAG + PLATE_SPREAD_SCALE * spread + min(edge, 1 m)
# (the shader's gutter / damp strip only reads edge < 0.65 m, and at the outline spread = 0, so the kerb edge survives).
PLATE_EDGE_FLAG = 20.0
PLATE_END_FADE_M = 3.0      # ADR 0298: wheel paths fade out past the end of an arm chain window
PLATE_SPREAD_SCALE = 100.0
PLATE_SPREAD_M = 8.0          # WORKING_VALUE: ~two lane widths into the box


def _patch_uv1(net, j, V, poly=None):
    """UV1 = (lane coordinate, distance to the carriageway edge) of a junction plate, in the frame of its through
    road: the widest arm and the arm opposite to it (ADR 0110, REVIEW s10-0100 P1-2). Plates had no UV1 (the exporter
    default -1 / 5 m = no wheel paths, no gutter dirt), so every plate in a weathered carriageway read as a cleaner,
    lighter rectangle across the lanes (p0_fork_putry_eye, eye_putry_n). Vertices outside the through road keep the
    default."""
    P = np.asarray(V, float)[:, :2]
    lane = np.full(len(P), -1.0)
    edge = np.full(len(P), 5.0)
    score = np.full(len(P), np.inf)
    flare_d = np.zeros(len(P))
    fork = False
    if not j.arms:
        return np.column_stack([lane, np.full(len(P), PLATE_EDGE_FLAG + 1.0)])
    hws = [float(a.chain.hw_at(float(a.s(j.trims[i])))) for i, a in enumerate(j.arms)]
    i0 = int(np.argmax(hws))
    d0 = j.arms[i0].direction(float(j.trims[i0]))
    ref = [i0]
    best = None
    for i, a in enumerate(j.arms):
        if i == i0:
            continue
        dot = float(np.dot(a.direction(float(j.trims[i])), d0))
        if dot < -0.8 and (best is None or dot < best[0]):
            best = (dot, i)
    if best is not None:
        ref.append(best[1])
    if getattr(j, "compact", None) is not None:
        # ADR 0298: a compact roundabout plate (ADR 0218 5c) covers the mouths of ALL its arms; arms outside the through
        # pair fell to the flare ramp (integer lane) and their wheel paths ended in zigzags at the barrier of DK65 W.
        # Every arm references its own lanes; past the chain end they fade (PLATE_END_FADE_M).
        ref = list(range(len(j.arms)))
    else:
        # ADR 0323 (critic wave 6 pkt 2.3, dk65-06 roundabout_02_above): a carriageway split (two-way road -> entry +
        # exit lane round a splitter island; start of a dual carriageway) took the lanes of the two-way arm and of ONE
        # one-way arm: straight parallel wheel paths ran on across the mouth and under the island. Each of the three
        # arms references its own lanes; outside an arm's width the coordinate ramps to an integer (no wheel path)
        # and it fades past the chain ends, so the wedge between the two one-way arms stays clean.
        ow = []
        for i, a in enumerate(j.arms):
            sec_a = a.chain.section(float(a.s(float(j.trims[i]))), net.sec_list)
            ow.append(bool(getattr(sec_a, "oneway", False)))
        if len(j.arms) == 3 and sum(ow) == 2:
            ref = [0, 1, 2]
            fork = True

    def _lane_coord(sec, lat_arr, hw_val, dir_val):
        if getattr(sec, "lane_edges", None):
            return np.asarray(sec.lane_coord(lat_arr, hw_val, dir_val), float)
        if sec.oneway or sec.roundabout:
            return (lat_arr + hw_val - sec.edge_strip) / np.maximum(lane_w_of(sec, hw_val), 2.0)
        return np.abs(lat_arr) / np.maximum(lane_w_of(sec, hw_val), 2.0)

    for i in ref:
        a = j.arms[i]
        c = a.chain
        d = float(j.trims[i])
        s0 = float(a.s(d))
        sec = c.section(s0, net.sec_list)
        dir_val = int(c.dirn[c.idx(s0)]) or 1
        lo, hi = (0.0, d + 25.0) if a.end == "a" else (c.length - d - 25.0, c.length)
        idx = np.where((c.line.s >= lo - 1e-6) & (c.line.s <= hi + 1e-6))[0]
        if len(idx) < 2:
            continue
        pts = c.line.p[idx]
        A, B = pts[:-1], pts[1:]
        AB = B - A
        l2 = np.maximum((AB ** 2).sum(1), 1e-12)
        t = np.clip(((P[:, None, :] - A[None]) * AB[None]).sum(2) / l2[None], 0.0, 1.0)
        C = A[None] + AB[None] * t[..., None]
        D = np.hypot(P[:, None, 0] - C[..., 0], P[:, None, 1] - C[..., 1])
        k = D.argmin(1)
        cross = AB[k, 0] * (P[:, 1] - A[k, 1]) - AB[k, 1] * (P[:, 0] - A[k, 0])
        # ADR 0298 (review 2026-11-18 N2 "koncentryczne pierścienie na asfalcie wlotów"): beyond the free end of the
        # chain window (the tile edge, a carriageway split) the nearest point is the END VERTEX, so the Euclidean
        # distance grew radially and the wheel paths (frac of the lane coordinate) drew onion rings around it on every
        # plate. The lateral offset is the perpendicular distance to the nearest segment's line instead.
        dist = np.abs(cross) / np.sqrt(l2[k])
        lat = np.copysign(dist, cross)
        dnear = D[np.arange(len(P)), k]          # the arm whose chain is nearest still owns the vertex (no flip-flop)
        hw = hws[i]
        # Clamp lateral position inside [-hw, hw] and ramp smoothly to an integer lane boundary (frac=0 -> wp/drip=0)
        # outside hw so turnoff-flare triangles never interpolate UV1.x across [-1, +2] into sawtooth wheel ruts.
        lc = _lane_coord(sec, np.clip(lat, -hw, hw), hw, dir_val)
        u_flare = np.clip((dist - hw) / 1.0, 0.0, 1.0)
        lc = lc + u_flare * (np.rint(lc) - lc)
        # ADR 0298: past the free ends of the chain window the wheel paths fade out over PLATE_END_FADE_M instead of
        # being extrapolated (two extrapolated arms crossed into a diamond of ruts at the roundabout mouth)
        tk = ((P - A[k]) * AB[k]).sum(1) / l2[k]
        seg = np.sqrt(l2[k])
        beyond = np.where(k == len(A) - 1, np.maximum(tk - 1.0, 0.0) * seg, 0.0)
        beyond = np.maximum(beyond, np.where(k == 0, np.maximum(-tk, 0.0) * seg, 0.0))
        u_end = np.clip(beyond / PLATE_END_FADE_M, 0.0, 1.0)
        lc = lc + u_end * (np.rint(lc) - lc)
        better_any = dnear < score
        lane[better_any] = lc[better_any]
        e_arm = np.where(dist <= hw + 0.3, np.maximum(hw - dist, 0.0), 5.0)
        e_arm = e_arm + u_end * (np.maximum(e_arm, 1.0) - e_arm)     # ADR 0298: no gutter grime along extended kerb lines
        edge[better_any] = e_arm[better_any]
        flare_d[better_any] = np.maximum(dist - hw, 0.0)[better_any]
        score[better_any] = dnear[better_any]
    if fork:
        # r3 (render r1 of dk65-06 roundabout_02_above): with every arm referencing its own lanes the mouth still
        # showed a fan of straight stripes (lane coordinates of three frames interpolated over 2.5 m triangles).
        # A wrong rut is worse than none: no shader wheel paths on a carriageway-split plate; the ribbons' paths end
        # at the plate edge. Tracks as decal bands (like the compact roundabout) are an open point.
        lane[:] = 0.0
    if getattr(j, "compact", None) is not None:
        # ADR 0323 (critic wave 6 pkt 2.3): the arm-axis lane coordinate drew straight parallel wheel paths across the
        # curved mouths and under the splitter islands of a compact roundabout. No shader wheel paths / drip band on
        # this plate (integer lane coordinate); the tracks are decal bands along the designed lanes
        # (decals.compact_wheel_paths). The edge distance (gutter grime) stays.
        lane[:] = 0.0
    if poly is not None:
        import shapely
        ring = shapely.LinearRing(np.asarray(poly, float)[:, :2])
        d_out = shapely.distance(shapely.points(P), ring)
        t = np.clip(d_out / PLATE_SPREAD_M, 0.0, 1.0)
        spread = t * t * (3.0 - 2.0 * t)
        tf = np.clip(flare_d / 1.5, 0.0, 1.0)
        spread = np.maximum(spread, tf * tf * (3.0 - 2.0 * tf))
        # ADR 0194: +PLATE_EDGE_FLAG marks a junction plate (Kamion/World PBR: wheel paths spread by turning traffic)
        edge = PLATE_EDGE_FLAG + PLATE_SPREAD_SCALE * spread + np.minimum(edge, 1.0)
    else:
        edge = PLATE_EDGE_FLAG + np.minimum(edge, 1.0)
    return np.column_stack([lane, edge])


def _patch_mat(net, j):
    # ADR 0100 (REVIEW s10-0095 P1-6): the majority of the arms' ENGINE materials (incl. the resurfaced share,
    # standards.surface_material). Taking the raw section material made every plate between two resurfaced arms a
    # lighter worn rectangle across the carriageway (n10015785253, the bay at s 1060, the fork at s 1440).
    # D95: a compact roundabout is one wearing course. The long two-way arms may
    # still be old asphalt; their majority must not repaint the authored fresh ring.
    compact = getattr(j, "compact", None)
    if compact is not None:
        mats = [S.surface_material(c, c.section(c.length / 2, net.sec_list)) for c in compact.ring]
        return max(sorted(set(mats)), key=mats.count)
    sections = [a.chain.section(a.s(1.0), net.sec_list) for a in j.arms]
    mats = [S.surface_material(a.chain, sec) for a, sec in zip(j.arms, sections)]
    # A resurfacing variant must not split the paved through-road vote and
    # turn a trunk crossing into gravel (DK19, n1426870535).
    if "road_gravel" in mats:
        trunk = [mat for mat, sec in zip(mats, sections) if sec.highway == "trunk"]
        if len(trunk) >= 2 and all(m in ("road_asphalt", "road_asphalt_new") for m in trunk):
            return max(sorted(set(trunk)), key=trunk.count)
    return max(sorted(set(mats)), key=mats.count)


def _patch_on_bridge(j):
    return all(bool(a.chain.bridge[a.chain.idx(a.s(j.trims[i]))]) for i, a in enumerate(j.arms))


def _outward(j, p, tag, nxt_tag=None):
    if tag[0] in ("end", "gutter"):
        i = tag[1]
        a = j.arms[i]
        side = 1.0 if (tag[0] == "end" and tag[2] > 0) or (tag[0] == "gutter" and tag[3] > 0) else -1.0
        d = tag[2] if tag[0] == "gutter" else j.trims[i]
        dirv = a.direction(d)
        n = np.array([-dirv[1], dirv[0]])
        return n * side
    corner = j.corners[tag[1]]
    if getattr(corner, "out", None) is not None:      # explicit outline (compact roundabout, ADR 0218 5c)
        return corner.out[int(round(tag[2] * (len(corner.arc) - 1)))]
    if corner.kind in ("fillet", "nose") and corner.center is not None:
        v = corner.center - p
        nv = np.hypot(*v)
        return v / nv if nv > 1e-9 else np.array([0.0, 0.0])
    return None


def build_corner_strips(buf, net, j, bnd, zb, coarse, outline=None):
    n = len(bnd)
    landings = getattr(net, "kerb_landings", ())
    # indices of arm end-left (start of corner) and next arm end-right (end of corner)
    starts = [k for k, (_, t) in enumerate(bnd) if t[0] == "end" and t[2] == 1.0]
    for k0 in starts:
        i = bnd[k0][1][1]
        seq = [k0]
        k = (k0 + 1) % n
        while not (bnd[k][1][0] == "end" and bnd[k][1][2] == -1.0):
            seq.append(k)
            k = (k + 1) % n
            if len(seq) > n:
                break
        seq.append(k)
        i1 = bnd[k][1][1]
        G = np.array([bnd[q][0] for q in seq])
        if outline is not None:
            import shapely
            d = shapely.distance(outline, shapely.points(G))
            if np.mean(d < 0.5) < 0.8:      # corner swallowed by an overlapping neighbour: no kerb
                continue
        Z = np.array([zb[q] for q in seq])
        OUT = []
        for q in seq:
            o = _outward(j, bnd[q][0], bnd[q][1])
            OUT.append(o)
        # straight joins: miter of neighbours
        for m in range(len(OUT)):
            if OUT[m] is None:
                a_ = next((OUT[x] for x in range(m - 1, -1, -1) if OUT[x] is not None), None)
                b_ = next((OUT[x] for x in range(m + 1, len(OUT)) if OUT[x] is not None), None)
                if a_ is None or b_ is None:
                    OUT[m] = a_ if a_ is not None else b_
                else:
                    OUT[m] = (a_ + b_) / max(1.0 + float(a_ @ b_), 0.2)
        OUT = np.array(OUT)
        A, B = j.arms[i], j.arms[i1]
        sideA = "L" if A.end == "a" else "R"     # arm-left in chain terms
        sideB = "R" if B.end == "a" else "L"     # arm-right in chain terms
        pa = side_params(A.chain, sideA, float(A.s(j.trims[i])))
        pb = side_params(B.chain, sideB, float(B.s(j.trims[i1])))
        along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(G, axis=0).T))])
        f = along / max(along[-1], 1e-9)
        params = []
        for ff in f:
            if pa[0] == pb[0]:
                params.append((pa[0], pa[1] + (pb[1] - pa[1]) * ff, pa[2] + (pb[2] - pa[2]) * ff,
                               pa[3] + (pb[3] - pa[3]) * ff, pa[4] if ff < 0.5 else pb[4]))
            else:
                params.append(pa if ff < 0.5 else pb)
        # fold protection on arcs: limit outward extent to 0.8 R
        kap = np.zeros(len(seq))
        hwz = np.zeros(len(seq))
        for m, q in enumerate(seq):
            tag = bnd[q][1]
            if tag[0] == "arc":
                corner = j.corners[tag[1]]
                if corner.kind in ("fillet", "nose") and corner.R > 0:
                    kap[m] = 1.0 / (0.8 / 0.9 * corner.R)
        va = A.chain.side[sideA].get("verge")
        vb = B.chain.side[sideB].get("verge")
        cv = None
        if va is not None and vb is not None and not coarse:
            va_ = float(A.chain.interp(va, float(A.s(j.trims[i]))))
            vb_ = float(B.chain.interp(vb, float(B.s(j.trims[i1]))))
            cv = va_ + (vb_ - va_) * f
        # another carriageway (not an arm of this junction) right beside the corner: the strip is flush asphalt up
        # to it. The kerb of a median that two carriageways close on used to end 3 m before they met and left a
        # slot down to the terrain (j:n10015785253, 0.5 m deep, terrain_walls QA; ADR 0076)
        gaps, rise = _corner_gaps(net, j, G, OUT, Z)
        params = [(URBAN, float(r), float(g), p[3], MAT_FLUSH_ROAD) if (p[0] == URBAN and np.isfinite(g)) else
                  ((p[0], 0.0, p[2], p[3], p[4]) if (p[0] == URBAN and p[4] == MAT_FLUSH_ROAD) else p)
                  for p, g, r in zip(params, gaps, rise)]
        if landings and not _patch_on_bridge(j):
            _lower_crossing_landings(G, params, landings)
        cr_mixed = getattr(j, "compact", None) is not None and cv is not None and len({p[0] for p in params}) > 1
        if cr_mixed:
            # ADR 0227 D41 (e): a corner of a compact roundabout between a rural and a kerbed arm becomes one kerbed
            # strip (_emit_strip unifies the family: a rural station gets a plain kerb, no footway). Its grass verge
            # used to be computed before that, so the rural half was a bare kerb with nothing behind it: on the DK65
            # south entry (2-24 m from the split node) the conformed NMT fell 0.5-0.74 m within 1.5 m of the kerb
            # top - the "high carriageway edge" of rondo-dk65-from-south. Unify here and give the converted stations
            # the verge of the kerbed arm (the rural arm has none: 0 m). Other junctions: unchanged (byte-identical).
            conv = np.array([p[0] != URBAN for p in params])
            params = [p if p[0] == URBAN else (URBAN, S.KERB_HEIGHT, 0.0, p[3], 0) for p in params]
            # world3 (int-world3-s23): a converted station is a plain kerb with no footway, so it gets the ADR 0110
            # verge of such a kerb (VERGE_W). The kerbed arm's own verge is 0 where it has a sidewalk (#165 implied
            # sidewalks on the E arm of Knyszyn), which left the converted half with no grass at all.
            cv = np.where(conv, max(float(np.max(cv)), S.VERGE_W), cv)
        fl = [p[0] == URBAN and p[4] == MAT_FLUSH_ROAD for p in params]
        nofl = None
        if cv is not None and not _patch_on_bridge(j):
            # ADR 0110: the grass behind the kerb runs round the corner / median nose too
            vw = np.array([v if (q[0] == URBAN and q[2] < 0.05 and q[4] == 0 and q[1] > 0.05) else 0.0
                           for v, q in zip(cv, params)])
            # a corner whose kerb line jumps in height (plates of two levels meeting: j:n2591872092, +-1 m between
            # stations) gets no grass - the strip would repeat the jumps as 1-2 m grass faces
            dsz = np.maximum(np.hypot(*np.diff(G, axis=0).T), 0.25)
            if len(Z) > 1 and float(np.max(np.abs(np.diff(Z)) / dsz)) > 0.15:
                vw[:] = 0.0
            _emit_verge(buf, G, OUT, Z, np.array([q[1] for q in params]), vw, kap, hwz, True, j.id + f":corner{i}:vg",
                        footprint=cr_mixed)
            nofl = vw > 0.05
        # the corner polyline runs CCW around the patch, outward = right of travel -> mirrored strip
        if len(set(fl)) > 1:
            # one strip per run of flush / kerbed stations sharing the boundary station (as build_side_strip): the
            # material of a strip is the majority of its stations
            cuts = [0] + [m for m in range(1, len(fl)) if fl[m] != fl[m - 1]] + [len(fl)]
            for r, (a_, b_) in enumerate(zip(cuts, cuts[1:])):
                lo = max(0, a_ - 1) if r else a_
                if b_ - lo < 2:
                    continue
                sl = slice(lo, b_)
                # the shared station of a kerbed run is a flush one: kerb height 0 there (its `h` is a rise)
                prm = [((q[0], q[1], q[2], q[3], MAT_FLUSH_ROAD) if fl[a_] else
                        ((q[0], 0.0, 0.0, q[3], 0) if q[4] == MAT_FLUSH_ROAD else q))
                       if q[0] == URBAN else q for q in params[lo:b_]]
                _emit_strip(buf, G[sl], OUT[sl], Z[sl], prm, kap[sl], hwz[sl], True, None, coarse,
                            j.id + f":corner{i}" + (f":{r}" if r else ""), noflange=None if nofl is None else nofl[sl])
        else:
            end_scale = None
            if {pa[0], pb[0]} == {URBAN, RURAL} and getattr(j, "compact", None) is None and not any(fl):
                # Taper the kerb return over the rural half to the flush shoulder at the trim.
                # The old full-depth flange left a square concrete end above the ditch.
                end_scale = np.minimum(1.0, 2 * (f if pa[0] == RURAL else 1 - f))
                _, height, _, depth, _ = pa if pa[0] == URBAN else pb
                params = [p if p[0] == URBAN else (URBAN, height * k, 0.0, depth * k, 0)
                          for p, k in zip(params, end_scale)]
            _emit_strip(buf, G, OUT, Z, params, kap, hwz, True, None, coarse, j.id + f":corner{i}", noflange=nofl,
                        end_scale=end_scale)


CORNER_FILL_DZ_M = 0.15      # the neighbour's edge must be this close in height to the corner (WORKING_VALUE)


def _corner_gaps(net, j, G, OUT, Z):
    """Per corner station: (clear gap [m] to the carriageway of another ground chain lying outward of the corner and
    running along it, height of that carriageway's edge above the corner), when the gap is under FLUSH_FILL_MAX_M
    (0 where it overlaps) and the height difference under CORNER_FILL_DZ_M - the flush strip then slopes onto that
    edge. Carriageways further apart in height (ramps beside a through road: 0.4-0.5 m at j:n1883469484) keep
    their kerb. nan elsewhere."""
    from shapely import STRtree
    from shapely.geometry import LineString, Point
    if getattr(net, "_cw_tree", None) is None:
        ch = [c for c in net.chains if not c.meta.get("absorbed") and len(c.line.p) >= 2]
        net._cw_tree = (STRtree([LineString(c.line.p) for c in ch]), ch)
    tree, ch = net._cw_tree
    own = {a.chain.id for a in j.arms} | {c.id for c in getattr(j, "internal", [])}
    out = np.full(len(G), np.nan)
    rise = np.zeros(len(G))
    if _patch_on_bridge(j):
        return out, rise
    for m, (p, o) in enumerate(zip(G, OUT)):
        best = None
        for k in tree.query(Point(*p).buffer(FLUSH_FILL_MAX_M + 12.0)):
            oc = ch[int(k)]
            if oc.id in own:
                continue
            s_o, lat_o = oc.line.project(p)
            if s_o <= 1e-3 or s_o >= oc.length - 1e-3:
                continue
            io = oc.idx(s_o)
            if bool(oc.bridge[io]) or abs(float(np.dot(oc.line.t[io], o))) > 0.5:
                continue
            if float(np.dot(oc.line.point(s_o) - p, o)) <= 0.0:          # the other road is behind the corner
                continue
            hw_o = float(oc.hw_at(s_o))
            gap = max(abs(lat_o) - hw_o, 0.0)
            if gap >= FLUSH_FILL_MAX_M or (best is not None and gap >= best):
                continue
            z_o = float(oc.crossfall_z(s_o, float(np.clip(lat_o, -hw_o, hw_o))))     # its edge nearest the corner
            if abs(z_o - float(Z[m])) > CORNER_FILL_DZ_M:
                continue
            best = gap
            rise[m] = z_o - float(Z[m])
        if best is not None:
            out[m] = best
    return out, rise


# ---------------------------------------------------------------------------------------------
CULL_CARRIAGEWAY = {"road_asphalt", "road_asphalt_new", "road_concrete", "road_paving", "road_sett", "road_cobble", "road_gravel"}
CULL_KERB = {"curb_concrete", "collision_curb"}
CULL_SIDE = {"sidewalk_paving", "verge_grass", "shoulder_gravel", "collision_paving", "collision_grass"}
CULL_RING_M = 0.30          # = consistency.KERB_RING_M: carriageway under the kerb and all around it at this radius
CULL_DZ_M = 0.8             # = consistency.DZ_M: decks / underpasses are further apart


def apply_carriageway_priority(buf, net, overrides):
    """Keep the named ribbon where two authored same-level carriageways overlap."""
    priorities = [override for override in overrides if override.get("kind") == "carriageway_priority"]
    if not priorities:
        return []

    import shapely
    from .aprons import _Acc, _tris_of

    def polygons(p):
        return shapely.polygons(p.V[p.T, :2])

    def belongs_to(part, chain):
        return part.src == chain or part.src.startswith(chain + ":")

    by_edge = {edge: c.id for c in net.chains for edge, _ in c.edges}
    report = []
    for override in priorities:
        keep = by_edge.get(override["keep_edge"])
        clip = by_edge.get(override["clip_edge"])
        if keep is None or clip is None or keep == clip:
            net.overrides_stale.append(override["id"])
            continue
        removed = {}
        for layers, materials in ((("road", "bridge"), CULL_CARRIAGEWAY),
                                  (("collision",), {"collision_asphalt"})):
            parts = [p for p in buf.parts if p.layer in layers and p.mat in materials and len(p.T)]
            footprints = [g for p in parts if belongs_to(p, keep) for g in polygons(p) if g.area > 1e-8]
            if not footprints:
                continue
            footprint = shapely.union_all(footprints)
            shapely.prepare(footprint)
            area = 0.0
            for p in parts:
                if not belongs_to(p, clip):
                    continue
                triangles = polygons(p)
                hit = np.flatnonzero(shapely.intersects(footprint, triangles))
                outside = _Acc()
                drop = np.zeros(len(p.T), dtype=bool)
                for i in hit:
                    tri = triangles[i]
                    if tri.area <= 1e-8:
                        continue
                    rest = tri.difference(footprint)
                    removed_area = tri.area - rest.area
                    if removed_area <= 1e-8:
                        continue
                    area += removed_area
                    drop[i] = True
                    for t in _tris_of(rest):
                        outside.add(p, i, t)
                p.T = p.T[~drop]
                if outside.V:
                    v, uv, uv1, col, faces = outside.arrays()
                    buf.add(p.layer, p.mat, v, uv, faces, p.footprint, p.src, UV1=uv1, COL=col)
            removed[layers[0]] = round(area, 3)
        if any(removed.values()):
            net.overrides_applied.append({"id": override["id"], "targets": [keep, clip]})
        else:
            net.overrides_stale.append(override["id"])
        report.append({"id": override["id"], "removed_m2": removed})
    buf.parts[:] = [p for p in buf.parts if len(p.T)]
    return report


def cull_sides_on_carriageway(buf: MeshBuf) -> dict:
    """Kerbs / side strips of one ribbon or junction corner that lie on the carriageway of another (ADR 0076).

    Where two elements overlap (a junction patch over a service road, two patches of a split junction, the gore of
    a merge) each used to keep its own kerb, so a 12-15 cm kerb ran across the neighbour's lane: wheel collider in
    Unity, the truck was launched at speed (owner 2026-11-10, MA-001 / MA-002). network.assign_sides(trims=True)
    already makes ribbon edges flush beside another carriageway; this pass removes what is left, by the same
    criterion as consistency.kerb_on_carriageway: a kerb triangle (top or face, render and collision) with a
    carriageway under its centre and under 8 points around it at CULL_RING_M; a sidewalk / verge / shoulder
    triangle with a carriageway under its centre and its three vertices. The asphalt under it stays."""
    import shapely
    polys, zs = [], []
    for p in buf.parts:
        if p.layer not in ("road", "bridge") or p.mat not in CULL_CARRIAGEWAY or len(p.T) == 0:
            continue
        tri = p.V[p.T]
        a2 = 0.5 * np.abs((tri[:, 1, 0] - tri[:, 0, 0]) * (tri[:, 2, 1] - tri[:, 0, 1])
                          - (tri[:, 2, 0] - tri[:, 0, 0]) * (tri[:, 1, 1] - tri[:, 0, 1]))
        tri = tri[a2 > 1e-4]
        if len(tri):
            polys.append(shapely.polygons(np.concatenate([tri[:, :, :2], tri[:, :1, :2]], axis=1)))
            zs.append(tri[:, :, 2].mean(1))
    out = {"kerb_tris": 0, "side_tris": 0, "parts": 0}
    if not polys:
        return out
    polys, zs = np.concatenate(polys), np.concatenate(zs)
    tree = shapely.STRtree(polys)

    def on_cw(P):
        res = np.zeros(len(P), bool)
        pi, ti = tree.query(shapely.points(P[:, :2]), predicate="intersects")
        ok = np.abs(zs[ti] - P[pi, 2]) < CULL_DZ_M
        res[np.unique(pi[ok])] = True
        return res

    ang = np.arange(8) * (math.pi / 4)
    ring = np.column_stack([np.cos(ang), np.sin(ang)]) * CULL_RING_M
    keep_parts = []
    for p in buf.parts:
        kerb, side = p.mat in CULL_KERB, p.mat in CULL_SIDE
        if (p.layer not in ("road", "bridge", "collision") or not (kerb or side) or len(p.T) == 0
                or p.src.startswith("island:")
                or (p.src.startswith("override:") and ":island" in p.src)):       # authored islands (gores, gate kits) lie on a carriageway by design (ADR 0077/0093)
            keep_parts.append(p)
            continue
        tri = p.V[p.T]
        cen = tri.mean(1)
        drop = on_cw(cen)
        if p.src.endswith(":vg"):
            # ADR 0110: grass behind a kerb never lies on a carriageway, not even with one vertex (a strip reaching
            # onto the lane of a merging road stood 0.13 m above its asphalt: marking_off_carriageway 2 -> 11 in b1)
            for k in range(3):
                drop |= on_cw(tri[:, k] + (cen - tri[:, k]) * 0.05)
        elif kerb:
            for o in ring:
                if not drop.any():
                    break
                q = cen.copy()
                q[:, :2] += o
                drop &= on_cw(q)
        else:
            for k in range(3):
                if not drop.any():
                    break
                drop &= on_cw(tri[:, k])
        if drop.any():
            out["kerb_tris" if kerb else "side_tris"] += int(drop.sum())
            out["parts"] += 1
            p.T = p.T[~drop]
        if len(p.T):
            keep_parts.append(p)
    buf.parts[:] = keep_parts
    return out
