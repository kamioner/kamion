"""Route-level completeness of the GPS voice bank (audyt Astry pkt 15, task mistral-bank-glosu-s25).

No Unity, no new recordings. For every accepted cargo offer (surveyAccepted=true) of
`game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json` the route is planned leg by leg over the
built per-tile routing graphs (KRTG, `game/Assets/_Project/UI/Resources/CabDisplay/Nav/<tile>_route.bytes`)
stitched at the authored seam joins (EPSG:2180 -> tile-local via `Data/Regions/<tile>/region.yaml` origin).
Manoeuvres are classified like `RoutePlanner.BuildManeuvers` and the clip set `NavVoice.PlanBand` can order on
that route is computed for every distance band (superset over speeds) and diffed against the voice bank
(`gps_manifest.json` + the WAVs on disk).

The clip mapping is parsed from `NavVoice.cs` (single source of truth), the graphs with
`tools/worldgen/navgraph/build_route_graph.parse`. Equality of these offline routes with the in-game planner
is UNVERIFIED; the bank check is conservative (superset of bands), so a pass means every clip the game can
order on the route exists in the bank.
"""
from __future__ import annotations

import heapq
import importlib.util
import json
import math
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
NAV_DIR = ROOT / "game/Assets/_Project/UI/Resources/CabDisplay/Nav"
REGIONS = ROOT / "Data/Regions"
TRIPS = ROOT / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json"
NAV_VOICE_CS = ROOT / "game/Assets/_Project/Core/Navigation/NavVoice.cs"
MANIFEST = ROOT / "game/Assets/_Project/Audio/Voice/gps_manifest.json"
VOICE_DIR = ROOT / "game/Assets/_Project/Audio/Voice"

# Edge/node flags (RouteGraph.cs).
ONEWAY, ROUNDABOUT, NO_TRUCK, RESTRICTED, LINK, HGV_DEST, OFF_REACH = 1, 2, 4, 8, 16, 32, 64

# RoutePlanner constants (WORKING_VALUEs shared with the game code).
SNAP_M = 80.0          # SnapGoalM; the pickup/gate points sit off-road within pickupRadiusM
MERGE_TURNS_M = 30.0   # MergeTurnsM

_spec = importlib.util.spec_from_file_location(
    "build_route_graph", ROOT / "tools/worldgen/navgraph/build_route_graph.py")
brg = importlib.util.module_from_spec(_spec)
sys.modules.setdefault("build_route_graph", brg)
_spec.loader.exec_module(brg)

import yaml  # noqa: E402


def region_origin(tile: str) -> tuple[float, float]:
    r = yaml.safe_load((REGIONS / tile / "region.yaml").read_text(encoding="utf-8"))
    return float(r["origin"]["x"]), float(r["origin"]["y"])


