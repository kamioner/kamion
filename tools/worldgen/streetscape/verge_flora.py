"""Roadside sward of kerbless (rural) road sides (ADR 0324; critic s24 wave 6 # 2.5, 3.3, 3.5).

What was there: the ground shoulder is a clean gravel strip with a ruler edge, the ditch one dark `verge_grass`
texture from the shoulder to the field (a different material than the meadow behind it: a straight tone step along the
ditch crown, ADR 0321 "otwarte"), no blade of grass standing anywhere.

What this module does (generator only, no shader change):
  1. sections(parts): finds every kerbless side strip in the road mesh buffer - the `shoulder_gravel` part and the
     `verge_grass` parts of the ditch that follow it (roads.network.side_profile RURAL: front slope, bottom, back
     slope) - and returns its cross-section per station.
  2. tag_for_terrain(): the ditch grass parts get the ":vg" source suffix, so build_world.merge_verge_into_terrain
     makes them part of the terrain primitives (ADR 0110 mechanism): the ditch is drawn by the terrain grass shader
     with the ground masks of its nodes - the same sward as the field, a soft transition, no material step.
  3. ditch_colours(): ground masks along the ditch bottom: damp, mossy-dark patches (G), bare wet soil spots (A), rank
     unmown grass on the slopes (B) - broken up by a smooth noise along the road, never one band.
  4. build(): standing grass as alpha-clip cards (material `verge_tufts`, Kamion/World PlotKit, layer `banks` = High
     content, chunk LOD0 / LOD1, no shadow): short tufts creeping from the ditch crown onto the gravel (the shoulder
     edge stops being a ruler line and its width varies), medium tufts on the slopes, tall grass / sedge 0.45-0.9 m in
     the damp bottom. Most cards stand ACROSS the road: a driver looks along the road and sees their faces.
All sizes and densities WORKING_VALUE (no survey; Mapillary DK65 / DW671 frames of Data/raw/mapillary viewed only).
Deterministic: every draw is a sha1 of the part source, the station and a salt.
"""
from __future__ import annotations

import hashlib
import io
import math
from pathlib import Path

import numpy as np
from scipy import ndimage

from . import verge_atlas as VA

LAYER = "banks"
MAT = "verge_tufts"
MATERIALS = {MAT: {"color": [1.0, 1.0, 1.0], "rough": 0.9, "texture": MAT, "alpha_cutoff": 0.5,
                   "vertex_color": True, "shader": "Kamion/World PlotKit"}}
# r5 (fields3-s24, critic wave10-pre 1 / #7 "ten sam sprite w równym rytmie"): the r4 atlas had 16 tufts of ONE growth
# form and the cards stood at a stepped spacing along two lines (gravel edge, slope). Now:
#  - the atlas (streetscape.verge_atlas) holds 16 plants of different growth forms - grass tussocks, bleached stalks,
#    dock, tansy, yarrow, mugwort, chicory, rosettes, clover, flattened dead grass - plus the maize rows of ADR 0334 r3;
#  - a card maps ONE plant, picked by the zone (shoulder edge / slope / ditch bottom) from a weight table, with
#    COLONIES: a forb dominates a stretch of 10-40 m and is rare elsewhere (tansy and mugwort grow in stands);
#  - positions come from jittered cluster centres along the chainage, with probabilities modulated by two
#    density noises and local road context;
#  - shoulder-edge plants spread over a band (onto the gravel and, where the ground is known, up to EDGE_OUT_M
#    behind it) instead of one line; every card has its own scale (SCALE), width, turn and tone.
TEX_W, TEX_H = VA.TEX_W, VA.TEX_H
TEX_M = 4.0                      # metres of sward one texture width stands for
NT = VA.NT                       # plants per atlas row; a card maps one
V_SHORT = VA.V_SHORT             # atlas rows (v from the image bottom): shoulder-edge plants / tall plants
V_TALL = VA.V_TALL
V_PAD = 0.006
GRASS = ("tuft", "tuft_dry", "wisp", "flat_dead", "tussock", "tussock_dry", "stalks")
FORMS_EDGE = (("tuft", 0.32), ("tuft_dry", 0.18), ("rosette", 0.12), ("clover", 0.12), ("flat_dead", 0.12),
              ("wisp", 0.08), ("hawkbit", 0.03), ("yarrow_low", 0.03))
FORMS_SLOPE_FRONT = (("tussock", 0.36), ("tussock_dry", 0.28), ("stalks", 0.20), ("yarrow", 0.06), ("tansy", 0.04),
                     ("mugwort", 0.03), ("chicory", 0.02), ("dock", 0.01))
FORMS_SLOPE = (("tussock", 0.30), ("tussock_dry", 0.22), ("stalks", 0.18), ("mugwort", 0.09), ("dock", 0.07),
               ("tansy", 0.06), ("yarrow", 0.05), ("chicory", 0.03))
