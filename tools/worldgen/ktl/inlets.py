"""Curved junction inlets, graph-derived widths and concrete curb contours for KTLS.

Pure offline geometry module used by lab_profile.upgrade(..., inlets=True).
Uses project design constants from roads.standards (PTB2022 / WORKING_VALUE).
"""

from __future__ import annotations

import math
import struct
from collections import defaultdict

import numpy as np
from shapely import LineString, Polygon, set_precision, union_all
from shapely.geometry.polygon import orient

from roads import standards as S


def resolve_width_cm(edge: dict) -> int:
    """Resolve carriageway width in cm from graph attributes, with PTB2022 fallback."""
    attrs = {k: v.get("v") for k, v in edge["attrs"].items()}
    gw = attrs.get("width")
    if gw is not None:
        try:
            val = float(gw)
            if math.isfinite(val) and val > 0:
                return int(round(min(max(val, 2.5), 20.0) * 100))
        except (TypeError, ValueError):
            pass
    hw = str(attrs.get("highway") or "residential")
    cls = S.OSM_TO_CLASS.get(hw, "L")
    try:
        lanes = min(6, max(1, int(float(attrs.get("lanes") or 2))))
    except (TypeError, ValueError):
        lanes = 2
    if lanes == 1:
        width_m = 4.5 if hw.endswith("_link") else S.SINGLE_LANE_DEFAULT
    else:
        width_m = lanes * S.LANE_WIDTH[cls][1]
    return int(round(width_m * 100))


def edge_class(edge: dict) -> str:
    hw = str(edge["attrs"].get("highway", {}).get("v") or "residential")
    return S.OSM_TO_CLASS.get(hw, "L")


def is_paved(edge: dict) -> bool:
    surf = edge["attrs"].get("surface", {}).get("v")
    return surf in ("asphalt", "paving_stones", "concrete")


def _sample_polyline(xy: np.ndarray, z: np.ndarray, cum: np.ndarray, d: float):
    d = float(np.clip(d, 0.0, cum[-1]))
    p = np.array([np.interp(d, cum, xy[:, 0]), np.interp(d, cum, xy[:, 1])], dtype=float)
    h = float(np.interp(d, cum, z))
    return p, h


def _tangent(xy: np.ndarray, cum: np.ndarray, d: float, window: float = 2.0) -> np.ndarray:
    a, _ = _sample_polyline(xy, np.zeros(len(xy)), cum, max(0.0, d - window * 0.5))
    b, _ = _sample_polyline(xy, np.zeros(len(xy)), cum, min(cum[-1], d + window * 0.5))
    v = b - a
    n = math.hypot(v[0], v[1])
    if n < 1e-6:
        v = xy[min(1, len(xy) - 1)] - xy[0]
        n = math.hypot(v[0], v[1])
    if n < 1e-6:
        return np.array([1.0, 0.0])
    return v / n


def _left_normal(u: np.ndarray) -> np.ndarray:
    return np.array([-u[1], u[0]], dtype=float)


def _intersect_lines(p0: np.ndarray, d0: np.ndarray, p1: np.ndarray, d1: np.ndarray):
    """Solve p0 + t*d0 = p1 + s*d1. Returns (t, s) or None if nearly parallel."""
    det = d0[0] * (-d1[1]) - d0[1] * (-d1[0])
    if abs(det) < 1e-5:
        return None
    rhs = p1 - p0
    t = (rhs[0] * (-d1[1]) - rhs[1] * (-d1[0])) / det
    s = (d0[0] * rhs[1] - d0[1] * rhs[0]) / det
    return float(t), float(s)


def _unit(v: np.ndarray) -> np.ndarray:
    n = math.hypot(v[0], v[1])
    return v / n if n > 1e-9 else np.array([1.0, 0.0])


