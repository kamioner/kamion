"""Plan laboratory power-line spans from KTL points and the BDOT/OSM line graph.

Reads knyszyn-w instances and streetscape sources. Writes a sidecar mesh; the
KTL tile stays unchanged. WORKING_VALUE clearances and sag match furniture.py.
"""
from __future__ import annotations

import json
import math
import struct
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import LineString, Point

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from streetscape import furniture as FU  # noqa: E402
from streetscape import props as PR  # noqa: E402
from roads import standards as S  # noqa: E402

TILE = "knyszyn-w"
HALF_M = 1024.0
# PTB2022 § 80: 5.00 m on A/S, 4.50 m on GP–D. DK65 class in this tile is
# UNVERIFIED here, so the laboratory uses the higher figure. WORKING_VALUE.
ROAD_CLEARANCE_M = 5.00
WIRE_HALF_W = FU.WIRE_HALF_W
SAG = FU.WIRE_SAG_RATIO
STEP = FU.WIRE_SAMPLE_M
POLE_H = S.GROUND_PROP_H["power_pole"]
PYLON_PEAK_M = 32.0  # furniture.power_lines earth-wire peak; WORKING_VALUE mesh
MAGIC = b"WIR1"
VERSION = 1


def load_supports():
    poles, pylons = [], []
    world = ROOT / "Data/raw/derived" / TILE / "world"
    for path in sorted(world.glob("instances_*.json")):
        for row in json.loads(path.read_bytes())["instances"]:
            if max(abs(row["e"]), abs(row["n"])) > HALF_M:
                continue
            item = {
                "e": float(row["e"]),
                "n": float(row["n"]),
                "z": float(row["z"]),
                "src": row.get("src", ""),
            }
            if row["p"] == "power_pole":
                poles.append(item)
            elif row["p"] == "pylon":
                pylons.append(item)
    return poles, pylons


def line_geoms(sources, origin):
    lines = []
    for feature in sources.get("bdot10k", {}).get("OT_SULN_L", []):
        coords = feature["geometry"]["coordinates"]
        if len(coords) < 2:
            continue
        local = np.asarray(coords, float) - origin
        hv = "wysokiego" in (feature.get("props", {}).get("rodzaj") or "")
        lines.append((LineString(local), hv, f"bdot:{feature['id']}"))
    for way in sources.get("osm", {}).get("ways", []):
        tags = way.get("tags") or {}
        if not FU.is_osm_power_line(tags):
            continue
        coords = way["geometry"]["coordinates"]
        if len(coords) < 2:
            continue
        local = np.asarray(coords, float) - origin
        geom = LineString(local)
        if geom.length < 1e-6:
            continue
        hv = FU._osm_way_is_hv(tags, geom, None)
        lines.append((geom, hv, f"osm:way/{way['osm_way']}"))
    return lines


def supports_on_line(line, supports, snap_r):
    cand = []
    for support in supports:
        point = Point(support["e"], support["n"])
        if line.distance(point) <= snap_r:
            cand.append((float(line.project(point)), support))
    cand.sort(key=lambda item: item[0])
    ordered = []
    for _, support in cand:
        if ordered:
            prev = ordered[-1]
            if math.hypot(support["e"] - prev["e"], support["n"] - prev["n"]) < 1.0:
                continue
        ordered.append(support)
    return ordered


def span_key(a, b):
    pa = (round(a["e"], 2), round(a["n"], 2))
    pb = (round(b["e"], 2), round(b["n"], 2))
    return (pa, pb) if pa <= pb else (pb, pa)


def hang_points(hv):
    if hv:
        hang = [(sx * PR.PYLON_ARM_L, za - PR.PYLON_INSULATOR_M)
                for za in PR.PYLON_ARM_Z for sx in (-1.0, 1.0)]
        hang.append((0.0, PYLON_PEAK_M))
        return hang
    return [(offset, POLE_H - 0.3) for offset in (-0.8, 0.0, 0.8)]