FORMS_BOTTOM = (("tussock", 0.45), ("stalks", 0.25), ("dock", 0.12), ("tussock_dry", 0.10), ("mugwort", 0.08))
FORMS_BAULK = (("tussock_dry", 0.26), ("tussock", 0.24), ("stalks", 0.22), ("mugwort", 0.12), ("tansy", 0.08),
               ("dock", 0.04), ("yarrow", 0.04))
FORM_H = {"clover": 0.50, "rosette": 0.78, "flat_dead": 0.45, "hawkbit": 0.88, "stalks": 1.25, "mugwort": 1.28,
          "tansy": 1.15, "dock": 1.08, "chicory": 1.18, "yarrow": 0.98}      # relative height of a form (grass = 1)
COLONY_M = 16.0                  # correlation length of the forb colonies along the road
COLONY_T = 0.56                  # colony noise above this = a stand of one forb
COLONY_BOOST = 3.2               # moderate stand boost (10.0 turned 23 m stretches into a single-species soldier line)
FORB_OUTSIDE = 0.30              # weight of background forbs, keeping stands distinct without boosting the dominant form
CL_CELL_M = 2.0                  # Poisson cluster cell size along the global chainage
CL_SPAN_M = (0.45, 1.75)         # longitudinal spread (radius) of one clump
CL_N_EDGE = (3, 7)               # plants per clump on the shoulder edge
CL_N_SLOPE = (3, 6)              # plants per clump on the ditch slopes
CL_N_BOTTOM = (3, 7)             # plants per clump in the ditch bottom
CL_PROB_EDGE = 0.62              # baseline cluster probability per CL_CELL_M cell (modulated by macro density & context)
CL_PROB_SLOPE = 0.54
CL_PROB_BOTTOM = 0.62
POST_RADIUS_M = 3.0              # unmown clump boost around guide posts / sign posts
DRIVEWAY_FADE_M = 6.0            # mowing/wear fade distance around driveway crossings (keepout)
DENS_M = (11.0, 34.0)            # the two macro noise periods of the density
DENS_T = (0.34, 0.74)            # smoothstep of the mixed noise; below the low threshold only the baseline probability remains
SCALE = (0.45, 1.45)             # per-card height scale (wider spread breaks uniform heights)
EDGE_OUT_M = 0.95                # shoulder-edge plants up to this far behind the gravel (needs the ground height)
CROSS_SHARE = 0.25               # tall plants with a second card across the first (volume from the side)
TONE = (0.86, 1.06)              # per-card brightness (foliage occlusion scale)
H_EDGE = (0.11, 0.34)
H_SLOPE = (0.18, 0.48)
H_SLOPE_MAX = 0.72               # cap of a slope plant (scale x form)
H_BOTTOM = (0.40, 0.88)
W_CARD = (0.42, 1.05)
EDGE_REACH_M = 0.45              # how far a shoulder-edge tuft may stand on the gravel (from its outer edge)
PATCH_M = 14.0                   # correlation length of the density patches along the road
MIN_DITCH_M = 0.22               # shallower "ditches" (flat verges) get no tall bottom grass
SINK_M = 0.05                    # card foot below the surface
OCC = (0.86, 1.00)             # softened foot occlusion: avoids dark triangular blotches in overcast (CRITIC #2)
NODE_R_M = 0.9                   # ground-mask nodes painted around the ditch bottom line


def _h(*key):
    return int(hashlib.sha1(":".join(str(k) for k in key).encode()).hexdigest()[:8], 16) / 0xFFFFFFFF


def _vnoise(key, s, period):
    """Smooth value noise in 0..1 along a chainage (hash lattice, cosine interpolation)."""
    x = s / period
    i = math.floor(x)
    f = x - i
    f = 0.5 - 0.5 * math.cos(math.pi * f)
    return _h(key, "vn", i) * (1.0 - f) + _h(key, "vn", i + 1) * f


