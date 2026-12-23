"""Vertical signs from OSM `traffic_sign` tags, roundabout signing and the sign audit of the start route (v3.4).

Rules (rozporządzenie w sprawie szczegółowych warunków technicznych dla znaków i sygnałów drogowych, Dz.U. 2019
poz. 2311 = [ZNAKI-Z1], Załącznik 1: A-D in parts 2-5, the direction signs E in part 6 (s. 256-321) and rys. 9.5.x;
the numbers used for E boards are in sign_norms.py with their table / point, ADR 0236):
  osm          node `traffic_sign=PL:<code>[;PL:<code>]` (values like `PL:B-33[40]`, `PL:A-7,B-33[50]`,
               `PL:B-1`), facing from `direction` / `traffic_sign:direction` (`forward` / `backward` along the nearest
               chain, or degrees clockwise from north = the direction the traffic travels); `highway=give_way` / `stop`
               nodes - with or without a `direction`, also at equal arm ranks - get A-7 / B-20 unless the junction
               rule already signed that junction (roundabout entries, signed minor arms); `hgv=no` nodes get B-5.
               Codes without a face of our own are reported (`unknown`), never invented.
  roundabout   every entry: A-7 + C-12 (junction_signs, unchanged) and C-9 on the splitter island when the entry is
               a separate one-way carriageway; every exit to a public road: an E-2a style board facing the ring
               traffic with the destinations of the exit (OSM `destination`, else route shields + street name).
  diagram      on GP/G entries of roundabouts with a ring radius >= 18 m (Putry, Bieżeństwa): an E-1 style
               diagram board ("tablica przeddrogowskazowa") 80 m before the ring: the ring with every arm at its
               real bearing, destinations at the arm ends.
  audit        route_signs in streetscape_qa.json: every sign within 12 m of the start route, by route chainage,
               and route_checks: roundabout entries on the route without A-7 / C-12, chains on the route with a
               limit != 50 km/h without a B-33 within 80 m after the junction.
Board colours follow the existing generator (green with red route shields where a national road number is signed,
white with black text for local destinations); our own schematic drawing, not the official typeface.
ADR 0236: an E-1 by rule is dropped where an authored `sign_gantry` stands on the same approach (the photos show the
portal, not a second board on posts beside it); the boards by rule keep their stations (80 m <= the 100 m of pkt
6.3.1.4 "bliżej, jeżeli wymagają tego warunki lokalne"; exit boards within the 50 m of pkt 6.3.2.2).
"""

from __future__ import annotations

import math
import re

import numpy as np

from roads import standards as S
from roads.network import RURAL

from . import brand_filter as BF
from . import built_up as BU
from . import furniture as FU
from . import sign_norms as SN
from . import signs as SG

CODE_RE = re.compile(r"([A-GPT]-\d+[a-z]?)(?:\[([^\]]+)\])?")
SIGN_PART_RE = re.compile(r"(?:\[[^\[\]]*\]|[^;,])+")   # keep separators inside a bracketed value
DIAGRAM_BEFORE_M = 80.0         # WORKING_VALUE (urban GP/G approach); pkt 6.3.1.4: 100 m in towns or nearer
GANTRY_REPLACES_DIAGRAM_M = 40.0   # an authored portal / cantilever this near replaces the E-1 by rule (ADR 0236)
EXIT_BOARD_AFTER_M = 7.0        # board on the exit, metres after the ring edge, WORKING_VALUE
MIN_RING_R_DIAGRAM = 18.0
DIAGRAM_MIN_M = 40.0            # shorter approach chains (split by nodes) carry the board at L - 10 m, >= 40 m


VALUE_CODES = {"B-33": "maxspeed", "B-18": "maxweight", "B-16": "maxheight"}   # code -> OSM tag of the node that carries its value
VALUE_UNITS = {"B-33": "km/h", "B-18": "t", "B-16": "m"}


def _val_code(code, val):
    m = re.fullmatch(r"\s*(\d+(?:[.,]\d+)?)\s*(t|m|km/h)?\s*", str(val or ""))
    if not m or m.group(2) not in (None, VALUE_UNITS[code]):
        return None
    v = float(m.group(1).replace(",", "."))
    if not math.isfinite(v) or v <= 0:
        return None
    return f"{code}_{int(v) if v.is_integer() else v}"