class Krtg:
    """One tile's routing graph (KRTG bytes), region-local metres."""

    def __init__(self, tile: str):
        self.tile = tile
        data = brg.parse((NAV_DIR / f"{tile}_route.bytes").read_bytes())
        self.names = data["names"]
        self.nodes = data["nodes"]
        self.edges = data["edges"]
        self.restr = data["restrictions"]
        self.origin = region_origin(tile)
        self.cums = []
        for e in self.edges:
            pts = e["pts"]
            cums = [0.0]
            for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
                cums.append(cums[-1] + math.hypot(x1 - x0, y1 - y0))
            self.cums.append(cums)
        self.out: list[list[int]] = [[] for _ in self.nodes]
        for i, e in enumerate(self.edges):
            if not (e["flags"] & ONEWAY):
                self.out[e["to"]].append(i * 2 + 1)
            self.out[e["from"]].append(i * 2)

    def name_of(self, e: int) -> str | None:
        idx = self.edges[e]["name"]
        if idx == 0:
            return None
        n = self.names[idx] if idx < len(self.names) else ""
        return n or None

    def start_node(self, d: int) -> int:
        return self.edges[d >> 1]["to"] if d & 1 else self.edges[d >> 1]["from"]

    def end_node(self, d: int) -> int:
        return self.edges[d >> 1]["from"] if d & 1 else self.edges[d >> 1]["to"]

    def is_roundabout(self, e: int) -> bool:
        return bool(self.edges[e]["flags"] & ROUNDABOUT)

    def geom_len(self, e: int) -> float:
        return self.cums[e][-1]

    def point_along(self, d: int, s: float) -> tuple[float, float]:
        e = d >> 1
        pts = self.edges[e]["pts"]
        cums = self.cums[e]
        ln = cums[-1]
        t = max(0.0, min(ln, ln - s if d & 1 else s))
        for k in range(1, len(cums)):
            if cums[k] >= t:
                seg = cums[k] - cums[k - 1]
                if seg <= 1e-6:
                    return pts[k]
                f = (t - cums[k - 1]) / seg
                a, b = pts[k - 1], pts[k]
                if d & 1:
                    return (b[0] + (a[0] - b[0]) * f, b[1] + (a[1] - b[1]) * f)
                return (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
        return pts[-1]

    def direction_at(self, d: int, s: float, span: float) -> tuple[float, float]:
        ln = self.geom_len(d >> 1)
        a = max(0.0, min(ln, s - span))
        b = max(0.0, min(ln, s + span))
        if b - a < 1e-3:
            a, b = 0.0, ln
        p0, p1 = self.point_along(d, a), self.point_along(d, b)
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        m = math.hypot(dx, dy)
        return (dx / m, dy / m) if m > 1e-5 else (0.0, 1.0)

    def turn_allowed(self, in_e: int, via: int, out_e: int) -> bool:
        has_only = only_match = False
        for f, v, to, k in self.restr:
            if f != in_e or v != via:
                continue
            if k == 0:
                if to == out_e:
                    return False
            else:
                has_only = True
                if to == out_e:
                    only_match = True
        return not has_only or only_match

    def choices_at(self, node: int, in_directed: int) -> int:
        n = 0
        in_e = in_directed >> 1
        for d in self.out[node]:
            e = d >> 1
            if e == in_e:
                continue
            if not self.turn_allowed(in_e, node, e):
                continue
            n += 1
        return n

    def has_exit(self, node: int) -> bool:
        return any(not self.is_roundabout(d >> 1) for d in self.out[node])

    def edge_allowed(self, e: int, is_goal: bool, limits: tuple[int, int, int, int] | None) -> bool:
        f = self.edges[e]["flags"]
        if (f & (NO_TRUCK | HGV_DEST)) and not is_goal:
            return False
        if limits is not None:
            if self.edges[e]["maxweight_c"] and self.edges[e]["maxweight_c"] < limits[0]:
                return False
            if self.edges[e]["maxaxleload_c"] and self.edges[e]["maxaxleload_c"] < limits[1]:
                return False
            if self.edges[e]["maxheight_cm"] and self.edges[e]["maxheight_cm"] < limits[2]:
                return False
            if self.edges[e]["maxlength_cm"] and self.edges[e]["maxlength_cm"] < limits[3]:
                return False
        return True


def signed_turn(in_dir: tuple[float, float], out_dir: tuple[float, float]) -> float:
    """Signed angle in degrees, + = right (x east, y north), as RoutePlanner.SignedTurn."""
    cross = in_dir[0] * out_dir[1] - in_dir[1] * out_dir[0]
    dot = in_dir[0] * out_dir[0] + in_dir[1] * out_dir[1]
    return -math.degrees(math.atan2(cross, dot))


def classify(t: float) -> str:
    """RoutePath.Classify."""
    a = abs(t)
    if a >= 165:
        return "UTurn"
    right = t > 0
    if a < 45:
        return "SlightRight" if right else "SlightLeft"
    if a < 135:
        return "Right" if right else "Left"
    return "SharpRight" if right else "SharpLeft"


MAN_INDEX = {"Right": 1, "Left": 2, "SlightRight": 3, "SlightLeft": 4,
             "SharpRight": 5, "SharpLeft": 6, "UTurn": 7, "Roundabout": 8}
KM_INDEX = {"Right": 1, "Left": 2, "SlightRight": 3, "SlightLeft": 4, "Roundabout": 5}


def snap(g: Krtg, p: tuple[float, float], radius: float):
    """Nearest point on any edge geometry within radius: (dist, directed, along, to_end) or None."""
    best = None
    for i, e in enumerate(g.edges):
        pts = e["pts"]
        cums = g.cums[i]
        for k in range(len(pts) - 1):
            ax, ay = pts[k]
            bx, by = pts[k + 1]
            ex, ey = bx - ax, by - ay
            l2 = ex * ex + ey * ey
            if l2 <= 1e-9:
                continue
            f = max(0.0, min(1.0, ((p[0] - ax) * ex + (p[1] - ay) * ey) / l2))
            d = math.hypot(p[0] - (ax + ex * f), p[1] - (ay + ey * f))
            if d > radius:
                continue
            along = cums[k] + math.sqrt(l2) * f
            dirs = (i * 2,) if (e["flags"] & ONEWAY) else (i * 2, i * 2 + 1)
            for d_ in dirs:
                to_end = (g.geom_len(i) - along) if d_ % 2 == 0 else along
                if best is None or d < best[0]:
                    best = (d, d_, along, to_end)
    return best


def plan_leg(g: Krtg, entry: tuple[float, float], goal: tuple[float, float],
             limits: tuple[int, int, int, int] | None) -> list[int] | None:
    """Dijkstra over directed edges (length + turn cost, OSM turn restrictions, truck limits).

    Returns the directed-edge sequence of the leg, or None when there is no legal path.
    """
    s = snap(g, entry, SNAP_M)
    t = snap(g, goal, SNAP_M)
    if s is None or t is None:
        return None
    inf = float("inf")
    cost: dict[int, float] = {}
    parent: dict[int, int | None] = {}
    pq: list[tuple[float, int]] = []
    goal_edge = t[1] >> 1
    e = s[1] >> 1
    starts = [(s[1], s[3])]
    if not (g.edges[e]["flags"] & ONEWAY):
        starts.append((e * 2 + 1, s[2]))
    for d_, c0 in starts:
        if g.edge_allowed(d_ >> 1, False, limits):
            cost[d_] = c0
            parent[d_] = None
            heapq.heappush(pq, (c0, d_))

    def turn_cost(d1: int, d2: int) -> float:
        a = g.direction_at(d1, g.geom_len(d1 >> 1) - 6.0, 6.0)
        b = g.direction_at(d2, 6.0, 6.0)
        at = abs(signed_turn(a, b))
        if at < 30:
            return 0.0
        if at > 135:
            return 20.0
        return 6.0

    settled: set[int] = set()
    while pq:
        c, d = heapq.heappop(pq)
        if d in settled or c > cost.get(d, inf):
            continue
        settled.add(d)
        node = g.end_node(d)
        for d2 in g.out[node]:
            e2 = d2 >> 1
            if not g.edge_allowed(e2, e2 == goal_edge, limits):
                continue
            if not g.turn_allowed(d >> 1, node, e2):
                continue
            nc = c + g.edges[e2]["length"] + turn_cost(d, d2)
            if nc < cost.get(d2, inf):
                cost[d2] = nc
                parent[d2] = d
                heapq.heappush(pq, (nc, d2))
    cand = None
    for d_ in (goal_edge * 2, goal_edge * 2 + 1):
        if d_ in cost and (cand is None or cost[d_] < cost[cand]):
            cand = d_
    if cand is None:
        return None
    seq = []
    d = cand
    while d is not None:
        seq.append(d)
        d = parent.get(d)
    seq.reverse()
    return seq


def name_from(g: Krtg, seq: list[int], i: int) -> str | None:
    """RoutePlanner.NameFrom: first street name from directed edge i on (within the next 4 edges)."""
    for k in range(i, min(len(seq), i + 4)):
        n = g.name_of(seq[k] >> 1)
        if n:
            return n
    return None


def maneuvers(g: Krtg, seq: list[int]) -> list[dict]:
    """Port of RoutePlanner.BuildManeuvers (per leg; seam joins continue straight and are not manoeuvres)."""
    m = len(seq)
    mans: list[dict] = []
    cum = [0.0]
    for d in seq:
        cum.append(cum[-1] + g.edges[d >> 1]["length"])
    i = 1
    while i < m:
        prev, cur = seq[i - 1], seq[i]
        ep, ec = prev >> 1, cur >> 1
        node = g.start_node(cur)
        in_dir = g.direction_at(prev, g.geom_len(ep) - 8.0, 8.0)
        if g.is_roundabout(ec) and not g.is_roundabout(ep):
            j = i
            exits = 0
            while j < m and g.is_roundabout(seq[j] >> 1):
                if j > i and g.has_exit(g.start_node(seq[j])):
                    exits += 1
                j += 1
            turn = 0.0
            nm = g.name_of(ec)
            if j < m:
                exits += 1
                turn = signed_turn(in_dir, g.direction_at(seq[j], 8.0, 8.0))
                nm = name_from(g, seq, j)
            ring = None
            for k in range(i, j):
                ring = g.name_of(seq[k] >> 1)
                if ring:
                    break
            mans.append({"type": "Roundabout", "turn": turn, "exit": exits, "name": nm,
                         "ring": ring, "at": cum[i]})
            i = j
            continue
        if g.is_roundabout(ec):
            i += 1
            continue
        if g.choices_at(node, prev) <= 1:
            i += 1
            continue
        t = signed_turn(in_dir, g.direction_at(cur, 8.0, 8.0))
        at = abs(t)
        straightest = 180.0
        for d2 in g.out[node]:
            e2 = d2 >> 1
            if e2 == ep or e2 == ec or not g.turn_allowed(ep, node, e2):
                continue
            straightest = min(straightest, abs(signed_turn(in_dir, g.direction_at(d2, 8.0, 8.0))))
        if at < 25.0:
            if straightest > at + 20.0:
                i += 1
                continue
            mtype = "SlightRight" if t >= 0 else "SlightLeft"
        else:
            mtype = classify(t)
        nm = name_from(g, seq, i)
        if mans and mans[-1]["type"] != "Roundabout" and cum[i] - mans[-1]["at"] < MERGE_TURNS_M \
                and (mans[-1]["turn"] >= 0) == (t >= 0):
            mans[-1]["turn"] += t
            mans[-1]["type"] = classify(mans[-1]["turn"])
            mans[-1]["name"] = nm
            i += 1
            continue
        mans.append({"type": mtype, "turn": t, "exit": 0, "name": nm, "ring": None, "at": cum[i]})
        i += 1
    mans.append({"type": "Arrive", "turn": 0.0, "exit": 0, "name": None, "ring": None, "at": cum[-1]})
    return mans


# ---------------------------------------------------------------- NavVoice clip mapping (parsed from NavVoice.cs)

def _body(src: str, signature: str) -> str:
    start = src.index(signature)
    brace = src.index("{", start)
    depth = 0
    for i in range(brace, len(src)):
        if src[i] == "{":
            depth += 1
        elif src[i] == "}":
            depth -= 1
            if depth == 0:
                return src[brace:i + 1]
    raise ValueError("unbalanced braces in " + signature)


def load_voice_mapping():
    """(street->clip, ring prefixes, then-map, BandM, BandBlock, NowBand) parsed from NavVoice.cs."""
    src = NAV_VOICE_CS.read_text(encoding="utf-8")
    sb = _body(src, "public static VoiceClip StreetClip")
    street = {m.group(1): (int(m.group(2)), int(m.group(3)))
              for m in re.finditer(r'case "([^"]+)": return new VoiceClip\((\d+), (\d+)\);', sb)}
    nb = _body(src, "public static VoiceClip RoundaboutNominativeClip")
    rings = [(m.group(1), int(m.group(2)))
             for m in re.finditer(
                 r'StartsWith\("([^"]+)", System\.StringComparison\.Ordinal\)\) return new VoiceClip\(15, (\d+)\)',
                 nb)]
    tb = _body(src, "public static VoiceClip ThenClip")
    then = {m.group(1): int(m.group(2))
            for m in re.finditer(r'case Maneuver\.(\w+): return new VoiceClip\(8, (\d+)\);', tb)}
    band_m = [float(x.strip().rstrip("f")) for x in re.search(r"BandM = \{([^}]*)\}", src).group(1).split(",")]
    band_block = [int(x) for x in re.search(r"BandBlock = \{([^}]*)\}", src).group(1).split(",")]
    now_band = int(re.search(r"NowBand = (\d+)", src).group(1))
    return street, rings, then, band_m, band_block, now_band


STREET, RINGS, THEN, BAND_M, BAND_BLOCK, NOW_BAND = load_voice_mapping()


def street_clip(name: str | None) -> tuple[int, int] | None:
    return STREET.get(name) if name else None


def ring_clip(ring: str | None) -> tuple[int, int] | None:
    if not ring:
        return None
    for prefix, idx in RINGS:
        if ring.startswith(prefix):
            return (15, idx)
    return None


def exit_clip(turn: float, exit_: int) -> tuple[int, int]:
    if abs(turn) > 150:
        return (7, 6)
    if 1 <= exit_ <= 5:
        return (7, exit_)
    return (7, 7)


def then_clip(mtype: str | None) -> tuple[int, int] | None:
    i = THEN.get(mtype or "", 0)
    return (8, i) if i else None


def man_index_km(mtype: str, two_km: bool) -> int:
    i = KM_INDEX.get(mtype, 0)
    return 0 if i == 0 else i + (5 if two_km else 0)


def plan_band(mtype: str, band: int, street: str | None, ring: str | None, then_type: str | None,
              turn: float, exit_: int) -> list[tuple[int, int]]:
    """Port of NavVoice.PlanBand: clips of one manoeuvre at one distance band (band -1 = no distance sentence)."""
    clips: list[tuple[int, int]] = []
    if mtype == "Arrive":
        return [(10, 11)] if band == NOW_BAND else []
    if band >= 0:
        blk = BAND_BLOCK[band]
        if blk == 6:
            idx = man_index_km(mtype, band == 0)
            if idx == 0:
                blk = 5
                idx = MAN_INDEX.get(mtype, 0)
        else:
            idx = MAN_INDEX.get(mtype, 0)
        if mtype == "Continue":
            clips.append((10, 5))
        elif idx > 0:
            clips.append((blk, idx))
        if mtype == "Roundabout":
            clips.append(exit_clip(turn, exit_))
            rc = ring_clip(ring)
            if rc:
                clips.append(rc)
    sc = street_clip(street)
    if sc:
        clips.append(sc)
    tc = then_clip(then_type)
    if tc:
        clips.append(tc)
    return clips


# ---------------------------------------------------------------- routes of the accepted offers

def accepted_trips() -> list[dict]:
    trips = json.loads(TRIPS.read_text(encoding="utf-8"))["trips"]
    return [t for t in trips if t.get("surveyAccepted")]


def trip_legs(trip: dict) -> list[tuple[str, tuple[float, float], tuple[float, float]]]:
    """(tile, entry EPSG:2180, exit EPSG:2180) per leg: pickup -> seam joins -> goal."""
    tiles = trip["tiles"]
    joins = trip["joins"]
    legs = []
    for k, tile in enumerate(tiles):
        entry = (trip["pickupX"], trip["pickupY"]) if k == 0 else (joins[k - 1]["x"], joins[k - 1]["y"])
        exit_ = (trip["goalX"], trip["goalY"]) if k == len(tiles) - 1 else (joins[k]["x"], joins[k]["y"])
        legs.append((tile, entry, exit_))
    return legs


def route_required_clips(trip: dict, cache: dict[str, Krtg] | None = None) -> tuple[set[tuple[int, int]], dict]:
    """Plan the offer's route and return (required clip keys, report).

    The required set is a superset over all distance bands and lane guidance, so it covers every speed.
    """
    cache = cache if cache is not None else {}
    gross = trip.get("grossKg") or trip.get("maxGrossKg") or 40000
    limits = (math.ceil(gross / 10), 1150, 400, 1647)  # RoutePlanner truck defaults
    req: set[tuple[int, int]] = set()
    mans_all: list[dict] = []
    legs_info: list[dict] = []
    for tile, entry, exit_ in trip_legs(trip):
        if tile not in cache:
            cache[tile] = Krtg(tile)
        g = cache[tile]
        ox, oy = g.origin
        local_entry = (entry[0] - ox, entry[1] - oy)
        local_exit = (exit_[0] - ox, exit_[1] - oy)
        seq = plan_leg(g, local_entry, local_exit, limits)
        relaxed = False
        if seq is None:
            seq = plan_leg(g, local_entry, local_exit, None)
            relaxed = True
        if seq is None:
            raise ValueError(f"{trip['id']}: no legal path in tile {tile}")
        mans = maneuvers(g, seq)
        used = {d >> 1 for d in seq}
        if any(g.edges[i]["lanes"][0] or g.edges[i]["lanes"][1] for i in used):
            req.update({(9, i) for i in range(1, 6)})
        if len(seq) > 1:
            req.add((10, 5))  # "Jedz prosto." (Continue) can be ordered on a leg
        for k, man in enumerate(mans):
            then_type = mans[k + 1]["type"] if k + 1 < len(mans) else None
            for band in (-1, *range(len(BAND_M) + 1)):
                req.update(plan_band(man["type"], band, man["name"], man["ring"], then_type,
                                     man["turn"], man["exit"]))
        mans_all += mans
        legs_info.append({"tile": tile, "edges": len(seq),
                          "length_m": round(sum(g.edges[d >> 1]["length"] for d in seq), 1),
                          "relaxed": relaxed})
    names = sorted({m["name"] for m in mans_all if m["name"]})
    rings = sorted({m["ring"] for m in mans_all if m["ring"]})
    report = {
        "id": trip["id"], "legs": legs_info,
        "length_m": round(sum(leg["length_m"] for leg in legs_info), 1),
        "maneuvers": len(mans_all),
        "required_clips": sorted(f"GPS_B{b:02d}_{i:02d}" for b, i in req),
        "street_names": names,
        "ring_names": rings,
        "names_without_pack_clip": sorted(
            [n for n in names if street_clip(n) is None] + [r for r in rings if ring_clip(r) is None]),
    }
    return req, report


def bank() -> dict:
    """Voice bank as shipped: manifest keys + WAV presence/SHA-256 on disk."""
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    clips = manifest["clips"]
    keys = {(c["block"], c["index"]) for c in clips}
    wav_ok, wav_bad = [], []
    for c in clips:
        k = f"GPS_B{c['block']:02d}_{c['index']:02d}"
        wav = VOICE_DIR / "Gps" / f"{k}.wav"
        if not wav.is_file():
            wav_bad.append((k, "missing WAV"))
            continue
        data = wav.read_bytes()
        import hashlib
        if data[:4] != b"RIFF" or data[8:12] != b"WAVE" or len(data) <= 1000:
            wav_bad.append((k, "not RIFF/WAVE or too small"))
        elif hashlib.sha256(data).hexdigest() != c["sha256"].lower():
            wav_bad.append((k, "SHA-256 mismatch"))
        else:
            wav_ok.append(k)
    return {"manifest_keys": keys, "clip_count": manifest["clip_count"],
            "wav_ok": wav_ok, "wav_bad": wav_bad}


def check_all() -> dict:
    """Full check: every accepted offer's route vs the bank. Returns the report dict."""
    b = bank()
    report = {"bank_clip_count": b["clip_count"], "wav_ok": len(b["wav_ok"]),
              "wav_bad": [f"{k}: {why}" for k, why in b["wav_bad"]], "routes": {}}
    cache: dict[str, Krtg] = {}
    all_missing: set[tuple[int, int]] = set()
    for trip in accepted_trips():
        req, r = route_required_clips(trip, cache)
        missing = sorted(req - b["manifest_keys"])
        all_missing |= set(missing)
        r["missing"] = [f"GPS_B{b_:02d}_{i:02d}" for b_, i in missing]
        report["routes"][trip["id"]] = r
    report["all_missing"] = sorted(f"GPS_B{b_:02d}_{i:02d}" for b_, i in all_missing)
    return report


if __name__ == "__main__":
    print(json.dumps(check_all(), indent=1, ensure_ascii=False))
