"""Eksport KTL2 kafli etapu 3 Podlasia (ADR 0546, D104) z zamkiem szwu scen.

Czyta Data/raw (OSM, NMT, BDOT10k). Nie zapisuje Data/raw/derived ani
Data/Regions/*/generated. Wynik: <out>/<kafel>.ktl oraz manifest.json z SHA-256.

Uruchomienie z katalogu worktree:
  pwsh -NoProfile -Command "& '...\\wgpy.cmd' tools/worldgen/ktl/export_batch.py --tiles podlaskie-090-108 --out artifacts/codex-ktl-q4-05-s25/ktl"
"""
from __future__ import annotations

import argparse
import hashlib
import functools
import json
import math
import re
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
WORLDGEN = ROOT / "tools" / "worldgen"
DEPS = ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "deps"
for extra in (ROOT, WORLDGEN, WORLDGEN / "ktl", DEPS):
    path = str(extra)
    if path not in sys.path:
        sys.path.insert(0, path)

from lz4.block import LZ4BlockError
import numpy as np
import pyogrio
import shapely
from pyproj import Transformer
from shapely.geometry import box, mapping

from fetch_osm import cached_pbf as find_pbf

cached_pbf = functools.cache(find_pbf)
from ktl import footprints, grid, heights, parcels, points, schema, seam
from osm_extract import _parse
from powiaty import load as load_powiaty
from powiaty import powiaty_for_bbox
from terrain import mosaic_nodes, nmt_sheet

GENERATOR_VERSION = 2
LIBRARY_VERSION = 1
TARGET_BYTES = 2_000_000
DEFAULT_OUT = ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "ktl"
TO_WGS84 = Transformer.from_crs(2180, 4326, always_xy=True)
TO_2180 = Transformer.from_crs(4326, 2180, always_xy=True)
WOJ_ADMIN = ROOT / "Data" / "Admin" / "powiaty_prg_podlasie.geojson"
RAW_GUGIK = ROOT / "Data" / "raw" / "gugik"
BDOT_LAYERS = {
    "OT_BUBD_A": "buildings",
    "OT_PTTR_A": "grass",
    "OT_PTLZ_A": "forest",
    "OT_PTWP_A": "water",
}
TREE_STEP_M = 16.0  # WORKING_VALUE: odstęp próbkowania drzew w lesie BDOT
EXTRA_NMT_ROOTS = (
    ROOT / "Data" / "raw" / "nmt-grajewo-2025",
    ROOT / "Data" / "raw" / "nmt-monki-2025",
    ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "nmt",
    Path(r"F:\kamion-archiwum\cache-prep\podlaskie-057-111\Data\raw\gugik\podlasie-s25"),
)
_OSM = {}
_OSM_UNION = None
_NMT = None
_POWIATY = None


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def library_digest() -> bytes:
    return hashlib.sha256(f"ktl-library-{LIBRARY_VERSION}".encode()).digest()


_NMT_YEAR_RE = re.compile(r"(20\d{2})")
_EDGE_SAMPLE_STEP_M = 32


def _nmt_year_of(path: Path) -> int | None:
    m = _NMT_YEAR_RE.search(path.parent.name)
    return int(m.group(1)) if m else None


def _file_sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def _select_nmt_candidate(godlo: str, candidates: list[Path], preferred_year: int | None = None) -> Path:
    """Pick one NMT file per godlo by explicit year; reject conflicting files in the winning year."""
    unique = sorted({p for p in candidates}, key=str)
    if len(unique) == 1:
        return unique[0]
    tagged = [(_nmt_year_of(p), p) for p in unique]
    if preferred_year is not None:
        pinned = [p for y, p in tagged if y == preferred_year]
        pool = pinned if pinned else unique
    else:
        known = [y for y, _ in tagged if y is not None]
        if known:
            latest = max(known)
            pool = [p for y, p in tagged if y == latest]
        else:
            pool = unique
    if len(pool) == 1:
        return pool[0]
    # Multiple files share the winning year: accept identical copies, reject real conflicts.
    sizes = {p.stat().st_size for p in pool}
    names = {p.name for p in pool}
    if len(sizes) > 1 or len(names) > 1:
        digests = {_file_sha256(p) for p in pool}
        if len(digests) > 1:
            raise ValueError(f"Conflicting NMT files for {godlo}: {[str(p) for p in pool]}")
    return pool[0]


