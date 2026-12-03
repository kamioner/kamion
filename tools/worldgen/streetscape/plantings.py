"""Roundabout / junction plantings the data does not describe (authored override `kind: plantings`,
Data/Regions/<id>/overrides.yaml; review r6 W-N12).

OSM has no barrier=hedge / landuse=flowerbed in tile C, so beds are traced from the GUGiK 2024 orthophoto (0.25 m)
and checked against the CC0 photo of Rondo Pamięci Bieżeństwa (20201102_152339, docs/REFERENCES.md). The override
carries plain geometry in EPSG:2180 plus what grows there; everything else is rule:

  hedges   `beds[].ring` (+ `plant`: berberis_red | privet | hornbeam | thuja, SPECIES): clipped hedge inset `rim_m`
           from the traced bed edge so a lawn rim stays. ADR 0049 addendum (the r6 masses read as solid boxes): a dark
           opaque core (hedge_<sp>, hedge_foliage set), an alpha leaf shell 5 cm outside it (hedge_shell_<sp>, open
           below 14 % of the height so the foot reads dark), one lump / crown per plant along the perimeter with thin or
           missing plants as dips, a lumpy crown, and loose-shoot alpha cards (hedge_sprig_<sp>) on the top edge, the
           upper sides and the top that break the silhouette. Textures: streetscape.hedge_textures.
  osm      barrier=hedge ways (osm_hedges): the same hedge along the line, cut at roads and opened at gates.
  islands  `islands[].at`: the hole of the road footprint (kerb-enclosed island) containing the point is filled up
           to its kerb top: `fill: paving` flush with the kerb top (sidewalk_paving), `fill: soil` 3 cm below it
           (bed_soil) with optional sparse shrubs (`shrubs`, clumps 0.8-1.4 m, 0.5-0.7 m high, never under a deck:
           piers stand there). Before, the island interior was the conformed terrain at road level and the kerb ring
           read as an empty concrete tub.
A target that no longer matches (no island hole at the point) is reported as stale, never silently dropped.
Heights / sizes WORKING_VALUE (typical Białystok roundabout planting, not measured).
"""

from __future__ import annotations

import hashlib
import math
import random

import numpy as np
import shapely
from shapely import affinity
from shapely.geometry import LineString, Point, Polygon

from terrain_mesh.chunks import CHUNK_M
from . import plots as PLT
from . import small_trees

HEDGE_H = (0.5, 0.65)       # m, clipped berberis hedge (review r7 N-4: low 0.5-0.7 m band, CC0 Bieżeństwa photo)
BAND_M = (1.1, 1.4)         # m, width of the clipped band laid along a traced bed (r7 N-4: narrow strip, not the bed)
SOIL_BELOW_KERB = 0.03      # m, bed soil level under the kerb top
SHRUB_R = (0.45, 0.9)        # m, clump radius
ISLAND_MAX_M2 = 2500.0      # roundabout centre islands are holes too


def _h(*key) -> float:
    s = hashlib.blake2b(":".join(str(k) for k in key).encode(), digest_size=8).digest()
    return int.from_bytes(s, "little") / 2.0 ** 64


def _ring_normals(R):
    """outward unit normals per vertex of a CCW ring (average of the two edge normals)"""
    d_prev = R - np.roll(R, 1, 0)
    d_next = np.roll(R, -1, 0) - R
    def nrm(d):
        n = np.column_stack([d[:, 1], -d[:, 0]])
        return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    n = nrm(d_prev) + nrm(d_next)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


def _ccw_ring(poly, step):
    poly = shapely.segmentize(poly.simplify(min(0.04, step * 0.15), preserve_topology=True), step)
    R = np.asarray(poly.exterior.coords)[:-1]
    if len(R) >= 3:
        min_d = min(0.04, step * 0.15)
        keep = [0]
        for i in range(1, len(R)):
            if np.hypot(*(R[i] - R[keep[-1]])) >= min_d:
                keep.append(i)
        if len(keep) >= 3 and np.hypot(*(R[keep[-1]] - R[keep[0]])) < min_d:
            keep.pop()
        if len(keep) >= 3:
            R = R[keep]
    a = 0.5 * np.sum(R[:, 0] * np.roll(R[:, 1], -1) - np.roll(R[:, 0], -1) * R[:, 1])
    return R if a > 0 else R[::-1]


def _fill(ring, spacing):
    from roads.meshing import _delaunay_fill
    from roads.geom import ear_clip
    res = _delaunay_fill(ring, spacing)
    if res is not None:
        return res
    return ring.copy(), np.array(ear_clip(ring))


# species presets: tex = hedge_textures species, h = clipped height range (m), plant = plant spacing along the hedge (m),
# bulge = outward lump per plant (m), dome = top relief as a share of h, gap_p = share of thin / missing plants (dips),
# sigma = plant crown width / spacing, sprig = mean spacing of loose shoots on the top edge (m), sprig_wh = shoot card
# width / height ranges (m). Typical Polish clipped hedges (WORKING_VALUE, general horticultural knowledge).
SPECIES = {
    # low roundabout berberis is clipped into a cushion (CC0 Bieżeństwa photo): barrel sides, wide rounded shoulder
    # ADR 0060 (review r7 N-4, "red sofa"): the r7 cushion (barrel sides, 0.4 m shoulder, 0.08 m lump per plant) read
    # as a couch of sausages. The photo shows a low band clipped to a straight, slightly battered side and a flat top
    # with a small rounded arris; shoots grow out lighter (copper) above the cut. Lumps 0.015 m, dome 0.05.
    # agy-berberis-p1-s25: break the flat extruded-wall silhouette (CRITIC.md P1): rounded shrub cross-section,
    # distinct per-plant clumps and dips/gaps, per-segment height wave, dense interior crown fill (activates
    # _crown + top_sprigs), larger multi-angle shoot cards, and vertex AO (dark foot -> lit shoot tips via World PlotKit).
    "berberis_red": dict(tex="berberis", h=HEDGE_H, plant=(0.60, 0.90), bulge=0.085, dome=0.28, gap_p=0.16, sigma=0.44,
                         sprig=0.18, sprig_wh=((0.24, 0.42), (0.18, 0.34)), prof="bushy_hedge", band=BAND_M,
                         local_top=True, fill=(0.90, 0.30), top_sprigs=0.70, side_share=0.45,
                         side_tilt=(0.45, 1.15), edge_tilt=(0.10, 0.65), segment_wave=0.13,
                         core_inset=0.085, core_drop=0.08, arc_uv=True, fit_core=True, crown_sprigs=0.55),
    "privet": dict(tex="privet", h=(1.2, 1.7), plant=(0.45, 0.65), bulge=0.08, dome=0.12, gap_p=0.10, sigma=0.36,
                   sprig=0.30, sprig_wh=((0.14, 0.24), (0.10, 0.18))),
    "hornbeam": dict(tex="hornbeam", h=(1.4, 2.0), plant=(0.5, 0.7), bulge=0.08, dome=0.10, gap_p=0.09, sigma=0.38,
                     sprig=0.34, sprig_wh=((0.16, 0.28), (0.12, 0.22))),
    "thuja": dict(tex="thuja", h=(1.6, 2.2), plant=(0.6, 0.8), bulge=0.10, dome=0.24, gap_p=0.09, sigma=0.27,
                  sprig=0.40, sprig_wh=((0.12, 0.2), (0.12, 0.2))),
    # ADR 0186: unclipped roadside thicket (dogwood / ninebark / willow scrub grown into one mass, CC0 photo P11-063
    # Mickiewicza / Kuronia): no missing plants (a closed wall, nothing shows through), bushes 1.1-1.7 m apart as
    # 0.4 m lumps of the side, a rounded shoulder and a crown that rises and falls by ~ +-0.4 m, long loose shoots.
    # Hornbeam leaf textures (the largest broadleaf of the hedge set). Height from the bed (`height_m`), else 2.2-3.0 m.
    # WORKING_VALUE (read off the photo, not surveyed).
    # r2 (first render: read as a clipped hedge with a 0.6 m leaf pattern and a dark skirting): leaf tile x 3 (sprays
    # of leaves, no pattern at 60 m), shell down to 4 % of the height, crown relief +-0.5 m, shoots 0.5-1.1 m.
    # r4 (review B-r3 P1-1 / P1-2): denser ring & interior fill + local_top + flatter dome (0.24) remove the sharp
    # triangular "tent" peaks between perimeter and interior vertices; smaller, steeper side sprigs remove horizontal
    # shadow shelves on High while keeping the lower 2 m closed.
    "thicket": dict(tex="hornbeam", h=(2.2, 3.0), plant=(1.3, 1.9), bulge=0.28, dome=0.24, gap_p=0.0, sigma=0.45,
                    sprig=0.70, sprig_wh=((0.42, 0.75), (0.38, 0.68)), prof="thicket", tile_scale=3.0, foot=0.04,
                    ring_step=0.45, fill=(1.2, 0.75), top_sprigs=0.40, side_tilt=(0.35, 0.80), side_share=0.18,
                    local_top=True),
}
# cross-sections (inset m, height share, bulge share), foot first
PROFILES = {
    # ADR 0186: a grown bush mass - belly at 0.3-0.5 h, shoulder rounded over the upper 0.9 m of the plan
    "thicket": [(0.0, -0.05, 0.3), (-0.10, 0.28, 0.9), (-0.04, 0.52, 1.0), (0.16, 0.74, 0.9), (0.45, 0.89, 0.6),
                (0.90, 1.0, 0.3)],
    "box": [(-0.04, -0.03, 0.2), (0.0, 0.45, 0.8), (0.05, 0.86, 1.0), (0.14, 0.97, 0.7), (0.24, 1.0, 0.4)],
    "cushion": [(-0.03, -0.03, 0.2), (-0.04, 0.32, 0.8), (0.0, 0.62, 1.0), (0.09, 0.84, 0.9), (0.22, 0.95, 0.6),
                (0.40, 1.0, 0.3)],
    # clipped low band (ADR 0060): straight side with ~6 deg batter, 0.08-0.12 m rounded arris, flat top
    "clipped": [(-0.02, -0.03, 0.3), (0.0, 0.30, 0.6), (0.03, 0.62, 0.8), (0.07, 0.82, 0.8), (0.14, 0.94, 0.6),
                (0.24, 1.0, 0.4)],
    # bushy rounded shrub-band profile (agy-berberis-p1-s25): wider mid-belly, rounded shoulder, non-pinching crown
    "bushy_hedge": [(0.01, -0.03, 0.25), (-0.05, 0.30, 0.75), (-0.02, 0.62, 1.0), (0.08, 0.86, 0.85),
                    (0.18, 1.0, 0.45)],
}
SHELL_D = 0.05              # m, alpha leaf shell outside the opaque core
SHELL_FOOT = 0.14           # share of h below which the shell is open: dark stems / core at the base


def species(name):
    return SPECIES.get(name or "berberis_red", SPECIES["berberis_red"])


def hedge_mats(sp):
    t = species(sp)["tex"]
    return f"hedge_{t}", f"hedge_shell_{t}", f"hedge_sprig_{t}"


def _plants(per, P, key, S):
    """per-vertex outward bulge (m) and top relief (share of h) from individual clipped plants along the perimeter"""
    s, i = 0.0, 0
    pos, amp, top = [], [], []
    while s < P - 0.2:
        sp = S["plant"][0] + _h(key, "ps", i) * (S["plant"][1] - S["plant"][0])
        pos.append(s)
        gap = _h(key, "gap", i) < S["gap_p"]
        amp.append(-1.2 if gap else 0.35 + 0.65 * _h(key, "pa", i))
        top.append(-1.6 if gap else 0.55 + 0.45 * _h(key, "pt", i))
        s += sp
        i += 1
    pos, amp, top = np.array(pos), np.array(amp), np.array(top)
    ds = np.abs(per[:, None] - pos[None, :])
    ds = np.minimum(ds, P - ds)
    sig = S["sigma"] * (P / max(len(pos), 1))
    w = np.exp(-0.5 * (ds / sig) ** 2)
    return (w * amp).sum(1) * S["bulge"], (w * top).sum(1)


