"""Stone sett sets of authored town squares (ADR 0325): Plac Czarnieckiego in Tykocin.

Reference only (no pixel of a photo is used): Commons "Mglisty poranek na placu Czarnieckiego w Tykocinie z pomnikiem"
(K. Poplawski, CC BY 4.0) for the look - light grey granite setts laid in segmental arcs inside the fields, bands of
small red setts in straight rows - and the GUGiK orthophoto 2024 for the layout: a square lattice at 45 degrees to the
tile, period LATTICE_M (2.255 m measured, residuals < 0.10 m). Band width, sett sizes and colours are WORKING_VALUE.

  sett_lattice_tykocin   tile = LATTICE_M * sqrt(2): bands on both diagonals of the tile (two fields per tile), sampled
                         through mesh UV0 in the plaza frame (paved_area `uv_frame`), calibrated colours
  sett_rows_tint         straight rows of small setts, neutral modulation map (mean 0.5): colour from the manifest
                         (red border band of the plaza, grey walks around the lawns)
  granite_honed_tint     honed grey granite of a monument plinth (Knyszyn), neutral modulation map
  bronze_cast_tint       weathered cast bronze of the figure, neutral modulation map + metal mask
  sandstone_weathered_tint  weathered sandstone of the Czarniecki monument (Tykocin), neutral modulation map
"""
from __future__ import annotations

import math

import numpy as np

from pbrkit import Ctx, SurfaceSet, calibrate, hash01, noise, sstep, voronoi

LATTICE_M = 2.255            # measured on the orthophoto (EPSG:2180), both band families
BAND_M = 0.48                # WORKING_VALUE: 5 rows of ~9 cm setts (photo); the orthophoto blur gives FWHM 0.57 m
TILE_M = LATTICE_M * math.sqrt(2.0)
ROW_M = BAND_M / 5.0         # row pitch of the band setts and of the arcs
BAND_STONES = 40             # stones per 2 lattice periods along a band (periodicity of the tile): 113 mm long
GREY = [[0.33, 0.33, 0.325], [0.29, 0.292, 0.295], [0.36, 0.355, 0.345], [0.26, 0.262, 0.268], [0.34, 0.325, 0.31]]
# r2: lighter and less saturated - sunlit dry bands on the orthophoto read sRGB ~150/125/105 against 168 fields; the
# Commons photo (fog, damp stone) shows them darker. WORKING_VALUE between the two.
RED = [[0.215, 0.112, 0.086], [0.185, 0.100, 0.080], [0.240, 0.130, 0.098], [0.165, 0.098, 0.084], [0.200, 0.122, 0.100]]
JOINT_FILL = np.array([0.165, 0.155, 0.138], np.float32)      # compacted granite sand and fines between the stones
ROWS_JOINT_FILL = np.array([0.285, 0.275, 0.255], np.float32)  # dusty sand-grey fill for sett_rows_tint (low moire contrast)