def _density(src, zone, sc):
    v = 0.6 * _vnoise(src + ":d1" + zone, sc, DENS_M[0]) + 0.4 * _vnoise(src + ":d2" + zone, sc, DENS_M[1])
    t = min(max((v - DENS_T[0]) / (DENS_T[1] - DENS_T[0]), 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)


def pick_form(table, src, sc, u):
    """Growth form of a plant at chainage sc (u: its own uniform draw): the table weights, bent by the forb colonies."""
    w = [x for _, x in table]
    forbs = [i for i, (n, _) in enumerate(table) if n not in GRASS]
    if forbs:
        g = _vnoise(src + ":col", sc, COLONY_M)
        dom = forbs[int(_h(src, "colf", math.floor(sc / COLONY_M + 0.5)) * len(forbs)) % len(forbs)] if g > COLONY_T else -1
        w = [x * ((COLONY_BOOST if i == dom else FORB_OUTSIDE) if i in forbs else 1.0) for i, x in enumerate(w)]
    c, tot = 0.0, sum(w)
    for (n, _), x in zip(table, w):
        c += x
        if u * tot <= c:
            return n
    return table[-1][0]


def form_uv(form):
    """(u0, u1, v0, v1) of a growth form in the atlas."""
    if form in VA.SHORT_FORMS:
        k, vrow = VA.SHORT_FORMS.index(form), V_SHORT
    else:
        k, vrow = VA.TALL_FORMS.index(form), V_TALL
    return k / NT, (k + 1) / NT, vrow[0] + V_PAD, vrow[1] - V_PAD


# ------------------------------------------------------------------------------------------------ texture
def texture(seed=334):
    return VA.texture(seed)


def export_textures(tex_dir):
    tex_dir = Path(tex_dir)
    tex_dir.mkdir(parents=True, exist_ok=True)
    b = io.BytesIO()
    texture().save(b, format="PNG", optimize=False)
    p = tex_dir / f"{MAT}.png"
    if not p.exists() or p.read_bytes() != b.getvalue():
        p.write_bytes(b.getvalue())


# ------------------------------------------------------------------------------------------------ sections
def sections(parts):
    """Kerbless side strips of the road mesh: [{src, X (n, k, 3) cross-section points per station from the inner
    gravel edge outward, seg (n - 1,) bool: the strip is drawn between stations i and i + 1, ditch: bool,
    grass: [Part] the verge_grass parts of the ditch}]. X columns: 0 gravel inner, 1 gravel outer, then - with a
    ditch - 2 bottom inner, 3 bottom outer, 4 crown behind the ditch."""
    out = []
    n_parts = len(parts)
    for i, p in enumerate(parts):
        if p.layer != "road" or p.mat != "shoulder_gravel" or len(p.V) < 4 or len(p.V) % 2:
            continue
        n = len(p.V) // 2
        cols = [p.V[0::2], p.V[1::2]]
        grass = []
        for k in range(1, 4):
            if i + k >= n_parts:
                break
            q = parts[i + k]
            if q.layer != "road" or q.mat != "verge_grass" or q.src.split(":vg")[0] != p.src or len(q.V) != len(p.V):
                break
            cols.append(q.V[1::2])
            grass.append(q)
        # r3: the outer skirt / flange of the back slope (4th verge part of the strip) goes to the terrain with the
        # ditch - left as `verge_grass` it stayed a dark band behind the ditch crown (r2 bv_side_ditch)
        skirt = []
        if len(grass) == 3 and i + 4 < n_parts:
            q = parts[i + 4]
            if q.layer == "road" and q.mat == "verge_grass" and q.src.split(":vg")[0] == p.src and len(q.V) == len(p.V):
                skirt = [q]
        seg = np.zeros(max(n - 1, 0), bool)
        if len(p.T):
            seg[np.clip(np.asarray(p.T).min(1) // 2, 0, n - 2)] = True
        ditch = len(cols) == 5
        if ditch and len(grass[1].T):                    # the bottom must be drawn too
            sb = np.zeros(n - 1, bool)
            sb[np.clip(np.asarray(grass[1].T).min(1) // 2, 0, n - 2)] = True
            seg_b = sb
        else:
            seg_b = np.zeros(n - 1, bool)
        out.append({"src": p.src, "X": np.stack(cols, axis=1), "seg": seg, "seg_bottom": seg_b, "ditch": ditch,
                    "grass": (grass + skirt) if ditch else []})
    return out


def tag_for_terrain(secs):
    """The ditch grass parts become terrain (see the module docstring, 2.). Returns the number of parts tagged."""
    n = 0
    for s in secs:
        for q in s["grass"]:
            if not q.src.endswith(":vg"):
                q.src = q.src + ":vg"
                n += 1
    return n


def ditch_colours(col, hf, secs, report=None):
    """Ground masks (R road distance, G forest floor = dark damp litter / moss, B unmown, A bare soil) along the
    ditch bottoms. col: (H, W, 4) on the 1 m terrain grid of `hf`."""
    if col is None or not secs:
        return col
    c = np.array(col, dtype=np.float32, copy=True)
    H, W = c.shape[:2]
    damp = np.zeros((H, W), np.float32)
    soil = np.zeros((H, W), np.float32)
    rank = np.zeros((H, W), np.float32)
    npts = 0
    for s in secs:
        if not s["ditch"]:
            continue
        X = s["X"]
        depth = X[:, 1, 2] - X[:, 2, 2]
        mid = 0.5 * (X[:, 2, :2] + X[:, 3, :2])
        ch = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(mid, axis=0).T))])
        for k in range(len(mid) - 1):
            if not s["seg_bottom"][k] or min(depth[k], depth[k + 1]) < MIN_DITCH_M:
                continue
            L = max(float(ch[k + 1] - ch[k]), 1e-6)
            for t in np.arange(0.0, 1.0, min(1.0, 0.5 / L)):
                q = mid[k] * (1 - t) + mid[k + 1] * t
                sc = ch[k] + t * L
                dv = _vnoise(s["src"], sc, PATCH_M)
                sv = _vnoise(s["src"] + ":soil", sc, 5.0)
                i0, j0 = q[0] - hf.x0, hf.y1 - q[1]
                for dj in (-1, 0, 1):
                    for di in (-1, 0, 1):
                        i, j = int(round(i0)) + di, int(round(j0)) + dj
                        if not (0 <= i < W and 0 <= j < H):
                            continue
                        r = math.hypot(i - i0, j - j0)
                        if r > NODE_R_M + 0.6:
                            continue
                        w = max(0.0, 1.0 - r / (NODE_R_M + 0.6))
                        damp[j, i] = max(damp[j, i], w * (0.10 + 0.28 * max(0.0, dv - 0.25) / 0.75))
                        soil[j, i] = max(soil[j, i], w * (0.42 if sv > 0.72 else 0.0))
                        rank[j, i] = max(rank[j, i], w * 0.55)
                npts += 1
    damp = ndimage.gaussian_filter(damp, 0.8)        # r2: no per-node triangles of dark ground
    soil = ndimage.gaussian_filter(soil, 0.6)
    c[..., 1] = np.maximum(c[..., 1], damp)
    c[..., 3] = np.maximum(c[..., 3], soil)
    c[..., 2] = np.where(c[..., 2] <= 0.80, np.maximum(c[..., 2], rank * 0.9), c[..., 2])     # > 0.8 = field flag
    if report is not None:
        report["ditch_mask_samples"] = npts
    return c


def median_colours(col, hf, origin, overrides, guardrail_runs, carriage, report, parts=()):
    """Paint pockets of damp and dry sward between paired ground rails, on terrain and its verge ribbons."""
    import shapely
    from shapely.geometry import LineString

    from .vegetation import _vnoise as ground_noise

    pairs = [o["ways"] for o in overrides if o.get("kind") == "median_sward"]
    if col is None or not pairs:
        return col
    rails = []
    for run in guardrail_runs:
        pts = np.asarray(run["pts"])
        if len(pts) >= 2:
            rails.append((run["key"], LineString(pts[:, :2]), not pts[:, 3].any()))

    # The rail emitter puts the grass side on the right of the emitted post line.
    # WORKING_VALUE: an 8 m reach handles this narrow separator; inset the paint
    # from the posts by 0.65 m and leave a fade at the ends of the paired runs.
    swaths = {}
    for key, line, on_ground in rails:
        if on_ground and key.endswith(":median"):
            way = key.split(":")[1]
            swaths.setdefault(way, []).append(line.buffer(-8.0, single_sided=True))
    patches = []
    for a, b in pairs:
        left = shapely.union_all(swaths.get(f"w{a}", []))
        right = shapely.union_all(swaths.get(f"w{b}", []))
        patches.append(left.intersection(right))
    corridor = shapely.union_all(patches).buffer(-.65)
    if not corridor.is_empty:
        keepout = [line.buffer(.65) for _, line, _ in rails if line.distance(corridor) < .65]
        corridor = corridor.difference(shapely.union_all([carriage.buffer(.75), *keepout]))
    stats = report["median_sward"] = {"area_m2": round(corridor.area, 1), "nodes": 0, "verge_vertices": 0}
    if corridor.is_empty:
        return col

    x, y = origin
    boundary = corridor.boundary
    shapely.prepare(corridor)

    def tones(e, n):
        fade = np.minimum(shapely.distance(shapely.points(e, n), boundary) / .65, 1.0)
        damp, dry = np.array([
            [ground_noise(x + a, y + b, 4.5, "median-damp"), ground_noise(x + a, y + b, 2.3, "median-dry")]
            for a, b in zip(e, n)
        ]).T
        return fade * .43 * np.clip((damp - .38) / .62, 0, 1), fade * .48 * np.clip((dry - .45) / .55, 0, 1)

    # A MEDIAN_RURAL ribbon can cover the entire terrain strip in a tight separator.
    # The visible ribbon gets the same pockets as a tint of its existing grass set.
    prefixes = tuple(f"c:w{way}:" for pair in pairs for way in pair)
    for p in parts:
        if (p.layer != "road" or p.mat != "verge_grass" or p.COL is not None
                or not p.src.startswith(prefixes) or p.src.endswith(":vg")):
            continue
        e, n = p.V.T[:2]
        used = np.unique(p.T)
        active = used[shapely.contains_xy(corridor, e[used], n[used])]
        if not len(active):
            continue
        damp, dry = tones(e[active], n[active])
        p.COL = np.full((len(p.V), 4), .5, dtype=np.float32)
        p.COL[active, :3] = 0.5 * (1.0 + np.outer(damp, [-.90, -.75, -1.0]) + np.outer(dry, [.19, .06, -.22]))
        p.COL[:, 3] = 0.0
        p.COL[active, 3] = 1.0
        stats["verge_vertices"] += len(active)

    xmin, ymin, xmax, ymax = corridor.bounds
    i = np.arange(max(0, math.ceil(xmin - hf.x0)), min(col.shape[1], math.floor(xmax - hf.x0) + 1))
    j = np.arange(max(0, math.ceil(hf.y1 - ymax)), min(col.shape[0], math.floor(hf.y1 - ymin) + 1))
    ii, jj = np.meshgrid(i, j)
    e, n = hf.x0 + ii, hf.y1 - jj
    active = shapely.contains_xy(corridor, e, n) & (col[jj, ii, 2] <= .8)
    i, j, e, n = ii[active], jj[active], e[active], n[active]
    if not len(e):
        return col
    damp, dry = tones(e, n)
    c = np.array(col, copy=True)
    c[j, i, 1] = np.minimum(1.0, c[j, i, 1] + damp)
    c[j, i, 2] = np.minimum(.8, c[j, i, 2] + dry)
    stats["nodes"] = int(np.count_nonzero((c[j, i] != col[j, i]).any(axis=1)))
    return c


# ------------------------------------------------------------------------------------------------ geometry
def _fol(nrm, occ):
    n = np.asarray(nrm, float)
    n = n / max(float(np.linalg.norm(n)), 1e-9) * min(max(float(occ), 0.05), 1.0)
    return [n[0] * 0.5 + 0.5, n[1] * 0.5 + 0.5, n[2] * 0.5 + 0.5, 1.0]


class _Sec:
    """Cross-section sampler of one strip: position at (station index + fraction, metres from the inner gravel edge)."""

    def __init__(self, X):
        self.X = X
        d = np.hypot(*np.diff(X[:, :, :2], axis=1).transpose(2, 0, 1))      # (n, k - 1) plan widths
        self.u = np.concatenate([np.zeros((len(X), 1)), np.cumsum(d, axis=1)], axis=1)
        mid = X[:, 1, :2]
        self.ch = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(mid, axis=0).T))])

    def at(self, k, t, lat):
        """Point at station k + t (0 <= t <= 1), `lat` metres from the inner gravel edge along the cross-section."""
        out = []
        for kk in (k, k + 1):
            u, X = self.u[kk], self.X[kk]
            lt = min(max(lat, 0.0), float(u[-1]))
            j = int(min(np.searchsorted(u, lt, side="right") - 1, len(u) - 2))
            w = (lt - u[j]) / max(float(u[j + 1] - u[j]), 1e-6)
            out.append(X[j] * (1 - w) + X[j + 1] * w)
        return out[0] * (1 - t) + out[1] * t

    def at_ch_frac(self, ch0, ch1, t):
        """Approximate plan position of the shoulder outer edge at fraction t between chainage ch0 and ch1."""
        sc = ch0 + t * (ch1 - ch0)
        k = int(min(max(np.searchsorted(self.ch, sc, side="right") - 1, 0), len(self.ch) - 2))
        L = max(float(self.ch[k + 1] - self.ch[k]), 1e-6)
        f = min(max((sc - float(self.ch[k])) / L, 0.0), 1.0)
        return self.X[k, 1, :2] * (1.0 - f) + self.X[k + 1, 1, :2] * f

    def frame(self, k):
        """Unit (along, outward) plan vectors of segment k."""
        a = self.X[k + 1, 1, :2] - self.X[k, 1, :2]
        a = a / max(float(np.hypot(*a)), 1e-9)
        o = self.X[k, 1, :2] - self.X[k, 0, :2]
        if float(np.hypot(*o)) < 1e-6:
            o = np.array([a[1], -a[0]])
        o = o - a * float(o @ a)
        o = o / max(float(np.hypot(*o)), 1e-9)
        return a, o