def _sprig_cards(buf, mat, B, N, z, key, S, src, tilt=(0.15, 0.7), share=1.0):
    """loose shoots: double-sided alpha cards rooted inside the shell, leaning outward (N), random yaw"""
    V, UV, T = [], [], []
    for j in range(len(B)):
        if _h(key, "su", j) > share:
            continue
        w = S["sprig_wh"][0][0] + _h(key, "sw", j) * (S["sprig_wh"][0][1] - S["sprig_wh"][0][0])
        hh = S["sprig_wh"][1][0] + _h(key, "sh", j) * (S["sprig_wh"][1][1] - S["sprig_wh"][1][0])
        th = tilt[0] + _h(key, "st", j) * (tilt[1] - tilt[0])
        n = np.array([N[j][0], N[j][1], 0.0])
        n /= max(np.linalg.norm(n), 1e-9)
        up = np.array([0.0, 0.0, 1.0]) * math.cos(th) + n * math.sin(th)
        t = np.array([-n[1], n[0], 0.0])
        yaw = (_h(key, "sy", j) - 0.5) * 1.6
        a = t * math.cos(yaw) + n * math.sin(yaw)
        a[2] = 0.0
        a /= max(np.linalg.norm(a), 1e-9)
        base = np.array([B[j][0], B[j][1], z[j]]) - up * 0.22 * hh
        q = [base - a * w / 2, base + a * w / 2, base + a * w / 2 + up * hh, base - a * w / 2 + up * hh]
        cell = int(_h(key, "sc", j) * 4) % 4
        u0, v0 = (cell % 2) * 0.5, 0.5 - (cell // 2) * 0.5      # UV v up (image row 0 = top cells)
        flip = _h(key, "sf", j) < 0.5
        us = [u0 + 0.5, u0] if flip else [u0, u0 + 0.5]
        k = len(V)
        V += q
        UV += [(us[0], v0), (us[1], v0), (us[1], v0 + 0.5), (us[0], v0 + 0.5)]
        T += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
    if T:
        buf.add("furniture", mat, np.array(V), np.array(UV), np.array(T), src=src)
    return len(T)


def _crown(P, ph, lam):
    """2-D lumpy relief (-1..1) of the clipped top (plant crowns ~lam apart)"""
    x, y = P[:, 0], P[:, 1]
    r = 0.0
    for k, (ax, ay) in enumerate(((1.0, 0.3), (-0.4, 1.0), (0.7, -0.8))):
        r = r + np.sin((ax * x + ay * y) * 6.283 / (lam * (0.9 + 0.15 * k)) + ph[k])
    return r / 3.0


def _local_top_height(points, boundary, heights):
    """Continuous clipped-plant height, shared by the core and the leaf shell.

    Inverse-distance weights retain local dips and approach the authored edge
    heights without the medial-axis jumps of a nearest-edge lookup. No geometry
    is added; this only replaces the old global median on existing top vertices.
    """
    d2 = ((points[:, None, :] - boundary[None, :, :]) ** 2).sum(-1)
    weights = 1.0 / np.maximum(d2, .01 ** 2)
    return (weights @ heights) / weights.sum(1)


def hedge_mass(buf, poly, zground, key, h=None, src="", plant="berberis_red", stats=None):
    """Clipped hedge over plan polygon `poly` (local metres) standing on zground (review r6 W-N12, ADR 0049 addendum):
    an opaque dark core (interior shade, stems visible at the foot), an alpha leaf shell SHELL_D outside it (silhouette
    and surface broken into leaves, open below SHELL_FOOT so the base reads dark), per-plant lumps and dips along the
    perimeter (thin / missing plants), a lumpy crown and loose shoot cards on the top edge, sides and top."""
    from .hedge_textures import HEDGE_TILE_M
    S = species(plant)
    HEDGE_TILE_M = HEDGE_TILE_M * S.get("tile_scale", 1.0)     # ADR 0186: thicket - sprays of leaves, not a leaf pattern
    core_m, shell_m, sprig_m = hedge_mats(plant)
    h = h if h is not None else S["h"][0] + _h(key, "h") * (S["h"][1] - S["h"][0])
    if S.get("ring_step"):                 # coarse mass: drop the arc vertices of the buffered bed outline
        poly = poly.simplify(0.25)
    R = _ccw_ring(poly.buffer(0), S.get("ring_step", 0.3))
    if len(R) < 3:
        return 0
    N = _ring_normals(R)
    zg = zground(R[:, 0], R[:, 1])
    per = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(np.vstack([R, R[:1]]), axis=0).T))])[:-1]
    P = float(per[-1] + np.hypot(*(R[0] - R[-1])))
    ph = (_h(key, "p1") * 6.283, _h(key, "p2") * 6.283, _h(key, "p3") * 6.283)
    bulge, topm = _plants(per, P, key, S)
    bulge = bulge + (0.022 if S.get("segment_wave") else 0.015) * np.sin(per / 0.23 + ph[2])
    sw = S.get("segment_wave", 0.0)
    if sw:
        seg_wave = sw * (0.65 * np.sin(per * 1.15 + ph[0]) + 0.35 * np.sin(per * 2.4 + ph[1]))
        hl = np.clip(h * (1.0 + seg_wave + S["dome"] * (topm - 0.65)), 0.42 * h, 1.07 * h)
    else:
        hl = np.maximum(h * (1.0 + S["dome"] * (topm - 0.8)), 0.45 * h)      # local edge height per vertex
    inr = 2.0 * poly.area / max(poly.length, 1e-6)
    k = min(1.0, 0.8 * inr / max(d for d, _, _ in PROFILES[S.get("prof", "box")]))
    # (inset m, height share, bulge share): clipped = steep sides, rounded shoulder, flat-ish top
    prof = PROFILES[S.get("prof", "box")]
    n = len(R)
    nt = 0

    def rings(R0, hh, prof_, sel=slice(None)):
        return [(R0[sel] + N[sel] * (b * bulge[sel] - d * k)[:, None], zg[sel] + f * hh[sel]) for d, f, b in prof_]

    def strip(rg, mat, UV):
        n_ = len(rg[0][0])
        V = np.vstack([np.column_stack([Pp, z]) for Pp, z in rg])
        T = []
        for kk in range(len(rg) - 1):
            b0, b1 = kk * n_, (kk + 1) * n_
            for i in range(n_):
                i1 = (i + 1) % n_
                T += [(b0 + i, b0 + i1, b1 + i1), (b0 + i, b1 + i1, b1 + i)]
        buf.add("furniture", mat, V, UV, np.array(T), src=src)
        return len(T)

    # ADR0109: both tops follow the same full-resolution edge field. A flat
    # interior core could previously protrude through a missing-plant dip, and
    # the shell's global median made a sharp ridge next to its undulating edge.
    top_xy, top_z = rings(R, hl, prof)[-1]
    top_h = top_z - zground(top_xy[:, 0], top_xy[:, 1])
    local_top = S.get("local_top", False)  # photo-calibrated roundabout berberis only
    # core: inset and lowered below the shell, dark interior material (modulation set hedge_foliage)
    # (half the perimeter vertices: it only shows through the leaf gaps; inset keeps the chords inside)
    core_inset = S.get("core_inset", 1.3 * SHELL_D)
    core_drop = S.get("core_drop", SHELL_D)
    cs = slice(None, None, 2) if n >= 16 else slice(None)
    # Clamp core height against adjacent stations so halved core chords never poke above the shell at dips.
    fit_core = S.get("fit_core", False)
    hl_core = np.minimum(hl, np.minimum(np.roll(hl, 1), np.roll(hl, -1))) if fit_core else hl
    core = rings(R - N * core_inset, np.maximum(hl_core - core_drop, 0.10 * h), prof, cs)
    nc = len(core[0][0])
    nt += strip(core, core_m, np.column_stack([np.tile(per[cs], len(core)),
                                               np.concatenate([np.full(nc, f * h) for _, f, _ in prof])]))
    try:
        P2, Tt = _fill(core[-1][0], S.get("fill", (1.0, 0.6))[0])
        zt = zground(P2[:, 0], P2[:, 1])
        z2 = (zt + _local_top_height(P2, top_xy, top_h) - 0.5 * S["dome"] * h - core_drop if local_top
              else zt + h * (1.0 - 0.6 * S["dome"]) - core_drop)
        if fit_core:
            z2 = np.minimum(z2, zt + _local_top_height(P2, core[-1][0], core[-1][1] - zground(core[-1][0][:, 0], core[-1][0][:, 1])))
        z2[:nc] = core[-1][1]
        buf.add("furniture", core_m, np.column_stack([P2, z2]), P2.copy(), Tt, src=src)
        nt += len(Tt)
    except Exception:
        pass
    # shell: open foot; UV in shell tiles with a per-hedge offset / rotation (no aligned repeats between beds)
    sprof = [(0.02, S.get("foot", SHELL_FOOT), 0.6)] + prof[1:]
    shell = rings(R, hl, sprof)
    uo, vo = _h(key, "uo"), _h(key, "vo")
    if S.get("arc_uv"):
        # Arc length along the cross-section avoids texture stretching on the rounded top shoulder
        s_prof = [0.0]
        for (d0, f0, _), (d1, f1, _) in zip(sprof, sprof[1:]):
            s_prof.append(s_prof[-1] + math.hypot((d1 - d0) * k, (f1 - f0) * h))
        v_strip = np.concatenate([np.full(n, sp_ / HEDGE_TILE_M + vo) for sp_ in s_prof])
    else:
        v_strip = np.concatenate([(z - zg) / HEDGE_TILE_M + vo for _, z in shell])
    nt += strip(shell, shell_m, np.column_stack([np.tile(per / HEDGE_TILE_M + uo, len(shell)), v_strip]))
    stop = shell[-1][0]
    try:
        P2, Tt = _fill(stop, S.get("fill", (1.0, 0.6))[1])
        zt = zground(P2[:, 0], P2[:, 1])
        z2 = np.empty(len(P2))
        z2[:n] = shell[-1][1]
        if len(P2) > n:
            inner = P2[n:]
            dmin = np.sqrt(((inner[:, None, :] - stop[None, :, :]) ** 2).sum(-1).min(1))
            lam = 0.65 * (S["plant"][0] + S["plant"][1])
            top = _local_top_height(inner, top_xy, top_h) if local_top else float(np.median(hl))
            z2[n:] = (zt[n:] + top + 0.045 * np.minimum(dmin / 0.45, 1.0)
                      + 0.5 * S["dome"] * h * _crown(inner, ph, lam))
        ang = _h(key, "ua") * 6.283
        c, s_ = math.cos(ang), math.sin(ang)
        UVt = np.column_stack([c * P2[:, 0] - s_ * P2[:, 1], s_ * P2[:, 0] + c * P2[:, 1]]) / HEDGE_TILE_M
        buf.add("furniture", shell_m, np.column_stack([P2, z2]), UVt, Tt, src=src)
        nt += len(Tt)
        if len(P2) > n:            # loose shoots on the crown
            sel = np.array([j for j in range(len(P2) - n) if _h(key, "tc", j) < S.get("top_sprigs", 0.45)], int)
            if len(sel):
                a2 = np.array([_h(key, "ta", j) * 6.283 for j in sel])
                nt += _sprig_cards(buf, sprig_m, P2[n:][sel], np.column_stack([np.cos(a2), np.sin(a2)]),
                                   z2[n:][sel], (*key, "top"), S, src, tilt=(0.0, 0.40))
    except Exception:
        pass
    # loose shoots along the top edge (shoulder ring) and on the mid/upper sides: ragged silhouette
    idx, s, j = [], 0.0, 0
    while s < P:
        idx.append(int(np.searchsorted(per, s)) % n)
        s += S["sprig"] * (0.5 + _h(key, "ss", j))
        j += 1
    idx = np.array(idx, int)
    # clipped band: edge shoots lean further out (ADR 0060: upright cards read as a dark seam along the arris)
    etilt = S.get("edge_tilt", (0.5, 1.1) if S.get("prof") == "clipped" else (0.2, 0.8))
    nt += _sprig_cards(buf, sprig_m, shell[-2][0][idx], N[idx], shell[-2][1][idx], (*key, "edge"), S, src,
                       tilt=etilt)
    # clipped band: few shoots on the side (a straight cut face, r7 N-4), cushion / box: 35 %, thicket: steeper 18 %
    stilt = S.get("side_tilt", (1.0, 1.35))
    sshare = S.get("side_share", 0.12 if S.get("prof") == "clipped" else 0.35)
    nt += _sprig_cards(buf, sprig_m, shell[-3][0][idx] + N[idx] * 0.02, N[idx], shell[-3][1][idx] - 0.12 * h,
                       (*key, "side"), S, src, tilt=stilt, share=sshare)
    if S.get("crown_sprigs"):
        # Crown-crest shoot cards along the inner top ring so narrow bands always get upright leafy tufts
        a_cr = np.array([_h(key, "ca", k_) * 6.283 for k_ in range(len(idx))])
        nt += _sprig_cards(buf, sprig_m, shell[-1][0][idx], np.column_stack([np.cos(a_cr), np.sin(a_cr)]),
                           shell[-1][1][idx], (*key, "crown"), S, src, tilt=(0.0, 0.40),
                           share=S["crown_sprigs"])
    if stats is not None:
        stats["tris"] = stats.get("tris", 0) + nt
    return 1


def osm_hedges(buf, src, origin, roads_poly, zground, report):
    """OSM barrier=hedge ways -> clipped hedges, cut at the road footprint and opened at every barrier=gate /
    swing_gate / sliding_gate / lift_gate or entrance=* node within 1 m of the line (gap = `width` tag, else 1.2 m
    wicket, 4 m for a sliding or vehicle gate). Species from species / genus tags (berberis, privet, hornbeam, thuja),
    leaf_type=needleleaved -> thuja, else privet (the commonest clipped fence hedge in Polish towns). Width from
    `width`, height from `height`, else the species ranges. Tile C has none (ADR 0049); unit-tested."""
    from shapely.geometry import LineString
    rep = {"ways": 0, "m": 0.0, "gaps": 0, "hedges": 0}
    ways = [f for f in src.get("osm", {}).get("ways", []) if f["tags"].get("barrier") == "hedge"]
    if not ways:
        report["osm_hedges"] = rep
        return rep
    ox, oy = float(origin[0]), float(origin[1])
    gates = []
    for nd in src["osm"].get("nodes", []):
        t = nd["tags"]
        if t.get("barrier") in ("gate", "swing_gate", "sliding_gate", "lift_gate") or t.get("entrance"):
            x, y = nd["geometry"]["coordinates"][:2]
            veh = t.get("barrier") in ("sliding_gate", "lift_gate") or t.get("motor_vehicle") in ("yes", "private", "destination")
            wdt = _num(t.get("width")) or (4.0 if veh else 1.2)
            gates.append(Point(x - ox, y - oy).buffer(wdt / 2))
    cutter = roads_poly.buffer(0.4) if roads_poly is not None else None
    for f in ways:
        t = f["tags"]
        sp = _hedge_species(t)
        line = LineString(np.asarray(f["geometry"]["coordinates"], float)[:, :2] - [ox, oy])
        g = line.difference(cutter) if cutter is not None else line
        for gp in gates:
            if gp.centroid.distance(line) < 1.0:
                g = g.difference(gp)
                rep["gaps"] += 1
        rep["ways"] += 1
        key0 = f"osm:way/{f.get('osm_way')}:{f.get('part', 0)}"
        wdt = _num(t.get("width")) or (0.5 + 0.3 * _h(key0, "w") if sp == "berberis_red" else 0.7 + 0.4 * _h(key0, "w"))
        for pi, part in enumerate(getattr(g, "geoms", [g])):
            if part.geom_type != "LineString" or part.length < 1.0:
                continue
            # clipped square ends at gate posts / kerbs, corners softened (no rounded tongue into the opening)
            poly = part.buffer(wdt / 2, cap_style="flat").buffer(-0.12).buffer(0.12, quad_segs=2)
            rep["hedges"] += hedge_mass(buf, poly, zground, (key0, pi), h=_num(t.get("height")), src=key0, plant=sp)
            rep["m"] += part.length
    rep["m"] = round(rep["m"], 1)
    report["osm_hedges"] = rep
    return rep


def _num(v):
    try:
        return float(str(v).replace(",", ".").split()[0]) if v not in (None, "") else None
    except (ValueError, IndexError):
        return None


def _hedge_species(t):
    s = " ".join(t.get(k, "") for k in ("species", "genus", "species:pl", "taxon")).lower()
    for k, name in (("berber", "berberis_red"), ("ligustr", "privet"), ("carpin", "hornbeam"), ("grab", "hornbeam"),
                    ("thuja", "thuja"), ("żywotn", "thuja")):
        if k in s:
            return name
    return "thuja" if t.get("leaf_type") == "needleleaved" else "privet"


def band_of(poly, width, key=None, step=0.8, end_trim=0.3):
    """Clipped hedge band ~`width` m wide along an elongated bed (ADR 0060, review r7 N-4 / r8 N-22): the bed's centre
    line (mid-points of cross-sections perpendicular to its long axis, smoothed) buffered by width / 2 with rounded
    ends, kept inside the bed; the band runs the full length of the bed like the photo's strips (an inset of the bed
    shortened them into lens shapes). Beds already narrower than the band are returned as they are."""
    from shapely.geometry import LineString
    if 2.0 * poly.area / max(poly.length, 1e-6) <= width * 1.05:
        return poly
    rect = np.asarray(poly.minimum_rotated_rectangle.exterior.coords)[:4]
    e = [rect[1] - rect[0], rect[2] - rect[1]]
    ax = e[0] if np.linalg.norm(e[0]) >= np.linalg.norm(e[1]) else e[1]
    L = float(np.linalg.norm(ax))
    ax = ax / L
    nrm = np.array([-ax[1], ax[0]])
    c = np.asarray(poly.centroid.coords[0])
    pts = []
    for t in np.arange(-L / 2, L / 2 + 1e-6, step):
        q = c + ax * t
        cut = LineString([q - nrm * 50.0, q + nrm * 50.0]).intersection(poly)
        if cut.is_empty:
            continue
        seg = max(getattr(cut, "geoms", [cut]), key=lambda g: g.length)
        if seg.length < 0.3:
            continue
        pts.append(np.asarray(seg.centroid.coords[0]))
    if len(pts) < 3:
        return poly
    P = np.array(pts)
    if len(P) >= 5:                                   # 3-point smoothing, ends kept
        P[1:-1] = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4.0
    band = LineString(P).buffer(width / 2.0, quad_segs=4).intersection(poly.buffer(-end_trim))
    band = band.buffer(-0.1).buffer(0.1, quad_segs=3)
    if band.is_empty:
        return poly
    return max(getattr(band, "geoms", [band]), key=lambda q: q.area)


def _island_holes(roads_poly):
    holes = []
    for g in getattr(roads_poly, "geoms", [roads_poly]):
        for r in g.interiors:
            p = Polygon(r)
            if 2.0 < p.area < ISLAND_MAX_M2:
                holes.append(p)
    return holes


def gravel_colors(points, boundary, anchor, rim):
    """COLOR_0 for an island bed. A clean bed exports explicit zero weights."""
    colors = np.zeros((len(points), 4))
    if rim:
        distance = shapely.distance(shapely.points(points), boundary)
        falloff = np.clip(1.0 - distance / float(rim["reach_m"]), 0.0, 1.0)
        e, n = (points - anchor).T
        variation = 0.75 + 0.25 * np.sin(0.55 * e + 0.30 * n) * np.cos(0.19 * e - 0.63 * n)
        colors[:, 0] = float(rim["strength"]) * falloff * variation
    return colors