def parse_traffic_sign(v, tags=None):
    """'PL:B-33[40];PL:A-7' / 'PL:A-7,B-33[50]' -> ['B-33_40', 'A-7'] (only PL: or bare codes).
    ADR 0279 P1 (D25): the value of B-33 / B-18 comes from the brackets or else from the node tag (`maxspeed` /
    `maxweight`, OSM wiki Key:traffic_sign); the generic `traffic_sign=maxspeed` + `maxspeed=<n>` is a B-33;
    `traffic_sign=city_limit` (OSM: start of the built-up area) is a D-42 for the mapped direction. A code that needs a
    value and has none stays bare (`B-33`, `B-18`) - reported as unknown, never invented: Z1 pkt 3.2.19 "Na znaku
    podaje się wartość" (a B-18 without its number does not exist)."""
    out = []
    if not v:
        return out
    tags = tags or {}
    if str(v).strip() == "maxspeed":
        c = _val_code("B-33", tags.get("maxspeed"))
        return [c or "B-33"]
    if str(v).strip() == "city_limit":
        return ["D-42"]
    for part in SIGN_PART_RE.findall(v):
        part = part.strip()
        if ":" in part:
            cc, part = part.split(":", 1)
            if cc.strip().upper() != "PL":
                continue
        m = CODE_RE.fullmatch(part.strip())
        if not m:
            continue
        code, val = m.group(1), m.group(2)
        if code in VALUE_CODES:
            out.append(_val_code(code, val if val else tags.get(VALUE_CODES[code])) or code)
        else:
            out.append(code)
    return out


def _bearing_dir(deg):
    a = math.radians(float(deg))
    return np.array([math.sin(a), math.cos(a)])


GIVE_WAY_MAX_LAT_M = 1.5       # OSM give_way/stop nodes lie on the road centreline; wider skips path / missing / offset ways
GIVE_WAY_MIN_JUNC_M = 2.0      # below this distance to a junction centre, direction inferred from the junction is noise
GIVE_WAY_MAX_JUNC_M = 30.0     # beyond this distance, a no-direction give_way/stop is not clearly bound to a junction
GIVE_WAY_JUNC_RATIO = 2.0      # nearest junction must be >= 2x nearer than the second nearest when direction is missing
GIVE_WAY_JUNC_ALIGN = 0.7      # |cos| between road tangent and vector toward the nearest junction
DUP_SIGN_DIST_M = 25.0         # radius for duplicate A-7 / B-20 check on the same approach
DUP_SIGN_COS_ANGLE = math.cos(math.radians(40.0))  # only skip when facing roughly the same direction (< 40 deg)


def _nearest_centreline_chain(net, p, maxd=15.0):
    """Chain within maxd of p whose centreline is closest to p (smallest |lat|)."""
    best = None
    for c in net.chains:
        lo, hi = c.line.p.min(0) - maxd, c.line.p.max(0) + maxd
        if not (lo[0] <= p[0] <= hi[0] and lo[1] <= p[1] <= hi[1]):
            continue
        s, lat = c.line.project(np.asarray(p, float))
        d = abs(lat) - float(c.hw_at(s))
        if d < maxd and (best is None or abs(lat) < abs(best[3])):
            best = (d, c, s, lat)
    return best


def _on_other_carriageway(net, self_chain, p, pad=0.05):
    """True when p falls inside the carriageway ribbon of any chain other than self_chain."""
    for c_o in net.chains:
        if c_o is self_chain:
            continue
        hw_max = float(np.max(c_o.hw)) + pad
        lo, hi = c_o.line.p.min(0) - hw_max, c_o.line.p.max(0) + hw_max
        if not (lo[0] <= p[0] <= hi[0] and lo[1] <= p[1] <= hi[1]):
            continue
        s_o, lat_o = c_o.line.project(p)
        if 0.0 <= s_o <= c_o.length and abs(lat_o) < float(c_o.hw_at(s_o)) + pad:
            return True
    return False


def _face_from_yaw(yaw):
    return np.array([-math.sin(float(yaw)), math.cos(float(yaw))], float)


