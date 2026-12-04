"""Chunked terrain meshes with LODs and skirts.

Chunk = CHUNK_M x CHUNK_M metres (256 m -> 8 x 8 chunks on a 2048 m tile). LOD k samples every 2^k m.
LOD0 (1 m) is split into 4 sub-grids of 128 m so every primitive fits 16-bit indices (129^2 vertices).
Inside / next to the road footprint, LOD>0 heights are the MINIMUM of the 1 m conformed heights in
the node's window, so coarse terrain never pokes through a road. Skirts (vertical strips hanging
from every chunk border) hide LOD cracks between neighbours.
"""

from __future__ import annotations

import numpy as np
from scipy import ndimage

CHUNK_M = 256
LODS = (1, 2, 4, 8)
SUB_M = 128
EDGES = {"north": (0, slice(None)), "east": (slice(None), -1),
         "south": (-1, slice(None)), "west": (slice(None), 0)}


def sample_surface(z, e0, n0, e, n, step=1, *, band=None):
    """Height on the same NW–SE triangles as grid_mesh, clamped to the grid edges."""
    x = np.clip((np.asarray(e, dtype=float) - e0) / step, 0, z.shape[1] - 1)
    y = np.clip((n0 - np.asarray(n, dtype=float)) / step, 0, z.shape[0] - 1)
    i = np.minimum(x.astype(int), z.shape[1] - 2)
    j = np.minimum(y.astype(int), z.shape[0] - 2)
    u, v = x - i, y - j
    def node(jj, ii):
        h = z[jj, ii].astype(float)
        if band == "fine":
            # TerrainBand may straighten odd vertices along any 8-cell block
            # edge, including the chunk boundary. Bound both block choices.
            for col, row, grid in ((ii, jj, z), (jj, ii, z.T)):
                use = (col % 2 == 1) & (row % 8 == 0)
                left = grid[row, np.maximum(0, col - 1)].astype(float)
                right = grid[row, np.minimum(grid.shape[1] - 1, col + 1)]
                h = np.where(use, np.minimum(h, (left + right) * .5), h)
        return h

    a, b, d, c = (node(jj, ii) for jj, ii in ((j, i), (j, i + 1), (j + 1, i), (j + 1, i + 1)))
    height = np.where(u >= v, (1 - u) * a + (u - v) * b + v * c,
                      (1 - v) * a + (v - u) * d + u * c)
    if band is not None:
        alternate = np.where(u + v <= 1, (1 - u - v) * a + u * b + v * d,
                             (1 - v) * b + (1 - u) * d + (u + v - 1) * c)
        height = np.minimum(height, alternate)
    return height


def fine_surface_profile(z, e0, n0, start, end):
    """Fractions and heights at the 1 m terrain triangle boundaries along a span."""
    origin = np.array([e0, n0])
    axes = np.array([1, -1])
    a, b = (point - origin for point in (start, end))
    a, b = a * axes, b * axes
    delta = b - a
    hi = np.array(z.shape[::-1]) - 1
    stops = [0.0, 1.0]
    for i in range(2):
        if delta[i] != 0:
            lo, upper = sorted((a[i], b[i]))
            grid = np.arange(max(0, np.floor(lo) + 1), min(hi[i] + 1, np.ceil(upper)))
            stops.extend((grid - a[i]) / delta[i])
    t = np.unique(stops)
    xy = np.clip(a + t[:, None] * delta, 0, hi)
    cell = np.floor((xy[:-1] + xy[1:]) * 0.5)
    local0, local1 = xy[:-1] - cell, xy[1:] - cell
    # Fine terrain can use either diagonal. The lowest of the two linear
    # profiles needs to satisfy the footing clearance at both sets of breaks.
    cuts = [t]
    for normal, offset in (([1, -1], 0), ([1, 1], 1)):
        f0, f1 = local0 @ normal - offset, local1 @ normal - offset
        crosses = f0 * f1 < 0
        cuts.append(t[:-1][crosses] + np.diff(t)[crosses] * f0[crosses] / (f0 - f1)[crosses])
    t = np.unique(np.concatenate(cuts))
    en = start + t[:, None] * (end - start)
    return t, sample_surface(z, e0, n0, *en.T, band="fine")


def lod_grid(zc, mask, step):
    if step == 1:
        return zc
    k = step + 1
    zmin = ndimage.minimum_filter(zc, size=k, mode="nearest")
    near = ndimage.maximum_filter(mask.astype(np.uint8), size=k + 2, mode="nearest").astype(bool)
    z = np.where(near, zmin, zc)
    return z[::step, ::step].copy()


