"""Canonical road graph for a tile, from OSM (ODbL) with per-field provenance + confidence.

Graph model
  node  = OSM node that is a way end, shared by >= 2 drivable ways, or a synthetic tile-boundary cut.
  edge  = directed-agnostic piece of one OSM way between two graph nodes (direction rules in `oneway`).
Every attribute in `edge.attrs` is {"v": value, "src": provenance, "conf": confidence}:
  src  ∈ osm | derived | default | bdot10k | authored_override
  conf ∈ high | medium | low
`edge.low_confidence` lists attribute names whose conf == "low" (= must be checked / photographed).

Defaults (WORKING_VALUE, documented, never silent):
  maxspeed  50 km/h when no speed tag or authored value is available, independent of the built-up zone, conf low
  lanes     1 per direction (oneway: 1; two-way: 2) except trunk/primary two-way = 2, conf low
  surface   asphalt, conf low
  oneway    no (unless implied by junction=roundabout / motorway), conf medium
"""

from __future__ import annotations

import json
import math
import re
from collections import defaultdict
from dataclasses import dataclass
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import LineString

from roads import standards

DRIVABLE = {
    "motorway", "motorway_link", "trunk", "trunk_link", "primary", "primary_link",
    "secondary", "secondary_link", "tertiary", "tertiary_link", "unclassified",
    "residential", "living_street", "service",
}
# ADR 0164: truck-limit tags beyond maxweight/maxheight/hgv. They must reach roads.graph.json (and from there KRTG v2,
# navgraph/build_route_graph.py) - dropping them silently made the GPS route a 11.5 t drive axle over maxaxleload=10 roads.
# Every tag here must also be extracted by osm_extract.ROAD_TAGS (test_truck_tags_0164 keeps both lists in sync).
TRUCK_LIMIT_TAGS = ("maxaxleload", "maxlength", "maxweight:hgv", "hgv:conditional", "maxgvweightrating:hgv")
# ADR 0272: OSM shoulder tags -> roads.xsec (no kerb on that side, width, paved / ground). Must also be in
# osm_extract.ROAD_TAGS (tests/gis/test_rural_xsec_0272.py keeps both in sync).
SHOULDER_TAGS = ("shoulder", "shoulder:width", "shoulder:surface")
# Retained by osm_extract so an authored fallback yields to later OSM speed evidence.
SPEED_OVERRIDE_TAGS = ("maxspeed:forward", "maxspeed:backward", "maxspeed:conditional",
                       "maxspeed:forward:conditional", "maxspeed:backward:conditional", "maxspeed:hgv",
                       "maxspeed:type", "maxspeed:source", "source:maxspeed",
                       "source:maxspeed:forward", "source:maxspeed:backward", "zone:traffic")
# OSM tags of a restriction node (hgv=no / maxgvweightrating:hgv on a way node, ADR 0164 style), propagated onto
# the ways through the node by build() below. direction/side say which carriageway the sign governs.
NODE_RESTRICTION_TAGS = ("hgv", "maxgvweightrating:hgv", "maxgvweightrating:hgv:conditional",
                         "maxweight", "maxheight", "goods", "access", "direction", "side")
RAW_TAGS = ("name", "ref", "lanes", "lanes:forward", "lanes:backward", "turn:lanes", "turn:lanes:forward",
            "turn:lanes:backward", "maxspeed", "oneway", "junction", "surface", "bridge", "tunnel", "layer",
            "width", "maxweight", "maxheight", "hgv", "access", "service", "destination", "destination:ref", "int_ref",
            "goods", "toll:hgv", *TRUCK_LIMIT_TAGS, *SHOULDER_TAGS, *SPEED_OVERRIDE_TAGS)
GRAPH_SCHEMA = "truck-sim-pl/road-graph/1"
AUTHORED_SPEEDS = Path(__file__).resolve().parents[2] / "Data/Overrides/maxspeed.authored.json"
AUTHORED_TRUCK_ACCESS = AUTHORED_SPEEDS.with_name("truck_access.authored.json")