def _index_asc(found: dict[str, list[Path]], folder: Path, recursive_one=False):
    if not folder.is_dir():
        return
    patterns = ["*.asc"]
    if recursive_one:
        patterns.append("*/*.asc")
    for pattern in patterns:
        for path in folder.glob(pattern):
            # Exclude NMPT (DSM with buildings/trees) — only terrain NMT belongs in this index.
            if "nmpt" in path.parent.name.lower():
                continue
            parts = path.stem.split("_", 2)
            godlo = parts[2] if len(parts) == 3 else path.stem
            found.setdefault(godlo, []).append(path)


def nmt_index(preferred_year: int | None = None):
    global _NMT
    if preferred_year is None and _NMT is not None:
        return _NMT
    candidates: dict[str, list[Path]] = {}
    _index_asc(candidates, RAW_GUGIK, recursive_one=True)
    for root in EXTRA_NMT_ROOTS:
        _index_asc(candidates, root, recursive_one=True)
    found = {
        godlo: _select_nmt_candidate(godlo, paths, preferred_year=preferred_year)
        for godlo, paths in sorted(candidates.items())
    }
    if preferred_year is None:
        _NMT = found
    return found


def powiat_boundaries():
    global _POWIATY
    if _POWIATY is None:
        _, _POWIATY = load_powiaty(WOJ_ADMIN)
    return _POWIATY


def _edge_segment_sheets(need: set[str], ax: float, ay: float, bx: float, by: float) -> None:
    length = int(round(max(abs(bx - ax), abs(by - ay))))
    if length <= 0:
        need.add(nmt_sheet(ax, ay))
        return
    ks = list(range(0, length, _EDGE_SAMPLE_STEP_M))
    if ks[-1] != length:
        ks.append(length)
    prev_k = ks[0]
    prev_s = nmt_sheet(ax, ay)
    need.add(prev_s)
    for k in ks[1:]:
        t = k / length
        cur_s = nmt_sheet(ax + (bx - ax) * t, ay + (by - ay) * t)
        need.add(cur_s)
        if cur_s != prev_s and k - prev_k > 1:
            # Binary search every transition down to 1 m nodes (handles narrow edge slivers).
            stack = [(prev_k, prev_s, k, cur_s)]
            while stack:
                ka, sa, kb, sb = stack.pop()
                if kb - ka <= 1:
                    continue
                km = (ka + kb) // 2
                tm = km / length
                sm = nmt_sheet(ax + (bx - ax) * tm, ay + (by - ay) * tm)
                need.add(sm)
                if sm != sa:
                    stack.append((ka, sa, km, sm))
                if sm != sb:
                    stack.append((km, sm, kb, sb))
        prev_k, prev_s = k, cur_s


def needed_sheets(bbox):
    x0, y0, x1, y1 = bbox
    need: set[str] = set()
    _edge_segment_sheets(need, x0, y0, x1, y0)
    _edge_segment_sheets(need, x0, y1, x1, y1)
    _edge_segment_sheets(need, x0, y0, x0, y1)
    _edge_segment_sheets(need, x1, y0, x1, y1)
    need.add(nmt_sheet((x0 + x1) / 2, (y0 + y1) / 2))
    return need


def bdot_path(teryt: str, layer: str) -> Path | None:
    folder = RAW_GUGIK / f"bdot10k-{teryt}" / "gpkg"
    path = folder / f"PL.PZGiK.335.BDOT10k.{teryt}__{layer}.gpkg"
    if path.is_file():
        return path
    extra = ROOT / "artifacts" / "codex-ktl-q4-05-s25" / "bdot" / f"bdot10k-{teryt}" / "gpkg" / path.name
    return extra if extra.is_file() else None