def _arc_points(center: np.ndarray, p_start: np.ndarray, p_end: np.ndarray, max_step: float = 0.8) -> np.ndarray:
    """Short circular arc from p_start to p_end around center (exclusive of neither endpoint)."""
    a0 = math.atan2(p_start[1] - center[1], p_start[0] - center[0])
    a1 = math.atan2(p_end[1] - center[1], p_end[0] - center[0])
    da = (a1 - a0 + math.pi) % math.tau - math.pi
    r = math.hypot(p_start[0] - center[0], p_start[1] - center[1])
    steps = max(4, min(32, int(math.ceil(abs(da) * r / max_step))))
    ang = np.linspace(a0, a0 + da, steps + 1)
    pts = np.column_stack((center[0] + r * np.cos(ang), center[1] + r * np.sin(ang)))
    pts[0] = p_start
    pts[-1] = p_end
    return pts


def _gutter_polyline(arm: dict, side: int, d_max: float) -> LineString:
    """Outward gutter curve (side +1 = left of outward direction, -1 = right)."""
    d_max = max(0.5, min(d_max, arm["length"]))
    step = 1.0
    ds = np.arange(0.0, d_max + 1e-6, step)
    if ds[-1] < d_max:
        ds = np.append(ds, d_max)
    pts = []
    hw = arm["hw"]
    for d in ds:
        p, _ = _sample_polyline(arm["xy"], arm["z"], arm["cum"], d)
        u = _tangent(arm["xy"], arm["cum"], d)
        pts.append(p + side * hw * _left_normal(u))
    return LineString(pts)


