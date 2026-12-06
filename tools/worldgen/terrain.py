"""Terrain heightmap from GUGiK NMT (ARC/INFO ASCII GRID, 1 m, PL-1992 + PL-EVRF2007-NH).

The NMT sheets use `xllcenter/yllcenter` at integer metres, so grid nodes coincide with integer
EPSG:2180 coordinates. The tile bbox has integer corners, so the heightmap is an exact *sample*
of the source grid (no interpolation) with (W+1) x (H+1) nodes: node (i, j) is at
x = xmin + i, y = ymax - j (row 0 = north edge, image order).
"""

from __future__ import annotations

from functools import lru_cache
from pathlib import Path

import numpy as np

NODATA = -9999.0


def read_asc(path: Path) -> tuple[dict, np.ndarray]:
    text = path.read_bytes()
    hdr, pos = {}, 0
    for _ in range(6):
        end = text.index(b"\n", pos)
        k, v = text[pos:end].split()
        hdr[k.decode().lower()] = float(v)
        pos = end + 1
    data = np.array(text[pos:].split(), dtype=np.float32)
    nrows, ncols = int(hdr["nrows"]), int(hdr["ncols"])
    data = data.reshape(nrows, ncols)
    if "xllcorner" in hdr:  # convert to centre convention
        hdr["xllcenter"] = hdr.pop("xllcorner") + hdr["cellsize"] / 2
        hdr["yllcenter"] = hdr.pop("yllcorner") + hdr["cellsize"] / 2
    return hdr, data


def mosaic_nodes(sheets: list[Path], bbox, step: float = 1.0) -> np.ndarray:
    """Return heights at integer nodes of bbox (row 0 = north). NaN where no data."""
    x0, y0, x1, y1 = bbox
    w = int(round((x1 - x0) / step)) + 1
    h = int(round((y1 - y0) / step)) + 1
    out = np.full((h, w), np.nan, dtype=np.float64)
    for p in sorted(sheets):
        hdr, d = read_asc(p)
        cs = hdr["cellsize"]
        if abs(cs - step) > 1e-9:
            raise ValueError(f"{p.name}: cellsize {cs} != {step}")
        nrows, ncols = d.shape
        sx0 = hdr["xllcenter"]
        sy_top = hdr["yllcenter"] + (nrows - 1) * cs
        # overlap in node indices
        ox = np.arange(w) * step + x0                     # tile node x
        oy = y1 - np.arange(h) * step                     # tile node y (north->south)
        ci = np.rint((ox - sx0) / cs).astype(int)
        rj = np.rint((sy_top - oy) / cs).astype(int)
        okx = (ci >= 0) & (ci < ncols) & (np.abs(sx0 + ci * cs - ox) < 1e-6)
        oky = (rj >= 0) & (rj < nrows) & (np.abs(sy_top - rj * cs - oy) < 1e-6)
        if not okx.any() or not oky.any():
            continue
        sub = d[np.ix_(rj[oky], ci[okx])].astype(np.float64)
        sub[(sub <= NODATA + 1) | (sub == hdr.get("nodata_value", NODATA))] = np.nan
        tgt = out[np.ix_(np.where(oky)[0], np.where(okx)[0])]
        fill = np.isnan(tgt) & ~np.isnan(sub)
        # where both sheets have data they must agree (overlapping sheet margins)
        both = ~np.isnan(tgt) & ~np.isnan(sub)
        if both.any():
            diff = np.nanmax(np.abs(tgt[both] - sub[both]))
            if diff > 0.05:
                print(f"[terrain] WARNING {p.name}: overlap disagreement up to {diff:.3f} m")
        tgt[fill] = sub[fill]
        out[np.ix_(np.where(oky)[0], np.where(okx)[0])] = tgt
    return out


def fill_nmt_from_sheets(z: np.ndarray, bbox, sheets: list[Path]) -> int:
    """Supply measured heights only at missing nodes of the primary survey."""
    alternate = mosaic_nodes(sheets, bbox)
    fill = ~np.isfinite(z) & np.isfinite(alternate)
    z[fill] = alternate[fill]
    return int(fill.sum())


def encode_u16(z: np.ndarray) -> tuple[np.ndarray, dict]:
    """Quantise heights to uint16: z = offset + value * scale. Offset/scale rounded for readability."""
    zmin, zmax = float(np.nanmin(z)), float(np.nanmax(z))
    offset = float(np.floor(zmin) - 1.0)
    span = float(np.ceil(zmax) + 1.0) - offset
    scale = span / 65535.0
    q = np.rint((z - offset) / scale)
    q = np.clip(np.nan_to_num(q, nan=0), 0, 65535).astype("<u2")
    return q, {"offset_m": offset, "scale_m_per_unit": scale, "span_m": span,
               "quantisation_step_mm": round(scale * 1000, 4)}