def osm_signs(pl, net, src, origin, juncs, report, codes):
    """Signs mapped in OSM (nodes). Returns nothing; report["osm_signs"] = counts."""
    rep = {
        "placed": {}, "unknown": {},
        "skipped_far": 0, "skipped_uncertain": 0, "skipped_carriageway": 0,
        "give_way_stop": 0, "hgv_no": 0, "dup_skipped": 0,
    }
    centres = [j.center if j.center is not None else np.mean([net.nodes[n]["xy"] for n in j.nodes], axis=0)
               for j in juncs]
    for nd in src["osm"]["nodes"]:
        t = nd["tags"]
        hw = t.get("highway")
        is_gw = hw in ("give_way", "stop")
        q = np.asarray(nd["geometry"]["coordinates"], float) - origin
        plates = parse_traffic_sign(t.get("traffic_sign"), t)
        if not plates and is_gw:
            # A-7 / B-20 also without a `direction` tag and at equal arm ranks (GR-STOP) - but not where
            # junction_signs already placed one (roundabout entries, signed minor arms).
            signed = any(np.hypot(*(q - c)) < 25.0
                         and (j.roundabout or j.signalized or getattr(j, "minor_signs", None))
                         for j, c in zip(juncs, centres))
            if signed:
                continue                  # junction_signs already signs it (A-7 / B-20 on the minor arm)
            plates = ["A-7" if hw == "give_way" else "B-20"]
            rep["give_way_stop"] += 1
        if t.get("hgv") == "no" and "B-5" not in plates:
            # restriction node: B-5 (OSM source:maxgvweightrating:hgv=PL:sign_B-5) - also stacked on a
            # give_way/stop node carrying both tags (helium B4). The "dostawa" supplementary plate from
            # maxgvweightrating:hgv:conditional has no face in the generator yet - reported, UNVERIFIED.
            plates = plates + ["B-5"]
            rep["hgv_no"] += 1
        if not plates:
            continue
        known = [c for c in plates if SG.is_known(c)]
        for c in plates:
            if c not in known:
                rep["unknown"][c] = rep["unknown"].get(c, 0) + 1
                if c in VALUE_CODES:          # ADR 0279: a sign whose number is not in the data is not built
                    rep.setdefault("needs_value", []).append({"osm_node": nd["osm_node"], "code": c,
                                                              "tag": VALUE_CODES[c]})
        if not known:
            continue
        if is_gw:
            # Pick the chain whose centreline passes through the node (smallest |lat|), never snapping
            # a missing service driveway, path or shifted link onto an adjacent road by rank.
            hit = _nearest_centreline_chain(net, q, 15.0)
            if not hit:
                rep["skipped_far"] += 1
                continue
            if abs(hit[3]) > GIVE_WAY_MAX_LAT_M:
                rep["skipped_uncertain"] += 1
                continue
        else:
            hit = FU.nearest_chain(net, q, 15.0)
            if not hit:
                rep["skipped_far"] += 1
                continue
        _, c, s, lat = hit
        tang, _ = c.line.frame(s)
        sec = c.section(float(np.clip(s, 0.5, c.length - 0.5)), net.sec_list)
        c_dirn = int(c.dirn[c.idx(s)])
        # Chain construction and oneway=-1 normalization can each reverse the OSM way
        # (same rule as furniture.speed_signs).
        rev_arr = (c.meta or {}).get("rev")
        reversed_way = (bool(rev_arr[c.idx(s)]) if rev_arr is not None else False) != bool(
            getattr(sec, "source_reversed", False)
        )
        d = t.get("traffic_sign:direction") or t.get("direction")
        ds = str(d) if d is not None else ""
        both_fb = "forward" in ds and "backward" in ds
        if both_fb:
            if c_dirn != 0:
                travel = tang * c_dirn
                d = None                       # oneway resolves forward;backward cleanly
            else:
                d = "forward"                  # both faces exist in OSM; forward one is placed (rest UNVERIFIED)
        if d in ("forward", "backward"):
            travel = tang * (1 if (d == "forward") != reversed_way else -1)
            if is_gw and c_dirn != 0 and float(np.dot(travel, tang * c_dirn)) < 0:
                rep["skipped_uncertain"] += 1
                continue                       # direction conflicts with oneway: do not place facing wrong way
        elif d is not None and re.fullmatch(r"-?\d+(\.\d+)?", str(d)):
            travel = _bearing_dir(d)
            if is_gw and c_dirn != 0 and float(np.dot(travel, tang * c_dirn)) < 0:
                rep["skipped_uncertain"] += 1
                continue
        elif both_fb and c_dirn != 0:
            pass                               # travel already set to tang * c_dirn above
        elif is_gw:
            if c_dirn != 0:
                travel = tang * c_dirn         # oneway road uniquely determines approach direction
            elif centres:
                # Two-way road without direction: accept only when one junction lies unambiguously ahead
                # along the road axis (2..30 m, >= 2x nearer than the 2nd junction, |cos| >= 0.7).
                jd = sorted(((float(np.hypot(*(q - cc))), cc) for cc in centres), key=lambda x: x[0])
                d0, near = jd[0]
                d1 = jd[1][0] if len(jd) > 1 else math.inf
                vj = near - q
                align = abs(float(np.dot(vj, tang))) / d0 if d0 > 1e-6 else 0.0
                if not (GIVE_WAY_MIN_JUNC_M <= d0 <= GIVE_WAY_MAX_JUNC_M) or d1 < GIVE_WAY_JUNC_RATIO * d0 or align < GIVE_WAY_JUNC_ALIGN:
                    rep["skipped_uncertain"] += 1
                    continue
                travel = tang if float(np.dot(vj, tang)) >= 0 else -tang
            else:
                rep["skipped_uncertain"] += 1
                continue
        else:                                  # no direction (non-give_way): right-hand traffic on mapped side
            travel = tang if lat < 0 else -tang
        dn = 1 if np.dot(travel, tang) >= 0 else -1
        side_sgn = -1.0 * dn                    # right of travel
        kind, h, w, ext = FU.side_surface_offset(c, "R" if dn > 0 else "L", s)
        off = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if kind != RURAL else ext + 0.5)
        p = c.line.offset_point(s, side_sgn * off)
        if hasattr(pl, "priority") and any(cd in ("A-7", "B-20") for cd in known):
            site = pl.priority.find(pl, c, s, dn, f"osm:node/{nd['osm_node']}")
            if site is None:
                rep["skipped_carriageway"] += 1
                continue
            p, face, w, s = site
            travel = -face
        elif is_gw and _on_other_carriageway(net, c, p):
            rep["skipped_carriageway"] += 1
            continue
        # No second A-7 / B-20 within 25 m facing roughly the same approach (< 40 deg); opposite or
        # perpendicular approaches at the same junction keep their own signs.
        if any(cd in ("A-7", "B-20") for cd in known):
            face = -travel
            face_n = float(np.hypot(*face))
            face_u = face / face_n if face_n > 1e-6 else face
            dup = any(
                it["p"] in ("plate_A-7", "plate_B-20")
                and np.hypot(it["e"] - p[0], it["n"] - p[1]) <= DUP_SIGN_DIST_M
                and float(np.dot(face_u, _face_from_yaw(it["yaw"]))) >= DUP_SIGN_COS_ANGLE
                for it in pl.items
            )
            if dup:
                rep["dup_skipped"] += 1
                continue
        if pl.near("sign", p, 1.5):
            continue
        road_cls = sec.cls
        for cd in FU.sign_assembly(pl, p, -travel, known, f"osm:node/{nd['osm_node']}", sidewalk=w > 0.5, road_cls=road_cls):
            codes.add(cd)
            rep["placed"][cd] = rep["placed"].get(cd, 0) + 1
        pl.pts.setdefault("sign", []).append((p[0], p[1]))
        if known == ["D-42"] and str(t.get("traffic_sign", "")).strip() == "city_limit" and d in ("forward", "backward") \
                and c_dirn == 0:
            # Z1 pkt 5.2.49: D-43 on the right of the opposite direction, in the same cross-section as the D-42
            kind2, _h2, w2, ext2 = FU.side_surface_offset(c, "L" if dn > 0 else "R", s)
            off2 = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if kind2 != RURAL else ext2 + 0.5)
            p2 = c.line.offset_point(s, -side_sgn * off2)
            if not pl.near("sign", p2, 1.5):
                for cd in FU.sign_assembly(pl, p2, travel, ["D-43"], f"osm:node/{nd['osm_node']}:D-43", sidewalk=w2 > 0.5, road_cls=road_cls):
                    codes.add(cd)
                    rep["placed"][cd] = rep["placed"].get(cd, 0) + 1
                pl.pts.setdefault("sign", []).append((p2[0], p2[1]))
    report["osm_signs"] = rep
    BU.rule_signs(pl, net, src, origin, juncs, report, codes)       # ADR 0279 P1: D-42 / D-43 by rule


