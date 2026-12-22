"""Routing graph of one region (KRTG v1–v3) for the in-game GPS (ADR 0150).

Inputs (all in git, no network):
  Data/Regions/<id>/roads.graph.json       road graph with provenance (OSM ODbL + BDOT10k), EPSG:2180, read through
                                           roads.pipeline.effective_graph (ADR 0274: authored carriageway_split
                                           overrides applied - the topology of the generated network)
  Data/Regions/<id>/region.yaml            origin of the region-local frame (E = x - origin.x, N = y - origin.y)
  Data/Regions/<id>/turn_restrictions.json OSM type=restriction relations touching the region's ways
                                           (refreshed from the cached Geofabrik extract with --refresh-restrictions;
                                           needs pyosmium, run through `uv run --project tools/worldgen`)
  Data/Regions/<id>/overrides.yaml         authored placements (center_offset etc.); together with roads.graph.json
                                           it rebuilds the GENERATED carriageway axes via roads.pipeline.build_network
                                           (the same chain centre lines the world meshes are built from, after
                                           align_forks / abreast_forks shifts - ADR 0144 open item). Edge geometry is
                                           taken from that axis when available (fallback: the raw OSM axis); the
                                           stored length_m (the A* cost) always stays the OSM polyline length.
                                           --no-carriageway-axis disables this.
Output:
  game/Assets/_Project/UI/Resources/CabDisplay/Nav/<id>_route.bytes  (little endian)

  "KRTG" u16 version (2 by default, 3 with via-way restrictions, 4 with directional limits)
  u16 nNames, nNames x (u16 len, utf8)                     street names (index 0 = "")
  u32 nNodes, nNodes x (f32 e, f32 n, u8 flags)            flags bit0 boundary (edge leaves the region data),
                                                          bit1 off-reach (no directed path to it from the main
                                                          strongly connected component - M27, ADR 0150)
  u32 nEdges, nEdges x (u32 from, u32 to, f32 length_m, u8 class, u8 flags, u16 name, u8 maxspeed_kmh,
                        u8 maxspeed_src, u16 nPts, nPts x (f32 e, f32 n))
  version >= 2, per edge, after nPts and before points: u16 maxweight (0.01 t), u16 maxaxleload (0.01 t), u16 maxheight (cm),
                        u16 maxlength (cm); 0 = no limit. Normalised from the OSM tags maxweight:hgv (else
                        maxweight), maxaxleload, maxheight, maxlength ("3.5", "3.5 t", "3500 kg", "4 m",
                        "12'6\""; "none" / "default" / unparsable = no limit).
  u16 nRestr, nRestr x (u32 fromEdge, u32 viaNode, u32 toEdge, u8 kind)   kind 0 = no_*, 1 = only_*
  version >= 2, lanes (only edges with a turn:lanes* / lanes* tag):
  u32 nLanes, nLanes x (u32 edge, u8 nFwd, u8 nBwd, nFwd + nBwd x u8 laneMask)   edges in ascending order;
    masks of the stored forward direction (from -> to, after any oneway=-1 reversal) first, then backward.
  version >= 4, per edge after truck limits and before points: u8 forward and u8 reverse km/h
    in stored edge order. Zero inherits the common limit if tagged, otherwise unknown.
  version >= 3, after lanes:
  u32 nViaWay, nViaWay x (u8 kind, u16 nDirected, nDirected x u32 directedEdge)
    kind 0 = no_*, 1 = only_*; directedEdge = 2 * edge index + (reverse ? 1 : 0).
    Each connected sequence has at least three edges: one from edge, one or more via edges, one to edge.

Edge flags: bit0 oneway (travel only from -> to; oneway=-1 is reversed here), bit1 roundabout, bit2 no trucks
(access=no, hgv=no, service=emergency_access), bit3 restricted access (private / destination / customers / delivery,
service=driveway: allowed only as first / last edge), bit4 *_link, bit5 (v2) hgv=destination (trucks only as the
destination edge), bit6 (M27) off-reach (cannot be entered from the main strongly connected component in any allowed
direction - the region clip can cut the only connection, e.g. Olsztyńska/Buska; destinations there are snapped). Both new
flags are plain bits of the existing flag bytes: no format version change, readers that mask only their own bits
(v1/v2) are unaffected. bit7 (ADR 0164) = hgv:conditional with only simple hour conditions ("no @ (22:00-06:00)"):
informational, the planner has no clock and does not block on it; other conditional values are not encoded, they are
listed in the build report (t["hgv_conditional_unparsed"]). The region data has no hgv:conditional tag (UNVERIFIED for
other regions).
Classes: 0 service / living_street / track, 1 residential / unclassified / tertiary, 2 secondary, 3 trunk / primary.
maxspeed_src: 0 default (pipeline default, UNVERIFIED), 1 OSM.
The readers (parse here and RouteGraph.Parse in C#) accept v1 (no limit fields or lanes), v2 and v3.
Lane mask bits (OSM Key:turn:lanes, one u8 per lane, leftmost lane first): bit0 left, bit1 slight_left, bit2 through,
bit3 slight_right, bit4 right, bit5 merge_to_left, bit6 merge_to_right, bit7 reverse; 0 = none / empty / no data.
Only OSM-sourced tags. One-way: turn:lanes (else :forward) masks, lanes count. Two-way: only turn:lanes:forward /
:backward and lanes:forward / :backward (they swap when oneway=-1 reverses the stored geometry); a plain turn:lanes or
lanes on a two-way way is not split (ambiguous / total of both directions). Count-only data = masks 0.
Turn restrictions not tagged in OSM are not known: the game treats every other turn as allowed
except U-turns (a 16.5 m combination) - UNVERIFIED against the street.

Usage:
  python tools/worldgen/navgraph/build_route_graph.py --region bialystok-industrial-c
  uv run --project tools/worldgen python tools/worldgen/navgraph/build_route_graph.py --region <id> --refresh-restrictions
  uv run --project tools/worldgen python tools/worldgen/navgraph/build_route_graph.py --all --restrictions-only
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import re
import struct
import sys
from collections import defaultdict
from dataclasses import dataclass

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT_DIR = os.path.join(REPO, "game", "Assets", "_Project", "UI", "Resources", "CabDisplay", "Nav")
MAGIC = b"KRTG"
VERSION = 2
VERSION_V1 = 1
VERSION_VIA_WAY = 3
VERSION_SPEED = 4  # two u8 overrides after truck limits, zero inherits the common speed
SUPPORTED_VERSIONS = (1, 2, 3, VERSION_SPEED)

# OSM Key:turn:lanes direction bits (wiki OSM "Key:turn"), one u8 mask per lane, leftmost lane first.
LANE_BITS = {
    "left": 1, "slight_left": 2, "through": 4, "slight_right": 8, "right": 16,
    "merge_to_left": 32, "merge_to_right": 64, "reverse": 128,
}


def parse_turn_lanes(value):
    """OSM turn:lanes value -> list of per-lane direction bitmasks (leftmost lane first), or None when untagged.

    Lanes are '|'-separated, directions within a lane ';'-separated (e.g. "left;through|through|right").
    "none" and empty slots = mask 0 (no direction); unknown tokens are ignored (only the wiki values are defined).
    """
    if value is None:
        return None
    lanes = []
    for lane in str(value).split("|"):
        mask = 0
        for tok in lane.split(";"):
            tok = tok.strip()
            if not tok or tok == "none":
                continue
            bit = LANE_BITS.get(tok)
            if bit is not None:
                mask |= bit
        lanes.append(mask)
    return lanes


def _lane_count(value):
    if value is None or value == "":
        return None
    try:
        return max(0, min(255, int(float(value))))
    except (TypeError, ValueError):
        return None


def osm_attr(e: dict, key: str):
    """Attribute value only when it comes from OSM (pipeline defaults, src=default, are not data - UNVERIFIED)."""
    return attr(e, key) if attr_src(e, key) == "osm" else None


def legal_limit_attr(e: dict, key: str):
    """Only tagged or explicitly authored regulatory limits enter KRTG."""
    return attr(e, key) if attr_src(e, key) in ("osm", "authored_override") else None


def edge_maxweight_t(e: dict):
    """Authority first, then prefer the HGV-specific tag within one source."""
    for source in ("authored_override", "osm"):
        for key in ("maxweight:hgv", "maxweight"):
            if attr_src(e, key) == source:
                weight = parse_weight_t(attr(e, key))
                if weight is not None or source == "authored_override":
                    return weight
    return None


def edge_lanes(e: dict, oneway: bool, reversed_way: bool):
    """(fwdMasks, bwdMasks) for the stored edge direction (fwd = from -> to after any oneway=-1 reversal).

    Only OSM-sourced tags are used (454 region edges carry a pipeline-default `lanes`, src=default - not data).
    One-way way: turn:lanes (else turn:lanes:forward) gives the masks, lanes the count; nothing backward.
    Two-way way: only turn:lanes:forward / :backward and lanes:forward / :backward are directional. A plain
    turn:lanes on a two-way way is ambiguous (wiki OSM Key:turn asks for the :forward / :backward suffixes there)
    and a plain lanes is the TOTAL of both directions (wiki Key:lanes) - neither is split (no guidance rather
    than a guess). The way's forward / backward swap when oneway=-1 reversed the stored geometry.
    Count-only data gives masks 0 (direction unknown).
    """
    if oneway:
        masks = parse_turn_lanes(osm_attr(e, "turn:lanes"))
        if masks is None:
            masks = parse_turn_lanes(osm_attr(e, "turn:lanes:backward" if reversed_way else "turn:lanes:forward"))
        n = _lane_count(osm_attr(e, "lanes"))
        if masks is None and n:
            masks = [0] * n
        return (masks or []), []
    fwd_way = parse_turn_lanes(osm_attr(e, "turn:lanes:forward"))
    bwd_way = parse_turn_lanes(osm_attr(e, "turn:lanes:backward"))
    n_f = _lane_count(osm_attr(e, "lanes:forward"))
    n_b = _lane_count(osm_attr(e, "lanes:backward"))
    if fwd_way is None and n_f:
        fwd_way = [0] * n_f
    if bwd_way is None and n_b:
        bwd_way = [0] * n_b
    fwd, bwd = fwd_way or [], bwd_way or []
    return (bwd, fwd) if reversed_way else (fwd, bwd)


CLASS = {
    "service": 0, "living_street": 0, "track": 0,
    "residential": 1, "unclassified": 1, "tertiary": 1, "tertiary_link": 1,
    "secondary": 2, "secondary_link": 2,
    "primary": 3, "primary_link": 3, "trunk": 3, "trunk_link": 3, "motorway": 3, "motorway_link": 3,
}
F_ONEWAY, F_ROUNDABOUT, F_NO_TRUCK, F_RESTRICTED, F_LINK, F_HGV_DESTINATION = 1, 2, 4, 8, 16, 32
F_HGV_TIMED = 128     # edge flag bit7 (ADR 0164): hgv:conditional with simple hour conditions only (informational)
F_OFF_REACH = 64      # edge flag bit6: cannot be entered from the main SCC in any allowed direction (M27)
NF_OFF_REACH = 2      # node flag bit1 (bit0 = boundary): no directed path from the main SCC - "poza zasięgiem"
NO_TRUCK_ACCESS = {"no"}
RESTRICTED_ACCESS = {"private", "destination", "customers", "delivery", "permissive"}

NO_LIMIT = ("", "none", "default", "national")
OSM_TAG_FIXES = os.path.join(REPO, "Data", "Overrides", "osm_tag_fixes.yaml")


def load_tag_fixes(path=OSM_TAG_FIXES) -> dict:
    """ADR 0303 authored_override: {(osm way id, tag): (only_value or None, new value or None)} from
    Data/Overrides/osm_tag_fixes.yaml (stale OSM limits, e.g. maxaxleload=10 from the repealed Dz.U. 2017 poz. 878).
    No file -> {}."""
    if not os.path.exists(path):
        return {}
    import yaml
    data = yaml.safe_load(open(path, encoding="utf-8")) or {}
    out = {}
    for f in data.get("fixes") or []:
        only = None if f.get("only_value") is None else str(f["only_value"])
        for w in f.get("osm_ways") or []:
            out[(int(w), f["tag"])] = (only, f.get("set"))
    return out


def fixed_attr(fixes: dict, e: dict, tag: str, value):
    """OSM attribute value after the authored tag fixes (ADR 0303)."""
    fx = fixes.get((e.get("osm_way"), tag)) if fixes else None
    if fx is None or (fx[0] is not None and str(value).strip() != fx[0]):
        return value
    return fx[1]


def parse_weight_t(v) -> float | None:
    """OSM maxweight / maxaxleload value -> tonnes, or None when there is no usable limit.

    Accepts "3.5", "3,5 t", "3.5t", "3500 kg"; "none" / "default" / unparsable -> None.
    """
    if v is None:
        return None
    s = str(v).strip().lower()
    if s in NO_LIMIT:
        return None
    m = re.fullmatch(r"(\d+(?:[.,]\d+)?)\s*(kg|kilograms?|t|tonnes?|tons?)?", s)
    if not m:
        return None
    x = float(m.group(1).replace(",", "."))
    return x / 1000.0 if m.group(2) and m.group(2).startswith("k") else x


_COND_ITEM = re.compile(r"\s*(no|destination)\s*@\s*\(?\s*(\d{1,2}):(\d{2})\s*-\s*(\d{1,2}):(\d{2})\s*\)?\s*")


def parse_hgv_conditional(v) -> list | None:
    """OSM hgv:conditional -> [(value, start_min, end_min), ...] when EVERY item is a plain hour window, else None.

    Accepts "no @ (22:00-06:00)" and "no @ 22:00-06:00; destination @ (06:00-08:00)". Days ("Mo-Fr"), dates, weights,
    "yes @ ..." and anything else is not parsed (None) - the caller logs it instead of guessing (ADR 0164).
    """
    if v is None or not str(v).strip():
        return None
    out = []
    for item in str(v).split(";"):
        m = _COND_ITEM.fullmatch(item.lower())
        if not m:
            return None
        h0, m0, h1, m1 = int(m.group(2)), int(m.group(3)), int(m.group(4)), int(m.group(5))
        if h0 > 24 or h1 > 24 or m0 > 59 or m1 > 59:
            return None
        out.append((m.group(1), h0 * 60 + m0, h1 * 60 + m1))
    return out


def parse_length_m(v) -> float | None:
    """OSM maxheight / maxlength value -> metres, or None when there is no usable limit.

    Accepts "4", "4.0 m", "12'6\"" (feet'inches); "none" / "default" / unparsable -> None.
    """
    if v is None:
        return None
    s = str(v).strip().lower()
    if s in NO_LIMIT:
        return None
    m = re.fullmatch(r"(\d+(?:[.,]\d+)?)\s*(m|metres?|meters?)?", s)
    if m:
        return float(m.group(1).replace(",", "."))
    m = re.fullmatch(r"(\d+(?:[.,]\d+)?)\s*'\s*(?:(\d+(?:[.,]\d+)?)\s*\")?", s)
    if m:
        ft = float(m.group(1).replace(",", "."))
        inch = float(m.group(2).replace(",", ".")) if m.group(2) else 0.0
        return ft * 0.3048 + inch * 0.0254
    return None


def to_c(v: float | None, scale: float) -> int:
    """Float in SI units -> stored integer (0 = no limit), clamped to u16."""
    return 0 if v is None else max(0, min(65535, round(v * scale)))


def read_origin(region_dir: str) -> tuple[float, float]:
    ox = oy = None
    in_origin = False
    with open(os.path.join(region_dir, "region.yaml"), encoding="utf-8") as f:
        for line in f:
            if line.startswith("origin:"):
                in_origin = True
                continue
            if in_origin:
                if not line.startswith(" "):
                    break
                k, _, v = line.strip().partition(":")
                if k == "x":
                    ox = float(v)
                elif k == "y":
                    oy = float(v)
    if ox is None or oy is None:
        raise SystemExit("origin not found in region.yaml")
    return ox, oy


def attr(edge: dict, key: str, default=None):
    a = edge.get("attrs", {}).get(key)
    return a.get("v", default) if isinstance(a, dict) else default


def attr_src(edge: dict, key: str) -> str:
    a = edge.get("attrs", {}).get(key)
    return a.get("src", "") if isinstance(a, dict) else ""


def polyline_length(pts) -> float:
    return sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts, pts[1:]))


AXIS_DP_TOL_M = 0.05   # WORKING_VALUE: Douglas-Peucker tolerance when thinning the dense (0.5 m) carriageway axis


def _dp(points, tol):
    """Douglas-Peucker on a list of (x, y); endpoints always kept."""
    if len(points) < 3:
        return list(points)
    keep = [False] * len(points)
    keep[0] = keep[-1] = True
    stack = [(0, len(points) - 1)]
    while stack:
        a, b = stack.pop()
        ax, ay = points[a]
        bx, by = points[b]
        dx, dy = bx - ax, by - ay
        ll = math.hypot(dx, dy)
        best, bi = -1.0, -1
        for i in range(a + 1, b):
            if ll < 1e-12:      # closed loop: first == last point, measure distance to the point itself
                d = math.hypot(points[i][0] - ax, points[i][1] - ay)
            else:
                d = abs(dy * points[i][0] - dx * points[i][1] + bx * ay - by * ax) / ll
            if d > best:
                best, bi = d, i
        if best > tol:
            keep[bi] = True
            stack.append((a, bi))
            stack.append((bi, b))
    return [p for p, k in zip(points, keep) if k]


def load_graph(region: str) -> dict:
    """The routing input: roads.graph.json with the graph-level authored overrides applied (ADR 0274 `carriageway_split`,
    roads.pipeline.effective_graph), i.e. the nodes / edges the generated network is built from, so the GPS graph
    has the separated carriageways the player drives on. Not a silent fallback: a missing worldgen module is an
    error (raw OSM topology would disagree with the world there). Stale overrides are reported, not hidden."""
    sys.path.insert(0, os.path.join(REPO, "tools", "worldgen"))
    from roads import pipeline
    applied, stale = [], []
    graph = pipeline.effective_graph(region, applied=applied, stale=stale)
    if applied:
        print(f"graph overrides applied (ADR 0274 carriageway_split): {', '.join(a['id'] for a in applied)}")
    if stale:
        print(f"WARNING: stale carriageway_split overrides (ingested topology kept there): {', '.join(map(str, stale))}")
    return graph


AXIS_SPAN_EPS_M = 1e-6  # WORKING_VALUE: arc-length tolerance when cutting an edge span out of the dense chain axis.
                        # Far above float noise (~1e-14 m on a few-hundred-metre chain), far below the 0.5 m sampling.


def axis_span_slice(s, a: float, b: float, eps: float = AXIS_SPAN_EPS_M) -> tuple[int, int]:
    """Index range [i0, i1) of the samples of a chain axis (arc lengths `s`, ascending) that belong to the span
    [a, b] (ADR 0144, D35). Rule: both ends INCLUSIVE with tolerance eps - every sample with
    a - eps <= s[i] <= b + eps is taken. A span boundary is normally a chain vertex, i.e. a sample, and `a`/`b`
    come out of `raw_span * k`, which can miss that sample by a few ulp (the last span's s1 * k vs the chain
    length: +-1e-14 m, and the sign depends on summation order / platform). Without the tolerance one platform
    kept the boundary sample and another dropped it (axis end moved by one 0.5 m step: D31, edges 22/68/.../640)."""
    import numpy as np
    i0 = int(np.searchsorted(s, a - eps, side="left"))
    i1 = int(np.searchsorted(s, b + eps, side="right"))
    return i0, i1


def load_carriageway_axes(region: str, graph: dict) -> dict:
    """{graph edge id -> [(e, n), ...]} final carriageway centre line per edge, region-local, in the edge's
    stored from -> to orientation.

    The generated world (chunk meshes, roads_qa) is built from roads.pipeline.build_network: each chain's
    `line` after taper_forks / align_forks / abreast_forks (ADR 0074/0076) and the authored center_offset
    overrides IS the carriageway axis the player sees. Chain `raw_spans` map every graph edge id onto its span
    of the chain (edge id w<way>:<a>-<b> = chain c:w<way>:<a>-<b> + osm_way). The axis is not persisted as a
    polyline in generated/*.json (only QA stats and the glb meshes), so it is rebuilt deterministically from
    roads.graph.json + overrides.yaml. Any failure -> {} (the caller falls back to the raw OSM axis).
    """
    try:
        sys.path.insert(0, os.path.join(REPO, "tools", "worldgen"))
        import numpy as np
        from roads import pipeline          # numpy/shapely/yaml come with the tools/worldgen project
        net, _, _, _ = pipeline.build_network(region, graph)
    except Exception as exc:               # ImportError or a pipeline failure: OSM axes for all edges
        print(f"WARNING: carriageway axes unavailable ({exc!r}); all edges fall back to the raw OSM axis")
        return {}
    axes = {}
    for c in net.chains:
        if c.line is None:
            continue
        k = c.length / max(c.raw_spans[-1][1], 1e-9)      # raw span arc length -> dense line arc length
        s, p = c.line.s, c.line.p
        for s0, s1, eid, rev in c.raw_spans:
            i0, i1 = axis_span_slice(s, s0 * k, s1 * k)
            seg = p[i0:i1]
            if len(seg) < 2:
                # A stub shorter than the chain sampling step (e.g. s8-08 w415473452, 0.394 m) still lies on the
                # shifted carriageway axis: interpolate both ends so seam cuts match the neighbour tile.
                sa, sb = s0 * k, s1 * k
                pa = (float(np.interp(sa, s, p[:, 0])), float(np.interp(sa, s, p[:, 1])))
                pb = (float(np.interp(sb, s, p[:, 0])), float(np.interp(sb, s, p[:, 1])))
                seg = np.array([pa, pb], dtype=float)
            if rev:                                        # edge runs against the chain: keep from -> to
                seg = seg[::-1]
            ax = _dp([(round(float(x), 3), round(float(y), 3)) for x, y in seg], AXIS_DP_TOL_M)
            if polyline_length(ax) < 1e-3:                 # degenerate span: keep the raw OSM axis
                continue
            axes[eid] = ax
    return axes


def load_closed_edges(region: str, graph: dict) -> set:
    """Ids of the graph edges closed as a building site by `set: {construction: true}` in overrides.yaml (ADR 0215,
    owner D65 p.6; schema in roads/closures.py). No overrides.yaml -> empty set. A missing yaml module is an error
    here, not a silent fallback: an unread closure would put a road that is not open into the GPS graph."""
    path = os.path.join(REPO, "Data", "Regions", region, "overrides.yaml")
    if not os.path.exists(path):
        return set()
    sys.path.insert(0, os.path.join(REPO, "tools", "worldgen"))
    import yaml
    from roads import closures
    with open(path, encoding="utf-8") as f:
        data = yaml.safe_load(f) or {}
    return closures.construction_edge_ids(graph["edges"], data.get("overrides") or [])


VIA_WAY_SEARCH_LIMIT = 4096


def map_via_way(row, from_ways, to_ways, by_way, outgoing):
    """Find connected directed chains in via-member order on the effective graph."""
    via_ways = row.get("via_ways") or []
    if not via_ways or row.get("via_node") is not None or not from_ways or not to_ways:
        return []
    if any(way not in by_way for way in (*from_ways, *via_ways, *to_ways)):
        return []

    chains = {}
    mapped_from, mapped_to = set(), set()
    # Share one budget across all approaches. Charge states and candidate scans, including
    # rejected edges, before allocating more paths. Partial results could misencode only_*.
    remaining = VIA_WAY_SEARCH_LIMIT
    for from_way in from_ways:
        for first, entry in by_way[from_way]:
            # Each via member can span multiple graph edges. Advance to the next member only
            # after traversing at least one edge of the current member.
            stack = [(entry, 0, (first,), {entry})]
            while stack:
                remaining -= 1
                if remaining < 0:
                    return []
                node, member, path, visited = stack.pop()
                if member == len(via_ways):
                    for to_way in to_ways:
                        departures = outgoing.get((to_way, node), ())
                        remaining -= 1 + len(departures)
                        if remaining < 0:
                            return []
                        for last, _ in departures:
                            if last == (path[-1] ^ 1):
                                continue
                            chain = (*path, last)
                            pair = (first, last)
                            if chains.setdefault(pair, chain) != chain:
                                return []  # ambiguous via topology for this approach and departure
                            mapped_from.add(from_way)
                            mapped_to.add(to_way)
                    continue
                continuations = outgoing.get((via_ways[member], node), ())
                remaining -= len(continuations)
                if remaining < 0:
                    return []
                for directed, end in continuations:
                    if directed == (path[-1] ^ 1) or end in visited:
                        continue
                    step = (*path, directed)
                    seen = visited | {end}
                    stack.append((end, member, step, seen))
                    stack.append((end, member + 1, step, seen))
    if mapped_from != set(from_ways) or mapped_to != set(to_ways):
        return []
    return list(chains.values())


def build(graph: dict, origin: tuple[float, float], restrictions: list[dict], axes: dict | None = None,
          closed_edges=None, tag_fixes=None) -> dict:
    """Pure transform: road graph JSON -> routing graph tables (lists), deterministic order.

    closed_edges (optional): graph edge ids that are not open to traffic (ADR 0215: authored `construction: true`).
    They are left out of the routing graph together with the nodes only they touch, so neither the GPS planner nor
    anything else that routes on KRTG (AI traffic) can use them; t["closed_edges"] lists what was dropped.

    axes (optional): {edge id -> carriageway axis pts, from -> to}, see load_carriageway_axes. When an edge has
    an axis, its stored geometry is the axis (the line the player sees on the minimap / GPS); the stored length
    stays the OSM polyline length, so topology AND the A* cost are unchanged (ADR 0144 open item).

    tag_fixes (optional): see load_tag_fixes (ADR 0303); None = Data/Overrides/osm_tag_fixes.yaml."""
    tag_fixes = load_tag_fixes() if tag_fixes is None else tag_fixes
    ox, oy = origin
    names = [""]
    name_idx = {"": 0}

    def name_id(n: str) -> int:
        n = n or ""
        if n not in name_idx:
            name_idx[n] = len(names)
            names.append(n)
        return name_idx[n]

    closed = set(closed_edges or ())
    all_edges = graph["edges"]
    graph = dict(graph, edges=[e for e in all_edges if e["id"] not in closed])
    dropped = sorted(e["id"] for e in all_edges if e["id"] in closed)
    orphan = ({n for e in all_edges if e["id"] in closed for n in (e["from"], e["to"])}
              - {n for e in graph["edges"] for n in (e["from"], e["to"])})
    node_ids = sorted(n["id"] for n in graph["nodes"] if n["id"] not in orphan)
    node_index = {nid: i for i, nid in enumerate(node_ids)}
    by_id = {n["id"]: n for n in graph["nodes"]}
    nodes = [(round(by_id[nid]["x"] - ox, 3), round(by_id[nid]["y"] - oy, 3), 1 if by_id[nid].get("boundary") else 0)
             for nid in node_ids]
    osm_node_to_idx = {by_id[nid]["osm_node"]: node_index[nid] for nid in node_ids if "osm_node" in by_id[nid]}
    # ADR 0274: a split node moved by an authored carriageway_split (effective graph) takes over the OSM via node of
    # the node it replaces - the restriction belongs to the same way pair, which now meets there
    for nid in node_ids:
        so = str(by_id[nid].get("split_of") or "")
        if so[:1] == "n" and so[1:].isdigit():
            osm_node_to_idx.setdefault(int(so[1:]), node_index[nid])

    edges = []
    skipped = 0
    cond_unparsed: list = []
    truck_access_unverified: list = []
    for e in sorted(graph["edges"], key=lambda e: e["id"]):
        hw = attr(e, "highway", "service")
        cls = CLASS.get(hw)
        if cls is None:
            skipped += 1
            continue
        geom = e["geometry"]
        if isinstance(geom, str):
            geom = json.loads(geom)
        geom_pts = [(round(x - ox, 3), round(y - oy, 3)) for x, y in geom]
        pts = list(geom_pts)
        a, b = node_index[e["from"]], node_index[e["to"]]
        ow = str(attr(e, "oneway", "no"))
        flags = 0
        if ow in ("yes", "true", "1", "-1"):
            flags |= F_ONEWAY
        if ow == "-1":
            pts.reverse()
            a, b = b, a
        ax = axes.get(e["id"]) if axes else None
        if ax is not None:
            pts = list(reversed(ax)) if ow == "-1" else list(ax)   # axis is stored from -> to like the edge
        if attr(e, "junction") in ("roundabout", "circular"):
            flags |= F_ROUNDABOUT | F_ONEWAY   # OSM: roundabouts imply oneway
        # the backward direction of a one-way edge (roundabouts included) is never driven: no backward lanes
        fwd_lanes, bwd_lanes = edge_lanes(e, bool(flags & F_ONEWAY), ow == "-1")
        access = str(attr(e, "access", "") or "")
        hgv = str(attr(e, "hgv", "") or "")
        goods = attr(e, "goods")
        # A delivery exception inferred from OSM must not reopen an authored HGV ban or a general closure.
        delivery_exception = hgv == "no" and goods == "delivery" and attr_src(e, "hgv") != "authored_override"
        hard_closure = access in NO_TRUCK_ACCESS or attr(e, "service") == "emergency_access"
        if hard_closure or (hgv == "no" and not delivery_exception):
            flags |= F_NO_TRUCK
        elif access in RESTRICTED_ACCESS or attr(e, "service") == "driveway":
            flags |= F_RESTRICTED
        if hgv == "destination" or (delivery_exception and not hard_closure):
            flags |= F_HGV_DESTINATION   # strict cargo requires a delivery on this edge
        if hw.endswith("_link"):
            flags |= F_LINK
        ms = attr(e, "maxspeed", 0) or 0
        try:
            ms = int(float(ms))
        except (TypeError, ValueError):
            ms = 0
        ms_src = 1 if attr_src(e, "maxspeed") == "osm" else 0
        speeds = [int(osm_attr(e, "maxspeed:" + d) or 0) for d in ("forward", "backward")]
        if hw == "living_street" and attr_src(e, "maxspeed") == "derived" and ms == 20:
            speeds = [v or ms for v in speeds]
        if ow == "-1":
            speeds.reverse()
        cond = osm_attr(e, "hgv:conditional")
        if cond:
            if parse_hgv_conditional(cond) is not None:
                flags |= F_HGV_TIMED
            else:
                cond_unparsed.append((e["id"], str(cond)))
        mw = edge_maxweight_t(e)
        if hgv == "no" and (delivery_exception or mw is not None):
            truck_access_unverified.append((e["id"], hgv, goods, mw))
        length = round(polyline_length(geom_pts), 3)   # A* cost: OSM polyline length, not the shifted axis length
        edges.append({
            "id": e["id"], "osm_way": e.get("osm_way"), "from": a, "to": b, "length": length, "class": cls,
            "flags": flags, "name": name_id(attr(e, "name", "") or ""), "maxspeed": max(0, min(255, ms)),
            "speeds": tuple(speeds), "maxspeed_src": ms_src, "pts": pts, "lanes": (fwd_lanes, bwd_lanes),
            "maxweight_c": to_c(mw, 100.0), "maxaxleload_c": to_c(parse_weight_t(fixed_attr(tag_fixes, e, "maxaxleload", osm_attr(e, "maxaxleload"))), 100.0),
            "maxheight_cm": to_c(parse_length_m(legal_limit_attr(e, "maxheight")), 100.0),
            "maxlength_cm": to_c(parse_length_m(osm_attr(e, "maxlength")), 100.0),
        })

    # Turn restrictions: OSM (from way, via node, to way) -> (from edge, via node, to edge) on the split edges.
    by_way = defaultdict(list)
    outgoing = defaultdict(list)
    if any(r.get("via_is_way") or r.get("via_ways") for r in restrictions):
        for i, e in enumerate(edges):
            way, a, b = e["osm_way"], e["from"], e["to"]
            by_way[way].append((2 * i, b))
            outgoing[way, a].append((2 * i, b))
            if not e["flags"] & F_ONEWAY:
                by_way[way].append((2 * i + 1, a))
                outgoing[way, b].append((2 * i + 1, a))
    restr = []
    via_way_restr = []
    unmapped = []
    for r in restrictions:
        if r.get("hgv_exempt"):
            continue
        kind = r.get("restriction") or ""
        if not (kind.startswith("no_") or kind.startswith("only_")):
            unmapped.append(r.get("id"))
            continue
        code = 0 if kind.startswith("no_") else 1
        from_ways = r.get("from_ways") or ([r["from_way"]] if r.get("from_way") is not None else [])
        to_ways = r.get("to_ways") or ([r["to_way"]] if r.get("to_way") is not None else [])
        if r.get("via_is_way") or r.get("via_ways"):
            paths = map_via_way(r, from_ways, to_ways, by_way, outgoing)
            if paths:
                via_way_restr.extend((code, path) for path in paths)
            else:
                unmapped.append(r.get("id"))
            continue
        via = osm_node_to_idx.get(r.get("via_node"))
        if via is None:
            unmapped.append(r.get("id"))
            continue
        fe = [i for i, e in enumerate(edges) if e["osm_way"] in from_ways and via in (e["from"], e["to"])]
        te = [i for i, e in enumerate(edges) if e["osm_way"] in to_ways and via in (e["from"], e["to"])]
        if not fe or not te:
            unmapped.append(r.get("id"))
            continue
        mapped = False
        for f in fe:
            for t in te:
                if f == t and kind != "no_u_turn":
                    continue
                # no_u_turn on one OSM way split at via: only in-edge -> the same edge back is a U-turn; two different
                # edges of the same way are its straight arms (review s25b #2). Dual carriageways (different ways) keep
                # the cross product.
                if kind == "no_u_turn" and f != t and edges[f]["osm_way"] == edges[t]["osm_way"]:
                    continue
                restr.append((f, via, t, code))
                mapped = True
        if not mapped:
            unmapped.append(r.get("id"))
    restr = sorted(set(restr))
    t = {"names": names, "nodes": nodes, "edges": edges, "restrictions": restr,
         "via_way_restrictions": sorted(set(via_way_restr)), "unmapped_restrictions": unmapped,
         "skipped_edges": skipped, "hgv_conditional_unparsed": cond_unparsed, "closed_edges": dropped}
    t["reachability"] = mark_reachability(t)
    t["truck_access_unverified"] = truck_access_unverified
    return t


def strongly_connected_components(n_nodes: int, edges: list) -> tuple[list, list]:
    """Tarjan SCCs (iterative) of the directed routing graph: from -> to always, to -> from only when not one-way.

    Returns (components, comp) - components sorted by size (desc, ties by smallest node index; deterministic), comp[v]
    = component index of node v (0 = the main / largest one)."""
    adj = [[] for _ in range(n_nodes)]
    for e in edges:
        adj[e["from"]].append(e["to"])
        if not (e["flags"] & F_ONEWAY):
            adj[e["to"]].append(e["from"])
    index = [-1] * n_nodes
    low = [0] * n_nodes
    on_stack = [False] * n_nodes
    stack = []
    comp = [-1] * n_nodes
    comps = []
    counter = 0
    for root in range(n_nodes):
        if index[root] != -1:
            continue
        work = [(root, 0)]
        while work:
            v, pi = work[-1]
            if pi == 0:
                index[v] = low[v] = counter
                counter += 1
                stack.append(v)
                on_stack[v] = True
            descend = False
            for i in range(pi, len(adj[v])):
                w = adj[v][i]
                if index[w] == -1:
                    work[-1] = (v, i + 1)
                    work.append((w, 0))
                    descend = True
                    break
                if on_stack[w] and index[w] < low[v]:
                    low[v] = index[w]
            if descend:
                continue
            if low[v] == index[v]:
                c = []
                while True:
                    w = stack.pop()
                    on_stack[w] = False
                    comp[w] = len(comps)
                    c.append(w)
                    if w == v:
                        break
                comps.append(c)
            work.pop()
            if work:
                u = work[-1][0]
                if low[v] < low[u]:
                    low[u] = low[v]
    order = sorted(range(len(comps)), key=lambda i: (-len(comps[i]), min(comps[i])))
    remap = {old: new for new, old in enumerate(order)}
    comp = [remap[c] for c in comp]
    comps = [comps[i] for i in order]
    return comps, comp


def mark_reachability(t: dict) -> dict:
    """Off-reach marks: nodes / edges the truck cannot DRIVE TO from the main (largest) strongly connected component
    of the directed graph (node flag bit1, edge flag bit6 - plain bits of the existing flag bytes, no format change).

    The 2 km region clip can cut the only connection of a part (ADR 0150: Olsztyńska/Buska) - such parts got
    "Brak dojazdu"; flagged, the game snaps the destination to the reachable part instead.
    Integration r5: "outside the main SCC" alone (PR #29) also flagged every one-way carriageway that leaves the tile
    (reachable, just no way back inside the clip - 144 edges incl. al. Tysiąclecia / Andersa / Maczka) and every
    one-way entry from the tile edge (where the truck may start). Off-reach is therefore the complement of the
    FORWARD closure of the main SCC: a node is off-reach when no directed path leads to it from the main SCC; an
    edge when it cannot be entered in any allowed direction (one-way: from-node unreachable; two-way: both ends).
    Returns the report dict (also stored as t["reachability"])."""
    n = len(t["nodes"])
    comps, comp = strongly_connected_components(n, t["edges"])
    adj = [[] for _ in range(n)]
    for e in t["edges"]:
        adj[e["from"]].append(e["to"])
        if not (e["flags"] & F_ONEWAY):
            adj[e["to"]].append(e["from"])
    reach = [False] * n
    stack = list(comps[0])
    for v in stack:
        reach[v] = True
    while stack:
        v = stack.pop()
        for w in adj[v]:
            if not reach[w]:
                reach[w] = True
                stack.append(w)

    def off(e):
        if e["flags"] & F_ONEWAY:
            return not reach[e["from"]]
        return not reach[e["from"]] and not reach[e["to"]]

    t["nodes"] = [(x, y, f | (NF_OFF_REACH if not reach[i] else 0)) for i, (x, y, f) in enumerate(t["nodes"])]
    for e in t["edges"]:
        if off(e):
            e["flags"] |= F_OFF_REACH
    return {
        "components": len(comps),
        "component_sizes": [len(c) for c in comps],
        "main_nodes": len(comps[0]),
        "main_edges": sum(1 for e in t["edges"] if comp[e["from"]] == 0 and comp[e["to"]] == 0),
        "scc_off_nodes": n - len(comps[0]),
        "off_nodes": sum(1 for r in reach if not r),
        "off_edges": sum(1 for e in t["edges"] if e["flags"] & F_OFF_REACH),
        "off_streets": sorted({t["names"][e["name"]] for e in t["edges"] if (e["flags"] & F_OFF_REACH) and e["name"]}),
    }


def validate_via_way(edges, kind, path):
    if kind not in (0, 1) or not 3 <= len(path) <= 65535:
        raise ValueError("invalid via-way restriction kind or length")
    previous_end = None
    for directed in path:
        if not 0 <= directed < 2 * len(edges):
            raise ValueError("via-way directed edge out of range")
        e = edges[directed // 2]
        start, end = e["from"], e["to"]
        if directed & 1:
            if e["flags"] & F_ONEWAY:
                raise ValueError("via-way reverses a one-way edge")
            start, end = end, start
        if previous_end is not None and previous_end != start:
            raise ValueError("disconnected via-way restriction")
        previous_end = end


def serialize(t: dict, version: int | None = None) -> bytes:
    """Choose the oldest lossless format from v2 onwards unless explicitly requested."""
    via_way = t.get("via_way_restrictions", ())
    directional = any(any(e.get("speeds", ())) for e in t["edges"])
    if version is None:
        version = VERSION_SPEED if directional else VERSION_VIA_WAY if via_way else VERSION
    if directional and version < VERSION_SPEED:
        raise ValueError("directional limits require KRTG v4")
    if version not in SUPPORTED_VERSIONS:
        raise ValueError(f"version {version}")
    if via_way and version < VERSION_VIA_WAY:
        raise ValueError("via-way restrictions require KRTG v3")
    out = bytearray()
    out += MAGIC + struct.pack("<H", version)
    if len(t["names"]) > 65535 or len(t["restrictions"]) > 65535:
        raise SystemExit("too many names / restrictions for u16 counts")
    out += struct.pack("<H", len(t["names"]))
    for n in t["names"]:
        b = n.encode("utf-8")
        out += struct.pack("<H", len(b)) + b
    out += struct.pack("<I", len(t["nodes"]))
    for e, n, f in t["nodes"]:
        out += struct.pack("<ffB", e, n, f)
    out += struct.pack("<I", len(t["edges"]))
    for e in t["edges"]:
        out += struct.pack("<IIfBBHBBH", e["from"], e["to"], e["length"], e["class"], e["flags"], e["name"],
                           e["maxspeed"], e["maxspeed_src"], len(e["pts"]))
        if version >= 2:
            out += struct.pack("<HHHH", e["maxweight_c"], e["maxaxleload_c"], e["maxheight_cm"], e["maxlength_cm"])
        if version >= VERSION_SPEED:
            out += struct.pack("<BB", *e.get("speeds", (0, 0)))
        for x, y in e["pts"]:
            out += struct.pack("<ff", x, y)
    out += struct.pack("<H", len(t["restrictions"]))
    for f, v, to, k in t["restrictions"]:
        out += struct.pack("<IIIB", f, v, to, k)
    if version >= 2:
        blocks = [(i, e["lanes"]) for i, e in enumerate(t["edges"]) if e["lanes"][0] or e["lanes"][1]]
        out += struct.pack("<I", len(blocks))
        for i, (fwd, bwd) in blocks:
            out += struct.pack("<IBB", i, len(fwd), len(bwd))
            for m in fwd:
                out += struct.pack("<B", m)
            for m in bwd:
                out += struct.pack("<B", m)
    if version >= VERSION_VIA_WAY:
        out += struct.pack("<I", len(via_way))
        for kind, path in via_way:
            validate_via_way(t["edges"], kind, path)
            out += struct.pack(f"<BH{len(path)}I", kind, len(path), *path)
    return bytes(out)


def parse(data: bytes) -> dict:
    """Reader (tests and QA): inverse of serialize."""
    o = 0

    def take(fmt):
        nonlocal o
        size = struct.calcsize(fmt)
        if o + size > len(data):
            raise ValueError("truncated KRTG")
        v = struct.unpack_from(fmt, data, o)
        o += size
        return v

    if data[:4] != MAGIC:
        raise ValueError("not KRTG")
    o = 4
    (ver,) = take("<H")
    if ver not in SUPPORTED_VERSIONS:
        raise ValueError(f"version {ver}")
    (nn,) = take("<H")
    names = []
    for _ in range(nn):
        (ln,) = take("<H")
        if o + ln > len(data):
            raise ValueError("truncated KRTG")
        names.append(data[o:o + ln].decode("utf-8"))
        o += ln
    (nnodes,) = take("<I")
    nodes = [take("<ffB") for _ in range(nnodes)]
    (ne,) = take("<I")
    edges = []
    for _ in range(ne):
        a, b, length, cls, flags, name, ms, mss, npts = take("<IIfBBHBBH")
        mw, mal, mh, ml = (take("<HHHH") if ver >= 2 else (0, 0, 0, 0))
        speeds = take("<BB") if ver >= VERSION_SPEED else (0, 0)
        pts = [take("<ff") for _ in range(npts)]
        edges.append({"from": a, "to": b, "length": length, "class": cls, "flags": flags, "name": name,
                      "speeds": speeds, "maxspeed": ms, "maxspeed_src": mss, "pts": pts, "maxweight_c": mw, "maxaxleload_c": mal,
                      "maxheight_cm": mh, "maxlength_cm": ml})
    (nr,) = take("<H")
    restr = [take("<IIIB") for _ in range(nr)]
    lanes = {}
    if ver >= 2:
        (nl,) = take("<I")
        for _ in range(nl):
            ei, nf, nb = take("<IBB")
            if ei >= len(edges):
                raise ValueError("lane block edge out of range")
            fwd = [take("<B")[0] for _ in range(nf)]
            bwd = [take("<B")[0] for _ in range(nb)]
            lanes[ei] = (fwd, bwd)
    via_way = []
    if ver >= VERSION_VIA_WAY:
        (count,) = take("<I")
        for _ in range(count):
            kind, length = take("<BH")
            path = take(f"<{length}I")
            validate_via_way(edges, kind, path)
            via_way.append((kind, path))
    if o != len(data):
        raise ValueError("trailing bytes")
    for i, e in enumerate(edges):
        e["lanes"] = lanes.get(i, ([], []))
    return {"names": names, "nodes": nodes, "edges": edges, "restrictions": restr,
            "via_way_restrictions": via_way, "lanes": lanes, "version": ver}


def _find_pbf(pbf: str | None = None) -> str:
    pbf_dir = os.path.join(REPO, "Data", "raw", "osm")
    if pbf:
        if not os.path.exists(pbf):
            raise SystemExit(f"missing .osm.pbf: {pbf}")
        return pbf
    pbfs = sorted(p for p in os.listdir(pbf_dir) if p.endswith(".osm.pbf")) if os.path.isdir(pbf_dir) else []
    if not pbfs:
        raise SystemExit(f"no .osm.pbf in {pbf_dir}: run tools/worldgen/fetch_osm.py first")
    return os.path.join(pbf_dir, pbfs[-1])


def _file_sha256(path: str) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def parse_osm_restriction_relation(rel_id: int, tags: dict[str, str], members: list[tuple[str, int, str]]) -> dict | None:
    """Normalize an OSM type=restriction / type=restriction:hgv relation for truck routing."""
    rtype = tags.get("type")
    if rtype not in ("restriction", "restriction:hgv"):
        return None
    kind_hgv = tags.get("restriction:hgv")
    kind_gen = tags.get("restriction")
    kind = kind_hgv or kind_gen or ""
    exc_raw = tags.get("except") or ""
    exc_tokens = {tok.strip().lower() for tok in exc_raw.split(";") if tok.strip()}
    hgv_exempt = ("hgv" in exc_tokens) and not kind_hgv
    hgv_only = (rtype == "restriction:hgv") or (bool(kind_hgv) and not kind_gen)
    fw = [r for t, r, role in members if t == "w" and role == "from"]
    tw = [r for t, r, role in members if t == "w" and role == "to"]
    vw = [r for t, r, role in members if t == "w" and role == "via"]
    vn = [r for t, r, role in members if t == "n" and role == "via"]
    row = {
        "id": int(rel_id),
        "restriction": "" if hgv_exempt else kind,
        "hgv_only": hgv_only,
        "from_way": fw[0] if fw else None,
        "to_way": tw[0] if tw else None,
        "via_node": vn[0] if len(vn) == 1 else None,
        "via_is_way": bool(vw),
    }
    if len(fw) > 1:
        row["from_ways"] = fw
    if len(tw) > 1:
        row["to_ways"] = tw
    if vw:
        row["via_ways"] = vw
    if kind_hgv and kind_gen and kind_hgv != kind_gen:
        row["restriction_general"] = kind_gen
    if hgv_exempt and kind:
        row["restriction_general"] = kind
        row["hgv_exempt"] = True
    if exc_raw:
        row["except"] = exc_raw
    if tags.get("restriction:conditional"):
        row["restriction_conditional"] = tags["restriction:conditional"]
    return row


def _relation_ways(row: dict) -> list[int]:
    out = []
    for k in ("from_ways", "to_ways", "via_ways"):
        if row.get(k):
            out.extend(row[k])
    for k in ("from_way", "to_way"):
        if row.get(k) is not None and row[k] not in out:
            out.append(row[k])
    return out


@dataclass
class RestrictionPbfAudit:
    sha256: str
    relations: dict[int, dict]
    ways: set[int]
    parking_aisles: set[int]
    invalid_members: set[int]


def read_pbf_restrictions(pbf: str, *, parking_aisles: set[int] | None = None,
                          audit: RestrictionPbfAudit | None = None) -> list[dict]:
    """Read turn relations and optionally collect way evidence from the same extract."""
    import osmium  # noqa: PLC0415  (only for the refresh)

    rows = []
    entities = osmium.osm.RELATION
    if parking_aisles is not None or audit is not None:
        entities |= osmium.osm.WAY
    for rel in osmium.FileProcessor(pbf, entities):
        if rel.is_way():
            if audit is not None:
                audit.ways.add(rel.id)
            if rel.tags.get("highway") == "service" and rel.tags.get("service") == "parking_aisle":
                if parking_aisles is not None:
                    parking_aisles.add(rel.id)
                if audit is not None:
                    audit.parking_aisles.add(rel.id)
            continue
        members = [(m.type, m.ref, m.role) for m in rel.members]
        row = parse_osm_restriction_relation(rel.id, dict(rel.tags), members)
        if row is not None:
            rows.append(row)
            if audit is not None:
                audit.relations[rel.id] = row
                if any((role in ("from", "to") and kind != "w") or
                       (role == "via" and kind not in ("n", "w")) for kind, _, role in members):
                    audit.invalid_members.add(rel.id)
    rows.sort(key=lambda r: r["id"])
    return rows


def filter_restrictions_for_graph(all_rels: list[dict], graph: dict) -> list[dict]:
    """Filter normalized restriction relations to those touching any osm_way in `graph`."""
    ways = {e.get("osm_way") for e in graph["edges"] if e.get("osm_way") is not None}
    rows = [r for r in all_rels if any(w in ways for w in _relation_ways(r))]
    rows.sort(key=lambda r: r["id"])
    return rows


def audit_unmapped(unmapped, rows, graph):
    """Separate relations with evidence in this graph from clipped OSM references."""
    nodes = {node.get("osm_node") for node in graph["nodes"]} - {None}
    ways = {edge.get("osm_way") for edge in graph["edges"]} - {None}
    local, clipped = [], []
    for row in rows:
        if row["id"] not in unmapped:
            continue
        from_ways = row.get("from_ways") or [row.get("from_way")]
        to_ways = row.get("to_ways") or [row.get("to_way")]
        via_node = row.get("via_node")
        if via_node is not None and not row.get("via_ways") and via_node not in nodes:
            # s25: the turn point of a node-via relation lies outside this graph (the neighbouring tile owns it)
            clipped.append(row["id"])
            continue
        touches = (via_node in nodes or ways.intersection(row.get("via_ways", [])) or
                   (ways.intersection(from_ways) and ways.intersection(to_ways)))
        (local if touches else clipped).append(row["id"])
    return local, clipped


def via_way_restrictions(unmapped, rows):
    """List unresolved via-way relations, which are reported as UNVERIFIED."""
    return sorted(row["id"] for row in rows
                  if row["id"] in unmapped and (row.get("via_is_way") or row.get("via_ways")))


def _way_endpoints(graph):
    osm_nodes = {node["id"]: node.get("osm_node") for node in graph["nodes"]}
    return {(edge.get("osm_way"), osm_nodes[node]) for edge in graph["edges"]
            for node in (edge["from"], edge["to"])}


def _simple_node_via(row):
    return (row.get("via_node") is not None and
            not any(row.get(k) for k in ("from_ways", "to_ways", "via_is_way", "via_ways")))


def source_unverified_restrictions(rows, raw_graph, graph, pbf):
    """Classify verified PBF limitations on simple node-via relations (ADR 0360)."""
    if not rows:
        return {}, {}
    approaches = _way_endpoints(raw_graph)
    graph_ways = {e.get("osm_way") for g in (raw_graph, graph) for e in g["edges"]} - {None}
    conditional, incomplete = {}, {}
    for row in rows:
        if not _simple_node_via(row):
            continue
        rid, via = row["id"], row["via_node"]
        source, target = row.get("from_way"), row.get("to_way")
        kind = row.get("restriction") or ""
        condition = row.get("restriction_conditional") or ""
        source_local = source in pbf.ways and (source, via) in approaches
        target_local = target in pbf.ways and (target, via) in approaches
        if (not kind and not row.get("restriction_general") and source_local and target_local and
                re.match(r"^(?:no|only)_[a-z_]+\s*@\s*\S", condition)):
            conditional[rid] = condition
        elif (kind.startswith(("no_", "only_")) and target_local and
              source not in pbf.ways and source not in graph_ways):
            incomplete[rid] = ("from", source)
        # A missing only_* target can still prohibit turns from a drivable source.
        elif kind.startswith("no_") and source_local and target not in pbf.ways and target not in graph_ways:
            incomplete[rid] = ("to", target)
    return conditional, incomplete


def non_routable_restrictions(unmapped, rows, raw_graph, graph, parking_aisles):
    """Resolve simple node-via restrictions whose manoeuvre cannot start or finish on the road graph."""
    absent_aisles = set(parking_aisles) - {edge.get("osm_way") for g in (raw_graph, graph) for edge in g["edges"]}
    if not absent_aisles:
        return []
    approaches = _way_endpoints(raw_graph)
    resolved = []
    for row in rows:
        if row["id"] not in unmapped or not _simple_node_via(row):
            continue
        via, source, target = row["via_node"], row.get("from_way"), row.get("to_way")
        kind = row.get("restriction", "")
        # A missing only_* target can still prohibit turns from a drivable source.
        if (source in absent_aisles and (target, via) in approaches and kind.startswith(("no_", "only_")) or
                target in absent_aisles and (source, via) in approaches and kind.startswith("no_")):
            resolved.append(row["id"])
    return resolved


def build_restrictions_doc(pbf_name: str, pbf_sha256: str, rows: list[dict], parking_aisles=()) -> dict:
    doc = {
        "schema": "truck-sim-pl/turn-restrictions/1",
        "source": pbf_name,
        "source_sha256": pbf_sha256,
        "license": "ODbL 1.0, © OpenStreetMap contributors",
        "note": "OSM type=restriction relations touching the region's ways. Turns without a relation are NOT verified "
                "(UNVERIFIED): absence in OSM does not mean the turn is legal.",
        "restrictions": rows,
    }
    member_aisles = sorted(set(parking_aisles).intersection(w for row in rows for w in _relation_ways(row)))
    if member_aisles:
        doc["parking_aisle_ways"] = member_aisles
    return doc


def refresh_restrictions(region_dir: str, graph: dict, pbf: str | None = None, *,
                         out_path: str | None = None,
                         preloaded: tuple[str, str, list[dict]] | None = None,
                         parking_aisles: set[int] | None = None) -> list[dict]:
    """Reads type=restriction relations touching the region's ways from the cached Geofabrik extract (pyosmium)."""
    if preloaded is not None:
        pbf_name, sha, all_rels = preloaded
    else:
        pbf_path = _find_pbf(pbf)
        pbf_name = os.path.basename(pbf_path)
        sha = _file_sha256(pbf_path)
        parking_aisles = set()
        all_rels = read_pbf_restrictions(pbf_path, parking_aisles=parking_aisles)
    rows = filter_restrictions_for_graph(all_rels, graph)
    doc = build_restrictions_doc(pbf_name, sha, rows, parking_aisles or ())
    dest = out_path or os.path.join(region_dir, "turn_restrictions.json")
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    text = json.dumps(doc, ensure_ascii=False, indent=1) + "\n"
    if not os.path.exists(dest) or open(dest, encoding="utf-8").read() != text:
        with open(dest, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    return rows


def discover_regions() -> list[str]:
    """All region directories under Data/Regions that have roads.graph.json."""
    reg_root = os.path.join(REPO, "Data", "Regions")
    return sorted(
        d for d in os.listdir(reg_root)
        if os.path.isfile(os.path.join(reg_root, d, "roads.graph.json"))
    )


def _run_region(region: str, args, preloaded: tuple[str, str, list[dict]] | None,
                parking_aisles: set[int], pbf_audit: RestrictionPbfAudit | None) -> int:
    rdir = os.path.join(REPO, "Data", "Regions", region)
    rpath = (os.path.join(args.restrictions_out_dir, region, "turn_restrictions.json")
             if args.restrictions_out_dir else os.path.join(rdir, "turn_restrictions.json"))
    if args.restrictions_only:
        with open(os.path.join(rdir, "roads.graph.json"), encoding="utf-8") as f:
            raw_graph = json.load(f)
        rows = refresh_restrictions(rdir, raw_graph, args.pbf, out_path=rpath, preloaded=preloaded,
                                    parking_aisles=parking_aisles)
        print(f"turn_restrictions {region}: {len(rows)} OSM relations -> {rpath}")
        return 0
    graph = load_graph(region)                 # ADR 0274: effective graph (authored carriageway splits)
    if args.refresh_restrictions:
        refresh_restrictions(rdir, graph, args.pbf, out_path=rpath, preloaded=preloaded, parking_aisles=parking_aisles)
    if os.path.exists(rpath):
        with open(rpath, encoding="utf-8") as file:
            doc = json.load(file)
    else:
        doc = {"restrictions": []}
        print("WARNING: no turn_restrictions.json - all turns treated as allowed (UNVERIFIED)")
    if pbf_audit is not None and doc.get("source_sha256") != pbf_audit.sha256:
        print(f"{region}: turn_restrictions.json source_sha256 does not match the audit PBF")
        return 1
    rows = doc["restrictions"]
    origin = read_origin(rdir)
    axes = {} if args.no_carriageway_axis else load_carriageway_axes(region, graph)
    t = build(graph, origin, rows, axes, load_closed_edges(region, graph))
    if args.strict_restrictions:
        with open(os.path.join(rdir, "roads.graph.json"), encoding="utf-8") as file:
            raw_graph = json.load(file)
        unmapped = set(t["unmapped_restrictions"])
        conditional, incomplete = {}, {}
        evidence_rows = rows
        aisle_ways = doc.get("parking_aisle_ways", ())
        if pbf_audit is not None:
            evidence_rows = [r for r in rows if r["id"] in unmapped and
                             r == pbf_audit.relations.get(r["id"]) and r["id"] not in pbf_audit.invalid_members]
            aisle_ways = pbf_audit.parking_aisles
            conditional, incomplete = source_unverified_restrictions(evidence_rows, raw_graph, graph, pbf_audit)
        non_routable = non_routable_restrictions(unmapped, evidence_rows, raw_graph, graph, aisle_ways)
        via_way = via_way_restrictions(unmapped, rows)
        local, clipped = audit_unmapped(unmapped.difference(non_routable, via_way, conditional, incomplete),
                                        rows, raw_graph)
        if non_routable:
            print(f"{region}: OSM restrictions on excluded parking aisles: {non_routable}")
        if via_way:
            print(f"{region}: unmapped via-way OSM restrictions (UNVERIFIED): {via_way}")
        if conditional:
            print(f"{region}: conditional-only OSM restrictions (UNVERIFIED): {conditional}")
        if incomplete:
            print(f"{region}: OSM restrictions with missing PBF members (UNVERIFIED): {incomplete}")
        print(f"{region}: unmapped OSM restrictions: local={local}, clipped references={clipped}")
        if local:
            return 1
    if t["closed_edges"]:
        print(f"closed (construction, ADR 0215): {len(t['closed_edges'])} edges left out of the routing graph: "
              + ", ".join(t["closed_edges"]))
    data = serialize(t)
    os.makedirs(args.out_dir, exist_ok=True)
    path = os.path.join(args.out_dir, region + "_route.bytes")
    with open(path, "wb") as f:
        f.write(data)
    oneway = sum(1 for e in t["edges"] if e["flags"] & F_ONEWAY)
    limited = sum(1 for e in t["edges"] if e["maxweight_c"] or e["maxaxleload_c"] or e["maxheight_cm"] or e["maxlength_cm"])
    hgv_dest = sum(1 for e in t["edges"] if e["flags"] & F_HGV_DESTINATION)
    lane_blocks = sum(1 for e in t["edges"] if e["lanes"][0] or e["lanes"][1])
    lane_dir = sum(1 for e in t["edges"] if any(e["lanes"][0]) or any(e["lanes"][1]))
    version = struct.unpack_from("<H", data, len(MAGIC))[0]
    print(f"KRTG v{version} {path}: {len(data) / 1024:.1f} KB, nodes {len(t['nodes'])}, edges {len(t['edges'])} "
          f"(oneway {oneway}, skipped {t['skipped_edges']}, carriageway-axis geometry {len(axes)}), "
          f"names {len(t['names'])}, "
          f"via-node {len(t['restrictions'])}, via-way {len(t['via_way_restrictions'])} "
          f"(OSM relations {len(rows)}, unmapped {len(t['unmapped_restrictions'])}), "
          f"limit-tagged edges {limited}, hgv=destination {hgv_dest}, lane blocks {lane_blocks} (with turn directions {lane_dir})")
    missing = set(t["unmapped_restrictions"])
    missing_via_way = [r["id"] for r in rows if (r.get("via_is_way") or r.get("via_ways")) and r["id"] in missing]
    if missing_via_way:
        print(f"UNVERIFIED unmapped via-way restrictions: {missing_via_way}")
    timed = sum(1 for e in t["edges"] if e["flags"] & F_HGV_TIMED)
    if timed or t["hgv_conditional_unparsed"]:
        print(f"hgv:conditional: {timed} edges with simple hour windows (flag only), "
              f"{len(t['hgv_conditional_unparsed'])} not parsed (not encoded):")
        for eid, val in t["hgv_conditional_unparsed"]:
            print(f"  UNPARSED hgv:conditional {eid}: {val!r}")
    r = t["reachability"]
    for eid, hgv, goods, weight_t in t["truck_access_unverified"]:
        print(f"  UNVERIFIED truck access {eid}: hgv={hgv}, goods={goods}, maxweight_t={weight_t}")
    print(f"reachability: {r['components']} strongly connected components (directed, one-way respected); "
          f"main component {r['main_nodes']} nodes / {r['main_edges']} edges; "
          f"off-reach (not drivable to from the main component) {r['off_nodes']} nodes / {r['off_edges']} edges "
          f"(sizes: {', '.join(str(s) for s in r['component_sizes'][:8])}{'...' if len(r['component_sizes']) > 8 else ''})")
    if r["off_streets"]:
        print("off-reach streets: " + ", ".join(r["off_streets"]))
    return 0


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--region", action="append", help="region ID (repeat for multiple regions)")
    ap.add_argument("--all", action="store_true", help="process all regions with Data/Regions/*/roads.graph.json")
    ap.add_argument("--refresh-restrictions", action="store_true")
    ap.add_argument("--strict-restrictions", action="store_true",
                    help="list unmapped relation IDs and fail before writing KRTG")
    ap.add_argument("--restrictions-only", action="store_true",
                    help="only extract/write turn_restrictions.json (implies --refresh-restrictions; skips *_route.bytes)")
    ap.add_argument("--restrictions-out-dir",
                    help="write turn_restrictions.json under <dir>/<region>/turn_restrictions.json instead of Data/Regions")
    ap.add_argument("--out-dir", default=OUT_DIR)
    ap.add_argument("--pbf", help="extract for refresh or SHA-verified strict audit "
                                  "(default for refresh: newest Data/raw/osm/*.osm.pbf)")
    ap.add_argument("--no-carriageway-axis", action="store_true",
                    help="keep the raw OSM axes as edge geometry (debug / comparison)")
    args = ap.parse_args(argv)
    if bool(args.region) == bool(args.all):
        ap.error("specify --region or --all")
    regions = discover_regions() if args.all else args.region
    preloaded = None
    parking_aisles = set()
    pbf_audit = None
    refresh = args.refresh_restrictions or args.restrictions_only
    if refresh or (args.strict_restrictions and args.pbf):
        pbf_path = _find_pbf(args.pbf)
        sha = _file_sha256(pbf_path)
        if args.strict_restrictions and not args.restrictions_only:
            pbf_audit = RestrictionPbfAudit(sha, {}, set(), set(), set())
            print(f"Strict audit PBF: {pbf_path}, SHA-256 {sha}")
        pbf_rows = read_pbf_restrictions(pbf_path, parking_aisles=parking_aisles if refresh else None, audit=pbf_audit)
        preloaded = (os.path.basename(pbf_path), sha, pbf_rows) if refresh else None
    result = 0
    for reg in regions:
        rc = _run_region(reg, args, preloaded, parking_aisles, pbf_audit)
        result = result or rc
    return result


if __name__ == "__main__":
    sys.exit(main())
