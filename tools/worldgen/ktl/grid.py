"""Siatka kafli Podlasia 2048 m (ADR 0203). Indeks podlaskie-III-JJJ.

SW komórki (0,0) pokrywa się z SW bialystok-industrial-c: E 776971, N 595199.
Nazwa: i = 100 + (E - 776971) / 2048, j = 100 + (N - 595199) / 2048.
"""
from __future__ import annotations

import json
from functools import lru_cache
from pathlib import Path

from shapely.geometry import box, shape
from shapely.ops import unary_union

REPO = Path(__file__).resolve().parents[3]
TILE_M = 2048
ORIGIN_E = 776971.0
ORIGIN_N = 595199.0
INDEX0 = 100
WOJ = REPO / "Data" / "Admin" / "powiaty_prg_podlasie.geojson"
REGIONS_DIR = REPO / "Data" / "Regions"


def tile_id(i: int, j: int) -> str:
    return f"podlaskie-{i:03d}-{j:03d}"


def parse_id(tile: str) -> tuple[int, int]:
    prefix, i, j = tile.split("-")
    if prefix != "podlaskie" or len(i) != 3 or len(j) != 3:
        raise ValueError(f"expected podlaskie-III-JJJ, got {tile!r}")
    return int(i), int(j)


def bbox_ij(i: int, j: int) -> tuple[float, float, float, float]:
    east = ORIGIN_E + (i - INDEX0) * TILE_M
    north = ORIGIN_N + (j - INDEX0) * TILE_M
    return (east, north, east + TILE_M, north + TILE_M)


def bbox_of(tile: str) -> tuple[float, float, float, float]:
    return bbox_ij(*parse_id(tile))


def lattice_of_bbox(bbox) -> tuple[int, int]:
    east, north = bbox[0], bbox[1]
    i = INDEX0 + round((east - ORIGIN_E) / TILE_M)
    j = INDEX0 + round((north - ORIGIN_N) / TILE_M)
    return i, j


@lru_cache(maxsize=1)
def voivodeship():
    doc = json.loads(WOJ.read_text(encoding="utf-8"))
    parts = [shape(f["geometry"]) for f in doc["features"] if str(f["properties"]["teryt"]).startswith("20")]
    if not parts:
        raise ValueError("no Podlaskie powiat polygons")
    return unary_union(parts)


@lru_cache(maxsize=1)
def voivodeship_cells() -> tuple[tuple[int, int], ...]:
    woj = voivodeship()
    minx, miny, maxx, maxy = woj.bounds
    i0 = INDEX0 + int((minx - ORIGIN_E) // TILE_M) - 1
    i1 = INDEX0 + int((maxx - ORIGIN_E) // TILE_M) + 1
    j0 = INDEX0 + int((miny - ORIGIN_N) // TILE_M) - 1
    j1 = INDEX0 + int((maxy - ORIGIN_N) // TILE_M) + 1
    cells = []
    for i in range(i0, i1 + 1):
        for j in range(j0, j1 + 1):
            if box(*bbox_ij(i, j)).intersects(woj):
                cells.append((i, j))
    return tuple(cells)


def etap12_ids() -> tuple[str, ...]:
    return tuple(sorted(p.name for p in REGIONS_DIR.iterdir() if p.is_dir() and p.name.startswith("podlaskie-")))


def named_scene_cells() -> frozenset[tuple[int, int]]:
    import sys
    worldgen = str(Path(__file__).resolve().parents[1])
    if worldgen not in sys.path:
        sys.path.insert(0, worldgen)
    from regions import REGIONS

    cells = set()
    for rid, region in REGIONS.items():
        if rid.startswith("podlaskie-"):
            continue
        i, j = lattice_of_bbox(region.bbox)
        if tuple(round(v) for v in region.bbox) == tuple(round(v) for v in bbox_ij(i, j)):
            cells.add((i, j))
    return frozenset(cells)


def etap3_ids(*, exclude_named_scenes: bool = True) -> tuple[str, ...]:
    done = {parse_id(name) for name in etap12_ids()}
    skip = named_scene_cells() if exclude_named_scenes else frozenset()
    return tuple(tile_id(i, j) for i, j in voivodeship_cells() if (i, j) not in done and (i, j) not in skip)