def build(buf, overrides, origin, roads_poly, road_parts, zground, deck_mask_at, report):
    from .furniture import SurfaceTop
    rep = {"hedges": 0, "hedge_m2": 0.0, "islands": [], "shrubs": 0, "stale": [], "tris": 0}
    plans = [o for o in overrides if o.get("kind") == "plantings"]
    if not plans:
        report["plantings"] = rep
        return []
    ox, oy = float(origin[0]), float(origin[1])
    holes = _island_holes(roads_poly)
    tree = shapely.STRtree(holes) if holes else None
    kerb = SurfaceTop(road_parts)
    blocked = []
    filled = set()
    for o in plans:
        for bi, bed in enumerate(o.get("beds", [])):
            poly = Polygon(np.asarray(bed["ring"], float) - [ox, oy])
            poly = shapely.make_valid(poly).buffer(-float(bed.get("rim_m", 0.6))).buffer(0.25)
            S_ = species(bed.get("plant", "berberis_red"))
            for gi, g in enumerate(getattr(poly, "geoms", [poly])):
                if g.geom_type != "Polygon" or g.area < 1.0:
                    continue
                key = (o["id"], bi, gi)
                band = bed.get("band_m")
                if band is None and S_.get("band"):
                    band = S_["band"][0] + _h(*key, "band") * (S_["band"][1] - S_["band"][0])
                if band:
                    g = band_of(g, float(band))
                    if g.geom_type != "Polygon" or g.area < 0.5:
                        continue
                rep["hedges"] += hedge_mass(buf, g, zground, key, h=bed.get("height_m"), src=f"override:{o['id']}:bed{bi}",
                                             plant=bed.get("plant", "berberis_red"), stats=rep)
                rep["hedge_m2"] += g.area
                blocked.append(g)
        for ii, isl in enumerate(o.get("islands", [])):
            q = Point(float(isl["at"][0]) - ox, float(isl["at"][1]) - oy)
            hit = [holes[k] for k in (tree.query(q, predicate="within") if tree is not None else [])]
            if not hit:
                near = sorted(((h.distance(q), h) for h in holes if h.distance(q) < 30.0), key=lambda t: t[0])[:5]
                rep["stale"].append({"id": f"{o['id']}:island{ii}", "near_holes": [
                    {"dist_m": round(d, 1), "area_m2": round(h.area, 1),
                     "centroid_epsg2180": [round(h.centroid.x + ox, 1), round(h.centroid.y + oy, 1)]} for d, h in near]})
                continue
            hole = min(hit, key=lambda p: p.area)
            hk = (round(hole.centroid.x, 1), round(hole.centroid.y, 1))
            if hk in filled:                # two points in one island: fill it once (no coplanar duplicate)
                rep["stale"].append(f"{o['id']}:island{ii}:duplicate")
                continue
            filled.add(hk)
            ring = _ccw_ring(hole, 1.0)
            # kerb top just outside the hole edge (the kerb strips of the road layer)
            Nn = _ring_normals(ring)
            zk = np.array([kerb.top(float(x), float(y)) for x, y in ring + Nn * 0.06])
            ok = np.isfinite(zk)
            if ok.sum() < 3:
                rep["stale"].append(f"{o['id']}:island{ii}:no_kerb")
                continue
            zk[~ok] = np.interp(np.flatnonzero(~ok), np.flatnonzero(ok), zk[ok])
            fill = isl.get("fill", "soil")             # paving | soil | stones (ADR 0060: river stones / gravel)
            dz = 0.0 if fill == "paving" else -SOIL_BELOW_KERB
            P2, T = _fill(ring, 1.5)
            # interior heights: inverse-distance mean of the kerb tops (islands are small and near flat)
            d2 = ((P2[:, None, :] - ring[None, :, :]) ** 2).sum(-1) + 1e-6
            w = 1.0 / d2 ** 1.5
            z = (w * zk[None, :]).sum(1) / w.sum(1)
            z[:len(ring)] = zk
            z += dz
            if fill != "paving":            # a mounded centre island: the bed follows the terrain where it is higher
                z = np.maximum(z, zground(P2[:, 0], P2[:, 1]) + 0.05)
            # ADR 0123 (D51 B7): authored mound - the bed rises behind a flat rim (kerb + barrier strip), e.g. the
            # crushed-stone embankment around the piers of Rondo Biezenstwa. `mound: {setback_m, slope, max_m}`.
            mound = isl.get("mound")
            if mound and fill != "paving":
                dk = np.sqrt(d2.min(axis=1))
                z += np.clip((dk - float(mound.get("setback_m", 1.5))) * float(mound.get("slope", 0.2)),
                             0.0, float(mound.get("max_m", 0.6)))
            # stones (ADR 0060) / gravel: light crushed-stone bed under the viaduct (ADR 0067)
            mat = {"paving": "sidewalk_paving", "stones": "bed_stones", "gravel": "island_gravel"}.get(fill, "bed_soil")
            V = np.column_stack([P2, z])
            # ADR 0144: a gravel bed always exports COLOR_0 (no attribute = white).
            # An authored rim uses the existing sediment blend, keeping the crushed stone exposed around the piers.
            colors = None
            if fill == "gravel":
                colors = gravel_colors(P2, hole.boundary, [q.x, q.y], isl.get("gravel_rim_grime"))
            buf.add("paved", mat, V, P2.copy(), T, src=f"override:{o['id']}:island{ii}",
                    COL=colors)
            # Loose beds (soil, river stones, crushed stone) are soft ground for a wheel: collision_grass (low grip, high
            # rolling resistance - same class as yard_gravel in standards.SURFACE_OF); only paved islands are hard.
            # ADR 0082: the owner drove a 40 t combination across the gravel island of Rondo Bieżeństwa with the
            # grip and rolling resistance of block paving.
            buf.add("collision", "collision_paving" if fill == "paving" else "collision_grass", V, P2.copy(), T,
                    src=f"override:{o['id']}:island{ii}")
            n_sh = 0
            if isl.get("shrubs"):
                sp = float(isl.get("shrub_spacing_m", 3.0))
                inner = hole.buffer(-1.0)
                if not inner.is_empty:
                    x0, y0, x1, y1 = inner.bounds
                    for gx in np.arange(x0, x1, sp):
                        for gy in np.arange(y0, y1, sp):
                            k = (o["id"], ii, round(gx, 1), round(gy, 1))
                            if _h(*k, "use") > float(isl.get("shrub_share", 0.45)):
                                continue
                            p = np.array([gx + (_h(*k, "x") - 0.5) * sp * 0.7, gy + (_h(*k, "y") - 0.5) * sp * 0.7])
                            r = SHRUB_R[0] + _h(*k, "r") * (SHRUB_R[1] - SHRUB_R[0])
                            if not inner.contains(Point(*p).buffer(r)) or deck_mask_at(p[0], p[1]):
                                continue
                            blob = Point(*p).buffer(r, quad_segs=4)
                            blob = affinity.scale(blob, 1.0 + 0.4 * _h(*k, "sx"), 1.0, origin=tuple(p))

                            def zbed(e, n, _z=z, _P=P2):
                                d = ((np.column_stack([e, n])[:, None, :] - _P[None, :, :]) ** 2).sum(-1)
                                return _z[np.argmin(d, axis=1)]
                            hedge_mass(buf, blob, zbed, k, h=0.35 + 0.3 * _h(*k, "hh"),
                                       src=f"override:{o['id']}:island{ii}:shrub",
                                       plant=isl["shrubs"] if isinstance(isl.get("shrubs"), str) else "berberis_red",
                                       stats=rep)
                            n_sh += 1
            rep["shrubs"] += n_sh
            rep["islands"].append({"id": f"{o['id']}:island{ii}", "fill": fill, "area_m2": round(hole.area, 1),
                                   "kerb_z": [round(float(zk.min()), 2), round(float(zk.max()), 2)], "shrubs": n_sh})
            if fill != "paving":
                blocked.append(hole)
        # ADR 0274: single low shrubs and stones at authored points (centre island of the Knyszyn roundabout: the
        # island top is part of the road layer, not a hole of the road footprint, so `islands` does not apply)
        for ci, cl in enumerate(o.get("clumps", [])):
            ok, p, r, h = _point_item(cl, ox, oy, CLUMP_R, CLUMP_H, "r_m", "height_m")
            z0 = kerb.top(float(p[0]), float(p[1])) if ok else float("nan")
            if not ok or not np.isfinite(z0):
                rep["stale"].append(f"{o['id']}:clump{ci}")
                continue
            k = (o["id"], "clump", ci)
            blob = affinity.scale(Point(*p).buffer(r, quad_segs=3), 1.0 + 0.3 * _h(*k, "sx"), 1.0, origin=tuple(p))
            blob = affinity.rotate(blob, 180.0 * _h(*k, "rot"), origin=tuple(p))
            hedge_mass(buf, blob, lambda e, n, _z=z0: np.full(len(np.atleast_1d(e)), _z), k, h=h,
                       src=f"override:{o['id']}:clump{ci}", plant=cl.get("plant", "berberis_red"), stats=rep)
            rep["clumps"] = rep.get("clumps", 0) + 1
        for si, st in enumerate(o.get("stones", [])):
            ok, p, r, h = _point_item(st, ox, oy, STONE_R, STONE_H, "r_m", "height_m")
            z0 = kerb.top(float(p[0]), float(p[1])) if ok else float("nan")
            if not ok or not np.isfinite(z0):
                rep["stale"].append(f"{o['id']}:stone{si}")
                continue
            V, T = stone_mesh(p, z0, r, h, (o["id"], "stone", si))
            buf.add("paved", "bed_stones", V, V[:, :2].copy() + V[:, 2:3] * 0.7, T, src=f"override:{o['id']}:stone{si}")
            rep["stones"] = rep.get("stones", 0) + 1
            rep["tris"] += len(T)
    rep["hedge_m2"] = round(rep["hedge_m2"], 1)
    report["plantings"] = rep
    return blocked


CLUMP_R, CLUMP_H = (0.2, 1.2), (0.2, 0.9)      # accepted radius / height of an authored shrub clump (m)
STONE_R, STONE_H = (0.15, 0.8), (0.1, 0.7)     # accepted half-length / height above ground of an authored stone (m)
STONE_SEG, STONE_ROWS = 7, 3                   # 7 x 3 quads + cap: 49 triangles a stone


def _point_item(it, ox, oy, r_lim, h_lim, rk, hk):
    """(ok, local point, radius, height) of an authored point item; ok False when a value is missing or out of range."""
    try:
        p = np.array([float(it["at"][0]) - ox, float(it["at"][1]) - oy])
        r, h = float(it[rk]), float(it[hk])
    except (KeyError, IndexError, TypeError, ValueError):
        return False, np.zeros(2), 0.0, 0.0
    ok = bool(np.isfinite(p).all()) and r_lim[0] <= r <= r_lim[1] and h_lim[0] <= h <= h_lim[1]
    return ok, p, r, h


def stone_mesh(p, z0, r, h, key):
    """A field stone half sunk in the bed: a flattened dome on an irregular oval, STONE_SEG x STONE_ROWS quads and a
    top fan (49 triangles), deterministic per key. Returns (V, T), faces outward / up."""
    rot = 6.283 * _h(*key, "rot")
    ax = (1.0, 0.62 + 0.3 * _h(*key, "ax"))
    V, T = [], []
    prof = [(1.0, -0.15), (0.97, 0.30), (0.78, 0.70), (0.42, 0.93)]          # (radius share, height share), foot first
    for j, (rs, hs) in enumerate(prof):
        for i in range(STONE_SEG):
            a = 6.283 * i / STONE_SEG
            lump = 1.0 + 0.22 * (_h(*key, "l", i, min(j, 2)) - 0.5)
            x, y = r * rs * lump * ax[0] * math.cos(a), r * rs * lump * ax[1] * math.sin(a)
            V.append((p[0] + x * math.cos(rot) - y * math.sin(rot), p[1] + x * math.sin(rot) + y * math.cos(rot),
                      z0 + h * hs * (1.0 + 0.12 * (_h(*key, "z", i, j) - 0.5))))
    top = len(V)
    V.append((p[0], p[1], z0 + h))
    for j in range(len(prof) - 1):
        for i in range(STONE_SEG):
            a, b = j * STONE_SEG + i, j * STONE_SEG + (i + 1) % STONE_SEG
            T += [(a, b, b + STONE_SEG), (a, b + STONE_SEG, a + STONE_SEG)]
    b0 = (len(prof) - 1) * STONE_SEG
    T += [(b0 + i, b0 + (i + 1) % STONE_SEG, top) for i in range(STONE_SEG)]
    return np.array(V, float), np.array(T)


# ADR 0154: additive house-front planting using the existing read-only plot kit.
def _garden_groups(buf, half):
    groups = {}
    for part in buf.parts:
        if part.layer not in (PLT.KIT_LAYER, PLT.KIT_LAYER_LOW) or part.mat != 'plot_kit':
            continue
        centers = part.V[part.T].mean(axis=1)
        cells = np.floor(np.column_stack((centers[:, 0] + half, half - centers[:, 1])) / CHUNK_M).astype(int)
        for cell in sorted(set(map(tuple, cells))):
            vertices = part.V[part.T[np.all(cells == cell, axis=1)]].reshape(-1, 3)
            key = (part.layer, *cell)
            lo, hi = (vertices.min(axis=0), vertices.max(axis=0))
            if key in groups:
                lo, hi = (np.minimum(lo, groups[key][0]), np.maximum(hi, groups[key][1]))
            groups[key] = (lo, hi)
    return groups


# ------------------------------------------------------------------------------------------------------------------
# ADR 0163: greenery of the house streets by the G7 measurements (research/g7-street-greenery/README.md, table
# "Parametry dla generatora"; # = row of that table, S / E / W = SOURCED / ESTIMATED / WORKING_VALUE there).
# Corrects ADR 0154 (crowns of the region's tree library scaled to 11-20 m read as stone pines on a bare stem and
# were not drawn on Low at all).
G7 = {
    "hedge_share": 0.40,            # 15 (E, 25-55 %): plots with a hedge >= 1.2 m along the street
    "low_share": 0.25,              # 16 (E): plots with a strip of low shrubs 0.5-1.2 m
    "thuja_of_hedges": 0.70,        # 18 (W): Thuja occidentalis 'Smaragd' / 'Brabant'; the rest broadleaf
    # 19 said 2.0-2.5 m (E, +-0.5 m). ADR 0170 (review s17 0163 P2: the wall barely cleared the fences): re-read on the
    # two photos # 19 cites - G7-P11 thujas stand ~2.3 fence heights (1.5 m picket fence) = ~3.5 m, G7-P12 clipped
    # wall 2.5 m rising to ~3.0 m at the corner (storey line of the house behind). WORKING_VALUE
    "thuja_h_m": (2.4, 3.6),
    "thuja_corner_h_m": 4.0,        # 19: taller on the corners, rounded (was 3.0 m)
    "thuja_w_m": (0.8, 1.2),        # 19
    "thuja_untrimmed_share": 0.25,  # WORKING_VALUE: R5 distinguishes rows and walls, with no pruning census
    "hedge_gap_m": (0.3, 0.6),      # 19: 0.3-1.0 m behind the fence line (skin of the hedge, not its axis)
    "broadleaf_h_m": (1.2, 1.5),    # 20 (0.8-1.5 m) cut to the part that counts as a hedge >= 1.2 m (# 15)
    "broadleaf_w_m": (0.5, 0.8),    # 20
    "low_h_m": (0.5, 1.2),          # 16
    "front_cover": 0.80,            # 21 (W): share of the front a hedge covers (the rest: gate, wicket, driveway)
    "crown_w_per_h": {"linden": (0.50, 0.60), "maple": (0.65, 0.75), "chestnut": (0.60, 0.80), "ash": (0.70, 0.80),
                      "birch": (0.40, 0.60), "fruit": (0.75, 0.90)},        # 13 (S, Ebben); fruit: W (not in G7)
    "ceiling_m": {"linden": 24.0, "maple": 22.0, "chestnut": 22.0, "ash": 25.0, "birch": 20.0, "fruit": 8.0},   # 12
    "broadleaf_mix": {"maple": 0.25, "birch": 0.20, "linden": 0.15, "ash": 0.15, "fruit": 0.20, "chestnut": 0.05},  # 11 (W)
    "conifer_share": 0.25,          # 8 (W, 15-40 %): the orthophoto detector finds 11 %, the photos show conifers in >= 9 of 12
    "conifer_mix": {"spruce": 0.65, "thuja": 0.35},     # 9 (W): spruce 50 % + other 15 %, columnar thuja 35 %
    "thuja_column_h_m": (4.0, 6.0),  # 10 (S, Ebben): columnar thuja 4-6 m high, 1-1.8 m wide
    "crown_base_per_h": 0.15,       # 7 (E): oak 3 / 18, maple 3 / 20, linden 1.3 / 7
    "crown_base_min_m": 1.3,        # 7: young trees
    "crown_base_strip_m": 1.6,      # W: a tree on open ground beside the street (no fence of its own); G7: 2.5-4 m only when pruned
}
# habit -> crown card of the plot kit atlas (plot_kit._crown_card): ovate dense / round dense / narrow open (G7 # 14)
HABIT = {"linden": "crown_ovoid", "maple": "crown_round", "chestnut": "crown_round", "ash": "crown_round", "birch": "crown_birch"}
DENSE = {"linden": 1.0, "maple": 1.0, "chestnut": 1.0, "ash": 0.55, "birch": 0.0}      # 14: dense / half-open / open
TREE_H_MIN_M = 4.0
OVATE_SHARE = 0.3                 # share of the round-habit species drawn with the ovate card (W: no two neighbours alike)
FRUIT_R_MAX_M = 2.3               # orchard trees are the small crowns (W)
CARD_STRETCH = (0.80, 1.30)       # a crown card is drawn at most this far off its painted width / height
# plant pitch of a thuja wall: High, Low. Review s17 0170 P2 (the wall was one green box with a flat top; G7-P11 is a
# row of separate columns with round tips): the wall body keeps sparse stations and every plant's tip is one card of
# the thuja sprite's top standing out of the crest (2 triangles a plant). Build 4 drew High as stations per plant (two
# shoulders + a trough per gap, 61 triangles / m): garden fronts High 12 058 -> 27 558 triangles and the stretch_04
# frame over its 2 M cap (test_world_v31 / test_hero_bridge). High now uses the Low design with denser wall stations
# (~14 triangles / m). WORKING_VALUE (G7 # 19: plants 0.8-1.2 m wide)
THUJA_PITCH_M = (1.0, 1.1)
THUJA_WALL_PITCH_M = (2.0, 3.2)   # station pitch of the wall body: High, Low (Low as before ADR 0170); High 1.5 m left stretch_04 84 tris under 2 M
THUJA_CREST_DROP_M = 0.39        # WORKING_VALUE: shallow relief above the clipped shoulder
# cross-section of a clipped thuja wall per side, foot -> shoulder: (half-thickness factor, height factor, normal out,
# normal up, occlusion); the crest (centre line, full height) closes it. Photos G7-P11 / P12: battered sides, a
# rounded top, a dark foot.
# ADR 0170: one more row at 0.21 h - walls are 2.4-3.6 m now and the 1 m twig row is still drawn about 1 : 1 on High
_THUJA_PROFILE = ((0.84, 0.00, 0.95, 0.05, 0.42), (0.95, 0.21, 0.98, 0.07, 0.62), (1.00, 0.42, 1.00, 0.10, 0.80),
                  (0.97, 0.80, 0.90, 0.35, 0.95),
                  (0.60, 0.955, 0.50, 0.80, 1.0))