def road_corridors(graph, origin, nmt):
    west, south, east, north = graph["bbox"]
    corridors = []
    for edge in graph["edges"]:
        coords = [(x - origin[0], y - origin[1]) for x, y in edge["geometry"]]
        if len(coords) < 2:
            continue
        lanes = edge.get("attrs", {}).get("lanes", {}).get("v") or 2
        try:
            lanes = float(lanes)
        except (TypeError, ValueError):
            lanes = 2.0
        half = 1.6 * min(6.0, max(1.0, lanes))  # WORKING_VALUE, KTL 3.20 m / lane pair
        corridors.append((LineString(coords), half))
    return corridors


def nmt_height(nmt, e, n):
    row = int(round(HALF_M - n))
    col = int(round(HALF_M + e))
    row = min(max(row, 0), nmt.shape[0] - 1)
    col = min(max(col, 0), nmt.shape[1] - 1)
    return float(nmt[row, col])


def clearance_ok(samples, corridors, nmt):
    lowest = None
    for e, n, u in samples:
        for line, half in corridors:
            point = Point(e, n)
            if line.distance(point) > half:
                continue
            road_u = nmt_height(nmt, e, n)
            gap = u - road_u
            if lowest is None or gap < lowest:
                lowest = gap
            if gap < ROAD_CLEARANCE_M:
                return False, gap
    return True, lowest


def add_ribbon(verts, uvs, cols, indices, points, tangents):
    base = len(verts)
    count = len(points)
    for i, ((e, n, u), tangent) in enumerate(zip(points, tangents)):
        tx, ty, tz = tangent
        encoded = (tx * 0.5 + 0.5, tz * 0.5 + 0.5, ty * 0.5 + 0.5, 1.0)
        verts.append((e, u - WIRE_HALF_W, n))
        verts.append((e, u + WIRE_HALF_W, n))
        uvs.append((-1.0, WIRE_HALF_W))
        uvs.append((1.0, WIRE_HALF_W))
        cols.append(encoded)
        cols.append(encoded)
    for i in range(count - 1):
        a = base + 2 * i
        indices.extend((a, a + 1, a + 3, a, a + 3, a + 2))


def tessellate_span(a, b, hv, corridors, nmt):
    ae, an, az = a["e"], a["n"], a["z"]
    be, bn, bz = b["e"], b["n"], b["z"]
    length = math.hypot(be - ae, bn - an)
    hang = hang_points(hv)
    peak = max(height for _, height in hang)
    t, z_peak, dz = FU.catenary_span(length, az + peak, bz + peak, sag_ratio=SAG, step=STEP)
    direction = np.array([(be - ae) / length, (bn - an) / length])
    normal = np.array([-direction[1], direction[0]])
    samples = []
    ribbons = []
    for offset, height in hang:
        points = []
        tangents = []
        for ti, zi, dzi in zip(t, z_peak, dz):
            e = ae + (be - ae) * ti + normal[0] * offset
            n = an + (bn - an) * ti + normal[1] * offset
            u = zi - (peak - height)
            tangent = np.array([direction[0], direction[1], dzi], float)
            tangent /= max(np.linalg.norm(tangent), 1e-9)
            points.append((e, n, u))
            tangents.append(tuple(tangent))
            samples.append((e, n, u))
        ribbons.append((points, tangents))
    ok, gap = clearance_ok(samples, corridors, nmt)
    return ok, gap, ribbons, length


def pack_mesh(path, verts, uvs, cols, indices, spans, skipped):
    blob = bytearray(MAGIC)
    blob.extend(struct.pack("<5I", VERSION, len(verts), len(indices), spans, skipped))
    for (e, u, n), (side, half), color in zip(verts, uvs, cols):
        blob.extend(struct.pack("<9f", e, u, n, side, half, *color))
    blob.extend(struct.pack(f"<{len(indices)}I", *indices))
    path.write_bytes(blob)