def _solve_corner(a: dict, b: dict, max_a: float, max_b: float):
    """Build corner geometry from left gutter of arm `a` to right gutter of arm `b` (CCW).

    Returns dict with keys: kind, tau_a, tau_b, arc (Nx2), curbed (bool), radius (float).
    """
    ua = _tangent(a["xy"], a["cum"], min(2.0, a["length"] * 0.25))
    ub = _tangent(b["xy"], b["cum"], min(2.0, b["length"] * 0.25))
    ang_a = math.atan2(ua[1], ua[0])
    ang_b = math.atan2(ub[1], ub[0])
    alpha_deg = math.degrees((ang_b - ang_a) % math.tau)
    if alpha_deg < 1e-3:
        alpha_deg = 360.0

    # Nearly opposite arms (e.g. through-side of a T-junction).
    if alpha_deg >= S.STRAIGHT_MIN_ANGLE_DEG:
        tau_a = min(max_a, max(S.JUNCTION_MIN_TRIM, b["hw"] * 0.5))
        tau_b = min(max_b, max(S.JUNCTION_MIN_TRIM, a["hw"] * 0.5))
        pa, _ = _sample_polyline(a["xy"], a["z"], a["cum"], tau_a)
        pb, _ = _sample_polyline(b["xy"], b["z"], b["cum"], tau_b)
        ga = pa + a["hw"] * _left_normal(_tangent(a["xy"], a["cum"], tau_a))
        gb = pb - b["hw"] * _left_normal(_tangent(b["xy"], b["cum"], tau_b))
        return dict(kind="straight", tau_a=tau_a, tau_b=tau_b, arc=np.vstack((ga, gb)), curbed=False, radius=0.0)

    # Target radius from project standards, tighter on narrow forks/noses.
    if alpha_deg <= S.NOSE_MAX_ANGLE_DEG:
        r_target = 1.0  # WORKING_VALUE: tight splitter nose
    elif alpha_deg < 60.0:
        r_target = 2.0  # WORKING_VALUE: fork nose between diverging carriageways (e.g. DK65 x Goniadzka 44 deg)
    else:
        r_target = min(S.CURB_RADIUS[a["cls"]], S.CURB_RADIUS[b["cls"]])

    # Try curved gutter intersection with decreasing radius until tangent stations fit both arms.
    pa0, _ = _sample_polyline(a["xy"], a["z"], a["cum"], 0.0)
    pb0, _ = _sample_polyline(b["xy"], b["z"], b["cum"], 0.0)
    ga0 = pa0 + a["hw"] * _left_normal(ua)
    gb0 = pb0 - b["hw"] * _left_normal(ub)
    hit = _intersect_lines(ga0, ua, gb0, ub)
    if hit is None or hit[0] < -2.0 or hit[1] < -2.0:
        tau_a = min(max_a, max(S.JUNCTION_MIN_TRIM, 4.0))
        tau_b = min(max_b, max(S.JUNCTION_MIN_TRIM, 4.0))
        pa, _ = _sample_polyline(a["xy"], a["z"], a["cum"], tau_a)
        pb, _ = _sample_polyline(b["xy"], b["z"], b["cum"], tau_b)
        ga = pa + a["hw"] * _left_normal(_tangent(a["xy"], a["cum"], tau_a))
        gb = pb - b["hw"] * _left_normal(_tangent(b["xy"], b["cum"], tau_b))
        return dict(kind="straight", tau_a=tau_a, tau_b=tau_b, arc=np.vstack((ga, gb)), curbed=False, radius=0.0)

    half_rad = math.radians(alpha_deg * 0.5)
    t_cross, s_cross = hit
    tan_half = max(0.05, math.tan(half_rad))

    # For sharp forks, ensure the separation exceeds BOTH carriageways so strips never overlap!
    base_a = max(S.JUNCTION_MIN_TRIM, t_cross)
    base_b = max(S.JUNCTION_MIN_TRIM, s_cross)

    # Iteratively fit radius inside available arm lengths.
    r_fit = r_target
    if alpha_deg < 60.0:
        r_candidates = (r_target, 1.5, 1.0, 0.6, 0.0)
    else:
        r_candidates = (r_target, r_target * 0.75, r_target * 0.5, 4.0, 2.5, 1.5, 0.0)

    # Build arc using actual tangent rays refined around the crossing region.
    chosen = None
    for r in r_candidates:
        if r <= 0.0:
            break
        off = r / tan_half
        ta = base_a + off
        tb = base_b + off
        if ta <= max_a and tb <= max_b:
            r_fit = r
            # Recompute local tangents near (ta, tb) for better tracking on curved arms (like Goniadzka slip).
            pa_t, _ = _sample_polyline(a["xy"], a["z"], a["cum"], ta)
            pb_t, _ = _sample_polyline(b["xy"], b["z"], b["cum"], tb)
            ua_t = _tangent(a["xy"], a["cum"], ta)
            ub_t = _tangent(b["xy"], b["cum"], tb)
            na_t = _left_normal(ua_t)
            nb_t = -_left_normal(ub_t)
            # Offset both gutters outward into the corner wedge by r.
            la = pa_t + (a["hw"] + r) * na_t
            lb = pb_t + (b["hw"] + r) * nb_t
            c_hit = _intersect_lines(la, ua_t, lb, ub_t)
            if c_hit is not None:
                center = la + c_hit[0] * ua_t
                # Project center onto each tangent line to get exact tangent points.
                p_a = center - r * na_t
                p_b = center - r * nb_t
                # Compute refined station distances along the arm.
                tau_a = float(np.clip(ta + np.dot(p_a - (pa_t + a["hw"] * na_t), ua_t), S.JUNCTION_MIN_TRIM, max_a))
                tau_b = float(np.clip(tb + np.dot(p_b - (pb_t + b["hw"] * nb_t), ub_t), S.JUNCTION_MIN_TRIM, max_b))
                # Snap endpoints directly to exact arm gutter points at (tau_a, tau_b).
                pa_e, _ = _sample_polyline(a["xy"], a["z"], a["cum"], tau_a)
                pb_e, _ = _sample_polyline(b["xy"], b["z"], b["cum"], tau_b)
                ga_e = pa_e + a["hw"] * _left_normal(_tangent(a["xy"], a["cum"], tau_a))
                gb_e = pb_e - b["hw"] * _left_normal(_tangent(b["xy"], b["cum"], tau_b))
                arc = _arc_points(center, ga_e, gb_e, max_step=0.9)
                chosen = dict(
                    kind="nose" if alpha_deg < 60.0 else "fillet",
                    tau_a=tau_a,
                    tau_b=tau_b,
                    arc=arc,
                    curbed=True,
                    radius=r_fit,
                )
                break

    if chosen is not None:
        return chosen

    tau_a = min(max_a, base_a)
    tau_b = min(max_b, base_b)
    pa, _ = _sample_polyline(a["xy"], a["z"], a["cum"], tau_a)
    pb, _ = _sample_polyline(b["xy"], b["z"], b["cum"], tau_b)
    ga = pa + a["hw"] * _left_normal(_tangent(a["xy"], a["cum"], tau_a))
    gb = pb - b["hw"] * _left_normal(_tangent(b["xy"], b["cum"], tau_b))
    return dict(kind="straight", tau_a=tau_a, tau_b=tau_b, arc=np.vstack((ga, gb)), curbed=False, radius=0.0)