def _stone_surface(c, k, sid, dj, joint_half, shade, *,
                   joint_fill=JOINT_FILL, joint_soft_px=1.0, joint_depth=-6.5e-3,
                   cushion_drop=-4.5e-3, stone_var=0.28, near_dark=0.08,
                   macro_dust=0.14, h_jitter=3.5e-3):
    """Split-face sett: cushion top, rough split texture, mineral speckle, worn (smoother, lighter) crown, sand joints.
    Returns albedo, height, roughness, block mask."""
    px = c.px
    r2, r3 = hash01(sid, k + 2), hash01(sid, k + 3)
    block = sstep(-joint_soft_px * px, joint_soft_px * px, dj - joint_half)
    cushion = sstep(joint_half, joint_half + 0.024, dj)                 # rounded arrises of hand-split stone
    split = noise(c, k + 10, 0.006, 0.05, beta=1.3)                     # facets of the split face
    grain = noise(c, k + 11, px * 2.0, 0.006, beta=0.3)                 # feldspar / mica speckle
    mott = noise(c, k + 15, 0.01, 0.06, beta=1.0)                       # mineral clouds inside a stone
    crown = sstep(0.012, 0.035, dj) * sstep(-0.3, 0.9, split)           # high spots polished by feet and tyres
    h = block * ((r2 - 0.5) * h_jitter + cushion_drop * (1 - cushion) + 1.4e-3 * split * cushion + 0.1e-3 * grain) \
        + (1 - block) * (joint_depth + 0.8e-3 * noise(c, k + 12, 0.004, 0.03))
    tone = (1 + stone_var * (r3 - 0.5)) * (1 + 0.14 * grain) * (1 + 0.07 * mott) * (0.86 + 0.14 * cushion) * (1 + 0.05 * crown)
    alb = shade * tone[..., None]
    near = 1 - sstep(joint_half, joint_half + 0.010, dj)                # subtle dirt band along the joint
    alb = alb * (1 - near_dark * near)[..., None]
    dust = sstep(-0.4, 1.4, noise(c, k + 16, 0.35, 2.2, beta=1.3))       # trodden-in dirt in patches of 0.4-2.2 m
    alb = alb * (1 - macro_dust * dust)[..., None]
    fill = joint_fill * (1 + 0.18 * noise(c, k + 13, 0.004, 0.03))[..., None]
    moss = sstep(1.0, 1.9, noise(c, k + 14, 0.10, 0.9))[..., None]
    fill = fill * (1 - 0.35 * moss) + moss * np.array([0.075, 0.09, 0.055], np.float32) * 0.5
    jm = (1 - block)[..., None]
    alb = alb * (1 - jm) + fill * jm
    rough = np.clip(0.87 - 0.12 * crown * block + 0.07 * (1 - block), 0.4, 1.0)
    return alb.astype(np.float32), h.astype(np.float32), rough.astype(np.float32), block.astype(np.float32)


def _rdist(d1, d2, r=0.014):
    """Distance to the outline of a stone with rounded corners from the distances to its two pairs of sides."""
    return r - np.hypot(np.maximum(r - d1, 0.0), np.maximum(r - d2, 0.0)) + np.maximum(np.minimum(d1, d2) - r, 0.0)


def _warp(c, k, X, Y, amp=0.007):
    """Hand-laid stones: joints wander by a few millimetres (periodic, so the tile still wraps)."""
    return X + amp * noise(c, k, 0.12, 0.6, beta=1.5), Y + amp * noise(c, k + 1, 0.12, 0.6, beta=1.5)


def _pick(shades, r):
    s = np.asarray(shades, np.float32)
    return s[np.minimum((r * len(s)).astype(int), len(s) - 1)]


