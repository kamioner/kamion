"""House plots (ADR 0107 -> ADR 0114 "wąsko i dobrze"): outline, fence by typology, gate + wicket, one continuous
driveway with a dropped kerb, a mown lawn and a small garden around every single-family house.

Data. The tile has no cadastral parcels (EGiB is not in the pipeline) and BDOT10k carries no plot fences; OSM has
barrier=fence / wall ways mostly around industrial plots. So:
  * a real OSM / BDOT barrier that runs past a house IS the plot edge there: the generated outline shrinks to it and
    no second fence is built along it (PARALLEL_SKIP_M);
  * everything else is a RULE (WORKING_VALUE, not survey): a rectangle in the frame of the house - front towards the
    nearest road, set back from the road footprint by a lawn strip, 3-6 m beside the house, 7-15 m behind it - shrunk
    until it clears roads, other buildings, paved yards and the plots laid out before it. Houses within GROUP_GAP_M
    share one plot (a house and its garage, the two halves of a semi).
Everything is derived from the building id (sha1), so a rebuild gives the same plots; no state is kept.

Typology (docs/refs/posesje-bialystok.md: 33 Mapillary frames P01-P33 + 7 Commons C01-C07; heights WORKING_VALUE from
that document). The fence follows the age class of the house (a rule from footprint / storeys / height, not data):
  old  (small, single storey; wooden houses)   pickets rust-red (C04, P06), full boards rust / brown (P08, P09),
                                               green chain-link in a frame (P10, C03)
  prl  (the two-storey 'kostka')               brick posts with pickets / boards (C01), black bars on a plinth (P12),
                                               chain-link, boards, precast concrete plates
  new  (large, after ~2000)                    brick posts with wrought bars (P24), plastered wall in graphite (P13,
                                               P14), horizontal lamellae (P15), precast concrete
Sides and back are mostly chain-link or the cheap variant of the front.

Budget (ADR 0114). ADR 0107 drew every bay / gate / driveway tile / thuja as a point instance: one draw per 64 m cell
x prototype x submesh, which cost up to +45 instanced draws on the worst Low camera, and everything vanished at 60 m
(default instance cull x lodBias 0.5). Now the whole plot is CHUNK GEOMETRY:
  * fences, gates, posts, bins, thujas, spruces, fruit trees, shrubs, flowers -> `furniture` layer, ONE material
    `plot_kit` (streetscape.plot_kit: one alpha-clip atlas) = one draw per chunk, shown with the chunk's LOD0 / LOD1
    (to ~300 m from the chunk edge on every tier - nothing pops near the cab);
  * lawn, driveway, path to the door -> `paved` layer (draped on the conformed ground like every yard): `plot_lawn`
    + the existing `yard_paving` / `yard_gravel`.
No point instances at all. The price: garden plants are static (no wind) and have no LOD of their own.

Driveway access: where the gate faces a kerbed road the kerb and the footway behind it are lowered over the width of
the driveway (`apply_drops`, called by roads.pipeline before the ribbons are meshed), so the driveway meets the
carriageway without a step - visually and in the collision mesh.

Does not touch streetscape.furniture (street fences / furniture: parallel work).
"""
from __future__ import annotations

import os
import math

import numpy as np
import shapely
import shapely.ops
from shapely.geometry import LineString, MultiPoint, Point, Polygon

from . import plot_kit as PK
from .facade_kit import hfloat, hpick

GROUP_GAP_M = 2.5             # houses closer than this share a plot
FRONT_M = (2.6, 30.0)         # fence line in front of the house: road edge - ROAD_CLEAR_M, clamped to this, m
                              # (ADR 0124: was 2-9 m; 13 gates stood 15-25 m short of their street - the plot of a
                              # house set deep in its garden still reaches the street - and 2 m left no room for the
                              # door steps)
FRONT_FREE_M = (4.0, 8.0)     # ... when no road lies within ROAD_SEARCH_M in front
BACK_M = (7.0, 15.0)          # behind the house, m
SIDE_M = (3.0, 6.0)           # beside the house, m
DRIVE_SIDE_MIN_M = 4.25       # the side the driveway passes the house on
ROAD_SEARCH_M = 45.0
ROAD_CLEAR_M = 1.5            # lawn strip between the road footprint (footway / verge) and the fence, m (refs P13,
                              # P14, P19, P20: 1-2 m)
MIN_MARGIN_M = 1.5            # a side is never pulled closer to the house than this
MIN_AREA_RATIO = 1.8          # plot area / footprint area below which no plot is built
PARALLEL_SKIP_M = 2.5         # a run this close to (and within ~25 deg of) an existing fence is not built
BIG_BUILDING_M2 = 80.0        # non-house buildings above this are obstacles; smaller ones are outbuildings of the plot
GATE_W_M = 3.5                # double-leaf gate opening (ref P24: ~3-3.5 m, UNVERIFIED)
SLIDE_W_M = 4.0               # sliding gate opening
WICKET_W_M = 1.0
SLIDE_SHARE = 0.18            # sliding gates are the rarer kind (no frame of one in the reference set)
TERRACE_MIN = 3               # houses in one group from which the row is a terrace (wicket per house, no gate / drive)
DRIVE_W_M = 3.0
# One driveway material for every plot (budget, ADR 0114): gravel driveways (ref P20) and the concrete edging strip
# each added a submesh to the chunk's paved mesh (+5 / +3 chunks); block paving is the common case.
DRIVE_MAT = "yard_paving"
DRIVE_CROSS_MAT = "driveway_paving_red"   # ADR 0349 (dopisek neon-paving-s24): kontrastowy zjazd przez chodnik (opt-in)
DRIVE_CROSS_SHARE = 0.35                  # udzial zjazdow z kontrastowa kostka (WORKING_VALUE)
DRIVE_CROSS_LIFT_M = 0.008                # 8 mm nad powierzchnią chodnika / wjazdu (+ offset w shaderze, brak z-fightingu)
# Chunk layer of the plot ground (lawn, driveway, path): like `paved`, but shown only with the chunk's LOD0 / LOD1 (as
# `furniture` is) - in r1 the lawns sat in `paved` (drawn to LOD2, ~700 m) and cost draws in every distant view.
GROUND_LAYER = "plot_ground"
# Chunk layer of the kit geometry (fences, gates, plants). ADR 0124: its own node `plots` instead of a submesh of
# `furniture` (same draw count: one submesh either way) - the engine can then shorten the range of the plots in the
# mirror cameras (Game.World.PlotViewCull) without touching barriers, lamps and street fences.
KIT_LAYER = "plots"
KIT_LAYER_LOW = "plots_low"     # ADR 0132: the same kit without the parts marked High-only (Kit.low), Low / Medium chunk variant
PATH_W_M = 1.1
DROP_H_M = 0.03               # generic lowered kerb above the gutter (WORKING_VALUE)
DRIVEWAY_KERB_H_M = 0.02       # lip retained at a house driveway (WORKING_VALUE)
DROP_RAMP_M = 1.0             # kerb ramps down over this length on either side of the driveway
DROP_REACH_M = 14.0           # a gate further than this from the carriageway gets no access
DITCH_FILL_M = 0.06           # roadside ditch depth left over a driveway (culvert), m
STUB_M = 3.2                  # a fence stretch shorter than this with a free end is not built (ADR 0132)
SKEW_DROP_DEG = 15.0          # a run shorter than STUB_M whose direction deviates from BOTH frame axes (front and
                              # side) by more than this is a clipped-corner tooth (the plot polygon was cut by an
                              # obstacle and simplified), not a fence line: not built even when both its ends join
                              # other runs (WORKING_VALUE: below 15 deg a <= 3.2 m panel still reads as a front /
                              # side line - it offsets < 0.9 m; the teeth that read as a torn-out wing are > 15 deg)
SEG_M = 2 * PK.BAY_M          # fence panels follow the ground in steps of two post pitches of the atlas (5.12 m)
STEP_ZONE_M = (1.6, 2.1)      # door steps of a house: width, depth from the wall (facade_kit.door_steps: landing 1.0 m
                              # + up to 3 goings of 0.3 m), m - no fence, no plant and no bin stands in it
GARAGE_ZONE_M = 5.5           # clear, paved depth in front of a garage door, m
HOUSE_KERB_M = 0.10           # kerb height on the streets of single-family houses (refs P08, P13, P24: 8-12 cm,
                              # WORKING_VALUE from proportion; main roads keep roads.standards.KERB_HEIGHT 0.13)
HOUSE_KERB_HW_M = 4.0         # ... only carriageways up to this half width (no collector / arterial)
KERB_ONLY_SKIP_MAT = 2        # roads.network.WALK_MATS index of bridge_concrete: a deck cap is never lowered (ADR 0237)
KERB_BAND_M = 0.17            # kerb stone top (standards.KERB_TOP_W 0.15) + joint: the driveway paving starts behind it
WIRE_H_M = 7.4                # low-voltage bundle (AsXSn) on the street-lamp poles of the house streets, m above ground
DROP_H_HOUSE_M = 4.2          # service drop: height of the anchor on the house wall, m (clamped below the eaves)

# fence style -> (atlas row of the infill, height range m, plinth (kind, height m) | None, post swatch, brick posts)
STYLES = {
    "picket": ("picket", (1.2, 1.4), None, "wood_brown", False),
    # ADR 0316: brown stained / natural pickets (owner photo klattow-01), painted pickets (colour = PICKET_PAINTS),
    # galvanised chain-link (`chainlink` = the same atlas row under the green coat of STYLE_TINT)
    "picket_wood": ("picket_wood", (1.2, 1.4), None, "wood_brown", False),
    "picket_raw": ("picket_wood", (1.15, 1.35), None, "wood_grey", False),      # ADR 0348: weathered raw wood pickets
    "picket_paint": ("picket_paint", (1.1, 1.4), None, "galv", False),
    "chainlink_galv": ("chainlink", (1.2, 1.5), None, "galv", False),
    "boards_rust": ("boards_rust", (1.6, 1.9), None, "wood_rust", False),
    "boards_brown": ("boards_brown", (1.6, 2.0), None, "wood_brown", False),
    "boards_grey": ("boards_grey", (1.5, 1.8), None, "wood_grey", False),
    "chainlink": ("chainlink", (1.2, 1.5), None, "steel_green", False),
    "panel_graphite": ("bars", (1.45, 1.65), ("concrete", 0.22), "steel_graphite", False),   # ADR 0348: 3D wire/steel panel
    "panel_green": ("bars", (1.45, 1.65), ("concrete", 0.22), "steel_green", False),         # ADR 0348: green steel panel
    "concrete": ("concrete", (1.5, 1.8), None, "concrete", False),
    "bars": ("bars", (1.3, 1.5), ("brick", 0.32), "steel_black", False),
    "lamella": ("lamella", (1.6, 1.8), ("concrete", 0.22), "steel_graphite", False),
    "wall": ("wall", (1.6, 2.1), None, None, False),
    "brick_picket": ("picket", (1.5, 1.7), ("brick", 0.35), None, True),
    "brick_boards": ("boards_rust", (1.5, 1.8), ("brick", 0.35), None, True),
    "brick_bars": ("bars", (1.5, 1.8), ("brick", 0.35), None, True),
    "stone_picket": ("picket_wood", (1.45, 1.65), ("stone", 0.42), None, True),              # ADR 0348: fieldstone low wall + pickets
    "stone_bars": ("bars", (1.50, 1.75), ("stone", 0.42), None, True),                       # ADR 0348: fieldstone low wall + steel bars
}
# age class -> [(front style, weight)], [(side / back style or 'front', weight)]
FRONT_BY_AGE = {
    # ADR 0316 + ADR 0348 (Podlasie rural / small-town mix): 4+ distinct families (wooden pickets raw/stained/muted-paint,
    # chain-link on posts, welded panels, brick/fieldstone low wall + spans). Shares WORKING_VALUE (no survey).
    "old": [("picket", 0.08), ("picket_wood", 0.12), ("picket_raw", 0.10), ("picket_paint", 0.10),
            ("boards_rust", 0.06), ("boards_brown", 0.06), ("boards_grey", 0.06),
            ("chainlink", 0.10), ("chainlink_galv", 0.10),
            ("panel_green", 0.06), ("panel_graphite", 0.04),
            ("brick_picket", 0.06), ("stone_picket", 0.06)],
    "prl": [("brick_picket", 0.12), ("stone_picket", 0.08), ("stone_bars", 0.08), ("brick_boards", 0.06),
            ("panel_graphite", 0.12), ("panel_green", 0.08), ("bars", 0.08),
            ("chainlink", 0.08), ("chainlink_galv", 0.08),
            ("picket_wood", 0.06), ("picket_raw", 0.04), ("picket_paint", 0.04), ("boards_brown", 0.04), ("concrete", 0.04)],
    "new": [("brick_bars", 0.16), ("stone_bars", 0.10), ("wall", 0.14), ("lamella", 0.18),
            ("panel_graphite", 0.16), ("panel_green", 0.08), ("bars", 0.08), ("brick_boards", 0.04), ("concrete", 0.06)],
}
SIDE_BY_AGE = {
    "old": [("chainlink", 0.22), ("chainlink_galv", 0.23), ("boards_grey", 0.20), ("boards_brown", 0.10), ("front", 0.25)],
    "prl": [("chainlink", 0.25), ("chainlink_galv", 0.25), ("concrete", 0.25), ("front", 0.25)],
    "new": [("wall", 0.28), ("concrete", 0.26), ("chainlink", 0.26), ("lamella", 0.20)],
}
SIDE_OF_BRICK = {"brick_picket": "picket", "brick_boards": "boards_rust", "brick_bars": "bars",
                 "stone_picket": "picket_wood", "stone_bars": "bars"}
GATE_FRAME = {"picket": "wood_brown", "boards_rust": "wood_rust", "boards_brown": "wood_brown", "boards_grey": "wood_grey",
              "chainlink": "steel_green", "bars": "steel_black", "lamella": "steel_graphite",
              "picket_wood": "wood_brown", "picket_paint": "galv"}
GATE_FRAME_STYLE = {"chainlink_galv": "galv", "picket_raw": "wood_grey",
                    "panel_graphite": "steel_graphite", "panel_green": "steel_green",
                    "stone_picket": "wood_brown", "stone_bars": "steel_black"}
UNFRAMED_ROWS = ("picket", "boards_rust", "boards_brown", "boards_grey", "picket_wood", "picket_paint")
# ADR 0316 + ADR 0348: muted Podlasie oil paints for `picket_paint` (forest green, dusty blue, walnut brown,
# oxide red-brown, slate blue-grey, warm putty — loud yellow-ochre & bright cream removed per CRITIC pkt 9).
# Linear multipliers of the neutral atlas row, one paint per plot. Shares WORKING_VALUE.
PICKET_PAINTS = [((0.065, 0.205, 0.085), 0.28), ((0.115, 0.245, 0.420), 0.16), ((0.220, 0.115, 0.055), 0.18),
                 ((0.265, 0.068, 0.042), 0.14), ((0.280, 0.355, 0.380), 0.14), ((0.420, 0.415, 0.385), 0.10)]
_PANEL_GREEN_TINT = (0.45, 0.85, 0.55)
_PANEL_GRAPHITE_TINT = (0.90, 0.92, 0.96)
_PICKET_RAW_TINT = (0.74, 0.82, 0.95)
_STONE_MASONRY_TINT = (0.82, 0.78, 0.70)


def _fence_family(style):
    """Broad visual family of a fence style for deterministic neighbour anti-repetition (ADR 0348)."""
    if style in ("picket", "picket_wood", "picket_raw", "picket_paint"):
        return "picket"
    if style.startswith("boards_"):
        return "boards"
    if style.startswith("chainlink"):
        return "chainlink"
    if style in ("panel_graphite", "panel_green", "lamella", "bars"):
        return "panel"
    if style.startswith(("brick_", "stone_")) or style == "wall":
        return "masonry"
    return "concrete"


def style_col(kit, style, key):
    """COLOR_0 (r, g, b, 0) of a fence style that carries its own colour as a tint of a neutral / shared atlas row
    (ADR 0316 / 0348): paint of `picket_paint`, weathered silvering of `picket_raw`, green coat of `chainlink` /
    `panel_green`, graphite coat of `panel_graphite`; x the plot tint of the kit. None for the others."""
    if style == "picket_paint":
        m = _pick_w(PICKET_PAINTS, key[0] if isinstance(key, tuple) else key, "paint")
    elif style == "picket_raw":
        m = _PICKET_RAW_TINT
    elif style == "chainlink":
        m = PK.CHAINLINK_GREEN
    elif style == "panel_green":
        m = _PANEL_GREEN_TINT
    elif style == "panel_graphite":
        m = _PANEL_GRAPHITE_TINT
    else:
        return None
    return [min(2.0 * kit.tint[i] * m[i], 2.0) * 0.5 for i in range(3)] + [0.0]
GATE_ROW = {"wall": "lamella", "concrete": "bars"}          # a wall / concrete fence has a steel gate
TRACKS_SHARE = {"old": 0.6, "prl": 0.25, "new": 0.0}      # share of garage-less driveways that are two wheel tracks
TRACK_W_M = 0.75              # one wheel track (two rows of 35 cm slabs / a poured strip; WORKING_VALUE)
TRACK_GAP_M = 0.9             # grass between the tracks
SURFACE_BY_AGE = {"old": 0.25, "prl": 0.6, "new": 0.9}      # share of block-paved driveways (the rest: gravel, P20)
THUJA_ROW_MAX = 12            # plants per row (triangle budget: every plant is 36-60 triangles of the chunk mesh)
THUJA_ROW_SHARE = {"old": 0.2, "prl": 0.45, "new": 0.65}
SPRUCE_SHARE = {"old": 0.4, "prl": 0.35, "new": 0.2}
FRUIT_SHARE = {"old": 0.85, "prl": 0.6, "new": 0.25}


def _pick_w(items, *key):
    x = hfloat(*key) * sum(w for *_, w in items)
    for it in items:
        x -= it[-1]
        if x <= 0:
            return it[0] if len(it) == 2 else it[:-1]
    return items[-1][0] if len(items[-1]) == 2 else items[-1][:-1]


def age_class(props, area, key):
    """'old' / 'prl' / 'new' from the footprint, storeys and height (a RULE - BDOT10k has no year of construction),
    with a fifth of the houses drifting one class (a renovated old house, an old fence kept at a new one)."""
    st = props.get("storeys") or 1
    h = props.get("height_m") or 6.0
    if area < 95.0 and st <= 1:
        base = "old"
    elif area >= 150.0 or (st >= 2 and h >= 8.5 and area >= 120.0):
        base = "new"
    else:
        base = "prl"
    x = hfloat(key, "age")
    if x < 0.12:
        return {"old": "prl", "prl": "old", "new": "prl"}[base]
    if x > 0.90:
        return {"old": "prl", "prl": "new", "new": "new"}[base]
    return base


def _frame(poly):
    r = np.asarray(poly.minimum_rotated_rectangle.exterior.coords)[:4]
    e0, e1 = r[1] - r[0], r[2] - r[1]
    l0, l1 = float(np.hypot(*e0)), float(np.hypot(*e1))
    eu = e0 / max(l0, 1e-6) if l0 >= l1 else e1 / max(l1, 1e-6)
    return r.mean(0), eu, np.array([-eu[1], eu[0]])


def _groups(houses):
    n = len(houses)
    par = list(range(n))

    def find(i):
        while par[i] != i:
            par[i] = par[par[i]]
            i = par[i]
        return i
    tree = shapely.STRtree([h["poly"] for h in houses])
    for i, h in enumerate(houses):
        for j in tree.query(h["poly"].buffer(GROUP_GAP_M)):
            if j > i and houses[j]["poly"].distance(h["poly"]) < GROUP_GAP_M:
                par[find(int(j))] = find(i)
    out = {}
    for i in range(n):
        out.setdefault(find(i), []).append(houses[i])
    return [sorted(g, key=lambda h: (-h["poly"].area, h["id"])) for g in sorted(out.values(), key=lambda g: min(h["id"] for h in g))]


def _segments(geom):
    out = []
    for g in getattr(geom, "geoms", [geom]):
        if g.geom_type == "LineString":
            c = np.asarray(g.coords)[:, :2]
            out += [(c[k], c[k + 1]) for k in range(len(c) - 1) if np.hypot(*(c[k + 1] - c[k])) > 0.5]
        elif g.geom_type in ("MultiLineString", "GeometryCollection"):
            out += _segments(g)
    return out


class _Near:
    """Existing fence segments: is a point next to one that runs parallel to direction t?"""

    def __init__(self):
        self.A, self.B = np.zeros((0, 2)), np.zeros((0, 2))
        self._new = []

    def add(self, segs):
        self._new += list(segs)

    def _flush(self):
        if self._new:
            self.A = np.vstack([self.A, np.array([s[0] for s in self._new])])
            self.B = np.vstack([self.B, np.array([s[1] for s in self._new])])
            self._new = []

    def parallel(self, m, t, r=PARALLEL_SKIP_M):
        self._flush()
        if not len(self.A):
            return False
        ab = self.B - self.A
        L2 = np.maximum((ab * ab).sum(1), 1e-9)
        k = np.clip(((m - self.A) * ab).sum(1) / L2, 0.0, 1.0)
        d = np.hypot(*(self.A + ab * k[:, None] - m).T)
        par = np.abs(ab @ t) / np.sqrt(L2) > 0.90
        return bool(np.any((d < r) & par))

    def touches(self, m, r=0.8):
        """Is point m within r of any existing fence segment?"""
        self._flush()
        if not len(self.A):
            return False
        ab = self.B - self.A
        L2 = np.maximum((ab * ab).sum(1), 1e-9)
        k = np.clip(((m - self.A) * ab).sum(1) / L2, 0.0, 1.0)
        return bool(np.any(np.hypot(*(self.A + ab * k[:, None] - m).T) < r))


def _cells(poly):
    x0, y0, x1, y1 = (math.floor(v / 45.0) for v in poly.bounds)
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            yield x, y