# Low: one more row at 0.36 h (review s17 0170 P2: the twig row was stretched ~2.8x over a 3 m wall; now ~1.2x)
_THUJA_PROFILE_LOW = ((0.86, 0.00, 0.95, 0.05, 0.45), (0.99, 0.36, 1.00, 0.08, 0.74), (1.00, 0.70, 1.00, 0.20, 0.90),
                      (0.60, 0.955, 0.50, 0.80, 1.0))


def _fold(v, step, lo, hi, d):
    """next value of a ping-pong walk in [lo, hi]: adjacent stretches of a row mirror at the vertex, so a row that
    does not tile never shows a seam"""
    along = min(max(v + d * step, lo), hi)
    back = min(max(v - d * step, lo), hi)
    if abs(back - v) > abs(along - v) + 1e-9:
        return back, -d
    return along, d


def _thuja_corner_height(s, length, raise_ends):
    return (raise_ends[0] * max(0.0, 1.0 - s / 4.0) ** 0.7
            + raise_ends[1] * max(0.0, 1.0 - (length - s) / 4.0) ** 0.7)


def _untrimmed_thujas(kit, a, t, n, zf, length, h, key, thick, low, raise_ends):
    # R5: 0.9–1.4 m for young rows; combine separate, ground-reaching crowns with
    # deterministic differences in height, spacing and spread on both tiers.
    count = max(1, round(length / 1.15))
    pitch = length / count
    angle = math.atan2(t[1], t[0])
    for i in range(count):
        s = (i + 0.32 + 0.36 * PLT.hfloat(key, "row-s", i)) * pitch
        axis = a + t * s
        offset = 0.18 * thick * (PLT.hfloat(key, "row-n", i) - 0.5)
        p = axis + n * offset
        height = h * (0.84 + 0.24 * PLT.hfloat(key, "row-h", i))
        height = min(height + _thuja_corner_height(s, length, raise_ends), h + max(raise_ends) + 0.18)
        spread = pitch * (1.05 + 0.37 * PLT.hfloat(key, "row-width", i))
        yaw = 0.36 * (PLT.hfloat(key, "row-yaw", i) - 0.5)
        variant = "thuja_b" if PLT.hfloat(key, "row-sprite", i) < 0.5 else "thuja_a"
        ground = zf(p)
        for rot in (yaw, yaw + math.pi / 2):
            width = min(spread, 2 * min(s, length - s) / max(abs(math.cos(rot)), 1e-6),
                        (thick - 2 * abs(offset)) / max(abs(math.sin(rot)), 1e-6))
            PLT.card(kit, p, ground - 0.05, variant, width, height, angle + rot,
                     occ_mid=None if low else 0.72)


def thuja_hedge(kit, a, b, n, zf, h, key, thick=1.0, low=False, raise_ends=(0.0, 0.0), untrimmed=False):
    """Clipped thuja wall a -> b (n: unit normal towards the street), G7 # 19, photos G7-P11 / P12: the foliage row of
    the kit atlas (`thuja`, 1 m of twigs in v, drawn 1 : 1 on High), a battered side with a rounded top, stations whose
    height / thickness / axis wander, ends narrowed and capped. raise_ends: extra height (m) at a / b that fades over
    4 m - the taller, rounded corner plants. Untrimmed fronts use separate crowns. Returns the length built (m)."""
    L = float(np.hypot(*(b - a)))
    if L < 1.5:
        return 0.0
    t = (b - a) / L
    if untrimmed:
        _untrimmed_thujas(kit, a, t, n, zf, L, h, key, thick, low, raise_ends)
        return L
    prof = _THUJA_PROFILE_LOW if low else _THUJA_PROFILE
    npl = max(1, int(round(L / THUJA_PITCH_M[1 if low else 0])))              # plants
    pitch = L / npl
    nw = max(2, int(round(L / THUJA_WALL_PITCH_M[1 if low else 0])))         # stations (s, noise index, kind)

    def crest(s):
        return h + _thuja_corner_height(s, L, raise_ends) + 0.13 * math.sin(ph0 + s * 0.8) - THUJA_CREST_DROP_M

    v0, v1 = PLT.PK.row("thuja")
    dv = v1 - v0
    row_m = PLT.PK.ROW_H_M["thuja"]
    ulo, uhi = 0.02, PLT.PK.THUJA_GREEN_U - 0.03             # the live stretch of the row
    ph0, ph1 = PLT.hfloat(key, "tp0") * 6.2832, PLT.hfloat(key, "tp1") * 6.2832
    hb = h - THUJA_CREST_DROP_M                               # the body under the tip cards: its twig row is drawn ~1 : 1
    pts = [(thick / 2 * kw, hb * kh) for kw, kh, *_ in prof] + [(0.0, hb)]
    vs, vv, dd = [0.04], 0.04, 1
    for i in range(1, len(pts)):
        arc = math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1])
        vv, dd = _fold(vv, min(arc / row_m, 0.90), 0.04, 0.96, dd)
        vs.append(vv)
    mp = len(pts)                                            # vertices per side and station
    V, UV, C = [], [], []
    us = [[ulo + (uhi - ulo) * PLT.hfloat(key, "tu", sd), 1] for sd in range(2)]
    s_prev = 0.0
    for k in range(nw + 1):
        s = L * k / nw
        end = k in (0, nw)
        endf = 0.72 if end else 1.0
        offset = 0.035 * thick * (PLT.hfloat(key, "to", k) * 2 - 1)
        c = a + t * s + n * offset
        zz = zf(a + t * s) - 0.03
        # height: the wall's slow wander + the plant's own + a little per shoulder (no flat tops)
        hh = (crest(s) + 0.10 * (PLT.hfloat(key, "th", k) * 2 - 1)) * (0.96 if end else 1.0)
        w = (thick / 2 - abs(offset)) * endf
        w *= 0.94 + 0.04 * math.sin(ph1 + s * 1.1) + 0.02 * (PLT.hfloat(key, "tw", k) * 2 - 1)
        du, s_prev = (s - s_prev) / PLT.PK.KIT_M, s
        for sd, sg in enumerate((1.0, -1.0)):
            if k:
                us[sd][0], us[sd][1] = _fold(us[sd][0], du, ulo, uhi, us[sd][1])
            for i in range(mp):
                if i < len(prof):
                    kw, kh, no, nu, occ = prof[i]
                else:
                    kw, kh, no, nu, occ = 0.0, 1.0, 0.0, 1.0, 1.0
                q = c + n * (sg * w * kw)
                V.append([q[0], q[1], zz + hh * kh])
                UV.append([us[sd][0], v0 + dv * vs[i]])
                C.append(PLT._fol([n[0] * sg * no, n[1] * sg * no, nu], occ))
    m = 2 * mp
    T = []
    for k in range(nw):
        for sd in range(2):
            b0, b1 = k * m + sd * mp, (k + 1) * m + sd * mp
            for i in range(mp - 1):
                q = (b0 + i, b1 + i, b1 + i + 1, b0 + i + 1)
                T += [(q[0], q[1], q[2]), (q[0], q[2], q[3])] if sd == 0 else [(q[1], q[0], q[3]), (q[1], q[3], q[2])]
    # Each end has its own UVs: U across the actual width in metres, V up
    # the same bands as the wall. Reusing the side UVs collapsed the U span.
    for o, flip in ((0, False), (nw * m, True)):
        base = len(V)
        centre = np.asarray(V[o + mp - 1][:2])
        u_mid = 0.25 + 0.30 * PLT.hfloat(key, "end-u", flip)
        cap_v, direction = [0.04], 1
        for i in range(1, mp):
            rise = V[o + i][2] - V[o + i - 1][2]
            vv, direction = _fold(cap_v[-1], min(rise / row_m, 0.90), 0.04, 0.96, direction)
            cap_v.append(vv)
        face = t if flip else -t
        for i in range(m - 1):
            level = i % mp
            point = V[o + i]
            V.append(point)
            u = u_mid + float((np.asarray(point[:2]) - centre) @ n) / PLT.PK.KIT_M
            UV.append([u, v0 + dv * cap_v[level]])
            kh, occ = (prof[level][1], prof[level][4]) if level < len(prof) else (1.0, 1.0)
            C.append(PLT._fol([*face, 0.18 + 0.6 * kh], occ))
        for i in range(mp - 2):
            quad = (base + i, base + i + 1, base + mp + i + 1, base + mp + i)
            if flip:
                quad = quad[::-1]
            T.extend(((quad[0], quad[1], quad[2]), (quad[0], quad[2], quad[3])))
        tip = (base + mp - 2, base + mp - 1, base + m - 2)
        T.append(tip[::-1] if flip else tip)
    kit.tris(V, UV, T, C)
    # the plants' tips: the top of a thuja silhouette card per plant, standing in the wall's axis with its cut
    # lower edge inside the body - a scalloped line of round, ragged tips instead of a ruled top (2 triangles a plant)
    for i in range(npl):
        s = (i + 0.5 + 0.42 * (PLT.hfloat(key, "cs", i) - 0.5)) * pitch
        wc = min(pitch * (1.10 + 0.40 * PLT.hfloat(key, "cw", i)), 2 * min(s, L - s))
        hc_ = 0.45 + 0.23 + 0.46 * PLT.hfloat(key, "ch", i)
        c = a + t * s + n * (0.10 * thick * (PLT.hfloat(key, "cn", i) * 2 - 1))
        z0 = zf(a + t * s) - 0.03 + crest(s) - 0.45                # the cut edge: 0.45 m under the wall's crest
        u0, u1, sv0, sv1 = PLT.PK.sprite("thuja_a" if PLT.hfloat(key, "cp", i) < 0.5 else "thuja_b")
        if PLT.hfloat(key, "cf", i) < 0.5:
            u0, u1 = u1, u0
        vb = sv1 - (sv1 - sv0) * (0.36 + 0.14 * PLT.hfloat(key, "cv", i))
        A, B = c - t * (wc / 2), c + t * (wc / 2)
        kit.quad([[*A, z0], [*B, z0], [*B, z0 + hc_], [*A, z0 + hc_]], [[u0, vb], [u1, vb], [u1, sv1], [u0, sv1]],
                 [PLT._fol([-t[0] * 0.5, -t[1] * 0.5, 0.7], 0.74), PLT._fol([t[0] * 0.5, t[1] * 0.5, 0.7], 0.74),
                  PLT._fol([t[0] * 0.3, t[1] * 0.3, 0.9], 0.86), PLT._fol([-t[0] * 0.3, -t[1] * 0.3, 0.9], 0.86)])
    return L


def plan_house_greenery(rp, report=None):
    """ADR 0163: decide, before plots.build, what grows along the street front of every house plot and take the
    broadleaf garden trees over from plots.build. Shares are quotas over the plots that have a street front (G7 # 15 -
    18), not coin flips: 40 % hedge >= 1.2 m (70 % of them thuja), 25 % a strip of low shrubs, 35 % fence only.
    Low hedges / shrubs go to the see-through fences first (behind a wall nobody sees them)."""
    plots = rp.get("plots", [])
    front = [p for p in plots if any(r["front"] and np.linalg.norm(r["b"] - r["a"]) > 3.0 for r in p["lay"]["runs"])]
    order = sorted(front, key=lambda p: (PLT.hfloat(p["key"], "g7-front"), str(p["id"])))
    n_hedge = int(round(G7["hedge_share"] * len(order)))
    n_low = int(round(G7["low_share"] * len(order)))
    kinds = {p["id"]: "none" for p in plots}
    hedge = order[:n_hedge]
    n_thuja = int(round(G7["thuja_of_hedges"] * n_hedge))
    by_fence = sorted(hedge, key=lambda p: (p["front_style"] in PLT.SEE_THROUGH, PLT.hfloat(p["key"], "g7-hedge"), str(p["id"])))
    for k, p in enumerate(by_fence):                         # opaque fences first: only a thuja shows above them
        kinds[p["id"]] = "thuja" if k < n_thuja else "broadleaf"
    rest = sorted(order[n_hedge:], key=lambda p: (p["front_style"] not in PLT.SEE_THROUGH, PLT.hfloat(p["key"], "g7-low"), str(p["id"])))
    for p in rest[:n_low]:
        kinds[p["id"]] = "low"
    rp["front_green"] = kinds
    rp["garden_trees"] = []
    if report is not None:
        cnt = {k: sum(1 for v in kinds.values() if v == k) for k in ("thuja", "broadleaf", "low", "none")}
        report["garden_plan"] = {"source": "research/g7-street-greenery/README.md (G7 # 15-18)", "plots": len(plots),
                                 "plots_with_front": len(order), **cnt,
                                 "by_plot": {str(p["id"]): kinds[p["id"]] for p in order}}
    return kinds


def _corner_ends(run, runs):
    """(at a, at b): True where another front run of the plot meets this end at an angle - a street corner"""
    out = []
    ta = (run["b"] - run["a"]) / max(np.linalg.norm(run["b"] - run["a"]), 1e-9)
    for end in (run["a"], run["b"]):
        hit = False
        for o in runs:
            if o is run:
                continue
            to = (o["b"] - o["a"]) / max(np.linalg.norm(o["b"] - o["a"]), 1e-9)
            if abs(float(ta @ to)) < 0.75 and min(np.linalg.norm(o["a"] - end), np.linalg.norm(o["b"] - end)) < 2.5:
                hit = True
        out.append(hit)
    return tuple(out)


GROUP_GROW_M = 8.0                # a plot-kit group may grow this far (E / N) past the plot geometry it already holds