def _attrs_at(net, graph_attrs, c, s):
    sec = c.section(float(np.clip(s, 0.5, c.length - 0.5)), net.sec_list)
    return graph_attrs.get(sec.edge_id, {})


# Destinations dropped by the brand filter during this run (reported by the caller / tests; empty for the current regions).
BRANDED_DESTINATIONS: list[str] = []


def _arm_label(net, graph_attrs, arm):
    """(destinations, route refs, street name) of the road leaving through this arm."""
    a = _attrs_at(net, graph_attrs, arm.chain, float(arm.s(min(8.0, arm.L / 2))))
    dest = (a.get("destination") or {}).get("v") or ""
    name = (a.get("name") or {}).get("v") or ""
    refs = SG.direction_refs(a)
    dests = [x.strip() for x in dest.split(";") if x.strip()]
    dests, dropped = BF.neutral_destinations(dests)       # no brand / company on a board (BRAND-SWEEP-S20 #6)
    for x in dropped:
        BRANDED_DESTINATIONS.append(x)
    return dests, refs, name


SHORT = {"Aleja Tysiąclecia Państwa Polskiego": "Al. Tysiąclecia", "Generała Władysława Andersa": "Andersa",
         "Generała Stanisława Maczka": "Maczka"}


def _short(name):
    if name in SHORT:
        return SHORT[name]
    for p in ("Generała ", "Rondo "):
        if name.startswith(p):
            name = name[len(p):]
    return name