# ADR 0219: graph ids, minted only here and parsed only by the helpers below (never `lstrip`, which strips a SET of
# characters, not a prefix). Two node formats exist in every region (checked over Data/Regions/*/roads.graph.json):
#   n<osm_node>                       OSM node inside the tile (way end or shared by >= 2 drivable ways)
#   B<edge_id>:<k><s|e>               synthetic tile-boundary cut: start (s) / end (e) of piece k of edge
#                                     <edge_id> = w<osm_way>:<osm_node_a>-<osm_node_b> clipped by the tile; it has
#                                     NO OSM node (the cut lies between nodes a and b of the way)
# Edge ids: w<osm_way>:<osm_node_a>-<osm_node_b>, with a #<k> suffix when the tile cuts the piece into several.
_NODE_OSM = re.compile(r"n(\d+)")
_NODE_BOUNDARY = re.compile(r"B(w(\d+):(\d+)-(\d+)):(\d+)([se])")
_EDGE = re.compile(r"w(\d+):(\d+)-(\d+)(?:#(\d+))?")


@dataclass(frozen=True)
class NodeRef:
    """Parsed graph node id. kind 'osm': osm_node set. kind 'boundary': osm_node None; osm_way / way_nodes / piece /
    end describe the clipped edge the synthetic cut belongs to."""
    id: str
    kind: str                                   # "osm" | "boundary"
    osm_node: int | None = None
    osm_way: int | None = None
    way_nodes: tuple[int, int] | None = None
    piece: int | None = None
    end: str | None = None                      # "s" | "e"


def osm_node_id(osm_node) -> str:
    return f"n{osm_node}"


def boundary_node_id(edge_id: str, piece: int, end: str) -> str:
    return f"B{edge_id}:{piece}{end}"


def parse_node_id(nid) -> NodeRef:
    """ADR 0219: the one parser of graph node ids; raises ValueError on an unknown format (never guesses)."""
    s = str(nid)
    m = _NODE_OSM.fullmatch(s)
    if m:
        return NodeRef(s, "osm", osm_node=int(m.group(1)))
    m = _NODE_BOUNDARY.fullmatch(s)
    if m:
        return NodeRef(s, "boundary", osm_way=int(m.group(2)), way_nodes=(int(m.group(3)), int(m.group(4))),
                       piece=int(m.group(5)), end=m.group(6))
    raise ValueError(f"unknown road-graph node id {s!r} (expected n<osm_node> or B<edge_id>:<k>s|e)")


def edge_osm_way(eid) -> int:
    """ADR 0219: OSM way id of a graph edge id (w<way>:<a>-<b>[#k]); raises ValueError on an unknown format."""
    m = _EDGE.fullmatch(str(eid))
    if not m:
        raise ValueError(f"unknown road-graph edge id {eid!r} (expected w<osm_way>:<a>-<b>[#k])")
    return int(m.group(1))
# BDOT10k MATERIALNAWIERZCHNI -> OSM surface (used only when OSM has no surface tag)
BDOT_SURFACE = {"masa bitumiczna": "asphalt", "kostka prefabrykowana": "paving_stones", "beton": "concrete",
                "płyty betonowe": "concrete:plates", "grunt naturalny": "ground", "żwir": "gravel",
                "kostka kamienna": "sett", "tłuczeń": "compacted"}


def _num(v):
    try:
        return float(str(v).split(";")[0].strip().replace(",", "."))
    except (TypeError, ValueError):
        return None


def _a(v, src, conf):
    return {"v": v, "src": src, "conf": conf}


def load_authored_speeds(path=AUTHORED_SPEEDS) -> dict:
    data = json.loads(path.read_text(encoding="utf-8"))
    return {int(way): entry for entry in data["entries"] for way in entry["osm_ways"]}