def normals(z, step):
    gy, gx = np.gradient(z, step)        # rows = -N, cols = +E
    dzdE = gx
    dzdN = -gy
    n = np.dstack([-dzdE, -dzdN, np.ones_like(z)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n


def grid_mesh(z, nrm, e0, n0, step, i0, i1, j0, j1, skirt=1.0, col=None):
    """Vertices/tris for LOD-grid nodes [j0..j1] x [i0..i1] (inclusive). Node (j, i) is at
    E = e0 + i*step, N = n0 - j*step."""
    zz = z[j0:j1 + 1, i0:i1 + 1]
    nn = nrm[j0:j1 + 1, i0:i1 + 1]
    h, w = zz.shape
    I, Jg = np.meshgrid(np.arange(i0, i1 + 1), np.arange(j0, j1 + 1))
    E = e0 + I * step
    N = n0 - Jg * step
    V = np.column_stack([E.ravel(), N.ravel(), zz.ravel()])
    NR = nn.reshape(-1, 3)
    r, c = np.meshgrid(np.arange(h - 1), np.arange(w - 1), indexing="ij")
    a = (r * w + c).ravel()
    b = (r * w + c + 1).ravel()          # +E
    d = ((r + 1) * w + c).ravel()        # -N
    e = ((r + 1) * w + c + 1).ravel()
    # CCW seen from above in (E, N): a(E,N) -> d(E,N-1) -> e(E+1,N-1) ; a -> e -> b
    T = np.concatenate([np.column_stack([a, d, e]), np.column_stack([a, e, b])])
    # skirts along the 4 borders
    border = [np.arange(w), (h - 1) * w + np.arange(w)[::-1], np.arange(h)[::-1] * w, np.arange(h) * w + w - 1]
    # order each border so the skirt faces outward: walk the outline CW seen from above
    loops = [np.arange(w),                              # north edge, west->east
             np.arange(h) * w + (w - 1),                # east edge, north->south
             (h - 1) * w + np.arange(w)[::-1],          # south edge, east->west
             np.arange(h)[::-1] * w]                    # west edge, south->north
    del border
    Vs, Ns, Ts = [V], [NR], [T]
    CC = col[j0:j1 + 1, i0:i1 + 1].reshape(-1, col.shape[-1]) if col is not None else None
    Cs = [CC] if CC is not None else None
    base = len(V)
    for loop in loops:
        top = V[loop]
        bot = top.copy()
        bot[:, 2] -= skirt
        m = len(loop)
        Vs += [bot]
        Ns += [NR[loop]]
        if Cs is not None:
            Cs += [CC[loop]]
        ti = loop
        bi = base + np.arange(m)
        t1 = np.column_stack([ti[:-1], ti[1:], bi[1:]])
        t2 = np.column_stack([ti[:-1], bi[1:], bi[:-1]])
        Ts += [t1, t2]
        base += m
    if Cs is not None:
        return np.vstack(Vs), np.vstack(Ns), np.vstack(Ts), np.vstack(Cs)
    return np.vstack(Vs), np.vstack(Ns), np.vstack(Ts)


def lod_grids(zc, mask, low_cut=None):
    """Grids shared by terrain export and plant grounding, including the tunnel cut."""
    grids = {}
    for step in LODS:
        zl = lod_grid(zc, mask, step)
        if low_cut is not None and step >= 4:
            lm, lz = low_cut[0][::step, ::step], low_cut[1][::step, ::step]
            zl = np.where(lm, np.minimum(zl, lz), zl)
        grids[step] = zl
    return grids


def build_chunks(zc, mask, e0, n0, size_m, col=None, low_cut=None, grids=None, edge_normals=None):
    """Return {(ci, cj): {lod: [primitive dicts]}} for the whole tile.
    low_cut (ADR 0211): optional (node mask, node heights) applied to the LODs of 4 m and coarser (terrain_lod2 is the
    terrain collision): masked nodes are held at or below those heights (bands behind cut walls)."""
    nch = int(size_m // CHUNK_M)
    out = {}
    grids = lod_grids(zc, mask, low_cut) if grids is None else grids
    lod_cache = {step: (zl, normals(zl, step), None if col is None else col[::step, ::step])
                 for step, zl in grids.items()}
    for step, (_, nl, _) in lod_cache.items():
        for side, profile in (edge_normals or {}).items():
            nl[EDGES[side]] = profile[::step]
    for cj in range(nch):            # rows from north
        for ci in range(nch):        # columns from west
            lods = {}
            for li, step in enumerate(LODS):
                zl, nl, cl = lod_cache[step]
                per = CHUNK_M // step
                prims = []
                sub = SUB_M // step if step == 1 else per
                for sj in range(0, per, sub):
                    for si in range(0, per, sub):
                        i0 = ci * per + si
                        j0 = cj * per + sj
                        res = grid_mesh(zl, nl, e0, n0, step, i0, i0 + sub, j0, j0 + sub,
                                        skirt=1.0 + 0.5 * step, col=cl)
                        V, Nn, T = res[:3]
                        prims.append({"V": V, "N": Nn, "UV": V[:, :2].copy(), "T": T, "mat": "terrain_grass",
                                      "COL": res[3] if cl is not None else None})
                lods[li] = prims
            out[(ci, cj)] = lods
    return out