def _ring_fit(net, j):
    """(centre, radius) of the ring through junction j (see _ring_radius)."""
    pts = [c.line.p for c in net.chains if c.roundabout and np.min(np.hypot(*(c.line.p - j.center).T)) < 60.0]
    P = np.concatenate(pts)
    A = np.column_stack([2 * P[:, 0], 2 * P[:, 1], np.ones(len(P))])
    (cx, cy, c0), *_ = np.linalg.lstsq(A, (P ** 2).sum(1), rcond=None)
    return np.array([cx, cy]), float(math.sqrt(max(c0 + cx * cx + cy * cy, 0.0)))


def _ring_arms(net, juncs, j):
    """Non-ring arms of every junction node on the same ring as j."""
    c, r = _ring_fit(net, j)
    out = []
    for k in juncs:
        if k.roundabout and k.center is not None and abs(np.hypot(*(k.center - c)) - r) < 15.0:
            out += [a for a in k.arms if not a.is_ring()]
    return out


def _ring_radius(net, j):
    """Radius of the ring through this junction: algebraic circle fit of every roundabout chain within 60 m (a ring
    is split into one junction per entry / exit node, so the junction centre is a node on the ring, not its centre)."""
    if j.center is None or not any(a.is_ring() for a in j.arms):
        return 0.0
    pts = [c.line.p for c in net.chains if c.roundabout and np.min(np.hypot(*(c.line.p - j.center).T)) < 60.0]
    if not pts:
        return 0.0
    P = np.concatenate(pts)
    A = np.column_stack([2 * P[:, 0], 2 * P[:, 1], np.ones(len(P))])
    b = (P ** 2).sum(1)
    (cx, cy, c0), *_ = np.linalg.lstsq(A, b, rcond=None)
    return float(math.sqrt(max(c0 + cx * cx + cy * cy, 0.0)))


def _barriers(src, origin):
    """BDOT10k noise barriers (OT_OIKM_L) as one geometry: boards never stand behind them (invisible from the road)."""
    import shapely
    from shapely.geometry import LineString
    ls = [LineString(np.asarray(f["geometry"]["coordinates"], float) - origin) for f in src["bdot10k"].get("OT_OIKM_L", [])]
    g = shapely.union_all(ls) if ls else None
    if g is not None:
        shapely.prepare(g)
    return g


def _in_front_of_barrier(edge, p, barriers, clearance=0.6):
    """p moved toward the carriageway edge point `edge` when a noise barrier crosses the sight line edge -> p."""
    if barriers is None:
        return p, False
    from shapely.geometry import LineString, Point
    seg = LineString([tuple(edge), tuple(p)])
    if not barriers.intersects(seg):
        return p, False
    hit = barriers.intersection(seg)
    dmin = min(Point(edge).distance(g) for g in getattr(hit, "geoms", [hit]))
    v = np.asarray(p, float) - np.asarray(edge, float)
    L = float(np.hypot(*v))
    return np.asarray(edge, float) + v / max(L, 1e-9) * max(0.5, dmin - clearance), True


def _merge_link_boards(pl, net, graph_attrs, report):
    """B-136: a closed driveway splits a chain, but creates no public route choice."""
    faces = {i["src"]: i["p"] for i in pl.items if i["p"].startswith("board_E-2_")
             and i.get("src", "").startswith("rule:destination:")}
    if len(faces) < 2:
        return

    arms = {}
    incoming, outgoing = {}, {}
    for c in net.chains:
        for node, edge in ((c.node_a, c.edges[0][0]), (c.node_b, c.edges[-1][0])):
            attrs = graph_attrs.get(edge, {})
            if (attrs.get("access") or {}).get("v") != "no":
                arms[node] = arms.get(node, 0) + 1
        src = f"rule:destination:{c.id}"
        if src not in faces:
            continue
        if (c.dirn > 0).all():
            start, end = c.node_a, c.node_b
        elif (c.dirn < 0).all():
            start, end = c.node_b, c.node_a
        else:
            continue
        # A chain can span several ways. Only match the signed way across the split.
        ways = {edge.partition(":")[0] for edge, _ in c.edges}
        if len(ways) != 1 or start == end:
            continue
        key = (ways.pop(), faces[src])
        incoming[end, key] = src
        outgoing[start, key] = src

    gone = set()
    for node, key in incoming.keys() & outgoing.keys():
        if arms.get(node) == 2 and not net.nodes[node]["boundary"]:
            gone.add(outgoing[node, key])
    if gone:
        # Same face still used upstream. Remove only the downstream instance and post.
        pl.items[:] = [i for i in pl.items if i.get("src") not in gone]
        report["direction_boards"] -= len(gone)


