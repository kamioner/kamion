"""Sprawdzenie zasięgu lokalnych arkuszy GUGiK, bez dostępu sieciowego."""


from pathlib import Path

import numpy as np
import rasterio
from rasterio.warp import transform_bounds
from shapely import union_all
from shapely.geometry import box

RAW = Path("Data/raw/gugik")


def raster_bounds(path):
    if path.suffix == ".npz":
        with np.load(path) as cache:
            return box(*cache["bbox"])
    with rasterio.open(path) as dataset:
        # Pliki ASCII z katalogów gugik-nmt są arkuszami PL-1992.
        if dataset.crs:
            return box(*transform_bounds(dataset.crs, "EPSG:2180", *dataset.bounds))
        if path.suffix == ".asc":
            return box(*dataset.bounds)
    raise ValueError(f"Brak układu współrzędnych: {path}")


def coverage(route, cells):
    result = {}
    for name in ("nmt", "nmpt", "orto"):
        groups = {}
        for directory in sorted(RAW.glob(f"gugik-{name}-*")):
            for path in sorted(directory.iterdir()):
                if path.suffix not in {".asc", ".tif", ".npz"}:
                    continue
                sheet = raster_bounds(path)
                if not any(cell.intersects(sheet) for cell in cells.values()):
                    continue
                groups.setdefault(directory.name, []).append(sheet)
        footprints = {group: union_all(sheets) for group, sheets in groups.items()}
        union = union_all(list(footprints.values()))
        result[name] = {
            "route_m": route.intersection(union).length,
            "groups": list(footprints),
            "cells_pct": {
                str(key): round(100 * cell.intersection(union).area / cell.area, 2)
                for key, cell in cells.items()
                if cell.intersection(union).area > 0
            },
        }
    return result