def hillshade(z: np.ndarray, cell=1.0, az_deg=315.0, alt_deg=45.0, zf=1.0) -> np.ndarray:
    gy, gx = np.gradient(np.nan_to_num(z, nan=np.nanmean(z)) * zf, cell)
    slope = np.pi / 2 - np.arctan(np.hypot(gx, gy))
    aspect = np.arctan2(-gx, gy)
    az, alt = np.radians(az_deg), np.radians(alt_deg)
    hs = np.sin(alt) * np.sin(slope) + np.cos(alt) * np.cos(slope) * np.cos(az - aspect)
    return np.clip(hs, 0, 1)


def sample(z: np.ndarray, bbox, x: float, y: float) -> float:
    """Bilinear sample of node grid at EPSG:2180 point."""
    x0, _, _, y1 = bbox
    fx, fy = x - x0, y1 - y
    h, w = z.shape
    if not (0 <= fx <= w - 1 and 0 <= fy <= h - 1):
        return float("nan")
    i, j = int(np.floor(fx)), int(np.floor(fy))
    tx, ty = fx - i, fy - j
    # Exact grid lines only need their own samples. In particular the south
    # and east edges are the final row and column of this inclusive grid.
    xs = ((i, 1 - tx), (i + 1, tx)) if tx else ((i, 1.0),)
    ys = ((j, 1 - ty), (j + 1, ty)) if ty else ((j, 1.0),)
    return float(sum(z[row, col] * wx * wy for row, wy in ys for col, wx in xs))

@lru_cache(maxsize=1)
def _to_geographic():
    from pyproj import Transformer
    return Transformer.from_crs(2180, 4258, always_xy=True)


def nmt_sheet(x, y):
    """Polish 1:5000 sheet in the geographic IMW subdivision, EPSG:2180 input."""
    from math import floor
    lon, lat = _to_geographic().transform(x, y)
    band = floor(lat / 4)
    zone = floor((lon + 180) / 6)
    col = (lon - (zone * 6 - 180)) * 2
    row = ((band + 1) * 4 - lat) * 3
    parts = [chr(65 + band), str(zone + 1), str(1 + floor(row) * 12 + floor(col))]
    for alphabet in ("ABCD", "abcd", "1234", "1234"):
        col, row = 2 * (col % 1), 2 * (row % 1)
        parts.append(alphabet[2 * floor(row) + floor(col)])
    return "-".join(parts)


def repair_nmt(z, bbox, sheet_ids, road_footprints):
    """Fill enclosed 8-connected holes from original finite perimeter samples (IDW)."""
    from scipy import ndimage
    from shapely.geometry import Point

    missing = ~np.isfinite(z)
    if not missing.any():
        return []
    kernel = np.ones((3, 3), dtype=bool)
    labels, _ = ndimage.label(missing, structure=kernel)
    fills = []
    roads = None
    for label, (rows, cols) in enumerate(ndimage.find_objects(labels), 1):
        rr, cc = np.nonzero(labels[rows, cols] == label)
        rr += rows.start
        cc += cols.start
        points = []
        for r, c in zip(rr, cc):
            x, y = int(bbox[0] + c), int(bbox[3] - r)
            sheet = nmt_sheet(x, y)
            if sheet not in sheet_ids:
                raise ValueError(f"Missing NMT sheet {sheet} at EPSG:2180 ({x}, {y}); acquire sheet")
            points.append((x, y))
        if len(points) > 16 or rows.start == 0 or cols.start == 0 or rows.stop == z.shape[0] or cols.stop == z.shape[1]:
            raise ValueError(f"NMT gap too large or not enclosed: {len(points)} samples at {points[0]}")
        if roads is None:
            if road_footprints is None:
                raise ValueError("NMT gap requires road footprints")
            roads = road_footprints()
        in_road = any(roads.query(Point(x, y), predicate="intersects").size for x, y in points)
        # In an enclosed 8-connected component only a singleton has eight valid neighbours.
        if in_road and len(points) != 1:
            raise ValueError(f"NMT gap in road footprint: {len(points)} samples at {points[0]}")
        # A one-cell ring excludes all other holes and all previously repaired values.
        r0, c0 = rows.start - 1, cols.start - 1
        view = labels[r0:rows.stop+1, c0:cols.stop+1]
        ring = ndimage.binary_dilation(view == label, structure=kernel) & (view == 0)
        dr, dc = np.nonzero(ring)
        dr += r0
        dc += c0
        for r, c in zip(rr, cc):
            weights = 1.0 / np.hypot(dr-r, dc-c)
            z[r, c] = np.average(z[dr, dc], weights=weights)
        fills.append({"method": "IDW", "in_road": in_road, "samples": len(points), "bbox_epsg2180": [
            int(bbox[0]+cc.min()), int(bbox[3]-rr.max()),
            int(bbox[0]+cc.max()), int(bbox[3]-rr.min())]})
    return fills