def tile_powiaty(bbox):
    try:
        return powiaty_for_bbox(bbox, boundaries=powiat_boundaries())
    except ValueError:
        return ()


def availability(tile: str, fill_gaps=False) -> dict:
    bbox = grid.bbox_of(tile)
    sheets = needed_sheets(bbox)
    have = nmt_index()
    missing_nmt = sorted(sheets - have.keys())
    counties = tile_powiaty(bbox)
    missing_bdot = [code for code in counties if bdot_path(code, "OT_BUBD_A") is None]
    reasons = []
    if missing_nmt and not fill_gaps:
        reasons.append("nmt:" + ",".join(missing_nmt))
    if not counties:
        reasons.append("prg")
    if missing_bdot:
        reasons.append("bdot:" + ",".join(missing_bdot))
    if cached_pbf() is None:
        reasons.append("osm")
    return {
        "tile": tile,
        "bbox": list(bbox),
        "powiaty": list(counties),
        "ready": not reasons,
        "reasons": reasons,
    }


def wgs84_bbox(bbox, margin_m=64.0):
    x0, y0, x1, y1 = bbox
    xs, ys = TO_WGS84.transform([x0 - margin_m, x1 + margin_m, x0 - margin_m, x1 + margin_m],
                                [y0 - margin_m, y0 - margin_m, y1 + margin_m, y1 + margin_m])
    return (min(xs), min(ys), max(xs), max(ys))


def _convert_osm(raw):
    converted = {}
    for name, records in raw.items():
        out = []
        for rec in records:
            geom = rec["geometry"]
            if geom.geom_type == "Point":
                x, y = TO_2180.transform(geom.x, geom.y)
                geom2180 = shapely.Point(x, y)
            elif geom.geom_type == "LineString":
                coords = [TO_2180.transform(x, y) for x, y in geom.coords]
                geom2180 = shapely.LineString(coords)
            else:
                geom2180 = shapely.transform(geom, lambda c: np.column_stack(TO_2180.transform(c[:, 0], c[:, 1])))
            item = dict(rec)
            item["geometry"] = geom2180
            out.append(item)
        converted[name] = out
    return converted


def preload_osm(bboxes):
    """Parse the OSM extract once for the union of tile boxes."""
    global _OSM_UNION
    boxes = [wgs84_bbox(b) for b in bboxes]
    union = (min(b[0] for b in boxes), min(b[1] for b in boxes),
             max(b[2] for b in boxes), max(b[3] for b in boxes))
    key = tuple(round(v, 5) for v in union)
    if _OSM_UNION is None or _OSM_UNION[0] != key:
        pbf = cached_pbf()
        if pbf is None:
            raise FileNotFoundError("missing pinned OSM PBF")
        _OSM_UNION = (key, _convert_osm(_parse(pbf, key)))
    return _OSM_UNION[1]


def osm_layers(bbox):
    key = tuple(round(v, 5) for v in wgs84_bbox(bbox))
    if _OSM_UNION is not None:
        union, layers = _OSM_UNION
        if union[0] <= key[0] and union[1] <= key[1] and union[2] >= key[2] and union[3] >= key[3]:
            return layers
    if key not in _OSM:
        pbf = cached_pbf()
        if pbf is None:
            raise FileNotFoundError("missing pinned OSM PBF")
        _OSM[key] = _convert_osm(_parse(pbf, key))
    return _OSM[key]


def read_bdot(tile_bbox, counties, layer):
    frames = []
    for code in counties:
        path = bdot_path(code, layer)
        if path is None:
            continue
        frames.append(pyogrio.read_dataframe(path, bbox=tile_bbox))
    if not frames:
        return []
    rows = []
    seen = set()
    for frame in frames:
        for rec in frame.itertuples(index=False):
            ident = str(getattr(rec, "LOKALNYID"))
            if ident in seen:
                continue
            seen.add(ident)
            geom = rec.geometry
            if geom is None or geom.is_empty:
                continue
            rows.append((ident, rec, geom))
    rows.sort(key=lambda item: item[0])
    return rows


def source_u64(text: str) -> int:
    value = int.from_bytes(hashlib.sha256(text.encode()).digest()[:8], "little")
    return value or 1


