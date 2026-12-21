"""ADR 0960 dla KTL. Kod 4 oznacza dodatkową aproksymację S25 w kraju."""
import base64
import hashlib
import zlib
from functools import lru_cache

import numpy as np
import pyogrio
import rasterio
import shapely
from scipy.ndimage import map_coordinates, distance_transform_edt
from scipy.signal import fftconvolve
from scipy.spatial import cKDTree

PAD = 32
CORE = np.s_[PAD:-PAD, PAD:-PAD]


def mask_record(mask):
    raw = mask.astype("u1").tobytes()
    return dict(sha256=hashlib.sha256(raw).hexdigest(),
                zlib_base64=base64.b64encode(zlib.compress(raw)).decode())


def repair(z, country, alternate, background):
    """Grid 1 m with 32 m halo. Only measured Polish nodes contribute."""
    z = np.where(country, z, np.nan).astype(float)
    valid = np.isfinite(z)
    missing = country & ~valid
    codes = np.where(country[CORE], alternate[CORE], 3).astype("u1")
    out = z[CORE].copy()
    small = missing[CORE].sum() * 200 <= out.size
    if not np.isfinite(out).all():
        y, x = np.mgrid[-PAD:PAD+1, -PAD:PAD+1]
        d2 = x*x + y*y
        kernel = np.where((d2 > 0) & (d2 <= PAD**2), 1 / np.maximum(d2, 1), 0)
        weights = fftconvolve(valid.astype(float), kernel, mode="valid")
        near = weights > 0.5 / PAD**2
        local = fftconvolve(np.nan_to_num(z), kernel, mode="valid") / np.maximum(weights, 1e-6)
        use = near & missing[CORE]
        out[use] = local[use]
        codes[use] = 2
        # WORKING_VALUE: smoothstep over the halo, then regional IDW surface.
        far = ~valid[CORE] & (~near | ~country[CORE])
        if far.any() or not small:
            regional = background()
            distance = (distance_transform_edt(~valid)[CORE] if valid.any()
                        else np.full(out.shape, PAD))
            t = np.minimum(distance / PAD, 1)
            blend = t*t*(3-2*t)
            blend[~near] = 1
            transition = far | (missing[CORE] & (distance > PAD/2) & (not small))
            if not small:
                inner = missing[CORE]
                u = np.clip(2*t[inner]-1, 0, 1)
                blend[inner] = u*u*(3-2*u)
            out[transition] = (local*(1-blend) + regional*blend)[transition]
            codes[transition & country[CORE]] = 4
    if not np.isfinite(out).all():
        raise ValueError("No measured NMT neighbours")
    return out, dict(shape=list(out.shape), order="uint8 NW row-major 1m",
                     counts=np.bincount(codes.ravel(), minlength=5).tolist(),
                     small=bool(small), repairs=mask_record(codes),
                     country=mask_record(country[CORE]))


@lru_cache(maxsize=32)
def load(path):
    with rasterio.open(path) as ds:
        x, y = ds.xy(0, 0)
        if ds.res != (1., 1.) or x != round(x) or y != round(y):
            raise ValueError(f"Bad NMT alignment {path}")
        z = ds.read(1, out_dtype="float32")
        z[(z <= -9998) | (z == ds.nodata)] = np.nan
        return int(x), int(y), z


class GapFill:
    def __init__(self, path, index, folders):
        frame = pyogrio.read_dataframe(path)
        if frame.crs.to_epsg() != 2180 or frame.empty:
            raise ValueError("Expected PRG A00 EPSG:2180")
        self.country = frame.geometry.union_all()
        shapely.prepare(self.country)
        self.sha = hashlib.sha256(path.read_bytes()).hexdigest()
        self.index = index
        self.paths = list(sorted(set(index.values())))
        for folder in folders:
            for p in sorted(folder.glob("*/*.asc")):
                if p.stem.split("_", 2)[-1] in index and p != index[p.stem.split("_", 2)[-1]]:
                    self.paths.append(p)
        bounds = []
        for p in self.paths:
            with p.open("rb") as src:
                h = dict(src.readline().lower().split() for _ in range(6))
            x = float(h.get(b"xllcenter", h.get(b"xllcorner")))
            y = float(h.get(b"yllcenter", h.get(b"yllcorner")))
            bounds.append(shapely.box(x, y, x+int(h[b"ncols"]), y+int(h[b"nrows"])))
        self.tree = shapely.STRtree(bounds)

    @lru_cache(maxsize=512)
    def samples(self, path):
        # WORKING_VALUE: common 64 m lattice of actual measurements.
        x, y, z = load(path)
        rows, cols = np.mgrid[y%64:z.shape[0]:64, -x%64:z.shape[1]:64]
        v = z[rows, cols]
        ok = np.isfinite(v) & shapely.intersects_xy(self.country, x+cols, y-rows)
        return np.column_stack((x+cols[ok], y-rows[ok], v[ok]))

    def regional(self, bbox):
        w, s, e, n = bbox
        # WORKING_VALUE: 16 nearest samples on shared 16 m output lattice.
        yy, xx = np.mgrid[n:s-1:-16, w:e+1:16]
        for radius in (2048, 4096, 8192, 16384):
            ids = sorted(self.tree.query(shapely.box(w-radius,s-radius,e+radius,n+radius)))
            if not ids:
                continue
            data = np.vstack([self.samples(self.paths[i]) for i in ids])
            if len(data) < 16:
                continue
            data = data[np.unique(data[:, :2], axis=0, return_index=True)[1]]
            dist, idx = cKDTree(data[:, :2]).query(np.stack((xx, yy), axis=-1), k=16)
            if dist.max() >= radius:
                continue
            weight = 1/np.maximum(dist, 1)**2
            field = (weight*data[idx, 2]).sum(-1)/weight.sum(-1)
            return map_coordinates(field, np.mgrid[0:n-s+1, 0:e-w+1]/16, order=1)
        raise ValueError("No regional NMT neighbours within 16 km")

    def terrain(self, bbox):
        w, s, e, n = map(int, bbox)
        left, top = w-PAD, n+PAD
        rect = shapely.box(left, s-PAD, e+PAD, top)
        country = shapely.intersects_xy(self.country, np.arange(left,e+PAD+1)[None,:],
                                        np.arange(top,s-PAD-1,-1)[:,None])
        z = np.full(country.shape, np.nan, np.float32)
        alt = np.zeros_like(country)
        sources = []
        for i in sorted(self.tree.query(rect)):
            p = self.paths[i]
            x, y, v = load(p)
            a, b = max(left,x), min(top,y)
            width = min(e+PAD+1,x+v.shape[1])-a
            height = b-max(s-PAD-1,y-v.shape[0])
            if min(width,height) <= 0:
                continue
            sl = np.s_[top-b:top-b+height, a-left:a-left+width]
            sub = v[y-b:y-b+height, a-x:a-x+width]
            use = ~np.isfinite(z[sl]) & np.isfinite(sub) & country[sl]
            if use.any():
                z[sl][use] = sub[use]
                alt[sl][use] = i >= len(self.index)
                sources.append(p.name)
        out, meta = repair(z, country, alt, lambda: self.regional((w,s,e,n)))
        meta.update(prg_sha256=self.sha, sheets=sources)
        return out, meta

    def index_osm(self, layers):
        self.layers = {k: (layers[k], shapely.STRtree([r["geometry"] for r in layers[k]]))
                       for k in ("roads", "points")}

    def osm(self, bbox):
        rect = shapely.box(*bbox)
        return {k: [rows[i] for i in sorted(tree.query(rect))]
                for k, (rows, tree) in self.layers.items()}