def load_authored_truck_access(path=AUTHORED_TRUCK_ACCESS) -> dict:
    data = json.loads(path.read_text(encoding="utf-8"))
    by_way = defaultdict(dict)
    for entry in data["entries"]:
        tag = entry["tag"]
        for way in entry["osm_ways"]:
            if tag in by_way[way]:
                raise ValueError(f"duplicate truck override for OSM way {way}, tag {tag}")
            by_way[way][tag] = entry
    return dict(by_way)


def edge_attrs(tags: dict, length_m: float, authored_speed: dict | None = None,
               authored_truck_access: dict | None = None) -> dict:
    hw = tags["highway"]
    a: dict[str, dict] = {"highway": _a(hw, "osm", "high")}
    for k in ("name", "ref"):
        if tags.get(k):
            a[k] = _a(tags[k], "osm", "high")
    # oneway
    ow = tags.get("oneway")
    implied = tags.get("junction") in ("roundabout", "circular") or hw in ("motorway", "motorway_link")
    if ow in ("yes", "true", "1"):
        a["oneway"] = _a("yes", "osm", "high")
    elif ow == "-1":
        a["oneway"] = _a("-1", "osm", "high")
    elif ow == "no":
        a["oneway"] = _a("no", "osm", "high")
    elif implied:
        a["oneway"] = _a("yes", "derived", "high")
    else:
        a["oneway"] = _a("no", "default", "medium")
    one = a["oneway"]["v"] != "no"
    # lanes
    if tags.get("lanes") and _num(tags["lanes"]):
        a["lanes"] = _a(int(_num(tags["lanes"])), "osm", "high")
    else:
        a["lanes"] = _a(1 if one else 2, "default", "low")
    for k in ("lanes:forward", "lanes:backward"):
        if tags.get(k) and _num(tags[k]):
            a[k] = _a(int(_num(tags[k])), "osm", "high")
    # turn lanes: only meaningful on approaches; absence is low confidence only on major roads
    for k in ("turn:lanes", "turn:lanes:forward", "turn:lanes:backward"):
        if tags.get(k):
            a[k] = _a(tags[k], "osm", "high")
    if not any(k in a for k in ("turn:lanes", "turn:lanes:forward", "turn:lanes:backward")) and \
            hw in ("trunk", "primary", "secondary", "tertiary", "trunk_link", "primary_link"):
        a["turn:lanes"] = _a(None, "default", "low")
    # maxspeed
    ms = tags.get("maxspeed")
    if ms and _num(ms):
        a["maxspeed"] = _a(int(_num(ms)), "osm", "high")
    elif ms:  # e.g. "PL:urban"
        a["maxspeed"] = _a(50 if "urban" in ms else None, "derived", "medium")
    elif hw == "living_street":
        a["maxspeed"] = _a(20, "derived", "high")
    elif (authored_speed and hw == authored_speed["highway"] and tags.get("ref") == authored_speed["ref"]
          and tags.get("lanes") == authored_speed["lanes"] and tags.get("bridge") == authored_speed["bridge"]
          and not one and not tags.get("junction")
          and not any(tags.get(k) for k in SPEED_OVERRIDE_TAGS)):
        a["maxspeed"] = _a(authored_speed["kmh"], "authored_override", "low")
    else:
        a["maxspeed"] = _a(50, "default", "low")
    # Keep numeric km/h in OSM way order. The shared GPS field cannot encode
    # asymmetric speeds, so never promote one direction to both.
    for key in ("maxspeed:forward", "maxspeed:backward"):
        raw = tags.get(key)
        if isinstance(raw, str) and raw.isascii() and raw.isdecimal() and int(raw) > 0:
            a[key] = _a(int(raw), "osm", "high")
    # vehicle-class limit (S8: maxspeed=120, maxspeed:hgv=80). The shared GPS field stays `maxspeed`; the truck
    # route/start route reads this via truck_maxspeed() - the B-33_120 sign stays the general sign.
    raw = tags.get("maxspeed:hgv")
    if isinstance(raw, str) and raw.isascii() and raw.isdecimal() and int(raw) > 0:
        a["maxspeed:hgv"] = _a(int(raw), "osm", "high")
    # surface
    a["surface"] = _a(tags["surface"], "osm", "high") if tags.get("surface") else _a("asphalt", "default", "low")
    # structure / layering
    br = tags.get("bridge")
    if br and br != "no":
        a["bridge"] = _a(br, "osm", "high")
        if tags.get("layer") is None:
            a["layer"] = _a(1, "default", "low")   # bridge without layer = QA issue (docs/05 §4.12)
    if tags.get("tunnel") and tags["tunnel"] != "no":
        a["tunnel"] = _a(tags["tunnel"], "osm", "high")
    if tags.get("layer") is not None and _num(tags["layer"]) is not None:
        a["layer"] = _a(int(_num(tags["layer"])), "osm", "high")
    if tags.get("width") and _num(tags["width"]):
        a["width"] = _a(_num(tags["width"]), "osm", "medium")
    for k in ("junction", "maxweight", "maxheight", "hgv", "goods", "access", "service", "destination", "destination:ref",
              *TRUCK_LIMIT_TAGS, *SHOULDER_TAGS):
        if tags.get(k):
            a[k] = _a(tags[k], "osm", "high")
    # PTB2022 design minimum for the road being driven. It is never a measured clearance or a posted limit.
    cls = standards.road_class(hw)
    if hw in ("trunk", "trunk_link") and re.search(r"(?:^|;)\s*S[0-9]+\s*(?:;|$)", tags.get("ref") or ""):
        cls = "S"
    a["design_clearance_m"] = _a(standards.clearance_height(cls), "default", "low")
    if tags.get("toll:hgv"):
        a["toll:hgv:osm"] = _a(tags["toll:hgv"], "osm", "high")
    for tag, entry in (authored_truck_access or {}).items():
        a[tag] = {**_a(entry["value"], "authored_override", entry["confidence"]), "override": entry["id"]}
    return a


