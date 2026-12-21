"""Szew kafla KTL etapu 3 ze sceną etapu 1–2 (ADR 0546, D104).

Scena trzyma siatkę terrain_conformed (cięcie drogi). Surowy NMT na wspólnej
krawędzi jest zgodny, ale bez zamka KTL zostawiłby uskok rzędu 0,3–0,6 m.
Przy dostępnej kolizji właścicielem jest terrain_lod2. Różnica wygasa w głąb KTL.
Graf bierze tylko DRIVABLE i tnie do bbox bez bufora 8 m, żeby oś nie
wchodziła w scenę i nie dublowała jezdni.
"""
from __future__ import annotations

import json
from pathlib import Path

import numpy as np
from shapely.geometry import box

from roadgraph import DRIVABLE

ROOT = Path(__file__).resolve().parents[3]
THRESH_M = 0.05  # WORKING_VALUE z karty odbioru
TAPER_M = 16  # WORKING_VALUE: wygaszenie cięcia conformed w głąb kafla KTL
GRID = 2049

# 057-111 nie leży w derived tego checkou; rewizja produktów Podlasia.
CONF_057 = Path(
    r"C:\Users\matma\Documents\Claude\kamion\artifacts\produkty-podlasie"
    r"\podlaskie-057-111\revisions\5374a3f05c7b96149ed7836dcf421566f8a4e0fa"
    r"\Data\raw\derived\podlaskie-057-111\world\terrain_conformed.npy"
)

SCENE_LOCKS = {
    "podlaskie-092-092": {
        "scene": "dw678-11",
        "side": "north",
        "bbox": (760587.0, 580863.0, 762635.0, 582911.0),
        "conformed": ROOT / "Data/raw/derived/dw678-11/world/terrain_conformed.npy",
        "collision": True,
    },
    "podlaskie-090-108": {
        "collision": True,
        "scene": "knyszyn-w",
        "side": "east",
        "bbox": (758539.0, 611583.0, 760587.0, 613631.0),
        "conformed": ROOT / "Data/raw/derived/knyszyn-w/world/terrain_conformed.npy",
    },
    "podlaskie-056-111": {
        "scene": "podlaskie-057-111",
        "side": "east",
        "bbox": (688907.0, 617727.0, 690955.0, 619775.0),
        "conformed": CONF_057,
    },
}


def load_conformed(path: Path) -> np.ndarray:
    z = np.load(path)
    if z.shape != (GRID, GRID):
        raise ValueError(f"{path} shape {z.shape}")
    if not np.isfinite(z).all():
        raise ValueError(f"{path} has non-finite samples")
    return np.asarray(z, dtype=np.float64)


def drivable_roads(roads):
    return [rec for rec in roads if rec.get("highway") in DRIVABLE]


def pack_graph(roads, bbox):
    """Clip to the closed tile box. No 8 m overlap into the neighbour scene."""
    west, south, east, north = bbox
    tile = box(west, south, east, north)
    edges = []
    for rec in sorted(drivable_roads(roads), key=lambda r: r["osm_id"]):
        geom = rec["geometry"].intersection(tile)
        if geom.is_empty:
            continue
        parts = list(getattr(geom, "geoms", [geom]))
        for part_index, part in enumerate(parts):
            if part.geom_type != "LineString" or len(part.coords) < 2:
                continue
            coords = []
            for x, y in part.coords:
                coords.append([int(round((x - west) * 25)), int(round((y - south) * 25))])
            edges.append({
                "id": int(rec["osm_id"]),
                "part": part_index,
                "highway": rec.get("highway"),
                "coords_cm4": coords,
            })
    payload = json.dumps({"tile_sw": [west, south], "edges": edges}, ensure_ascii=False,
                         sort_keys=True, separators=(",", ":")).encode()
    return b"GRF1" + payload, len(edges)


def scene_column(scene_z, side: str) -> np.ndarray:
    if side == "east":
        return np.asarray(scene_z[:, 0], dtype=np.float64)
    if side == "west":
        return np.asarray(scene_z[:, -1], dtype=np.float64)
    if side == "north":
        return np.asarray(scene_z[-1, :], dtype=np.float64)
    if side == "south":
        return np.asarray(scene_z[0, :], dtype=np.float64)
    raise ValueError(side)


def lock_edge(z, scene_z, side: str, taper_m: int = TAPER_M) -> np.ndarray:
    """Pin the shared KTL edge to scene conformed samples and taper inland."""
    if scene_z.shape != (GRID, GRID):
        raise ValueError("expected 2049² grids")
    return lock_profile(z, scene_column(scene_z, side), side, taper_m)