def _curb_ribbon(arc: np.ndarray, arc_z: np.ndarray, width_m: float = S.KERB_TOP_W):
    """Build a closed CCW curb ribbon offset outward (right side of arc direction a->b)."""
    if len(arc) < 2:
        return None
    # arc runs from arm k left gutter -> arm k+1 right gutter (CCW around junction polygon).
    # So road interior is on the LEFT of arc direction, outside/verge is on the RIGHT!
    outer = []
    tangents = np.zeros_like(arc)
    for i in range(len(arc)):
        if i == 0:
            v = arc[1] - arc[0]
        elif i == len(arc) - 1:
            v = arc[-1] - arc[-2]
        else:
            v = arc[i + 1] - arc[i - 1]
        tangents[i] = _unit(v)
    for i in range(len(arc)):
        out_n = np.array([tangents[i, 1], -tangents[i, 0]], dtype=float)
        outer.append(arc[i] + width_m * out_n)
    outer = np.asarray(outer, dtype=float)
    ring_xy = np.vstack((arc, outer[::-1]))
    ring_z = np.concatenate((arc_z, arc_z[::-1]))
    poly = Polygon(ring_xy)
    if not poly.is_valid:
        poly = poly.buffer(0)
    if poly.geom_type != "Polygon" or poly.area < 0.05:
        return None
    poly = orient(poly, sign=1.0)
    # Match height from nearest point on the arc polyline.
    coords = np.asarray(poly.exterior.coords[:-1], dtype=float)
    heights = []
    for p in coords:
        idx = int(np.argmin(np.sum((arc - p) ** 2, axis=1)))
        heights.append(float(arc_z[idx]))
    # Convert to integer cm for JunctionJobs.
    cm_coords = [(round(x * 100), round(y * 100)) for x, y in coords]
    cm_poly = set_precision(Polygon(cm_coords), grid_size=1)
    if cm_poly.geom_type != "Polygon" or not cm_poly.is_valid or cm_poly.area < 50:
        return None
    cm_poly = orient(cm_poly, sign=1.0)
    final_xy = list(cm_poly.exterior.coords)[:-1]
    final_z = []
    for ex, ey in final_xy:
        p = np.array([ex * 0.01, ey * 0.01])
        idx = int(np.argmin(np.sum((arc - p) ** 2, axis=1)))
        final_z.append(int(round(arc_z[idx] * 100)) + int(round(S.KERB_HEIGHT * 100)))
    return final_xy, final_z