def roundabout_signs(pl, net, juncs, graph_attrs, report, codes, boards, src=None, origin=None):
    _merge_link_boards(pl, net, graph_attrs, report)
    rep = {"c9_islands": 0, "exit_boards": 0, "diagrams": 0, "diagram_at": [], "moved_before_barrier": 0}
    rep["_barriers"] = _barriers(src, origin) if src is not None else None
    for j in juncs:
        if not j.roundabout:
            continue
        arms = [a for a in j.arms if not a.is_ring()]
        radius = _ring_radius(net, j)
        for a in arms:
            dn = a.inbound_dirn()
            cls = a.cls(net.sec_list)
            if cls in ("D",) or a.L < 12:
                continue
            if dn > 0:
                rep.setdefault("entries", []).append({"junction": str(j.id), "cls": cls, "ring_r_m": round(radius, 1),
                                                      "arm_m": round(float(a.L), 1)})
                # C-9 on the splitter island = left of the inbound carriageway, near the entry
                d = 4.0
                if d < a.L - 2 and not a.chain.bridge[a.chain.idx(float(a.s(d)))]:
                    p = a.gutter(d, -1, extra=0.6)
                    if not pl.near("sign", p, 1.5):
                        for cd in FU.sign_assembly(pl, p, a.direction(d), ["C-9"], f"rule:roundabout_island:{j.id}",
                                                   road_cls=cls):
                            codes.add(cd)
                        pl.pts.setdefault("sign", []).append((p[0], p[1]))
                        rep["c9_islands"] += 1
                # E-1 diagram on major approaches of large roundabouts
                has_e1 = False
                if cls in ("GP", "G") and radius >= MIN_RING_R_DIAGRAM and a.L > DIAGRAM_MIN_M + 10:
                    has_e1 = bool(_diagram(pl, net, graph_attrs, j, a, _ring_arms(net, juncs, j), boards, rep))
                if src is not None:
                    _a8(pl, net, j, a, has_e1, BU.zone_for(net, src, origin), rep, codes)
            elif dn < 0 or dn == 0:
                if dn == 0 and src is not None:        # two-way arm = an entry too (junction_signs: A-7 + C-12)
                    _a8(pl, net, j, a, False, BU.zone_for(net, src, origin), rep, codes)
                dests, refs, name = _arm_label(net, graph_attrs, a)
                lines = dests[:2] if dests else ([_short(name)] if name else [])
                if not lines or cls in ("D", "L") and not dests:
                    continue
                d = EXIT_BOARD_AFTER_M
                if d > a.L - 2 or a.chain.bridge[a.chain.idx(float(a.s(d)))]:
                    continue
                # right side of the outbound traffic = left of the outward direction is wrong: outward IS the travel
                kind, h, w, ext = FU.side_surface_offset(a.chain, "R" if a.end == "a" else "L", float(a.s(d)))
                key = f"E-2a_{FU._h(';'.join(lines) + ','.join(refs)) % 100000:05d}"
                new_board = None
                if key in boards:
                    wm, hm, _ = boards[key]
                else:
                    im, wm, hm = SG.direction_board(lines, refs, green=bool(refs))
                    new_board = (round(wm, 3), round(hm, 3), im)
                # the board edge keeps >= 0.50 m from the carriageway edge (pkt 1.5.3 [ZNAKI-Z1])
                clear = max(1.0, wm / 2 + SN.LATERAL_MIN_M)
                off = S.KERB_TOP_W + clear if kind != RURAL else ext + clear
                p, mv = _in_front_of_barrier(a.gutter(d, -1, extra=0.0), a.gutter(d, -1, extra=off), rep["_barriers"])
                rep["moved_before_barrier"] += int(mv)
                if pl.near("sign", p, 2.0):
                    continue
                if new_board:
                    boards[key] = new_board
                wm, hm, _ = boards[key]
                face = -a.direction(d)                     # readable by the ring traffic approaching the exit
                board_src = f"rule:roundabout_exit:{j.id}"
                z = pl.add("sign_post", p, FU.yaw_of(face), sz=S.SIGN_H_MIN + hm, src=board_src)
                tilt_xy, post_wear, plate_wear = FU.sign_wear_params(p, board_src, road_cls=cls, sidewalk=w > 0.5,
                                                                     allow_u=False)
                pl.items[-1]["tilt"] = tilt_xy
                pl.items[-1]["wear"] = post_wear
                pl.add(f"board_{key}", p, FU.yaw_of(face), z=z + S.SIGN_H_MIN + hm / 2, src=board_src)
                pl.items[-1]["tilt"] = tilt_xy
                pl.items[-1]["pivot_dy"] = round(S.SIGN_H_MIN + hm / 2, 3)
                pl.items[-1]["wear"] = plate_wear
                pl.pts.setdefault("sign", []).append((p[0], p[1]))
                rep["exit_boards"] += 1
    rep.pop("_barriers", None)
    report["roundabout_signs"] = rep