def _card(sec, k, t, lat, ang, w, h, form, key, V, UV, C, T, zfn=None):
    """One vertical card centred at (k + t, lat), turned `ang` rad from the outward direction, w wide, h high; its
    two feet follow the cross-section - or, behind its outer edge, the ground zfn(e, n) (r5)."""
    a, o = sec.frame(k)
    ca, sa = math.cos(ang), math.sin(ang)
    umax = float(min(sec.u[k][-1], sec.u[k + 1][-1]))
    out = max(lat - umax, 0.0) if zfn is not None else 0.0
    ctr = sec.at(k, t, lat)
    cxy = ctr[:2] + o * out
    feet = []
    for sg in (-1.0, 1.0):
        xy = cxy + (o * ca + a * sa) * (sg * w / 2)
        if out > 0.0:
            z = float(zfn(xy[0], xy[1]))
        else:
            z = sec.at(k, t, lat + sg * ca * w / 2)[2]
        feet.append([xy[0], xy[1], z - SINK_M])
    lean = (o * (-sa) + a * ca) * (h * 0.18 * (2.0 * _h(*key, "ln") - 1.0))
    u0, u1, v0, v1 = form_uv(form)
    if _h(*key, "um") < 0.5:         # mirrored
        u0, u1 = u1, u0
    n0 = len(V)
    V += [feet[0], feet[1], [feet[0][0] + lean[0], feet[0][1] + lean[1], feet[0][2] + h + SINK_M],
          [feet[1][0] + lean[0], feet[1][1] + lean[1], feet[1][2] + h + SINK_M]]
    UV += [[u0, v0], [u1, v0], [u0, v1], [u1, v1]]
    nrm = (o[0] * 0.25, o[1] * 0.25, 1.0)
    tone = TONE[0] + (TONE[1] - TONE[0]) * _h(*key, "tn")
    C += [_fol(nrm, OCC[0] * tone)] * 2 + [_fol(nrm, OCC[1] * tone)] * 2
    T += [(n0, n0 + 1, n0 + 3), (n0, n0 + 3, n0 + 2)]