def sett_lattice(n=2048):
    """Granite fields in segmental arcs inside a diagonal lattice of red sett bands. Tile = LATTICE_M * sqrt(2)."""
    c = Ctx(n, n, TILE_M, TILE_M, seed=3251)
    X, Y = c.xy()
    X, Y = _warp(c, 90, X, Y)
    Yv = TILE_M - Y                                   # +v up, so the pattern is not mirrored against the mesh UV
    s2 = math.sqrt(0.5)
    pa, pb = (X + Yv) * s2, (X - Yv) * s2             # lattice axes; the tile translations are (1, 1) and (1, -1) periods
    ia, ib = np.floor(pa / LATTICE_M + 0.5).astype(int), np.floor(pb / LATTICE_M + 0.5).astype(int)
    la, lb = pa - ia * LATTICE_M, pb - ib * LATTICE_M  # distance to the nearest band axis of either family
    hb = BAND_M / 2
    in_a, in_b = np.abs(la) < hb, np.abs(lb) < hb     # band along b (a = const) / along a (b = const)
    band_a = in_a                                     # the a = const family runs through the crossings
    band_b = in_b & ~in_a
    band = band_a | band_b

    # ---- band setts: straight rows along the band, stones staggered row by row
    across = np.where(band_a, la, lb)
    along = np.where(band_a, pb - ia * LATTICE_M, pa - ib * LATTICE_M)
    fam = np.where(band_a, 0, 1)
    row = np.clip(np.floor((across + hb) / ROW_M).astype(int), 0, 4)
    ln = 2 * LATTICE_M / BAND_STONES
    off = hash01(row, fam, 7) * ln
    kk = np.floor((along - off) / ln).astype(int)
    t = (along - off) - kk * ln
    ra = (across + hb) - row * ROW_M
    dj_band = _rdist(np.minimum(t, ln - t), np.minimum(ra, ROW_M - ra), 0.010)
    # the b = const bands butt against the a = const band at a crossing
    dj_band = np.where(band_b, np.minimum(dj_band, np.abs(la) - hb), dj_band)
    sid_band = 500000 + fam * 100000 + row * 1000 + (kk % BAND_STONES)

    # ---- field setts: concentric segmental arcs, the fan turned by 90 degrees in every other field
    fa = pa - (np.floor(pa / LATTICE_M) + 0.5) * LATTICE_M      # field-centred coordinates
    fb = pb - (np.floor(pb / LATTICE_M) + 0.5) * LATTICE_M
    cls = (np.floor(pa / LATTICE_M).astype(int) + np.floor(pb / LATTICE_M).astype(int)) % 2
    hf = (LATTICE_M - BAND_M) / 2
    u = np.where(cls == 0, fa, fb)
    v = np.where(cls == 0, fb, -fa)
    cy = -1.55 * hf                                    # arc centre below the field: flat segmental arcs
    rho = np.hypot(u, v - cy)
    phi = np.arctan2(u, v - cy)
    arow = np.floor(rho / ROW_M).astype(int)
    rmid = (arow + 0.5) * ROW_M
    slen = 0.092 + 0.03 * hash01(arow, cls, 21)        # stone length along the arc, row by row
    s = phi * rmid + hash01(arow, cls, 22) * slen + 40.0
    ak = np.floor(s / slen).astype(int)
    st = s - ak * slen
    rr = rho - arow * ROW_M
    dj_field = _rdist(np.minimum(st, slen - st), np.minimum(rr, ROW_M - rr))
    dj_field = np.minimum(dj_field, hf - np.maximum(np.abs(fa), np.abs(fb)))     # cut stones against the band
    sid_field = cls * 200000 + arow * 1000 + (ak % 1000)

    sid = np.where(band, sid_band, sid_field)
    dj = np.where(band, dj_band, dj_field)
    r1 = hash01(sid, 1)
    shade = np.where(band[..., None], _pick(RED, r1), _pick(GREY, r1))
    jh = np.where(band, 0.0045, 0.006)                 # hand-laid granite: 8-11 mm joints
    alb, h, rough, block = _stone_surface(c, 30, sid, dj, jh, shade)
    return SurfaceSet("sett_lattice_tykocin", c, alb, h, rough, r1.astype(np.float32), 1 - block,
                      detail_mask=block, ao_scales=(0.004, 0.014, 0.05), ao_k=0.42, aa_tiers=True)