def _kit_group_failure(outs, groups, half):
    for layer, o in outs:
        if o is None:
            continue
        tri = o[0][o[2]]
        centers = tri.mean(axis=1)
        tc = np.floor(np.column_stack((centers[:, 0] + half, half - centers[:, 1])) / CHUNK_M).astype(int)
        cells = set(map(tuple, tc))
        if any((layer, *cell) not in groups for cell in cells):
            return "new_renderer_group"
        for cell in cells:
            lo, hi = groups[(layer, *cell)]
            V = tri[np.all(tc == cell, axis=1)].reshape(-1, 3)
            if np.any(V[:, :2].min(axis=0) < lo[:2] - GROUP_GROW_M) or np.any(V[:, :2].max(axis=0) > hi[:2] + GROUP_GROW_M):
                return "group_bounds_growth"
    return None


def _emit(buf, kit, groups, half, src, rep, strict=True, fallback=None):
    """Add the kit's High / Low variants to the plot layers, merged into the chunk groups the plots already have.
    strict: geometry that would open a new (chunk, layer) group or grow its bounds too far is not built.
    fallback: factory for the lightweight spruce when its detailed geometry cannot fit."""
    high, low = kit.out(), kit.out(low=True)
    outs = [(PLT.KIT_LAYER, high), (PLT.KIT_LAYER_LOW, low)]
    failure = _kit_group_failure(outs, groups, half) if strict else None
    if failure:
        if fallback is not None:
            kept = _emit(buf, fallback(), groups, half, src, rep)
            if kept:
                rep["spruce_bough_fallbacks"] = rep.get("spruce_bough_fallbacks", 0) + 1
            return kept
        rep["skipped"][failure] = rep["skipped"].get(failure, 0) + 1
        return False
    for layer, o in outs:
        if o is not None:
            uv1 = kit.out_uv1(low=(layer == PLT.KIT_LAYER_LOW))
            buf.add(layer, "plot_kit", o[0], o[1], o[2], src=src, COL=o[3], **({"UV1": uv1} if uv1 is not None else {}))
            rep["tris_high" if layer == PLT.KIT_LAYER else "tris_low"] += len(o[2])
    return True


def front_gardens(buf, rp, zf, report, half=1024.0):
    """ADR 0163 (replaces the ADR 0154 fronts): the planned front greenery of the house plots (plan_house_greenery) -
    thuja walls or untrimmed rows, low broadleaf hedges, strips of low shrubs - merged into the plots'
    own chunk groups on both chunk variants (High, and Low / Medium: the mass at eye level A16 was missing).
    Gates, wickets, driveways, door zones and the house are keep-outs; nothing is built outside the plot."""
    kinds = rp.get("front_green") or {}
    groups = _garden_groups(buf, half)
    rep = {"source": "research/g7-street-greenery/README.md (G7 # 15-21); positions are rule, not survey",
           "plots": {"thuja": 0, "broadleaf": 0, "low": 0}, "segments": 0, "m": {"thuja": 0.0, "broadleaf": 0.0}, "front_m": 0.0,
           "shrubs": 0, "tris_high": 0, "tris_low": 0, "heights_m": [], "widths_m": [], "list": [], "skipped": {}}
    for plot in rp.get("plots", []):
        kind = kinds.get(plot["id"], "none")
        if kind == "none":
            continue
        key, lay = plot["key"], plot["lay"]
        runs = [x for x in lay["runs"] if x["front"] and np.linalg.norm(x["b"] - x["a"]) > 3.0]
        blocked = [plot["foot"].buffer(1.0)] + list(plot.get("door_zones") or [])
        if plot.get("hard") is not None and not plot["hard"].is_empty:
            blocked.append(plot["hard"].buffer(0.5))
        gates = ([lay["gate"]] if lay.get("gate") is not None else []) + ([lay["wicket"]] if lay.get("wicket") is not None else []) \
            + list(lay.get("wickets") or [])
        for gate in gates:
            m, n = np.asarray(gate["m"]), np.asarray(gate["n"])
            blocked.append(LineString([m - n * 5, m + n * 3]).buffer(gate["w"] / 2 + 0.65, cap_style="flat"))
        forbidden = shapely.union_all(blocked)
        inner = plot["poly"].buffer(-0.08)
        if kind == "thuja":
            h = G7["thuja_h_m"][0] + (G7["thuja_h_m"][1] - G7["thuja_h_m"][0]) * PLT.hfloat(key, "g7-th")
            thick = G7["thuja_w_m"][0] + (G7["thuja_w_m"][1] - G7["thuja_w_m"][0]) * PLT.hfloat(key, "g7-tw")
            untrimmed = PLT.hfloat(key, "g7-thuja-habit") < G7["thuja_untrimmed_share"]
        elif kind == "broadleaf":
            h = G7["broadleaf_h_m"][0] + (G7["broadleaf_h_m"][1] - G7["broadleaf_h_m"][0]) * PLT.hfloat(key, "g7-bh")
            thick = G7["broadleaf_w_m"][0] + (G7["broadleaf_w_m"][1] - G7["broadleaf_w_m"][0]) * PLT.hfloat(key, "g7-bw")
        else:
            h, thick = 0.0, 0.9
        gap = G7["hedge_gap_m"][0] + (G7["hedge_gap_m"][1] - G7["hedge_gap_m"][0]) * PLT.hfloat(key, "g7-gap")
        off = gap + thick / 2
        kit = PLT.Kit()
        built, front_m = 0.0, 0.0
        for ri, run in enumerate(runs):
            a, b = np.asarray(run["a"], float), np.asarray(run["b"], float)
            normal = np.asarray(run["n"], float)
            L = float(np.linalg.norm(b - a))
            t = (b - a) / L
            front_m += L
            corner = _corner_ends(run, runs)
            e0, e1 = a + t * 0.35 - normal * off, b - t * 0.35 - normal * off
            line = LineString([e0, e1]).difference(forbidden)
            for seg in getattr(line, "geoms", [line]):
                if seg.geom_type != "LineString" or seg.length < (3.0 if kind == "thuja" else 2.0):
                    continue                                 # a 2 m stub of a 2.3 m thuja wall is a green cube
                if not inner.covers(seg.buffer(thick / 2, cap_style="flat")):
                    rep["skipped"]["outside_plot"] = rep["skipped"].get("outside_plot", 0) + 1
                    continue
                q0, q1 = np.asarray(seg.coords[0]), np.asarray(seg.coords[-1])
                hk = (key, "g7", ri, round(float(q0[0]), 2), round(float(q0[1]), 2))
                if kind == "thuja":
                    extra = max(G7["thuja_corner_h_m"] - h, 0.0) * (0.6 + 0.4 * PLT.hfloat(key, "g7-corner"))
                    ends = (extra if corner[0] and np.linalg.norm(q0 - e0) < 0.5 else 0.0,
                            extra if corner[1] and np.linalg.norm(q1 - e1) < 0.5 else 0.0)
                    kit.tag, kit.low = "g7_thuja_hedge", False
                    length = thuja_hedge(kit, q0, q1, normal, zf, h, hk, thick=thick, raise_ends=ends, untrimmed=untrimmed)
                    kit.low = "only"
                    thuja_hedge(kit, q0, q1, normal, zf, h, hk, thick=thick, low=True, raise_ends=ends, untrimmed=untrimmed)
                    kit.low = True
                    rep["m"]["thuja"] += length
                elif kind == "broadleaf":
                    kit.tag = "g7_broadleaf_hedge"
                    length = PLT.hedge(kit, q0, q1, normal, zf, h, hk, thick=thick)
                    rep["m"]["broadleaf"] += length
                else:                                        # forsythia, berberis, spirea: single low shrubs with gaps
                    length = float(np.linalg.norm(q1 - q0))
                    tt = (q1 - q0) / length
                    s, k, n_here = 0.5 + 0.8 * PLT.hfloat(hk, "s0"), 0, 0
                    while s < length - 0.4:
                        k += 1
                        hs = G7["low_h_m"][0] + (G7["low_h_m"][1] - G7["low_h_m"][0]) * PLT.hfloat(hk, "sh", k)
                        r = 0.42 + 0.34 * PLT.hfloat(hk, "sr", k) + 0.15 * hs
                        pnt = q0 + tt * s + normal * (0.25 * (PLT.hfloat(hk, "so", k) - 0.5))
                        s += 2 * r * (0.85 + 1.5 * PLT.hfloat(hk, "sp", k) ** 2)
                        if PLT.hfloat(hk, "sg", k) < 0.12:
                            continue
                        red = PLT.hfloat(hk, "sc", k) < 0.14
                        kit.tag, kit.low = "g7_low_shrub", False
                        PLT.bush(kit, pnt, zf(pnt), r, hs, (hk, "b", k), red=red, cards=4)
                        kit.low = "only"
                        PLT.bush_lite(kit, pnt, zf(pnt), r, hs, (hk, "b", k), red=red)
                        kit.low = True
                        n_here += 1
                    rep["shrubs"] += n_here
                    length = length if n_here else 0.0
                if length:
                    built += length
                    rep["segments"] += 1
        if not built:
            continue
        if not _emit(buf, kit, groups, half, f"plot:{plot['id']}:g7-front", rep):
            continue
        rep["plots"][kind] += 1
        rep["front_m"] += front_m
        if kind != "low":
            rep["heights_m"].append(round(h, 2))
            rep["widths_m"].append(round(thick, 2))
        entry = {"plot": plot["id"], "kind": kind, "m": round(built, 1), "front_m": round(front_m, 1),
                 "h_m": round(h, 2), "w_m": round(thick, 2)}
        if kind == "thuja":
            entry["habit"] = "untrimmed" if untrimmed else "clipped"
        rep["list"].append(entry)
    rep["m"] = {k: round(v, 1) for k, v in rep["m"].items()}
    rep["front_m"] = round(rep["front_m"], 1)
    report["garden_fronts"] = rep
    return rep


def tree_dims(r, species, key, in_plot=True):
    """(H, crown base height, crown card name or None for an orchard tree) of a garden tree whose crown radius r the
    orthophoto shows. H = D / (crown width per height of the species, G7 # 13) clamped to the species ceiling (# 12);
    crown base 0.15 H but >= 1.3 m (# 7); H is nudged so the crown card is drawn within CARD_STRETCH of its habit."""
    D = 2.0 * float(r)
    lo, hi = G7["crown_w_per_h"][species]
    H = D / (lo + (hi - lo) * PLT.hfloat(key, "g7-wh"))
    top = G7["ceiling_m"][species]
    H = min(max(H, TREE_H_MIN_M if species != "fruit" else 3.5), top)
    base_min = G7["crown_base_min_m"] if in_plot else G7["crown_base_strip_m"]
    if in_plot and species in ("birch", "ash", "linden"):
        base_min = {"birch": 1.50, "ash": 1.42, "linden": 1.35}[species]
    sprite = HABIT.get(species)
    if species in ("maple", "ash", "chestnut") and PLT.hfloat(key, "g7-habit") < OVATE_SHARE:
        sprite = "crown_ovoid"                               # a younger / shaded tree: taller than wide
    cb_k = {"birch": 0.19, "ash": 0.17, "linden": 0.16, "maple": 0.15, "chestnut": 0.15}.get(species, G7["crown_base_per_h"])
    cb = max(cb_k * H, base_min)
    if sprite is not None:
        wm, hm = PLT.PK.SPRITE_M[sprite]
        for _ in range(3):
            st = D / max(H - cb, 0.5) / (wm / hm)
            if st > CARD_STRETCH[1]:
                H = min(cb + D / (CARD_STRETCH[1] * wm / hm), top)
            elif st < CARD_STRETCH[0]:
                H = max(cb + D / (CARD_STRETCH[0] * wm / hm), TREE_H_MIN_M)
            cb = max(cb_k * H, base_min)
    return round(H, 2), round(min(cb, 0.45 * H), 2), sprite


def _crown_quad(kit, c, z0, sprite, W, H, ang, occ, flip=False, lean=(0.0, 0.0)):
    """ADR 0352: whole-crown card of the full garden tree as ONE quad (2 triangles; the ADR 0170 fan has 4): the
    occlusion is given per corner (occ = bottom-left, bottom-right, top-right, top-left), so the crown darkens softly
    towards its underside and unevenly from side to side instead of towards one vertex on the axis - that fan drew a
    dark wedge with straight edges into every crown (critic s24 wave 11 # 10 "sztywny gradient", P0 # 3). flip mirrors
    the painted crown, lean (m, xy) shifts its top: three cards of one tree no longer repeat one outline."""
    u0, u1, v0, v1 = PLT.PK.sprite(sprite)
    if flip:
        u0, u1 = u1, u0
    rr = np.array([math.cos(ang), math.sin(ang)])
    d = rr * (W / 2)
    A, B = np.asarray(c, float) - d, np.asarray(c, float) + d
    T = np.asarray(lean, float)
    P = [[*A, z0], [*B, z0], [*(B + T), z0 + H], [*(A + T), z0 + H]]
    C = [PLT._fol([-rr[0] * 0.9, -rr[1] * 0.9, 0.35], occ[0]), PLT._fol([rr[0] * 0.9, rr[1] * 0.9, 0.35], occ[1]),
         PLT._fol([rr[0] * 0.6, rr[1] * 0.6, 0.8], occ[2]), PLT._fol([-rr[0] * 0.6, -rr[1] * 0.6, 0.8], occ[3])]
    kit.quad(P, [[u0, v0], [u1, v0], [u1, v1], [u0, v1]], C)


def garden_tree(kit, p, z, r, H, cb, species, key, lite=False, cards=3, sprite=None, core=False, young=None):
    """A broadleaf garden tree in the plot kit (ADR 0163), habit by species: the stem to the crown base, crossed whole-
    crown cards (the habit's silhouette with its limbs), and - full variant of the dense habits - the crown's dark
    core and leaf sprays lying on its skin, so it is a volume from every side and from above, not a paper cross.
    lite: two stem strips + `cards` crossed cards (8-10 triangles) - Low / Medium and the trees away from the street;
    core (ADR 0170, lite trees near the street): the crown cards darken towards the axis (PLT.card occ_mid, + 2 triangles
    per card) and two shoulder sprays stand in front of them (+ 4) - 10 triangles more than the plain lite tree. No
    separate dark core: build 2 had one and it showed as a box under the cards (review s17 0170 P1)."""
    p = np.asarray(p, float)
    sprite = sprite or HABIT[species]
    if not lite and (H < small_trees.YOUNG_H_MAX_M if young is None else young):
        # ADR 0352 addendum (garden-trees-s24 / agy-garden-var-s24): full variant of a small tree is a forked stem
        # with 3D boughs and asymmetric lobes of foliage (small_trees.young_tree).
        small_trees.young_tree(kit, p, z, r, H, cb, species, sprite, key)
        return
    prev_uv1 = kit.uv1
    kit.uv1 = small_trees._tree_uv1(key)
    try:
        _garden_tree_cards(kit, p, z, r, H, cb, species, key, lite=lite, cards=cards, sprite=sprite, core=core)
    finally:
        kit.uv1 = prev_uv1


