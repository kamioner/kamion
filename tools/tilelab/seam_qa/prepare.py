"""Przygotowanie siatek, dróg i kamer do laboratorium szwu KTL–scena.

Zapis tylko do artifacts/codex-ktl-q4-05-s25/lab. Bez Data/raw/derived.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import box

ROOT = Path(__file__).resolve().parents[3]
sys.path[:0] = [
    str(ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "deps"),
    str(ROOT / "tools" / "worldgen"),
    str(ROOT / "tools" / "worldgen" / "ktl"),
]

from ktl import heights, schema, seam
from ktl.export_batch import mosaic_nodes, needed_sheets, nmt_index, preload_osm
from roadgraph import DRIVABLE

OUT = ROOT / "artifacts" / "codex-ktl-q4-05-s25"
LAB = OUT / "lab"
KTL = OUT / "ktl"
N = 1025  # 2 m, jak packed KTL
STEP = 2.0

PAIRS = [
    {
        "id": "knyszyn",
        "tile": "podlaskie-090-108",
        "scene": "knyszyn-w",
        "ktl_bbox": (756491.0, 611583.0, 758539.0, 613631.0),
        "scene_bbox": (758539.0, 611583.0, 760587.0, 613631.0),
        "scene_origin": (759563.0, 612607.0),
        "scene_graph": ROOT / "Data/Regions/knyszyn-w/roads.graph.json",
        "conformed": ROOT / "Data/raw/derived/knyszyn-w/world/terrain_conformed.npy",
        "place_cameras": ROOT / "Data/Regions/knyszyn-w/control_cameras_place.authored.json",
        "edge_cameras": ROOT / "Data/Regions/knyszyn-w/generated/control_cameras.json",
        "named": ("dk65_polna", "dk65_fields_nw", "goniadzka_above"),
        "crossings": ((758539.0, 612006.535), (758539.0, 613581.553)),
    },
    {
        "id": "zabiele",
        "tile": "podlaskie-056-111",
        "scene": "podlaskie-057-111",
        "ktl_bbox": (686859.0, 617727.0, 688907.0, 619775.0),
        "scene_bbox": (688907.0, 617727.0, 690955.0, 619775.0),
        "scene_origin": (689931.0, 618751.0),
        "scene_graph": ROOT / "Data/Regions/podlaskie-057-111/roads.graph.json",
        "conformed": seam.CONF_057,
        "place_cameras": ROOT / "Data/Regions/podlaskie-057-111/control_cameras_place.authored.json",
        "edge_cameras": ROOT / "Data/Regions/podlaskie-057-111/generated/control_cameras.json",
        "named": (),
        "crossings": (
            (688907.0, 617740.141),
            (688907.0, 618826.52),
            (688907.0, 618982.181),
        ),
    },
]


def sample_h(z, bbox, e, n):
    west, south, east, north = bbox
    col = (e - west) / STEP
    row = (north - n) / STEP
    c0 = int(np.clip(math.floor(col), 0, N - 2))
    r0 = int(np.clip(math.floor(row), 0, N - 2))
    tx, ty = col - c0, row - r0
    z00, z10 = z[r0, c0], z[r0, c0 + 1]
    z01, z11 = z[r0 + 1, c0], z[r0 + 1, c0 + 1]
    return float((1 - ty) * ((1 - tx) * z00 + tx * z10) + ty * ((1 - tx) * z01 + tx * z11))


def world_h(ktl_z, scene_z, pair, e, n):
    if e <= pair["ktl_bbox"][2]:
        return sample_h(ktl_z, pair["ktl_bbox"], min(e, pair["ktl_bbox"][2]), n)
    return sample_h(scene_z, pair["scene_bbox"], max(e, pair["scene_bbox"][0]), n)


def write_f32(path, z):
    np.asarray(z, dtype="<f4").tofile(path)


def clip_roads(roads, bbox, pad, drivable_only):
    west, south, east, north = bbox
    tile = box(west - pad, south - pad, east + pad, north + pad)
    out = []
    for rec in roads:
        highway = rec.get("highway")
        if drivable_only and highway not in DRIVABLE:
            continue
        geom = rec["geometry"].intersection(tile)
        if geom.is_empty:
            continue
        parts = list(getattr(geom, "geoms", [geom]))
        width = 5.0
        tags = rec.get("tags") or {}
        if tags.get("width"):
            try:
                width = float(str(tags["width"]).split()[0])
            except ValueError:
                width = 5.0
        for part in parts:
            if part.geom_type != "LineString" or len(part.coords) < 2:
                continue
            coords = list(part.coords)
            out.append({
                "id": int(rec["osm_id"]),
                "highway": highway,
                "width_m": width,
                "coords_e": [float(x) for x, _ in coords],
                "coords_n": [float(y) for _, y in coords],
            })
    return out


def scene_roads(path):
    graph = json.loads(path.read_text(encoding="utf-8"))
    out = []
    for edge in graph["edges"]:
        highway = (edge.get("attrs") or {}).get("highway", {}).get("v")
        width = ((edge.get("attrs") or {}).get("width") or {}).get("v") or 5.0
        geom = edge["geometry"]
        out.append({
            "id": int(edge["osm_way"]),
            "highway": highway,
            "width_m": float(width),
            "coords_e": [float(x) for x, _ in geom],
            "coords_n": [float(y) for _, y in geom],
        })
    return out


def ktl_roads_after(tile):
    blob = (KTL / f"{tile}.ktl").read_bytes()
    header, sections = schema.decode(blob)
    raw = sections[1][2]
    if not raw.startswith(b"GRF1"):
        raise ValueError("graph magic")
    doc = json.loads(raw[4:])
    west, south = doc["tile_sw"]
    roads = []
    for edge in doc["edges"]:
        coords = edge["coords_cm4"]
        roads.append({
            "id": int(edge["id"]),
            "highway": edge.get("highway"),
            "width_m": 5.0,
            "coords_e": [west + x / 25.0 for x, _ in coords],
            "coords_n": [south + y / 25.0 for _, y in coords],
        })
    packed, _ = heights.unpack(sections[4][2], header.base_evrf_cm)
    z = np.where(np.ma.getmaskarray(packed), np.nan, packed.astype(np.float64)) / 100.0
    if z.shape != (N, N):
        raise ValueError(f"packed shape {z.shape}")
    if not np.isfinite(z).all():
        z = fill_nan(z)
    return roads, z, header.generator_version


def fill_nan(z):
    out = np.array(z, dtype=np.float64, copy=True)
    missing = ~np.isfinite(out)
    if not missing.any():
        return out
    # Najbliższy znany węzeł w wierszu, potem w kolumnie — tylko do siatki laboratorium.
    for r in range(out.shape[0]):
        row = out[r]
        good = np.flatnonzero(np.isfinite(row))
        if good.size == 0:
            continue
        bad = np.flatnonzero(~np.isfinite(row))
        idx = np.searchsorted(good, bad)
        idx = np.clip(idx, 0, good.size - 1)
        left = good[np.clip(idx - 1, 0, good.size - 1)]
        right = good[idx]
        pick = np.where(np.abs(bad - left) <= np.abs(bad - right), left, right)
        row[bad] = row[pick]
        out[r] = row
    if not np.isfinite(out).all():
        raise ValueError("packed heights still have gaps")
    return out


def look_cam(cid, pos, look, fov=60.0):
    dx, dy, dz = look[0] - pos[0], look[1] - pos[1], look[2] - pos[2]
    yaw = math.degrees(math.atan2(dx, dz))
    horiz = math.hypot(dx, dz)
    pitch = -math.degrees(math.atan2(dy, horiz))
    return {"id": cid, "pos": pos, "yaw": yaw, "pitch": pitch, "fov": fov}


def cameras_for(pair, ktl_z, scene_z):
    origin_e, origin_n = pair["ktl_bbox"][0], pair["ktl_bbox"][1]
    cams = []

    def unity(e, n, h):
        return [e - origin_e, h, n - origin_n]

    if pair["place_cameras"].is_file() and pair["named"]:
        place = json.loads(pair["place_cameras"].read_text(encoding="utf-8"))
        ox, oy = pair["scene_origin"]
        by_id = {c["id"]: c for c in place["cameras"]}
        for cid in pair["named"]:
            cam = by_id[cid]
            e = ox + cam["pos_en"][0]
            n = oy + cam["pos_en"][1]
            h = world_h(ktl_z, scene_z, pair, e, n) + float(cam["eye_m"])
            cams.append({
                "id": cid,
                "pos": unity(e, n, h),
                "yaw": float(cam["heading_deg"]),
                "pitch": -float(cam["pitch_deg"]),
                "fov": float(cam["fov_deg"]),
            })

    edge = json.loads(pair["edge_cameras"].read_text(encoding="utf-8"))
    west_cam = next(c for c in edge["cameras"] if c["id"] == "edge-west")
    ox, oy = pair["scene_origin"]
    pos = [ox + west_cam["pos"][0], oy + west_cam["pos"][1], west_cam["pos"][2]]
    look = [ox + west_cam["look_at"][0], oy + west_cam["look_at"][1], west_cam["look_at"][2]]
    cams.append(look_cam(
        "scene_edge_west",
        unity(pos[0], pos[1], pos[2]),
        unity(look[0], look[1], look[2]),
        west_cam.get("fov_deg", 60.0),
    ))
    # Lustro po stronie KTL: ta sama odległość od szwu, wzrok na wschód.
    seam_e = pair["ktl_bbox"][2]
    de = pos[0] - seam_e
    ktl_pos_e = seam_e - de
    ktl_look_e = seam_e + abs(de)
    kh = world_h(ktl_z, scene_z, pair, ktl_pos_e, pos[1]) + 2.5
    lh = world_h(ktl_z, scene_z, pair, ktl_look_e, look[1]) + 0.4
    cams.append(look_cam(
        "ktl_edge_east",
        unity(ktl_pos_e, pos[1], kh),
        unity(ktl_look_e, look[1], lh),
    ))

    for i, (ce, cn) in enumerate(pair["crossings"]):
        h = world_h(ktl_z, scene_z, pair, ce, cn)
        cams.append(look_cam(
            f"seam_above_{i}",
            unity(ce, cn - 8.0, h + 28.0),
            unity(ce, cn + 18.0, h),
        ))
        cams.append(look_cam(
            f"seam_from_ktl_{i}",
            unity(ce - 22.0, cn, world_h(ktl_z, scene_z, pair, ce - 22.0, cn) + 2.5),
            unity(ce + 28.0, cn, world_h(ktl_z, scene_z, pair, ce + 28.0, cn) + 1.2),
        ))
        cams.append(look_cam(
            f"seam_from_scene_{i}",
            unity(ce + 22.0, cn, world_h(ktl_z, scene_z, pair, ce + 22.0, cn) + 2.5),
            unity(ce - 28.0, cn, world_h(ktl_z, scene_z, pair, ce - 28.0, cn) + 1.2),
        ))
    return cams


def main():
    LAB.mkdir(parents=True, exist_ok=True)
    index = nmt_index()
    osm = preload_osm([p["ktl_bbox"] for p in PAIRS])
    report = {}
    for pair in PAIRS:
        dest = LAB / pair["id"]
        dest.mkdir(parents=True, exist_ok=True)
        sheets = [index[g] for g in sorted(needed_sheets(pair["ktl_bbox"])) if g in index]
        raw = mosaic_nodes(sheets, pair["ktl_bbox"])
        locked, lock_report = seam.lock_tile(pair["tile"], raw, pair["ktl_bbox"])
        scene = np.load(pair["conformed"])
        after_roads, packed, generator = ktl_roads_after(pair["tile"])
        before_z = raw[::2, ::2]
        after_z = packed
        scene_z = scene[::2, ::2]
        write_f32(dest / "ktl_before.f32", before_z)
        write_f32(dest / "ktl_after.f32", after_z)
        write_f32(dest / "scene.f32", scene_z)
        before_roads = clip_roads(osm.get("roads", []), pair["ktl_bbox"], 8.0, False)
        after_scene = scene_roads(pair["scene_graph"])
        (dest / "roads_before.json").write_text(json.dumps({
            "ktl": before_roads, "scene": after_scene,
        }, ensure_ascii=False), encoding="utf-8")
        (dest / "roads_after.json").write_text(json.dumps({
            "ktl": after_roads, "scene": after_scene,
        }, ensure_ascii=False), encoding="utf-8")
        cams_before = cameras_for(pair, before_z, scene_z)
        cams_after = cameras_for(pair, after_z, scene_z)
        (dest / "cameras_before.json").write_text(json.dumps(cams_before, indent=2), encoding="utf-8")
        (dest / "cameras_after.json").write_text(json.dumps(cams_after, indent=2), encoding="utf-8")
        meta = {
            "pair": pair["id"],
            "tile": pair["tile"],
            "scene": pair["scene"],
            "origin_en": [pair["ktl_bbox"][0], pair["ktl_bbox"][1]],
            "n": N,
            "step_m": STEP,
            "generator": generator,
            "lock": lock_report,
            "before_roads_ktl": len(before_roads),
            "after_roads_ktl": len(after_roads),
            "scene_roads": len(after_scene),
            "cameras": [c["id"] for c in cams_after],
            "hmin": float(min(np.nanmin(before_z), np.nanmin(after_z), np.nanmin(scene_z))),
            "hmax": float(max(np.nanmax(before_z), np.nanmax(after_z), np.nanmax(scene_z))),
        }
        (dest / "meta.json").write_text(json.dumps(meta, indent=2), encoding="utf-8")
        report[pair["id"]] = meta
        print(pair["id"], "roads", meta["before_roads_ktl"], "->", meta["after_roads_ktl"],
              "cams", len(cams_after), flush=True)
    (LAB / "prepare.json").write_text(json.dumps(report, indent=2), encoding="utf-8")


if __name__ == "__main__":
    main()