def _arm_gutter_trace(arm: dict, side: int, d_from: float, d_to: float, step: float = 1.5) -> np.ndarray:
    """Points along arm gutter from station d_from to d_to."""
    if d_to <= d_from + 1e-3:
        p, _ = _sample_polyline(arm["xy"], arm["z"], arm["cum"], d_from)
        return (p + side * arm["hw"] * _left_normal(_tangent(arm["xy"], arm["cum"], d_from)))[None, :]
    n = max(1, int(math.ceil((d_to - d_from) / step)))
    ds = np.linspace(d_from, d_to, n + 1)
    pts = []
    for d in ds:
        p, _ = _sample_polyline(arm["xy"], arm["z"], arm["cum"], d)
        pts.append(p + side * arm["hw"] * _left_normal(_tangent(arm["xy"], arm["cum"], d)))
    return np.asarray(pts, dtype=float)


def _trim_edge_points(xy: np.ndarray, z: np.ndarray, cum: np.ndarray, d_start: float, d_end: float):
    """Return exact sliced polyline from station d_start to cum[-1] - d_end (metres)."""
    total = cum[-1]
    lo_s = max(0.0, min(d_start, total))
    hi_s = max(lo_s, min(total - d_end, total))
    p_lo, z_lo = _sample_polyline(xy, z, cum, lo_s)
    p_hi, z_hi = _sample_polyline(xy, z, cum, hi_s)
    mid = (cum > lo_s + 0.15) & (cum < hi_s - 0.15)
    out_xy = np.vstack((p_lo[None, :], xy[mid], p_hi[None, :]))
    out_z = np.concatenate(([z_lo], z[mid], [z_hi]))
    return out_xy, out_z, lo_s, hi_s