def sett_rows(n=1024):
    """Small setts in staggered rows, neutral (modulation set, mean 0.5). Tile = 40 rows (3.84 m).
    Anti-moire: larger non-repeating tile, staggered stones without sinusoidal row waves, wider stone-to-stone
    variation, low-contrast sand-grey joints, softened joint normals and Gaussian tier prefilter (aa_tiers)."""
    L = ROW_M * 40
    c = Ctx(n, n, L, L, seed=3252)
    X, Y = c.xy()
    # Gentle short-wavelength hand-laid jitter (no visible repeating 0.6 m sine wave)
    X, Y = _warp(c, 92, X, Y, amp=0.0028)
    row = np.floor(Y / ROW_M).astype(int)
    # Vary stone pitch subtly per course (sum remains periodic over 34..36 stones per 3.84 m tile)
    n_stones = np.where((row % 3) == 0, 33, np.where((row % 3) == 1, 35, 34))
    ln = L / n_stones
    off = ((row % 2) * 0.5 + (hash01(row, 5) - 0.5) * 0.35) * ln
    kk = np.floor((X - off) / ln).astype(int)
    t = (X - off) - kk * ln
    ry = Y - row * ROW_M
    dj = _rdist(np.minimum(t, ln - t), np.minimum(ry, ROW_M - ry), 0.011)
    sid = (row % 40) * 1000 + (kk % n_stones)
    r1 = hash01(sid, 1)
    # Wider natural granite tone spread across individual stones; joints stay dusty grey rather than black
    grey = np.array([[0.50, 0.50, 0.50], [0.42, 0.42, 0.42], [0.57, 0.57, 0.57],
                     [0.37, 0.37, 0.37], [0.53, 0.53, 0.53], [0.46, 0.46, 0.46]])
    alb, h, rough, block = _stone_surface(
        c, 60, sid, dj, 0.004, _pick(grey, r1),
        joint_fill=ROWS_JOINT_FILL, joint_soft_px=1.3, joint_depth=-4.2e-3,
        cushion_drop=-3.2e-3, stone_var=0.34, near_dark=0.05, macro_dust=0.18, h_jitter=2.5e-3,
    )
    lum = alb.mean(-1)                                   # neutral: joints keep their darkness, no hue of their own
    # Multi-metre tonal cloud across the 3.84 m tile so long walks never look uniform
    macro_cloud = 1.0 + 0.085 * noise(c, 68, 0.8, 3.8, beta=1.3)
    lum = lum * macro_cloud
    alb = np.repeat(lum[..., None], 3, -1)
    alb, _ = calibrate(alb, 0.5)
    return SurfaceSet("sett_rows_tint", c, alb.astype(np.float32), h, rough, r1.astype(np.float32), 1 - block,
                      detail_mask=block, ao_scales=(0.004, 0.014, 0.05), ao_k=0.28, aa_tiers=True)


def granite_honed(n=1024):
    """Honed grey granite of a monument plinth: interlocking feldspar / quartz / biotite grains, no joints. Neutral
    modulation map (mean 0.5), tile 0.8 m; the grains are too small to repeat visibly."""
    L = 0.8
    c = Ctx(n, n, L, L, seed=3253)
    warp = (0.0012 * noise(c, 1, 0.003, 0.02), 0.0012 * noise(c, 2, 0.003, 0.02))
    d1, d2, i1, _, _ = voronoi(c, 3, 0.0042, jitter=1.0, warp=warp)
    r = hash01(i1, 4)
    r2 = hash01(i1, 5)
    # light feldspar 52 %, grey quartz 33 %, black biotite / hornblende 15 %
    tone = np.where(r < 0.52, 0.66 + 0.10 * r2, np.where(r < 0.85, 0.44 + 0.10 * r2, 0.10 + 0.08 * r2))
    big, _, i2, _, _ = voronoi(c, 6, 0.011, jitter=1.0)            # scattered larger feldspar crystals
    tone = np.where(hash01(i2, 7) < 0.10, 0.72, tone)
    edge = sstep(0.0, 0.0006, 0.5 * (d2 - d1))                     # grain boundaries a touch darker
    tone = tone * (0.93 + 0.07 * edge) * (1 + 0.05 * noise(c, 8, 0.05, 0.4, beta=1.2))
    dark = (tone < 0.25).astype(np.float32)
    h = (-0.00015 * dark + 0.00004 * noise(c, 9, c.px * 2, 0.004, beta=0.4)).astype(np.float32)   # mica plucked by honing
    alb = np.repeat(tone[..., None], 3, -1).astype(np.float32)
    alb, _ = calibrate(alb, 0.5)
    rough = np.clip(0.34 + 0.20 * dark + 0.05 * noise(c, 10, 0.02, 0.3), 0.2, 0.8).astype(np.float32)
    return SurfaceSet("granite_honed_tint", c, alb, h, rough, r.astype(np.float32), dark, detail_mask=1 - dark,
                      ao_scales=(0.002, 0.006, 0.02), ao_k=0.2)