def _diagram(pl, net, graph_attrs, j, entry, arms, boards, rep):
    """E-1 style board before the entry `entry`: arms by bearing relative to the approach (bottom of the board)."""
    approach = -entry.direction(0.0)                   # travel direction toward the ring
    base = math.atan2(approach[1], approach[0])
    seen, items = set(), []
    for a in arms:
        o = a.direction(0.0)
        ang = math.degrees(math.atan2(o[1], o[0]) - base)
        ang = (ang + 180.0) % 360.0 - 180.0             # 0 = straight on, + = left (counter-clockwise)
        dests, refs, name = _arm_label(net, graph_attrs, a)
        if a.inbound_dirn() > 0 and not dests:
            continue                                  # entry carriageway of a pair: the exit arm carries the label
        k = round(ang / 20.0)
        if k in seen:
            continue
        seen.add(k)
        lab = dests[:2] if dests else ([_short(name)] if name else [])
        if abs(ang) > 160 or not lab:
            continue                                  # the approach itself (U-turn) is not signed
        items.append((ang, lab, refs))
    if len(items) < 2:
        return
    key = f"E-1_{FU._h(str(j.id) + str(entry.key)) % 100000:05d}"
    im, wm, hm = SG.roundabout_diagram(sorted(items))
    boards[key] = (round(wm, 3), round(hm, 3), im)
    d = min(DIAGRAM_BEFORE_M, entry.L - 10.0)
    s = float(entry.s(d))
    if entry.chain.bridge[entry.chain.idx(s)]:
        return
    kind, h, w, ext = FU.side_surface_offset(entry.chain, "L" if entry.end == "a" else "R", s)
    off = S.KERB_TOP_W + 1.2 if kind != RURAL else ext + 1.2
    p = entry.gutter(d, +1, extra=off + wm * 0.5)        # right of the inbound traffic
    p, mv = _in_front_of_barrier(entry.gutter(d, +1, extra=0.0), p, rep["_barriers"])
    rep["moved_before_barrier"] += int(mv)
    if pl.near("sign", p, 3.0):
        return
    face = entry.direction(d)                         # toward the approaching driver
    right = np.array([face[1], -face[0]])
    src = f"rule:roundabout_diagram:{j.id}"
    zs = []
    for sx in (-0.35, 0.35):
        zs.append(pl.add("sign_post", p + right * sx * wm, FU.yaw_of(face), sz=S.SIGN_H_MIN + hm, src=src))
    pl.add(f"board_{key}", p, FU.yaw_of(face), z=min(zs) + S.SIGN_H_MIN + hm / 2, src=src)
    pl.pts.setdefault("sign", []).append((p[0], p[1]))
    rep["diagrams"] += 1
    rep["diagram_at"].append([round(float(p[0]), 1), round(float(p[1]), 1)])
    return True


def _a8(pl, net, j, entry, has_e1, zone, rep, codes):
    """ADR 0279 P1: A-8 "skrzyżowanie o ruchu okrężnym" before a roundabout entry (also the compact roundabout of
    roads.compact_roundabout) - rule of Dz.U. 2026 poz. 132 (pkt 2.2.9), distance pkt 2.1.2; see built_up.needs_a8."""
    c = entry.chain
    trim = c.t_a if entry.end == "a" else c.t_b
    s0 = float(entry.s(min(trim + 5.0, entry.L)))
    sec = c.section(s0, net.sec_list)
    bu = zone.at(c, s0)                              # ADR 0279 D33: D-42..D-43, not the kerb
    need, why = BU.needs_a8(bu, sec, has_e1)
    out = rep.setdefault("a8", [])
    item = {"junction": str(j.id), "entry": str(c.id), "why": why, "placed": False}
    out.append(item)
    if not need:
        return
    v = BU.legal_speed(sec, bu)
    dist = BU.a8_distance_m(v)
    d = trim + dist
    lim = entry.L - 5.0
    if d > lim:
        if v > BU.FAST_KMH or lim - trim < 30.0:
            item["why"] += f"; dropped: approach {entry.L - trim:.0f} m < {dist:.0f} m"
            return
        d = lim
    s = float(entry.s(d))
    if c.bridge[c.idx(s)]:
        item["why"] += "; dropped: on a bridge"
        return
    dn = -1 if entry.end == "a" else 1              # inbound travel along s
    tang, _ = c.line.frame(s)
    kind, _h, w, ext = FU.side_surface_offset(c, "R" if dn > 0 else "L", s)
    off = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if kind != RURAL else ext + 0.5)
    p = c.line.offset_point(s, -dn * off)
    if pl.near("sign", p, 1.5):
        item["why"] += "; dropped: another sign within 1.5 m"
        return
    for cd in FU.sign_assembly(pl, p, -tang * dn, ["A-8"], f"rule:roundabout_a8:{j.id}", sidewalk=w > 0.5,
                               road_cls=sec.cls):
        codes.add(cd)
    pl.pts.setdefault("sign", []).append((p[0], p[1]))
    item.update(placed=True, d_m=round(d - trim, 1), v_kmh=v)