def build_inlets(edges: list[dict], edge_pts_cm: dict[str, np.ndarray], widths_cm: dict[str, int], degree: dict[str, int]):
    """Build curved junction polygons, concrete inlet curbs and exact trimmed edge polylines.

    Returns dict with:
      - trims: {edge_id: (d_from_m, d_to_m)}
      - junctions: list of (node_id, Polygon_cm, [(x_cm, y_cm, z_cm), ...], [ring_list...])
      - curbs: list of ([(x_cm, y_cm, z_cm), ...])  # single CCW exterior ring per curb
      - junction_polys_m: list of shapely Polygon in tile metres
      - stats: dict of summary metrics
    """
    by_node = defaultdict(list)
    edge_geom = {}
    for edge in edges:
        eid = edge["id"]
        cm = edge_pts_cm[eid].astype(float)
        xy = cm[:, :2] * 0.01
        z = cm[:, 2] * 0.01
        segs = np.linalg.norm(np.diff(xy, axis=0), axis=1)
        cum = np.r_[0.0, segs.cumsum()]
        hw = widths_cm[eid] / 200.0
        cls = edge_class(edge)
        paved = is_paved(edge)
        edge_geom[eid] = dict(xy=xy, z=z, cum=cum, length=float(cum[-1]), hw=hw, cls=cls, paved=paved, edge=edge)
        for end, is_from in (("from", True), ("to", False)):
            nid = edge[end]
            if degree[nid] < 3:
                continue
            rxy = xy if is_from else xy[::-1]
            rz = z if is_from else z[::-1]
            rcum = np.r_[0.0, np.linalg.norm(np.diff(rxy, axis=0), axis=1).cumsum()]
            u = _tangent(rxy, rcum, min(2.0, rcum[-1] * 0.25))
            by_node[nid].append(dict(
                eid=eid, end=end, xy=rxy, z=rz, cum=rcum, length=float(rcum[-1]),
                hw=hw, cls=cls, paved=paved, ang=math.atan2(u[1], u[0]),
            ))

    trims = {e["id"]: [0.0, 0.0] for e in edges}
    junction_data = []
    curb_data = []
    junction_polys_m = []
    unpaved_skipped = 0
    fillet_count = 0
    nose_count = 0

    for nid in sorted(by_node):
        arms = sorted(by_node[nid], key=lambda a: a["ang"])
        paved_arms = [a for a in arms if a["paved"]]
        unpaved_arms = [a for a in arms if not a["paved"]]

        # Mixed paved-through + unpaved side track (e.g. Goniadzka x residential/dirt):
        # do NOT paint an asphalt stub into the dirt track! Just trim the dirt arm
        # back to the paved road edge cleanly.
        if len(paved_arms) == 2 and len(unpaved_arms) >= 1:
            u0 = _tangent(paved_arms[0]["xy"], paved_arms[0]["cum"], 1.0)
            u1 = _tangent(paved_arms[1]["xy"], paved_arms[1]["cum"], 1.0)
            dot = float(np.clip(np.dot(u0, u1), -1.0, 1.0))
            if dot < -0.7:
                paved_hw = max(paved_arms[0]["hw"], paved_arms[1]["hw"])
                for ua in unpaved_arms:
                    idx = 0 if ua["end"] == "from" else 1
                    trims[ua["eid"]][idx] = min(ua["length"] * 0.45, paved_hw + 0.1)
                unpaved_skipped += 1
                continue

        # Work on the active arms (if >=2 paved arms, build asphalt junction from paved arms
        # and trim any unpaved side arms cleanly to the paved edge!).
        active = paved_arms if len(paved_arms) >= 2 else arms
        if len(paved_arms) >= 2 and unpaved_arms:
            paved_hw = max(a["hw"] for a in paved_arms)
            for ua in unpaved_arms:
                idx = 0 if ua["end"] == "from" else 1
                trims[ua["eid"]][idx] = min(ua["length"] * 0.45, paved_hw + 0.25)

        n = len(active)
        if n < 2:
            continue

        # Reserve safe half-length per arm so adjacent junctions never consume the whole edge.
        max_len = [max(0.5, a["length"] * 0.495) for a in active]

        # If a short edge is shared by two junctions (e.g. 21.9 m connector w98071847),
        # keep a small positive remnant between trims while letting curved fillets meet smoothly.
        for i, a in enumerate(active):
            e = edge_geom[a["eid"]]["edge"]
            if degree[e["from"]] >= 3 and degree[e["to"]] >= 3:
                max_len[i] = max(0.5, min(max_len[i], a["length"] * 0.495 - 0.1))

        corners = []
        for k in range(n):
            k1 = (k + 1) % n
            corners.append(_solve_corner(active[k], active[k1], max_len[k], max_len[k1]))

        arm_trims = []
        for k in range(n):
            left_tau = corners[k]["tau_a"]
            right_tau = corners[(k - 1) % n]["tau_b"]
            d = max(left_tau, right_tau, min(S.JUNCTION_MIN_TRIM, max_len[k]))
            arm_trims.append(min(d, max_len[k]))

        # Assemble exact closed CCW junction polygon in metres:
        # arm k right->left cut edge -> gutter extension to corner k -> corner k arc -> gutter extension to arm k+1.
        poly_xy = []
        poly_z = []
        arm_endpoints = []
        for k, a in enumerate(active):
            d_k = arm_trims[k]
            pc, zc = _sample_polyline(a["xy"], a["z"], a["cum"], d_k)
            uk = _tangent(a["xy"], a["cum"], d_k)
            nk = _left_normal(uk)
            pr = pc - a["hw"] * nk
            pl = pc + a["hw"] * nk
            arm_endpoints.append((pr, pl, zc))
            # Right -> Left cut across arm k.
            poly_xy.append(pr)
            poly_z.append(zc)
            poly_xy.append(pl)
            poly_z.append(zc)
            # Follow left gutter backward/forward to corner k's start tangent point.
            c = corners[k]
            if d_k > c["tau_a"] + 0.35:
                trace = _arm_gutter_trace(a, +1, d_k, c["tau_a"])
                # trace goes from d_k toward tau_a -> keep intermediate points
                for pt in trace[1:-1]:
                    poly_xy.append(pt)
                    poly_z.append(zc)
            arc = c["arc"]
            # Elevation smoothly blended from arm k cut to arm k+1 cut along arc.
            a_next = active[(k + 1) % n]
            _, z_next = _sample_polyline(a_next["xy"], a_next["z"], a_next["cum"], arm_trims[(k + 1) % n])
            arc_lens = np.r_[0.0, np.linalg.norm(np.diff(arc, axis=0), axis=1).cumsum()]
            arc_total = max(arc_lens[-1], 1e-6)
            arc_z = zc + (z_next - zc) * (arc_lens / arc_total)
            for pt, hz in zip(arc, arc_z):
                poly_xy.append(pt)
                poly_z.append(float(hz))
            # Follow right gutter of arm k+1 from tau_b to arm_trims[k+1].
            if arm_trims[(k + 1) % n] > c["tau_b"] + 0.35:
                trace = _arm_gutter_trace(a_next, -1, c["tau_b"], arm_trims[(k + 1) % n])
                for pt in trace[1:-1]:
                    poly_xy.append(pt)
                    poly_z.append(float(z_next))

            # Build concrete curb ribbon for curved paved corners/noses.
            if c["curbed"] and all(a["paved"] for a in (active[k], a_next)) and arc_total >= 1.5:
                curb = _curb_ribbon(arc, arc_z, S.KERB_TOP_W)
                if curb is not None:
                    curb_data.append(curb)
            if c["kind"] == "fillet":
                fillet_count += 1
            elif c["kind"] == "nose":
                nose_count += 1

        # Store final arm trims for edge slicing.
        for k, a in enumerate(active):
            idx = 0 if a["end"] == "from" else 1
            trims[a["eid"]][idx] = max(trims[a["eid"]][idx], arm_trims[k])

        poly_xy = np.asarray(poly_xy, dtype=float)
        poly_z = np.asarray(poly_z, dtype=float)

        # Build union with tiny arm stubs only if polygon self-intersects on ultra-short edges.
        raw_poly = Polygon(poly_xy)
        if not raw_poly.is_valid:
            raw_poly = raw_poly.buffer(0)
        if raw_poly.geom_type != "Polygon" or raw_poly.area < 0.5:
            # Fallback to union of exact trimmed arm strips on degenerate nodes (e.g. 0.4 m edge).
            strips = []
            for k, a in enumerate(active):
                d_k = max(2.0, arm_trims[k])
                p0, _ = _sample_polyline(a["xy"], a["z"], a["cum"], 0.0)
                p1, _ = _sample_polyline(a["xy"], a["z"], a["cum"], min(d_k, a["length"]))
                u0 = _tangent(a["xy"], a["cum"], 0.0)
                u1 = _tangent(a["xy"], a["cum"], min(d_k, a["length"]))
                n0, n1 = _left_normal(u0) * a["hw"], _left_normal(u1) * a["hw"]
                strips.append(Polygon([p0 - n0, p1 - n1, p1 + n1, p0 + n0]).buffer(0))
            raw_poly = union_all(strips).buffer(1.0, quad_segs=4).buffer(-1.0, quad_segs=4)
            if raw_poly.geom_type != "Polygon":
                raw_poly = max(raw_poly.geoms, key=lambda g: g.area)

        raw_poly = orient(raw_poly, sign=1.0)
        cm_poly = set_precision(
            Polygon(
                [(round(x * 100), round(y * 100)) for x, y in raw_poly.exterior.coords[:-1]],
                [[(round(x * 100), round(y * 100)) for x, y in ring.coords[:-1]] for ring in raw_poly.interiors],
            ),
            grid_size=1,
        )
        if cm_poly.geom_type != "Polygon":
            cm_poly = max((g for g in getattr(cm_poly, "geoms", [cm_poly]) if g.geom_type == "Polygon"), key=lambda g: g.area)
        cm_poly = orient(cm_poly, sign=1.0)
        if not cm_poly.is_valid or cm_poly.area < 50:
            continue

        rings = []
        for ring in (cm_poly.exterior, *cm_poly.interiors):
            rc = list(ring.coords)[:-1]
            # Interpolate elevation smoothly from polygon source vertices / arm end frames.
            rz = []
            for ex, ey in rc:
                p = np.array([ex * 0.01, ey * 0.01])
                dists = np.sum((poly_xy - p) ** 2, axis=1)
                idx = int(np.argmin(dists))
                rz.append(int(round(poly_z[idx] * 100)))
            rings.append((rc, rz))
        junction_data.append((nid, cm_poly, rings))
        junction_polys_m.append(raw_poly)

    return dict(
        trims=trims,
        junctions=junction_data,
        curbs=curb_data,
        junction_polys_m=junction_polys_m,
        stats=dict(
            junctions=len(junction_data),
            curbs=len(curb_data),
            fillets=fillet_count,
            noses=nose_count,
            unpaved_skipped=unpaved_skipped,
        ),
    )