def _garden_tree_cards(kit, p, z, r, H, cb, species, key, lite=False, cards=3, sprite=None, core=False):
    hc = H - cb
    a0 = PLT.hfloat(key, "ty") * 6.2832
    lean = (np.array([PLT.hfloat(key, "tlx"), PLT.hfloat(key, "tly")]) - 0.5) * 0.06 * H
    top = p + lean * (cb / H)
    cc = p + lean * (0.5 + 0.5 * cb / H)                      # axis of the crown
    tr = (0.035 + 0.011 * H) * (0.8 if species == "birch" else 1.0)
    bark = PLT.PK.SWATCH["concrete" if species == "birch" else "trunk"]
    zt = z + cb + hc * (0.55 if species == "birch" else 0.22)
    if lite:
        for k in range(2):
            d = np.array([math.cos(a0 + k * 1.5708), math.sin(a0 + k * 1.5708)]) * tr
            kit.quad([[*(p - d), z - 0.1], [*(p + d), z - 0.1], [*(top + d), zt], [*(top - d), zt]], [bark] * 4)
    else:
        kit.box(p, np.array([math.cos(a0), math.sin(a0)]), tr, tr, z - 0.1, zt, bark, top=False, shift=top - p)
    W = 2.0 * r * 1.06
    for i in range(cards):                                   # no card repeats another: width, height and axis differ, so
        wj = 0.90 + 0.20 * PLT.hfloat(key, "cw", i)          # the crown is not a ball from any side (same in full / lite)
        hj = 0.97 + 0.10 * PLT.hfloat(key, "ch", i)
        off = (np.array([PLT.hfloat(key, "cx", i), PLT.hfloat(key, "cy", i)]) - 0.5) * 0.24 * r
        # render-artifacts-s24 (critic wave 11 P0 #3, ADR 0308 addendum): the full variant darkens its cards toward the
        # axis too (it had a 4-sided dark _core instead, seen through the card gaps as straight-edged dark rhombi)
        dense_sp = DENSE[species] > 0.0
        if not lite:
            # ADR 0352: full variant - one quad per card with uneven corner occlusion (see _crown_quad), every card of
            # the tree with its own width, height, mirror and lean; one brightness level per tree (0.86-1.0)
            lvl = 0.86 + 0.14 * PLT.hfloat(key, "tl")
            lo = (0.62 if dense_sp else 0.80) + 0.12 * PLT.hfloat(key, "co", i)
            sk = 0.10 * (PLT.hfloat(key, "cs", i) - 0.5)
            occ = [lvl * (lo + sk), lvl * (lo - sk), lvl * (0.96 + 0.04 * PLT.hfloat(key, "ct", i)), lvl * (0.90 + 0.08 * PLT.hfloat(key, "cu", i))]
            wq = 0.82 + 0.30 * PLT.hfloat(key, "cw", i)
            hq = 0.90 + 0.16 * PLT.hfloat(key, "ch", i)
            offq = (np.array([PLT.hfloat(key, "cx", i), PLT.hfloat(key, "cy", i)]) - 0.5) * 0.36 * r
            tip = (np.array([PLT.hfloat(key, "clx", i), PLT.hfloat(key, "cly", i)]) - 0.5) * 0.30 * r
            # a small tree (< 6.5 m) carries its lowest twigs below the nominal crown base: 1.0-1.3 m of bare stem, not 1.6
            skirt = (0.12 + 0.12 * PLT.hfloat(key, "ck", i)) if H < 6.5 else 0.02
            _crown_quad(kit, cc + offq, z + cb - skirt * hc, sprite, W * wq, hc * (hq + skirt - 0.02), a0 + 0.4 + (i + 0.5 * (PLT.hfloat(key, "ca", i) - 0.5)) * math.pi / cards,
                        occ, flip=PLT.hfloat(key, "cf", i) < 0.5, lean=tip)
            continue
        shade = 0.50 + 0.10 * PLT.hfloat(key, "co", i) if core and dense_sp else None
        PLT.card(kit, cc + off, z + cb - 0.02 * hc, sprite, W * wj, hc * hj, a0 + 0.4 + i * math.pi / cards, occ_mid=shade)
    dense = DENSE[species]
    occ = 0.86 + 0.14 * PLT.hfloat(key, "to")
    if lite and core and dense > 0.0:
        # review s17 0170 P1 (g7_p07_b: the 4-sided dark core of build 2 hung under the cards as a black box with a
        # straight lower edge; tried next in the offline preview, tools/worldgen/streetscape/preview_kit.py: dark leaf sprays
        # and smaller dark crown cards inside - every dark plane that crosses a lit card shows the straight line of
        # the crossing). No dark geometry in the lite crown: its shaded middle is the occlusion gradient of the crown
        # cards themselves (PLT.card occ_mid). Two lit shoulder sprays as before.
        for i in range(2):
            az = a0 + 0.8 + math.pi * i
            c = cc + np.array([math.cos(az), math.sin(az)]) * r * 0.30
            PLT._skin_card(kit, c, z + cb + hc * 0.30, az, r * 1.05, hc * 0.42, "shrub_a", 0.36 + 0.14 * PLT.hfloat(key, "ut", i), occ,
                           flip=i % 2 == 1)
    # ADR 0352: no inner sprays in a small crown (< 6.5 m): the tilted `shrub_a` cards facing away from the sun stood in
    # the crown as dark wedges with straight edges (render after r1, tykocka-dw671-out); three uneven cards carry it
    if lite or dense <= 0.0 or H < 6.5:
        return
    # the sprays sit INSIDE the habit's silhouette (the crossed cards own the outline; sprays that reached it gave the
    # crown a flat, boxy skirt): they close the gaps between the cards from oblique views and from above
    # render-artifacts-s24: no dark _core (sides=4, occ 0.26) - from the street it showed through the alpha gaps of the
    # cards as a dark rhombus with straight edges (knyszyn-w tykocka-dw671-out, critic s24 wave 11 P0 #3; offline proof
    # artifacts/render-artifacts-s24/preview/kit_full_before_core_magenta.jpg). The shaded middle is the cards' occ_mid.
    n_lo, n_hi = (4, 3) if dense >= 1.0 else (3, 2)
    for i in range(n_lo):                                    # lower tier of sprays
        az = a0 + 2 * math.pi * (i + 0.4 * (PLT.hfloat(key, "sj", i) - 0.5)) / n_lo
        c = cc + np.array([math.cos(az), math.sin(az)]) * r * (0.40 + 0.08 * PLT.hfloat(key, "sd", i))
        PLT._skin_card(kit, c, z + cb + hc * (0.13 + 0.06 * PLT.hfloat(key, "sz", i)), az, r * (0.95 + 0.25 * PLT.hfloat(key, "sw", i)),
                       hc * (0.36 + 0.08 * PLT.hfloat(key, "sh", i)), "shrub_a", 0.30 + 0.15 * PLT.hfloat(key, "st", i), occ,
                       flip=PLT.hfloat(key, "sf", i) < 0.5)
    for i in range(n_hi):                                    # upper tier: the shoulders
        az = a0 + 0.8 + 2 * math.pi * i / n_hi
        c = cc + np.array([math.cos(az), math.sin(az)]) * r * 0.24
        PLT._skin_card(kit, c, z + cb + hc * 0.48, az, r * 0.95, hc * 0.34, "shrub_a", 0.42 + 0.14 * PLT.hfloat(key, "ut", i), occ,
                       flip=i % 2 == 1)


KIT_SPECIES = set(HABIT) | {"fruit", "shrub", "berberis_red"}


def _kit_quad(kit, center_xy, z0, z1, w, a, sp, occ_lo=0.74, occ_hi=0.98, flip=False, tilt_z=0.0, vlo_frac=0.0):
    """2-triangle foliage card without a 4-triangle center fan (`occ_mid`), avoiding diagonal Mach-band 'X' seams."""
    u0, u1, v0, v1 = PLT.PK.sprite(sp)
    if flip:
        u0, u1 = u1, u0
    v_lo = v0 + (v1 - v0) * vlo_frac
    c, s = math.cos(a), math.sin(a)
    r = np.array([c, s, 0.0])
    fn = np.array([-s, c, 0.0])
    p0 = np.array([center_xy[0], center_xy[1], z0])
    p1 = np.array([center_xy[0], center_xy[1], z1]) + fn * tilt_z
    V = [p0 - r * (w * 0.5), p0 + r * (w * 0.5), p1 + r * (w * 0.5), p1 - r * (w * 0.5)]
    UV = [[u0, v_lo], [u1, v_lo], [u1, v1], [u0, v1]]
    C = [PLT._fol([-r[0] * 0.35, -r[1] * 0.35, 0.72], occ_lo),
         PLT._fol([r[0] * 0.35, r[1] * 0.35, 0.72], occ_lo),
         PLT._fol([r[0] * 0.35, r[1] * 0.35, 0.96], occ_hi),
         PLT._fol([-r[0] * 0.35, -r[1] * 0.35, 0.96], occ_hi)]
    kit.quad(V, UV, C)


def _authored_kit_plant(kit, p, z, r, H, cb, sp, key, lite=False):
    """Multi-lobed open crown / ground-reaching shrub for authored kit plants (ADR 0186 r4, review B-r3 P1-3).
    Front lobes face WNW (`a_face ~ 1.25 rad`) while side/depth cards sit behind the front plane (`-0.42 r f`) at
    +-42 deg so no edge-on card cuts through the front face in the depth buffer or creates an 'X' seam on Low."""
    p = np.asarray(p, float)
    a_face = 1.25 + 0.12 * (PLT.hfloat(key, "af") - 0.5)
    s = np.array([math.cos(a_face), math.sin(a_face)])
    f = np.array([-math.sin(a_face), math.cos(a_face)])

    if sp == "berberis_red":
        # Ground-reaching dark reddish-burgundy shrub (`shrub_b` bottom tint), no bare stem
        occ_lo, occ_hi = 0.62, 0.86
        _kit_quad(kit, p - s * (0.20 * r) + f * (0.12 * r), z - 0.08, z + H * 0.96, 1.75 * r,
                  a_face - 0.08, "shrub_b", occ_lo, occ_hi, flip=False)
        _kit_quad(kit, p + s * (0.22 * r) + f * (0.06 * r), z - 0.08, z + H * 1.02, 1.70 * r,
                  a_face + 0.10, "shrub_b", occ_lo + 0.03, occ_hi, flip=True)
        _kit_quad(kit, p - f * (0.35 * r), z - 0.06, z + H * 0.94, 1.65 * r,
                  a_face + 0.68, "shrub_b", occ_lo - 0.04, occ_hi - 0.04, flip=False)
        if not lite:
            _kit_quad(kit, p - f * (0.35 * r), z - 0.06, z + H * 0.94, 1.65 * r,
                      a_face - 0.68, "shrub_b", occ_lo - 0.04, occ_hi - 0.04, flip=True)
            for i in range(3):
                az = a_face + (i - 1) * 0.55
                off = s * ((i - 1) * 0.30 * r) + f * (0.18 * r)
                _kit_quad(kit, p + off, z - 0.04, z + H * (0.72 + 0.08 * (i % 2)), 1.25 * r,
                          az, "shrub_b", occ_lo + 0.02, occ_hi, flip=(i % 2 == 1), tilt_z=0.12 * r)
        return

    bark = PLT.PK.SWATCH["trunk"]
    if sp in ("shrub", "fruit"):
        # Low-crowned multi-stemmed green bush / small fruit tree reaching near the ground (no 'lollipop on a stick')
        cb_s = min(cb, 0.11 * H if sp == "fruit" else 0.06 * H)
        hc = H - cb_s
        tr = max(0.04, H * 0.013)
        zt = z + cb_s + hc * 0.28
        if lite:
            for k in range(2):
                d = np.array([math.cos(a_face + k * 1.5708), math.sin(a_face + k * 1.5708)]) * tr
                kit.quad([[*(p - d), z - 0.1], [*(p + d), z - 0.1], [*(p + d), zt], [*(p - d), zt]], [bark] * 4)
        else:
            kit.box(p, s, tr, tr, z - 0.1, zt, bark, top=False)
            for sgn in (-1.0, 1.0):
                b1 = p + s * (sgn * r * 0.32)
                kit.box(p, s, tr * 0.65, tr * 0.65, z + cb_s * 0.7, z + cb_s + hc * 0.34, bark, top=False, shift=b1 - p)
        occ_lo, occ_hi = 0.72, 0.96
        _kit_quad(kit, p - s * (0.22 * r) + f * (0.14 * r), z + cb_s * 0.5, z + cb_s + hc * 0.90, 1.60 * r,
                  a_face - 0.06, "shrub_a", occ_lo, occ_hi, flip=False)
        _kit_quad(kit, p + s * (0.20 * r) + f * (0.06 * r), z + cb_s * 0.7, z + cb_s + hc * 1.02, 1.55 * r,
                  a_face + 0.08, "apple_b", occ_lo + 0.02, occ_hi, flip=True, vlo_frac=0.22)
        _kit_quad(kit, p - s * (0.18 * r) - f * (0.38 * r), z + cb_s * 0.6, z + cb_s + hc * 0.94, 1.50 * r,
                  a_face + 0.70, "shrub_a", occ_lo - 0.04, occ_hi - 0.03, flip=True)
        _kit_quad(kit, p + s * (0.18 * r) - f * (0.38 * r), z + cb_s * 0.6, z + cb_s + hc * 0.94, 1.50 * r,
                  a_face - 0.70, "apple_b", occ_lo - 0.04, occ_hi - 0.03, flip=False, vlo_frac=0.22)
        if not lite:
            for i, sgn in enumerate((-0.34, 0.0, 0.34)):
                off = s * (sgn * r) + f * (0.20 * r)
                _kit_quad(kit, p + off, z + cb_s + hc * 0.08, z + cb_s + hc * (0.78 + 0.12 * (i == 1)), 1.18 * r,
                          a_face + sgn * 0.45, "shrub_a", occ_lo + 0.02, occ_hi, flip=(i % 2 == 1), tilt_z=0.10 * r)
        return

    # Mature broadleaf tree (ash / maple / linden / chestnut / birch): open, multi-lobed crown with spreading lower
    # boughs (`apple_b` cropped above its bottom fan) and irregular upper leaders (`shrub_a`) with sky bays between lobes
    cb = min(cb, 0.21 * H)
    hc = H - cb
    lean = (PLT.hfloat(key, "ln") - 0.5) * 0.14 * r
    top_xy = p + s * lean
    tr = (0.035 + 0.011 * H) * (0.8 if sp == "birch" else 1.0)
    zt = z + cb + hc * 0.18
    if lite:
        for k in range(2):
            d = np.array([math.cos(a_face + k * 1.5708), math.sin(a_face + k * 1.5708)]) * tr
            kit.quad([[*(p - d), z - 0.1], [*(p + d), z - 0.1], [*(top_xy + d), zt], [*(top_xy - d), zt]], [bark] * 4)
    else:
        kit.box(p, s, tr, tr, z - 0.1, zt, bark, top=False, shift=top_xy - p)
        for sgn, dz, reach in ((-1.0, 0.44, 0.42), (1.0, 0.48, 0.40)):
            b1 = top_xy + s * (sgn * r * reach)
            kit.box(top_xy, s, tr * 0.55, tr * 0.55, z + cb + hc * 0.12, z + cb + hc * dz, bark, top=False, shift=b1 - top_xy)

    occ_lo, occ_hi = 0.72, 0.96
    # Lower spreading boughs (wide lateral lobes, front-facing)
    _kit_quad(kit, top_xy - s * (0.28 * r) + f * (0.16 * r), z + cb - 0.03 * hc, z + cb + hc * 0.72,
              1.56 * r, a_face - 0.06, "apple_b", occ_lo, occ_hi - 0.02, flip=False, vlo_frac=0.22)
    _kit_quad(kit, top_xy + s * (0.26 * r) + f * (0.10 * r), z + cb, z + cb + hc * 0.76,
              1.52 * r, a_face + 0.08, "apple_b", occ_lo + 0.02, occ_hi, flip=True, vlo_frac=0.22)
    # Upper irregular crown lobes (`shrub_a`: 3-lobed silhouette with natural sky bays)
    _kit_quad(kit, top_xy - s * (0.22 * r) + f * (0.08 * r), z + cb + hc * 0.20, z + cb + hc * 1.00,
              1.48 * r, a_face + 0.04, "shrub_a", occ_lo + 0.04, occ_hi, flip=False)
    # Side/depth lobes placed behind the front lobes (-0.42 r f) at +-42 deg so their edges never poke through front
    _kit_quad(kit, top_xy - s * (0.24 * r) - f * (0.42 * r), z + cb + hc * 0.04, z + cb + hc * 0.92,
              1.50 * r, a_face + 0.72, "shrub_a", occ_lo - 0.04, occ_hi - 0.03, flip=True)
    _kit_quad(kit, top_xy + s * (0.24 * r) - f * (0.42 * r), z + cb + hc * 0.06, z + cb + hc * 0.94,
              1.50 * r, a_face - 0.72, "apple_b", occ_lo - 0.04, occ_hi - 0.03, flip=False, vlo_frac=0.22)
    if not lite:
        _kit_quad(kit, top_xy + s * (0.20 * r) + f * (0.04 * r), z + cb + hc * 0.16, z + cb + hc * 0.98,
                  1.42 * r, a_face - 0.05, "shrub_a", occ_lo + 0.04, occ_hi, flip=True)
        for i, (sx, fy, z_lo, z_hi, ww, sp_l) in enumerate((
            (-0.42, 0.22, 0.06, 0.64, 1.08, "shrub_a"),
            (0.40, 0.20, 0.10, 0.68, 1.06, "apple_b"),
            (-0.08, 0.18, 0.28, 0.96, 1.15, "shrub_a"),
        )):
            off = s * (sx * r) + f * (fy * r)
            _kit_quad(kit, top_xy + off, z + cb + hc * z_lo, z + cb + hc * z_hi, ww * r,
                      a_face + sx * 0.35, sp_l, occ_lo + 0.03, occ_hi, flip=(i % 2 == 1),
                      tilt_z=0.08 * r, vlo_frac=0.22 if sp_l == "apple_b" else 0.0)