def truck_maxspeed(attrs: dict) -> float:
    """Limit for the truck route: maxspeed:hgv when the way tags a vehicle-class limit (e.g. S8 120/80),
    else the common maxspeed. Works on graph-JSON attrs ({v, src, conf}) and on edge_attrs output alike."""
    def _f(k):
        v = (attrs.get(k) or {}).get("v")
        try:
            return float(v) if v is not None else None
        except (TypeError, ValueError):
            return None
    hgv, ms = _f("maxspeed:hgv"), _f("maxspeed")
    if hgv:
        return hgv
    return ms or 0.0


def build(roads, points, bbox, bdot_roads=None, drop_service=(), drop_ways=(), authored_speeds=None,
          authored_truck_access=None, clip_area=None) -> dict:
    """roads: GeoDataFrame from osm_extract (EPSG:2180) with node_ids; points: OSM point layer.
    drop_service / drop_ways (ADR 0204, per-region graph_filter.authored.json): extra `service=*` values and OSM way
    ids left out of the drivable graph (house driveways mapped every ~12 m break the junction generator).
    authored_speeds: speed fallbacks keyed by OSM way id, shared by all tiles.
    authored_truck_access: restrictions and tolls keyed by OSM way id, shared by all tiles."""
    authored_speeds = authored_speeds or {}
    authored_truck_access = authored_truck_access or {}
    x0, y0, x1, y1 = bbox
    tile = shapely.box(*bbox)
    if clip_area is not None:
        tile = tile.intersection(clip_area)
    drv = roads[roads.highway.isin(DRIVABLE)]
    drv = drv[drv.geometry.intersects(tile.buffer(1.0))]
    drv = drv[~drv.service.isin(["parking_aisle", "drive-through"]) | drv.service.isna()]
    if drop_service:
        drv = drv[~((drv.highway == "service") & drv.service.isin(list(drop_service)))]
    if drop_ways:
        drv = drv[~drv.osm_id.isin([int(v) for v in drop_ways])]

    # which OSM nodes are graph nodes
    use = defaultdict(int)
    for nids in drv.node_ids:
        for i, n in enumerate(nids):
            use[n] += 2 if i in (0, len(nids) - 1) else 1
    is_graph = {n for n, c in use.items() if c >= 2}

    # Only unambiguous signs on a single way. A matched pair bounds a zone
    # even across side streets. A lone sign stops at the next graph cut.
    signs = {}
    if "traffic_sign" in points:
        for _, point in points[points.traffic_sign.notna()].iterrows():
            node = int(point.osm_id)
            direction = point.get("traffic_sign:direction") or point.get("direction")
            if use[node] != 1 or direction not in ("forward", "backward"):
                continue
            sign = point.traffic_sign
            match = re.fullmatch(r"(?:PL:)?B-33\(([0-9]+)\)", sign)
            value = match[1] if match else point.get("maxspeed") if sign == "maxspeed" else None
            if value and str(value).isascii() and str(value).isdecimal() and int(value) > 0:
                signs[node] = (direction, int(value))
    is_graph.update(signs)

    # Restriction nodes (hgv=no, maxgvweightrating:hgv, ... on a way node): the node tags govern the way(s)
    # through the node, in the tagged direction (forward unless stated; a backward-only restriction is not
    # representable on the single stored attrs set and is only reported). A "none @ delivery" conditional on
    # maxgvweightrating:hgv keeps the delivery exception (goods=delivery) that build_route_graph honours.
    # The nodes also become graph cuts (is_graph below) so the tag lands only on pieces FORWARD of the sign,
    # never on the piece before it (helium-przeglad-znaki-s25 B4).
    node_restr = {}
    rcols = [k for k in NODE_RESTRICTION_TAGS if k in getattr(points, "columns", ())]
    if rcols and len(points):
        for rec in points.to_dict("records"):
            t = {k: rec[k] for k in rcols
                 if rec.get(k) is not None and not (isinstance(rec[k], float) and math.isnan(rec[k]))}
            if "hgv" in t or "maxgvweightrating:hgv" in t:
                node_restr[int(rec["osm_id"])] = t
    is_graph.update(node_restr)
    nodes: dict[str, dict] = {}
    edges: list[dict] = []

    def add_node(nid: str, xy, **kw):
        if nid not in nodes:
            nodes[nid] = {"id": nid, "x": round(xy[0], 3), "y": round(xy[1], 3), **kw}

    for row in drv.sort_values("osm_id").itertuples():
        tags = {"highway": row.highway}
        src = roads.loc[row.Index]  # itertuples mangles 'turn:lanes' etc.; read the frame row
        for k in RAW_TAGS:
            if k in roads.columns and src[k] is not None and not (isinstance(src[k], float) and math.isnan(src[k])):
                tags[k] = src[k]
        authored_speed = authored_speeds.get(int(row.osm_id))
        truck_access = authored_truck_access.get(int(row.osm_id))
        coords = list(row.geometry.coords)
        nids = row.node_ids
        cut = [0] + [i for i in range(1, len(nids) - 1) if nids[i] in is_graph] + [len(nids) - 1]
        # restriction nodes on THIS way, as (index in nids, tags) — avoids scanning all nodes per edge
        way_restr = [(i, node_restr[n]) for i, n in enumerate(nids) if n in node_restr]
        limits = defaultdict(dict)
        posted = [(i, signs[nids[idx]]) for i, idx in enumerate(cut) if nids[idx] in signs]
        for j, (i, (direction, value)) in enumerate(posted):
            if (direction == "forward" and j + 1 < len(posted)
                    and posted[j + 1][1] == ("backward", value)):
                for part in range(i, posted[j + 1][0]):
                    limits[part].update(forward=value, backward=value)
            else:
                limits[i if direction == "forward" else i - 1][direction] = value
        for part, (a_i, b_i) in enumerate(zip(cut, cut[1:])):
            pts = coords[a_i:b_i + 1]
            line = LineString(pts)
            if not line.intersects(tile):
                continue
            na, nb = osm_node_id(nids[a_i]), osm_node_id(nids[b_i])
            eid = f"w{row.osm_id}:{nids[a_i]}-{nids[b_i]}"
            pieces = [line] if tile.contains(line) else [g for g in getattr(line.intersection(tile), "geoms",
                                                                            [line.intersection(tile)])
                                                      if g.geom_type == "LineString" and g.length > 0.01]
            for k, piece in enumerate(pieces):
                pc = list(piece.coords)
                s_inside = math.dist(pc[0], pts[0]) < 1e-6
                e_inside = math.dist(pc[-1], pts[-1]) < 1e-6
                sid = na if s_inside else boundary_node_id(eid, k, "s")
                tid = nb if e_inside else boundary_node_id(eid, k, "e")
                add_node(sid, pc[0], **({"osm_node": int(nids[a_i])} if s_inside else {"boundary": True}))
                add_node(tid, pc[-1], **({"osm_node": int(nids[b_i])} if e_inside else {"boundary": True}))
                length = piece.length
                attrs = edge_attrs(tags, length, authored_speed, truck_access)
                if part in limits and not tags.get("maxspeed"):
                    for direction, value in limits[part].items():
                        attrs.setdefault("maxspeed:" + direction, _a(value, "osm", "high"))
                    if attrs.get("maxspeed:forward") == attrs.get("maxspeed:backward"):
                        attrs["maxspeed"] = attrs["maxspeed:forward"]
                # restriction nodes: with the node now a graph cut, `ri >= b_i` skips the piece ENDING at
                # the sign; only pieces forward of it inherit the tag (B4 fix). direction=backward alone is
                # not representable on the single stored attrs set (reported only); "forward;backward"
                # governs the whole way, both pieces.
                for ri, rt in way_restr:
                    d = str(rt.get("direction", "forward"))
                    if d == "backward":
                        continue
                    both = "forward" in d and "backward" in d
                    if not both and ri >= b_i:
                        continue
                    for k, v in rt.items():
                        if k not in ("direction", "side"):
                            attrs[k] = _a(v, "osm", "high")
                    if "delivery" in str(rt.get("maxgvweightrating:hgv:conditional", "")):
                        attrs["goods"] = _a("delivery", "osm", "high")
                edges.append({
                    "id": eid if len(pieces) == 1 else f"{eid}#{k}",
                    "osm_way": int(row.osm_id), "from": sid, "to": tid, "length_m": round(length, 3),
                    "geometry": [[round(x, 3), round(y, 3)] for x, y in pc],
                    "clipped": not (s_inside and e_inside),
                    "attrs": attrs,
                    "low_confidence": sorted(k2 for k2, v in attrs.items() if v["conf"] == "low"),
                })

    # node features from OSM points (traffic signals, crossings, give way/stop)
    pt_by_osm = {}
    for prow in points.itertuples():
        pt_by_osm[int(prow.osm_id)] = prow.kind
    for n in nodes.values():
        if "osm_node" in n and n["osm_node"] in pt_by_osm:
            n["feature"] = pt_by_osm[n["osm_node"]]
    # node features also live on intermediate vertices: attach signals to nearest graph node <= 15 m
    signals = points[points.kind == "highway=traffic_signals"]
    if len(signals):
        ids = sorted(nodes)
        xy = np.array([[nodes[i]["x"], nodes[i]["y"]] for i in ids])
        for p in signals.geometry:
            if not tile.contains(p):
                continue
            d = np.hypot(xy[:, 0] - p.x, xy[:, 1] - p.y)
            j = int(d.argmin())
            if d[j] <= 15.0:
                nodes[ids[j]].setdefault("signals_nearby", True)

    if bdot_roads is not None:
        attach_bdot(edges, bdot_roads)
        for e in edges:
            e["low_confidence"] = sorted(k for k, v in e["attrs"].items() if v["conf"] == "low")

    edges.sort(key=lambda e: e["id"])
    deg = defaultdict(int)
    for e in edges:
        deg[e["from"]] += 1
        deg[e["to"]] += 1
    for nid, n in nodes.items():
        n["degree"] = deg[nid]
    return {"schema": GRAPH_SCHEMA, "crs": "EPSG:2180", "bbox": list(bbox),
            "nodes": [nodes[k] for k in sorted(nodes)], "edges": edges}