def building_features(rows, bbox):
    features = []
    for ident, rec, geom in rows:
        storeys = getattr(rec, "LICZBAKONDYGNACJI", None)
        try:
            storeys = float(storeys) if storeys is not None and str(storeys) not in ("", "None") else None
            if storeys is not None and not math.isfinite(storeys):
                storeys = None
        except (TypeError, ValueError):
            storeys = None
        if storeys is not None and not math.isfinite(storeys):
            storeys = None
        height = (storeys * 3.0 + 1.5) if storeys else 6.0  # WORKING_VALUE: jak buildings.py BASE_M
        features.append({
            "id": ident,
            "properties": {
                "footprint_source": "bdot10k",
                "function": getattr(rec, "FUNKCJAOGOLNABUDYNKU", None),
                "height_source": "bdot10k_storeys" if storeys else "default",
                "height_m": height,
            },
            "geometry": mapping(geom),
        })
    return features


def cover_masks(bbox, grass, forest, water):
    masks = [parcels.Mask(1, parcels.Material.GROUND, box(*bbox), priority=0)]
    for ident, rec, geom in grass:
        rodzaj = str(getattr(rec, "RODZAJ", "") or "")
        material = parcels.Material.FIELD if "uprawa" in rodzaj else parcels.Material.GROUND
        masks.append(parcels.Mask(source_u64("pttr:" + ident), material, geom))
    for ident, rec, geom in forest:
        masks.append(parcels.Mask(source_u64("ptlz:" + ident), parcels.Material.FOREST, geom))
    for ident, rec, geom in water:
        masks.append(parcels.Mask(source_u64("ptwp:" + ident), parcels.Material.WATER, geom))
    return masks


