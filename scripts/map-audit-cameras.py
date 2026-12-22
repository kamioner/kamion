"""Map audit r9: driver-eye cameras every N m along the start route in BOTH directions + top-down cameras over junctions.

    uv run --project tools/worldgen python scripts/map-audit-cameras.py --region bialystok-industrial-c \
        --out artifacts/map-audit-r9/cameras/audit_cameras.json [--step 20] [--left-step 40]

Read-only inputs: region, effective graph, road overrides, route_start.json (graph_nodes), heightmap_2049.r16.
Forward = route_start graph path (Kwadrat Park -> DK8/DK19); reverse = shortest drivable path end -> start on the same
graph (roadgraph.to_digraph, same as export-route.py). Lane centres use the final road axes and widths from
build_network and the marking layout (ADR 0095). Extra "left lane" cameras on multi-lane one-way sections.
Format = gate3_cameras.json (Gate3Cameras.cs): driver_eye re-seated 2.5 m above the road collision (task asks ~2.4 m;
Gate3Cameras.HeightAboveRoad is 2.5, kept), rondo_above re-seated 45 m (task ~40 m). FOV 55 = CameraRig.cabFov.
Points on or under OSM bridge/positive-layer edges: on a bridge the file U is lifted so the downward raycast starts above the deck;
within 14 m of another deck's centreline, seat="file" (NMT + 2.5 m) so the camera is not put on the deck.
Tunnel cameras also use seat="file" at NMT + 2.5 m, and tunnel axes are excluded from the deck search.
Driver pitch uses the difference between the generated lane-surface heights at the eye and target stations.
Also writes <out>.index.csv, including the effective lane count, local width and station on the associated road chain.
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import sys
from decimal import Decimal, InvalidOperation
from pathlib import Path

import numpy as np
import yaml

REPO = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))
sys.path.insert(0, str(REPO / "scripts"))
MAIN = Path(r"C:\Users\matma\Documents\Claude\kamion")

EYE = 2.5
TARGET = 1.2
LOOK_AHEAD = 30.0
FOV_CAB = 55.0
GRID_STEP_M = 2
SPACING_REQUIREMENT = f"a finite, positive multiple of {GRID_STEP_M} m"


def camera_spacing(raw: str) -> int:
    # Keep the original CLI number syntax and check the grid without float rounding.
    error = f"expected {SPACING_REQUIREMENT}"
    try:
        finite = math.isfinite(float(raw))
        spacing = Decimal(raw)
    except (ValueError, InvalidOperation) as exc:
        raise argparse.ArgumentTypeError(error) from exc
    if not finite or spacing < GRID_STEP_M:
        raise argparse.ArgumentTypeError(error)
    metres = int(spacing)
    if spacing != metres or metres % GRID_STEP_M:
        raise argparse.ArgumentTypeError(error)
    return metres


def graph_and_route(region_id, rdir):
    """(effective graph, route_start.json) - ADR 0274: the graph with the authored carriageway splits, so the cameras
    sit on the lanes the world is built with; route_start.json lists ingested node ids (scripts/export-route.py), a
    split node moved by an override is translated to its effective id."""
    from roads import carriageway_split as CS
    from roads import pipeline
    stale = []
    graph = pipeline.effective_graph(region_id, stale=stale)
    if stale:
        print(f"WARNING: stale carriageway_split overrides (ingested geometry kept there): {stale}")
    alias = CS.node_aliases(graph)
    route = json.loads((Path(rdir) / "route_start.json").read_text(encoding="utf-8"))
    route["graph_nodes"] = [alias.get(n, n) for n in route["graph_nodes"]]
    return graph, route


def load_height(region):
    """R16 heightmap of the region, decoded with THIS region's terrain.json encoding
    (GR-K: gate3-segment.Height hardcoded region C's offset/scale, so every other region got wrong heights)."""
    import importlib.util
    spec = importlib.util.spec_from_file_location("g3s", REPO / "scripts" / "gate3-segment.py")
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    bbox = [region["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax")]
    enc = json.loads((REPO / "Data" / "Regions" / region["id"] / "terrain.json").read_text(encoding="utf-8"))["encoding"]
    offset, scale = float(enc["offset_m"]), float(enc["scale_m_per_unit"])
    for base in (REPO, MAIN):
        p = base / "Data/raw/derived" / region["id"] / "heightmap_2049.r16"
        if p.exists():
            return m.Height(str(p), bbox, offset_m=offset, scale_m_per_unit=scale)
    raise SystemExit("heightmap_2049.r16 not found")


def chain_sections(net):
    """Index edge spans on the final axes, after the network's realignments and resampling."""
    spans = {}
    for chain in net.chains:
        stations = chain.line.s
        cuts = np.flatnonzero(np.diff(chain.sec_idx)) + 1
        boundaries = (stations[cuts - 1] + stations[cuts]) / 2
        for i, start, end in zip(np.r_[0, cuts], np.r_[0.0, boundaries], np.r_[boundaries, chain.length]):
            sec = net.sec_list[chain.sec_idx[i]]
            spans[sec.edge_id] = chain, start, end, bool(chain.meta["rev"][i])
    return spans


def load_lane_profiles(rdir, net, origin):
    """Solve the world generator's road alignment in memory, using its R16 metadata and authored ties."""
    from roads import profile

    terrain_file = rdir / "terrain.json"
    if not terrain_file.is_file():
        return set()
    terrain = json.loads(terrain_file.read_text(encoding="utf-8"))
    height_file = terrain["encoding"]["file"]
    base = next((base for base in (REPO, MAIN) if (base / height_file).is_file()), None)
    if base is None:
        return set()
    hf = profile.load_heightfield(terrain, base, origin)
    ties_file = rdir / "profile_ties.json"
    ties = json.loads(ties_file.read_text(encoding="utf-8")).get("ties", []) if ties_file.is_file() else []
    stats = profile.build_profiles(net, hf, ties)["chains"]
    anchors = profile.node_heights(net, hf)
    # A fully elevated chain with no ground or authored anchor can be fitted to bare earth.
    # Treat that solution as unverified unless the solver has another surface constraint.
    return {c.id for c in net.chains if np.isfinite(c.z).all() and (
        not profile.elevated(net, c).all()
        or any(anchors[node] is not None for node in (c.node_a, c.node_b))
        or any(key in stats[c.id] for key in ("clearance", "adjacent_edge", "profile_tie"))
    )}


def lane_centre(sec, hw, travel, direction, lane):
    from roads.markings import lane_layout

    centres = lane_layout(sec, hw, travel)[2][direction]
    return centres[lane] if centres else -travel * hw / 2


def lane_samples(path, graph, edges, origin, net, spans, which):
    """Sample each lane piece on the 2 m route grid, keeping its edge and cross-section together."""
    from roads.geom import Polyline, cumlen
    from roads.network import edge_section

    route_s = 0.0
    next_s = 0
    samples = []
    for u, v in zip(path, path[1:]):
        edge = edges[graph[u][v]["id"]]
        eid = edge["id"]
        forward = (edge["from"] == u) != (edge["attrs"]["oneway"]["v"] == "-1")
        if eid in spans:
            chain, start, end, reversed_edge = spans[eid]
            sec = net.sections[eid]
            line = chain.line
            stations = np.r_[start, line.s[(line.s > start) & (line.s < end)], end]
            widths = chain.hw_at(stations)
            chain_id = chain.id
        else:
            # The graph can include short links filtered out of the generated network.
            sec = net.sections[eid] if eid in net.sections else edge_section(edge)
            points = np.asarray(edge["geometry"], float) - origin
            if len(points) < 2:
                continue
            reversed_edge = edge["attrs"]["oneway"]["v"] == "-1"
            line = Polyline(points)
            stations = line.s
            widths = np.full(len(stations), sec.width / 2)
            chain_id = None

        travel = 1 if forward != reversed_edge else -1
        if travel < 0:
            stations, widths = stations[::-1], widths[::-1]
        direction = "fwd" if sec.oneway or travel > 0 else "bwd"
        multilane = sec.oneway and sec.lanes >= 2
        lane = 0 if which == "left" and multilane else -1
        offsets = [lane_centre(sec, hw, travel, direction, lane) for hw in widths]
        lane_s = cumlen(line.offset_point(stations, offsets))
        end_s = route_s + lane_s[-1]
        # A camera at a join belongs to the outgoing piece. Never interpolate a pose across a gap between lanes.
        while next_s < end_s:
            local_s = next_s - route_s
            station = float(np.interp(local_s, lane_s, stations))
            hw = float(np.interp(local_s, lane_s, widths))
            lat = lane_centre(sec, hw, travel, direction, lane)
            p = line.offset_point(station, lat)
            samples.append((p, eid, multilane, sec.lanes, 2 * hw, chain_id, station, lat))
            next_s += GRID_STEP_M
        route_s = end_s
    return samples


def lane_elevation(sample, spans, profiled, tunnels):
    _, eid, _, _, _, chain_id, station, lateral = sample
    if chain_id in profiled and eid not in tunnels:
        return float(spans[eid][0].crossfall_z(station, lateral))
    return None


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--region", default="bialystok-industrial-c")
    ap.add_argument("--out", default="artifacts/map-audit-r9/cameras/audit_cameras.json")
    ap.add_argument("--step", type=camera_spacing, default=20, metavar="METRES",
                    help=f"right-lane camera spacing, {SPACING_REQUIREMENT} (default: %(default)s)")
    ap.add_argument("--left-step", type=camera_spacing, default=40, metavar="METRES",
                    help=f"left-lane camera spacing, {SPACING_REQUIREMENT} (default: %(default)s)")
    a = ap.parse_args()

    import networkx as nx
    import roadgraph
    from pyproj import Transformer
    from roads import pipeline
    from shapely.geometry import LineString, Point

    rdir = REPO / "Data" / "Regions" / a.region
    region = yaml.safe_load((rdir / "region.yaml").read_text(encoding="utf-8"))
    graph, route = graph_and_route(a.region, rdir)
    ox, oy = region["origin"]["x"], region["origin"]["y"]
    net, _, _, _ = pipeline.build_network(a.region, graph)
    spans = chain_sections(net)
    H = load_height(region)
    profiled = load_lane_profiles(rdir, net, (ox, oy))
    tr = Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
    edges = {e["id"]: e for e in graph["edges"]}
    nodes = {n["id"]: n for n in graph["nodes"]}
    g = roadgraph.to_digraph(graph)
    fwd_path = route["graph_nodes"]
    rev_path = nx.shortest_path(g, fwd_path[-1], fwd_path[0], weight="length")

    tunnels = set()
    bridges = {}
    for e in graph["edges"]:
        at = e["attrs"]
        if at.get("tunnel", {}).get("v") not in (None, "no", "building_passage"):
            tunnels.add(e["id"])
        elif at.get("bridge", {}).get("v") not in (None, "no") or int(at.get("layer", {}).get("v") or 0) > 0:
            axis = [(x - ox, y - oy) for x, y in e["geometry"]]
            bridges[e["id"]] = Point(axis[0]) if len(axis) == 1 else LineString(axis)

    def ground(p):
        return H.z(p[0] + ox, p[1] + oy)

    cams, rows = [], []

    def add(cid, kind, pos, pos_u, look, look_u, fov, note, seat=None, meta=None):
        d = {"id": cid, "type": "persp", "kind": kind, "pos": [round(pos[0], 3), round(pos[1], 3), round(pos_u, 3)],
             "look_at": [round(look[0], 3), round(look[1], 3), round(look_u, 3)], "fov_deg": fov, "note": note}
        if seat:
            d["seat"] = seat
        cams.append(d)
        lon, lat = tr.transform(pos[0] + ox, pos[1] + oy)
        hd = (math.degrees(math.atan2(look[0] - pos[0], look[1] - pos[1])) + 360) % 360
        r = {"id": cid, "kind": kind, "E": round(float(d["pos"][0]), 2), "N": round(float(d["pos"][1]), 2),
             "lat": round(lat, 6), "lon": round(lon, 6),
             "heading_deg": round(hd, 1)}
        r.update(meta or {})
        rows.append(r)

    def bridge_state(p, eid):
        if eid in bridges:
            return "on"
        point = Point(p)
        if any(axis.distance(point) < 14.0 for axis in bridges.values()):
            return "under"
        return None

    for dtag, path in (("f", fwd_path), ("r", rev_path)):
        for which, step in (("right", a.step), ("left", a.left_step)):
            samples = lane_samples(path, g, edges, (ox, oy), net, spans, which)
            n = len(samples)
            for i in range(0, n, step // GRID_STEP_M):
                p, eid, multilane, lanes, width, chain_id, station, _ = samples[i]
                if which == "left" and not multilane:
                    continue
                j = min(n - 1, i + int(LOOK_AHEAD / GRID_STEP_M))
                if j - i < 5:
                    continue
                la, target_edge = samples[j][:2]
                at = edges[eid]["attrs"]
                in_tunnel = eid in tunnels
                bs = None if in_tunnel else bridge_state(p, eid)
                pu, seat = ground(p) + EYE, None
                if bs == "on":
                    pu += 12.0   # WORKING_VALUE: raycast seed above the deck, independent of pitch.
                elif in_tunnel or bs == "under":
                    seat = "file"
                eye_z = lane_elevation(samples[i], spans, profiled, tunnels)
                target_z = lane_elevation(samples[j], spans, profiled, tunnels)
                pitch_note = ""
                if eye_z is not None and target_z is not None:
                    rise = target_z - eye_z
                elif eid in bridges or target_edge in bridges or (in_tunnel != (target_edge in tunnels)):
                    rise = 0.0
                    pitch_note = ", pitch:UNVERIFIED(level fallback)"
                else:
                    rise = ground(la) - ground(p)
                    pitch_note = ", pitch:UNVERIFIED(NMT fallback)"
                # Unity re-seating translates both points equally. Encode the relative height at millimetre precision.
                lu = round(pu, 3) + round(rise + TARGET - EYE, 3)
                s = float(i * GRID_STEP_M)
                cid = f"au_{dtag}{'l' if which == 'left' else ''}_s{int(s):04d}"
                add(cid, "driver_eye", p, pu, la, lu, FOV_CAB,
                    f"audit r9 {'forward' if dtag == 'f' else 'reverse'} {which} lane s={s:.0f} m, edge {eid}"
                    + (f", bridge:{bs}" if bs else "") + pitch_note,
                    seat, {"dir": dtag, "lane": which, "s_m": s, "edge": eid, "name": at.get("name", {}).get("v", ""),
                           "highway": at["highway"]["v"], "lanes": lanes, "width": round(width, 3),
                           "chain": chain_id, "chain_s_m": round(station, 3) if chain_id else None,
                           "turn_lanes": at.get("turn:lanes", {}).get("v"), "bridge": bs or ""})

    # top-down cameras over junction nodes (degree >= 3) of both paths, merged within 35 m
    tops = []
    for nid in list(dict.fromkeys(fwd_path + rev_path)):
        nd = nodes[nid]
        if nd.get("degree", 0) < 3:
            continue
        p = np.array([nd["x"] - ox, nd["y"] - oy])
        if any(np.hypot(*(p - q)) < 35.0 for q, _ in tops):
            continue
        tops.append((p, nid))
    seg = json.loads((rdir / "gate3_segment.json").read_text(encoding="utf-8"))
    for key, rf in seg["ring_fits"].items():
        c = np.array(rf["centre_en"])
        tops = [(q, n) for q, n in tops if np.hypot(*(q - c)) > rf["radius_m"] + 10]
        tops.append((c, f"ring_{key}"))
    for p, nid in tops:
        ring = nid.startswith("ring_")
        gz = ground(p)
        add(f"au_top_{nid}", "rondo_above", p, gz + 45.0, p + np.array([0.0, 0.5]), gz, 80.0 if ring else 65.0,
            f"audit r9 top-down over {nid}", None, {"dir": "top", "node": nid})

    out = {"schema": "truck-sim-pl/gate3-cameras/1", "region": a.region,
           "frame": "local E,N,U (EPSG:2180 minus region origin; U absolute EVRF2007 NMT + height, re-seated by raycast unless seat=file)",
           "note": "map audit r9 cameras (scripts/map-audit-cameras.py)", "cameras": cams}
    op = (REPO / a.out) if not Path(a.out).is_absolute() else Path(a.out)
    op.parent.mkdir(parents=True, exist_ok=True)
    op.write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    with open(op.with_suffix(".index.csv"), "w", newline="", encoding="utf-8") as f:
        keys = sorted({k for r in rows for k in r}, key=lambda k: (k not in ("id", "kind", "dir", "lane", "s_m", "E", "N", "lat", "lon", "heading_deg"), k))
        w = csv.DictWriter(f, fieldnames=keys); w.writeheader(); w.writerows(rows)
    from collections import Counter
    print(f"cameras: {len(cams)}", Counter((r.get('dir'), r.get('lane')) for r in rows), "-> ", op)
    print("rev path len nodes", len(rev_path))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