def bronze_cast(n=1024):
    """Weathered cast bronze of an outdoor statue: hammered / modelled planes, casting grain, rain streaks running down
    (v = up), oxide in the hollows. Neutral modulation map (mean 0.5), metal mask in MaskMap.r (bare metal on the rubbed
    ridges, oxide in hollows and streaks), tile 1.2 m."""
    L = 1.2
    c = Ctx(n, n, L, L, seed=3254)
    d1, d2, i1, _, _ = voronoi(c, 1, 0.035, jitter=1.0, warp=(0.006 * noise(c, 2, 0.03, 0.2), 0.006 * noise(c, 3, 0.03, 0.2)))
    facet = sstep(0.0, 0.012, 0.5 * (d2 - d1))                    # 1 inside a modelling plane, 0 on its ridge line
    tilt = (hash01(i1, 4) - 0.5)
    lumps = noise(c, 5, 0.02, 0.25, beta=1.6)
    grain = noise(c, 6, c.px * 2, 0.004, beta=0.3)
    h = (0.0011 * lumps + 0.0010 * tilt * facet - 0.0006 * (1 - facet) + 0.00006 * grain).astype(np.float32)
    hollow = sstep(0.2, 1.4, -lumps)                              # low spots keep the oxide and the dirt
    streak = sstep(0.5, 1.8, noise(c, 7, 0.01, 0.6, beta=1.2, aniso=14.0).T)      # runs down the figure
    spots = sstep(1.4, 2.2, noise(c, 8, 0.004, 0.03, beta=0.6))                   # bird lime / mineral spots, pale
    oxide = np.clip(0.75 * hollow + 0.55 * streak, 0, 1)
    tone = 0.56 * (1 - 0.34 * oxide) * (1 + 0.10 * (1 - facet)) * (1 + 0.05 * grain) + 0.20 * spots
    alb = np.repeat(tone[..., None], 3, -1).astype(np.float32)
    alb, _ = calibrate(alb, 0.5)
    rough = np.clip(0.40 + 0.34 * oxide - 0.08 * (1 - facet) + 0.25 * spots + 0.04 * grain, 0.22, 0.95).astype(np.float32)
    metal = np.clip(1.0 - 0.55 * oxide - 0.8 * spots, 0.0, 1.0).astype(np.float32)
    return SurfaceSet("bronze_cast_tint", c, alb, h, rough, hash01(i1, 9).astype(np.float32), oxide.astype(np.float32),
                      detail_mask=(1 - oxide).astype(np.float32), metal=metal, ao_scales=(0.004, 0.015, 0.05), ao_k=0.5)


def sandstone_weathered(n=1024):
    """Weathered fine-grained sandstone of an 18th-century monument (Czarniecki, Tykocin): sand grain, faint bedding
    planes, pits and spalls where the surface scaled off, thin rain tails running down (v = up) and pale mineral
    crusts. Neutral modulation map (mean 0.5), tile 1.6 m; the large stains, the crust in the hollows and the lichen
    are baked per vertex in the asset (COLOR_0, `facade_tint`), this set only carries what is smaller than a hand."""
    L = 1.6
    c = Ctx(n, n, L, L, seed=1762)
    grain = noise(c, 1, c.px * 2, 0.006, beta=0.3)
    cloud = noise(c, 2, 0.05, 0.5, beta=1.4)
    bed = noise(c, 3, 0.012, 0.4, beta=1.0, aniso=18.0)                       # bedding laminae, horizontal
    pit_n = noise(c, 4, 0.004, 0.035, beta=0.8)
    pits = sstep(1.55, 2.3, pit_n)                                            # scattered pits 4-20 mm
    spall = sstep(1.1, 1.5, noise(c, 5, 0.04, 0.22, beta=1.6)) * sstep(-0.2, 0.6, noise(c, 6, 0.01, 0.05))   # scaled patches
    tails = sstep(0.7, 2.0, noise(c, 7, 0.006, 0.5, beta=1.1, aniso=22.0).T)  # run-off tails along v
    crust = sstep(1.3, 2.1, noise(c, 8, 0.01, 0.09, beta=0.9))                # pale gypsum / lime bloom
    h = (0.00025 * grain + 0.0006 * bed * 0.3 - 0.0022 * pits - 0.0012 * spall + 0.0004 * cloud).astype(np.float32)
    tone = 0.56 * (1 + 0.06 * grain + 0.07 * cloud + 0.035 * bed) * (1 - 0.30 * pits) * (1 + 0.10 * spall)         * (1 - 0.24 * tails) + 0.10 * crust
    alb = np.repeat(tone[..., None], 3, -1).astype(np.float32)
    alb, _ = calibrate(alb, 0.5)
    rough = np.clip(0.90 + 0.04 * grain - 0.06 * crust + 0.03 * pits, 0.7, 0.98).astype(np.float32)
    dark = np.clip(pits + 0.6 * tails, 0, 1).astype(np.float32)
    return SurfaceSet("sandstone_weathered_tint", c, alb, h, rough, hash01((cloud * 4).astype(np.int64), 9).astype(np.float32),
                      dark, detail_mask=(1 - dark).astype(np.float32), ao_scales=(0.003, 0.010, 0.04), ao_k=0.6)