def plan(houses, roads_poly, obstacles, barriers=(), seed=""):
    """Plot per house group. houses: [{id, poly, props?}] (single-family houses), roads_poly: road footprint,
    obstacles: polygons a plot must not cover (big buildings, paved yards), barriers: existing fence lines.
    Returns [dict(id, poly, front (unit xy), frame (c, eu, ev), houses, age, front_style, side_style, ...)], laid out
    in id order (deterministic)."""
    shapely.prepare(roads_poly)
    road_clear = roads_poly.buffer(ROAD_CLEAR_M)
    bar_u = shapely.unary_union([b.buffer(0.5) for b in barriers]) if barriers else None
    static = [o.buffer(1.0) for o in obstacles]
    full_static = [road_clear] + static + ([bar_u] if bar_u is not None else [])
    if bar_u is not None:
        static.extend(shapely.get_parts(bar_u))
    static_tree = shapely.STRtree(static)
    groups = _groups(houses)
    all_house = {h["id"]: h["poly"] for h in houses}
    ids = list(all_house)
    house_tree = shapely.STRtree(list(all_house.values()))
    buffered = {}
    grid = {}
    plots, laid, planned_pts = [], [], {}       # planned_pts: 45 m grid cell -> [(centre, front style)]
    for g in groups:
        key = f"{seed}{g[0]['id']}"
        foot = shapely.unary_union([h["poly"] for h in g])
        c, eu, ev = _frame(g[0]["poly"])
        ring = np.concatenate([np.asarray(h["poly"].exterior.coords)[:, :2] for h in g]) - c
        U, V = ring @ eu, ring @ ev
        bb = [float(U.min()), float(U.max()), float(V.min()), float(V.max())]
        cu, cv = 0.5 * (bb[0] + bb[1]), 0.5 * (bb[2] + bb[3])
        # front = the frame direction with the nearest road in front of the house
        best = None
        for du, dv in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            d = eu * du + ev * dv
            p0 = c + eu * (bb[1] if du > 0 else bb[0] if du < 0 else cu) + ev * (bb[3] if dv > 0 else bb[2] if dv < 0 else cv)
            hit = LineString([p0, p0 + d * ROAD_SEARCH_M]).intersection(roads_poly)
            if not hit.is_empty:
                dist = float(Point(*p0).distance(hit))
                if best is None or dist < best[0]:
                    best = (dist, du, dv)
        if best is None:
            du, dv = hpick([(1, 0), (-1, 0), (0, 1), (0, -1)], key, "front")
            mf = FRONT_FREE_M[0] + (FRONT_FREE_M[1] - FRONT_FREE_M[0]) * hfloat(key, "mf")
            road_d = None
        else:
            road_d, du, dv = best
            mf = min(max(road_d - ROAD_CLEAR_M, FRONT_M[0]), FRONT_M[1])
        mb = BACK_M[0] + (BACK_M[1] - BACK_M[0]) * hfloat(key, "mb")
        ms = [SIDE_M[0] + (SIDE_M[1] - SIDE_M[0]) * hfloat(key, "ms", k) for k in (0, 1)]
        drive_side = 0 if hfloat(key, "drive") < 0.5 else 1
        ms[drive_side] = max(ms[drive_side], DRIVE_SIDE_MIN_M)
        # margins [u-, u+, v-, v+]
        if du:
            mg = [mb if du > 0 else mf, mf if du > 0 else mb, ms[0], ms[1]]
        else:
            mg = [ms[0], ms[1], mb if dv > 0 else mf, mf if dv > 0 else mb]

        def rect(m):
            cs = [(bb[0] - m[0], bb[2] - m[2]), (bb[1] + m[1], bb[2] - m[2]), (bb[1] + m[1], bb[3] + m[3]),
                  (bb[0] - m[0], bb[3] + m[3])]
            return Polygon([c + eu * u + ev * v for u, v in cs])
        poly = rect(mg)
        # Trial rectangles only shrink. Keep the window boundary outside all of them.
        window = poly.envelope.buffer(1.0).envelope
        local = [road_clear.intersection(window)]
        local.extend(static[i] for i in sorted(static_tree.query(window)))
        others = []
        own = {h["id"] for h in g}
        for i in sorted(house_tree.query(foot.envelope.buffer(40.0))):
            p = house_tree.geometries[i]
            if ids[i] not in own and p.distance(foot) < 40.0:
                if i not in buffered:
                    buffered[i] = p.buffer(0.8)
                others.append(buffered[i])
        local.extend(others)
        previous = {i for cell in _cells(window) for i in grid.get(cell, ())}
        local.extend(laid[i] for i in sorted(previous) if window.intersects(laid[i]))
        obs = shapely.unary_union(local)
        for _ in range(60):
            a0 = poly.intersection(obs).area
            if a0 < 0.3:
                break
            trials = []
            for k in range(4):
                if mg[k] - 1.0 >= MIN_MARGIN_M - 1e-6:
                    m2 = list(mg)
                    m2[k] -= 1.0
                    trials.append((rect(m2).intersection(obs).area, k))
            if not trials:
                break
            a1, k = min(trials)
            if a1 >= a0 - 1e-3:
                break
            mg[k] -= 1.0
            poly = rect(mg)
        if poly.intersection(obs).area >= 0.3:              # still on something: cut it off, keep the house's part
            # GEOS can start buffered rings at different vertices after a local
            # union. Preserve the original overlay order for the actual cut:
            # simplify() and downstream triangulation depend on those vertices.
            obs = shapely.unary_union(full_static + others + laid)
            cutp = poly.difference(obs.buffer(0.01))     # ADR 0281 K3a: once (the getattr default computed it again)
            parts = [q for q in getattr(cutp, "geoms", [cutp]) if q.geom_type == "Polygon" and q.area > 1.0]
            parts = [q for q in parts if q.intersects(foot)]
            if not parts:
                continue
            poly = max(parts, key=lambda q: q.intersection(foot.buffer(1.0)).area).simplify(0.3)
        if poly.is_empty or poly.geom_type != "Polygon" or poly.area < MIN_AREA_RATIO * foot.area:
            continue
        front = eu * du + ev * dv
        props = g[0].get("props") or {}
        age = age_class(props, g[0]["poly"].area, key)
        fs = _pick_w(FRONT_BY_AGE[age], key, "ft")
        # ADR 0348: deterministic neighbour anti-repetition across adjacent rural / town plots (within 45 m).
        # Recorded BEFORE `ovr["plot_fence"]` so an authored override on one plot never shifts any neighbour's rule pick.
        p_cen = np.asarray(poly.centroid.coords[0], float)
        gx, gy = int(np.floor(p_cen[0] / 45.0)), int(np.floor(p_cen[1] / 45.0))   # grid: O(n), same 2 nearest
        near_p = sorted((dq, s_) for ix in (gx - 1, gx, gx + 1) for iy in (gy - 1, gy, gy + 1)
                        for q_, s_ in planned_pts.get((ix, iy), ())
                        for dq in (float(np.hypot(*(q_ - p_cen))),) if dq < 45.0)[:2]
        if near_p:
            near_styles = {s_ for _, s_ in near_p}
            near_fams = {_fence_family(s_) for _, s_ in near_p}
            if fs in near_styles:
                for att in range(1, 9):
                    cand = _pick_w(FRONT_BY_AGE[age], key, "ft_nr", att)
                    if cand not in near_styles and (att > 4 or _fence_family(cand) not in near_fams):
                        fs = cand
                        break
                if fs in near_styles:
                    alt = [s_ for s_, _ in FRONT_BY_AGE[age] if s_ not in near_styles]
                    if alt:
                        fs = alt[int(hfloat(key, "ft_fb") * len(alt)) % len(alt)]
        planned_pts.setdefault((gx, gy), []).append((p_cen, fs))
        ss = _pick_w(SIDE_BY_AGE[age], key, "side")
        if ss == "front":
            ss = SIDE_OF_BRICK.get(fs, fs)
        # ADR 0305: authored fence styles of a photographed plot (override `plot_fence: {front: <style>, side: <style>}`
        # on its house); the rule picks stay for every other plot
        pf = (g[0].get("ovr") or {}).get("plot_fence") or {}
        if pf:
            styles = {k: v for k, v in pf.items() if k != "tint"}
            tn = pf.get("tint")
            if not set(styles) <= {"front", "side"} or not set(styles.values()) <= set(STYLES) or                     (tn is not None and not (isinstance(tn, (list, tuple)) and len(tn) == 3 and all(0.0 <= float(v) <= 2.0 for v in tn))):
                raise ValueError(f"building {g[0]['id']}: plot_fence {pf!r}: keys front / side (styles {sorted(STYLES)}), "
                                 "tint [r, g, b] 0-2")
            fs, ss = styles.get("front", fs), styles.get("side", ss)
        lo, hi = STYLES[fs][1]
        fh = round(lo + (hi - lo) * hfloat(key, "fh"), 2)
        lo, hi = STYLES[ss][1]
        sh = round(lo + (hi - lo) * hfloat(key, "sh"), 2)
        plots.append({"id": g[0]["id"], "poly": poly, "front": front, "frame": (c, eu, ev), "bbox": bb,
                      "houses": [h["id"] for h in g], "foot": foot, "house_polys": [h["poly"] for h in g],
                      "house_pts": [np.asarray(h["poly"].centroid.coords[0]) for h in g], "road_d": road_d,
                      "drive_side": drive_side, "age": age, "front_style": fs, "side_style": ss,
                      "front_h": fh, "side_h": sh,
                      "gate_kind": "slide" if (age != "old" and hfloat(key, "slide") < SLIDE_SHARE * 1.5) else "swing",
                      "surface": "paving" if hfloat(key, "surf") < SURFACE_BY_AGE[age] else "gravel", "key": key,
                      "house_h": float(props.get("height_m") or 6.0),
                      # ADR 0305 r3: authored colour of the plot's fences / gates (linear multiplier of the atlas
                      # colours, the Kit tint) instead of the ageing tint of the plot's age class
                      "kit_tint": [float(v) for v in pf["tint"]] if pf.get("tint") is not None else None})
        for cell in _cells(poly):
            grid.setdefault(cell, []).append(len(laid))
        laid.append(poly)
    return plots


def _edges(poly):
    r = np.asarray(shapely.geometry.polygon.orient(poly).exterior.coords)[:, :2]
    out = []
    for a, b in zip(r[:-1], r[1:]):
        L = float(np.hypot(*(b - a)))
        if L > 0.3:
            t = (b - a) / L
            out.append((a, b, L, t, np.array([t[1], -t[0]])))        # outward normal of a CCW ring
    return out


def _post_half(style):
    return 0.19 if STYLES[style][4] else 0.05


CORNER_SNAP_M = 0.9           # a gate group closer than this to the end of the front edge moves onto the corner


def _snap_corner(g0, w, L):
    """ADR 0132 (review 0124 P1-d, r16_drive_3): a gate 0.3 m short of the plot corner left a gap no fence panel fits
    (stretches under 0.6 m are not built) - the side fence then started in the air beside the gate post. The outer
    gate post IS the corner post now."""
    if g0 < CORNER_SNAP_M:
        return 0.0
    if L - (g0 + w) < CORNER_SNAP_M:
        return L - w
    return g0


def layout(plot, cut=None, near=None, garages=(), gate_s=None, no_gate=False, garage_doors=(), cut_cache=None):
    """Fence runs, gate and wicket(s) of one plot.
    cut: polygon the fence does not cross (roads, buildings, door steps, garage doors); near: _Near of existing fences
    (runs next to and parallel with one are not built); garages: outbuilding polygons of the plot; garage_doors:
    [(door centre, outward normal, garage polygon)] - the gate lines up with a garage door that faces the street.
    gate_s: forced position of the gate centre along the front edge (m from its start; region_plan moves a gate that
    has no way to the carriageway); no_gate: wicket only.
    Returns dict(runs=[dict(style, h, a, b, n, front)], gate=dict(m, n, t, w, kind)|None, wicket=dict|None,
    wickets=[dict], segs=[(a, b)])."""
    c, eu, ev = plot["frame"]
    front = plot["front"]
    bb = plot["bbox"]
    edges = _edges(plot["poly"])
    fr = [e for e in edges if float(e[4] @ front) > 0.7]
    out = {"runs": [], "gate": None, "wicket": None, "wickets": [], "segs": [], "garage": None, "garage_pt": None,
           "gate_s": None, "gate_range": None}
    gate_iv = {}
    ge = None
    ph = _post_half(plot["front_style"])
    gw = SLIDE_W_M if plot.get("gate_kind") == "slide" else GATE_W_M
    gslot, wslot = gw + 4 * ph, WICKET_W_M + 4 * ph
    if fr:
        ge = max(fr, key=lambda e: e[2])
        a, b, L, t, n = ge
        # driveway axis: between the house and the side fence on the drive side, in the plot frame
        side_ax = ev if abs(float(front @ eu)) > 0.5 else eu
        lo, hi = (bb[2], bb[3]) if side_ax is ev else (bb[0], bb[1])
        s_a, s_b = float((a - c) @ side_ax), float((b - c) @ side_ax)
        e_lo, e_hi = min(s_a, s_b), max(s_a, s_b)
        if plot["drive_side"] == 0:
            ax = 0.5 * (e_lo + lo)
            ax = min(ax, lo - DRIVE_W_M / 2 - 0.3) if lo - e_lo > DRIVE_W_M + 0.8 else ax
        else:
            ax = 0.5 * (hi + e_hi)
            ax = max(ax, hi + DRIVE_W_M / 2 + 0.3) if e_hi - hi > DRIVE_W_M + 0.8 else ax
        sg = (ax - s_a) / (s_b - s_a) * L if abs(s_b - s_a) > 1e-6 else L / 2      # along the edge from a
        w_side = 1.0 if (plot["drive_side"] == 0) == (s_b > s_a) else -1.0             # wicket towards the house
        # a garage standing beside the house: the gate lines up with it (review 0107 P2-r7-b)
        # ADR 0124 (review 0114 P2-r8-b): the DOOR of the garage is the target, when it looks at the street; else its
        # centroid as before
        targets = [(dc, gp) for dc, dn, gp in garage_doors if float(dn @ front) > 0.5]
        targets += [(np.asarray(gp.centroid.coords[0]), gp) for gp in sorted(garages, key=lambda q: -q.area)
                    if not any(gp is q for _, q in targets)]
        for gc, gp in targets:
            s0 = float((gc - a) @ t)
            if gw / 2 + 0.5 <= s0 <= L - gw / 2 - 0.5:
                ray = LineString([a + t * s0, gc])
                if not ray.intersects(plot["foot"].difference(gp.buffer(0.3))):
                    sg = s0
                    out["garage"] = gp
                    out["garage_pt"] = gc
                    hs = float((np.asarray(plot["foot"].centroid.coords[0]) - a) @ t)
                    w_side = 1.0 if hs > s0 else -1.0
                    break
        if gate_s is not None:
            sg = float(gate_s)
        out["gate_s"], out["gate_range"] = sg, (gslot / 2 + 0.3, L - gslot / 2 - 0.3)

        def snap(g0, w):
            # onto the corner, unless the gate would then count as closed by the neighbour's fence that ends at that
            # corner (collinear street fronts: _Near.parallel within PARALLEL_SKIP_M of the gate's middle)
            g1 = _snap_corner(g0, w, L)
            if g1 != g0 and near is not None and any(near.parallel(a + t * (g1 + f * w), t) for f in (0.25, 0.5, 0.75)):
                return g0
            return g1
        if no_gate:                                          # no way to a carriageway (ADR 0124): a wicket only,
            if L >= wslot + 0.6:                             # in front of the house door when it is known
                st = plot.get("steps") or []
                tgt = float((min(st, key=lambda q: float(np.hypot(*(q["p"] - a))))["p"] - a) @ t) if st else sg
                pad = min(3.0, (L - wslot) / 2)              # clear of the corner (a neighbour's fence ends there)
                w0 = min(max(tgt - wslot / 2, pad), L - wslot - pad)
                gate_iv["wicket"] = (w0, w0 + wslot)
        elif len(plot["houses"]) >= TERRACE_MIN:             # terrace: a wicket in front of every house, no shared gate
            for k, hp in enumerate(plot["house_pts"]):
                w0 = float((hp - a) @ t) - wslot / 2
                if 0.3 <= w0 and w0 + wslot <= L - 0.3 and all(abs(w0 - x[0]) >= wslot + 1.0 for x in gate_iv.values()):
                    gate_iv[f"wicket{k}"] = (w0, w0 + wslot)
        elif plot["road_d"] is None:                         # no road in reach (review 0107 P2-r7-a): a wicket only
            if L >= wslot + 0.6:
                w0 = min(max(sg - wslot / 2, 0.3), L - wslot - 0.3)
                gate_iv["wicket"] = (w0, w0 + wslot)
        elif L >= gslot + wslot + 0.6:
            grp = gslot + wslot - 2 * ph                     # gate + wicket share the post between them
            g0 = sg - (gslot / 2 if w_side > 0 else gslot / 2 + wslot - 2 * ph)
            g0 = snap(min(max(g0, 0.3), L - grp - 0.3), grp)
            if w_side > 0:
                gate_iv["gate"], gate_iv["wicket"] = (g0, g0 + gslot), (g0 + gslot - 2 * ph, g0 + grp)
            else:
                gate_iv["wicket"], gate_iv["gate"] = (g0, g0 + wslot), (g0 + wslot - 2 * ph, g0 + grp)
        elif L >= gslot + 0.6:
            g0 = snap(min(max(sg - gslot / 2, 0.3), L - gslot - 0.3), gslot)
            gate_iv["gate"] = (g0, g0 + gslot)
        elif L >= wslot + 0.6:
            w0 = min(max(sg - wslot / 2, 0.3), L - wslot - 0.3)
            gate_iv["wicket"] = (w0, w0 + wslot)
        for kind, (s0, s1) in list(gate_iv.items()):
            m = a + t * 0.5 * (s0 + s1)
            seg = LineString([a + t * s0, a + t * s1])
            if (cut is not None and seg.intersects(cut)) or (near is not None and near.parallel(m, t)):
                del gate_iv[kind]
                continue
            d = {"m": m, "n": n, "t": t, "w": gw if kind == "gate" else WICKET_W_M, "ph": ph,
                 "kind": plot.get("gate_kind", "swing") if kind == "gate" else "wicket"}
            if kind in ("gate", "wicket"):
                out[kind] = d
            else:
                out["wickets"].append(d)
        if out["gate"] is None:
            out["garage"] = None
    for e in edges:
        a, b, L, t, n = e
        is_front = float(n @ front) > 0.7
        style = plot["front_style"] if is_front else plot["side_style"]
        h = plot["front_h"] if is_front else plot["side_h"]
        ivs = [(0.0, L)]
        if ge is not None and e is ge:
            for s0, s1 in sorted(gate_iv.values()):
                ivs = [x for i0, i1 in ivs for x in ((i0, min(i1, s0)), (max(i0, s1), i1)) if x[1] - x[0] > 0.3]
        for i0, i1 in ivs:
            line = LineString([a + t * i0, a + t * i1])
            # ADR 0281 K3a: the difference once (the getattr default computed it a second time on the whole-tile cut)
            dl = None
            if cut is not None:
                # The same edges recur during gate trials and the final layout.
                key = line.wkb
                dl = cut_cache.get(key) if cut_cache is not None else None
                if dl is None:
                    dl = line.difference(cut) if cut.intersects(line) else line
                    if cut_cache is not None:
                        cut_cache[key] = dl
            pieces = [line] if cut is None else [q for q in getattr(dl, "geoms", [dl])
                                                 if q.geom_type == "LineString" and q.length > 0.6]
            for q in pieces:
                p0, p1 = (np.asarray(x) for x in q.coords[:2])
                Lq = float(np.hypot(*(p1 - p0)))
                # keep the stretches that no existing fence already closes (sampled every 2.5 m)
                ns = max(1, int(math.ceil(Lq / 2.5)))
                keep = [near is None or not near.parallel(p0 + t * (Lq * (k + 0.5) / ns), t) for k in range(ns)]
                k = 0
                while k < ns:
                    if not keep[k]:
                        k += 1
                        continue
                    k1 = k
                    while k1 < ns and keep[k1]:
                        k1 += 1
                    q0, q1 = p0 + t * (Lq * k / ns), p0 + t * (Lq * k1 / ns)
                    if np.hypot(*(q1 - q0)) > 0.6:
                        out["runs"].append({"style": style, "h": h, "a": q0, "b": q1, "n": n, "front": is_front})
                        out["segs"].append((q0, q1))
                    k = k1
    # ADR 0132 (review 0124 P1-d, `r16_drive_3`: a lone panel of the side fence stood at an angle beside the gate, the
    # rest of that edge being closed by the neighbour's fence): a stretch shorter than STUB_M that joins nothing at one
    # of its ends - no other run, no gate post, no wall / road edge that cut it, no existing fence - is not built.
    # M30 (`r16_drive_3` still showed a ~30 deg free-standing panel behind the gate wing, built by the plot on the other
    # side of the shared zigzag edge): a stretch shorter than STUB_M whose direction deviates from BOTH frame axes
    # (front and side) by more than SKEW_DROP_DEG is a clipped-corner tooth of the plot polygon, not a fence line - it is
    # not built even when both its ends join other runs. Longer skewed runs follow a real boundary (a road clearance
    # line) and stay; aligned front stretches stay closed up to the corner as before.
    side_ax = ev if abs(float(front @ eu)) > 0.5 else eu

    def _diag_deg(r):
        # deviation of the run direction from the NEAREST frame axis (front edge direction or side edge direction)
        t = (r["b"] - r["a"]) / max(float(np.hypot(*(r["b"] - r["a"]))), 1e-9)
        return float(np.degrees(np.arccos(np.clip(max(abs(float(t @ front)), abs(float(t @ side_ax))), 0.0, 1.0))))

    posts = [g["m"] + g["t"] * (sx * (g["w"] / 2 + 2 * g["ph"])) for g in
             ([out["gate"]] if out["gate"] is not None else []) + ([out["wicket"]] if out["wicket"] is not None else []) + out["wickets"]
             for sx in (-1.0, 1.0)]
    teeth = []
    while True:
        drop = None
        for i, r in enumerate(out["runs"]):
            if np.hypot(*(r["b"] - r["a"])) >= STUB_M:
                continue
            if _diag_deg(r) > SKEW_DROP_DEG:                                # a clipped-corner tooth: no panel at an angle,
                if not any(np.hypot(*(e - q)) < 0.9 for e in (r["a"], r["b"]) for q in posts):   # unless it starts on a gate post
                    drop = i
                    teeth.append(r)
                    break
            if r["front"]:                                                  # the street front stays closed up to its corner
                continue
            for e in (r["a"], r["b"]):
                joined = any(np.hypot(*(e - q)) < 0.7 for j, o in enumerate(out["runs"]) if j != i for q in (o["a"], o["b"]))                     or any(np.hypot(*(e - q)) < 0.9 for q in posts)                     or (cut is not None and cut.distance(Point(*e)) < 0.8)                     or (near is not None and near.touches(e))
                if not joined:
                    drop = i
                    break
            if drop is not None:
                break
        if drop is None:
            break
        del out["runs"][drop]
        out["stubs_dropped"] = out.get("stubs_dropped", 0) + 1
    # ADR 0159 (review of M30 / PR #38): dropping a tooth that joined a run at both ends left a hole in the fence line
    # (the V of r16_drive_3: 1.14 m + 0.76 m; a 45 deg tooth: 2 m). The teeth that touch are chained and the chain is
    # closed by its chord when the chord lies along a frame axis and both its ends meet a run that is still built -
    # the fence line runs straight across the clipped corner instead of zigzagging or opening.
    while teeth:
        chain = [teeth.pop()]
        grew = True
        while grew:
            grew = False
            for r in list(teeth):
                if any(np.hypot(*(e - q)) < 0.1 for e in (r["a"], r["b"]) for o in chain for q in (o["a"], o["b"])):
                    chain.append(r)
                    teeth[:] = [x for x in teeth if x is not r]
                    grew = True
        pts = [e for r in chain for e in (r["a"], r["b"])]
        ends = [e for e in pts if sum(1 for q in pts if np.hypot(*(e - q)) < 0.1) == 1]
        if len(ends) != 2:
            continue
        a, b = ends
        L = float(np.hypot(*(b - a)))
        if not 0.6 < L <= 2 * STUB_M:
            continue
        chord = {"style": chain[0]["style"], "h": chain[0]["h"], "a": a, "b": b, "n": chain[0]["n"], "front": chain[0]["front"]}
        if _diag_deg(chord) > SKEW_DROP_DEG:
            continue
        if all(any(np.hypot(*(e - q)) < 0.7 for o in out["runs"] for q in (o["a"], o["b"])) for e in (a, b)):
            t = (b - a) / L
            nn = np.array([-t[1], t[0]])
            chord["n"] = nn if float(nn @ chain[0]["n"]) >= 0 else -nn
            out["runs"].append(chord)
            out["teeth_bridged"] = out.get("teeth_bridged", 0) + 1
    out["segs"] = [(r["a"], r["b"]) for r in out["runs"]]
    return out


