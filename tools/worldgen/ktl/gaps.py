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


def edge_adjustment(z, codes, target):
    """Centimetres. Fade corrections into synthetic terrain over 128 m (WORKING_VALUE)."""
    delta = np.zeros_like(z, dtype=float)
    for view, grid, values in zip((delta, delta[::-1], delta.T, delta.T[::-1]),
                                  (z, z[::-1], z.T, z.T[::-1]), target):
        diff = values - grid[0]
        if np.any(diff):
            t = np.arange(64) / 64
            view[:64] += (1-t*t*(3-2*t))[:, None] * diff
    delta[codes < 2] = 0
    for view, grid, values in zip((delta, delta[::-1], delta.T, delta.T[::-1]),
                                  (z, z[::-1], z.T, z.T[::-1]), target):
        view[0] = values - grid[0]
    return np.rint(delta).astype("i4")


def stitch(out, reports):
    """Reconcile the packed 2 m borders. Older archive tiles remain read-only."""
    import json
    from dataclasses import replace
    from ktl import heights, schema, grid, points

    manifest = json.loads((out / "manifest.json").read_text(encoding="utf8"))["tiles"]
    selected = {r["tile"] for r in reports}
    coords = {grid.parse_id(t): t for t in selected}
    neighbours = {(i+dx, j+dy) for i,j in coords for dx in (-1,0,1) for dy in (-1,0,1)}
    edges = {}
    corners = {}

    def read(tile):
        data = (out / (tile+".ktl")).read_bytes()
        if hashlib.sha256(data).hexdigest() != manifest[tile]["sha256"]:
            raise ValueError(f"{tile} SHA mismatch")
        h, sections = schema.decode(data)
        z, _ = heights.unpack(sections[4][2], h.base_evrf_cm)
        return h, sections, z

    for ij in sorted(neighbours, key=lambda p: (p not in coords, p)):
        i, j = ij
        tile = f"podlaskie-{i:03}-{j:03}"
        if tile not in manifest:
            continue
        _, _, z = read(tile)
        borders = (z.data[0], z.data[-1], z.data[:,0], z.data[:,-1])
        for key, row in zip(((i,j+1,0),(i,j,0),(i,j,1),(i+1,j,1)), borders):
            edges[key] = row.copy()
        for x in (0,1):
            for y in (0,1):
                corners[i+x,j+y] = z.data[y-1,-x]

    changed = []
    for report in reports:
        tile = report["tile"]
        i,j = grid.parse_id(tile)
        target = [edges[key].copy() for key in ((i,j+1,0),(i,j,0),(i,j,1),(i+1,j,1))]
        for x in (0,1):
            for y in (0,1):
                target[1-y][-x] = target[2+x][y-1] = corners[i+x,j+y]
        h, sections, z = read(tile)
        meta = report["nmt_fill"]
        codes = np.frombuffer(zlib.decompress(base64.b64decode(meta["repairs"]["zlib_base64"])),
                              "u1").reshape(meta["shape"])[::2,::2]
        delta = edge_adjustment(z.data, codes, target)
        if not delta.any():
            continue
        meta["edge_delta_cm"] = dict(sha256=hashlib.sha256(delta.astype("<i4").tobytes()).hexdigest(),
                                     max_abs=int(np.abs(delta).max()),
                                     measured=int(np.count_nonzero(delta[codes < 2])))
        base = h.base_evrf_cm
        v, count, raw = sections[4]
        raw = raw[:heights.FLAGS] + heights._encode((z.data+delta)[~z.mask], base)
        sections[4] = v, count, raw
        v, count, pts = sections[5]
        rows = points.decode_points(pts, base_cm=base)
        for row in rows.values():
            row.pop("cell")
            row["z"] += delta[round((1024-row["n"])/2),round((1024+row["e"])/2)] / 100
        sections[5] = v, count, points.encode_points(rows.values(), tile=tile, base_cm=base)
        report["counts"]["nmt_bytes"] = len(raw)
        v, count, idx = sections[7]
        index = json.loads(idx[4:])
        index["counts"] = report["counts"]
        sections[7] = v, count, b"IDX1"+json.dumps(index,sort_keys=True,separators=(",",":")).encode()
        h = replace(h, overrides_sha256=bytes.fromhex(meta["edge_delta_cm"]["sha256"]))
        blob = schema.encode(h, [schema.Section(k,*val) for k,val in sections.items()])
        schema.decode(blob)
        tmp = out / (tile+".ktl.tmp")
        tmp.write_bytes(blob)
        tmp.replace(out / (tile+".ktl"))
        report.update(bytes=len(blob), sha256=hashlib.sha256(blob).hexdigest(),
                      over_target=len(blob)>2_000_000)
        changed.append(report)
    return changed