PLAZA_SETS = {
    "sett_lattice_tykocin": dict(
        fn=sett_lattice, tile_m=[round(TILE_M, 4), round(TILE_M, 4)], target=None, kind="tiling_set",
        uv="mesh_uv0_metres (plaza frame: paved_area uv_frame, lattice crossing at the origin)",
        slots=["plaza_sett_lattice"],
        note="ADR 0325: Plac Czarnieckiego, Tykocin. Light grey granite setts in segmental arcs inside a diagonal "
             "lattice (period 2.255 m, measured on the GUGiK orthophoto 2024) of 0.48 m bands of small red setts. "
             "Procedural; band width, sett sizes and colours WORKING_VALUE (Commons photo as reference only)."),
    "sett_rows_tint": dict(
        fn=sett_rows, tile_m=[round(ROW_M * 40, 4), round(ROW_M * 40, 4)], target=0.5, kind="modulation_set",
        uv="mesh_uv0_metres (u along the rows)",
        slots=["plaza_sett_red", "plaza_sett_grey"],
        note="ADR 0325: small setts in staggered rows (40-row 3.84 m tile, anti-moire sand-grey joints and per-stone "
             "variation), neutral modulation map (mean 0.5); colour from the manifest (red border band, grey walks)."),
    "granite_honed_tint": dict(
        fn=granite_honed, tile_m=[0.8, 0.8], target=0.5, kind="modulation_set", uv="mesh_uv0_metres (u along, v up)",
        slots=["monument_granite"],
        note="ADR 0325: honed grey granite (feldspar / quartz / biotite grains 3-11 mm), neutral modulation map "
             "(mean 0.5); colour from the manifest. Plinth of the king's monument in Knyszyn."),
    "sandstone_weathered_tint": dict(
        fn=sandstone_weathered, tile_m=[1.6, 1.6], target=0.5, kind="modulation_set",
        uv="mesh_uv0_metres (u around, v up)", slots=["monument_sandstone_aged"],
        note="ADR 0320 dopisek (tykocin-plaza-s24): weathered sandstone of the Czarniecki monument in Tykocin (grain, "
             "bedding, pits, scaled patches, thin rain tails along v), neutral modulation map (mean 0.5); colour from "
             "the manifest, large-scale weathering from the asset's COLOR_0."),
    "bronze_cast_tint": dict(
        fn=bronze_cast, tile_m=[1.2, 1.2], target=0.5, kind="modulation_set", uv="mesh_uv0_metres (u around, v up)",
        slots=["monument_bronze", "monument_bronze_patina", "monument_bronze_rubbed"],
        note="ADR 0325: weathered cast bronze (modelled planes, casting grain, rain streaks along v, oxide in the "
             "hollows), neutral modulation map (mean 0.5); MaskMap.r = metal mask (manifest set_metal scales it), "
             "colour from the manifest."),
}