def route_audit(items, route_P, net, juncs, report):
    """Signs along the start route (within 12 m of the route polyline) and the rule checks."""
    if route_P is None or len(route_P) < 2:
        report["route_signs"] = []
        return
    from shapely.geometry import LineString, Point
    line = LineString(route_P)
    out = []
    for it in items:
        p = it["p"]
        if not (p.startswith("plate_") or p.startswith("board_")):
            continue
        q = Point(it["e"], it["n"])
        dd = line.distance(q)
        if dd > 12.0:
            continue
        s = line.project(q)
        a = line.interpolate(max(s - 1.0, 0.0))
        b = line.interpolate(min(s + 1.0, line.length))
        tx, ty = b.x - a.x, b.y - a.y
        yaw = it["yaw"]
        fx, fy = -math.sin(yaw), math.cos(yaw)                   # facing (local +y) in (E, N)
        facing_route = (fx * tx + fy * ty) < 0                  # readable by a driver on the route
        out.append({"s_m": round(s, 1), "code": p.split("_", 1)[1], "offset_m": round(dd, 1),
                    "faces_route_driver": bool(facing_route), "src": it.get("src", ""), "e": it["e"], "n": it["n"]})
    out.sort(key=lambda r: r["s_m"])
    report["route_signs"] = out
    # ring junctions on the route (one per ring node); the entry is the first of each ring along the route
    ring_s = sorted(line.project(Point(*j.center)) for j in juncs
                    if j.roundabout and j.center is not None and line.distance(Point(*j.center)) <= 45)
    entries = [s for k, s in enumerate(ring_s) if k == 0 or s - ring_s[k - 1] > 80.0]
    checks = []
    for s in entries:
        j = min((j for j in juncs if j.roundabout and j.center is not None),
                key=lambda j: abs(line.project(Point(*j.center)) - s) + line.distance(Point(*j.center)))
        near = [r for r in out if s - 70 < r["s_m"] < s and r["faces_route_driver"]]
        have = {r["code"] for r in near}
        checks.append({"junction": str(j.id), "s_m": round(s, 1), "A-7": "A-7" in have, "C-12": "C-12" in have,
                       "E-1": any(r["code"].startswith("E-1") and r["faces_route_driver"]
                                  for r in out if s - 140 < r["s_m"] < s)})
    report["route_checks"] = checks


def drop_rule_diagrams_near_gantries(pl, boards, report):
    """ADR 0236: remove the E-1 board by rule (board + its posts) where an authored sign gantry / cantilever stands
    within GANTRY_REPLACES_DIAGRAM_M - the authored structure is what the photos show there (research G3 / R2), a
    second diagram board on posts beside the portal is not. Board keys nobody uses any more leave `boards` (no
    texture, no material). Call after streetscape.landmarks.build. report["roundabout_signs"]["diagrams_replaced"]."""
    gantries = [(it["e"], it["n"], it.get("src", "")) for it in pl.items
                if it["p"].startswith(("sign_gantry_", "sign_cantilever_"))]
    groups = {}
    for it in pl.items:
        if str(it.get("src", "")).startswith("rule:roundabout_diagram:") and it["p"].startswith("board_"):
            groups[it["src"]] = it
    dropped = []
    for src, b in sorted(groups.items()):
        near = [(math.hypot(b["e"] - e, b["n"] - n), g) for e, n, g in gantries]
        near = [x for x in near if x[0] <= GANTRY_REPLACES_DIAGRAM_M]
        if near:
            dist, g = min(near)
            dropped.append({"rule": src, "board": b["p"][len("board_"):], "by": g, "dist_m": round(dist, 1),
                            "at": [round(b["e"], 1), round(b["n"], 1)]})
    if dropped:
        gone = {x["rule"] for x in dropped}
        pl.items[:] = [it for it in pl.items if it.get("src") not in gone]
        used = {it["p"][len("board_"):] for it in pl.items if it["p"].startswith("board_")}
        for x in dropped:
            if x["board"] not in used:
                boards.pop(x["board"], None)
    rep = report.setdefault("roundabout_signs", {})
    rep["diagrams_replaced"] = dropped
    rep["diagrams"] = rep.get("diagrams", 0) - len(dropped)
    return dropped