def _clusters(ch0, ch1, src, zone, cl_prob, n_range, sec, seg_mask, keepout=None, post_kd=None, depth_fn=None):
    """Poisson-clustered plant positions along global chainage between ch0 and ch1.
    Clusters produce natural tufts separated by bare gaps, boosted near ditches / guide posts and thinned near driveways."""
    q0 = int(math.floor((ch0 - CL_SPAN_M[1] - 0.5) / CL_CELL_M))
    q1 = int(math.floor((ch1 + CL_SPAN_M[1] + 0.5) / CL_CELL_M))
    for qc in range(q0, q1 + 1):
        sc_c = (qc + 0.1 + 0.8 * _h(src, zone, qc, "cc")) * CL_CELL_M
        dens = _density(src, zone, sc_c)
        # Map global cluster centre onto segment [ch0, ch1] when nearby to evaluate context (posts, driveways, ditch)
        t_ctx = min(max((sc_c - ch0) / max(ch1 - ch0, 1e-6), 0.0), 1.0)
        ctx_pt = sec.at_ch_frac(ch0, ch1, t_ctx)
        post_boost = 1.0
        if post_kd is not None and ctx_pt is not None:
            d_post, _ = post_kd.query(ctx_pt[:2])
            if d_post < POST_RADIUS_M:
                post_boost = 1.0 + 1.4 * (1.0 - d_post / POST_RADIUS_M)
        drive_mul = 1.0
        if keepout is not None and ctx_pt is not None:
            from shapely.geometry import Point
            d_ko = float(keepout.distance(Point(float(ctx_pt[0]), float(ctx_pt[1]))))
            if d_ko < DRIVEWAY_FADE_M:
                # Fade out density on the mown approach (0.5..6 m), while leaving raw keepout hits to be culled cleanly
                drive_mul = 0.60 if d_ko < 0.25 else (0.20 + 0.80 * (d_ko / DRIVEWAY_FADE_M) ** 1.3)
        ditch_mul = depth_fn(t_ctx) if depth_fn is not None else 1.0
        prob = min(0.95, cl_prob * (0.20 + 0.80 * dens) * post_boost * drive_mul * ditch_mul)
        if post_boost > 1.3 and _h(src, zone, qc, "cp") < 0.75:
            pass
        elif _h(src, zone, qc, "cp") >= prob:
            continue
        span = CL_SPAN_M[0] + (CL_SPAN_M[1] - CL_SPAN_M[0]) * _h(src, zone, qc, "cw")
        n_lo, n_hi = n_range
        n_plants = n_lo + int(round((n_hi - n_lo) * (0.4 * dens + 0.6 * _h(src, zone, qc, "cn"))))
        if post_boost > 1.3:
            n_plants = min(n_hi + 2, n_plants + 2)
        if drive_mul < 0.45:
            n_plants = max(1, n_plants // 2)
        cl_lat_bias = _h(src, zone, qc, "cl")  # shared lateral band anchor with per-plant jitter inside clump
        for m in range(n_plants):
            key = (src, zone, qc, m)
            # Irregular placement inside cluster: core + scattered outliers
            u_off = _h(*key, "ds")
            ds = (u_off - 0.5) * 2.0 * span * (0.65 + 0.35 * _h(*key, "dr"))
            sc = sc_c + ds
            if ch0 <= sc < ch1:
                yield sc, key, dens, cl_lat_bias


def _scale(key):
    """Per-card height scale SCALE[0] .. SCALE[1], wide distribution."""
    u = _h(*key, "sc")
    return SCALE[0] + (SCALE[1] - SCALE[0]) * (0.5 + 0.5 * math.copysign(abs(2.0 * u - 1.0) ** 1.15, u - 0.5))


def _turn(key, spread):
    """Card turn from the outward direction: rotated freely inside clumps so cards never stand in parallel rows."""
    if _h(*key, "o") < 0.42:
        return (_h(*key, "a") - 0.5) * 2.0 * spread
    return _h(*key, "a") * math.pi


def build(buf, secs, report=None, layer=LAYER, zfn=None, keepout=None, posts=None):
    """Grass / forb cards of every kerbless side strip (see the module docstring, 4.; clustered scatter). zfn(e, n):
    terrain height - lets the shoulder-edge plants of a flat verge stand behind the gravel. keepout: shapely geometry
    (plan) where no card stands - the paved driveway crossings over the verge / ditch. posts: optional iterable of
    (e, n) points for guide / sign posts where unmown clumps thicken. Returns the triangle count."""
    import shapely
    ntri = 0
    ncard = {"edge": 0, "slope": 0, "bottom": 0}
    skipped = 0
    if keepout is not None and not keepout.is_empty:
        shapely.prepare(keepout)
    else:
        keepout = None
    post_kd = None
    if posts:
        from scipy.spatial import cKDTree
        pts_arr = np.asarray([(float(p[0]), float(p[1])) for p in posts], float)
        if len(pts_arr):
            post_kd = cKDTree(pts_arr)
    forms = {}
    for s in secs:
        X = s["X"]
        if len(X) < 2 or not s["seg"].any():
            continue
        sec = _Sec(X)
        V, UV, C, T = [], [], [], []
        src = s["src"]

        def put(zone, k, x, L, lat, ang, w, h, form, key):
            nonlocal skipped
            if keepout is not None:
                p_ = sec.at(k, x / L, lat)
                if shapely.intersects_xy(keepout, float(p_[0]), float(p_[1])):
                    skipped += 1
                    return
            _card(sec, k, x / L, lat, ang, w, h, form, key, V, UV, C, T, zfn=zfn)
            ncard[zone] += 1
            forms[form] = forms.get(form, 0) + 1
            if form in VA.TALL_FORMS and _h(*key, "x") < CROSS_SHARE:
                _card(sec, k, x / L, lat, ang + math.pi / 2 + (_h(*key, "b") - 0.5) * 0.9, w, h * 0.90, form,
                      key + ("x",), V, UV, C, T, zfn=zfn)
                ncard[zone] += 1

        # Precompute segment index -> boundary fade for culled segments (~seg) near junctions / driveways
        seg_active = s["seg"]
        seg_fade = np.ones(len(X) - 1, float)
        for k in range(len(X) - 1):
            if not seg_active[k]:
                continue
            # Check nearby inactive segments within ~4 m
            d_cut = 99.0
            for kk in range(max(0, k - 3), min(len(X) - 1, k + 4)):
                if not seg_active[kk]:
                    d_cut = min(d_cut, abs(sec.ch[k] - sec.ch[kk]))
            if d_cut < 4.0:
                seg_fade[k] = 0.25 + 0.75 * (d_cut / 4.0)

        for k in range(len(X) - 1):
            if not seg_active[k]:
                continue
            ch0, ch1 = float(sec.ch[k]), float(sec.ch[k + 1])
            L = ch1 - ch0
            if L < 0.2:
                continue
            cut_mul = seg_fade[k]
            ug = float(min(sec.u[k][1], sec.u[k + 1][1]))               # gravel width
            # ---- shoulder edge: low plants in natural tufts across a wider band (not a single ruler line)
            if ug > 0.15:
                behind = EDGE_OUT_M if (zfn is not None or s["ditch"]) else 0.0
                if s["ditch"]:
                    behind = min(behind, max(float(min(sec.u[k][2], sec.u[k + 1][2])) - ug - 0.05, 0.0))
                for sc, key, dens, cl_lat in _clusters(
                    ch0, ch1, src, "e", CL_PROB_EDGE * cut_mul, CL_N_EDGE,
                    sec, seg_active, keepout=keepout, post_kd=post_kd,
                    depth_fn=lambda _: (0.85 + 0.30 * min(float(max(X[k, 1, 2] - X[k, 2, 2], 0.0)) / 0.55, 1.0)) if s["ditch"] else 0.75
                ):
                    reach = min(EDGE_REACH_M * (0.25 + 0.75 * _vnoise(src + ":r", sc, 6.0)), 0.65 * ug)
                    # Blend clump anchor with wide per-plant scatter across [ug - reach, ug + behind]
                    v = min(max(0.45 * cl_lat + 0.55 * _h(*key, "l"), 0.0), 1.0)
                    lat = ug - reach * (1.0 - v / 0.42) if v < 0.42 else ug + behind * ((v - 0.42) / 0.58)
                    form = pick_form(FORMS_EDGE, src, sc, _h(*key, "f"))
                    sc_ = _scale(key)
                    h = (H_EDGE[0] + (H_EDGE[1] - H_EDGE[0]) * _h(*key, "h") * (0.45 + 0.55 * dens)) * sc_ * FORM_H.get(form, 1.0)
                    h = min(max(h, H_EDGE[0]), H_EDGE[1] * 1.15)
                    w = (W_CARD[0] + (0.82 - W_CARD[0]) * _h(*key, "w")) * (0.78 + 0.26 * sc_)
                    put("edge", k, sc - ch0, L, lat, _turn(key, 1.3), w, h, form, key)
            if not s["ditch"]:
                continue
            ub0 = float(max(sec.u[k][2], sec.u[k + 1][2]))
            ub1 = float(min(sec.u[k][3], sec.u[k + 1][3]))
            uc = float(min(sec.u[k][4], sec.u[k + 1][4]))
            depth = float(min(X[k, 1, 2] - X[k, 2, 2], X[k + 1, 1, 2] - X[k + 1, 2, 2]))
            ditch_scale = min(max(0.45 + 0.85 * (depth / 0.55), 0.45), 1.30)
            # ---- slopes: clustered tufts & mixed forbs (fewer upright dark docks right along front edge)
            for sc, key, dens, cl_lat in _clusters(
                ch0, ch1, src, "s", CL_PROB_SLOPE * cut_mul, CL_N_SLOPE,
                sec, seg_active, keepout=keepout, post_kd=post_kd,
                depth_fn=lambda _: ditch_scale
            ):
                front = _h(*key, "f") < 0.45
                lo, hi = (ug + 0.12, ub0 + 0.10) if front else (ub1 - 0.08, uc - 0.08)
                if hi - lo <= 0.25:
                    continue
                u_lat = min(max(0.50 * cl_lat + 0.50 * _h(*key, "l"), 0.0), 1.0)
                lat = lo + (hi - lo) * u_lat
                table = FORMS_SLOPE_FRONT if front else FORMS_SLOPE
                form = pick_form(table, src, sc, _h(*key, "fm"))
                sc_ = _scale(key)
                h = (H_SLOPE[0] + (H_SLOPE[1] - H_SLOPE[0]) * _h(*key, "h")) * sc_ * (0.80 + 0.40 * dens) * FORM_H.get(form, 1.0)
                h = min(max(h, H_SLOPE[0]), H_SLOPE_MAX)
                w = (W_CARD[0] + (W_CARD[1] - W_CARD[0]) * _h(*key, "w")) * (0.78 + 0.26 * sc_)
                put("slope", k, sc - ch0, L, lat, _turn(key, 1.05), w, h, form, key)
            # ---- bottom: tall grass / sedge / dock in damp clustered patches
            if depth < MIN_DITCH_M or not s["seg_bottom"][k] or ub1 - ub0 < 0.05:
                continue
            for sc, key, dens, cl_lat in _clusters(
                ch0, ch1, src, "b", CL_PROB_BOTTOM * cut_mul, CL_N_BOTTOM,
                sec, seg_active, keepout=keepout, post_kd=post_kd,
                depth_fn=lambda _: ditch_scale
            ):
                u_lat = min(max(0.45 * cl_lat + 0.55 * _h(*key, "l"), 0.0), 1.0)
                lat = ub0 + (ub1 - ub0) * (0.12 + 0.76 * u_lat)
                form = pick_form(FORMS_BOTTOM, src, sc, _h(*key, "fm"))
                sc_ = _scale(key)
                h = (H_BOTTOM[0] + (H_BOTTOM[1] - H_BOTTOM[0]) * _h(*key, "h")) * (0.72 + 0.36 * dens) * (0.82 + 0.22 * sc_)
                w = W_CARD[0] + (W_CARD[1] - W_CARD[0]) * _h(*key, "w")
                put("bottom", k, sc - ch0, L, lat, _turn(key, 0.75), w, h, form, key)
        if T:
            buf.add(layer, MAT, np.asarray(V), np.asarray(UV), np.asarray(T), src="verge_flora:" + src,
                    COL=np.asarray(C))
            ntri += len(T)
    if report is not None:
        report["verge_flora"] = {"sections": len(secs), "cards": ncard, "triangles": ntri, "keepout_skipped": skipped,
                                 "forms": dict(sorted(forms.items()))}
    return ntri