# ------------------------------------------------------------------------------------------------- road access
def door_zones(blds, roads_poly):
    """Where the buildings of a plot open (ADR 0124, review 0114 P1-r8-c / P2-r8-b), by the SAME rules as
    buildings_mesh (main facade = the edge nearest a road; house door in the middle bay; shed garage doors):
    steps {house id: dict(zone polygon of the door steps, p door centre on the wall, n outward normal, front)},
    doors [(garage door centre on the wall, outward normal, garage polygon, door zone polygon)]."""
    from . import buildings_mesh as BM
    steps, doors = {}, []
    for b in blds:
        if b["typ"] not in ("house", "shed"):
            continue
        poly = b["poly"]
        edges = BM.ring_edges(poly.exterior)
        if not edges:
            continue
        dist = [roads_poly.distance(Point(*(0.5 * (a + c)))) for a, c in edges]
        ei = int(np.argmin(dist))
        a, c = edges[ei]
        L = float(np.hypot(*(c - a)))
        if L < 0.05:
            continue
        d = (c - a) / L
        nout = np.array([d[1], -d[0]])
        if b["typ"] == "house":
            n = min(int((L - 1.0) // 2.7), 3)
            if n == 0 and L > 2.6:
                n = 1
            if n < 1:
                continue
            p0 = a + d * ((L - (n - 1) * 2.7) / 2 + (n // 2) * 2.7)
            w, dep = STEP_ZONE_M
            zone = Polygon([p0 - d * w / 2 - nout * 0.1, p0 + d * w / 2 - nout * 0.1, p0 + d * w / 2 + nout * dep, p0 - d * w / 2 + nout * dep])
            steps[b["id"]] = {"zone": zone, "p": p0, "n": nout, "front": p0 + nout * dep}
        elif L > 3.2 and hfloat(f"{b['id']}:{ei}", "gar") < 0.6:
            n = max(1, min(4, int(L // 3.2)))
            for i in range(n):
                p0 = a + d * ((i + 0.5) * L / n)
                zone = Polygon([p0 - d * 1.35 - nout * 0.1, p0 + d * 1.35 - nout * 0.1, p0 + d * 1.35 + nout * GARAGE_ZONE_M, p0 - d * 1.35 + nout * GARAGE_ZONE_M])
                doors.append((p0, nout, poly, zone))
    return steps, doors


# axis-driveway-s24 (critic build #10 pkt 7: "zjazd jako plaska biala smuga"): a gate in a fence set back 8-14 m from a
# rural road and oblique to it (knyszyn-w DK65 Obozowa: 41 deg) sent the driveway along the gate normal diagonally over
# the shoulder and the ditch for up to 14 m, while the ditch was filled (culvert, apply_drops) over only +-(w/2 + 0.4 m)
# at the point where the diagonal met the asphalt: the paving was draped into the unfilled ditch and over its slopes
# (a crumpled wedge). A driveway crosses a roadside ditch square to the road on a culvert: beyond this angle from the
# road normal the crossing leaves the gate ray where it enters the road footprint and runs perpendicular to the
# carriageway edge, and the ditch is filled at THAT station. WORKING_VALUE.
CROSS_OBLIQUE_DEG = 12.0


def _perpendicular_crossing(c, side, i, m, n, w, d_cw):
    """(s, pe, q): station, footprint entry of the gate ray and the carriageway-edge point square to the road of the
    crossing of an oblique gate on a rural side; None for a gate square to the road or one whose crossing would not
    fit on the chain."""
    from roads import network as NW
    s0, _ = c.line.project(m + n * d_cw)
    t_, nl = c.line.frame(s0)
    sgn = 1.0 if side == "L" else -1.0
    out = nl * sgn                                          # from the axis towards this side
    if abs(float(n @ -out)) >= math.cos(math.radians(CROSS_OBLIQUE_DEG)):
        return None
    d = c.side[side]
    prof = NW.side_profile(int(d["kind"][i]), float(d["h"][i]), float(d["w"][i]), float(d["depth"][i]), int(d["mat"][i]))
    edge = float(c.hw_at(s0)) + float(prof[-1][2])
    t_e = None
    for t in np.arange(0.0, d_cw + 1e-6, 0.25):
        s_t, lat_t = c.line.project(m + n * t)
        if lat_t * sgn > 0 and abs(lat_t) <= edge:
            t_e = t
            break
    if t_e is None:
        return None
    pe = m + n * t_e
    s_e, _ = c.line.project(pe)
    half = w / 2 + 0.4 + DROP_RAMP_M
    if not (c.t_a + half < s_e < c.length - c.t_b - half):
        return None
    q = np.asarray(c.line.offset_point(s_e, sgn * float(c.hw_at(s_e))), float)
    return float(s_e), pe, q


class _GateChains:
    def __init__(self, net):
        self.chains = [c for c in net.chains if not c.meta.get("absorbed") and c.line is not None]
        self.tree = shapely.STRtree([LineString(c.line.p) for c in self.chains])

    def nearby(self, q):
        point = Point(*q)
        # Preserve network order for equal edge distances.
        for i in sorted(self.tree.query(point.buffer(25.0))):
            if point.distance(self.tree.geometries[i]) <= 25.0:
                yield self.chains[i]


def gate_access(m, n, w, net, carriage, block=None, chain_index=None):
    """Way from a gate (centre m, outward normal n, opening w) to the carriageway. Returns (acc, drop):
    acc = None when no carriageway lies within DROP_REACH_M straight ahead or the way crosses `block` (buildings);
    else dict(q, d_cw, chain, side, s, kind, walk, ok). ok = the kerb there can be lowered (the gate faces a chain, not
    a junction patch or a chain end) or there is none (flush edge). drop: the kerb drop for apply_drops, or None."""
    from roads import network as NW
    hit = LineString([m + n * 0.2, m + n * DROP_REACH_M]).intersection(carriage)
    if hit.is_empty:
        return None, None
    d_cw = float(Point(*m).distance(hit))
    q = m + n * d_cw
    if block is not None and d_cw > 0.8 and LineString([m + n * 0.3, q]).buffer(w / 2 - 0.2, cap_style="flat").intersects(block):
        return None, None
    best = None
    for c in (chain_index or _GateChains(net)).nearby(q):
        s, lat = c.line.project(q + n * 0.3)
        half = w / 2 + 0.4 + DROP_RAMP_M
        if not (c.t_a + half < s < c.length - c.t_b - half):          # the whole drop with its ramps lies on the chain
            continue
        i = int(c.idx(s))
        if c.bridge is not None and bool(c.bridge[i]):
            continue
        d_edge = abs(abs(lat) - 0.3 - float(c.hw_at(s)))
        if best is None or d_edge < best[0]:
            best = (d_edge, c, s, "L" if lat > 0 else "R", i)
    acc = {"q": q, "d_cw": d_cw, "chain": None, "walk": None, "kind": None, "ok": False, "kerbed": False}
    drop = None
    if best is not None and best[0] < 1.2:
        _, c, s, side, i = best
        d = c.side[side]
        kind, mat = int(d["kind"][i]), int(d["mat"][i])
        acc.update(chain=c.id, side=side, s=float(s), kind=kind, walk=NW.walk_mat(mat), ok=True,
                   kerbed=kind == NW.URBAN and mat != NW.MAT_FLUSH_ROAD)
        if kind == NW.RURAL:
            cross = _perpendicular_crossing(c, side, i, m, n, w, d_cw)
            if cross is not None:
                s, acc["cross"], acc["q"] = cross[0], (cross[1], cross[2]), cross[2]
                acc["s"] = float(s)
        if kind in (NW.URBAN, NW.RURAL) and mat != NW.MAT_FLUSH_ROAD:
            drop = {"chain": c.id, "side": side, "s": float(s), "half": w / 2 + 0.4}
    return acc, drop


def plan_access(plots, net, carriage, relayout=None, block=None, chain_index=None):
    """Where the driveway of each plot meets the carriageway: plot['access'] = dict(q, d_cw, chain, side, s, walk, ok)
    and the list of kerb drops for apply_drops. net: roads network (chains with side profiles), carriage: polygon of
    the carriageway surfaces.
    ADR 0124 (review 0114 P1-r8-a; ADR 0114 left 7 gates at full-height kerbs opposite junction patches and 13 with no
    way to the carriageway): a gate is kept only where its driveway reaches a carriageway edge whose kerb can be
    lowered. Otherwise relayout(plot, gate_s) moves it along the front edge in steps of 0.75 m (nearest first), and
    when no place works relayout(plot, None) rebuilds the front with a wicket only."""
    drops = []
    shapely.prepare(carriage)
    chain_index = chain_index or _GateChains(net)
    stats = {"moved": 0, "removed": 0, "removed_no_carriageway": 0, "removed_junction": 0}
    for plot in plots:
        plot["access"] = None
        g = plot["lay"]["gate"]
        if g is None:
            continue
        acc, drop = gate_access(g["m"], g["n"], g["w"], net, carriage, block, chain_index)
        if (acc is None or not acc["ok"]) and relayout is not None:
            first = acc
            lay0 = plot["lay"]
            lo, hi = lay0["gate_range"]
            s0 = lay0["gate_s"]
            found = False
            if hi > lo:
                steps = sorted({round(min(max(s0 + sg * k * 0.75, lo), hi), 2) for k in range(1, 40) for sg in (-1, 1)},
                               key=lambda x: (abs(x - s0), x))
                for sx in steps:
                    lay = relayout(plot, sx)
                    g2 = lay["gate"]
                    if g2 is None:
                        continue
                    acc2, drop2 = gate_access(g2["m"], g2["n"], g2["w"], net, carriage, block, chain_index)
                    if acc2 is not None and acc2["ok"]:
                        plot["lay"], acc, drop, found = lay, acc2, drop2, True
                        stats["moved"] += 1
                        break
            if not found:
                plot["lay"] = relayout(plot, None)
                stats["removed"] += 1
                stats["removed_no_carriageway" if first is None else "removed_junction"] += 1
                continue
        if acc is None or not acc["ok"]:
            continue
        if drop is not None:
            drop["plot"] = plot["id"]
            drops.append(drop)
        plot["access"] = acc
    return drops, stats


def apply_house_kerbs(net, plots):
    """ADR 0124 (review 0114 'krawędź ulicy': a tall road kerb stood along every house street; refs P08 / P13 / P24
    show 8-12 cm): the kerbs of the chains the house driveways open onto are HOUSE_KERB_M high. Only two-lane
    carriageways (half width <= HOUSE_KERB_HW_M) with at least two plots on them; the last 4 m before a junction
    patch keep the standard height (the patch kerbs are meshed at it). Edits chain.side[..]['h'] in place, before
    apply_drops. Returns {chain id: metres lowered}."""
    from roads import network as NW
    cnt = {}
    for p in plots:
        a = p.get("access")
        if a and a.get("chain"):
            cnt[a["chain"]] = cnt.get(a["chain"], 0) + 1
    out = {}
    for c in net.chains:
        if cnt.get(c.id, 0) < 2 or c.line is None or c.roundabout:
            continue
        if float(np.max(c.hw)) > HOUSE_KERB_HW_M:
            continue
        s = np.asarray(c.line.s)
        k = np.clip(np.minimum(s - c.t_a, c.length - c.t_b - s) / 4.0, 0.0, 1.0)      # 0 at the patches, 1 from 4 m on
        m_tot = 0.0
        for side in ("L", "R"):
            d = c.side[side]
            h = np.asarray(d["h"], float).copy()
            sel = (np.asarray(d["kind"]) == NW.URBAN) & (np.asarray(d["mat"]) != NW.MAT_FLUSH_ROAD) & (h > HOUSE_KERB_M) & (h < 0.2)
            if c.bridge is not None:
                sel &= ~np.asarray(c.bridge, bool)
            h[sel] = h[sel] + (HOUSE_KERB_M - h[sel]) * k[sel]
            d["h"] = h
            if len(s) > 1:
                m_tot += float(sel.sum()) * float(np.median(np.diff(s)))
        if m_tot > 0:
            out[c.id] = round(m_tot, 1)
    return out


def apply_drops(net, drops):
    """Lower the kerb (and with it the footway / verge behind: the profile hangs on the kerb height) over each driveway;
    fill the rural ditch and mark the shoulder ramp. Edits chain.side before the ribbons are meshed
    (roads.pipeline.build(side_edit=...)). Returns the number of drops applied."""
    from roads import network as NW
    from roads import standards as S
    chains = {c.id: c for c in net.chains}
    done = 0
    for dr in drops:
        c = chains.get(dr["chain"])
        if c is None:
            continue
        d = c.side[dr["side"]]
        s = np.asarray(c.line.s)
        # ADR 0237: a drop may carry its own kerb height `h` and ramp length `ramp` (pedestrian crossings:
        # streetscape.pavements.crossing_drops); `kerb_only` = a street kerb only, no ditch fill, no bridge cap
        driveway = dr.get("plot") is not None
        h_drop = float(dr.get("h", DRIVEWAY_KERB_H_M if driveway else DROP_H_M))
        ramp = float(dr.get("ramp", DROP_RAMP_M))
        k = np.clip((np.abs(s - dr["s"]) - dr["half"]) / ramp, 0.0, 1.0)      # 0 on the driveway, 1 outside
        sel = k < 1.0
        if not sel.any():
            continue
        kind = np.asarray(d["kind"])
        h = np.asarray(d["h"], float)
        urban = sel & (kind == NW.URBAN) & (np.asarray(d["mat"]) != NW.MAT_FLUSH_ROAD) & (h > h_drop)
        if dr.get("kerb_only"):
            urban &= np.asarray(d["mat"]) != KERB_ONLY_SKIP_MAT
        h[urban] = np.minimum(h[urban], h_drop + (h[urban] - h_drop) * k[urban])
        rural = sel & (kind == NW.RURAL) & (not dr.get("kerb_only"))
        he = np.where((h > 0.05) & (h < 1.5), h, S.DITCH_DEPTH)
        h[rural] = np.minimum(he[rural], DITCH_FILL_M + (he[rural] - DITCH_FILL_M) * k[rural])
        if driveway and (urban.any() or rural.any()):
            d.setdefault("driveway_ramps", []).append((float(dr["s"]), float(dr["half"]), ramp))
        d["h"] = h
        done += int(bool(urban.any() or rural.any()))
    return done


def region_plan(blds, roads_poly, carriage, yards, src, origin, bpoly, net=None, seed=""):
    """Plan every plot of the region once (pass 1 of build_world; the streetscape stage reuses it). blds:
    buildings_mesh.load() list, yards: polygons of paved yards, src: streetscape sources (OSM / BDOT barriers).
    Returns dict(plots=[... with 'lay' and 'access'], drops=[...])."""
    houses = [{"id": b["id"], "poly": b["poly"], "props": b.get("props") or {}, "ovr": b.get("ovr") or {}} for b in blds
              if b["typ"] == "house"]
    obstacles = [b["poly"] for b in blds if b["typ"] != "house" and b["poly"].area >= BIG_BUILDING_M2]
    obstacles += [p for p in yards if p.area > 20.0]
    small = [b["poly"] for b in blds if b["typ"] != "house" and b["poly"].area < BIG_BUILDING_M2]
    barriers = []
    for f in src["osm"]["ways"]:
        if f["tags"].get("barrier") in ("fence", "yes", "wall", "retaining_wall", "hedge"):
            barriers.append(LineString(np.asarray(f["geometry"]["coordinates"], float)[:, :2] - np.asarray(origin)[:2]))
    for layer in ("OT_BUUO_L", "OT_OIKM_L"):
        for f in src["bdot10k"].get(layer, []):
            g = f["geometry"]
            for cs in ([g["coordinates"]] if g["type"] == "LineString" else g["coordinates"] if g["type"] == "MultiLineString" else []):
                barriers.append(LineString(np.asarray(cs, float)[:, :2] - np.asarray(origin)[:2]))
    plots = plan(houses, roads_poly, obstacles, barriers, seed)
    steps, gdoors = door_zones(blds, roads_poly)
    # ADR 0124 (review 0114 P1-r8-c "schody przed płotem", P2-r8-b "płot przecina bramę garażu"): no fence crosses
    # the door steps of a house or the clear depth in front of a garage door
    zones = [z["zone"] for z in steps.values()] + [d[3] for d in gdoors]
    cut = shapely.unary_union([roads_poly.buffer(0.3), bpoly.buffer(0.3)] + [z.buffer(0.15) for z in zones])
    shapely.prepare(cut)
    cut_cache = {}
    near0 = [sg for b in barriers for sg in _segments(b)]

    def lay_all(overrides):
        near = _Near()
        near.add(near0)
        for plot in plots:
            o = overrides.get(plot["id"], {})
            plot["lay"] = layout(plot, cut, near, plot["garages"], gate_s=o.get("gate_s"), no_gate=o.get("no_gate", False),
                                 garage_doors=plot["garage_doors"], cut_cache=cut_cache)
            near.add(plot["lay"]["segs"])
    centres = shapely.STRtree([q.centroid for q in small])
    for plot in plots:
        plot["garages"] = [small[i] for i in sorted(centres.query(plot["poly"], predicate="contains"))]
        plot["garage_doors"] = [(dc, dn, gp) for dc, dn, gp, _ in gdoors if any(gp is q for q in plot["garages"])]
        plot["steps"] = [steps[h] for h in plot["houses"] if h in steps]
        plot["door_zones"] = [z["zone"] for z in plot["steps"]] + [d[3] for d in gdoors if any(d[2] is q for q in plot["garages"])]
        plot["garage_zones"] = [(d[0], d[1], d[3]) for d in gdoors if any(d[2] is q for q in plot["garages"])]
        plot["access"] = None
    lay_all({})
    drops, astats = [], {}
    if net is not None:
        ovr = {}

        def relayout(plot, gate_s):
            # one plot alone (the neighbours' fences as planned): good enough to test a gate position
            near = _Near()
            near.add(near0)
            if gate_s is None:
                ovr[plot["id"]] = {"no_gate": True}
                return layout(plot, cut, near, plot["garages"], no_gate=True, garage_doors=plot["garage_doors"], cut_cache=cut_cache)
            ovr[plot["id"]] = {"gate_s": gate_s}
            return layout(plot, cut, near, plot["garages"], gate_s=gate_s, garage_doors=plot["garage_doors"], cut_cache=cut_cache)
        shapely.prepare(bpoly)
        chain_index = _GateChains(net)
        drops, astats = plan_access(plots, net, carriage, relayout, block=bpoly, chain_index=chain_index)
        lay_all(ovr)                                         # final fences with every moved / removed gate in place
        drops = []
        for p in plots:                                      # the access of the final layout (a neighbour's fence may
            p["access"] = None                               # have closed a gate the single-plot test accepted)
            g = p["lay"]["gate"]
            if g is None:
                continue
            acc, drop = gate_access(g["m"], g["n"], g["w"], net, carriage, bpoly, chain_index)
            if acc is not None and acc["ok"]:
                p["access"] = acc
                if drop is not None:
                    drop["plot"] = p["id"]
                    drops.append(drop)
        bad = [p for p in plots if p["lay"]["gate"] is not None and p["access"] is None]
        if bad:                                              # rare: drop those gates too
            for p in bad:
                ovr[p["id"]] = {"no_gate": True}
            lay_all(ovr)
            astats["removed"] += len(bad)
            astats["removed_after_relayout"] = len(bad)
            for p in bad:
                p["access"] = None
            gone = {p["id"] for p in bad}
            drops = [d for d in drops if d["plot"] not in gone]
    return {"plots": plots, "drops": drops, "roads_poly": roads_poly, "carriage": carriage, "access_stats": astats, "bpoly": bpoly}


# ------------------------------------------------------------------------------------------------- ground
def _drive_axis(plot):
    """Centre line of the driveway inside the plot (gate -> beside the house / the garage door)."""
    lay = plot["lay"]
    g = lay["gate"]
    m, n = g["m"], g["n"]
    if lay.get("garage") is not None:
        gp = lay["garage"]
        end = lay.get("garage_pt")
        if end is None:
            end = np.asarray(shapely.ops.nearest_points(gp, Point(*m))[0].coords[0])
        return LineString([m + n * 0.3, end])
    c, eu, ev = plot["frame"]
    bb = plot["bbox"]
    front = plot["front"]
    depth_in = float(max((bb[1] - bb[0]) if abs(float(front @ eu)) > 0.5 else (bb[3] - bb[2]), 4.0))
    d_front = float(Point(*m).distance(plot["foot"]))
    L_in = min(d_front + min(depth_in, 7.0) + 0.5, 40.0)
    return LineString([m + n * 0.3, m - n * L_in])


def paved_items(rp, roads_poly, bpoly, paved):
    """Ground of the plots as paved-area items (streetscape.paved: draped on the smoothed ground, flush with the road
    edge, terrain conformed under them): driveway + garage aprons + path to the door (`yard_paving`) and the mown
    lawn (`plot_lawn`). Fills plot['drive'] / plot['path'] / plot['lawn'] (polygons, may be None).
    ADR 0124: the hard surfaces of one plot are ONE union (driveway, apron, garage apron, path share their vertices -
    review 0114 P1-r8-b), the lawn is the plot minus that union; the path leads to the door steps, not to the wall."""
    import shapely.ops                                       # noqa: F401  (nearest_points in _drive_axis)
    obstacles = shapely.unary_union([bpoly] + [p["poly"] for p in paved])
    taken = shapely.unary_union([roads_poly.buffer(0.02), obstacles])
    out = []
    plots = rp["plots"]
    neighbours = shapely.STRtree([p["poly"] for p in plots])
    others = {}
    garage_clearance = None
    for i, plot in enumerate(plots):
        poly = plot["poly"]
        nearby = sorted(neighbours.query(poly.envelope.buffer(30.0)))
        others[i] = shapely.unary_union([plots[j]["poly"] for j in nearby
                                         if j != i and plots[j]["poly"].distance(poly) < 30.0] or [Polygon()])
    for i, plot in enumerate(plots):
        lay = plot["lay"]
        hard, paths = [], []
        plot["approaches"] = []
        plot["approach_surfaces"] = []
        plot["drive"] = plot["path"] = plot["lawn"] = None
        inner = plot["poly"].buffer(-0.25)
        if lay["gate"] is not None:
            g = lay["gate"]
            ax = _drive_axis(plot)
            drive = ax.buffer(DRIVE_W_M / 2, cap_style="flat", join_style="mitre").intersection(inner.union(
                LineString([g["m"] - g["n"] * 0.5, g["m"] + g["n"] * 0.5]).buffer(g["w"] / 2, cap_style="flat")))
            if plot.get("access") is not None:
                d_out = plot["access"]["d_cw"] + 0.5
            else:                                            # no carriageway in reach: out to the road footprint (a yard, a path)
                hit = LineString([g["m"], g["m"] + g["n"] * 8.0]).intersection(roads_poly)
                d_out = float(Point(*g["m"]).distance(hit)) + 0.3 if not hit.is_empty else 0.6
            apron = LineString([g["m"] - g["n"] * 0.3, g["m"] + g["n"] * d_out]).buffer(g["w"] / 2, cap_style="flat")
            # ADR 0132 (review 0124 P2-e "zroznicowanie wieku dzialek": every driveway was a new block-paved slab):
            # on older plots without a garage the driveway is two wheel tracks with grass between them (refs P10, P20 -
            # the same paving material, so no extra draw); the apron outside the gate stays a full slab
            if lay.get("garage") is None and hfloat(plot["key"], "tracks") < TRACKS_SHARE[plot["age"]]:
                e_ = np.asarray(ax.coords[-1])
                d_ = (e_ - g["m"]) / max(float(np.hypot(*(e_ - g["m"]))), 1e-6)
                mid = LineString([g["m"] + d_ * 1.0, e_ + d_ * 1.5]).buffer(TRACK_GAP_M / 2, cap_style="flat")
                drive = ax.buffer(TRACK_GAP_M / 2 + TRACK_W_M, cap_style="flat", join_style="mitre").intersection(inner.union(
                    LineString([g["m"] - g["n"] * 0.5, g["m"] + g["n"] * 0.5]).buffer(g["w"] / 2, cap_style="flat"))).difference(mid)
                plot["tracks"] = True
            plot["drive"] = shapely.unary_union([drive, apron]).buffer(0.01).difference(others[i])
            hard.append(plot["drive"])
        # paved depth in front of every garage door (review 0114 P2-r8-b: the garage opened onto the lawn)
        for dc, dn, zone in plot.get("garage_zones", ()):
            if garage_clearance is None:
                garage_clearance = roads_poly.buffer(1.5)
            z = zone.intersection(plot["poly"].union(zone.intersection(garage_clearance))).difference(others[i])
            if not z.is_empty and z.area > 2.0:
                hard.append(z)
                if plot["drive"] is None:
                    plot["drive"] = z
        for wk in ([lay["wicket"]] if lay["wicket"] is not None else []) + lay["wickets"]:
            m, n = wk["m"], wk["n"]
            hit = LineString([m, m - n * 45.0]).intersection(plot["foot"])
            d_in = float(Point(*m).distance(hit)) if not hit.is_empty else 0.0
            hit = LineString([m, m + n * 6.0]).intersection(roads_poly)
            d_out = float(Point(*m).distance(hit)) + 0.3 if not hit.is_empty else 0.0
            if d_in < 0.5 and d_out < 0.5:
                continue
            line = LineString([m - n * max(d_in, 0.3), m + n * max(d_out, 0.3)])
            steps = plot.get("steps") or []
            if steps:                                        # to the foot of the nearest door steps, round a corner if needed
                st = min(steps, key=lambda q: float(np.hypot(*(q["front"] - m))))
                turn = m - n * min(max(float((m - st["front"]) @ n), 0.8), 60.0)
                cand = LineString([m + n * max(d_out, 0.3), turn, st["front"], st["p"]])
                body = shapely.unary_union(plot["house_polys"]).buffer(-0.15)
                if not cand.intersects(body) and float(n @ st["n"]) > -0.2:
                    # Overshoot inside the wall like the door zone. Cut back after _polys.
                    line = LineString([*cand.coords, st["p"] - st["n"] * 0.1])
                    plot["approaches"].append((st, cand))
            path = line.buffer(PATH_W_M / 2, cap_style="flat", join_style="mitre", mitre_limit=2.0).difference(others[i])
            paths.append(path.difference(plot["foot"]))
            hard.append(path)
        plot["path"] = shapely.unary_union(paths) if paths else None
        plot["hard"] = shapely.unary_union(hard).buffer(0.03).buffer(-0.03) if hard else Polygon()
    for plot in plots:
        hard_u = plot["hard"]
        acc = plot.get("access") or {}
        join_road = _paved_footway(acc) and not _contrast_crossing(plot, acc, rp.get("driveway_paving_color"))
        if plot["approaches"]:
            # Clean before both cuts: rounding afterwards pulls the path off the sill and sidewalk.
            drives = [q for p in _polys(hard_u, 1.0)
                      for q in shapely.get_parts(p.difference(obstacles).difference(roads_poly))
                      if q.geom_type == "Polygon" and q.area > 1.0]
        elif join_road:
            # Clean the apron before cutting it, so the sidewalk edge survives rounding and simplification.
            drives = [q for p in _polys(hard_u.difference(obstacles), 1.0)
                      for q in shapely.get_parts(p.difference(roads_poly)) if q.geom_type == "Polygon" and q.area > 1.0]
        else:
            drives = _polys(hard_u.difference(taken), 1.0)
        for k, q in enumerate(drives):
            src = f"plot:{plot['id']}:drive{k}"
            approach = bool(plot["approaches"] and q.intersects(plot["path"]))
            if approach:
                plot["approach_surfaces"].append(src)
            out.append({"id": src, "poly": q, "mat": drive_mat(plot), "source": "plot", "parking": False,
                        "edging": False, "layer": GROUND_LAYER, "join_road": join_road or approach})
        lawn = plot["poly"].difference(taken).difference(hard_u.buffer(0.02))
        lawns = _polys(lawn, 6.0, simplify=0.12)
        plot["lawn"] = shapely.unary_union(lawns) if lawns else None
        for k, q in enumerate(lawns):
            out.append({"id": f"plot:{plot['id']}:lawn{k}", "poly": q, "mat": "plot_lawn", "source": "plot", "parking": False, "layer": GROUND_LAYER})
    return out


def _polys(g, min_area, simplify=0.05):
    g = g.buffer(-0.04).buffer(0.04)
    return [q for q in (p.simplify(simplify) for p in getattr(g, "geoms", [g]) if p.geom_type == "Polygon" and p.area > min_area)
            if q.geom_type == "Polygon" and not q.is_empty]


# ------------------------------------------------------------------------------------------------- geometry
def _fol(n, occ=1.0):
    """COLOR_0 of a foliage vertex: normal * 0.5 + 0.5 (generator axes), a = 1 (Kamion/World PlotKit). ADR 0132: the
    LENGTH of the normal is the plant's own occlusion (1 = lit skin, ~0.5 = foot / inside of a hedge or crown)."""
    n = np.asarray(n, float)
    n = n / max(float(np.linalg.norm(n)), 1e-9) * min(max(float(occ), 0.05), 1.0)
    return [n[0] * 0.5 + 0.5, n[1] * 0.5 + 0.5, n[2] * 0.5 + 0.5, 1.0]


class Kit:
    """Triangles of one plot in the `plot_kit` material. Quads / boxes get their own vertices (flat shading), ring
    shells share vertices (smooth). COLOR_0 (ADR 0124, shader Kamion/World PlotKit): hard surfaces a = 0 with
    rgb * 2 = albedo tint (`tint`, the plot's ageing), foliage a = 1 with rgb = normal."""

    def __init__(self, tint=(1.0, 1.0, 1.0)):
        self.V, self.UV, self.UV1, self.T, self.C = [], [], [], [], []
        self.L = []                 # per part: True = both chunk variants, False = High only, "only" = Low / Medium only
        self.low = True             # state for the parts added now (ADR 0132: the Low kit must not cost more than 0124)
        self.tag = "other"          # state: accounting class of the parts added now
        self.by, self.by_low = {}, {}
        self.tint = [min(max(float(c) * 0.5, 0.0), 1.0) for c in tint] + [0.0]
        self.uv1 = None             # optional (bright, 0.5 - hue) per-tree tint for TEXCOORD_1 (ADR 0352)

    def tris(self, V, UV, T, col=None, uv1=None):
        V = np.asarray(V, float).reshape(-1, 3)
        T = np.asarray(T, np.int64).reshape(-1, 3)
        self.V.append(V)
        self.UV.append(np.asarray(UV, float).reshape(-1, 2))
        u1 = self.uv1 if uv1 is None else uv1
        self.UV1.append(None if u1 is None else np.broadcast_to(np.asarray(u1, float), (len(V), 2)).copy())
        self.T.append(T)
        self.C.append(np.tile(self.tint, (len(V), 1)) if col is None else np.asarray(col, float).reshape(-1, 4))
        self.L.append(self.low)
        if self.low != "only":
            self.by[self.tag] = self.by.get(self.tag, 0) + len(T)
        if self.low is not False:
            self.by_low[self.tag] = self.by_low.get(self.tag, 0) + len(T)

    def quad(self, P, UV, col=None, uv1=None):
        self.tris(P, UV, [(0, 1, 2), (0, 2, 3)], col, uv1=uv1)

    def box(self, c, t, hx, hy, z0, z1, uv, top=True, sides=(0, 1, 2, 3), shift=(0.0, 0.0)):
        """Box centred on xy c, x axis along unit t, half sizes hx / hy, z0..z1; all vertices pinned to the texel uv
        (a swatch) unless uv is a callable (k, corner) -> uv for side k. shift: xy offset of the top (a leaning post)."""
        n = np.array([t[1], -t[0]])
        sh = np.asarray(shift, float)
        cs = [c - t * hx - n * hy, c + t * hx - n * hy, c + t * hx + n * hy, c - t * hx + n * hy]
        for k in sides:
            a, b = cs[(k + 1) % 4], cs[k]
            P = [[*a, z0], [*b, z0], [*(b + sh), z1], [*(a + sh), z1]]
            self.quad(P, [uv(k, j) for j in range(4)] if callable(uv) else [uv] * 4)
        if top:
            P = [[*(cs[0] + sh), z1], [*(cs[1] + sh), z1], [*(cs[2] + sh), z1], [*(cs[3] + sh), z1]]
            self.quad(P, [uv(4, j) for j in range(4)] if callable(uv) else [uv] * 4)

    def out(self, low=False):
        """(V, UV, T, C) of the plot; low=True: only the parts of the Low / Medium variant. None when empty."""
        idx = [i for i in range(len(self.V)) if (self.L[i] is not False if low else self.L[i] != "only")]
        if not idx:
            return None
        off = np.cumsum([0] + [len(self.V[i]) for i in idx[:-1]])
        return (np.concatenate([self.V[i] for i in idx]), np.concatenate([self.UV[i] for i in idx]),
                np.concatenate([self.T[i] + o for i, o in zip(idx, off)]), np.concatenate([self.C[i] for i in idx]))

    def out_uv1(self, low=False):
        """Per-vertex TEXCOORD_1 array for the variant when any part carries tree tint, else None."""
        idx = [i for i in range(len(self.V)) if (self.L[i] is not False if low else self.L[i] != "only")]
        if not idx or not any(self.UV1[i] is not None for i in idx):
            return None
        return np.concatenate([self.UV1[i] if self.UV1[i] is not None else np.tile([-1.0, 5.0], (len(self.V[i]), 1))
                               for i in idx])


def _brick_uv(u0, w, h):
    v0, v1 = PK.row("brick")
    dv = (v1 - v0) * min(h / PK.ROW_H_M["brick"], 1.0)

    def uv(k, j):
        if k == 4:
            return PK.SWATCH["concrete"]
        uu = u0 + k * 0.41 / PK.KIT_M
        return [(uu, v0), (uu + w / PK.KIT_M, v0), (uu + w / PK.KIT_M, v0 + dv), (uu, v0 + dv)][j]
    return uv


def brick_post(kit, p, t, z, h, key):
    """Brick post 0.38 m square with a concrete cap."""
    u0 = int(hfloat(key, "bu") * 20) * (PK.KIT_M / 39) / PK.KIT_M * 2
    kit.box(p, t, 0.19, 0.19, z - 0.12, z + h, _brick_uv(u0, 0.38, h + 0.12), top=False)
    kit.box(p, t, 0.23, 0.23, z + h, z + h + 0.07, PK.SWATCH["concrete"])


def stone_post(kit, p, t, z, h, key):
    """Fieldstone / split-block masonry post 0.38 m square with a concrete cap (ADR 0348, reuses `concrete` row)."""
    v0, v1 = PK.row("concrete")
    dv = (v1 - v0) * min((h + 0.12) / PK.ROW_H_M["concrete"], 1.0)
    u0, u1 = PK.uspan("concrete", 0.2 + 1.5 * hfloat(key, "su"), 0.58 + 1.5 * hfloat(key, "su"))

    def uv(k, j):
        if k == 4:
            return PK.SWATCH["concrete"]
        return [(u0, v0), (u1, v0), (u1, v0 + dv), (u0, v0 + dv)][j]

    keep = kit.tint
    kit.tint = [min(2.0 * keep[i] * _STONE_MASONRY_TINT[i], 2.0) * 0.5 for i in range(3)] + [0.0]
    kit.box(p, t, 0.19, 0.19, z - 0.12, z + h, uv, top=False)
    kit.tint = keep
    kit.box(p, t, 0.23, 0.23, z + h, z + h + 0.07, PK.SWATCH["concrete"])


# weathering-s24 (critic s24 wave 11: "szare bloczkowe ogrodzenia z jedną fakturą", tykocin route-s1441 x~1100-1650):
# opt-in per region (`kind: facade_rules`, `block_fence_variants: true`; stage.plan_plots -> rp["fence_variants"]).
# Every plot whose fence is a block (`concrete`) or rendered (`wall`) fence draws one variant (+0 draws: the same atlas,
# COLOR_0 tint): split-face block (the `concrete` row) / smooth block wall (the `wall` row), with or without a 3D
# coping cap and block pilasters, in one of the block colours of Polish garden fences (grey, warm grey, sand, graphite,
# brownish). Shares and linear multipliers of the grey rows WORKING_VALUE (no survey; refs Data/raw/refs/posesje).
BLOCK_VARIANT_STYLES = ("concrete", "wall")
BLOCK_VARIANTS = [  # (name, smooth wall row, coping cap, pilasters, weight)
    ("split", False, False, False, 0.30),
    ("split_cap", False, True, True, 0.30),
    ("smooth", True, False, False, 0.20),
    ("smooth_cap", True, True, True, 0.20),
]
BLOCK_TINTS = [((1.00, 1.00, 1.00), 0.26), ((1.10, 1.03, 0.90), 0.24), ((1.24, 1.10, 0.84), 0.20),
               ((0.60, 0.62, 0.66), 0.18), ((1.02, 0.84, 0.70), 0.12)]
BLOCK_CAP_TINTS = [(0.55, 0.56, 0.60), (1.0, 1.0, 1.0), (0.80, 0.70, 0.62)]   # graphite / concrete / brown cap
BLOCK_CAP = (0.06, 0.035, 0.14)           # coping cap: thickness, overhang past the run end, half depth, m
BLOCK_PIL_HW = 0.15                       # block pilaster half width, m (0.30 x 0.30 block post)


def block_variant(key):
    """Deterministic block-fence variant of one plot (weathering-s24): dict(name, smooth, cap, pil, tint, cap_tint)."""
    name, smooth, cap, pil = _pick_w(BLOCK_VARIANTS, key, "bfv")
    tint = _pick_w(BLOCK_TINTS, key, "bft")
    ctint = BLOCK_CAP_TINTS[int(hfloat(key, "bfc") * len(BLOCK_CAP_TINTS)) % len(BLOCK_CAP_TINTS)]
    return {"name": name, "smooth": smooth, "cap": cap, "pil": pil, "tint": tint, "cap_tint": ctint}


def _block_pilaster(kit, p, t, z, h, key, qcol):
    """0.30 m split-face block pilaster (the `concrete` row) with a cap; weathering-s24 block-fence variants."""
    v0, v1 = PK.row("concrete")
    dv = (v1 - v0) * min((h + 0.10) / PK.ROW_H_M["concrete"], 1.0)
    u0, u1 = PK.uspan("concrete", 0.2 + 1.5 * hfloat(key, "pu"), 0.2 + 1.5 * hfloat(key, "pu") + 2 * BLOCK_PIL_HW)

    def uv(k, j):
        return [(u0, v0), (u1, v0), (u1, v0 + dv), (u0, v0 + dv)][j]

    keep = kit.tint
    if qcol is not None:
        kit.tint = list(qcol[0])
    kit.box(p, t, BLOCK_PIL_HW, BLOCK_PIL_HW, z - 0.10, z + h, uv, top=False)
    kit.tint = keep


LEAN_DEG = {"old": 4.5, "prl": 1.5, "new": 0.0}     # largest lean of a fence post by age class (review 0114 P2-r8-e)
_INTERMEDIATE_POST_STYLES = ("chainlink", "chainlink_galv", "panel_graphite", "panel_green")


def fence_run(kit, style, a, b, n, h, zf, key, col=None, ends=(True, True), lean_deg=0.0, bvar=None):
    """One straight fence run a -> b (outward normal n), height h above the ground zf(xy), in panels of SEG_M that
    follow the ground. col: list collecting collision quads. ADR 0124: ONE card per panel (the shader lights both
    faces; the two cards of ADR 0114 showed a ghost of every bar), and posts of old fences lean up to lean_deg.
    bvar: block-fence variant of the plot (block_variant; weathering-s24) - only `concrete` / `wall` runs use it;
    None = the code before (bit-identical output)."""
    rowname, _, plinth, post, brick = STYLES[style]
    stone_pl = plinth is not None and plinth[0] == "stone"
    post_fn = stone_post if stone_pl else brick_post
    tcol, keep_tint = style_col(kit, style, key), kit.tint
    bv = bvar if (bvar is not None and style in BLOCK_VARIANT_STYLES) else None
    if bv is not None:
        tcol = [min(2.0 * keep_tint[i] * bv["tint"][i], 2.0) * 0.5 for i in range(3)] + [0.0]
        if bv["smooth"]:
            rowname = "wall"
        elif style == "wall":
            rowname = "concrete"
    qcol = None if tcol is None else np.tile(tcol, (4, 1))
    stone_col = (np.tile([min(2.0 * keep_tint[i] * _STONE_MASONRY_TINT[i], 2.0) * 0.5 for i in range(3)] + [0.0], (4, 1))
                 if stone_pl else None)
    if tcol is not None and style == "picket_paint":        # posts are painted with the pickets
        kit.tint = tcol
    L = float(np.hypot(*(b - a)))
    t = (b - a) / L
    v0, v1 = PK.row(rowname)
    if brick:
        nb = max(1, int(round(L / 2.8)))
        cuts = [L * k / nb for k in range(nb + 1)]
    else:
        nb = max(1, int(math.ceil(L / SEG_M - 1e-6)))
        cuts = [min(k * SEG_M, L) for k in range(nb + 1)]
    Z = [zf(a + t * s) for s in cuts]
    ph = plinth[1] if plinth else 0.0
    rigid = brick or plinth is not None or style in ("wall", "concrete")
    ax, ay = round(float(a[0]), 1), round(float(a[1]), 1)
    # lean of every post (out of the fence plane), continuous along the run: panels are sheared between their posts
    lean = [0.0 if rigid or lean_deg <= 0 else math.tan(math.radians(lean_deg)) * (hfloat(key, "ln", ax, ay, k) * 2 - 1) ** 3 * h
            for k in range(nb + 1)]
    for k in range(nb):
        s0, s1 = cuts[k], cuts[k + 1]
        z0, z1 = Z[k], Z[k + 1]
        i0, i1 = (s0 + 0.19, s1 - 0.19) if brick else (s0, s1)          # infill between the brick / stone posts
        if i1 - i0 > 0.05:
            if rowname not in PK.HALF_ROWS:                 # full-width rows tile (wall)
                uo = int(hfloat(key, "uo", ax, ay) * 4) * PK.BAY_M
                u0, u1 = (uo + s0) / PK.KIT_M, (uo + s1) / PK.KIT_M
            elif brick:
                u0, u1 = PK.uspan(rowname, 0.05, 0.05 + (i1 - i0))
            elif rowname in UNFRAMED_ROWS:
                # unframed rows: any stretch of the 5.12 m row, mirrored at random - neighbouring panels differ
                room = max(PK.HALF_M - (i1 - i0), 0.0)
                off = math.floor(hfloat(key, "uo", ax, ay, k) * room / 0.128) * 0.128
                u0, u1 = PK.uspan(rowname, off, off + (i1 - i0), hfloat(key, "mi", ax, ay, k) < 0.5)
            else:                                            # rows with posts drawn every BAY_M: a panel starts at a post
                u0, u1 = PK.uspan(rowname, 0.0, i1 - i0)
            f0, f1 = (i0 - s0) / (s1 - s0), (i1 - s0) / (s1 - s0)
            za, zb = z0 + (z1 - z0) * f0, z0 + (z1 - z0) * f1
            if rigid:                                        # ADR 0124 r2 (P2-r8-d): masonry / concrete / plinth bays are
                za = zb = min(z0, z1)                        # level and step at the posts; r1 sheared them along the slope
            la, lb = lean[k] + (lean[k + 1] - lean[k]) * f0, lean[k] + (lean[k + 1] - lean[k]) * f1
            lo = ph if plinth else -0.08
            A, B = a + t * i0, a + t * i1
            kit.quad([[*A, za + lo], [*B, zb + lo], [*(B + n * lb), zb + h], [*(A + n * la), za + h]],
                     [[u0, v0], [u1, v0], [u1, v1], [u0, v1]], qcol)
            if bv is not None and bv["cap"]:                  # coping cap over the panel (rigid: za == zb)
                ct, ov_, hd = BLOCK_CAP
                ccol = [min(2.0 * keep_tint[i] * bv["cap_tint"][i], 2.0) * 0.5 for i in range(3)] + [0.0]
                keep_c = kit.tint
                kit.tint = ccol
                e0 = ov_ if (k == 0 and ends[0]) else 0.0
                e1 = ov_ if (k == nb - 1 and ends[1]) else 0.0
                cm = a + t * (0.5 * (i0 + i1) + 0.5 * (e1 - e0))
                kit.box(cm, t, 0.5 * (i1 - i0) + 0.5 * (e0 + e1), hd, za + h, za + h + ct, PK.SWATCH["concrete"])
                kit.tint = keep_c
            if plinth:
                hw = 0.11 if plinth[0] in ("brick", "stone") else 0.06
                bv0, bv1 = PK.row("brick")
                cv0, cv1 = PK.row("concrete")
                for sg in (1.0, -1.0):
                    o = n * (hw * sg)
                    A, B = a + t * i0 + o, a + t * i1 + o
                    P = [[*A, za - 0.15], [*B, zb - 0.15], [*B, zb + ph], [*A, za + ph]]
                    pcol = None
                    if plinth[0] == "brick":
                        dv = (bv1 - bv0) * (ph + 0.15) / PK.ROW_H_M["brick"]
                        UV = [[i0 / PK.KIT_M, bv0], [i1 / PK.KIT_M, bv0], [i1 / PK.KIT_M, bv0 + dv], [i0 / PK.KIT_M, bv0 + dv]]
                    elif plinth[0] == "stone":
                        dv = (cv1 - cv0) * min((ph + 0.15) / PK.ROW_H_M["concrete"], 1.0)
                        su0, su1 = PK.uspan("concrete", 0.0, min(i1 - i0, PK.HALF_M))
                        UV = [[su0, cv0], [su1, cv0], [su1, cv0 + dv], [su0, cv0 + dv]]
                        pcol = stone_col
                    else:
                        UV = [PK.SWATCH["concrete"]] * 4
                    if sg < 0:
                        P, UV = [P[1], P[0], P[3], P[2]], [UV[1], UV[0], UV[3], UV[2]]
                    kit.quad(P, UV, pcol)
                A, B = a + t * i0, a + t * i1
                kit.quad([[*(A + n * hw), za + ph], [*(B + n * hw), zb + ph], [*(B - n * hw), zb + ph], [*(A - n * hw), za + ph]],
                         [PK.SWATCH["concrete"]] * 4)
        if bv is not None and bv["pil"] and k > 0:            # block pilaster over the step between two panels
            zlo = min(Z[k - 1], Z[k], Z[k + 1])
            ztop = max(min(Z[k - 1], Z[k]), min(Z[k], Z[k + 1])) + h + (BLOCK_CAP[0] if bv["cap"] else 0.0) + 0.04
            _block_pilaster(kit, a + t * s0, t, zlo, ztop - zlo, (key, ax, ay, k), qcol)
        if brick and (k > 0 or ends[0]):
            post_fn(kit, a + t * s0, t, z0, h + 0.12, (key, k))
        elif post and k == 0 and ends[0]:
            kit.box(a + t * s0, t, 0.045, 0.045, z0 - 0.1, z0 + h + 0.04, PK.SWATCH[post], top=False, shift=n * lean[0])
        elif post and k > 0 and style in _INTERMEDIATE_POST_STYLES:
            kit.box(a + t * s0, t, 0.025, 0.025, z0 - 0.1, z0 + h + 0.03, PK.SWATCH[post], top=False, shift=n * lean[k])
    if brick and ends[1]:
        post_fn(kit, b, t, Z[-1], h + 0.12, (key, "e"))
    elif post and ends[1]:
        kit.box(b, t, 0.045, 0.045, Z[-1] - 0.1, Z[-1] + h + 0.04, PK.SWATCH[post], top=False, shift=n * lean[-1])
    kit.tint = keep_tint
    if col is not None:
        col.append((a, b, min(Z) - 0.1, max(Z) + h))


def gate_geo(kit, g, style, h, z, key, col=None):
    """Gate / wicket in the fence line: posts, leaf frame of box section, infill from the atlas row of the fence.
    kind 'swing' (two leaves), 'slide' (one leaf on the inside, running past the opening), 'wicket' (one leaf)."""
    rowname, _, plinth, _, brick = STYLES[style]
    post_fn = stone_post if (plinth is not None and plinth[0] == "stone") else brick_post
    rowname = GATE_ROW.get(rowname, rowname)
    frame_name = GATE_FRAME_STYLE.get(style) or GATE_FRAME.get(rowname, "steel_graphite")
    frame = PK.SWATCH[frame_name]
    tcol, keep_tint = style_col(kit, style, key), kit.tint
    qcol = None if tcol is None else np.tile(tcol, (4, 1))
    if tcol is not None and style == "picket_paint":        # the leaf frame and the posts are painted with the pickets
        kit.tint = tcol
    m, n, t, W, kind = g["m"], g["n"], g["t"], g["w"], g["kind"]
    hg = min(h, 1.8) if not rowname.startswith("picket") else min(h, 1.35)
    ph = g["ph"]
    for sx in (-1, 1):
        p = m + t * (sx * (W / 2 + ph))
        if brick:
            post_fn(kit, p, t, z, max(h, hg) + 0.14, (key, "gp", sx))
        else:
            kit.box(p, t, 0.05, 0.05, z - 0.1, z + hg + 0.10, frame, top=False)
    v0, v1 = PK.row(rowname)
    leaves = [(-W / 2 + 0.02, W / 2 - 0.02, 0.0)] if kind == "wicket" else \
        [(-W / 2 + 0.02, -0.012, 0.0), (0.012, W / 2 - 0.02, 0.0)] if kind == "swing" else \
        [(-W / 2 - 1.3, W / 2 + 0.05, -0.12)]
    for x0, x1, off in leaves:
        o = n * off
        zb, zt = z + 0.08, z + hg
        for (cx, hx, c0, c1) in ((0.5 * (x0 + x1), (x1 - x0) / 2, zb, zb + 0.045), (0.5 * (x0 + x1), (x1 - x0) / 2, zt - 0.045, zt),
                                 (x0 + 0.022, 0.022, zb, zt), (x1 - 0.022, 0.022, zb, zt)):
            kit.box(m + t * cx + o, t, hx, 0.022, c0, c1, frame, top=False, sides=(0, 2))
        m0 = 0.06 + int(hfloat(key, "gu", x0) * 2) * PK.BAY_M * (1.0 if x1 - x0 < PK.BAY_M - 0.2 else 0.0)
        u0, u1 = PK.uspan(rowname, m0, m0 + (x1 - x0 - 0.09))
        A, B = m + t * (x0 + 0.045) + o, m + t * (x1 - 0.045) + o
        kit.quad([[*A, zb + 0.045], [*B, zb + 0.045], [*B, zt - 0.03], [*A, zt - 0.03]],
                 [[u0, v0 + 0.06 * (v1 - v0)], [u1, v0 + 0.06 * (v1 - v0)], [u1, v1 - 0.04 * (v1 - v0)], [u0, v1 - 0.04 * (v1 - v0)]],
                 qcol)
        if kind == "slide":                                  # ground beam of the cantilever gate
            kit.box(m + t * 0.5 * (x0 + x1) + o, t, (x1 - x0) / 2, 0.04, z + 0.02, z + 0.09, frame)
    kit.tint = keep_tint
    if kind == "wicket":
        # Letter box on the wicket post, street side. ADR 0132 (review 0124 P1-d: a black 26 x 34 cm box on a 10 cm
        # black post in front of black lamellae read as a square hanging on the infill): the box never has the colour
        # of the fence frame, is 24 x 32 x 9 cm, and a steel / wooden fence gets a 12 x 12 cm post with a cap to carry it.
        box = PK.SWATCH[hpick([c for c in ("galv", "steel_green", "wood_brown", "steel_black", "lid_brown") if c != frame_name
                               and not (c == "steel_black" and frame_name == "steel_graphite")], key, "mail")]
        pp = m + t * (W / 2 + ph)
        if not brick:
            kit.box(pp, t, 0.06, 0.06, z - 0.1, z + hg + 0.12, frame, top=False)
            kit.box(pp, t, 0.07, 0.07, z + hg + 0.12, z + hg + 0.145, frame)
        off = (0.19 if brick else 0.06) + 0.047
        kit.box(pp + n * off, t, 0.12, 0.045, z + 0.98, z + 1.30, box)
        kit.box(pp + n * off, t, 0.13, 0.055, z + 1.30, z + 1.315, box)       # lid lip
    if col is not None:
        col.append((m - t * (W / 2), m + t * (W / 2), z - 0.1, z + hg))


def card(kit, p, z, sprite, W, H, ang, z_off=0.0, occ_mid=None, mid=0.46):
    """Upright plant card W x H centred on p, in the vertical plane at angle ang. Foliage normals point away from the
    plant's axis and up (ADR 0124, review 0114 P1-r8-e: crossed cards lit per card showed a seam through the crown).
    occ_mid (ADR 0170, review s17 0170 P1): the card is a fan of four triangles around a vertex on the plant's axis at
    `mid` of its height whose occlusion is occ_mid - the foliage darkens smoothly towards the axis (it stands in the
    plant's own shade there): a shaded middle with no edge of its own, where a separate dark body shows its outline."""
    u0, u1, v0, v1 = PK.sprite(sprite)
    r = np.array([math.cos(ang), math.sin(ang)])
    d = r * (W / 2)
    A, B = np.asarray(p) - d, np.asarray(p) + d
    P = [[*A, z + z_off], [*B, z + z_off], [*B, z + z_off + H], [*A, z + z_off + H]]
    UV = [[u0, v0], [u1, v0], [u1, v1], [u0, v1]]
    C = [_fol([-r[0] * 0.9, -r[1] * 0.9, 0.35]), _fol([r[0] * 0.9, r[1] * 0.9, 0.35]),
         _fol([r[0] * 0.6, r[1] * 0.6, 0.8]), _fol([-r[0] * 0.6, -r[1] * 0.6, 0.8])]
    if occ_mid is None:
        kit.quad(P, UV, C)
        return
    kit.tris(P + [[p[0], p[1], z + z_off + H * mid]], UV + [[(u0 + u1) / 2, v0 + (v1 - v0) * mid]],
             [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], C + [_fol([0.0, 0.0, 1.0], occ_mid)])


def thuja(kit, p, z, h, r, key, dead=False):
    """Columnar thuja ('Smaragd' / 'Brabant'). ADR 0124 (review 0114 P1-r8-d: a 6-sided prism with a sharp pyramid on
    top): a 5-sided core of the foliage row that ends in a blunt dome below the top, wrapped in two crossed silhouette
    cards of photographed twigs - the outline is ragged twig tips, the top is round. ~39 triangles (ADR 0114: 36-60)."""
    fr = (0.0, 0.22, 0.62, 0.86)                             # core rings (fractions of h); the dome closes at 0.93 h
    kk = (0.78, 0.92, 0.80, 0.46)
    v0, v1 = PK.row("thuja")
    sides = 5
    circ = 2 * math.pi * r
    span = min(circ / PK.KIT_M, 0.11) if dead else circ / PK.KIT_M
    u0 = (PK.THUJA_GREEN_U + 0.015 + hfloat(key, "tu") * (1 - PK.THUJA_GREEN_U - 0.03 - span)) if dead else \
        hfloat(key, "tu") * (PK.THUJA_GREEN_U - span - 0.01)
    a0 = hfloat(key, "ta") * 6.2832
    lean = (np.array([hfloat(key, "tlx"), hfloat(key, "tly")]) - 0.5) * 0.08
    V, UV, C = [], [], []
    for i, f in enumerate(fr):
        zz = f * h
        for j in range(sides + 1):
            jj = j % sides
            rr = r * 0.84 * kk[i] * (0.92 + 0.16 * hfloat(key, "tr", i, jj))
            ang = a0 + 2 * math.pi * j / sides
            V.append([p[0] + lean[0] * zz + math.cos(ang) * rr, p[1] + lean[1] * zz + math.sin(ang) * rr, z - 0.05 + zz])
            UV.append([u0 + span * j / sides, v0 + (v1 - v0) * (0.02, 0.36, 0.70, 0.98)[i]])
            C.append(_fol([math.cos(ang) * 0.9, math.sin(ang) * 0.9, 0.25 + 0.5 * f]))
    top = len(V)
    V.append([p[0] + lean[0] * h * 0.93, p[1] + lean[1] * h * 0.93, z - 0.05 + h * 0.93])
    UV.append([u0 + span * 0.5, v0 + (v1 - v0) * 0.72])
    C.append(_fol([0.0, 0.0, 1.0]))
    T = []
    m = sides + 1
    for i in range(len(fr) - 1):
        for j in range(sides):
            a_, b_, c_, d_ = i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j
            T += [(a_, b_, c_), (a_, c_, d_)]
    for j in range(sides):
        T.append(((len(fr) - 1) * m + j, (len(fr) - 1) * m + j + 1, top))
    kit.tris(V, UV, T, C)
    sp = "thuja_c" if dead or hfloat(key, "tsp") < 0.12 else ("thuja_a" if hfloat(key, "tsp") < 0.56 else "thuja_b")
    pc = np.asarray(p, float) + lean * h * 0.5
    for i in range(2):
        card(kit, pc, z - 0.05, sp, 2.5 * r, h * 1.02, a0 + 0.3 + i * math.pi / 2)


def thuja_lite(kit, p, z, h, r, key, dead=False, core=True, cards=1):
    """Low / Medium variant of thuja() (ADR 0132: the Low kit stays within the triangles of ADR 0124): a 4-sided core
    of two bands closed by a blunt point + ONE silhouette card - 14 triangles; core=False (single plants away from a
    row): the two crossed silhouette cards only - 4 triangles. Same atlas row, sprites, lean and seed as thuja()."""
    a0 = hfloat(key, "ta") * 6.2832
    lean = (np.array([hfloat(key, "tlx"), hfloat(key, "tly")]) - 0.5) * 0.08
    sp = "thuja_c" if dead or hfloat(key, "tsp") < 0.12 else ("thuja_a" if hfloat(key, "tsp") < 0.56 else "thuja_b")
    pc = np.asarray(p, float) + lean * h * 0.5
    if not core:
        for i in range(2):
            card(kit, pc, z - 0.05, sp, 2.5 * r, h * 1.02, a0 + 0.3 + i * math.pi / 2)
        return
    v0, v1 = PK.row("thuja")
    sides = 4
    circ = 2 * math.pi * r
    span = min(circ / PK.KIT_M, 0.11) if dead else circ / PK.KIT_M
    u0 = (PK.THUJA_GREEN_U + 0.015 + hfloat(key, "tu") * (1 - PK.THUJA_GREEN_U - 0.03 - span)) if dead else \
        hfloat(key, "tu") * (PK.THUJA_GREEN_U - span - 0.01)
    V, UV, C = [], [], []
    for f, k_, fv in ((0.0, 0.80, 0.02), (0.58, 0.88, 0.62)):
        zz = f * h
        for j in range(sides + 1):
            ang = a0 + 2 * math.pi * j / sides
            rr = r * 0.84 * k_
            V.append([p[0] + lean[0] * zz + math.cos(ang) * rr, p[1] + lean[1] * zz + math.sin(ang) * rr, z - 0.05 + zz])
            UV.append([u0 + span * j / sides, v0 + (v1 - v0) * fv])
            C.append(_fol([math.cos(ang) * 0.9, math.sin(ang) * 0.9, 0.25 + 0.5 * f]))
    top = len(V)
    V.append([p[0] + lean[0] * h * 0.93, p[1] + lean[1] * h * 0.93, z - 0.05 + h * 0.93])
    UV.append([u0 + span * 0.5, v0 + (v1 - v0) * 0.98])
    C.append(_fol([0.0, 0.0, 1.0]))
    m = sides + 1
    T = []
    for j in range(sides):
        T += [(j, j + 1, m + j + 1), (j, m + j + 1, m + j), (m + j, m + j + 1, top)]
    kit.tris(V, UV, T, C)
    for i in range(cards):                                   # cards=2 (High, near the street): 16 triangles
        card(kit, pc, z - 0.05, sp, 2.5 * r, h * 1.02, a0 + 0.3 + i * math.pi / 2)


def fruit_tree_lite(kit, p, z, h, key, r=None):
    """Low / Medium variant of fruit_tree() (ADR 0132): the trunk as two crossed strips and three crossed cards of the
    crown - 10 triangles; same size, lean, sprite and seed as fruit_tree()."""
    from . import small_trees
    p = np.asarray(p, float)
    R = float(r) if r is not None else h * (0.36 + 0.10 * hfloat(key, "fr"))
    R = min(max(R, 1.0), 0.62 * h)
    a0 = hfloat(key, "fy") * 6.2832
    fork = h * (0.28 + 0.08 * hfloat(key, "ff"))
    zc0 = z + max(h - 1.9 * R, fork * 0.85)
    hc = z + h - zc0
    tr = 0.055 + 0.022 * h / 3.4
    lean = (np.array([hfloat(key, "flx"), hfloat(key, "fly")]) - 0.5) * 0.5
    top = p + lean * fork / max(h, 1.0)
    zt = max(z + fork, zc0 + 0.25 * hc)
    prev_uv1 = kit.uv1
    kit.uv1 = small_trees._tree_uv1(key)
    try:
        for k in range(2):
            d = np.array([math.cos(a0 + k * 1.5708), math.sin(a0 + k * 1.5708)]) * tr
            kit.quad([[*(p - d), z - 0.1], [*(p + d), z - 0.1], [*(top + d), zt], [*(top - d), zt]], [PK.SWATCH["trunk"]] * 4)
        sp = "apple_a" if hfloat(key, "fa") < 0.5 else "apple_b"
        cc = top + lean * 0.3
        for i in range(3):
            card(kit, cc, zc0 - 0.03 * hc, sp, 2.3 * R, hc * 1.03, a0 + 0.4 + i * math.pi / 3)
    finally:
        kit.uv1 = prev_uv1


def _spruce_radius(h):
    return 0.20 * h + 0.45


def spruce_near_road(p, h, carriage):
    """Reserve branch geometry for crowns within 4 m of a drivable surface (horizontal, conservative)."""
    return carriage is not None and bool(shapely.dwithin(carriage, Point(*p), 4.0 + 1.10 * _spruce_radius(h)))


def spruce(kit, p, z, h, key, *, close=True):
    """Garden spruce. Close High gets individual boughs, Low/Medium and distant High use the skirt silhouette."""
    p = np.asarray(p, float)
    sp = "spruce_a" if hfloat(key, "ss") < 0.5 else "spruce_b"
    radius = _spruce_radius(h)
    a0 = hfloat(key, "sa") * math.pi
    tier = kit.low
    try:
        if close and tier != "only":
            kit.low = False
            _spruce_boughs(kit, p, z, h, radius, a0, sp, key)
        if not close or tier is not False:
            kit.low = "only" if close else tier
            _spruce_skirt(kit, p, z, h, radius, a0, sp)
    finally:
        kit.low = tier


def _spruce_skirt(kit, p, z, h, radius, yaw, sprite):
    """Five overlapping crown bands, each with two short cards, in 20 triangles."""
    u0, u1, v0, v1 = PK.sprite(sprite)
    for band in range(5):
        bottom = max(0.0, (band - 0.25) / 5)
        top = min(1.0, (band + 1.25) / 5)
        for i in range(2):
            a = yaw + band * 0.69 + i * (math.pi / 2 + 0.16)
            out = np.array([math.cos(a), math.sin(a)])
            side = np.array([-out[1], out[0]])
            width = radius * 0.95
            start = p + radius * (1 - bottom) * (0.12 * out - 0.04 * side)
            end = p - radius * (1 - top) * (0.06 * out + 0.03 * side)
            lo, hi = v0 + (v1 - v0) * bottom, v0 + (v1 - v0) * top
            shades = [_fol([*(out * 0.50 - side), 0.86], 0.88), _fol([*(out * 0.50 + side), 0.86], 0.88)]
            if (band + i) % 2:
                left, right = u1, u0
            else:
                left, right = u0, u1
            kit.quad([[*(start - width * side), z + h * bottom], [*(start + width * side), z + h * bottom],
                      [*(end + width * side), z + h * top], [*(end - width * side), z + h * top]],
                     [(left, lo), (right, lo), (right, hi), (left, hi)], [*shades, shades[1], shades[0]])


def _spruce_twig(kit, uv, root, tip, wing, normal, occ, knee=None):
    """One needle spray; a knee folds the main spray along the branch."""
    u0, u1, v0, v1 = uv
    axis = [(root, 0.82, v0, occ), (tip, 0.80, v1, min(1.0, occ + 0.21))]
    if knee is not None:
        axis.insert(1, (knee, 1.0, (v0 + v1) / 2, min(1.0, occ + 0.11)))
    verts, uvs, colors = [], [], []
    normal_side = 0.2 * wing / np.linalg.norm(wing)
    for point, width, v, shade in axis:
        verts.extend([point - wing * width, point + wing * width])
        uvs.extend([(u0, v), (u1, v)])
        colors.extend([_fol(normal - normal_side, shade), _fol(normal + normal_side, shade)])
    faces = [(j, j + 1, j + 3) for j in range(0, len(verts) - 2, 2)]
    faces += [(j, j + 3, j + 2) for j in range(0, len(verts) - 2, 2)]
    kit.tris(verts, uvs, faces, colors)


def _spruce_core(kit, p, z, h, radius, yaw, sprite):
    """Three inclined cards of shadowed foliage shelter the bole from all sides."""
    u0, u1, v0, v1 = PK.sprite(sprite)
    for i in range(3):
        a = yaw + 0.49 + i * math.tau / 3
        out = np.array([math.cos(a), math.sin(a)])
        side = np.array([-out[1], out[0]])
        bottom = p + radius * (0.25 * out + (i - 1) * 0.036 * side)
        top = p + radius * (0.058 * out - 0.045 * side)
        wing = 0.90 * radius * side
        shades = [_fol([*(out - 0.38 * side), 0.62], 0.55),
                  _fol([*(out + 0.38 * side), 0.62], 0.55)]
        kit.quad([[*(bottom - wing), z + 0.012 * h], [*(bottom + wing), z + 0.012 * h],
                  [*(top + wing), z + 0.87 * h], [*(top - wing), z + 0.87 * h]],
                 [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], [*shades, shades[1], shades[0]])


def _spruce_boughs(kit, p, z, h, radius, yaw, sprite, key):
    from .small_trees import _stem

    bole = np.array([*p, z])
    up = np.array([0.0, 0.0, 1.0])
    _stem(kit, bole - 0.10 * up, bole + 0.96 * h * up, min(0.012 * h, 0.15), 0.006, yaw, sides=4)
    uv = PK.spruce_spray_uv(sprite)
    _spruce_core(kit, p, z, h, radius, yaw, sprite)
    # WORKING_VALUE: ~0.5 m pitch, with a shorter lowest skirt and a separate leader.
    skirt = min(0.065 * h, 0.32)
    span = 0.905 * h - skirt
    levels = min(31, max(5, round(span / 0.50) + 1))
    pitch = span / (levels - 1)
    counts = [2 + round(5 * (1 - i / (levels - 1))) for i in range(levels)]
    # One short spray per whorl keeps foliage between the folded boughs.
    # Extra sprays can occupy a free bough without overlapping a second spray.
    # Preserve the whorl stations, the core and the leader at every height.
    budget = 270
    min_fills = 1
    foliage_budget = budget - 8 - 4 - 6 - 2 * min_fills * levels  # stem, leader, core, reserved sprays
    while 4 * sum(counts) > foliage_budget:
        i = max(range(levels), key=lambda j: (counts[j] - 0.45 * j / levels))
        counts[i] -= 1
    extra = (foliage_budget - 4 * sum(counts)) // 2
    boughs = sum(counts)

    for level, count in enumerate(counts):
        f = level / (levels - 1)
        height = skirt + pitch * level
        rotation = yaw + 2.40 * level + 0.32 * hfloat(key, "whorl", level)
        reach = radius * (1 - 0.89 * f) ** 1.06
        fills = min(count, min_fills + round(extra * count / boughs))
        extra -= fills - min_fills
        boughs -= count
        for i in range(count):
            seed = (key, level, i)
            a = rotation + i * math.tau / count + (hfloat(seed, "az") - 0.5) * 0.27
            out = np.array([math.cos(a), math.sin(a), 0.0])
            side = np.array([-out[1], out[0], 0.0])
            length = reach * (0.89 + 0.15 * hfloat(seed, "reach"))
            root = bole + out * 0.035 + up * (height + pitch * 0.17 * (hfloat(seed, "height") - 0.5))
            knee = root + 0.53 * length * out + min(0.07 * length, 0.11 * pitch) * up
            drop = min(0.34 * length, pitch * (0.53 + 0.30 * hfloat(seed, "droop")))
            tip = root + length * out - drop * up
            if level == 0:
                tip[2] = z + 0.024 + 0.044 * hfloat(seed, "hem")
            roll = hfloat(seed, "roll") - 0.5
            wing = length * 0.25 * (side + roll * up)
            _spruce_twig(kit, uv, root, tip, wing, out + up, 0.64, knee)
            if (i + 1) * fills // count > i * fills // count:
                handed = 1 if (level + i) % 2 else -1
                fork = root + 0.32 * length * out + 0.14 * pitch * up
                end = tip - 0.19 * length * out + 0.20 * length * handed * side
                end[2] = max(z + 0.025, end[2] + 0.23 * pitch)
                wing = min(0.23 * length, 0.56 * pitch) * (up + 0.44 * handed * side)
                # On short trees the upper whorls are close to the leader.
                excess = max(0.0, max(fork[2], end[2]) + wing[2] - (z + 0.99 * h))
                fork[2] -= excess
                end[2] -= excess
                _spruce_twig(kit, uv, fork, end, wing, out + 0.46 * up, 0.69)

    for i in range(2):
        a = yaw + i * math.pi / 2
        side = np.array([math.cos(a), math.sin(a), 0.0])
        _spruce_twig(kit, uv, bole + 0.86 * h * up - 0.02 * side, bole + h * up,
                     min(0.105 * radius, 0.14) * side, side + up, 0.83)


def big_tree(kit, p, z, h, key):
    """A grown garden tree (walnut, linden, maple: refs P05, P07, P08, P12 - the crowns stand above every roof):
    trunk + three crossed crown cards."""
    wm, hm = PK.SPRITE_M["tree_a"]
    W = h * (0.85 + 0.25 * hfloat(key, "bw"))
    H = W * hm / wm
    if H > 0.85 * h:                                         # ADR 0163: `tree_a` is now the round crown card (W / H 0.71)
        H = 0.85 * h
        W = H * wm / hm
    a0 = hfloat(key, "by") * 3.1416
    tr = 0.12 + 0.012 * h
    kit.box(np.asarray(p, float), np.array([math.cos(a0), math.sin(a0)]), tr, tr, z - 0.1, z + h - H * 0.86, PK.SWATCH["trunk"], top=False)
    for i in range(3):
        card(kit, p, z, "tree_a", W, H, a0 + i * math.pi / 3, z_off=h - H)


def _skin_card(kit, c, z, az, W, H, sprite, tilt, occ=1.0, flip=False):
    """A plant card that lies ON the skin of a crown / bush: centred on xy c at height z (its foot), facing outward
    along azimuth az, leaning back by `tilt` (rad) at the top. Normals = radial + up, so every card of one plant shades
    as one volume."""
    u0, u1, v0, v1 = PK.sprite(sprite)
    if flip:
        u0, u1 = u1, u0
    out = np.array([math.cos(az), math.sin(az)])
    side = np.array([-out[1], out[0]]) * (W / 2)
    back = -out * (math.sin(tilt) * H)
    hz = math.cos(tilt) * H
    A, B = np.asarray(c, float) - side, np.asarray(c, float) + side
    lo = [out[0], out[1], 0.15]
    hi = [out[0] * 0.55, out[1] * 0.55, 0.85]
    kit.quad([[*A, z], [*B, z], [*(B + back), z + hz], [*(A + back), z + hz]],
             [[u0, v0], [u1, v0], [u1, v1], [u0, v1]],
             [_fol(lo, occ * 0.80), _fol(lo, occ * 0.80), _fol(hi, occ), _fol(hi, occ)])


def _core(kit, c, z0, rx, h, key, sides=5, occ=0.26, rings=3):
    """Dark inner mass of a bush / crown: a lumpy dome of the dense hedge-leaf row, deep in the plant's own shade - it
    closes the gaps between the skin cards (no sky through the middle of a crown) and is what every real shrub shows
    between its outer sprays. The row is drawn 1 : 1 (1.5 m of leaves in v), never stretched."""
    v0, v1 = PK.row("hedge")
    fr = ((0.0, 0.60), (0.40, 1.0), (0.78, 0.66)) if rings >= 3 else ((0.0, 0.66), (0.52, 0.98))
    a0 = hfloat(key, "ca") * 6.2832
    u_off = hfloat(key, "cu")
    span = 2 * math.pi * rx / PK.KIT_M
    row_m = PK.ROW_H_M["hedge"]
    vb = 0.08

    def vfold(zr):                                           # height on the dome -> v, folded back and forth in the row
        q = (zr / row_m) % 1.32
        return vb + (q if q <= 0.66 else 1.32 - q)
    V, UV, C = [], [], []
    for i, (f, k) in enumerate(fr):
        for j in range(sides + 1):
            jj = j % sides
            ang = a0 + 2 * math.pi * j / sides
            rr = rx * k * (0.88 + 0.24 * hfloat(key, "cr", i, jj))
            V.append([c[0] + math.cos(ang) * rr, c[1] + math.sin(ang) * rr, z0 + f * h])
            UV.append([u_off + span * j / sides, v0 + (v1 - v0) * vfold(f * h)])
            C.append(_fol([math.cos(ang), math.sin(ang), -0.2 + 0.9 * f], occ * (0.8 + 0.3 * f)))
    top = len(V)
    V.append([c[0], c[1], z0 + h * 0.96])
    UV.append([u_off + span * 0.5, v0 + (v1 - v0) * vfold(h * 0.96)])
    C.append(_fol([0, 0, 1], occ * 1.15))
    T = []
    m = sides + 1
    for i in range(len(fr) - 1):
        for j in range(sides):
            a_, b_, c_, d_ = i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j
            T += [(a_, b_, c_), (a_, c_, d_)]
    for j in range(sides):
        T.append(((len(fr) - 1) * m + j, (len(fr) - 1) * m + j + 1, top))
    kit.tris(V, UV, T, C)


def _tent(kit, c, z, az, r_base, W, H, sprite, occ, tilt=0.82):
    """Two cards leaning against each other over the middle of a crown: its top, from every side and from above."""
    for j in range(2):
        a = az + j * math.pi
        _skin_card(kit, np.asarray(c, float) + np.array([math.cos(a), math.sin(a)]) * r_base, z, a, W, H, sprite, tilt, occ, flip=j == 1)


def bush(kit, p, z, r, h, key, red=False, cards=6):
    """A grown shrub (lilac, mock orange, elder, hazel; refs P08, P09, P12: they stand against the fences and hang over
    them). ADR 0132 (review 0124 P1-a / P1-e): a dark core + leaf sprays lying on its skin, overlapping all round, + a
    tent of two sprays over the top - instead of the two crossed cards of ADR 0114 (a paper cut-out from 5-10 m).
    12 + 2 * (cards + 2) triangles (r4: the core is one band + a cap - the High frame estimate was over 2.0 M)."""
    p = np.asarray(p, float)
    sp = "shrub_b" if red else "shrub_a"
    occ = 0.86 + 0.14 * hfloat(key, "bo")
    _core(kit, p, z - 0.05, r * 0.52, h * 0.66, key, sides=4, occ=0.26 * occ, rings=2)
    a0 = hfloat(key, "ba") * 6.2832
    for i in range(cards):
        az = a0 + 2 * math.pi * (i + 0.35 * (hfloat(key, "bj", i) - 0.5)) / cards
        c = p + np.array([math.cos(az), math.sin(az)]) * r * (0.36 + 0.10 * hfloat(key, "bd", i))
        W = max(r * (1.75 + 0.35 * hfloat(key, "bk", i)), 0.8)
        H = h * (0.88 + 0.20 * hfloat(key, "bh", i))
        _skin_card(kit, c, z - 0.04, az, W, H, sp, 0.16 + 0.16 * hfloat(key, "bt", i), occ, flip=hfloat(key, "bf", i) < 0.5)
    _tent(kit, p, z + h * 0.44, a0 + 0.9, r * 0.44, 1.55 * r, h * 0.62, sp, occ)


def bush_lite(kit, p, z, r, h, key, red=False):
    """A shrub away from the street (ADR 0132 r4: further than NEAR_FRONT_M from the plot's front edge): two crossed
    cards, 4 triangles - same sprite, size and seed as bush()."""
    sp = "shrub_b" if red else "shrub_a"
    a0 = hfloat(key, "ba") * 6.2832
    for i in range(2):
        card(kit, np.asarray(p, float), z - 0.04, sp, max(2.3 * r, 0.9), h * 1.05, a0 + i * math.pi / 2)


def fruit_tree(kit, p, z, h, key, r=None):
    """Small orchard / garden tree (apple, plum, pear, cherry): 3.2-6 m. ADR 0352 addendum (garden-trees-s24): a short
    stem forking into 3-4 scaffold limbs with clumps of foliage on them, no dark core - small_trees.orchard_tree
    (ADR 0132 had a dark 4-sided core under two tiers of skin cards: a ball on a stick with a dark rhombus in it).
    40 / 50 triangles. Same size, lean and seed as fruit_tree_lite()."""
    from . import small_trees
    return small_trees.orchard_tree(kit, p, z, h, key, r=r)


def shrub(kit, p, z, h, key):
    red = hfloat(key, "sh") >= 0.7
    wm, hm = PK.SPRITE_M["shrub_b" if red else "shrub_a"]
    bush(kit, p, z, 0.5 * wm * h / hm, h, key, red=red, cards=4)


HEDGE_STEP_M = 1.92           # station pitch of a hedge (r4: 1.28 -> 1.92, -1/3 of the triangles on every tier): the top line and the sides wander between stations
# cross-section of a clipped hedge, per side: (half-thickness factor, height factor, normal out, normal up, occlusion).
# Index _HEDGE_SEAM is doubled: the atlas row is 1.5 m of leaves and never tiles in v, so the side is two bands (foot ->
# seam, seam -> crown), each drawn 1 : 1; the seam between two stretches of random leaves does not show.
_HEDGE_PROFILE = ((0.76, 0.00, 0.95, 0.05, 0.40), (0.97, 0.26, 1.00, 0.12, 0.66), (1.00, 0.52, 1.00, 0.20, 0.86),
                  (0.94, 0.80, 0.85, 0.45, 0.97), (0.58, 0.955, 0.45, 0.85, 1.0))
_HEDGE_SEAM = 2


def hedge(kit, a, b, n, zf, h, key, thick=0.7):
    """Clipped broadleaf hedge a -> b (n: normal towards the street), refs P08 / P12.
    ADR 0132 (review 0124 P1-b: a box with wallpaper and a flat shelf on top that overhung the sides and read as a
    board): a rounded cross-section (foot narrower than the shoulders, shoulders rounded into a crown line), stations
    every HEDGE_STEP_M whose height (+-5 cm, slow wave +-6 cm), thickness (+-12 %) and centre line (+-5 cm) wander, the
    plant's own occlusion in COLOR_0 (dark, twiggy foot -> lit top; shader Kamion/World PlotKit), narrowed ends with
    caps, leaves at their true size (two v bands), and a low fringe of loose shoots along the crown line (the ragged
    top band of the atlas row). ~22 triangles per station (ADR 0124: 6 per 5.12 m)."""
    L = float(np.hypot(*(b - a)))
    if L < 1.5:
        return 0.0
    t = (b - a) / L
    nb = max(2, int(round(L / HEDGE_STEP_M)))
    v0, v1 = PK.row("hedge")
    dv = v1 - v0
    row_m = PK.ROW_H_M["hedge"]
    u_off = hfloat(key, "hu") * PK.KIT_M
    ph0, ph1 = hfloat(key, "hp0") * 6.2832, hfloat(key, "hp1") * 6.2832
    prof = _HEDGE_PROFILE
    np_ = len(prof)
    # arc length of the nominal profile -> v of the two bands (constant along the hedge)
    pts = [(thick / 2 * kw, h * kh) for kw, kh, *_ in prof] + [(0.0, h)]
    arc = [0.0]
    for i in range(1, len(pts)):
        arc.append(arc[-1] + math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]))
    sc = max(1.0, arc[_HEDGE_SEAM] / (0.70 * row_m), (arc[-1] - arc[_HEDGE_SEAM]) / (0.70 * row_m))
    v_lo = [0.03 + arc[i] / (row_m * sc) for i in range(_HEDGE_SEAM + 1)]
    v_hi = [0.78 - (arc[-1] - arc[i]) / (row_m * sc) for i in range(_HEDGE_SEAM, len(pts))]
    cols = [(i, v_lo[i]) for i in range(_HEDGE_SEAM + 1)] + [(i, v_hi[i - _HEDGE_SEAM]) for i in range(_HEDGE_SEAM, np_)]
    nc = len(cols)                                           # vertices per side and station
    V, UV, C = [], [], []
    for k in range(nb + 1):
        s = L * k / nb
        endf = 0.55 if k in (0, nb) else 1.0                 # narrowed ends
        c = a + t * s + n * (0.05 * (hfloat(key, "ho", k) * 2 - 1))
        zz = zf(a + t * s) - 0.03
        hh = (h + 0.06 * math.sin(ph0 + s * 0.55) + 0.05 * (hfloat(key, "hh", k) * 2 - 1)) * (0.93 if k in (0, nb) else 1.0)
        w = thick / 2 * (1.0 + 0.10 * math.sin(ph1 + s * 0.9) + 0.07 * (hfloat(key, "hw", k) * 2 - 1)) * endf
        u = (u_off + s) / PK.KIT_M
        for sg in (1.0, -1.0):
            uu = u if sg > 0 else u + 0.37                   # the two sides show different stretches of the row
            for i, vv in cols:
                kw, kh, no, nu, occ = prof[i]
                q = c + n * (sg * w * kw)
                V.append([q[0], q[1], zz + hh * kh])
                UV.append([uu, v0 + dv * vv])
                C.append(_fol([n[0] * sg * no, n[1] * sg * no, nu], occ))
            V.append([c[0], c[1], zz + hh])                  # crown line (one per side: own u)
            UV.append([uu, v0 + dv * 0.78])
            C.append(_fol([0.0, 0.0, 1.0], 1.0))
    ms = nc + 1                                              # per side
    m = 2 * ms
    T = []
    for k in range(nb):
        for side in range(2):
            b0, b1 = k * m + side * ms, (k + 1) * m + side * ms
            for i in range(ms - 1):
                if i == _HEDGE_SEAM:                         # the doubled seam vertex: no strip between the two copies
                    continue
                q = (b0 + i, b1 + i, b1 + i + 1, b0 + i + 1)
                T += [(q[0], q[1], q[2]), (q[0], q[2], q[3])] if side == 0 else [(q[1], q[0], q[3]), (q[1], q[3], q[2])]
    for o, flip in ((0, False), (nb * m, True)):             # end caps: a fan over the profile
        ring = [o + i for i in range(ms) if i != _HEDGE_SEAM] + [o + ms + i for i in range(ms - 2, -1, -1) if i != _HEDGE_SEAM]
        for i in range(1, len(ring) - 1):
            T.append((ring[0], ring[i + 1], ring[i]) if not flip else (ring[0], ring[i], ring[i + 1]))
    kit.tris(V, UV, T, C)
    # loose shoots above the crown line: the ragged top band of the row on an upright card along the centre
    for k in range(nb):
        s0, s1 = L * k / nb, L * (k + 1) / nb
        if hfloat(key, "hf", k) < 0.25:
            continue
        c0, c1 = np.asarray(V[k * m + ms - 1]), np.asarray(V[(k + 1) * m + ms - 1])
        fh = 0.10 + 0.06 * hfloat(key, "hfh", k)             # the row is 1.5 m in v: 0.16 of it = 0.24 m, drawn 1 : 1
        u0, u1 = (u_off * 1.7 + s0) / PK.KIT_M, (u_off * 1.7 + s1) / PK.KIT_M
        kit.quad([[c0[0], c0[1], c0[2] - 0.10], [c1[0], c1[1], c1[2] - 0.10], [c1[0], c1[1], c1[2] + fh], [c0[0], c0[1], c0[2] + fh]],
                 [[u0, v0 + dv * 0.74], [u1, v0 + dv * 0.74], [u1, v0 + dv * 0.90], [u0, v0 + dv * 0.90]], [_fol([0, 0, 1], 1.0)] * 4)
    return L


def flower_bed(kit, a, b, zf, key):
    """Perennials along a -> b: a zig-zag of flower cards over a strip of bare soil."""
    L = float(np.hypot(*(b - a)))
    if L < 1.2:
        return 0
    t = (b - a) / L
    n = np.array([t[1], -t[0]])
    za, zb = zf(a) + 0.025, zf(b) + 0.025
    kit.quad([[*(a - n * 0.32), za], [*(b - n * 0.32), zb], [*(b + n * 0.32), zb], [*(a + n * 0.32), za]],
             [PK.SWATCH["soil"]] * 4)
    cnt = int(L / 0.62)
    base = math.atan2(t[1], t[0])
    for k in range(cnt):
        s = (k + 0.5) * L / cnt
        p = a + t * s + n * (0.12 * (hfloat(key, "fl", k) - 0.5))
        sp = hpick(["flowers_a", "flowers_b", "flowers_c", "flowers_a"], key, "fs", k // 3)
        hh = 0.38 + 0.3 * hfloat(key, "fh", k)
        card(kit, p, zf(p), sp, 0.95, hh, base + (0.5 if k % 2 else -0.5))
    return cnt


BIN_PITCH_M = 0.62
BIN_LID_HALF_M = (0.26, 0.29)


def bin_count(key):
    return 2 + int(hfloat(key, "bn") * 2)


def bin_row_position(gate, side, count, poly, blocked, fence_faces, collision):
    t = gate["t"] * side
    p = gate["m"] + t * (gate["w"] / 2 + 2 * gate["ph"] + 0.45) - gate["n"] * 0.55
    half_length, half_width = BIN_LID_HALF_M
    a = p - t * half_length
    b = p + t * (BIN_PITCH_M * (count - 1) + half_length)
    across = gate["n"] * half_width
    row = Polygon([a - across, b - across, b + across, a + across])
    if not poly.covers(row) or row.intersects(blocked):
        return None
    if any(row.intersects(LineString([a, b])) for a, b, _, _ in collision):
        return None
    if any(row.intersects(MultiPoint(face[:, :2]).convex_hull) for face in fence_faces):
        return None
    return p, t


def bins(kit, p, t, z, key):
    """Two or three wheelie bins in a row along t."""
    cnt = bin_count(key)
    for k in range(cnt):
        q = p + t * (k * BIN_PITCH_M)
        hh = 0.94 if k < 2 else 1.06
        kit.box(q, t, 0.24, 0.27, z, z + hh, PK.SWATCH["bin_dark"], top=False)
        kit.box(q, t, *BIN_LID_HALF_M, z + hh, z + hh + 0.05, PK.SWATCH[["bin_dark", "lid_yellow", "lid_brown"][k]])
    return cnt


def _wire(buf, a, za, b, zb, src, sag=0.03, half_w=0.013):
    """One conductor a -> b as a ribbon of the `wires` layer (furniture.power_lines convention: UV0 = side, physical
    half width; COLOR_0 = tangent)."""
    from . import furniture as FU
    L = float(np.hypot(*(b - a)))
    if L < 2.0:
        return 0
    tt, Z, dz = FU.catenary_span(L, za, zb, sag_ratio=sag)
    Q = a + (b - a) * tt[:, None]
    dvec = (b - a) / L
    tan = np.column_stack([np.repeat(dvec[None], len(tt), 0), dz])
    tan /= np.linalg.norm(tan, axis=1, keepdims=True)
    V = np.concatenate([np.column_stack([Q, Z - half_w]), np.column_stack([Q, Z + half_w])])
    m = len(Q)
    T = np.array([(i, i + 1, m + i + 1) for i in range(m - 1)] + [(i, m + i + 1, m + i) for i in range(m - 1)])
    uv = np.column_stack([np.repeat([-1.0, 1.0], m), np.full(2 * m, half_w)])
    col = np.column_stack([np.concatenate([tan, tan]) * 0.5 + 0.5, np.ones(2 * m)])
    buf.add("wires", "wire", V, uv, T, src=src, COL=col)
    return len(T)


def street_wires(buf, rp, items, zf, report):
    """Overhead low-voltage line of the house streets (ADR 0124; refs P01-P05, P13-P16, P21-P25: poles and wires are in
    nearly every frame of a Białystok street of single-family houses, none stood in the world). OSM has no
    power=minor_line in the tile and BDOT OT_SULN_L carries only the MV / HV lines, so this is a RULE (WORKING_VALUE):
    on every chain with at least two house driveways the street-lamp poles of the side with more lamps carry one
    insulated bundle (AsXSn) from pole to pole, and every house on the chain gets a service drop from the nearest
    pole to its wall. No new poles: the lamps of streetscape.furniture are the supports."""
    from roads import network as NW  # noqa: F401
    plots = rp["plots"]
    by_chain = {}
    for p in plots:
        a = p.get("access")
        if a and a.get("chain"):
            by_chain.setdefault(a["chain"], []).append(p)
    lamps = {}
    for it in items or ():
        if it["p"].startswith("lamp_") and it.get("src", "").startswith("rule:c:"):
            lamps.setdefault(it["src"][5:], []).append(it)
    rep = {"chains": 0, "spans": 0, "span_m": 0.0, "drops": 0, "tris": 0, "chains_without_lamps": 0}
    for cid, pls in sorted(by_chain.items()):
        if len(pls) < 2:
            continue
        ls = lamps.get(cid, [])
        side = pls[0]["access"]["side"]
        # lamps of one side, ordered along the street (projection on the direction of the gate row)
        q0 = np.asarray(pls[0]["access"]["q"])
        if len(ls) < 2:
            rep["chains_without_lamps"] += 1
            continue
        P = np.array([[it["e"], it["n"]] for it in ls])
        c0 = P.mean(0)
        _, _, vt = np.linalg.svd(P - c0)
        ax = vt[0]
        lat = (P - c0) @ np.array([-ax[1], ax[0]])
        sgn = np.sign(lat)
        keep = sgn >= 0 if (sgn >= 0).sum() >= (sgn < 0).sum() else sgn < 0
        if abs(lat).max() < 2.5:                             # all on one line already
            keep = np.ones(len(P), bool)
        idx = [i for i in np.argsort((P - c0) @ ax) if keep[i]]
        if len(idx) < 2:
            rep["chains_without_lamps"] += 1
            continue
        rep["chains"] += 1
        pts = [(P[i], float(ls[i]["z"]) + min(WIRE_H_M, _lamp_h(ls[i]["p"]) - 0.8)) for i in idx]
        for (a, za), (b, zb) in zip(pts, pts[1:]):
            L = float(np.hypot(*(b - a)))
            if 8.0 <= L <= 70.0:
                rep["tris"] += _wire(buf, a, za, b, zb, f"plotwire:{cid}", sag=0.025, half_w=0.016)
                rep["spans"] += 1
                rep["span_m"] += L
        for p in pls:                                        # service drop to the nearest wall of the house
            hp = p["house_polys"][0]
            j = min(range(len(pts)), key=lambda k: hp.distance(Point(*pts[k][0])))
            a, za = pts[j]
            d = hp.distance(Point(*a))
            if not (4.0 < d < 45.0):
                continue
            b = np.asarray(shapely.ops.nearest_points(hp, Point(*a))[0].coords[0])
            zb = zf(b) + min(DROP_H_HOUSE_M, max(p.get("house_h", 6.0) - 0.8, 2.6))
            rep["tris"] += _wire(buf, a, za - 0.25, b, zb, f"plotwire:{p['id']}", sag=0.035, half_w=0.009)
            rep["drops"] += 1
        _ = (side, q0)
    rep["span_m"] = round(rep["span_m"])
    report["street_wires"] = rep
    return rep


def _lamp_h(proto):
    for tok in proto.split("_"):
        if tok.endswith("m") and tok[:-1].isdigit():
            return float(tok[:-1])
    return 8.0


# ------------------------------------------------------------------------------------------------- build
SEE_THROUGH = ("picket", "chainlink", "bars", "brick_picket", "brick_bars", "picket_wood", "picket_raw",
               "picket_paint", "chainlink_galv", "panel_graphite", "panel_green", "stone_picket", "stone_bars")
HEDGE_SHARE = {"old": 0.34, "prl": 0.36, "new": 0.22}
BIG_TREE_SHARE = {"old": 0.6, "prl": 0.45, "new": 0.15}
AGE_TINT = {"old": (0.72, 0.16), "prl": (0.90, 0.09), "new": (1.0, 0.04)}      # mean albedo factor, spread (ageing;
                                                                               # ADR 0132: old 0.80 -> 0.72, review 0124
                                                                               # "tint starzenia z 5-10 m niewidoczny")
# ADR 0132: garden trees from the orthophoto crowns (streetscape.plot_canopy)
STREET_STRIP_M = 6.0          # crowns up to this far in front of the fence belong to the plot's street strip
STREET_TREE_CW_M = 3.0        # ... and a trunk there keeps this clear of the carriageway (a 2.55 m wide truck passes)
PC_R_TREE = 1.25              # crown radius from which a crown is a tree (plot_canopy.R_TREE_M)
NEAR_FRONT_M = 12.0           # ADR 0132 r4: plants up to this far from the plot's front edge are full volumes on High;
                              # further in they are the lite variants of Low (the truck never gets closer than the street)
INST_R_M = 2.3                # crown radius from which the tree is an instance of the region's tree library
INST_SPECIES = [("birch", 0.34), ("linden", 0.26), ("maple", 0.26), ("pine", 0.14)]   # WORKING_VALUE mix
# one model variant per species (r1 used all 3 x 5 species: every prototype x LOD in view is 1-3 instanced draws, the
# worst house-street camera on Low gained +17); yaw, height and lean still differ from tree to tree
INST_VARIANT = {"birch": 1, "linden": 0, "maple": 2, "pine": 1}
INST_H_M = {"birch": (8.0, 19.0), "linden": (8.0, 18.0), "maple": (7.5, 16.0), "pine": (11.0, 22.0)}
OVERGROWTH = {"old": (2, 4), "prl": (1, 3), "new": (0, 1)}      # shrubs through / over the fence per plot (min, max)


def _grade_approaches(buf, rp):
    """Resolve the actual LOD0 sill after facade and pavement emission, before chunking."""
    from .paved import EDGE_TOL_XY_M as tol
    plots = [p for p in rp["plots"] if p.get("approaches")]
    if not plots:
        return
    reveals, surfaces, edges = {}, {}, {}
    for part in buf.parts:
        if part.layer == "buildings" and part.mat == "reveal_plaster":
            reveals[part.src] = part.V
        elif part.layer == GROUND_LAYER:
            if part.src.endswith(":edge"):
                edges.setdefault(part.src[:-5], []).append(part.V)
            else:
                surfaces[part.src] = part.V
    for plot in plots:
        for st, line in plot["approaches"]:
            # House opening in buildings_mesh: two 2.25 m jambs, 1 m apart.
            tangent = np.array([-st["n"][1], st["n"][0]])
            corners = st["p"] + np.array([[-.5], [.5]]) * tangent
            sill = None
            for house in plot["houses"]:
                v = reveals.get(house)
                if v is None:
                    continue
                jambs = [v[np.linalg.norm(v[:, :2] - c, axis=1) <= tol, 2] for c in corners]
                if all(len(j) and abs(np.ptp(j) - 2.25) <= tol for j in jambs):
                    sill = min(jambs[0])
                    break
            if sill is None:
                continue
            for src in plot["approach_surfaces"]:
                if src not in surfaces:
                    continue
                # MeshBuf shares V between pavement and collision. Preserve the sidewalk
                # seam sampled by paved.build_meshes and interpolate along the wicket path.
                v = surfaces[src]
                pts = shapely.points(v[:, :2])
                near = shapely.dwithin(pts, line, PATH_W_M / 2 + tol)
                seam = near & shapely.dwithin(pts, rp["roads_poly"], tol)
                if not seam.any() or not shapely.dwithin(pts, Point(st["p"]), PATH_W_M / 2 + tol).any():
                    continue
                s = shapely.line_locate_point(line, pts[seam])
                start = s.mean()
                if line.length - start <= tol:
                    continue
                z0 = v[seam, 2].mean()

                def profile(xy):
                    points = shapely.points(xy)
                    t = (shapely.line_locate_point(line, points) - start) / (line.length - start)
                    return z0 + np.clip(t, 0, 1) * (sill - z0)

                mask = near & ~seam
                v[mask, 2] = profile(v[mask, :2])
                for edge in edges.get(src, []):
                    # Flush flange has two rows. Move the lower edge by the same delta.
                    top, bottom = np.split(edge, 2)
                    mask = shapely.dwithin(shapely.points(top[:, :2]), line, PATH_W_M / 2 + tol)
                    dz = profile(top[mask, :2]) - top[mask, 2]
                    top[mask, 2] += dz
                    bottom[mask, 2] += dz


def build(buf, rp, zf, surf_top, report, items=None, driveway_carriage=None, plant_zf=None, paving_zf=None):
    """Mesh every plot of the region plan into buf (layer `furniture`, material `plot_kit`; collision quads of the
    fences and closed gates; a paved strip over a grass verge / shoulder where the driveway crosses one).
    zf(xy) -> ground height (lawn / driveway surface), surf_top: furniture.SurfaceTop of the road meshes,
    plant_zf(xy) -> visible terrain for plants on the lawn. items: placed street furniture (lamp poles carry wires)."""
    import shapely.ops                                       # noqa: F401
    from roads.network import RURAL
    plant_zf = zf if plant_zf is None else plant_zf
    _grade_approaches(buf, rp)
    plots = rp["plots"]
    rep = {"plots": len(plots), "fence_m": {}, "gates": 0, "sliding_gates": 0, "wickets": 0, "drives": 0,
           "kerb_drops": sum(1 for d in rp["drops"] if not d.get("kerb_only")),          # driveways (ADR 0114)
           "crossing_kerb_drops": sum(1 for d in rp["drops"] if d.get("kerb_only")),     # pedestrian crossings (ADR 0237)
           "verge_overlays": 0, "thujas": 0, "spruces": 0, "fruit_trees": 0, "big_trees": 0, "shrubs": 0, "hedge_m": 0.0,
           "flower_cards": 0, "bins": 0, "tris": 0, "tris_low": 0, "tris_by": {}, "tris_by_low": {}, "instances": 0, "plot_m2_median": 0.0, "age": {}, "styles_front": {},
           "styles_side": {}, "access": rp.get("access_stats", {}), "crossing_kerb": rp.get("crossing_drops", {}), "fence_step_zone_hits": 0,
           "track_drives": sum(1 for p in plots if p.get("tracks")), "inst_trees": 0, "inst_trees_street": 0, "bushes": 0, "overgrowth": 0, "canopy": rp.get("canopy") is not None}
    keepout = []
    trees = []                                               # ADR 0132: grown garden trees -> region instances
    canopy = rp.get("canopy")
    used = np.zeros(len(canopy), bool) if canopy is not None else None
    # ADR 0163 (G7): when streetscape.plantings planned the greenery of the house streets, it owns the front hedge /
    # shrub strip of every plot (rp["front_green"]: plot id -> kind) and meshes the broadleaf garden trees itself
    # (rp["garden_trees"]: the crowns are only recorded here). Without the plan nothing below changes.
    fgreen = rp.get("front_green")
    gplan = rp.get("garden_trees")
    all_plots = shapely.unary_union([p["poly"] for p in plots]) if plots else Polygon()
    shapely.prepare(all_plots)
    roads_poly = rp.get("roads_poly")
    bpoly_all = rp.get("bpoly")
    verge_buffers = {}
    carriage_all = rp.get("carriage")
    for plot in plots:
        key, lay = plot["key"], plot["lay"]
        age = plot["age"]
        mean, spread = AGE_TINT[age]
        k0 = mean + spread * (hfloat(key, "tint") * 2 - 1)
        tint = (k0 * (1 + 0.04 * (hfloat(key, "tr") - 0.5)), k0, k0 * (1 - 0.05 * hfloat(key, "tb")))
        if plot.get("kit_tint"):
            tint = tuple(plot["kit_tint"])
        kit, col = Kit(tint), []
        src_id = f"plot:{plot['id']}"
        rep["age"][age] = rep["age"].get(age, 0) + 1
        rep["styles_front"][plot["front_style"]] = rep["styles_front"].get(plot["front_style"], 0) + 1
        rep["styles_side"][plot["side_style"]] = rep["styles_side"].get(plot["side_style"], 0) + 1
        zones = shapely.unary_union(plot.get("door_zones") or [Polygon()])
        kit.tag = "fence"
        bvar = block_variant(key) if rp.get("fence_variants") else None          # weathering-s24, opt-in per region
        if bvar is not None and any(r["style"] in BLOCK_VARIANT_STYLES for r in lay["runs"]):
            bfv = rep.setdefault("block_fence_variants", {})
            bfv[bvar["name"]] = bfv.get(bvar["name"], 0) + 1
        for r in lay["runs"]:
            fence_run(kit, r["style"], r["a"], r["b"], r["n"], r["h"], zf, key, col, lean_deg=LEAN_DEG[age], bvar=bvar)
            rep["fence_m"][r["style"]] = rep["fence_m"].get(r["style"], 0.0) + float(np.hypot(*(r["b"] - r["a"])))
            rep["fence_step_zone_hits"] += int(LineString([r["a"], r["b"]]).intersects(zones))
        rep["fence_stubs_dropped"] = rep.get("fence_stubs_dropped", 0) + int(lay.get("stubs_dropped", 0))
        gates = ([lay["gate"]] if lay["gate"] is not None else []) + ([lay["wicket"]] if lay["wicket"] is not None else []) + lay["wickets"]
        kit.tag = "gate"
        for g in gates:
            gate_geo(kit, g, plot["front_style"], plot["front_h"], max(zf(g["m"] - g["t"] * g["w"] / 2), zf(g["m"] + g["t"] * g["w"] / 2)),
                     (key, g["kind"], round(float(g["m"][0]), 1)), col)
            if g["kind"] == "wicket":
                rep["wickets"] += 1
            else:
                rep["gates"] += 1
                rep["sliding_gates"] += g["kind"] == "slide"
        fence_faces = len(kit.V)
        hard = [q for q in (plot.get("hard"),) if q is not None and not q.is_empty]
        hard_u = shapely.unary_union(hard + [zones]).buffer(0.35) if (hard or not zones.is_empty) else Polygon()
        keepout += hard
        if plot.get("drive") is not None and lay["gate"] is not None:
            rep["drives"] += 1
            dcol = bool(rp.get("driveway_paving_color"))
            acc = plot.get("access") or {}
            edge = driveway_carriage if acc.get("kind") == RURAL and driveway_carriage is not None else carriage_all
            vo = _verge_overlay(buf, plot, surf_top, src_id, zf, roads_poly, edge, driveway_color=dcol,
                                ground_zf=plant_zf, paving_zf=paving_zf, buffers=verge_buffers)
            rep["verge_overlays"] += vo
            if dcol and vo and plot.get("access") and plot["access"].get("walk") == "sidewalk_paving" and plot["access"].get("kind") == 0:
                rep["driveway_crossings"] = rep.get("driveway_crossings", 0) + 1
        # ---- garden
        poly = plot["poly"]
        foot = plot["foot"]
        free = poly.buffer(-0.9).difference(foot.buffer(1.0)).difference(hard_u)
        placed = []
        fr_ls = [LineString([e[0], e[1]]) for e in _edges(poly) if float(e[4] @ plot["front"]) > 0.7]

        def near(q):
            return bool(fr_ls) and min(l.distance(Point(*q)) for l in fr_ls) <= NEAR_FRONT_M

        def spot(tag, k, region, clear):
            if region.is_empty:
                return None
            x0, y0, x1, y1 = region.bounds
            for i in range(14):
                p = np.array([x0 + (x1 - x0) * hfloat(key, tag, k, i, "x"), y0 + (y1 - y0) * hfloat(key, tag, k, i, "y")])
                if region.contains(Point(*p)) and all(np.hypot(*(p - q)) > clear for q in placed):
                    placed.append(p)
                    return p
            return None
        if not free.is_empty:
            edges = _edges(poly)
            sideback = [e for e in edges if float(e[4] @ plot["front"]) < 0.7 and e[2] > 5.0]
            rows = []
            if hfloat(key, "thuja") < THUJA_ROW_SHARE[age] and sideback:
                rows.append(hpick(sorted(sideback, key=lambda e: -e[2])[:3], key, "thuja_e"))
                if hfloat(key, "thuja2") < 0.35 and len(sideback) > 1:
                    rows.append(hpick([e for e in sideback if e is not rows[0]], key, "thuja_e2"))
            if age == "new" and hfloat(key, "thuja_f") < 0.35:
                rows += [e for e in edges if float(e[4] @ plot["front"]) > 0.7][:1]
            kit.tag = "thuja_row"
            for ri, (a, b, L, t, n) in enumerate(rows):
                hb = 1.3 + 2.4 * hfloat(key, "thh", ri) ** 1.3          # the row's planting age: 1.3 - 3.7 m
                pitch = 0.72 + 0.34 * hfloat(key, "thp", ri)
                s0 = 0.9 + hfloat(key, "ths", ri) * 0.35 * L
                s1 = L - 0.9 - hfloat(key, "the", ri) * 0.25 * L
                s, k = s0, 0
                while s < s1 and k < THUJA_ROW_MAX:
                    k += 1
                    step = pitch * (0.8 + 0.4 * hfloat(key, "thd", ri, k))      # +-20 % spacing (review 0107 P1-r7-e)
                    p = a + t * s - n * (0.65 + 0.2 * hfloat(key, "tho", ri, k))
                    s += step
                    if hfloat(key, "thg", ri, k) < 0.07:                # a gap: one died and was dug out
                        continue
                    if not poly.buffer(-0.35).contains(Point(*p)) or foot.distance(Point(*p)) < 0.7 or hard_u.contains(Point(*p)):
                        continue
                    dead = hfloat(key, "thx", ri, k) < 0.04
                    hh = hb * (0.7 + 0.6 * hfloat(key, "thz", ri, k)) * (0.75 if dead else 1.0)     # +-30 % height
                    rr = (0.26 + 0.07 * hh) * (0.85 + 0.3 * hfloat(key, "thw", ri, k))
                    if near(p):
                        kit.low = False
                        thuja_lite(kit, p, plant_zf(p), hh, rr, (key, ri, k), dead, cards=2)
                        kit.low = "only"
                    thuja_lite(kit, p, plant_zf(p), hh, rr, (key, ri, k), dead)
                    kit.low = True
                    placed.append(p)
                    rep["thujas"] += 1
            # a clipped hedge behind the street fence (refs P08, P12: the hedge stands above the fence)
            fr_runs = [r for r in lay["runs"] if r["front"] and np.hypot(*(r["b"] - r["a"])) > 3.0]
            hedged = None
            kit.tag = "hedge"
            if fgreen is not None:                           # ADR 0163: plantings.front_gardens builds the front greenery
                hedged = fgreen.get(plot["id"], "none") != "none" or None
            elif fr_runs and plot["front_style"] in SEE_THROUGH and hfloat(key, "hedge") < HEDGE_SHARE[age] * 1.6 or \
                    fr_runs and hfloat(key, "hedge") < HEDGE_SHARE[age] * 0.5:
                hh = plot["front_h"] + (0.15 + 0.5 * hfloat(key, "hedge_h") if hfloat(key, "hedge_o") < 0.7 else -0.3)
                for r in fr_runs:
                    t = (r["b"] - r["a"]) / np.hypot(*(r["b"] - r["a"]))
                    c0, c1 = r["a"] + t * 0.35 - r["n"] * 0.55, r["b"] - t * 0.35 - r["n"] * 0.55
                    seg = LineString([c0, c1]).difference(hard_u.buffer(0.2))
                    for q in getattr(seg, "geoms", [seg]):
                        if q.geom_type == "LineString" and q.length > 1.5 and poly.contains(q):
                            q0, q1 = (np.asarray(x) for x in q.coords[:2])
                            rep["hedge_m"] += hedge(kit, q0, q1, r["n"], plant_zf, max(hh, 0.9), (key, "hdg", round(float(q0[0]), 1)))
                            hedged = True
            # perennials along the front wall of the house and, sometimes, behind the street fence
            kit.tag, kit.low = "flowers", False             # High only (ADR 0132): cards of 0.3 m
            hedge_e = max(_edges(plot["house_polys"][0]), key=lambda e: float(e[4] @ plot["front"]) * 10 + e[2] * 0.01)
            a, b, L, t, n = hedge_e
            if float(n @ plot["front"]) > 0.6 and hfloat(key, "bed") < 0.7:
                q0, q1 = a + t * (0.15 * L) + n * 0.55, a + t * (0.85 * L) + n * 0.55
                bed = LineString([q0, q1]).difference(hard_u.buffer(0.3))
                for seg in getattr(bed, "geoms", [bed]):
                    if seg.geom_type == "LineString" and seg.length > 1.2 and poly.contains(seg):
                        c0, c1 = (np.asarray(x) for x in seg.coords[:2])
                        rep["flower_cards"] += flower_bed(kit, c0, c1, plant_zf, (key, "bedh"))
            if fr_runs and not hedged and hfloat(key, "bed2") < (0.5 if age != "new" else 0.25):
                r = hpick(fr_runs, key, "bed2r")
                t = (r["b"] - r["a"]) / np.hypot(*(r["b"] - r["a"]))
                c0, c1 = r["a"] + t * 0.5 - r["n"] * 0.55, r["b"] - t * 0.5 - r["n"] * 0.55
                if not LineString([c0, c1]).intersects(hard_u) and poly.contains(LineString([c0, c1])):
                    rep["flower_cards"] += flower_bed(kit, c0, c1, plant_zf, (key, "bedf"))
            kit.low = True
            front_g = free.intersection(Polygon([*(np.asarray(poly.centroid.coords[0]) + plot["front"] * 200 + s * np.array([-plot["front"][1], plot["front"][0]]) * 200 for s in (-1, 1)),
                                                 *(np.asarray(foot.centroid.coords[0]) + s * np.array([-plot["front"][1], plot["front"][0]]) * 200 for s in (1, -1))]))
            back_g = free.difference(front_g).buffer(-1.2)
            # ---- trees and tall shrubs (ADR 0132, review 0124 P1-a: the reference streets are full of crowns taller
            # than the houses and of shrubs along the fences; ADR 0124 had 15 trees on 99 plots)
            n_shrub_rule = 4 + int(hfloat(key, "nshrub") * 6)
            if canopy is not None:
                # DATA: the crowns the orthophoto shows on this plot and on the strip between its fence and the road
                # (streetscape.plot_canopy). Radius -> kind: >= INST_R_M a grown tree (instance of the region's tree
                # library: wind, LODs, impostor), >= R_TREE_M a small tree, below a shrub; conifers stay in the kit.
                x0, y0, x1, y1 = poly.buffer(STREET_STRIP_M).bounds
                idx = np.nonzero((canopy[:, 0] >= x0) & (canopy[:, 0] <= x1) & (canopy[:, 1] >= y0) & (canopy[:, 1] <= y1) & ~used)[0]
                idx = idx[np.argsort(-canopy[idx, 2], kind="stable")]
                cnt = {"inst": 0, "small": 0, "spruce": 0, "bush": 0}
                pin = poly.buffer(-0.5)
                gate_strip = None
                if lay["gate"] is not None:
                    g_ = lay["gate"]
                    gate_strip = LineString([g_["m"] - g_["n"] * 1.0, g_["m"] + g_["n"] * 30.0]).buffer(g_["w"] / 2 + 1.2, cap_style="flat")
                for ci in idx:
                    cx_, cy_, cr_, con_ = float(canopy[ci, 0]), float(canopy[ci, 1]), float(canopy[ci, 2]), canopy[ci, 3] > 0.5
                    p0 = np.array([cx_, cy_])
                    pt = Point(cx_, cy_)
                    in_plot = poly.contains(pt)
                    if not in_plot:
                        # the strip in front of the fence: outside every plot, towards the street, off the road surfaces
                        if all_plots.contains(pt) or float((p0 - np.asarray(poly.centroid.coords[0])) @ plot["front"]) < 0 \
                                or poly.distance(pt) > STREET_STRIP_M or cr_ < PC_R_TREE or con_:
                            continue
                        if roads_poly is not None and roads_poly.distance(pt) < 0.8:
                            continue
                        if carriage_all is not None and carriage_all.distance(pt) < STREET_TREE_CW_M:
                            continue
                        if bpoly_all is not None and bpoly_all.distance(pt) < 2.0:
                            continue
                        if gate_strip is not None and gate_strip.contains(pt):
                            continue
                        p = p0
                    else:
                        clear = 1.8 if cr_ >= PC_R_TREE else 0.8
                        p = None
                        for d_ in (0.0, 0.8, 1.6, 2.4):      # the trunk: off the house, the driveway and the fence line
                            for a_ in range(8 if d_ else 1):
                                q = p0 + d_ * np.array([math.cos(a_ * 0.7854), math.sin(a_ * 0.7854)])
                                qp = Point(*q)
                                if pin.contains(qp) and foot.distance(qp) >= clear and not hard_u.contains(qp) \
                                        and (bpoly_all is None or bpoly_all.distance(qp) >= clear):
                                    p = q
                                    break
                            if p is not None:
                                break
                        if p is None:
                            continue
                    if any(np.hypot(*(p - q)) < 1.2 for q in placed):
                        continue
                    kk = (key, "cn", round(cx_, 1), round(cy_, 1))
                    if gplan is not None and not con_ and cr_ >= PC_R_TREE:
                        if cnt["inst"] + cnt["small"] >= 16:
                            continue
                        gplan.append({"plot": plot["id"], "key": kk, "p": p, "r": cr_, "in_plot": bool(in_plot), "near": near(p),
                                      "kind": "broadleaf", "luma": float(canopy[ci, 4]) if canopy.shape[1] > 4 else 255.0})
                        cnt["small"] += 1
                        used[ci] = True
                        placed.append(p)
                        continue
                    if gplan is not None:                    # recorded for the density check; meshed below as before
                        gplan.append({"plot": plot["id"], "key": kk, "p": p, "r": cr_, "in_plot": bool(in_plot), "near": near(p),
                                      "kind": "conifer" if cr_ >= PC_R_TREE else ("thuja" if con_ else "shrub"), "meshed": True})
                    if con_ and cr_ >= PC_R_TREE:
                        if cnt["spruce"] >= 5:
                            continue
                        kit.tag = "spruce"
                        h = min(3.2 + 3.4 * cr_, 15.0) * (0.9 + 0.2 * hfloat(kk, "h"))
                        spruce(kit, p, plant_zf(p), h, kk, close=spruce_near_road(p, h, carriage_all))
                        cnt["spruce"] += 1
                        rep["spruces"] += 1
                    elif con_:
                        if cnt["bush"] >= 10:
                            continue
                        hh = 1.8 + 1.6 * hfloat(kk, "h")
                        kit.tag = "thuja_single"
                        if near(p):
                            kit.low = False
                            thuja(kit, p, plant_zf(p), hh, (0.26 + 0.07 * hh) * (0.9 + 0.3 * hfloat(kk, "w")), kk)
                            kit.low = "only"
                        thuja_lite(kit, p, plant_zf(p), hh, (0.26 + 0.07 * hh) * (0.9 + 0.3 * hfloat(kk, "w")), kk, core=False)
                        kit.low = True
                        cnt["bush"] += 1
                        rep["thujas"] += 1
                    elif cr_ >= INST_R_M:
                        if cnt["inst"] >= 8:
                            continue
                        sp = _pick_w(INST_SPECIES, kk, "sp")
                        lo_, hi_ = INST_H_M[sp]
                        trees.append({"p": f"tree_{sp}", "v": INST_VARIANT[sp], "e": round(float(p[0]), 2),
                                      "n": round(float(p[1]), 2), "z": round(float(plant_zf(p)), 2),
                                      "h": round(float(min(max(3.6 * cr_ + 3.0, lo_), hi_)), 1),
                                      "yaw": round(hfloat(kk, "yaw") * 6.2832, 3), "lean": round(hfloat(kk, "lean") * 0.05, 3),
                                      "src": f"{src_id}:canopy", "tier": "high"})
                        cnt["inst"] += 1
                        rep["inst_trees"] += 1
                        rep["inst_trees_street"] += int(not in_plot)
                    elif cr_ >= PC_R_TREE:
                        if cnt["small"] >= 8 or not in_plot:
                            continue
                        kit.tag = "small_tree"
                        sc_ = 0.70 + 0.60 * hfloat(kk, "fsc")
                        fh_ = min(max(min(max(1.7 + 1.5 * cr_, 3.2), 5.6) * sc_, 2.7), 6.2)
                        fr_ = min(max(cr_ * sc_, 0.95), 2.3)
                        if near(p):
                            kit.low = False
                            fruit_tree(kit, p, plant_zf(p), fh_, kk, r=fr_)
                            kit.low = "only"
                        fruit_tree_lite(kit, p, plant_zf(p), fh_, kk, r=fr_)
                        kit.low = True
                        cnt["small"] += 1
                        rep["fruit_trees"] += 1
                    else:
                        if cnt["bush"] >= 10 or not in_plot:
                            continue
                        kit.tag, kit.low = "bush", False     # High only: under-storey of the gardens
                        (bush if near(p) else bush_lite)(kit, p, plant_zf(p), cr_ * 1.05,
                                                         min(max(1.0 + 1.2 * cr_ + 0.5 * hfloat(kk, "h"), 1.2), 2.6), kk,
                                                         red=hfloat(kk, "red") < 0.12)
                        kit.low = True
                        cnt["bush"] += 1
                        rep["bushes"] += 1
                    used[ci] = True
                    placed.append(p)
                n_shrub_rule = 2 + int(hfloat(key, "nshrub") * 3)          # the rest is on the orthophoto
            else:
                # RULE (no canopy product for the region): shares by age class, as ADR 0124
                if hfloat(key, "big") < BIG_TREE_SHARE[age] and poly.area > 380.0:
                    for k in range(1 + int(hfloat(key, "nbig") < 0.3)):
                        reg = back_g.buffer(-1.5) if hfloat(key, "big_w", k) < 0.65 else front_g.buffer(-2.2)
                        reg = reg.difference(foot.buffer(3.5))
                        p = spot("big", k, reg, 6.0)
                        if p is not None:
                            sp = _pick_w(INST_SPECIES, key, "bsp", k)
                            trees.append({"p": f"tree_{sp}", "v": INST_VARIANT[sp], "e": round(float(p[0]), 2),
                                          "n": round(float(p[1]), 2), "z": round(float(plant_zf(p)), 2),
                                          "h": round(9.0 + 7.0 * hfloat(key, "big_h", k), 1),
                                          "yaw": round(hfloat(key, "byaw", k) * 6.2832, 3), "lean": 0.02, "src": f"{src_id}:rule", "tier": "high"})
                            rep["inst_trees"] += 1
                if hfloat(key, "spruce") < SPRUCE_SHARE[age]:
                    for k in range(1 + int(hfloat(key, "nspruce") < 0.3)):
                        reg = front_g.buffer(-1.6) if hfloat(key, "spr_w", k) < 0.6 else back_g.buffer(-0.6)
                        p = spot("spruce", k, reg, 4.0)
                        if p is not None:
                            hh = (2.5 + 2.5 * hfloat(key, "sprh", k)) if age == "new" else (4.0 + 6.0 * hfloat(key, "sprh", k))
                            kit.tag = "spruce"
                            spruce(kit, p, plant_zf(p), hh, (key, "spr", k), close=spruce_near_road(p, hh, carriage_all))
                            rep["spruces"] += 1
                if hfloat(key, "tree") < FRUIT_SHARE[age] and poly.area > 250.0:
                    for k in range(1 + int(hfloat(key, "ntree") * (4 if age == "old" else 3))):
                        p = spot("tree", k, back_g.buffer(-0.8), 4.2)
                        if p is not None:
                            kit.tag = "small_tree"
                            fk_ = (key, "ft", k)
                            fh_ = min(max((3.0 + 1.4 * hfloat(key, "tree_h", k)) * (0.70 + 0.60 * hfloat(fk_, "fsc")), 2.7), 6.2)
                            if near(p):
                                kit.low = False
                                fruit_tree(kit, p, plant_zf(p), fh_, fk_)
                                kit.low = "only"
                            fruit_tree_lite(kit, p, plant_zf(p), fh_, fk_)
                            kit.low = True
                            rep["fruit_trees"] += 1
            # ---- shrubs growing through and over the fence (refs P08, P09, P12, C04; review 0124 P1-a: "krzewy
            # zarastajace ploty", at most a third of the spans): a rule by age class, on the runs without a hedge
            runs_o = [r for r in lay["runs"] if np.hypot(*(r["b"] - r["a"])) > 4.0 and not (hedged and r["front"])]
            n_over = int(OVERGROWTH[age][0] + hfloat(key, "ovn") * (OVERGROWTH[age][1] - OVERGROWTH[age][0] + 0.999))
            cover = {}
            for k in range(n_over if runs_o else 0):
                fr_o = [r for r in runs_o if r["front"]]
                r = hpick(fr_o, key, "ovr", k) if fr_o and hfloat(key, "ovf", k) < 0.65 else hpick(runs_o, key, "ovr2", k)
                Lr = float(np.hypot(*(r["b"] - r["a"])))
                tr_ = (r["b"] - r["a"]) / Lr
                rr = 0.75 + 0.6 * hfloat(key, "ovw", k)
                rid_ = id(r)
                if cover.get(rid_, 0.0) + 2 * rr > Lr / 3.0:
                    continue
                s_ = rr + 0.3 + hfloat(key, "ovs", k) * max(Lr - 2 * rr - 0.6, 0.1)
                p = r["a"] + tr_ * s_ - r["n"] * (0.30 + 0.25 * hfloat(key, "ovd", k))
                qp = Point(*p)
                if not poly.buffer(-0.1).contains(qp) or hard_u.distance(qp) < rr * 0.6 or foot.distance(qp) < rr + 0.3 \
                        or any(np.hypot(*(p - q)) < rr + 0.5 for q in placed):
                    continue
                kit.tag, kit.low = "overgrowth", False       # High only
                (bush if near(p) else bush_lite)(kit, p, plant_zf(p), rr, r["h"] + 0.25 + 0.9 * hfloat(key, "ovh", k), (key, "ov", k),
                                                 red=hfloat(key, "ovc", k) < 0.1)
                kit.low = True
                cover[rid_] = cover.get(rid_, 0.0) + 2 * rr
                placed.append(p)
                rep["overgrowth"] += 1
            near_fence = free.difference(poly.buffer(-2.4))
            near_house = free.intersection(foot.buffer(2.4))
            for k in range(n_shrub_rule):
                reg = near_house if hfloat(key, "shrub_where", k) < 0.4 and not near_house.is_empty else near_fence
                p = spot("shrub", k, reg, 1.4)
                if p is not None:
                    kit.tag, kit.low = "shrub", False        # High only
                    if near(p):
                        shrub(kit, p, plant_zf(p), 0.8 + 1.1 * hfloat(key, "shrub_h", k), (key, "shr", k))
                    else:
                        _h = 0.8 + 1.1 * hfloat(key, "shrub_h", k)
                        _red = hfloat((key, "shr", k), "sh") >= 0.7
                        _wm, _hm = PK.SPRITE_M["shrub_b" if _red else "shrub_a"]
                        bush_lite(kit, p, plant_zf(p), 0.5 * _wm * _h / _hm, _h, (key, "shr", k), red=_red)
                    kit.low = True
                    rep["shrubs"] += 1
        # bins inside the fence next to the gate (collection day is a walk of two metres)
        g = lay["gate"] or lay["wicket"]
        if g is not None and hfloat(key, "bins") < 0.8:
            sx = 1.0 if hfloat(key, "bins_s") < 0.5 else -1.0
            t = g["t"] * sx
            p = g["m"] + t * (g["w"] / 2 + 2 * g["ph"] + 0.45) - g["n"] * 0.55
            inner = poly.buffer(-0.3)
            ok = inner.contains(Point(*p)) and inner.contains(Point(*(p + t * 1.4)))
            position = (p, t) if ok and not hard_u.buffer(-0.3).contains(Point(*p)) else None
            if position is not None and rp.get("bin_clearance"):
                # Repair existing rows without adding bins to previously empty yards.
                blocked = shapely.unary_union(hard + [zones, foot])
                faces = kit.V[:fence_faces]
                count = bin_count(key)
                position = bin_row_position(g, sx, count, poly, blocked, faces, col)
                if position is None:
                    position = bin_row_position(g, -sx, count, poly, blocked, faces, col)
            if position is not None:
                p, t = position
                kit.tag = "bins"
                rep["bins"] += bins(kit, p, t, zf(p), key)
        o = kit.out()
        if o is not None:
            uv1 = kit.out_uv1()
            buf.add(KIT_LAYER, "plot_kit", o[0], o[1], o[2], src=src_id, COL=o[3], **({"UV1": uv1} if uv1 is not None else {}))
            rep["tris"] += len(o[2])
        o = kit.out(low=True)
        if o is not None:
            uv1 = kit.out_uv1(low=True)
            buf.add(KIT_LAYER_LOW, "plot_kit", o[0], o[1], o[2], src=src_id, COL=o[3], **({"UV1": uv1} if uv1 is not None else {}))
            rep["tris_low"] += len(o[2])
        for k_, v_ in kit.by.items():
            rep["tris_by"][k_] = rep["tris_by"].get(k_, 0) + v_
        for k_, v_ in kit.by_low.items():
            rep["tris_by_low"][k_] = rep["tris_by_low"].get(k_, 0) + v_
        for a, b, z0, z1 in col:
            V = np.array([[*a, z0], [*b, z0], [*b, z1], [*a, z1]])
            buf.add("collision", "collision_fence", V, V[:, :2], [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)], src=src_id)
    if items is not None:
        street_wires(buf, rp, items, zf, rep)
    rep["hedge_m"] = round(rep["hedge_m"])
    rep["list"] = [{"id": p["id"], "age": p["age"], "front": p["front_style"], "side": p["side_style"],
                    "c": [round(float(v), 1) for v in p["poly"].centroid.coords[0]],
                    "gate": None if p["lay"]["gate"] is None else {
                        "m": [round(float(v), 2) for v in p["lay"]["gate"]["m"]],
                        "n": [round(float(v), 3) for v in p["lay"]["gate"]["n"]], "kind": p["lay"]["gate"]["kind"]},
                    "wicket": None if p["lay"]["wicket"] is None else {
                        "m": [round(float(v), 2) for v in p["lay"]["wicket"]["m"]],
                        "n": [round(float(v), 3) for v in p["lay"]["wicket"]["n"]]},
                    "door": [[round(float(v), 2) for v in st["p"]] + [round(float(v), 3) for v in st["n"]] for st in p.get("steps") or []],
                    "access": None if p.get("access") is None else {"d_cw": round(p["access"]["d_cw"], 2),
                                                                    "walk": p["access"]["walk"], "chain": p["access"]["chain"],
                                                                    "q": [round(float(v), 2) for v in p["access"]["q"]],
                                                                    "kerbed": bool(p["access"].get("kerbed"))}}
                   for p in plots]
    rep["fence_m"] = {k: round(v) for k, v in sorted(rep["fence_m"].items())}
    rep["plot_m2_median"] = round(float(np.median([p["poly"].area for p in plots])), 1) if plots else 0.0
    report["plots"] = rep
    return {"keepout": keepout, "lawns": [p["lawn"] for p in plots if p.get("lawn") is not None], "plots": plots, "trees": trees}


# axis-driveway-s24 (critic build #10 pkt 7): every plot driveway was `yard_paving` whatever the plot (ADR 0114 budget),
# although region_plan draws plot["surface"] ("paving" / "gravel", SURFACE_BY_AGE: old plots mostly gravel); the light
# grey block paving of 86 driveways read as white smears over the verges of a village street. The drive and its verge
# crossing now follow the plot surface; gravel adds the existing `yard_gravel` (BDOT yards) to the plot ground layer of a
# chunk with a gravel driveway (+1 draw there, measured in the VQA stats).
DRIVE_GRAVEL_MAT = "yard_gravel"
# Block-paved crossings of a rural verge end in a concrete edging along both sides (obrzeze 8 x 30 cm, top 3 cm over the
# paving - roads.standards EDGING_W / EDGING_H), not on the asphalt edge (the paving meets the carriageway flush).
CROSS_EDGE_ROAD_CLEAR_M = 0.35
CROSS_EDGE_PARALLEL = 0.97      # |cos| of a side to the crossing axis (r2: 0.85 also edged the oblique corner filler)


def drive_mat(plot):
    """Surface material of a plot driveway and of its verge crossing (axis-driveway-s24)."""
    return DRIVE_GRAVEL_MAT if plot.get("surface") == "gravel" else DRIVE_MAT


def _crossing_edging(buf, poly, V, T, a, carriage, src, mat=DRIVE_MAT, zf=None, apron=None):
    """Sides of a verge crossing (boundary runs parallel to the crossing axis `a`), stopped CROSS_EDGE_ROAD_CLEAR_M short
    of the carriageway; heights from the crossing boundary. Block paving: concrete edging (top EDGING_H over the
    paving, EDGING_W wide) whose outer face runs down to the ground (the crossing ramps over a filled ditch: a culvert
    head instead of a slab edge in the air). Gravel: a battered gravel skirt to the ground (1 : 1.5). UV0 = (metres
    along, metres down) so the faces carry the texture at its scale. apron: the plot's paved drive - no side where the
    crossing runs on into it (r2: an edging lay across the seam like a dropped pipe). Returns the triangle count."""
    from roads import standards as S
    ring = np.asarray(poly.exterior.coords)
    if not poly.exterior.is_ccw:
        ring = ring[::-1]
    Vs, Us, Ts = [], [], []
    nb = 0
    for k in range(len(ring) - 1):
        p0, p1 = ring[k], ring[k + 1]
        dv = p1 - p0
        L = float(np.hypot(*dv))
        if L < 0.5 or abs(float(dv @ a)) / L < CROSS_EDGE_PARALLEL:
            continue
        d = dv / L
        out = np.array([d[1], -d[0]])                       # right of travel = outside for a CCW ring
        ss = (V[:, :2] - p0) @ d
        transverse = (V[:, :2] - p0) @ out
        side = (np.abs(transverse) < 0.001) & (ss >= -0.001) & (ss <= L + 0.001)
        if side.sum() < 2:
            continue
        order = np.argsort(ss[side])
        s0 = np.clip(ss[side][order], 0, L)
        # Include the surface's actual boundary breaks. Using a nearest 2-D vertex
        # copied heights from the inside of the strip, producing blocks along its edge.
        sa = np.unique(s0) if len(T) else np.linspace(0, L, max(1, int(math.ceil(L / 0.5))) + 1)
        P = p0 + sa[:, None] * d
        keep = shapely.distance(shapely.points(P), carriage) > CROSS_EDGE_ROAD_CLEAR_M
        if apron is not None and not apron.is_empty:      # r3: not where the apron lies beside the side (seam)
            keep &= shapely.distance(shapely.points(P + out * 0.3), apron) > 0.25
        spans = np.flatnonzero(keep[:-1] & keep[1:] & (np.diff(sa) > 1e-6))
        if not len(spans):
            continue
        used = np.unique(np.concatenate([spans, spans + 1]))
        spans = np.searchsorted(used, np.column_stack([spans, spans + 1]))
        P, sa = P[used], sa[used]
        z = np.interp(sa, s0, V[side, 2][order])
        zg = np.array([zf(q) for q in P]) if zf is not None else z - S.PAVED_FLANGE
        n = len(P)
        if mat == DRIVE_MAT:
            ew, top = S.EDGING_W, z + S.EDGING_H
            foot = np.minimum(z - S.PAVED_FLANGE, zg - 0.05)
            rows = [np.column_stack([P, z]), np.column_stack([P, top]), np.column_stack([P + out * ew, top]),
                    np.column_stack([P + out * ew, foot])]
            vv = [np.zeros(n), np.full(n, S.EDGING_H), np.full(n, S.EDGING_H + ew), S.EDGING_H + ew + (top - foot)]
        else:
            drop_ = np.maximum(z - zg, 0.0) + 0.05
            rows = [np.column_stack([P, z]), np.column_stack([P + out * (drop_ * S.EMBANKMENT_SLOPE)[:, None], z - drop_])]
            vv = [np.zeros(n), drop_ * 1.8]
        for r in range(len(rows) - 1):
            a0_, b0_ = nb + r * n, nb + (r + 1) * n
            for i, j in spans:
                Ts += [(a0_ + i, b0_ + j, a0_ + j), (a0_ + i, b0_ + i, b0_ + j)]
        Vs.append(np.vstack(rows))
        Us.append(np.column_stack([np.tile(sa, len(rows)), np.concatenate(vv)]))
        nb += len(rows) * n
    if not Ts:
        return 0
    emat = "curb_concrete" if mat == DRIVE_MAT else mat
    buf.add(GROUND_LAYER, emat, np.concatenate(Vs), np.concatenate(Us), np.asarray(Ts), src=src + ":edge")
    return len(Ts)


def crossing_keepout(rp, pad=0.35):
    """axis-driveway-s24: plan footprint of every driveway crossing (gate -> carriageway edge, gate width + 2 x pad),
    where the verge flora (streetscape.verge_flora.build) puts no card: tall forbs of the ditch stood on the paving and
    read as sticks poking through it in the mirror (critic build #10 pkt 7)."""
    strips = []
    for plot in rp.get("plots", ()):
        acc = plot.get("access")
        g = plot.get("lay", {}).get("gate")
        if acc is None or g is None:
            continue
        m, n = np.asarray(g["m"], float), np.asarray(g["n"], float)
        if acc.get("cross") is not None:
            pe, q = (np.asarray(v, float) for v in acc["cross"])
            u = (q - pe) / max(float(np.hypot(*(q - pe))), 1e-6)
            strips.append(LineString([pe - u * 0.6, q + u * 0.6]).buffer(float(g["w"]) / 2 + pad, cap_style="flat"))
            strips.append(LineString([m - n * 0.3, pe + n * 0.6]).buffer(float(g["w"]) / 2 + pad, cap_style="flat"))
            continue
        strips.append(LineString([m - n * 0.3, m + n * (float(acc["d_cw"]) + 0.6)]).buffer(float(g["w"]) / 2 + pad, cap_style="flat"))
    return shapely.unary_union(strips) if strips else None


def _paved_footway(acc):
    from roads.network import URBAN

    return acc.get("walk") == "sidewalk_paving" and acc.get("kind") == URBAN


def _contrast_crossing(plot, acc, driveway_color):
    return bool(driveway_color and _paved_footway(acc) and hfloat(str(plot["key"]), "drvcross") < DRIVE_CROSS_SHARE)


def _verge_overlay(buf, plot, surf_top, src_id, zf=None, roads_poly=None, carriage=None, driveway_color=False,
                   ground_zf=None, paving_zf=None, buffers=None):
    """Between the gate apron (a paved item, cut at the road footprint) and the carriageway the driveway crosses
    whatever the road profile has there: a footway (stays as it is, lowered with the kerb — or paved in contrasting
    `driveway_paving_red` from the gate line to the kerb when `driveway_color` is enabled via `pavement_rules`),
    a grass verge / gravel shoulder, or the battered edge of the footprint with no surface at all. Pave that stretch.
    ADR 0124 (review 0114 P1-r8-a / b): the strip is a POLYGON - the driveway width clipped to the road footprint
    (+0.35 m of overlap onto the apron: no line of grass between the two) MINUS the carriageway and the kerb stone,
    so no paver lies on the asphalt, the lowered kerb stays a kerb, and the edge along the kerb is its true line
    instead of a staircase of grid cells. Draped 2 cm over the road-side surface, on the apron surface outside it."""
    from roads import standards as S
    from roads.network import RURAL
    from . import paved as PV
    acc = plot.get("access")
    if acc is None or surf_top is None or roads_poly is None or carriage is None:
        return 0
    footway = _paved_footway(acc)
    cross_drive = _contrast_crossing(plot, acc, driveway_color)
    if footway and not cross_drive:
        # paved_items owns the apron up to the sidewalk outline. No second surface crosses this seam.
        return 0
    g = plot["lay"]["gate"]
    m, n = g["m"], g["n"]
    L = acc["d_cw"]
    rural = acc.get("kind") == RURAL
    # The final footprint is snapped to a 1 cm grid. Leave clearance for that error.
    # Both carriage variants and the road footprint live throughout this build.
    def buffered(geom, distance):
        if buffers is None:
            return geom.buffer(distance)
        key = (id(geom), distance)
        if key not in buffers:
            buffers[key] = geom.buffer(distance)
        return buffers[key]

    band = KERB_BAND_M if acc.get("kerbed") else (0.008 if rural else 0.02)
    # ADR 0349 (neon-paving-s24, uwaga lidera): kontrastowy zjazd tylko na ~DRIVE_CROSS_SHARE bram (reszta = ta sama szara
    # kostka chodnika, z lekko obnizonym krawieznikiem), szerokosc = brama 3-4,5 m (WORKING_VALUE), nie szerzej.
    if cross_drive:
        w_eff = float(min(max(g["w"], 3.0), 4.5))
        strip = LineString([m - n * 0.05, m + n * (L + 1.0)]).buffer(w_eff / 2, cap_style="flat")
        # tylko chodnik/nawierzchnia drogi (kerb -> tylna krawedz chodnika), nie caly podjazd do bramy (diagnoza: pas
        # mial dlugosc do ~10 m); dalej zostaje zwykly `yard_paving` podjazdu
        zone = strip.intersection(buffered(roads_poly, 0.10)).difference(buffered(carriage, band))
    elif acc.get("cross") is not None:
        # axis-driveway-s24: square to the road from where the gate ray enters the footprint (_perpendicular_crossing),
        # plus the short piece of the gate ray over the footprint edge (no grass wedge between the apron and the strip)
        pe, q_ = (np.asarray(v, float) for v in acc["cross"])
        u_ = (q_ - pe) / max(float(np.hypot(*(q_ - pe))), 1e-6)
        tn_ = np.array([-n[1], n[0]]) * g["w"] / 2           # gate ray half width
        tu_ = np.array([-u_[1], u_[0]]) * g["w"] / 2         # crossing half width
        hull = shapely.MultiPoint([tuple(pe + tn_), tuple(pe - tn_), tuple(pe + tu_), tuple(pe - tu_)]).convex_hull
        strip = shapely.unary_union([LineString([pe - u_ * 0.6, q_ + u_ * 1.0]).buffer(g["w"] / 2, cap_style="flat"), hull])
        # only over the road footprint: the plot apron (paved_items, cut at the footprint) owns the ground behind it
        zone = strip.intersection(buffered(roads_poly, 0.02)).difference(buffered(carriage, band))
    else:
        strip = LineString([m + n * 0.02, m + n * (L + 1.0)]).buffer(g["w"] / 2, cap_style="flat")
        zone = strip.intersection(buffered(roads_poly, 0.35)).difference(buffered(carriage, band))
    if rural:
        # Keep the asphalt edge from the actual footprint as a constraint in
        # triangulation. Rounding / simplification can cut across the asphalt toe.
        polys = [q for q in shapely.get_parts(zone) if q.geom_type == "Polygon" and q.area > 0.15]
    else:
        polys = _polys(zone, 0.15, simplify=0.01)
    polys = [q for q in polys if q.distance(Point(*m)) < L + 0.5]
    # ruled surface frame: origin + direction from the apron towards the carriageway
    o_ax, a_ax = (pe, u_) if (acc.get("cross") is not None and not cross_drive) else (m, n)
    dbg_at = os.environ.get("KAMION_DBG_DRIVE_AT")      # axis-driveway-s24: "e,n,r" - report the crossings near a point
    dbg = bool(dbg_at) and float(np.hypot(*(m - np.array([float(v) for v in dbg_at.split(",")[:2]])))) < float(dbg_at.split(",")[2])
    if dbg:
        print("DBG_DRIVE_AT", src_id, "m", np.round(m, 2).tolist(), "n", np.round(n, 3).tolist(), "w", round(float(g["w"]), 2),
              "acc", {k: (round(v, 2) if isinstance(v, float) else v) for k, v in acc.items() if k != "q"},
              "polys", [(round(q.area, 2), np.round(q.bounds, 2).tolist()) for q in polys], flush=True)
    if cross_drive and os.environ.get("KAMION_DBG_DRIVE"):
        for q in polys:
            r_ = q.minimum_rotated_rectangle.exterior.coords
            d1, d2 = np.hypot(r_[1][0] - r_[0][0], r_[1][1] - r_[0][1]), np.hypot(r_[2][0] - r_[1][0], r_[2][1] - r_[1][1])
            print("DBG_DRIVE", src_id, "gw", round(float(g["w"]), 2), "rect", round(float(d1), 2), round(float(d2), 2), flush=True)
    done = 0
    for poly in polys:
        T2 = PV.triangulate(poly, 0.5)
        if not len(T2):
            continue
        P = T2.reshape(-1, 2)
        q = np.round(P * 1000).astype(np.int64)
        u, first, inv = np.unique(q, axis=0, return_index=True, return_inverse=True)
        P = P[first]
        T = inv.ravel().reshape(-1, 3)
        top = np.array([surf_top.top(float(x), float(y)) for x, y in P])
        inside = shapely.contains(roads_poly, shapely.points(P))
        # The final asphalt toe is the inner boundary of the rural strip. Reduce its lift
        # at that seam and keep the full lift where the paving covers the shoulder.
        distance = shapely.distance(shapely.points(P), carriage) if rural else None
        if rural:
            inside |= distance <= 0.03
        on_road = np.isfinite(top) & inside
        if cross_drive:
            Z = np.array([top[i] + DRIVE_CROSS_LIFT_M if on_road[i] else zf(P[i]) + S.PAVED_LIFT + DRIVE_CROSS_LIFT_M
                          for i in range(len(P))])
        else:
            Z = np.array([top[i] if on_road[i] else zf(P[i]) for i in range(len(P))]) + 0.02
            if rural:
                Z[on_road] -= 0.017 * np.clip(1.0 - distance[on_road] / 0.20, 0.0, 1.0)
        # ADR 0124 r2 (r1: a wedge of grass between this strip and the apron on driveways oblique to the road,
        # `r16_kerb_0`): outside the road surfaces the strip lay 2 cm over the INTERPOLATED ground, and the terrain
        # mesh (1 m / 2 m grid, other triangle split) came through it on the batter of the footprint edge. There the
        # strip is now a ruled surface along the driveway (kerb side -> apron side), never lower than the highest
        # ground sample within 0.8 m + 3 cm.
        un = (P - o_ax) @ a_ax
        free = ~on_road
        if free.any() and on_road.any():
            u_in = float(un[on_road].max())                      # last vertex on a road surface, along the driveway
            u_out = float(un.max())
            tt = np.array([-a_ax[1], a_ax[0]])
            pad = (S.PAVED_LIFT + DRIVE_CROSS_LIFT_M + 0.01) if cross_drive else 0.03
            rural_x = acc.get("cross") is not None and not cross_drive
            u_min = float(un.min())
            for i in np.nonzero(free)[0]:
                s_ = float((P[i] - o_ax) @ tt)
                if rural_x:
                    # axis-driveway-s24: the old footprint (pass 1, ditch unfilled) is wider than the filled crossing
                    # profile; there the crossing ramps from the road surface down / up to the ground at the apron end
                    # (it stayed at road height and floated, or folded into the apron). Never under the ground.
                    near_i = on_road & (np.abs((P - o_ax) @ tt - s_) < 0.6)
                    za = float(Z[near_i][np.argmin(un[near_i])]) if near_i.any() else Z[i]
                    ua = float(un[near_i].min()) if near_i.any() else float(un[on_road].min())
                    zb = zf(o_ax + tt * s_ + a_ax * u_min) + 0.02
                    f = min(max((ua - un[i]) / max(ua - u_min, 0.05), 0.0), 1.0)
                    Z[i] = max(za + (zb - za) * f, zf(P[i]) + 0.015)
                    continue
                near_i = on_road & (np.abs((P - o_ax) @ tt - s_) < 0.6)
                za = float(Z[near_i][np.argmax(un[near_i])]) if near_i.any() else Z[i]
                ua = float(un[near_i].max()) if near_i.any() else u_in
                zb = zf(o_ax + tt * s_ + a_ax * u_out) + pad
                f = min(max((un[i] - ua) / max(u_out - ua, 0.05), 0.0), 1.0)
                ring = max(zf(P[i] + d_ * 0.8) for d_ in (a_ax, -a_ax, tt, -tt, 0 * a_ax))
                Z[i] = max(za + (zb - za) * f, ring + pad)
        if rural and paving_zf is not None:
            # Fill the residual dip of the shoulder/ditch profile along each
            # longitudinal section of the driveway. Anchor it to the actual
            # gravel at the carriageway and the same grade grid as the apron.
            side = np.array([-a_ax[1], a_ax[0]])
            offsets = (P - o_ax) @ side
            starts = o_ax + offsets[:, None] * side
            ends = np.array([un.min() - 0.1, un.max() + 0.1])
            lines = shapely.linestrings(starts[:, None, :] + ends[None, :, None] * a_ax)
            for i, cut in enumerate(shapely.intersection(lines, poly)):
                xy = shapely.get_coordinates(cut)
                if len(xy) < 2 or distance[i] <= 0.03:
                    continue
                station = (xy - starts[i]) @ a_ax
                u0, u1 = station.min(), station.max()
                if u1 - u0 < 0.05:
                    continue
                road_end = surf_top.top(*(starts[i] + u1 * a_ax))
                if np.isfinite(road_end):
                    apron = paving_zf(starts[i] + u0 * a_ax)
                    t = np.clip((un[i] - u0) / (u1 - u0), 0.0, 1.0)
                    Z[i] = max(Z[i], (1 - t) * apron + t * (road_end + 0.003))
                    if ground_zf is not None and not on_road[i]:
                        Z[i] = max(Z[i], ground_zf(P[i]) + 0.02)
        V = np.column_stack([P, Z])
        if dbg:
            zt = np.array([zf(p_) for p_ in P])
            print("DBG_DRIVE_AT", src_id, "verts", len(P), "on_road", int(on_road.sum()), "Z", round(float(Z.min()), 3),
                  round(float(Z.max()), 3), "terrain", round(float(zt.min()), 3), round(float(zt.max()), 3),
                  "top_on_road", (round(float(np.nanmin(top[on_road])), 3), round(float(np.nanmax(top[on_road])), 3)) if on_road.any() else None,
                  flush=True)
        mat = DRIVE_CROSS_MAT if cross_drive else drive_mat(plot)
        tag = ":drive_cross" if cross_drive else ":verge"
        buf.add(GROUND_LAYER, mat, V, P.copy(), T, src=src_id + tag, UV1=np.tile([25.0, 25.0], (len(V), 1)))
        if not footway and not cross_drive:
            _crossing_edging(buf, poly, V, T, a_ax, carriage, src_id + tag, mat=mat,
                             zf=ground_zf or zf, apron=plot.get("drive"))
        done = 1
    return done


def lawn_mask(col, lawns, hf, rasterize):
    """Terrain ground masks around the plots: the lawn itself is a draped `plot_lawn` surface; here the 1 m grit strip
    the terrain shader draws along every paved edge (R = distance / 20 m) is taken off the lawn edges (a lawn is no
    yard: grass meets grass under the fence) and the terrain next to a lawn counts as mown."""
    if not lawns:
        return col
    from scipy import ndimage
    inside = rasterize(lawns, hf)
    ring = ndimage.binary_dilation(inside, iterations=4) & ~inside
    hard = (col[..., 0] <= 0.0) & ~inside                    # roads, yards, driveways
    near_hard = ndimage.binary_dilation(hard, iterations=2)
    fix = ring & ~near_hard
    col[..., 0] = np.where(fix, np.maximum(col[..., 0], 0.3), col[..., 0])
    # beyond the chunk's LOD1 the lawn surface is not drawn: the terrain under it must read as grass, not as grit
    col[..., 0] = np.where(ndimage.binary_erosion(inside, iterations=1), np.maximum(col[..., 0], 0.3), col[..., 0])
    m = ndimage.gaussian_filter((inside | ring).astype(np.float32), 1.0)
    col[..., 2] = col[..., 2] * (1.0 - m) + np.minimum(col[..., 2], 0.12) * m
    return col