def road_fine(bbox, roads):
    fine = np.zeros((heights.COUNT, heights.COUNT), bool)
    west, south, east, north = bbox
    tile = box(west, south, east, north)
    for rec in roads:
        line = rec["geometry"].intersection(tile)
        if line.is_empty:
            continue
        geoms = getattr(line, "geoms", [line])
        for part in geoms:
            if part.is_empty or part.geom_type not in ("LineString", "LinearRing"):
                continue
            for x, y in part.coords:
                i = int((x - west) // heights.BLOCK)
                j = int((north - y) // heights.BLOCK)
                for dj in (-1, 0, 1):
                    for di in (-1, 0, 1):
                        jj, ii = j + dj, i + di
                        if 0 <= jj < heights.COUNT and 0 <= ii < heights.COUNT:
                            fine[jj, ii] = True
    fine[0, :] = fine[-1, :] = True
    fine[:, 0] = fine[:, -1] = True
    return fine


def sample_height(z, bbox, east, north):
    west, south, _, top = bbox
    col = int(round(east - west))
    row = int(round(top - north))
    col = min(max(col, 0), z.shape[1] - 1)
    row = min(max(row, 0), z.shape[0] - 1)
    return float(z[row, col])


def forest_points(forest, bbox, z, tile):
    west, south, east, north = bbox
    cx, cy = (west + east) / 2, (south + north) / 2
    rows = []
    for ident, rec, geom in forest:
        clipped = geom.intersection(box(west, south, east, north))
        if clipped.is_empty:
            continue
        minx, miny, maxx, maxy = clipped.bounds
        x = math.floor(minx / TREE_STEP_M) * TREE_STEP_M
        while x <= maxx:
            y = math.floor(miny / TREE_STEP_M) * TREE_STEP_M
            while y <= maxy:
                key = f"{tile}:{ident}:{int(x)}:{int(y)}"
                digest = hashlib.sha256(key.encode()).digest()
                jx = (digest[0] / 255 - 0.5) * TREE_STEP_M * 0.6
                jy = (digest[1] / 255 - 0.5) * TREE_STEP_M * 0.6
                px, py = x + jx, y + jy
                if west <= px < east and south <= py < north and clipped.contains(shapely.Point(px, py)):
                    variant = digest[2] % 3
                    species = ("tree_pine", "tree_spruce", "tree_birch")[digest[3] % 3]
                    rows.append({
                        "id": source_u64(key),
                        "e": px - cx,
                        "n": py - cy,
                        "z": sample_height(z, bbox, px, py),
                        "yaw": (digest[4] / 255) * math.tau,
                        "p": f"{species}_{variant}",
                        "v": variant,
                        "h": 12.0 + (digest[5] / 255) * 8.0,  # WORKING_VALUE wysokość drzewa
                    })
                y += TREE_STEP_M
            x += TREE_STEP_M
    return rows


def osm_points(osm, bbox, z, tile):
    west, south, east, north = bbox
    cx, cy = (west + east) / 2, (south + north) / 2
    rows = []
    for rec in osm.get("points", []):
        geom = rec["geometry"]
        if not (west <= geom.x < east and south <= geom.y < north):
            continue
        kind = rec.get("kind") or ""
        if kind == "highway=street_lamp":
            proto = "lamp_8m"
        elif kind in ("highway=stop", "highway=give_way"):
            proto = "sign_post"
        else:
            continue
        key = f"{tile}:osm:{rec['osm_id']}"
        rows.append({
            "id": source_u64(key),
            "e": geom.x - cx,
            "n": geom.y - cy,
            "z": sample_height(z, bbox, geom.x, geom.y),
            "yaw": 0.0,
            "p": proto,
        })
    return rows


def pack_index(tile, bbox, availability_row, counts):
    payload = json.dumps({
        "tile": tile,
        "bbox": list(bbox),
        "powiaty": availability_row["powiaty"],
        "counts": counts,
        "generator": GENERATOR_VERSION,
        "library": LIBRARY_VERSION,
    }, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode()
    return b"IDX1" + payload, 1


def export_tile(tile: str, gap_fill=None) -> tuple[bytes, dict]:
    info = availability(tile, True) if gap_fill else availability(tile)
    if not info["ready"]:
        raise RuntimeError(f"{tile} not ready: {info['reasons']}")
    bbox = grid.bbox_of(tile)
    if gap_fill:
        z, repairs = gap_fill.terrain(bbox)
    else:
        sheets = [nmt_index()[godlo] for godlo in sorted(needed_sheets(bbox))]
        z = mosaic_nodes(sheets, bbox)
    z, seam_report = seam.lock_tile(tile, z, bbox)
    if not np.isfinite(z).all():
        raise RuntimeError(f"{tile} NMT has gaps")
    base_cm = int(np.floor(np.nanmin(z) * 100))
    osm = gap_fill.osm(bbox) if gap_fill else osm_layers(bbox)
    roads = seam.drivable_roads(osm.get("roads", []))
    buildings = read_bdot(bbox, info["powiaty"], "OT_BUBD_A")
    grass = read_bdot(bbox, info["powiaty"], "OT_PTTR_A")
    forest = read_bdot(bbox, info["powiaty"], "OT_PTLZ_A")
    water = read_bdot(bbox, info["powiaty"], "OT_PTWP_A")

    if gap_fill and repairs["counts"][3]:
        country = gap_fill.country.intersection(box(*bbox).buffer(201))
        buildings = [(key, rec, geom.intersection(country)) for key, rec, geom in buildings]
        allowed = country.buffer(200)
        roads = [dict(rec, geometry=rec["geometry"].intersection(allowed)) for rec in roads]
    graph_raw, graph_n = seam.pack_graph(roads, bbox)
    rejected_buildings = []
    house_raw, house_audit = footprints.export(
        building_features(buildings, bbox), bbox, base_cm, rejected=rejected_buildings
    )
    repaired_buildings = [
        {k: row[k] for k in ("id", "part", "owner", "repaired", "before_m2", "after_m2")}
        for row in house_audit if "repaired" in row
    ]
    for row in repaired_buildings:
        print(f"REPAIRED {tile} {json.dumps(row, ensure_ascii=False)}", flush=True)
    for row in rejected_buildings:
        print(f"REJECTED {tile} {json.dumps(row, ensure_ascii=False)}", flush=True)
    cover_raw, cover_n = parcels.pack_parcels(bbox, cover_masks(bbox, grass, forest, water))
    fine = road_fine(bbox, roads)
    sw_cm = (int(round(bbox[0] * 100)), int(round(bbox[1] * 100)))
    edge_samples = {}
    west, south, east, north = bbox
    for k in range(0, heights.SIZE + 1, heights.FINE):
        for x, y in ((k, 0), (k, heights.SIZE), (0, k), (heights.SIZE, k)):
            edge_samples[sw_cm[0] + x * 100, sw_cm[1] + y * 100] = float(z[heights.SIZE - y, x])
    nmt_raw = heights.pack(z, fine, sw_cm, base_cm, edge_samples)
    point_rows = forest_points(forest, bbox, z, tile) + osm_points(osm, bbox, z, tile)
    point_raw = points.encode_points(point_rows, tile=tile, base_cm=base_cm)
    counts = {
        "graph": graph_n,
        "buildings": len(house_audit),
        "cover": cover_n,
        "points": len(point_rows),
        "nmt_bytes": len(nmt_raw),
    }
    if repaired_buildings:
        counts["repaired_buildings"] = len(repaired_buildings)
    if rejected_buildings:
        counts["rejected_buildings"] = len(rejected_buildings)
    if seam_report:
        counts["seam"] = seam_report
    index_raw, index_n = pack_index(tile, bbox, info, counts)
    source_hash = hashlib.sha256(json.dumps({
        "tile": tile, "bbox": bbox, "powiaty": info["powiaty"],
        "nmt": repairs if gap_fill else sorted(needed_sheets(bbox)),
        "generator": GENERATOR_VERSION,
    }, sort_keys=True).encode()).digest()
    i, j = grid.parse_id(tile)
    header = schema.Header(
        GENERATOR_VERSION, LIBRARY_VERSION, i * 1000 + j,
        sw_cm[0], sw_cm[1], base_cm,
        int.from_bytes(hashlib.sha256(tile.encode()).digest()[:8], "little"),
        source_hash, hashlib.sha256(b"").digest(), library_digest(),
    )
    blob = schema.encode(header, [
        schema.Section(1, 1, graph_n, graph_raw),
        schema.Section(2, 1, len(house_audit), house_raw),
        schema.Section(3, 1, cover_n, cover_raw),
        schema.Section(4, 1, 1, nmt_raw),
        schema.Section(5, 1, len(point_rows), point_raw),
        schema.Section(7, 1, index_n, index_raw),
    ])
    decoded, sections = schema.decode(blob)
    if decoded.grid_id != header.grid_id or set(sections) != {1, 2, 3, 4, 5, 7}:
        raise RuntimeError(f"{tile} roundtrip failed")
    report = {
        "tile": tile,
        "bytes": len(blob),
        "sha256": sha256_bytes(blob),
        "over_target": len(blob) > TARGET_BYTES,
        "counts": counts,
        "base_cm": base_cm,
        "generator": GENERATOR_VERSION,
    }
    if repaired_buildings:
        report["repaired_buildings"] = repaired_buildings
    if rejected_buildings:
        report["rejected_buildings"] = rejected_buildings
    if gap_fill:
        report["nmt_fill"] = repairs
    return blob, report


def validate_export(out: Path, manifest: Path, required=()) -> list[str]:
    """Audit the pinned snapshot against disk, including previously exported tiles."""
    data = json.loads(manifest.read_text(encoding="utf-8"))
    rows = data.get("tiles")
    if not isinstance(rows, dict) or not rows:
        return ["empty or invalid tiles"]
    errors = []
    contract = {"schema": schema.SCHEMA_VERSION, "generator": GENERATOR_VERSION,
                "library": LIBRARY_VERSION, "library_sha256": library_digest().hex()}
    for key, value in contract.items():
        if data.get(key) != value:
            errors.append(f"manifest: incompatible {key}")
    files = {path.stem: path for path in out.glob("*.ktl")}
    for tile in sorted(files.keys() - rows.keys()):
        errors.append(f"{tile}: outside snapshot")
    for tile in sorted(set(required) - rows.keys()):
        errors.append(f"{tile}: missing manifest entry")
    for tile, row in rows.items():
        if tile not in files:
            errors.append(f"{tile}: missing file")
            continue
        try:
            i, j = grid.parse_id(tile)
            path = files[tile]
            if path.stat().st_size > schema.MAX_TILE_BYTES:
                raise ValueError("oversized file")
            blob = path.read_bytes()
            header, sections = schema.decode(blob)
            if header.generator_version != GENERATOR_VERSION:
                errors.append(f"{tile}: generator v{header.generator_version}")
            if header.library_version != LIBRARY_VERSION or header.library_sha256 != library_digest():
                errors.append(f"{tile}: incompatible library")
            if header.grid_id != i * 1000 + j:
                errors.append(f"{tile}: wrong grid ID")
            if set(sections) != {1, 2, 3, 4, 5, 7} or any(s[0] != 1 for s in sections.values()):
                errors.append(f"{tile}: incompatible sections")
            if (not isinstance(row, dict) or row.get("tile") != tile
                    or row.get("generator") != GENERATOR_VERSION
                    or row.get("bytes") != len(blob) or row.get("sha256") != sha256_bytes(blob)):
                errors.append(f"{tile}: inconsistent manifest entry")
        except (OSError, ValueError, LZ4BlockError) as exc:
            errors.append(f"{tile}: {exc}")
    return errors


def write_manifest(out: Path, reports: list[dict]):
    path = out / "manifest.json"
    current = {"schema": 2, "generator": GENERATOR_VERSION, "library": LIBRARY_VERSION,
               "library_sha256": library_digest().hex(), "tiles": {}}
    if path.exists():
        current = json.loads(path.read_text(encoding="utf-8"))
    for row in reports:
        current["tiles"][row["tile"]] = row
    tmp = path.with_suffix(".json.tmp")
    tmp.write_text(json.dumps(current, indent=2, ensure_ascii=False, sort_keys=True) + "\n", encoding="utf-8")
    tmp.replace(path)
    return path


def publish(out, reports):
    # Same lock as retry_s25.py on the shared Windows archive.
    with (out / ".ktl2-manifest.lock").open("a+b") as lock:
        locked = False
        if sys.platform == "win32":
            import msvcrt
            lock.seek(0)
            msvcrt.locking(lock.fileno(), msvcrt.LK_LOCK, 1)
            locked = True
        try:
            write_manifest(out, reports)
        finally:
            if locked:
                import msvcrt
                lock.seek(0)
                msvcrt.locking(lock.fileno(), msvcrt.LK_UNLCK, 1)


def ready_tiles(limit=None):
    ready = []
    for tile in grid.etap3_ids():
        if availability(tile)["ready"]:
            ready.append(tile)
            if limit and len(ready) >= limit:
                break
    return ready


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--list", action="store_true")
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--validate", action="store_true", help="read-only audit of --out")
    parser.add_argument("--manifest", type=Path, help="pinned snapshot for --validate")
    parser.add_argument("--ready", type=int, default=0)
    parser.add_argument("--tiles")
    parser.add_argument("--list-file", type=Path)
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    parser.add_argument("--skip-existing", action="store_true", help="never overwrite existing <tile>.ktl files")
    parser.add_argument("--fill-gaps", action="store_true", help="ADR 0960 + marked regional S25 interpolation")
    parser.add_argument("--prg", type=Path, help="PRG A00 EPSG:2180")
    args = parser.parse_args(argv)
    if args.fill_gaps and (not args.prg or args.check or args.ready):
        parser.error("--fill-gaps requires --prg and explicit --tiles or --list-file")

    if args.list:
        ids = grid.etap3_ids()
        print(json.dumps({
            "grid": len(grid.voivodeship_cells()),
            "etap12": len(grid.etap12_ids()),
            "named_scenes": len(grid.named_scene_cells()),
            "etap3": len(ids),
        }))
        for tile in ids:
            print(tile)
        return 0

    tiles = []
    if args.tiles:
        tiles.extend(t.strip() for t in args.tiles.split(",") if t.strip())
    if args.list_file:
        tiles.extend(line.strip() for line in args.list_file.read_text(encoding="utf-8").splitlines() if line.strip())
    if args.ready:
        tiles.extend(ready_tiles(args.ready))
    if args.validate:
        errors = validate_export(args.out, args.manifest or args.out / "manifest.json", tiles)
        print(json.dumps({"errors": errors}, ensure_ascii=False))
        return int(bool(errors))
    if args.manifest:
        parser.error("--manifest requires --validate")
    if args.check:
        rows = [availability(tile) for tile in (tiles or grid.etap3_ids())]
        ready = sum(1 for row in rows if row["ready"])
        print(json.dumps({"checked": len(rows), "ready": ready}, ensure_ascii=False))
        for row in rows:
            if not row["ready"]:
                print(row["tile"], ",".join(row["reasons"]))
        return 0 if ready == len(rows) else 1

    if not tiles:
        parser.error("need --tiles, --list-file or --ready")

    args.out.mkdir(parents=True, exist_ok=True)
    reports = []
    blocked = []
    t0 = time.perf_counter()
    ready_boxes = []
    pending = []
    for tile in tiles:
        if args.skip_existing and (args.out / f"{tile}.ktl").exists():
            print(f"SKIP_EXISTING {tile}", flush=True)
            continue
        info = availability(tile, True) if args.fill_gaps else availability(tile)
        if not info["ready"]:
            blocked.append(info)
            print(f"BLOCKED {tile} {info['reasons']}", flush=True)
            continue
        pending.append(tile)
        ready_boxes.append(grid.bbox_of(tile))
    gap_fill = None
    if ready_boxes:
        layers = preload_osm(ready_boxes)
        if args.fill_gaps:
            from ktl.gaps import GapFill
            gap_fill = GapFill(args.prg, nmt_index(), (RAW_GUGIK, *EXTRA_NMT_ROOTS))
            gap_fill.index_osm(layers)
    published = 0
    try:
        for tile in pending:
            if args.skip_existing and (args.out / f"{tile}.ktl").exists():
                print(f"SKIP_EXISTING {tile}", flush=True)
                continue
            started = time.perf_counter()
            try:
                blob, report = export_tile(tile, gap_fill) if gap_fill else export_tile(tile)
            except (ValueError, RuntimeError, FileNotFoundError) as exc:
                blocked.append({"tile": tile, "reasons": [str(exc)]})
                print(f"BLOCKED {tile} {exc}", flush=True)
                continue
            target = args.out / f"{tile}.ktl"
            tmp = target.with_suffix(".ktl.tmp")
            tmp.write_bytes(blob)
            tmp.replace(target)
            report["seconds"] = round(time.perf_counter() - started, 3)
            reports.append(report)
            print(f"OK {tile} {report['bytes']} B {report['sha256']} {report['seconds']} s", flush=True)
            if len(reports) - published >= 20:
                publish(args.out, reports[published:])
                published = len(reports)
    finally:
        if len(reports) > published:
            publish(args.out, reports[published:])
            published = len(reports)
    if gap_fill and reports:
        from ktl.gaps import stitch
        changed = stitch(args.out, reports)
        if changed:
            publish(args.out, changed)
    errors = validate_export(args.out, args.out / "manifest.json", tiles) if reports else []
    summary = {
        "exported": len(reports),
        "blocked": len(blocked),
        "seconds": round(time.perf_counter() - t0, 3),
        "bytes": sum(r["bytes"] for r in reports),
        "over_target": [r["tile"] for r in reports if r["over_target"]],
        "blocked_tiles": blocked,
        "errors": errors,
    }
    (args.out / ("last-fill.json" if gap_fill else "last-run.json")).write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({k: summary[k] for k in ("exported", "blocked", "seconds", "bytes", "over_target")}), flush=True)
    for error in errors:
        print(f"INVALID {error}")
    return int(bool(errors or blocked or not reports))


if __name__ == "__main__":
    raise SystemExit(main())