def _linden_study_r3(kit, p, z, height, diameter, low):
    """Experimental 0227 study R3 layout using the existing alpha-clipped plot atlas.

    The 12 sectors, six bands, seeded candidates and six-of-eight Low selection
    match park_linden_blueprint_r3/grow_park_linden_r3. Atlas cards approximate
    the original leaf texture and are not a visual or performance acceptance.
    All dimensions are WORKING_VALUE; no GLB or reference image is loaded.
    """
    H = float(height)
    if not math.isfinite(H) or H <= 0 or not math.isfinite(diameter) or diameter <= 0:
        raise ValueError("linden_study_r3 needs positive finite height and diameter")
    rng = random.Random(227232)  # study R3 variant 2
    xy_scale = float(diameter) / (0.70 * H)
    base = np.array([p[0], p[1], z], float)

    def transform(q):
        return base + np.asarray(q, float) * np.array([xy_scale, xy_scale, 1.0])

    def tube(points, radii, sides):
        pts = [transform(v) for v in points]
        rings = []
        for i, point in enumerate(pts):
            tangent = pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]
            tangent /= np.linalg.norm(tangent)
            ref = np.array([0., 0., 1.]) if abs(tangent[2]) < .95 else np.array([1., 0., 0.])
            u = np.cross(tangent, ref); u /= np.linalg.norm(u)
            v = np.cross(tangent, u)
            rings.append([point + radii[i] * (u*math.cos(2*math.pi*k/sides) + v*math.sin(2*math.pi*k/sides))
                          for k in range(sides)])
        for a, b in zip(rings[:-1], rings[1:]):
            for k in range(sides):
                kit.quad([a[k], a[(k+1)%sides], b[(k+1)%sides], b[k]], [PLT.PK.SWATCH["trunk"]]*4)

    trunk = [np.array(q)*H for q in ((0,0,-.02),(.008,-.008,.22),(.014,.005,.55),(.008,.012,.91))]
    tube(trunk, [H*x/13.5 for x in (.27,.21,.12,.025)], 5 if low else 8)
    u0, u1, v0, v1 = PLT.PK.sprite("shrub_a")
    uv = [[u0,v0], [u1,v0], [u1,v1], [u0,v1]]
    crown = transform([0,0,H*.60])
    for sector in range(12):
        az=2*math.pi*(sector+.5)/12+rng.uniform(-.08,.08)
        out=np.array([math.cos(az),math.sin(az),0.])
        root=np.array([0.,0.,H*(.24+.22*(sector%4)/3)])
        tip=root+out*(H*rng.uniform(.26,.34))+np.array([0.,0.,H*rng.uniform(.30,.42)])
        mid=(root+tip)*.5+np.array([0.,0.,.05*H])
        tube([root,mid,tip], [H*x/13.5 for x in (.10,.06,.012)], 3 if low else 5)
        sector_az=2*math.pi*(sector+.5)/12
        for band in range(6):
            for i in range(8):
                a=2*math.pi*(sector+rng.uniform(.08,.92))/12
                f=(band+rng.uniform(.15,.85))/6
                zf=.25+.69*f
                profile=max(.35,math.sqrt(max(0.,1-((zf-.60)/.39)**2)))
                radius=H*.35*profile*rng.uniform(.25,1.)
                point=np.array([math.cos(a)*radius,math.sin(a)*radius,zf*H])
                normal=np.array([rng.uniform(-1,1),rng.uniform(-1,1),rng.uniform(-.7,1.)])
                if np.linalg.norm(normal)<.1: normal=np.array([1.,0.,.5])
                size=H*rng.uniform(.085,.125)
                point[2]+=H*(.045*math.sin(sector_az+.6)+.025*math.sin(3*sector_az+.2))
                taper=1.0-.38*max(0.,(point[2]/H-.73)/.30)
                point[:2]*=max(.60,taper)*(1.+.08*math.sin(2*sector_az+.5))
                point[2]=min(H*.99,max(H*.18,point[2]))
                if low and i in (2,6): continue
                center=transform(point)
                normal /= np.linalg.norm(normal)
                right=np.cross([0.,0.,1.],normal)
                if np.linalg.norm(right)<1e-3: right=np.array([1.,0.,0.])
                right/=np.linalg.norm(right)
                up=np.cross(normal,right); up/=np.linalg.norm(up)
                right *= size*.5*xy_scale; up *= size*.5
                verts=[center-right-up,center+right-up,center+right+up,center-right+up]
                shade=center-crown
                shade=shade/max(np.linalg.norm(shade),1e-9)+np.array([0.,0.,.35])
                kit.quad(verts, uv, [PLT._fol(shade)]*4)


CROWN_SHAPE_KIND = "tree_crown_shape"
CROWN_SHAPE_LIMITS = (1.0, 3.0)      # total tree height : crown spread; < 1 = wider than tall, > 3 = columnar


def crown_shapes(overrides, rep=None):
    """ADR 0227 D41 (c): {(tree_groups id, species): height : spread} from `kind: tree_crown_shape` entries
    (`targets: [tree_groups ids]`, `species`, `height_to_spread`). The crown shape is data of its own entry, so the
    tree groups it applies to stay as authored. A malformed entry or a target that is no kit tree group is stale
    (reported, never raises); two entries for one (group, species) - the second is stale."""
    kit_ids = {o.get("id") for o in overrides or [] if o.get("kind") == "tree_groups" and o.get("form") == "kit"}
    out, stale = {}, []
    for o in overrides or []:
        if o.get("kind") != CROWN_SHAPE_KIND:
            continue
        v, sp, tg = o.get("height_to_spread"), o.get("species"), o.get("targets")
        ok = (not isinstance(v, bool) and isinstance(v, (int, float)) and math.isfinite(float(v))
              and CROWN_SHAPE_LIMITS[0] <= float(v) <= CROWN_SHAPE_LIMITS[1] and sp in KIT_SPECIES
              and isinstance(tg, list) and tg and all(t in kit_ids for t in tg)
              and not any((t, sp) in out for t in tg))
        if not ok:
            stale.append(o.get("id", "?"))
            continue
        for t in tg:
            out[(t, sp)] = float(v)
    if rep is not None and out:                 # no key without entries: other regions' QA stays byte-identical
        rep["crown_shapes"] = {f"{t}:{sp}": v for (t, sp), v in sorted(out.items())}
    if rep is not None and stale:
        rep["crown_shapes_stale"] = stale
    return out


STAKE_RADIUS_M = 0.58


ROADSIDE_SAPLING_MODELS = {"sapling", "staked"}
GARDEN_CROWN_MODELS = ROADSIDE_SAPLING_MODELS | {"garden_trial"}


def plan_staked_trees(overrides, hard_surface, carriage, occupied, deck_at, report):
    """Keep authored saplings only where the stem and low crown have clearance."""
    plan = []
    skipped = []
    placed = 0
    for spec in overrides:
        if spec.get("kind") != "tree_groups" or spec.get("crown_model") not in ROADSIDE_SAPLING_MODELS:
            plan.append(spec)
            continue
        accepted = []
        for row in spec["points_en"]:
            e, n, _, diameter = row[:4]
            p = Point(e, n)
            if (hard_surface.distance(p) <= STAKE_RADIUS_M or occupied.distance(p) <= 0.9
                    or carriage.distance(p) <= 0.7 * diameter or deck_at(e, n)):
                skipped.append({"id": spec["id"], "e": e, "n": n})
            else:
                accepted.append(row)
        placed += len(accepted)
        plan.append({**spec, "points_en": accepted})
    report["staked_tree_plan"] = {"placed": placed, "skipped": skipped}
    return plan


def _tree_stakes(kit, p, z, zf, key):
    """Three timber stakes with transverse braces and a dark tie to the stem."""
    angle = PLT.hfloat(key, "stake_yaw") * math.tau
    axis = np.array([math.cos(angle), math.sin(angle)])
    corners = [p + 0.48 * np.array([math.cos(a), math.sin(a)])
               for a in (angle, angle + math.tau / 3, angle + 2 * math.tau / 3)]
    wood, tie = (PLT.PK.SWATCH[k] for k in ("wood_grey", "steel_black"))
    kit.low = True
    for a, b in zip(corners, corners[1:] + corners[:1]):
        kit.box(a, axis, 0.038, 0.038, zf(a) - 0.12, z + 1.65, wood)
        edge = b - a
        length = np.linalg.norm(edge)
        kit.box((a + b) / 2, edge / length, length / 2, 0.022, z + 1.48, z + 1.54, wood)
    kit.box((p + corners[0]) / 2, axis, 0.24, 0.021, z + 1.53, z + 1.56, tie)


def authored_trees(buf, overrides, zf, report, half=1024.0):
    """ADR 0186: grown broadleaf trees and corner shrubs of an authored `kind: tree_groups` with `form: kit` -
    `points_en` rows `[E, N, height m, crown diameter m[, species]]` traced from the orthophoto / a photo, meshed as
    multi-lobed plot-kit plants on every tier (not as instances of the region's tree library, whose crowns of 3-6
    leaf clumps on a bare stem read as saplings at 10 m; review s19 0179 P1, review B-r3 P1-3). Species from `q[4]`
    if given, else drawn per stem from `species` weights; crown base 0.21 H (`crown_base_m` overrides). May open a
    plot-kit group in a chunk that has none (one draw call). The B-010 `staked` model adds supports to a
    small garden crown after `plan_staked_trees` checks the sites."""
    rep = {"trees": 0, "tris_high": 0, "tris_low": 0, "skipped": {}, "list": []}
    groups = None
    shapes = crown_shapes(overrides, rep)
    for o in overrides or []:
        if o.get("kind") != "tree_groups" or o.get("form") != "kit":
            continue
        crown_model = o.get("crown_model", "kit")
        if crown_model not in GARDEN_CROWN_MODELS and crown_model not in ("kit", "linden_study_r3"):
            raise ValueError(f"tree_groups {o['id']}: unknown crown_model {crown_model!r}")
        spw = o.get("species") or {"maple": 1.0}
        if any(s not in KIT_SPECIES for s in spw):
            raise ValueError(f"tree_groups {o['id']}: form kit knows {sorted(KIT_SPECIES)}")
        for k, q in enumerate(o.get("points_en", [])):
            if len(q) < 4:
                raise ValueError(f"tree_groups {o['id']}: form kit needs [E, N, height m, crown diameter m]")
            p, H, r = np.asarray(q[:2], float), float(q[2]), float(q[3]) / 2.0
            key = ("authored-tree", o["id"], tuple(q[:2]) if crown_model in ROADSIDE_SAPLING_MODELS else k)
            sp = str(q[4]) if len(q) >= 5 and q[4] else PLT._pick_w(sorted(spw.items()), key, "sp")
            shape = shapes.get((o["id"], sp))
            if shape is not None:
                # ADR 0227 D41 (c): crown spread from the authored height : spread ratio of the species, not from the
                # per-point WORKING_VALUE diameter (GLB AABB spans, review: crowns read flat / too wide)
                r = H / shape / 2.0
            if sp not in KIT_SPECIES:
                raise ValueError(f"tree_groups {o['id']}: unknown species {sp!r}, knows {sorted(KIT_SPECIES)}")
            if crown_model in GARDEN_CROWN_MODELS and sp not in HABIT:
                raise ValueError(f"tree_groups {o['id']}: {crown_model} does not support species {sp!r}")
            if crown_model == "linden_study_r3" and sp != "linden":
                raise ValueError(f"tree_groups {o['id']}: linden_study_r3 requires linden")
            cb = float(o.get("crown_base_m", (0.0 if sp == "berberis_red" else 0.08 if sp in ("shrub", "fruit") else 0.21) * H))
            z = zf(p)
            kit = PLT.Kit()
            kit.tag = "authored_tree"
            kit.low = False
            if crown_model == "linden_study_r3":
                _linden_study_r3(kit, p, z, H, 2*r, low=False)
            elif crown_model in GARDEN_CROWN_MODELS:
                garden_tree(kit, p, z, r, H, cb, sp, key, lite=False, cards=3)
            else:
                _authored_kit_plant(kit, p, z, r, H, cb, sp, key, lite=False)
            kit.low = "only"
            if crown_model == "linden_study_r3" or crown_model in GARDEN_CROWN_MODELS:
                # The simplified crown uses the same dimensions and anchor on Low.
                garden_tree(kit, p, z, r, H, cb, sp, key, lite=True, cards=2, core=True)
            else:
                _authored_kit_plant(kit, p, z, r, H, cb, sp, key, lite=True)
            if crown_model == "staked":
                _tree_stakes(kit, p, z, zf, key)
            if groups is None:
                groups = _garden_groups(buf, half)
            _emit(buf, kit, groups, half, f"override:{o['id']}:kit", rep, strict=False)
            rep["trees"] += 1
            rep["list"].append({"id": o["id"], "e": round(float(p[0]), 2), "n": round(float(p[1]), 2), "h_m": H,
                                "crown_m": round(2 * r, 2), "crown_base_m": round(cb, 2), "species": sp,
                                **({"crown_shape_h_to_spread": shape} if shape is not None else {}),
                                **({"crown_model": crown_model} if crown_model != "kit" else {})})
    report["authored_trees"] = rep
    return rep


STRIP_REACH_M = 6.0              # a crown up to this far outside a plot belongs to a tree of that garden (plots.STREET_STRIP_M)
BEHIND_FENCE_M = 1.0             # ... whose stem stands at least this far inside the fence
MOVE_MAX_M = 7.5                 # a stem is never put further than this from the crown centre the orthophoto shows
TREE_GAP_M = 1.6                 # smallest distance between two stems
CONIFER_R_MAX_M = 3.2            # crowns wider than this stay broadleaf when conifers are topped up to the G7 share
STREET_REACH_M = 10.0            # only crowns this close to a carriageway are claimed: the strip seen from the street


def _tree_room(plot):
    """where a stem may stand in a plot: inside the fence, off the house, the driveway, the door zones and the gate"""
    room = plot["poly"].buffer(-BEHIND_FENCE_M).difference(plot["foot"].buffer(1.8))
    hard = plot.get("hard")
    if hard is not None and not hard.is_empty:
        room = room.difference(hard.buffer(0.35))
    for z in plot.get("door_zones") or []:
        room = room.difference(z.buffer(0.3))
    lay = plot["lay"]
    for g in ([lay["gate"]] if lay.get("gate") is not None else []) + ([lay["wicket"]] if lay.get("wicket") is not None else []) \
            + list(lay.get("wickets") or []):
        m, n = np.asarray(g["m"], float), np.asarray(g["n"], float)
        room = room.difference(LineString([m + n * 1.0, m - n * 8.0]).buffer(g["w"] / 2 + 0.8, cap_style="flat"))
    return room