def attach_bdot(edges: list[dict], bdot) -> None:
    """Attach BDOT10k carriageway width/material to edges (nearest SKJZ/SKDR line, <= 8 m, angle <= 25°).

    BDOT10k SZEROKOSCNAWIERZCHNI is carriageway surface width (m, 1:10k accuracy) -> `width` only when
    OSM has no width; provenance bdot10k, conf medium. Disagreements are left to the QA report.
    """
    geoms = list(bdot.geometry)
    tree = shapely.STRtree(geoms)
    for e in edges:
        g = e["geometry"]
        if len(g) < 2:
            continue
        line = LineString(g)
        mid = line.interpolate(0.5, normalized=True)
        p0 = line.interpolate(max(0.0, line.length / 2 - 2.0))
        p1 = line.interpolate(min(line.length, line.length / 2 + 2.0))
        ang = math.atan2(p1.y - p0.y, p1.x - p0.x)
        best, bd = None, 8.0
        for j in tree.query(mid.buffer(8.0)):
            cand = geoms[int(j)]
            d = cand.distance(mid)
            if d > bd:
                continue
            s = cand.project(mid)
            q0 = cand.interpolate(max(0.0, s - 2.0))
            q1 = cand.interpolate(min(cand.length, s + 2.0))
            ca = math.atan2(q1.y - q0.y, q1.x - q0.x)
            dang = abs((math.degrees(ang - ca) + 90) % 180 - 90)
            if dang <= 25:
                best, bd = int(j), d
        if best is None:
            continue
        r = bdot.iloc[best]
        lid = r["LOKALNYID"]
        info = {"lokalny_id": None if isinstance(lid, float) and math.isnan(lid) else lid, "dist_m": round(bd, 2)}
        w = r.get("SZEROKOSCNAWIERZCHNI")
        if w is not None and not (isinstance(w, float) and math.isnan(w)):
            info["width_m"] = float(w)
            if "width" not in e["attrs"]:
                e["attrs"]["width"] = _a(float(w), "bdot10k", "medium")
        mat = r.get("MATERIALNAWIERZCHNI")
        if mat and not (isinstance(mat, float) and math.isnan(mat)):    # NaN is truthy (dk65-grajewo-22)
            info["material"] = mat
            if e["attrs"]["surface"]["src"] == "default" and mat in BDOT_SURFACE:
                e["attrs"]["surface"] = _a(BDOT_SURFACE[mat], "bdot10k", "medium")
        cls = r.get("KLASADROGI")
        if cls and not (isinstance(cls, float) and math.isnan(cls)):   # NaN is truthy; never serialize it (dk65-grajewo-22)
            info["klasa"] = cls
        e["bdot10k"] = info


def to_digraph(graph: dict):
    """networkx DiGraph honouring `oneway` (used by tests and QA, and by the control routes / route links).

    Parallel edges (two ways between the same node pair, e.g. DW671 and a service loop beside it) keep the SHORTER one
    (ADR 0303): a DiGraph holds one edge per direction and the last added used to win - in dw671-tykocin-03 the
    124 m service way 553605081 replaced the 46 m DW671 edge and the control route drove through the service loop."""
    import networkx as nx
    g = nx.DiGraph()
    for n in graph["nodes"]:
        g.add_node(n["id"], x=n["x"], y=n["y"])

    def add(a, b, e):
        cur = g.get_edge_data(a, b)
        if cur is None or e["length_m"] < cur["length"]:
            g.add_edge(a, b, id=e["id"], length=e["length_m"])

    for e in graph["edges"]:
        ow = e["attrs"]["oneway"]["v"]
        if ow in ("yes", "no"):
            add(e["from"], e["to"], e)
        if ow in ("-1", "no"):
            add(e["to"], e["from"], e)
    return g