def pack_contours(junction_data) -> bytearray:
    data = bytearray(struct.pack("<H", len(junction_data)))
    for _, _, rings in junction_data:
        data.extend(struct.pack("<H", len(rings)))
        for coords, heights in rings:
            data.extend(struct.pack("<H", len(coords)))
            for (ex, ey), hz in zip(coords, heights):
                data.extend(struct.pack("<iiH", int(ex), int(ey), int(max(0, min(65535, hz)))))
    return data


def pack_curbs(curb_data) -> bytearray:
    data = bytearray(struct.pack("<H", len(curb_data)))
    for coords, heights in curb_data:
        data.extend(struct.pack("<HH", 1, len(coords)))
        for (ex, ey), hz in zip(coords, heights):
            data.extend(struct.pack("<iiH", int(ex), int(ey), int(max(0, min(65535, hz)))))
    return data


def build_island_curbs(lines, stations, paved_union=None):
    """Build concrete curb rings around compact enclosed traffic islands.

    When paved_union is supplied, cut the island directly from the road/junction
    footprint so it sits flush with curved inlets without overlapping asphalt.
    Rings are oriented CCW (exterior CCW, interior hole CW) for clean outward normals.
    """
    from scipy.spatial import cKDTree
    from shapely.ops import polygonize

    rings = []
    areas = []
    tree = cKDTree(stations[:, :2])
    kerb_w = S.KERB_TOP_W
    kerb_h = int(round(S.KERB_HEIGHT * 100))
    for loop in polygonize(lines):
        if loop.area > 1500:
            continue
        if paved_union is not None:
            shape = loop.difference(paved_union).buffer(-0.02, join_style="mitre")
            shape = shape.buffer(-0.45, join_style="round", quad_segs=6).buffer(0.45, join_style="round", quad_segs=6)
            shape = shape.simplify(0.06)
        else:
            shape = loop.buffer(-5.4).buffer(1.0, quad_segs=3).simplify(0.08)
        if shape.geom_type != "Polygon" or shape.area < 5 or shape.interiors:
            continue
        inside = shape.buffer(-kerb_w, join_style="mitre")
        if inside.is_empty or inside.geom_type != "Polygon":
            continue
        ring = set_precision(shape.difference(inside), 0.01)
        if ring.geom_type != "Polygon" or len(ring.interiors) != 1:
            continue
        ring = orient(ring, sign=1.0)
        data = bytearray(struct.pack("<H", 2))
        for boundary in (ring.exterior, *ring.interiors):
            coords = np.array(boundary.coords)[:-1]
            distance, idx = tree.query(coords, k=4)
            weights = 1 / np.maximum(distance, 0.01)
            heights = (stations[idx, 2] * weights).sum(axis=1) / weights.sum(axis=1)
            data.extend(struct.pack("<H", len(coords)))
            for (x, z), h in zip(coords, heights):
                data.extend(struct.pack("<iiH", round(x * 100), round(z * 100), round(h) + kerb_h))
        rings.append(data)
        areas.append(float(shape.area))
        print(f"island_area_m2={shape.area:.2f} center={shape.centroid}")
    return struct.pack("<H", len(rings)) + b"".join(rings), areas