def claim_street_crowns(rp, rep):
    """ADR 0163, G7 # 1 / # 2: the house streets have NO trees in the road strip, yet 10 crowns per 100 m of axis stand
    within 8 m of it - garden trees whose crowns hang over the fence and the footway. plots.build plants a crown that
    lies in front of a plot where the orthophoto shows its centre (on the verge: a street tree that is not there) or
    drops it (near the carriageway, conifers, small crowns). Here every crown of a tree (r >= 1.25 m) that no plot
    claimed gets its stem: behind the fence of the plot it overhangs (nearest admissible point, at most MOVE_MAX_M
    from the crown centre), or - beside a house without a generated plot - where it is, pushed clear of the roads.
    Returns the plan entries (the recorded street-strip entries of plots.build are moved behind their fence too)."""
    from shapely.ops import nearest_points
    plots = rp.get("plots", [])
    plan = rp.get("garden_trees") or []
    canopy = rp.get("canopy")
    by_id = {p["id"]: p for p in plots}
    rooms = {}
    out, stems = [], []

    def room(pid):
        if pid not in rooms:
            rooms[pid] = _tree_room(by_id[pid])
        return rooms[pid]

    def free(p):
        return all(np.hypot(*(p - q)) >= TREE_GAP_M for q in stems)

    def take(entry, p):
        stems.append(p)
        out.append(dict(entry, p=p))

    def behind_fence(pid, c):
        """the admissible point of the plot nearest to the crown centre c that keeps TREE_GAP_M to the other stems"""
        reg = room(pid) if pid in by_id else None
        if reg is None or reg.is_empty:
            return None, "no_room_behind_fence"
        q = np.asarray(nearest_points(reg, Point(*c))[0].coords[0])
        if np.hypot(*(q - c)) > MOVE_MAX_M:
            return None, "no_room_behind_fence"
        if free(q):
            return q, None
        ring = reg.boundary.intersection(Point(*c).buffer(MOVE_MAX_M))
        cands = []
        for ln in getattr(ring, "geoms", [ring]):
            if ln.geom_type != "LineString":
                continue
            cands += [np.asarray(ln.interpolate(d).coords[0]) for d in np.arange(0.0, ln.length, 0.8)]
        for q in sorted(cands, key=lambda v: float(np.hypot(*(v - c)))):
            if free(q):
                return q, None
        return None, "stem_too_close"
    for t in plan:                                           # stems plots.build placed: in the plot as they are
        if t["in_plot"]:
            stems.append(np.asarray(t["p"], float))
            if not t.get("meshed"):
                out.append(t)
    for t in plan:                                           # its street-strip trees: behind the fence
        if t["in_plot"] or t.get("meshed"):
            continue
        q, why = behind_fence(t["plot"], np.asarray(t["p"], float))
        if q is None:
            rep["skipped"][why] = rep["skipped"].get(why, 0) + 1
            continue
        take(dict(t, in_plot=True, near=True, moved=True), q)
    if canopy is None or not len(canopy) or not plots:
        return out
    seen = {(k["key"][2], k["key"][3]) for k in plan if len(k.get("key", ())) >= 4}
    polys = [p["poly"] for p in plots]
    tree = shapely.STRtree(polys)
    all_plots = shapely.unary_union(polys)
    shapely.prepare(all_plots)
    roads, carriage, bpoly = rp.get("roads_poly"), rp.get("carriage"), rp.get("bpoly")
    for ci in np.argsort(-canopy[:, 2], kind="stable"):
        cx, cy, r, con = float(canopy[ci, 0]), float(canopy[ci, 1]), float(canopy[ci, 2]), canopy[ci, 3] > 0.5
        if r < PLT.PC_R_TREE or (round(cx, 1), round(cy, 1)) in seen:
            continue
        c = np.array([cx, cy])
        pt = Point(cx, cy)
        if all_plots.contains(pt):
            continue                                         # the plot had its say (cap per plot, no free spot)
        if carriage is None or carriage.is_empty or carriage.distance(pt) > STREET_REACH_M:
            continue                                         # not a crown of the street strip (G7 # 2: <= 8-12 m of the axis)
        entry = {"key": ("g7c", round(cx, 1), round(cy, 1)), "r": r, "near": True, "kind": "conifer" if con else "broadleaf",
                 "claimed": True, "luma": float(canopy[ci, 4]) if canopy.shape[1] > 4 else 255.0}
        j = int(tree.nearest(pt))
        if polys[j].distance(pt) <= STRIP_REACH_M:
            pid = plots[j]["id"]
            q, why = behind_fence(pid, c)
            if q is None:
                rep["skipped"][why] = rep["skipped"].get(why, 0) + 1
                continue
            take(dict(entry, plot=pid, in_plot=True, moved=True), q)
            continue
        # a garden without a generated plot: the stem where the crown is, pushed away from the carriageway / footway
        q = c
        if carriage is not None and not carriage.is_empty and carriage.distance(pt) < PLT.STREET_TREE_CW_M + 0.2:
            n0 = np.asarray(nearest_points(carriage, pt)[0].coords[0])
            d = c - n0
            if np.hypot(*d) < 1e-6:
                rep["skipped"]["crown_over_carriageway"] = rep["skipped"].get("crown_over_carriageway", 0) + 1
                continue
            q = n0 + d / np.hypot(*d) * (PLT.STREET_TREE_CW_M + 0.3)
        qp = Point(*q)
        if not free(q):
            rep["skipped"]["stem_too_close"] = rep["skipped"].get("stem_too_close", 0) + 1
            continue
        if (roads is not None and roads.distance(qp) < 0.8) or (bpoly is not None and bpoly.distance(qp) < 1.8) \
                or all_plots.distance(qp) < 0.6 or np.hypot(*(q - c)) > MOVE_MAX_M \
                or (carriage is not None and not carriage.is_empty and carriage.distance(qp) < PLT.STREET_TREE_CW_M):
            rep["skipped"]["no_free_ground"] = rep["skipped"].get("no_free_ground", 0) + 1
            continue
        take(dict(entry, plot=None, in_plot=False, moved=bool(np.hypot(*(q - c)) > 0.05)), q)
    return out


# ADR 0308 (Windows primary, D73): on the High tier a broadleaf garden tree is an instance of the region's tree library
# (closed lobed crown, LOD1, impostor) instead of the crossed crown cards, which read as dark-cored balls from the
# street ("broccoli", owner s24); the Low tier keeps the lite kit tree (A16 budgets, ADR 0163). Kit species -> library
# species; ash / chestnut have no model of their own (WORKING_VALUE stand-ins of the same habit class).
LIB_SPECIES = {"linden": "linden", "maple": "maple", "birch": "birch", "ash": "linden", "chestnut": "maple"}
LIB_CROWN_R_PER_H = {"linden": 0.33, "maple": 0.375, "birch": 0.235}       # make_trees.CROWN rmax
LIB_H_M = {"linden": (6.0, 24.0), "maple": (6.0, 22.0), "birch": (6.0, 20.0)}    # ceilings: G7 # 12
LIB_MIN_R_M = 1.6            # smaller crowns stay kit trees (a 5 m sapling of a 13 m model is a toy)


def library_instance(t, sp, H, z, key):
    """Tree-library record for garden tree t (kit species sp, kit height H), or None when it stays a kit tree.
    The height is the one whose library crown has the orthophoto crown radius, within 0.8-1.3 of the kit height."""
    lib = LIB_SPECIES.get(sp)
    r = float(t["r"])
    if lib is None or r < LIB_MIN_R_M:
        return None
    lo, hi = LIB_H_M[lib]
    h = min(max(r / LIB_CROWN_R_PER_H[lib], 0.8 * H, lo), 1.3 * H, hi)
    p = t["p"]
    return {"p": f"tree_{lib}", "v": int(PLT.hfloat(key, "lib-v") * 3) % 3, "e": round(float(p[0]), 2),
            "n": round(float(p[1]), 2), "z": round(float(z), 2), "h": round(float(h), 1),
            "yaw": round(PLT.hfloat(key, "lib-yaw") * 6.2832, 3), "lean": round(PLT.hfloat(key, "lib-lean") * 0.04, 3),
            "src": f"plot:{t['plot']}:g7-lib", "tier": "high"}


def garden_trees(buf, rp, zf, report, half=1024.0, region_trees=None):
    """ADR 0163: mesh the broadleaf garden trees plots.build recorded from the orthophoto crowns (rp["garden_trees"])
    into the plot kit - on every tier (ADR 0132 r4b drew them as instances of the region's tree library, High / Medium
    only: A16 saw none). Species by the G7 mix (# 11; orchard trees among the small crowns only), size and habit by
    tree_dims. No tree closer than 2.5 m to a tree the region already placed. The kit trees join the plots' existing
    chunk groups: no new draw call."""
    plan = rp.get("garden_trees") or []
    groups = _garden_groups(buf, half)
    rep = {"source": "crowns: GUGiK orthophoto 2024 (plot_canopy.json); habit / height: G7 # 6-7, 11-14",
           "trees": 0, "street_strip": 0, "species": {}, "tris_high": 0, "tris_low": 0, "skipped": {}, "list": [],
           "library_instances": [],
           # garden-trees-s24: full (High) variants of the small trees - count and triangles (budget: 14 / 46 before)
           "small_full": {"young": [0, 0], "orchard": [0, 0]}}
    claimed = claim_street_crowns(rp, rep)
    todo = [t for t in claimed if t.get("kind") == "broadleaf"]
    extra_conifers = [t for t in claimed if t.get("kind") == "conifer"]
    # G7 # 8: a quarter of the garden trees are conifers, but the orthophoto detector tells only the darkest ones
    # (11 %). The darkest of the remaining small / medium crowns become spruces and columnar thujas up to that share.
    n_con = sum(1 for t in plan if t.get("kind") == "conifer") + len(extra_conifers)
    need = int(round(G7["conifer_share"] * (len(todo) + n_con))) - n_con
    if need > 0:
        cand = sorted((t for t in todo if t["r"] <= CONIFER_R_MAX_M), key=lambda t: (t.get("luma", 255.0), str(t["key"])))[:need]
        ids = {id(t) for t in cand}
        todo = [t for t in todo if id(t) not in ids]
        n_col = int(round(G7["conifer_mix"]["thuja"] * len(cand)))          # the narrowest crowns are the columns
        narrow = {id(t) for t in sorted(cand, key=lambda t: (t["r"], str(t["key"])))[:n_col]}
        extra_conifers += [dict(t, kind="conifer", converted=True, columnar=id(t) in narrow) for t in cand]
    rep["conifers_converted"] = max(need, 0) and sum(1 for t in extra_conifers if t.get("converted"))
    kd = None
    if region_trees:
        from scipy.spatial import cKDTree
        kd = cKDTree(np.array([[t_["e"], t_["n"]] for t_ in region_trees]))
    small = sum(1 for t in todo if t["r"] < FRUIT_R_MAX_M) / max(len(todo), 1)
    mix = G7["broadleaf_mix"]
    for t in todo:
        p = np.asarray(t["p"], float)
        if kd is not None and kd.query(p)[0] < 2.5:
            rep["skipped"]["region_tree_within_2.5m"] = rep["skipped"].get("region_tree_within_2.5m", 0) + 1
            continue
        r, key = float(t["r"]), t["key"]
        w = dict(mix)
        if r < FRUIT_R_MAX_M and small > 0:                  # orchard trees: all of their share among the small crowns;
            w["fruit"] = min(mix["fruit"] / small, 0.9)      # the other species keep their mix among themselves
            k = (1.0 - w["fruit"]) / (1.0 - mix["fruit"])
            w = {s: (v * k if s != "fruit" else v) for s, v in w.items()}
        else:
            w["fruit"] = 0.0
        sp = PLT._pick_w(sorted(w.items()), key, "g7-sp")
        H, cb, sprite = tree_dims(r, sp, key, in_plot=t["in_plot"])
        z = zf(p)
        kit = PLT.Kit()                                      # one part per tree: a tree that would open a new chunk
        kit.tag = "g7_garden_tree"                           # group is left out alone, not with its whole plot
        inst = None
        if sp == "fruit":
            sc = 0.70 + 0.60 * PLT.hfloat(key, "g7-sc")
            sr = sc * (0.88 + 0.24 * PLT.hfloat(key, "g7-sr"))
            H = round(min(max(H * sc, 2.7), 6.2), 2)
            r = round(min(max(r * sr, 0.95), 2.3), 2)
            if t["near"]:
                kit.low = False
                PLT.fruit_tree(kit, p, z, H, key, r=r)
                kit.low = "only"
            PLT.fruit_tree_lite(kit, p, z, H, key, r=r)
        else:
            inst = library_instance(t, sp, H, z, key)
            if inst is not None:
                kit.low = "only"                             # High: the library instance below
            else:
                sc = 0.70 + 0.60 * PLT.hfloat(key, "g7-sc")
                sr = sc * (0.88 + 0.24 * PLT.hfloat(key, "g7-sr"))
                H = round(min(max(H * sc, 3.2), 6.4), 2)
                r = round(min(max(r * sr, 0.95), 2.1), 2)
                cb = round(min(cb * sc, 0.32 * H), 2)
                if t["near"]:
                    kit.low = False
                    garden_tree(kit, p, z, r, H, cb, sp, key, sprite=sprite, young=True)
                    kit.low = "only"
            garden_tree(kit, p, z, r, H, cb, sp, key, lite=True, cards=3 if t["near"] else 2, sprite=sprite, core=bool(t["near"]))
        if not _emit(buf, kit, groups, half, f"plot:{t['plot']}:g7-trees", rep):
            continue
        full_tris = sum(len(T_) for T_, L_ in zip(kit.T, kit.L) if L_ is False)
        if full_tris:
            sf = rep["small_full"]["orchard" if sp == "fruit" else "young"]
            sf[0] += 1
            sf[1] += full_tris
        if inst is not None:
            rep["library_instances"].append(inst)
        rep["trees"] += 1
        rep["street_strip"] += int(not t["in_plot"])
        rep["species"][sp] = rep["species"].get(sp, 0) + 1
        rep["list"].append({"plot": t["plot"], "e": round(float(p[0]), 2), "n": round(float(p[1]), 2), "r_m": round(r, 2),
                            "species": sp, "h_m": H, "crown_base_m": cb if sp != "fruit" else None,
                            "street_strip": not t["in_plot"], "near": bool(t["near"]), "moved": bool(t.get("moved")),
                            "claimed": bool(t.get("claimed"))})
    rep["conifers"] = [{"e": round(float(t["p"][0]), 2), "n": round(float(t["p"][1]), 2), "r_m": round(float(t["r"]), 2)}
                       for t in plan if t.get("kind") == "conifer"]
    for t in extra_conifers:                                 # spruces whose crowns hang over the fence (G7 # 8-10)
        p, r, key = np.asarray(t["p"], float), float(t["r"]), t["key"]
        if kd is not None and not t.get("authored") and kd.query(p)[0] < 2.5:
            rep["skipped"]["region_tree_within_2.5m"] = rep["skipped"].get("region_tree_within_2.5m", 0) + 1
            continue
        kit = PLT.Kit()
        fallback = None
        z = zf(p)
        columnar = bool(t.get("columnar"))
        if columnar:                                         # Thuja occidentalis 'Smaragd' left to grow: a dark column
            kit.tag = "g7_thuja_column"
            lo, hi = G7["thuja_column_h_m"]
            h = float(t["h_m"]) if "h_m" in t else (lo + (hi - lo) * PLT.hfloat(key, "h"))
            rr = (0.26 + 0.07 * h) * (0.9 + 0.3 * PLT.hfloat(key, "w"))
            kit.low = False
            PLT.thuja(kit, p, z, h, rr, key)
            kit.low = "only"
            PLT.thuja_lite(kit, p, z, h, rr, key, core=False)
            kit.low = True
        else:
            kit.tag = "g7_spruce"
            h = min(3.2 + 3.4 * r, 14.0) * (0.9 + 0.2 * PLT.hfloat(key, "h"))
            close = PLT.spruce_near_road(p, h, rp.get("carriage"))
            PLT.spruce(kit, p, z, h, key, close=close)
            if close:
                def fallback():
                    lite = PLT.Kit()
                    PLT.spruce(lite, p, z, h, key, close=False)
                    return lite
        if _emit(buf, kit, groups, half, f"plot:{t['plot']}:g7-trees", rep, strict=not t.get("authored"), fallback=fallback):
            rep["conifers"].append({"e": round(float(p[0]), 2), "n": round(float(p[1]), 2), "r_m": round(r, 2), "h_m": round(h, 1),
                                    "kind": "thuja" if columnar else "spruce", "claimed": bool(t.get("claimed")),
                                    "converted": bool(t.get("converted"))})
    rep["claimed_crowns"] = sum(1 for t in rep["list"] if t.get("claimed")) + sum(1 for t in rep["conifers"] if t.get("claimed"))
    rep["moved_behind_fence"] = sum(1 for t in rep["list"] if t.get("moved"))
    report["garden_trees"] = rep
    return rep