def lock_profile(z, src, side, taper_m=TAPER_M):
    out = np.array(z, dtype=np.float64, copy=True)
    if out.shape != (GRID, GRID) or src.shape != (GRID,):
        raise ValueError("expected 2049² grid and 2049 edge samples")
    if side == "east":
        raw = out[:, -1].copy()
        out[:, -1] = src
        delta = src - raw
        for dx in range(1, taper_m + 1):
            weight = 1.0 - dx / taper_m
            col = GRID - 1 - dx
            take = np.isfinite(out[:, col]) & np.isfinite(delta)
            out[take, col] = out[take, col] + weight * delta[take]
    elif side == "west":
        raw = out[:, 0].copy()
        out[:, 0] = src
        delta = src - raw
        for dx in range(1, taper_m + 1):
            weight = 1.0 - dx / taper_m
            take = np.isfinite(out[:, dx]) & np.isfinite(delta)
            out[take, dx] = out[take, dx] + weight * delta[take]
    elif side == "north":
        raw = out[0, :].copy()
        out[0, :] = src
        delta = src - raw
        for dy in range(1, taper_m + 1):
            weight = 1.0 - dy / taper_m
            take = np.isfinite(out[dy, :]) & np.isfinite(delta)
            out[dy, take] = out[dy, take] + weight * delta[take]
    elif side == "south":
        raw = out[-1, :].copy()
        out[-1, :] = src
        delta = src - raw
        for dy in range(1, taper_m + 1):
            weight = 1.0 - dy / taper_m
            row = GRID - 1 - dy
            take = np.isfinite(out[row, :]) & np.isfinite(delta)
            out[row, take] = out[row, take] + weight * delta[take]
    else:
        raise ValueError(side)
    return out


def collision_rows(world: Path, side: str):
    """Two rows of scene LOD2, edge first, ordered west-east or north-south."""
    from qa.route_obstacles import read_glb
    from terrain_mesh.chunks import CHUNK_M, LODS

    size = GRID - 1
    step = LODS[2]
    count = size // CHUNK_M
    rows = np.full((2, size // step + 1), -np.inf)
    if side not in ("north", "east"):
        raise ValueError(side)
    for k in range(count):
        i, j = (k, count - 1) if side == "north" else (0, k)
        path = world / f"chunk_{i}_{j}.glb"
        for _, _, vertices, _ in read_glb(path, {"terrain_lod2"}):
            e, n, h = vertices.T
            along, depth = (e, n) if side == "north" else (-n, e)
            depth = depth + size // 2
            take = (depth == 0) | (depth == step)
            indices = ((along[take] + size // 2) / step).astype(int)
            # Vertical skirts duplicate the boundary below the driving surface.
            np.maximum.at(rows, ((depth[take] / step).astype(int), indices), h[take])
    if not np.isfinite(rows).all():
        raise ValueError(f"Incomplete terrain_lod2 edge in {world} ({side})")
    return rows


def lock_tile(tile: str, z, bbox) -> tuple[np.ndarray, dict | None]:
    spec = SCENE_LOCKS.get(tile)
    if spec is None:
        return np.asarray(z, dtype=np.float64), None
    path = Path(spec["conformed"])
    if spec.get("collision"):
        profile = collision_rows(path.parent, spec["side"])[0]
        target = np.interp(np.arange(GRID), np.linspace(0, GRID - 1, len(profile)), profile)
    else:
        target = scene_column(load_conformed(path), spec["side"])
    locked = lock_profile(z, target, spec["side"])
    opposite = {"north": "south", "south": "north", "east": "west", "west": "east"}
    edge = scene_column(locked, opposite[spec["side"]])
    delta = edge - target
    finite = delta[np.isfinite(delta)]
    report = {
        "scene": spec["scene"],
        "profile": "terrain_lod2" if spec.get("collision") else "terrain_conformed",
        "side": spec["side"],
        "n": int(finite.size),
        "max_abs_m": float(np.max(np.abs(finite))) if finite.size else None,
        "over_5cm": int(np.count_nonzero(np.abs(finite) > THRESH_M)) if finite.size else None,
        "taper_m": TAPER_M,
        "conformed": str(path),
        "bbox_scene": list(spec["bbox"]),
        "bbox_ktl": list(bbox),
    }
    return locked, report


def edge_stats(a, b) -> dict:
    delta = np.asarray(a, dtype=np.float64) - np.asarray(b, dtype=np.float64)
    finite = delta[np.isfinite(delta)]
    if finite.size == 0:
        return {"n": 0, "nan": int(delta.size)}
    ad = np.abs(finite)
    return {
        "n": int(finite.size),
        "max_abs_m": float(ad.max()),
        "p95_abs_m": float(np.percentile(ad, 95)),
        "mean_abs_m": float(ad.mean()),
        "over_5cm": int(np.count_nonzero(ad > THRESH_M)),
        "nan": int(np.count_nonzero(~np.isfinite(delta))),
    }
