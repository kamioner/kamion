"""ADR 0960. Checked, offline overlays at integer EPSG:2180 nodes."""
import hashlib
import json
from pathlib import Path

import numpy as np
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]


def fill(z, country, measured, margin=32):
    """Modify z in place. Codes 0 original, 1 GRID1, 2 IDW, 3 continuation."""
    if z.shape != country.shape or measured.shape != z.shape or min(z.shape) <= 2 * margin:
        raise ValueError("Invalid NMT grid")
    classes = np.zeros(z.shape, np.uint8)
    valid = np.isfinite(z)
    take = country & ~valid & np.isfinite(measured)
    classes[take] = 1
    z[take] = measured[take]
    valid = country & np.isfinite(z)
    missing = country & ~valid
    core = missing[margin:-margin, margin:-margin] if margin else missing
    if core.sum() * 200 > core.size or not valid.any():
        raise ValueError("NMT gap exceeds ADR 0960")
    for row, col in np.argwhere(missing):
        window = np.s_[max(0, row-32):row+33, max(0, col-32):col+33]
        y, x = np.where(valid[window])
        d2 = (y + window[0].start-row)**2 + (x + window[1].start-col)**2
        close = d2 <= 32**2
        if not close.any():
            raise ValueError("No measured NMT within 32 m")
        z[row, col] = np.average(z[window][y[close], x[close]], weights=1/d2[close])
    classes[missing] = 2
    outside = ~country
    if outside.any():
        distance, nearest = ndimage.distance_transform_edt(outside, return_indices=True)
        edge = z[tuple(nearest)]
        # WORKING_VALUE: suppress small relief gradually over the first 32 metres.
        smooth = ndimage.gaussian_filter(edge, sigma=8)
        weight = np.minimum(distance / 32, 1)
        weight = weight**2 * (3 - 2*weight)
        z[outside] = (edge + weight * (smooth-edge))[outside]
        classes[outside] = 3
    return classes


def checked(record):
    path = ROOT / record["path"]
    if hashlib.sha256(path.read_bytes()).hexdigest() != record["sha256"]:
        raise ValueError(f"ADR 0960 SHA mismatch: {path}")
    return path


def policy(region):
    source = ROOT / "Data/Regions" / region / "sources.authored.json"
    if not source.exists():
        return None
    ref = json.loads(source.read_bytes()).get("adr0960")
    if not ref:
        return None
    spec = json.loads(checked(ref).read_bytes())
    if spec["region"] != region:
        raise ValueError("ADR 0960 region mismatch")
    return spec


def apply(z, bounds, spec):
    import rasterio
    if list(bounds) != spec["bounds"]:
        raise ValueError("ADR 0960 requires 32 m margin")
    with rasterio.open(checked(spec["mask"])) as ds:
        expected = ds.read(1)
    measured = np.full_like(z, np.nan)
    if "grid1" in spec:
        with rasterio.open(checked(spec["grid1"])) as ds:
            measured = ds.read(1)
    if "continuation" in spec:
        with rasterio.open(checked(spec["continuation"])) as ds:
            continuation = ds.read(1)
        outside = expected == 3
        if not np.array_equal(np.isfinite(continuation), outside):
            raise ValueError("Invalid shared PRG continuation")
        z[outside] = continuation[outside]
        actual = fill(z, np.ones_like(outside), measured)
        actual[outside] = 3
    else:
        actual = fill(z, expected != 3, measured)
    if not np.array_equal(actual, expected) or not np.isfinite(z).all():
        raise ValueError("ADR 0960 input coverage changed")


def boundary(spec):
    import shapely
    if spec and spec.get("prg"):
        return shapely.geometry.shape(spec["prg"])
    return None