def plan(out_dir: Path):
    graph = json.loads((ROOT / "Data/Regions" / TILE / "roads.graph.json").read_bytes())
    sources = json.loads((ROOT / "Data/Regions" / TILE / "generated/streetscape_sources.json").read_bytes())
    origin = np.array([graph["bbox"][0] + HALF_M, graph["bbox"][1] + HALF_M], float)
    nmt = np.load(ROOT / "Data/raw/derived" / TILE / "world/terrain_conformed.npy")
    poles, pylons = load_supports()
    corridors = road_corridors(graph, origin, nmt)
    lines = line_geoms(sources, origin)

    used = set()
    spans = []
    skipped_clearance = []
    unmatched_lines = []
    min_gap = None
    for geom, hv, src in lines:
        proto = pylons if hv else poles
        snap = FU.SUPPORT_SNAP_M["pylon" if hv else "power_pole"]
        ordered = supports_on_line(geom, proto, snap)
        if len(ordered) < 2:
            unmatched_lines.append(src)
            continue
        # Consecutive KTL supports on the same line get a span even above
        # furniture.SPAN_MAX_M. That cap inserts missing poles; it must not
        # leave a hole between two poles already in the tile. WORKING_VALUE.
        for a, b in zip(ordered, ordered[1:]):
            key = span_key(a, b)
            if key in used:
                continue
            length = math.hypot(b["e"] - a["e"], b["n"] - a["n"])
            if length < 5.0:
                continue
            ok, gap, ribbons, length = tessellate_span(a, b, hv, corridors, nmt)
            if gap is not None and (min_gap is None or gap < min_gap):
                min_gap = gap
            if not ok:
                skipped_clearance.append({
                    "src": src, "length_m": round(length, 3),
                    "gap_m": None if gap is None else round(gap, 3), "hv": hv,
                    "a": [round(a["e"], 3), round(a["n"], 3)],
                    "b": [round(b["e"], 3), round(b["n"], 3)],
                })
                continue
            used.add(key)
            spans.append({
                "src": src, "hv": hv, "length_m": round(length, 3),
                "a": [round(a["e"], 3), round(a["n"], 3), round(a["z"], 3)],
                "b": [round(b["e"], 3), round(b["n"], 3), round(b["z"], 3)],
                "gap_m": None if gap is None else round(gap, 3),
                "ribbons": ribbons,
            })

    verts, uvs, cols, indices = [], [], [], []
    for span in spans:
        for points, tangents in span["ribbons"]:
            add_ribbon(verts, uvs, cols, indices, points, tangents)
        del span["ribbons"]

    # Every span end must sit on a KTL support. WORKING_VALUE snap 0.05 m.
    supports = poles + pylons
    dangling = 0
    for span in spans:
        for end in (span["a"], span["b"]):
            if min(math.hypot(end[0] - s["e"], end[1] - s["n"]) for s in supports) > 0.05:
                dangling += 1

    out_dir.mkdir(parents=True, exist_ok=True)
    pack_mesh(out_dir / "wires.bin", verts, uvs, cols, indices, len(spans), len(skipped_clearance))
    report = {
        "tile": TILE,
        "poles": len(poles),
        "pylons": len(pylons),
        "lines": len(lines),
        "spans": len(spans),
        "hv_spans": sum(1 for span in spans if span["hv"]),
        "mv_spans": sum(1 for span in spans if not span["hv"]),
        "vertices": len(verts),
        "indices": len(indices),
        "bytes": (out_dir / "wires.bin").stat().st_size,
        "clearance_m": ROAD_CLEARANCE_M,
        "clearance_note": "WORKING_VALUE PTB2022 § 80 A/S 5.00 m",
        "min_road_gap_m": None if min_gap is None else round(min_gap, 3),
        "skipped_clearance": skipped_clearance,
        "unmatched_lines": unmatched_lines,
        "dangling_ends": dangling,
        "ktl_format_changed": False,
        "spans_detail": spans,
    }
    (out_dir / "wires.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({k: report[k] for k in report if k != "spans_detail"}, indent=2))
    if dangling:
        raise SystemExit("dangling wire ends")
    if not spans:
        raise SystemExit("no spans")
    return report


if __name__ == "__main__":
    plan(Path(sys.argv[1] if len(sys.argv) > 1 else "artifacts/codex-ktl-q4-07-s25"))
