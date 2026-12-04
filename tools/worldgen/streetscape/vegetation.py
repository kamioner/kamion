"""Vegetation placement (instances of our own procedural tree models, tools/blender/world/make_trees.py) and
terrain ground-cover masks.

Positions (GUGiK "Modele 3D drzew" are not ingested - 1.07 GB, optional - so BDOT10k + OSM are used):
  forests      BDOT10k OT_PTLZ_A: jittered grid (las 4.5 m, zagajnik 3.2 m, zadrzewienie 6 m); species mix by
               KATEGORIA (iglasty / mieszany / liściasty) for Podlasie stands: Scots pine, silver birch,
               black alder, Norway maple, small-leaved linden (WORKING_VALUE proportions).
  forest edge  shrubs + young birch/alder within 5 m inside and 3 m outside the forest outline.
  single trees BDOT10k OT_OIPR_P (drzewo lub grupa drzew -> 1-3 trees, kępa krzewów -> shrubs, mały las -> clump),
               OSM natural=tree; rows: BDOT10k OT_OIPR_L rząd drzew (8 m spacing, linden/maple).
  tree groups  authored `kind: tree_groups` lines (ADR 0069, Mapillary): clumps of 3-7 trees with open gaps; BDOT
               rows near such a line are laid out as clumps too.
  self-seeded  sparse birch/pine saplings and shrubs on unmown land (BDOT10k OT_PTNZ_A / OT_PTTR_A) > 6 m from roads.
Everything is kept >= 2.5 m from road surfaces, paved areas and buildings. Deterministic (seeded per polygon id).

Ground-cover masks per terrain node -> COLOR_0 of the terrain mesh:
  R = distance to the nearest road / paved edge (0..1 = 0..20 m)  (dirt and mown strip near kerbs)
  G = forest floor (inside OT_PTLZ_A)
  B = unmown / rough grass (1) vs mown verge and lawns (0)
  A = bare soil / industrial ground (OT_PTNZ_A, brownfield, construction)
"""

from __future__ import annotations

import hashlib
import os

import numpy as np
import shapely
from scipy import ndimage

from . import paved as PV
from .foliage_policy import metric_patch_field, osm_tree_species

# ADR 0187: "spruce" (Norway spruce) joins the canopy species. Pine / spruce stands (bor mieszany swiezy) are the
# stands of Puszcza Knyszynska and of the forests south of Krywlany; shares WORKING_VALUE (pine clearly dominant,
# spruce the second conifer; not read from a forest inventory). make_trees.py FOREST_MIX bakes the same mixes.
SPECIES = ["pine", "birch", "alder", "maple", "linden", "shrub", "spruce"]
MIX = {"iglasty": [0.64, 0.10, 0.02, 0.02, 0.02, 0.0, 0.20], "mieszany": [0.36, 0.24, 0.10, 0.08, 0.08, 0.0, 0.14],
       # ADR 0170: no Scots pine in "liściasty" stands. The 8 % pines of 14-24 m stood above every broadleaf stand
       # as flat "stone pine" crowns (review s17 0163 P1 / P2); same weights in make_trees.py FOREST_MIX (HLOD bake).
       "liściasty": [0.0, 0.36, 0.26, 0.22, 0.16, 0.0, 0.0], None: [0.4, 0.3, 0.1, 0.1, 0.1, 0.0, 0.0]}
HEIGHT = {"pine": (14, 24), "birch": (9, 19), "alder": (9, 17), "maple": (8, 16), "linden": (9, 18), "shrub": (1.5, 4.0),
          "spruce": (14, 25), "pineyoung": (1.5, 5.0), "birchyoung": (2.0, 6.5), "floor": (0.45, 0.9),
          "poplar": (18, 28),      # ADR 0308: roadside poplar (tree_rows / overrides only; WORKING_VALUE)
          "oak": (11, 24)}         # ADR 0352: pedunculate oak (oak_share / rows / overrides; WORKING_VALUE)
# Prototype variants per species (make_trees.py NVAR; 3 when not listed). The variant is drawn from 0..2 for every
# tree (unchanged random stream) and folded: spruce canopy trees take the stand forms 0 / 1, young spruce and the
# open side of a stand take variant 2 (boughs to the ground).
NVAR = {"pineyoung": 1, "birchyoung": 1, "floor": 2, "poplar": 2, "oak": 2}
SPRUCE_OPEN = 2
SPACING = {"las": 4.5, "zagajnik": 3.2, "zadrzewienie": 6.0}
# Understorey of a Podlasie pine / mixed stand (v3.4, review r3 X4 "trunks like a fence", r4 W-H8): hazel and
# young pine / birch under the canopy, so the boles do not stand in an empty, swept hall. species -> (h min, h max,
# weight), one plant per UNDER_SPACING^2 (~60 m2). WORKING_VALUE (forest-inventory classes, not measured here);
# tools/blender/world/make_trees.py UNDER_SPECIES bakes the same mix into the HLOD edge texture.
# ADR 0187: the young trees are their own prototypes (a mature pine scaled to 5 m was a bare pole with a tuft: the
# "trunks with detached balls of leaves" of review s19 0179), spruce regeneration under the pines is the commonest
# second storey of these stands, and the storey is twice as dense (one plant per ~30 m2).
UNDERSTOREY = {"shrub": (1.2, 3.5, 0.55), "birchyoung": (2.5, 7.0, 0.20), "spruce": (1.5, 8.0, 0.15),
               "maple": (1.5, 5.0, 0.10)}
UNDER_SPACING = 5.5
CANOPY_SPECIES = ("pine", "birch", "alder", "maple", "linden", "spruce")
# Stand edge (mantle): three bands with rising height instead of one row, so a stand does not end in a vertical cut
# of bare boles (review s19 0179 "like a theatre flat"). (band inner offset, outer offset [m, + = outside the BDOT
# outline], grid step, {species: (weight, h lo, h hi)}); "canopy" = the stand's own mix at 0.55-0.8 of its height.
# M68 measurement (REVIEW-2026-11-14-s20-cloud-m68.md): outer shrub belt 3.0-5.0 m appears on ~15-20% of edges,
# inner young-tree belt on ~50-65%, leaving pine trunks + understorey visible in the lower 1/4-1/3 elsewhere.
# ADR 0324 (critic s24 wave 6 # 4.3 / top-5 # 4 "skraj lasu z podszytem"): shrub belt on ~40 % and young-tree belt on
# ~75 % of the outline (M68 had 0.18 / 0.58 - most of a stand edge was bare boles behind a ruler line). WORKING_VALUE.
MANTLE_BAND_KEEP = (0.40, 0.75, 1.0)
MANTLE_SEG_M = 18.0
MANTLE = {
    "conifer": [(0.0, 4.0, 2.6, {"shrub": (0.55, 3.0, 5.0), "birchyoung": (0.20, 3.0, 5.0), "pineyoung": (0.25, 3.0, 5.0)}),
                (-5.0, 0.0, 2.8, {"birchyoung": (0.30, 3.0, 7.0), "pineyoung": (0.28, 2.5, 6.0), "spruce": (0.24, 3.0, 9.0),
                                  "shrub": (0.18, 2.0, 3.8)}),
                (-11.0, -5.0, 4.6, {"spruce": (0.45, 8.0, 15.0), "birch": (0.35, 8.0, 13.0), "pine": (0.20, 9.0, 14.0)})],
    "broadleaf": [(0.0, 4.0, 2.6, {"shrub": (0.70, 3.0, 5.0), "birchyoung": (0.30, 3.0, 5.0)}),
                  (-5.0, 0.0, 2.8, {"birchyoung": (0.42, 3.0, 7.0), "shrub": (0.28, 2.0, 3.8), "alder": (0.15, 4.5, 8.0),
                                    "maple": (0.15, 4.0, 7.5)}),
                  (-11.0, -5.0, 4.6, {"birch": (0.5, 7.0, 12.0), "alder": (0.25, 7.0, 11.0), "maple": (0.25, 6.0, 10.0)})],
}
MANTLE["mixed"] = MANTLE["conifer"]
# Forest floor plants (bilberry / fern / seedlings, prototype tree_floor): only where a driver can see the floor -
# within FLOOR_ROAD_M of a road / yard - and only on the High tier ("tier": "high"), one per FLOOR_SPACING^2.
FLOOR_ROAD_M = 45.0
FLOOR_SPACING = 3.4
# Self-seeded land (OT_PTNZ_A / OT_PTTR_A): species of the old rule -> young prototypes (same positions and draws).
SELF_SEEDED = {"pine": "pineyoung", "birch": "birchyoung", "alder": "birchyoung", "maple": "shrub", "linden": "shrub",
               "shrub": "shrub", "spruce": "pineyoung"}


# ADR 0339: stands of a tile with a canopy height model (Data/Regions/<id>/forest_chm.png, streetscape.forest_chm:
# GUGiK NMPT - NMT) take their heights, openings and young growth from the laser data instead of one class range per
# species - a stand of U(14, 24) m trees is a wall of crowns of one height (critic s24 build 5 # 7). Tiles without the
# file keep the class rule unchanged. Authored `forest_stand` overrides win over the model. WORKING_VALUE unless noted.
CHM_GAP_H = 3.0           # no crown this high within one 4 m cell either side: an opening (clear-cut, glade, ride)
CHM_GAP_AREA = 300.0      # openings at least this large are cut out of the stand (HLOD, forest-floor mask)
CHM_YOUNG_H = 9.0         # below: plantation / thicket (uprawa, mlodnik) = the young prototypes at the measured height
CHM_YOUNG_PROTO = {"pine": "pineyoung", "spruce": "spruce", "birch": "birchyoung", "alder": "birchyoung",
                   "maple": "birchyoung", "linden": "birchyoung"}
# social position of a tree in the stand by a position hash: (share, height / dominant height lo, hi). The dominant
# height is the tallest crown within ~6 m (Chm.dom), so the tallest trees of the model reach the measured tops and
# single veterans standing above a stand (przestoje) are where the survey has them.
CHM_CLASSES = ((0.50, 0.90, 1.00), (0.32, 0.76, 0.90), (0.18, 0.50, 0.74))
CHM_NO_SUPPRESSED = ("pine", "birch", "alder")     # light-demanding species do not live under a closed canopy
CHM_COVER_FULL = 0.72     # share of 1 m samples >= 5 m above ground of a closed stand; sparser cells lose trees
CHM_THIN_MIN = 0.25
CHM_MIN_TREE_H = 6.0
# species in clumps instead of salt and pepper (position hash on smooth noise; the shares of MIX stay the class
# means only roughly): Norway spruce and birch come in groups in the pine stands of Podlasie, black alder takes the
# wet hollows and ditch lines (ols / leg) - read off the NMT as ground lower than its 120 m surroundings.
CHM_SPRUCE_PATCH = (90.0, 0.66, 0.50)      # noise period m, threshold, share of the pines of a patch that turn spruce
CHM_BIRCH_PATCH = (60.0, 0.72, 0.45)
CHM_PATCH_OUT = (0.45, 0.55)               # noise below [0]: this share of the patch species is pine instead
CHM_WET_WINDOW_M = 121
CHM_WET_TPI_M = -1.5
CHM_WET_ALDER = 0.70
# Round 2 (critic r5, ADR 0339 addendum). WORKING_VALUE unless noted.
# (1) Pine stands ("iglasty" = bor): the class mix put 10 % birch + 6 % alder / maple / linden everywhere and the patch
# rule another 45 % of the pines of a birch patch - from the air the bor was dotted with pale broadleaf crowns. Birch is
# an admixture of a few per cent there, in groups at the stand edge and along roads and rides; maple / linden do not
# grow in a pine stand at all. Inside a stand (further than CHM_EDGE_ZONE_M from the forest outline and from a road /
# yard) broadleaves outside a birch patch turn into pine and the patches are thinner.
CHM_EDGE_ZONE_M = 30.0
CHM_CONIFER_KEEP = {"birch": 0.12, "alder": 0.0, "maple": 0.0, "linden": 0.0}   # share kept inside, outside patches
CHM_CONIFER_EDGE_KEEP = {"maple": 0.30, "linden": 0.30}     # share kept in the edge zone of a pine stand
CHM_CONIFER_PATCH_SHARE = 0.20      # share of the pines of a birch patch inside a pine stand (CHM_BIRCH_PATCH: 0.45)
CHM_CONIFER_UNDER_BIRCH = 0.30      # share of the understorey birch saplings kept inside a pine stand
CHM_MANTLE_BIRCH = (60.0, 0.50)     # mantle of a pine stand: birch only where this noise (period m) is above [1]
# (2) No prototype is drawn larger than CHM_MAX_SCALE x its modelled height: a 14 m birch scaled to 28-30 m had leaf
# cards of twice the size (blurred crowns, crown area x 4). A tree whose drawn variant would exceed the limit takes a
# variant that fits (the variants are 12-15 m / 18-22 m tall, trees_meta.json href_m), else the tallest variant at the
# limit: broadleaves stay under a tall pine canopy as the co-dominant storey they are. Where the whole stand is
# taller than the species can be drawn (stand height Chm.stand > limit: a 27 m alder wood, limit 21.8 m) the heights
# are scaled by limit / stand height, so the stand keeps its relative structure; forest_hlod scales the crown line of
# a stand of that category the same way (chm_cap_m), so walls and trees agree at the HLOD switch. The tall
# broadleaf stands are lower than surveyed until the library has forest-grown tall variants (open point).
CHM_MAX_SCALE = 1.45
# critic of round 2 r1 (dw671-tykocin-03): a broadleaf wood held to 1.45 (birch 21.8 m) stood 3-4 m under its survey
# and read as a clipped hedge. Inside a "lisciasty" stand the limit is 1.6 (birch 24.0 m, alder 22.3 m): there the
# crowns close into one canopy, so the larger cards read less than on a lone birch among pines.
CHM_MAX_SCALE_BROADLEAF = 1.6
HREF_DEFAULT = {"pine": 19.0, "birch": 14.0, "alder": 13.0, "maple": 12.0, "linden": 13.5, "spruce": 21.0,
                "pineyoung": 5.0, "birchyoung": 6.0, "oak": 17.0}     # make_trees.py HREF (library without trees_meta.json)
_HREF_CACHE = {}


def chm_r2():
    """KAMION_FOREST_CHM_R2=0: round 1 (r5) rules on a tile with a height model - ablation for renders / budgets."""
    return os.environ.get("KAMION_FOREST_CHM_R2", "1") != "0"


def proto_href(root=None):
    """{species: [modelled height of variant 0, 1, ..]} from art-source/world/vegetation/trees_meta.json."""
    key = str(root or "")
    if key not in _HREF_CACHE:
        import json
        from roads import pipeline
        p = (root or pipeline.REPO) / "art-source" / "world" / "vegetation" / "trees_meta.json"
        out = {}
        if p.exists():
            for m in json.loads(p.read_text(encoding="utf-8")).get("trees", {}).values():
                if "href_m" in m and "species" in m:
                    out.setdefault(m["species"], {})[int(m["variant"])] = float(m["href_m"])
        _HREF_CACHE[key] = {sp: [v[k] for k in sorted(v)] for sp, v in out.items()}
    return _HREF_CACHE[key]


def _variants(sp, v):
    """Variants a tree of species sp drawn with variant v may take (spruce: stand forms / open form stay apart)."""
    if sp == "spruce":
        return (SPRUCE_OPEN,) if v == SPRUCE_OPEN else (0, 1)
    return tuple(range(NVAR.get(sp, 3)))


def chm_scale(fk):
    return CHM_MAX_SCALE_BROADLEAF if fk == "broadleaf" else CHM_MAX_SCALE


def chm_fit(t, href=None):
    """ADR 0339 r2: variant / height of tree t so that h / href_m <= the scale limit of its stand category (t["fk"]).
    Returns True when the height had to be cut. Position hash only."""
    if not chm_r2():
        return False
    k = chm_scale(t.get("fk"))
    sp = t["p"][5:]
    hs = (href if href is not None else proto_href()).get(sp) or [HREF_DEFAULT.get(sp, 0.0)] * NVAR.get(sp, 3)
    if not hs or hs[0] <= 0.0:
        return False
    vs = [v for v in _variants(sp, t["v"]) if v < len(hs)]
    if not vs or (t["v"] in vs and t["h"] <= k * hs[t["v"]]):
        return False
    fit = [v for v in vs if t["h"] <= k * hs[v]]
    if fit:
        t["v"] = fit[int(_hash01(f"fv:{t['e']},{t['n']}") * len(fit)) % len(fit)]
        return False
    t["v"] = max(vs, key=lambda v: hs[v])
    t["h"] = round(k * hs[t["v"]] * (0.93 + 0.07 * _hash01(f"fh:{t['e']},{t['n']}")), 1)
    return True


def chm_cap_m(mix, href=None):
    """Tallest crown a stand of HLOD mix `mix` can show with the tree library (see CHM_MAX_SCALE)."""
    hs = href if href is not None else proto_href()
    sps = ("birch", "alder", "linden", "maple") if mix == "broadleaf" else ("pine", "spruce")
    return chm_scale(mix) * max(max(hs.get(sp) or [HREF_DEFAULT[sp]]) for sp in sps)


def _hash01(key):
    return (_seed(key) % 100000) / 99999.0


def _vnoise(x, y, period, salt):
    """Smooth value noise 0..1 on a hash lattice of absolute region-local metres (deterministic)."""
    fx, fy = x / period, y / period
    ix, iy = int(np.floor(fx)), int(np.floor(fy))
    tx, ty = fx - ix, fy - iy
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    h = lambda i, j: _hash01(f"vn:{salt}:{i}:{j}")  # noqa: E731
    return ((h(ix, iy) * (1 - tx) + h(ix + 1, iy) * tx) * (1 - ty)
            + (h(ix, iy + 1) * (1 - tx) + h(ix + 1, iy + 1) * tx) * ty)


def chm_species(P, sp, fk, wet, inner=None):
    """ADR 0339: species of the canopy candidates P regrouped into clumps (see CHM_*_PATCH) and alder in the wet
    hollows (`wet`: bool per point). Position hashes only - the random stream of the stand is not touched.
    inner (r2): bool per point, inside a stand (not within CHM_EDGE_ZONE_M of its outline or of a road) - there a
    pine stand keeps only a few per cent of birch, in patches (CHM_CONIFER_*)."""
    sp = np.array(sp, dtype=object)
    for k, (x, y) in enumerate(np.round(P, 2)):
        key = f"{x},{y}"
        bor = fk == "conifer" and inner is not None and bool(inner[k])
        if wet is not None and wet[k]:
            u = _hash01("wet:" + key)
            if u < CHM_WET_ALDER:
                sp[k] = "alder"
            elif u < CHM_WET_ALDER + 0.15 and sp[k] != "spruce":
                sp[k] = "birch"
            continue
        if (fk == "conifer" and inner is not None and not bor and sp[k] in CHM_CONIFER_EDGE_KEEP
                and _hash01("bor:" + key) >= CHM_CONIFER_EDGE_KEEP[sp[k]]):
            sp[k] = "pine"
            continue
        if bor and sp[k] in CHM_CONIFER_KEEP:
            in_patch = sp[k] == "birch" and _vnoise(x, y, CHM_BIRCH_PATCH[0], "bi") > CHM_BIRCH_PATCH[1]
            if not in_patch and _hash01("bor:" + key) >= CHM_CONIFER_KEEP[sp[k]]:
                sp[k] = "pine"
                continue
        if fk == "broadleaf" or sp[k] not in ("pine", "spruce", "birch"):
            continue
        # inside a patch pines turn into the patch species, outside the patches that species gives way to pine:
        # groups instead of an even sprinkle, the shares of the class mix stay about the same
        for other, (per, thr, share), salt in (("spruce", CHM_SPRUCE_PATCH, "sp"), ("birch", CHM_BIRCH_PATCH, "bi")):
            v = _vnoise(x, y, per, salt)
            if bor and other == "birch":
                share = CHM_CONIFER_PATCH_SHARE
            if sp[k] == "pine" and v > thr and _hash01(salt + ":" + key) < share:
                sp[k] = other
                break
            if sp[k] == other and v < CHM_PATCH_OUT[0] and _hash01(salt + "o:" + key) < CHM_PATCH_OUT[1]:
                sp[k] = "pine"
                break
    return sp


def chm_canopy(trees, chm):
    """ADR 0339: heights / prototypes of the canopy trees of one stand from the canopy height model; returns the
    trees left standing (openings and thinned cells drop theirs) and counters. Trees outside the grid are kept."""
    n = {"gap": 0, "thinned": 0, "young": 0, "mature": 0, "scale_capped": 0, "fallback_canopy": 0}
    if not trees:
        return trees, n
    href = proto_href()
    P = np.array([[t["e"], t["n"]] for t in trees])
    dom, stand, cov, usable = chm.sample(P, CHM_GAP_H)
    keep = []
    r2 = chm_r2()
    for t, d, c, use, sh in zip(trees, dom, cov, usable, stand):
        sp = t["p"][5:]
        if not use or sp not in CANOPY_SPECIES:
            n["fallback_canopy"] += int(not use and sp in CANOPY_SPECIES)
            keep.append(t)
            continue
        key = f"{t['e']},{t['n']}"
        if d < CHM_GAP_H:
            n["gap"] += 1
            continue
        if d < CHM_YOUNG_H:
            t["h"] = round(float(d * (0.72 + 0.28 * _hash01("yh:" + key))), 1)
            t["p"] = f"tree_{CHM_YOUNG_PROTO[sp]}"
            t["v"] = SPRUCE_OPEN if sp == "spruce" else 0
            n["scale_capped"] += chm_fit(t, href)
            n["young"] += 1
            keep.append(t)
            continue
        if c < CHM_COVER_FULL and _hash01("th:" + key) > max(CHM_THIN_MIN, c / CHM_COVER_FULL):
            n["thinned"] += 1
            continue
        u, acc = _hash01("cl:" + key), 0.0
        for share, lo, hi in CHM_CLASSES:
            acc += share
            if u <= acc:
                break
        if (lo, hi) == CHM_CLASSES[-1][1:] and sp in CHM_NO_SUPPRESSED:
            lo, hi = CHM_CLASSES[1][1:]
        if r2:
            # r2: a stand taller than the library can show for this species keeps its STRUCTURE - every height x
            # (limit / stand height) - instead of all its trees cut at the limit (a ruler line of capped crowns)
            cap = chm_scale(t.get("fk")) * max((href.get(sp) or [HREF_DEFAULT.get(sp, 99.0)])[v_] for v_ in _variants(sp, t["v"])
                                      if v_ < len(href.get(sp) or [0.0] * 3))
            if sh > cap:
                d = d * cap / sh
        t["h"] = round(float(max(CHM_MIN_TREE_H, d * (lo + (hi - lo) * _hash01("ch:" + key)))), 1)
        n["scale_capped"] += chm_fit(t, href)
        n["mature"] += 1
        keep.append(t)
    return keep, n


def _seed(key):
    return int(hashlib.sha1(key.encode()).hexdigest()[:8], 16)


def _scatter(poly, spacing, rng):
    if poly.is_empty:      # ADR 0204: a sliver of forest vanishes under the inward buffer (bounds = nan)
        return np.zeros((0, 2))
    x0, y0, x1, y1 = poly.bounds
    gx, gy = np.meshgrid(np.arange(x0, x1, spacing), np.arange(y0, y1, spacing))
    P = np.column_stack([gx.ravel(), gy.ravel()]) + rng.uniform(-spacing * 0.45, spacing * 0.45, (gx.size, 2))
    shapely.prepare(poly)
    return P[shapely.contains_xy(poly, P[:, 0], P[:, 1])] if len(P) else P


# Roadside tree groups (ADR 0069, Mapillary p26 / p30 / p55: lindens / pines / birches stand in clumps of 3-7 with
# open verge between, not in an even row). Defaults of the authored `kind: tree_groups` override; WORKING_VALUE read
# off the photos (group length ~10-25 m, gaps ~15-40 m).
TREE_GROUP_DEFAULTS = {"group_size": [3, 7], "in_group_m": [3.0, 5.5], "gap_m": [15.0, 40.0], "depth_m": 3.0,
                       "rows_replace_m": 12.0, "species": {"linden": 0.5, "pine": 0.2, "birch": 0.2, "maple": 0.1}}

# ADR 0352 addendum (neon-avenue-s24, critic build #10 TOP #10 "klony-bliźniaki"): roadside tree-row variation shared
# by BDOT10k OT_OIPR_L rows (tiles without tree_rows.yaml, e.g. dk65-monki-01 / dw671-tykocin-*, plus non-corridor rows)
# and tree_rows.yaml avenues. Breaks the "identical twin every ~25 m" look without adding prototypes or draw calls:
#   - age / height scale 0.70-1.15 x href_m (clamped to row height_m when given)
#   - no consecutive identical model variant (v0/v1/v2) on neighbouring trees of the same species
#   - >= 60 deg (1.05 rad) yaw separation between consecutive trees along the row
#   - natural along-row (10-16 m) & lateral (+-1-2.5 m) scatter, missing-tree gaps (~16 %), young replacements / saplings
#   - species admixture (linden / maple / oak / birch / alder; ash -> linden per ADR 0308). WORKING_VALUE.
AVENUE_ROW_SPACING_M = (10.0, 16.0)
AVENUE_ROW_LATERAL_SD_M = 1.0
AVENUE_ROW_LATERAL_MAX_M = 2.5
AVENUE_ROW_MISSING_SHARE = 0.16
AVENUE_ROW_REPLANT_SHARE = 0.35
AVENUE_ROW_DOMINANT_SHARE = 0.62
AVENUE_ROW_AGE_SCALE = (0.70, 1.15)
AVENUE_ROW_MIN_YAW_DIFF = 1.05
AVENUE_ROW_SPECIES = {"linden": 0.30, "maple": 0.28, "oak": 0.16, "birch": 0.16, "alder": 0.10}
AVENUE_ROW_YOUNG_SPECIES = {"birchyoung": 0.35, "linden": 0.25, "maple": 0.25, "shrub": 0.15}
AVENUE_ROW_YOUNG_H_M = (4.0, 8.2)


def avenue_row_candidates(line, rng):
    """Lay out a BDOT10k OT_OIPR_L 'rząd drzew' line with natural rhythm, lateral scatter, gaps, young replacements /
    self-seeded saplings and species admixture (ADR 0352 addendum). Deterministic per line; every random draw is made
    for every station before any gap filter so partial cuts stay local (ADR 0173).
    Returns (P_base [k, 2], P_jit [k, 2], species [k], young_h [k])."""
    L = line.length
    lo, hi = AVENUE_ROW_SPACING_M
    names = list(AVENUE_ROW_SPECIES)
    w = np.array([AVENUE_ROW_SPECIES[k] for k in names], float)
    w /= w.sum()
    ynames = list(AVENUE_ROW_YOUNG_SPECIES)
    yw = np.array([AVENUE_ROW_YOUNG_SPECIES[k] for k in ynames], float)
    yw /= yw.sum()
    dom = names[int(rng.choice(len(names), p=w))]
    s = float(rng.uniform(1.5, min(10.0, hi)))
    P0, Pj, S, YH = [], [], [], []
    while s < L:
        lat = float(np.clip(rng.normal(0.0, AVENUE_ROW_LATERAL_SD_M), -AVENUE_ROW_LATERAL_MAX_M, AVENUE_ROW_LATERAL_MAX_M))
        miss = float(rng.uniform()) < AVENUE_ROW_MISSING_SHARE
        replant = float(rng.uniform()) < AVENUE_ROW_REPLANT_SHARE
        sp = dom if float(rng.uniform()) < AVENUE_ROW_DOMINANT_SHARE else names[int(rng.choice(len(names), p=w))]
        ysp = ynames[int(rng.choice(len(ynames), p=yw))]
        yh = float(rng.uniform(*AVENUE_ROW_YOUNG_H_M))
        step = float(rng.uniform(lo, hi))
        if not miss or replant:
            p0 = np.array(line.interpolate(s).coords[0], float)
            a = np.array(line.interpolate(max(s - 0.5, 0.0)).coords[0], float)
            b = np.array(line.interpolate(min(s + 0.5, L)).coords[0], float)
            t = b - a
            nt = float(np.hypot(*t))
            nrm = np.array([-t[1] / nt, t[0] / nt]) if nt > 1e-9 else np.array([0.0, 1.0])
            P0.append(p0)
            Pj.append(p0 + nrm * lat)
            if miss and replant:
                S.append(ysp)
                YH.append(round(yh, 1))
            else:
                S.append(sp)
                YH.append(None)
        s += step
    return (np.array(P0, float).reshape(-1, 2), np.array(Pj, float).reshape(-1, 2), S, YH)


def _avenue_emit_attrs(sp, rng, hrange, age_scale, young_h, href_map, prev):
    """Per-tree (h, v, yaw, lean) along a roadside avenue row (ADR 0352 addendum): age/scale 0.70-1.15 x href_m,
    anti-clone variant selection (no consecutive identical variant on the same species), >= 60 deg yaw separation from
    the previous tree, natural lean 0.005-0.065 rad. Young replacements keep their own species height range."""
    import math
    nvar = NVAR.get(sp, 3)
    v = int(rng.integers(0, nvar))
    prev_sp, prev_v, prev_yaw, prev_h = prev
    if sp == prev_sp and nvar > 1 and v == prev_v:
        v = (prev_v + 1 + int(rng.integers(0, max(nvar - 1, 1)))) % nvar
    yaw = float(rng.uniform(0.0, 6.2832))
    if prev_yaw is not None:
        da = abs((yaw - prev_yaw + math.pi) % (2.0 * math.pi) - math.pi)
        if da < AVENUE_ROW_MIN_YAW_DIFF:
            yaw = (prev_yaw + 1.2 + float(rng.uniform(0.0, 3.8))) % 6.2832
    lean = float(rng.uniform(0.005, 0.065))
    scale = float(rng.uniform(age_scale[0], age_scale[1]))
    if young_h is not None:
        if sp in ("shrub", "birchyoung", "pineyoung"):
            ylo, yhi = HEIGHT[sp]
            h = float(rng.uniform(ylo, yhi))
        else:
            h = float(young_h)
    else:
        hs = href_map.get(sp)
        href = float(hs[min(v, len(hs) - 1)]) if hs else float(HREF_DEFAULT.get(sp, sum(HEIGHT[sp]) * 0.5))
        h = href * scale
        if sp == prev_sp and prev_h is not None and abs(h - prev_h) < 1.4:
            alt = scale + (0.12 if scale < 0.5 * (age_scale[0] + age_scale[1]) else -0.12)
            h = href * float(np.clip(alt, age_scale[0], age_scale[1]))
        if hrange is not None:
            h = float(np.clip(h, hrange[0], hrange[1]))
    return round(h, 1), v, round(yaw, 3), round(lean, 3)


def group_positions(line, rng, prm):
    """Clumps along `line` (shapely LineString): n trees (group_size) spaced in_group_m along the line with lateral
    scatter +-depth_m / 2, then an open gap (gap_m). Starts with a random part of a gap so neighbouring lines do not
    start in phase. Returns (positions [k, 2], group index per tree)."""
    L = line.length
    s = float(rng.uniform(0, prm["gap_m"][1] * 0.5))
    P, G, g = [], [], 0
    while s < L:
        n = int(rng.integers(prm["group_size"][0], prm["group_size"][1] + 1))
        for _ in range(n):
            if s >= L:
                break
            x, y = line.interpolate(s).coords[0]
            p1 = np.array(line.interpolate(min(L, s + 0.5)).coords[0]) - np.array(line.interpolate(max(0, s - 0.5)).coords[0])
            nrm = np.array([-p1[1], p1[0]]) / max(np.hypot(*p1), 1e-9)
            P.append(np.array([x, y]) + nrm * rng.uniform(-prm["depth_m"] / 2, prm["depth_m"] / 2))
            G.append(g)
            s += float(rng.uniform(*prm["in_group_m"]))
        s += float(rng.uniform(*prm["gap_m"]))
        g += 1
    return (np.array(P).reshape(-1, 2), np.array(G, int))


def _tree_group_overrides(overrides, origin):
    out = []
    for o in overrides or []:
        if o.get("kind") != "tree_groups":
            continue
        prm = {**TREE_GROUP_DEFAULTS, **{k: v for k, v in o.items() if k in TREE_GROUP_DEFAULTS}}
        for k, ln in enumerate(o.get("lines", [])):
            out.append((shapely.LineString(np.asarray(ln["line_epsg2180"], float) - origin), prm, f"override:{o['id']}:{k}"))
    return out


def _tree_point_overrides(overrides):
    """ADR 0186: `points_en` of an authored `kind: tree_groups` - stems traced one by one from the orthophoto
    (region-local [E, N] or [E, N, height m]); `species` as for the lines (one species per override, drawn by the
    id), `height_m: [lo, hi]` for points without their own height (default: the species range). The stems are only
    refused on a road / paved surface / building itself, not within the 3 m rule clearance: a traced tree stands
    where the orthophoto shows it, e.g. on a lawn island between two footways."""
    out = []
    for o in overrides or []:
        if o.get("kind") != "tree_groups" or not o.get("points_en") or o.get("form") == "kit":
            continue                        # form kit: meshed by streetscape.plantings.authored_trees
        sp = o.get("species") or TREE_GROUP_DEFAULTS["species"]
        hr = o.get("height_m")
        if hr is not None and not (0 < float(hr[0]) <= float(hr[1])):
            raise ValueError(f"tree_groups {o['id']}: height_m must be [lo, hi] with 0 < lo <= hi")
        out.append((np.asarray([q[:2] for q in o["points_en"]], float),
                    [float(q[2]) if len(q) > 2 else None for q in o["points_en"]],
                    sp, tuple(float(v) for v in hr) if hr is not None else None, f"override:{o['id']}:points"))
    return out


def forest_clearings(overrides, origin):
    """Authored `kind: forest_clearing` (ADR 0163): parts of a BDOT10k OT_PTLZ_A polygon that the GUGiK orthophoto
    shows cleared (sand, no trees). {bdot id: (cleared polygon, override id)}; `cleared_epsg2180` rings minus the
    `keep_epsg2180` rings (tree clumps left standing inside the clearing). Keyed by the BDOT id, so it survives
    every regeneration; a target missing from the source data is reported as stale."""
    out = {}
    o0 = np.asarray(origin, float)
    for o in overrides or []:
        if o.get("kind") != "forest_clearing":
            continue
        cut = shapely.union_all([shapely.make_valid(shapely.Polygon(np.asarray(r, float) - o0))
                                 for r in o["cleared_epsg2180"]])
        keep = [shapely.make_valid(shapely.Polygon(np.asarray(r, float) - o0)) for r in o.get("keep_epsg2180", [])]
        if keep:
            cut = cut.difference(shapely.union_all(keep))
        bid = str(o["target"]["bdot"])
        prev = out.get(bid)
        out[bid] = (cut if prev is None else prev[0].union(cut), o["id"])
    return out


_DIR_VEC = {"N": (0.0, 1.0), "NE": (0.7071, 0.7071), "E": (1.0, 0.0), "SE": (0.7071, -0.7071),
            "S": (0.0, -1.0), "SW": (-0.7071, -0.7071), "W": (-1.0, 0.0), "NW": (-0.7071, 0.7071)}


def _in_facing_edge(poly, P, width_m, facing):
    """Boolean mask of points P within `width_m` of `poly.exterior` on the side facing `facing`."""
    if not len(P):
        return np.zeros(0, bool)
    vx, vy = _DIR_VEC[facing]
    ext = poly.exterior
    pts = shapely.points(P)
    d = shapely.distance(ext, pts)
    near = d <= width_m
    if not near.any():
        return near
    s = shapely.line_locate_point(ext, pts[near])
    bpts = shapely.get_coordinates(shapely.line_interpolate_point(ext, s))
    dx = bpts[:, 0] - P[near, 0]
    dy = bpts[:, 1] - P[near, 1]
    nrm = np.hypot(dx, dy)
    dot = np.where(nrm > 1e-6, (dx * vx + dy * vy) / np.maximum(nrm, 1e-6), 1.0)
    out = np.zeros(len(P), bool)
    out[near] = dot > 0.3
    return out


def _mantle_keep(poly, P, key, bi):
    """Deterministic segment-hash mask for partial mantle belts (M68)."""
    keep_rate = MANTLE_BAND_KEEP[bi]
    if keep_rate >= 1.0 or not len(P):
        return np.ones(len(P), bool)
    s = shapely.line_locate_point(poly.exterior, shapely.points(P))
    segs = np.floor(s / MANTLE_SEG_M).astype(int)
    cache = {}
    mask = np.empty(len(P), bool)
    for k, seg in enumerate(segs):
        val = cache.get(int(seg))
        if val is None:
            val = (_seed(f"{key}:m:{bi}:{int(seg)}") % 1000) < int(round(keep_rate * 1000))
            cache[int(seg)] = val
        mask[k] = val
    return mask


def forest_stands(overrides):
    """Authored `kind: forest_stand` (ADR 0170): measured character of one BDOT10k OT_PTLZ_A stand, where the class
    defaults (HEIGHT / MIX / SPACING) contradict the orthophoto and the photos. {bdot id: params}:
      height_m   [lo, hi] of the canopy trees (replaces HEIGHT[species]; shrubs keep theirs; the edge row keeps its
                 0.6 factor on this range)
      mix        {species: weight} (replaces MIX[kategoria])
      spacing_m  jittered grid step (replaces SPACING[rodzaj])
      hlod_crown_band  use the crown rows of the broadleaf edge bake for this stand (B-017)
      emergent   {share, height_m: [lo, hi]}: a few taller trees standing above the canopy (chosen by position hash)
      young_edge {width_m, height_m: [lo, hi], facing}: young regrowth belt along one facing edge (M68)
    Keyed by the BDOT id like forest_clearing; a target missing from the source data is reported as stale."""
    out = {}
    for o in overrides or []:
        if o.get("kind") != "forest_stand":
            continue
        prm = {"id": o["id"], "height_m": tuple(float(v) for v in o["height_m"])}
        if prm["height_m"][0] <= 0 or prm["height_m"][1] < prm["height_m"][0]:
            raise ValueError(f"forest_stand {o['id']}: height_m must be [lo, hi] with 0 < lo <= hi")
        if "mix" in o:
            unknown = set(o["mix"]) - set(SPECIES)
            if unknown:
                raise ValueError(f"forest_stand {o['id']}: unknown species {sorted(unknown)}")
            prm["mix"] = [float(o["mix"].get(k, 0.0)) for k in SPECIES]
        if "spacing_m" in o:
            prm["spacing_m"] = float(o["spacing_m"])
        if o.get("hlod_crown_band"):
            prm["hlod_crown_band"] = True
        if "emergent" in o:
            prm["emergent"] = (float(o["emergent"]["share"]), tuple(float(v) for v in o["emergent"]["height_m"]))
        if "young_edge" in o:
            ye = o["young_edge"]
            prm["young_edge"] = (float(ye["width_m"]), tuple(float(v) for v in ye["height_m"]), str(ye["facing"]))
        out[str(o["target"]["bdot"])] = prm
    return out


def park_replacements(overrides):
    """BDOT wooded polygons explicitly represented as maintained parks, not forests.

    An opted-in feature contributes neither forest trees, mantle nor HLOD/forest-floor
    masks. Individually sourced park trees are supplied via tree_groups points.
    """
    return {str(o["target"]["bdot"]): o["id"] for o in overrides or []
            if o.get("kind") == "park_replacement"}


def place(src, origin, hf, zc, blocked, report, overrides=None, hard=None, tree_rows=None, field_plants_on=True,
          chm=None):
    """blocked: bool grid (1 m nodes) of roads + paved + buildings (dilated). Returns instance list.
    hard (ADR 0186): the same grid before the dilation - the only clearance of authored `points_en` stems.
    tree_rows (ADR 0222, opt-in): streetscape.tree_rows.region_plan() - the rows it took over are laid out by it
    (rhythm, set-back, sight cuts) instead of the 8 m BDOT row rule below; None = the rule unchanged.
    chm (ADR 0339, opt-in by data): streetscape.forest_chm.Chm of the tile - stand heights, openings, young growth
    and species clumps of the BDOT forests from the canopy height model; None = the class rule unchanged."""
    out = []
    H, W = zc.shape
    wet_grid = None
    if chm is not None:                     # ground lower than its surroundings (alder hollows, ADR 0339)
        zf = np.asarray(zc, np.float64)
        wet_grid = (zf - ndimage.uniform_filter(zf, CHM_WET_WINDOW_M, mode="nearest")) < CHM_WET_TPI_M
    chm_rep = {"stands": 0, "gap": 0, "thinned": 0, "young": 0, "mature": 0, "scale_capped": 0,
               "fallback_canopy": 0, "openings_m2": 0.0}
    chm_inner = None                        # r2: the inside of the forests (see CHM_EDGE_ZONE_M), prepared geometry
    if chm is not None and chm_r2():
        polys = []
        for f in src["bdot10k"]["OT_PTLZ_A"]:
            g = PV._poly_local(f["geometry"]["coordinates"], origin)
            polys.append(g if g.is_valid else shapely.make_valid(g))
        if polys:
            chm_inner = shapely.union_all(polys).buffer(-CHM_EDGE_ZONE_M)
            shapely.prepare(chm_inner)

    def ok(P):
        i = np.clip(np.rint(P[:, 0] - hf.x0).astype(int), 0, W - 1)
        j = np.clip(np.rint(hf.y1 - P[:, 1]).astype(int), 0, H - 1)
        return ~blocked[j, i], zc[j, i]

    def emit(P, species, rng, src_id, hscale=1.0, fk=None, hrange=None, spruce_v=None, tier=None, keep=None):
        if not len(P):
            return
        good, z = ok(P)
        if keep is not None:                    # ADR 0222 / 0245: candidates outside the part left to this rule (tree
            good = good & keep                  # rows; forest floor near a road); like the clearance test they are
                                                # dropped after their draws, so the stream does not depend on it (0173)
        # ADR 0173: the attributes are drawn for EVERY candidate point (same calls, same order as before), and the
        # clearance test only drops the tree afterwards. Before, a tree dropped by a new kerb / paved area / building
        # skipped its draws and shifted the random stream of every later tree of the same BDOT feature or group
        # (trees changed far outside an edited spot). Features with no dropped candidate keep their exact stream.
        for (x, y), zz, sp, g in zip(P, z, species, good):
            lo, hi = hrange if hrange and sp in CANOPY_SPECIES else HEIGHT[sp]
            h = rng.uniform(lo, hi) * hscale
            v = int(rng.integers(0, 3))
            if sp == "spruce":
                v = SPRUCE_OPEN if spruce_v == "open" else v % 2
            else:
                v %= NVAR.get(sp, 3)
            yaw = float(rng.uniform(0, 6.2832))
            lean = float(rng.uniform(0, 0.05))
            if not g:
                continue
            out.append({"p": f"tree_{sp}", "v": v, "e": round(float(x), 2), "n": round(float(y), 2),
                        "z": round(float(zz), 2), "h": round(float(h), 1), "yaw": round(yaw, 3),
                        "lean": round(lean, 3), "src": src_id})
            if fk:
                out[-1]["fk"] = fk          # forest stand tree (texture mix of the forest HLOD, forest_hlod.py)
            if tier:
                out[-1]["tier"] = tier

    href_map = proto_href()

    def emit_avenue(P, species, rng, src_id, hrange=None, age_scale=AVENUE_ROW_AGE_SCALE, young_h=None, keep=None):
        """ADR 0352 addendum: emit roadside avenue trees with age/scale variation, non-repeating consecutive variants,
        separated yaw and optional young replacements; draws for every candidate before filtering (ADR 0173)."""
        if not len(P):
            return
        good, z = ok(P)
        if keep is not None:
            good = good & keep
        yh_list = young_h if young_h is not None else [None] * len(P)
        prev = (None, None, None, None)
        for (x, y), zz, sp, yh, g in zip(P, z, species, yh_list, good):
            h, v, yaw, lean = _avenue_emit_attrs(sp, rng, hrange, age_scale, yh, href_map, prev)
            prev = (sp, v, yaw, h)
            if not g:
                continue
            out.append({"p": f"tree_{sp}", "v": v, "e": round(float(x), 2), "n": round(float(y), 2),
                        "z": round(float(zz), 2), "h": h, "yaw": yaw, "lean": lean, "src": src_id})

    def pick(rng, mix, n):
        return rng.choice(SPECIES[:len(mix)], size=n, p=np.asarray(mix) / np.sum(mix))   # 6-weight mixes: no spruce

    def ranged(n0, table):
        """Heights of out[n0:] from table {species: (.., lo, hi)}: position hash, not the stream (like the understorey)."""
        for t in out[n0:]:
            lo, hi = table[t["p"][5:]][-2:]
            t["h"] = round(float(lo + (hi - lo) * ((_seed(f"{t['e']},{t['n']}") % 1000) / 999.0)), 1)

    from scipy import ndimage as _ndi
    road_dist = _ndi.distance_transform_edt(~blocked)       # metres to the nearest road / yard / building (1 m nodes)
    if not blocked.any():                   # ADR 0245: with no blocked node scipy measures to a phantom point off the
        road_dist = np.full(blocked.shape, np.inf)          # grid corner (floor plants appeared in one corner)

    def near_road(P, lim):
        i = np.clip(np.rint(P[:, 0] - hf.x0).astype(int), 0, W - 1)
        j = np.clip(np.rint(hf.y1 - P[:, 1]).astype(int), 0, H - 1)
        return road_dist[j, i] <= lim

    forests = []
    forest_mix = []
    crown_bands = []
    n_floor = 0
    clear = forest_clearings(overrides, origin)
    crep = {"applied": [], "stale": []}
    hit = set()
    stands = forest_stands(overrides)
    parks = park_replacements(overrides)
    park_hits = set()
    srep = {"applied": [], "stale": []}
    shit = set()
    cleared = []                            # cleared parts of the forest: sand on the orthophoto -> bare ground mask
    for f in src["bdot10k"]["OT_PTLZ_A"]:
        park_id = str(f["id"]).split(":")[0]
        if park_id in parks:
            park_hits.add(park_id)
            continue
        poly = PV._poly_local(f["geometry"]["coordinates"], origin)
        if not poly.is_valid:
            poly = shapely.make_valid(poly)
        full = poly                         # trees are generated on the BDOT outline and the cleared ones dropped
        cut = None                          # afterwards: the stand left standing keeps every tree (same seed stream)
        ck = f["id"] if f["id"] in clear else str(f["id"]).split(":")[0]     # BDOT id without the ":<part>" index
        if ck in clear:
            cut, oid = clear[ck]
            hit.add(ck)
            cleared.append(shapely.make_valid(full.intersection(cut)))
            poly = shapely.make_valid(full.difference(cut))
            crep["applied"].append({"id": oid, "bdot": f["id"], "area_m2_before": round(full.area, 1),
                                    "area_m2_after": round(poly.area, 1)})
        n_stand = len(out)
        kat = f["props"].get("kategoria")
        fk = {"iglasty": "conifer", "liściasty": "broadleaf"}.get(kat, "mixed")
        rng = np.random.default_rng(_seed(f["id"]))
        rodzaj = f["props"].get("rodzaj", "las")
        sk = f["id"] if f["id"] in stands else str(f["id"]).split(":")[0]
        st = stands.get(sk)                 # measured stand (ADR 0170), else the class defaults
        hr = st["height_m"] if st else None
        if st:
            shit.add(sk)
        use_chm = chm is not None and not st            # ADR 0339: an authored stand wins over the height model
        if use_chm:                         # openings of the model are no stand: no HLOD, no forest-floor mask
            gaps = None if poly.is_empty else chm.gaps(poly, CHM_GAP_H, CHM_GAP_AREA)
            if gaps is not None:
                chm_rep["openings_m2"] += float(gaps.area)
                poly = shapely.make_valid(poly.difference(gaps))
        forests.append(poly)
        forest_mix.append((poly, fk))
        if st and st.get("hlod_crown_band") and fk == "broadleaf":
            crown_bands.append(poly)
        P = _scatter(full, st.get("spacing_m", SPACING.get(rodzaj, 4.5)) if st else SPACING.get(rodzaj, 4.5), rng)
        sp = pick(rng, st.get("mix", MIX.get(kat, MIX[None])) if st else MIX.get(kat, MIX[None]), len(P))
        if use_chm and len(P):
            wi = np.clip(np.rint(P[:, 0] - hf.x0).astype(int), 0, W - 1)
            wj = np.clip(np.rint(hf.y1 - P[:, 1]).astype(int), 0, H - 1)
            inner = None
            if chm_inner is not None and fk == "conifer":
                inner = shapely.contains_xy(chm_inner, P[:, 0], P[:, 1]) & ~near_road(P, CHM_EDGE_ZONE_M)
            sp = chm_species(P, sp, fk, wet_grid[wj, wi], inner)
        emit(P, sp, rng, f"bdot:{f['id']}", 1.0 if hr else (0.7 if rodzaj == "zagajnik" else 1.0), fk=fk, hrange=hr)
        if use_chm:
            out[n_stand:], cn = chm_canopy(out[n_stand:], chm)
            chm_rep["stands"] += 1
            for k_, v_ in cn.items():
                chm_rep[k_] += v_
        if st:
            ye_mask = np.zeros(len(out) - n_stand, bool)
            if "young_edge" in st and len(out) > n_stand:
                yw, (ylo, yhi), ydir = st["young_edge"]
                TP = np.array([[t["e"], t["n"]] for t in out[n_stand:]])
                ye_mask = _in_facing_edge(full, TP, yw, ydir)
                for t, is_ye in zip(out[n_stand:], ye_mask):
                    if is_ye and t["p"] != "tree_shrub":
                        u = (_seed(f"ye:{t['e']},{t['n']}") % 1000) / 999.0
                        t["h"] = round(float(ylo + (yhi - ylo) * u), 1)
                        if t["p"] == "tree_pine":
                            t["p"], t["v"] = "tree_pineyoung", 0
                        elif t["p"] == "tree_birch":
                            t["p"], t["v"] = "tree_birchyoung", 0
                        elif t["p"] == "tree_spruce":
                            t["v"] = SPRUCE_OPEN
            n_em = 0
            if "emergent" in st:
                share, (elo, ehi) = st["emergent"]
                for t, is_ye in zip(out[n_stand:], ye_mask):
                    if is_ye:
                        continue
                    u = (_seed(f"em:{t['e']},{t['n']}") % 100000) / 99999.0
                    if t["p"] != "tree_shrub" and u < share:
                        t["h"] = round(float(elo + (ehi - elo) * u / share), 1)
                        n_em += 1
            hs = [t["h"] for t in out[n_stand:] if t["p"] != "tree_shrub"]
            srep["applied"].append({"id": st["id"], "bdot": f["id"], "trees": len(hs), "emergent": n_em,
                                    "h_median_m": round(float(np.median(hs)), 1) if hs else None,
                                    "h_max_m": round(float(max(hs)), 1) if hs else None})
        if rodzaj == "las":
            P = _scatter(full.buffer(-2.0), UNDER_SPACING, rng)
            names = list(UNDERSTOREY)
            w = np.array([UNDERSTOREY[k][2] for k in names])
            sp = rng.choice(names, size=len(P), p=w / w.sum())
            if fk == "broadleaf":           # no conifer regeneration under a broadleaf stand
                sp = np.array([{"spruce": "birchyoung", "pineyoung": "shrub"}.get(k, k) for k in sp])
            if use_chm and fk == "conifer" and chm_inner is not None and len(P):
                # r2: inside a pine stand the second storey is spruce regeneration and hazel, birch saplings are few
                inn = shapely.contains_xy(chm_inner, P[:, 0], P[:, 1]) & ~near_road(P, CHM_EDGE_ZONE_M)
                sp = np.array(sp, dtype=object)
                for k_ in np.nonzero(inn & (sp == "birchyoung"))[0]:
                    u_ = _hash01(f"ub:{round(float(P[k_, 0]), 2)},{round(float(P[k_, 1]), 2)}")
                    if u_ >= CHM_CONIFER_UNDER_BIRCH:
                        sp[k_] = "spruce" if u_ < 0.5 * (1.0 + CHM_CONIFER_UNDER_BIRCH) else "shrub"
            n0 = len(out)
            emit(P, sp, rng, f"bdot:{f['id']}:under", 1.0, fk=fk, spruce_v="open")
            ranged(n0, {k: v[:2] for k, v in UNDERSTOREY.items()})
            # forest floor plants where the floor is seen from a road (High tier only)
            # ADR 0245: every candidate draws its attributes and the near-road test only drops it afterwards. Before,
            # the candidates were filtered first, so a new kerb / paved area changed the number of draws and shifted
            # the stream of the stand mantle (:edge) drawn next - trees moved far outside the edited spot (ADR 0173).
            P = _scatter(full.buffer(-1.0), FLOOR_SPACING, rng)
            n0 = len(out)
            emit(P, ["floor"] * len(P), rng, f"bdot:{f['id']}:floor", 1.0, tier="high",
                 keep=near_road(P, FLOOR_ROAD_M) if len(P) else None)
            n_floor += len(out) - n0
        # edge (ADR 0187): mantle of three bands with rising height along the outline (partial by segment hash, M68)
        for bi, (d_in, d_out, step, table) in enumerate(MANTLE[fk]):
            band = full.buffer(d_out).difference(full.buffer(d_in))
            P = _scatter(band, step, rng)
            keep = _mantle_keep(full, P, f["id"], bi)
            if bi == 1 and st and "young_edge" in st and len(P):
                yw, _, ydir = st["young_edge"]
                keep = keep | _in_facing_edge(full, P, yw, ydir)
            P = P[keep]
            names = list(table)
            w = np.array([table[k][0] for k in names])
            sp = rng.choice(names, size=len(P), p=w / w.sum()) if len(P) else []
            if use_chm and fk == "conifer" and chm_inner is not None and len(P):
                # r2: birch stands at the edge of a pine stand in groups, not as an even pale hem
                sp = np.array(sp, dtype=object)
                swap = {"birchyoung": "pineyoung" if "pineyoung" in table else "spruce", "birch": "pine"}
                for k_ in range(len(P)):
                    if sp[k_] in swap and swap[sp[k_]] in table and _vnoise(
                            float(P[k_, 0]), float(P[k_, 1]), CHM_MANTLE_BIRCH[0], "mb") < CHM_MANTLE_BIRCH[1]:
                        sp[k_] = swap[sp[k_]]
            n0 = len(out)
            emit(P, sp, rng, f"bdot:{f['id']}:edge", 1.0, fk=fk, spruce_v="open")
            ranged(n0, table)
            if hr:                          # measured stand (ADR 0170): the mantle stays under 0.6 of its canopy
                for t in out[n0:]:
                    if t["p"] != "tree_shrub":
                        t["h"] = round(min(t["h"], hr[1] * 0.6 * (0.5 + 0.25 * bi)), 1)
            if use_chm and len(out) > n0:   # ADR 0339: the mantle stays under the measured stand behind it (a 12 m
                Q = np.array([[t["e"], t["n"]] for t in out[n0:]])      # mantle before a 4 m plantation was a hedge)
                _, st_h, _, ins = chm.sample(Q, CHM_GAP_H)
                for t, h_, in_ in zip(out[n0:], st_h, ins):
                    if in_ and t["p"] != "tree_shrub":
                        t["h"] = round(min(t["h"], max(2.0, float(h_) * (0.45 + 0.2 * bi))), 1)
                # no stand behind this part of the BDOT outline (the wood ends further in, a clear-cut reaches the
                # outline): no mantle either - a line of shrubs in the open marked the map outline, not a stand edge
                out[n0:] = [t for t, h_, in_ in zip(out[n0:], st_h, ins) if not in_ or h_ >= CHM_GAP_H]
        if cut is not None and len(out) > n_stand:
            Q = np.array([[t["e"], t["n"]] for t in out[n_stand:]])
            gone = shapely.contains_xy(cut, Q[:, 0], Q[:, 1])
            crep["applied"][-1]["trees_removed"] = int(gone.sum())
            out[n_stand:] = [t for t, g in zip(out[n_stand:], gone) if not g]
    for f in src["bdot10k"]["OT_PTRK_A"]:
        poly = PV._poly_local(f["geometry"]["coordinates"], origin)
        rng = np.random.default_rng(_seed(f["id"]))
        P = _scatter(poly, 2.5, rng)
        emit(P, ["shrub"] * len(P), rng, f"bdot:{f['id']}")
    for f in src["bdot10k"]["OT_OIPR_P"]:
        q = np.asarray(f["geometry"]["coordinates"], float) - origin
        rng = np.random.default_rng(_seed(f["id"]))
        r = f["props"].get("rodzaj")
        if r == "kępa krzewów lub kosodrzewiny":
            P = q + rng.normal(0, 1.5, (5, 2))
            emit(P, ["shrub"] * 5, rng, f"bdot:{f['id']}")
        elif r == "mały las":
            P = q + rng.normal(0, 6.0, (10, 2))
            emit(P, pick(rng, MIX[None], 10), rng, f"bdot:{f['id']}")
        else:
            k = int(rng.integers(1, 4))
            P = q + rng.normal(0, 2.5, (k, 2)) * (k > 1)
            emit(P, pick(rng, [0.05, 0.3, 0.05, 0.3, 0.3, 0.0], k), rng, f"bdot:{f['id']}")
    crep["stale"] = [{"id": oid, "bdot": bid} for bid, (_, oid) in clear.items() if bid not in hit]
    report["forest_clearings"] = crep
    srep["stale"] = [{"id": st["id"], "bdot": bid} for bid, st in stands.items() if bid not in shit]
    report["forest_stands"] = srep
    if chm is not None:                     # ADR 0339: key only on tiles with a canopy height model
        chm_rep["openings_m2"] = round(chm_rep["openings_m2"], 1)
        hs = [t["h"] for t in out if t.get("fk") and str(t["src"]).startswith("bdot:")
              and not str(t["src"]).endswith((":edge", ":under", ":floor"))]
        if hs:
            chm_rep["canopy_h_m"] = {k_: round(float(np.percentile(hs, q_)), 1)
                                     for k_, q_ in (("p10", 10), ("p50", 50), ("p90", 90), ("max", 100))}
        chm_rep["source"] = {k_: chm.meta.get("source", {}).get(k_)
                             for k_ in ("product", "fetched", "survey_date", "missing_share")}
        chm_rep["sample_coverage"] = chm.coverage_stats
        report["forest_chm"] = chm_rep
    if parks:  # ADR 0227: key only where `kind: park_replacement` is authored (no QA diff in other regions)
        report["park_replacements"] = {"applied": sorted(parks[k] for k in park_hits),
                                       "stale": sorted(v for k, v in parks.items() if k not in park_hits)}
    # ADR 0187: authored `kind: tree_stand` - wooded land that is no BDOT10k forest (allotment gardens, a park
    # wood) but closes the horizon on the photos. `polygons_en` (region-local E/N rings, like open_ground),
    # `height_m` [lo, hi] of its trees, `mix` {species: weight}, `spacing_m`, `category` (HLOD texture mix, default
    # broadleaf), `mantle: true` for the two outer mantle bands of a wood (gardens end at a fence, not in a mantle).
    # Laid out like a forest stand (canopy grid, no understorey, no forest floor) and merged into forest HLOD cells far away, so it is a continuous line at any distance. Source ids start
    # with "override:" (open_ground keeps them); the ground mask stays grass.
    trep = []
    for o in overrides or []:
        if o.get("kind") != "tree_stand":
            continue
        hr = tuple(float(v) for v in o["height_m"])
        unknown = set(o["mix"]) - set(SPECIES)
        if unknown or hr[0] <= 0 or hr[1] < hr[0]:
            raise ValueError(f"tree_stand {o['id']}: bad height_m or unknown species {sorted(unknown)}")
        mix = [float(o["mix"].get(k, 0.0)) for k in SPECIES]
        fk = o.get("category", "broadleaf")
        n_before = len(out)
        area = 0.0
        for k, ring in enumerate(o["polygons_en"]):
            poly = shapely.make_valid(shapely.Polygon(np.asarray(ring, float)))
            key = f"override:{o['id']}:{k}"
            rng = np.random.default_rng(_seed(key))
            P = _scatter(poly, float(o.get("spacing_m", 6.0)), rng)
            emit(P, pick(rng, mix, len(P)), rng, key, 1.0, fk=fk, hrange=hr, spruce_v="open")
            for bi, (d_in, d_out, step, table) in enumerate(MANTLE[fk][:2] if o.get("mantle") else []):
                band = poly.buffer(d_out).difference(poly.buffer(d_in))
                P = _scatter(band, step, rng)
                P = P[_mantle_keep(poly, P, key, bi)]
                names = list(table)
                w = np.array([table[n_][0] for n_ in names])
                sp = rng.choice(names, size=len(P), p=w / w.sum()) if len(P) else []
                n0 = len(out)
                emit(P, sp, rng, f"{key}:edge", 1.0, fk=fk, spruce_v="open")
                ranged(n0, table)
                for t in out[n0:]:
                    if t["p"] != "tree_shrub":
                        t["h"] = round(min(t["h"], hr[1] * 0.6 * (0.5 + 0.25 * bi)), 1)
            forest_mix.append((poly, fk))
            area += poly.area
        if "emergent" in o:
            share = float(o["emergent"]["share"])
            elo, ehi = (float(v) for v in o["emergent"]["height_m"])
            for t in out[n_before:]:
                if t["p"] == "tree_shrub" or t["src"].endswith(":edge"):
                    continue
                u = (_seed(f"em:{t['e']},{t['n']}") % 100000) / 99999.0
                if u < share:
                    t["h"] = round(float(elo + (ehi - elo) * u / share), 1)
        trep.append({"id": o["id"], "area_m2": round(area, 1), "trees": len(out) - n_before})
    report["tree_stands"] = trep
    report["_forest_cleared"] = cleared
    groups = _tree_group_overrides(overrides, np.asarray(origin, float))
    grep = {"lines": len(groups), "trees": 0, "groups": 0, "rows_grouped": 0}
    tr_handled = tree_rows["handled"] if tree_rows else set()
    tr_fallback = tree_rows.get("fallback", {}) if tree_rows else {}
    tr_cuts = shapely.union_all(tree_rows["cuts"]) if tr_fallback and tree_rows.get("cuts") else None
    n_fb = 0

    def tr_keep(f, line, P0, P):
        """ADR 0222: a BDOT row the tree_rows plan took over only in part keeps the trees of this rule on the rest of
        it (`fallback` geometry): candidates P0 (on the line) nearer to the taken / out-of-tile part are dropped, so
        are trunks P in the sight fields of the plan. None = the line is all this rule's (unchanged path)."""
        fb = tr_fallback.get(f"bdot:{f['id']}")
        if fb is None or not len(P0):
            return None
        rest = line.difference(fb.buffer(0.01))
        pts = shapely.points(np.asarray(P0, float))
        keep = np.ones(len(P0), bool) if rest.is_empty else shapely.distance(fb, pts) <= shapely.distance(rest, pts)
        if tr_cuts is not None:
            keep &= ~shapely.contains_xy(tr_cuts, P[:, 0], P[:, 1])
        return keep
    for f in src["bdot10k"]["OT_OIPR_L"]:
        if f["props"].get("rodzaj") != "rząd drzew":
            continue
        if f"bdot:{f['id']}" in tr_handled:     # ADR 0222: laid out by streetscape.tree_rows below
            continue
        line = shapely.LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)
        rng = np.random.default_rng(_seed(f["id"]))
        near = next((prm for gl, prm, _ in groups if line.distance(gl) <= prm["rows_replace_m"]), None)
        if near is not None:                    # the photos show clumps here, not the BDOT row (ADR 0069)
            P, _ = group_positions(line, rng, near)
            names = list(near["species"])
            w = np.array([near["species"][k] for k in names], float)
            n0 = len(out)
            emit(P, rng.choice(names, size=len(P), p=w / w.sum()), rng, f"bdot:{f['id']}:groups",
                 keep=tr_keep(f, line, P, P))
            n_fb += (len(out) - n0) if f"bdot:{f['id']}" in tr_fallback else 0
            grep["rows_grouped"] += 1
            continue
        P, Pj, sp, yh = avenue_row_candidates(line, rng)
        n0 = len(out)
        emit_avenue(Pj, sp, rng, f"bdot:{f['id']}", young_h=yh, keep=tr_keep(f, line, P, Pj))
        n_fb += (len(out) - n0) if f"bdot:{f['id']}" in tr_fallback else 0
    for gl, prm, key in groups:
        rng = np.random.default_rng(_seed(key))
        P, G = group_positions(gl, rng, prm)
        names = list(prm["species"])
        w = np.array([prm["species"][k] for k in names], float)
        # one species per clump (a clump of lindens, a clump of pines), as on the photos
        gsp = rng.choice(names, size=int(G.max()) + 1 if len(G) else 0, p=w / w.sum())
        n0 = len(out)
        emit(P, [gsp[g] for g in G], rng, key)
        grep["trees"] += len(out) - n0
        grep["groups"] += int(G.max()) + 1 if len(G) else 0
    if tree_rows:                               # ADR 0222 / ADR 0352 addendum: roadside rows (positions + species from plan)
        n_tr = len(out)
        for row in tree_rows["rows"]:
            if len(row["P"]):
                rng = np.random.default_rng(_seed(row["key"]) + 1)
                emit_avenue(row["P"], row["species"], rng, row["key"],
                            hrange=tree_rows["height_m"].get(row["key"]),
                            age_scale=row.get("age_scale", AVENUE_ROW_AGE_SCALE),
                            young_h=row.get("young_h"))
        planned = sum(len(r["P"]) for r in tree_rows["rows"])
        # blocked_dropped: planned trunks the clearance grid (roads / yards / buildings, dilated) refused - a trunk
        # the plan moved to the minimum set-back usually ends here (review of PR #101, FIX 3)
        report["tree_rows"] = {"planned": planned, "placed": len(out) - n_tr,
                               "blocked_dropped": planned - (len(out) - n_tr),
                               "lines_handled": len(tr_handled), "lines_partly_handled": len(tr_fallback),
                               "fallback_trees": n_fb, "plan": tree_rows["report"]}
    tpts = _tree_point_overrides(overrides)
    if tpts:
        grep["points"], grep["points_refused"] = 0, []
        for P, hs, spw, hr, key in tpts:
            rng = np.random.default_rng(_seed(key))
            names = list(spw)
            w = np.array([spw[k] for k in names], float)
            sp = str(rng.choice(names, p=w / w.sum()))
            i = np.clip(np.rint(P[:, 0] - hf.x0).astype(int), 0, W - 1)
            j = np.clip(np.rint(hf.y1 - P[:, 1]).astype(int), 0, H - 1)
            free = ~(hard if hard is not None else blocked)[j, i]
            for (x, y), zz, h0, g in zip(P, zc[j, i], hs, free):
                lo, hi = hr if hr and sp != "shrub" else HEIGHT[sp]
                h = h0 if h0 is not None else float(rng.uniform(lo, hi))
                v = int(rng.integers(0, NVAR.get(sp, 3)))
                yaw = float(rng.uniform(0, 6.2832))
                lean = float(rng.uniform(0, 0.05))
                if not g:
                    grep["points_refused"].append({"src": key, "at": [round(float(x), 1), round(float(y), 1)]})
                    continue
                out.append({"p": f"tree_{sp}", "v": v, "e": round(float(x), 2), "n": round(float(y), 2),
                            "z": round(float(zz), 2), "h": round(float(h), 1), "yaw": round(yaw, 3),
                            "lean": round(lean, 3), "src": key})
                grep["points"] += 1
    report["tree_groups"] = grep
    for nd in src["osm"]["nodes"]:
        if nd["tags"].get("natural") == "tree":
            q = np.asarray(nd["geometry"]["coordinates"], float)[None] - origin
            rng = np.random.default_rng(nd["osm_node"])
            emit(q, [osm_tree_species(nd["tags"])], rng, f"osm:node/{nd['osm_node']}")
    # self-seeded vegetation on unmown land
    for layer in ("OT_PTNZ_A", "OT_PTTR_A"):
        for f in src["bdot10k"][layer]:
            poly = PV._poly_local(f["geometry"]["coordinates"], origin)
            rng = np.random.default_rng(_seed(f["id"]) + 7)
            P = _scatter(poly, 14.0, rng)
            u = rng.uniform(0, 1, len(P))
            if layer == "OT_PTTR_A" and len(P):
                # ADR 0298 (review 2026-11-18 N4 "część pojedynczo na polu"): OT_PTTR_A is grassland / arable land in use -
                # owner drone photo 11 and the 2025 orthophoto show clean fields with scrub along the margins, not a
                # tree every 20 m. Keep SELF_SEED_EDGE_KEEP within SELF_SEED_EDGE_M of the polygon boundary (field
                # margins, ditches), SELF_SEED_FIELD_KEEP inside (a lone pear / willow). Same random stream.
                # ADR 0334 r2 (critic build #8 P1#7): on the strip farms of a rural tile the open field keeps no
                # scattered lone sapling at all - its trees are the clumps and baulk runs of field_plants
                d_edge = shapely.distance(shapely.points(P), poly.boundary)
                inside, edge = SELF_SEED_FIELD_KEEP, SELF_SEED_EDGE_KEEP
                if field_plants_on and poly.area >= FIELD_PLANT_MIN_M2:
                    # ... and the margin scrub stands in patches (SELF_SEED_PATCH_M cells of EPSG:2180), not one
                    # sapling every 40 m of every polygon border
                    inside = 0.0
                    edge = np.where(_u01(_h32(np.floor((P[:, 0] + origin[0]) / SELF_SEED_PATCH_M),
                                              np.floor((P[:, 1] + origin[1]) / SELF_SEED_PATCH_M), 1008)) < SELF_SEED_PATCH_SHARE,
                                    SELF_SEED_PATCH_KEEP, 0.0)
                P = P[u < np.where(d_edge <= SELF_SEED_EDGE_M, edge, inside)]
            else:
                P = P[u < 0.45]
            sp = pick(rng, [0.2, 0.35, 0.05, 0.05, 0.0, 0.35], len(P))
            emit(P, [SELF_SEEDED[k] for k in sp], rng, f"bdot:{f['id']}:self", 1.0)
    # ADR 0334: scrub and lone trees on the baulks between the strips of the field mosaic, samosiew on fallow strips
    # (positions and species from the layout hash - the same plant whichever tile builds it; one rng per plant)
    n0 = len(out)
    for P, sp, key, tag in (field_plants(src, origin, hf, road_dist) if field_plants_on else ()):
        emit(P[None], [sp], np.random.default_rng(key), f"field:{tag}", 1.0)
    report["field_plants"] = {"baulk": sum(1 for t in out[n0:] if t["src"] == "field:baulk"),
                              "clump": sum(1 for t in out[n0:] if t["src"] == "field:clump"),
                              "fallow": sum(1 for t in out[n0:] if t["src"] == "field:fallow")}
    # ADR 0179: authored open ground (override `kind: open_ground`, `polygons_en`: region-local E/N rings) - land the
    # orthophoto / photos show mown or bare (an airfield meadow) where the BDOT grass layers self-seed trees. Rule
    # trees inside are dropped after generation (the random streams of the features are untouched, ADR 0173);
    # trees of authored tree_groups stay.
    og = [o for o in overrides or [] if o.get("kind") == "open_ground"]
    if og:
        orep = []
        for o in og:
            area = shapely.union_all([shapely.make_valid(shapely.Polygon(np.asarray(r, float))) for r in o["polygons_en"]])
            if out:
                Q = np.array([[t["e"], t["n"]] for t in out])
                gone = shapely.contains_xy(area, Q[:, 0], Q[:, 1])
                gone &= np.array([not str(t.get("src", "")).startswith("override:") for t in out])
                out = [t for t, g in zip(out, gone) if not g]
                orep.append({"id": o["id"], "area_m2": round(area.area, 1), "trees_removed": int(gone.sum())})
        report["open_ground"] = orep
    # ADR 0186: no rule tree within 2.5 m of the stem of an authored kit tree (plantings.authored_trees)
    kpts = [q[:2] for o in overrides or [] if o.get("kind") == "tree_groups" and o.get("form") == "kit"
            for q in o.get("points_en", [])]
    if kpts and out:
        from scipy.spatial import cKDTree as _KD
        dk, _ = _KD(np.asarray(kpts, float)).query(np.array([[t["e"], t["n"]] for t in out]))
        report["tree_groups"]["rule_trees_at_kit_stems"] = int((dk < 2.5).sum())
        out = [t for t, d in zip(out, dk) if d >= 2.5]
    # thin out overlaps (< 1.8 m between trunks), deterministic order
    if out:
        P = np.array([[t["e"], t["n"]] for t in out])
        from scipy.spatial import cKDTree
        tree = cKDTree(P)
        keep = np.ones(len(P), bool)
        auth = np.array([str(t.get("src", "")).endswith(":points") for t in out])     # ADR 0186: traced stems stay
        floor = np.array([t["p"] == "tree_floor" for t in out])    # floor plants grow between the trunks (ADR 0187)
        for i, j in sorted(tree.query_pairs(1.8)):
            if keep[i] and keep[j] and not floor[i] and not floor[j]:
                if auth[j] and not auth[i]:
                    keep[i] = False
                else:
                    keep[j] = False
        out = [t for t, k in zip(out, keep) if k]
    cnt = {}
    for t in out:
        cnt[t["p"]] = cnt.get(t["p"], 0) + 1
    report["trees"] = cnt
    report["understorey"] = sum(1 for t in out if t["src"].endswith(":under"))
    report["forest_floor"] = sum(1 for t in out if t["src"].endswith(":floor"))
    report["forest_mantle"] = sum(1 for t in out if t["src"].endswith(":edge"))
    report["_forest_mix"] = forest_mix
    report["_forest_crown_bands"] = crown_bands
    return out, forests


# ADR 0334: plants of the field mosaic. WORKING_VALUE (orthophoto of Knyszyn / Tykocin read by eye: scrub stands on
# some baulks in runs of a few dozen metres, most baulks are bare grass; a lone pear / willow / birch every few hundred
# metres; fallow strips green over with birch / pine seedlings in patches). Review fields-s24 r1: evenly scattered
# lone saplings read as a sprinkle, so runs are rarer and denser, lone plants rarer, samosiew clustered.
BAULK_CELL_M = 7.0              # one candidate per this length of a strip edge
BAULK_SEG_M = 50.0              # scrub runs: a segment of a baulk is either a run or bare
BAULK_SEG_SHARE = 0.09          # share of segments that carry a run of scrub
BAULK_RUN_KEEP = 0.85           # candidates kept inside a run
BAULK_LONE_KEEP = 0.002         # candidates kept on bare segments (lone shrub / tree)
BAULK_SPECIES = (("shrub", 0.76), ("birchyoung", 0.12), ("pineyoung", 0.05), ("birch", 0.04), ("alder", 0.03))
# ADR 0334 r2 (fields2-s24, critic build #8 P1#7 "samotne drzewka równo rozsiane na polach"). WORKING_VALUE.
# A run of scrub is not a row of evenly spaced bushes: thickets of ~3 cells with thin stretches between them, and a
# second bush beside some of the thicket's plants. Trees in the open field stand in clumps on a baulk (kępy
# śródpolne: a few birches / alders / a pine with scrub under them), not one sapling per hectare.
BAULK_THICKET_CELLS = 3
BAULK_THICKET_SHARE = 0.6       # share of the 3-cell groups of a run that are a thicket
BAULK_THIN_KEEP = 0.12          # candidates kept in the thin stretches of a run
BAULK_PAIR_SHARE = 0.50         # thicket plants with a companion shrub 1.2-2.6 m along the baulk
CLUMP_CELL_M = 180.0            # EPSG:2180 lattice of the clump candidates
CLUMP_SHARE = 0.45              # cells with a clump
CLUMP_SIZE = (3, 8)             # plants per clump
CLUMP_SIGMA_M = (5.0, 1.2)      # scatter along / across the baulk
CLUMP_SPECIES = (("birch", 0.30), ("shrub", 0.30), ("birchyoung", 0.15), ("alder", 0.15), ("pine", 0.10))
FALLOW_SPACING_M = 12.0
FALLOW_KEEP = 0.30
FALLOW_PATCH_M = 36.0           # samosiew in patches (seed trees nearby, wet hollows), not an even scatter
FALLOW_PATCH_SHARE = 0.25
FALLOW_SPECIES = (("birchyoung", 0.45), ("pineyoung", 0.35), ("shrub", 0.20))
FIELD_PLANT_ROAD_M = 8.0
FIELD_PLANT_MIN_M2 = 20000.0     # strip farms only on a BDOT polygon >= 2 ha (small grass patches are not fields)


def _pick_species(table, u):
    names = [n for n, _ in table]
    c = np.cumsum([w for _, w in table])
    return [names[min(int(np.searchsorted(c, v * c[-1], side="right")), len(names) - 1)] for v in u]


def field_plants(src, origin, hf, road_dist=None):
    """[(P (2,) region-local, species, rng key, tag)] for the baulks and fallow strips of the field mosaic inside
    BDOT10k OT_PTTR_A, SELF_SEED_EDGE_M off the polygon border (the margin rule plants there) and FIELD_PLANT_ROAD_M
    off roads / yards (road_dist: metres, 1 m grid of hf; None = no test). Deterministic: hash of the layout."""
    feats = (src.get("bdot10k") or {}).get("OT_PTTR_A") or []
    if not feats:
        return []
    polys = {r: [] for r in FIELD_FLAG_B}
    for f in feats:
        r = (f.get("props") or {}).get("rodzaj")
        if r in polys:
            g = shapely.make_valid(PV._poly_local(f["geometry"]["coordinates"], origin))
            if g.area >= FIELD_PLANT_MIN_M2:
                polys[r].append(g)
    areas = {r: shapely.union_all(p) if p else shapely.Polygon() for r, p in polys.items()}
    arable_area = areas["uprawa na gruntach ornych"]
    all_area = shapely.union_all(list(areas.values()))
    if all_area.is_empty:
        return []
    inner = all_area.buffer(-SELF_SEED_EDGE_M)
    if inner.is_empty:
        return []
    shapely.prepare(inner)
    shapely.prepare(arable_area)
    H, W = hf.z.shape
    x0, y1 = hf.x0, hf.y1
    ox, oy = origin

    def keep_ok(Q):
        ins = shapely.contains_xy(inner, Q[:, 0], Q[:, 1])
        ins &= (Q[:, 0] >= x0) & (Q[:, 0] < x0 + W - 1) & (Q[:, 1] <= y1) & (Q[:, 1] > y1 - H + 1)
        if road_dist is not None and ins.any():
            i = np.clip(np.rint(Q[:, 0] - x0).astype(int), 0, W - 1)
            j = np.clip(np.rint(y1 - Q[:, 1]).astype(int), 0, H - 1)
            ins &= road_dist[j, i] > FIELD_PLANT_ROAD_M
        return ins

    out = []
    # --- baulks: candidates on a coarse grid snapped to the nearest strip edge, one per BAULK_CELL_M of edge
    # (4 m grid: every 7 m x >= 22 m catchment of an edge cell holds a node at any rotation, so a cell is found by
    # whichever tile owns its plant; the grid overhangs the tile by 25 m for the cells whose catchment crosses the seam)
    gx, gy = np.meshgrid(np.arange(x0 - 25.0, x0 + W + 25.0, 4.0), np.arange(y1 - H - 25.0, y1 + 25.0, 4.0))
    G = np.column_stack([gx.ravel(), gy.ravel()])
    G = G[shapely.contains_xy(all_area, G[:, 0], G[:, 1])]
    if len(G):
        L = field_layout(G[:, 0] + ox, G[:, 1] + oy)
        up = L["across"] >= 0.5 * L["w"]
        kE = L["k"] + up
        cell = np.floor(L["along"] / BAULK_CELL_M)
        key = np.unique(np.column_stack([L["bid"].astype(np.float64), kE, cell]), axis=0)
        bid, kE, cell = key[:, 0], key[:, 1], key[:, 2]
        # edge geometry of each key from one representative point of its block (seed, th, w)
        rep = {}
        for b, i in zip(L["bid"], range(len(G))):
            rep.setdefault(int(b), i)
        ri = np.array([rep[int(b)] for b in bid])
        th, w, sx, sy = L["th"][ri], L["w"][ri], L["sx"][ri], L["sy"][ri]
        jit = (_u01(_h32(bid, kE * 4099 + cell, 959)) - 0.5) * 0.7 * BAULK_CELL_M
        lat = (_u01(_h32(bid, kE * 4099 + cell, 960)) - 0.5) * 0.6
        s_c = (cell + 0.5) * BAULK_CELL_M + jit
        n = kE * w + lat

        def on_edge(n_, s_, m=slice(None)):
            # the point n_ metres across (wobbled strip coordinate, r2) and s_ along: fixed point of the wobble
            # (its Lipschitz constant is ~0.35, six rounds leave < 1 cm)
            # r3: the layout frame is warped - p = (seed + frame point) - warp(p), both noises in one iteration
            c_, sn_, bx, by = np.cos(th[m]), np.sin(th[m]), sx[m], sy[m]
            x_, y_ = bx + n_ * c_ - s_ * sn_, by + n_ * sn_ + s_ * c_
            for _ in range(12):
                d_ = n_ - field_wobble(x_, y_)
                wx_, wy_ = field_warp(x_, y_)
                x_, y_ = bx + d_ * c_ - s_ * sn_ - wx_, by + d_ * sn_ + s_ * c_ - wy_
            return x_, y_

        qx, qy = on_edge(n, s_c)
        Lq = field_layout(qx, qy)
        same = (Lq["bid"] == bid.astype(np.uint32)) & (Lq["block_edge"] > 3.0)
        # r2: a baulk exists only between two holdings (the shader's hasBaulk): one of the two strips has its own use
        zero = np.zeros(len(bid))
        own_lo = _u01(_h32(_h32(bid, kE - 1, 929).astype(np.float64), zero, 931)) < FIELD_OWN_SHARE_SHADER
        own_hi = _u01(_h32(_h32(bid, kE, 929).astype(np.float64), zero, 931)) < FIELD_OWN_SHARE_SHADER
        same &= own_lo | own_hi
        seg = np.floor(s_c / BAULK_SEG_M)
        run = _u01(_h32(bid, kE * 4099 + seg, 961)) < BAULK_SEG_SHARE
        thick = _u01(_h32(bid, kE * 4099 + np.floor(cell / BAULK_THICKET_CELLS), 981)) < BAULK_THICKET_SHARE
        u = _u01(_h32(bid, kE * 4099 + cell, 963))
        sel = same & (u < np.where(run, np.where(thick, BAULK_RUN_KEEP, BAULK_THIN_KEEP), BAULK_LONE_KEEP))
        Q = np.column_stack([qx - ox, qy - oy])[sel]
        ok = keep_ok(Q)
        hs = _h32(bid[sel], kE[sel] * 4099 + cell[sel], 965)
        sp = _pick_species(BAULK_SPECIES, _u01(hs))
        for q, s_, h, g in zip(Q, sp, hs, ok):
            if g:
                out.append((q, s_, int(h), "baulk"))
        # companion shrubs of the thicket plants
        pair = sel & run & thick & (_u01(_h32(bid, kE * 4099 + cell, 982)) < BAULK_PAIR_SHARE)
        if pair.any():
            ds = (1.2 + 1.4 * _u01(_h32(bid, kE * 4099 + cell, 984))) * np.where(_u01(_h32(bid, kE * 4099 + cell, 986)) < 0.5, -1.0, 1.0)
            px, py = on_edge((kE * w - lat)[pair], (s_c + ds)[pair], pair)
            Lp = field_layout(px, py)
            Q2 = np.column_stack([px - ox, py - oy])
            ok2 = keep_ok(Q2) & (Lp["bid"] == bid[pair].astype(np.uint32)) & (Lp["block_edge"] > 3.0)
            hs2 = _h32(bid[pair], kE[pair] * 4099 + cell[pair], 988)
            for q, h, g in zip(Q2, hs2, ok2):
                if g:
                    out.append((q, "shrub", int(h), "baulk"))
    # --- r2 clumps (kępy śródpolne): a lattice of candidates in EPSG:2180, each snapped to the nearest strip edge
    cm = CLUMP_CELL_M
    ci, cj = np.meshgrid(np.arange(np.floor((x0 + ox - 40.0) / cm), np.floor((x0 + W + ox + 40.0) / cm) + 1),
                         np.arange(np.floor((y1 - H + oy - 40.0) / cm), np.floor((y1 + oy + 40.0) / cm) + 1))
    ci, cj = ci.ravel(), cj.ravel()
    on = _u01(_h32(ci, cj, 990)) < CLUMP_SHARE
    ci, cj = ci[on], cj[on]
    if len(ci):
        cx = (ci + 0.1 + 0.8 * _u01(_h32(ci, cj, 992))) * cm
        cy = (cj + 0.1 + 0.8 * _u01(_h32(ci, cj, 994))) * cm
        Lc = field_layout(cx, cy)
        dn = np.where(Lc["across"] < 0.5 * Lc["w"], -Lc["across"], Lc["w"] - Lc["across"])
        cx, cy = cx + dn * np.cos(Lc["th"]), cy + dn * np.sin(Lc["th"])
        cnt = CLUMP_SIZE[0] + np.floor(_u01(_h32(ci, cj, 996)) * (CLUMP_SIZE[1] - CLUMP_SIZE[0] + 1)).astype(int)
        for i in range(len(ci)):
            if not (shapely.contains_xy(inner, cx[i] - ox, cy[i] - oy) and Lc["block_edge"][i] > 6.0):
                continue
            m = np.arange(cnt[i], dtype=np.float64)
            a_, b_ = np.full(len(m), ci[i] * 8191.0 + cj[i]), m
            # two uniforms -> a roughly normal offset (sum of two), along and across the baulk
            ga = (_u01(_h32(a_, b_, 998)) + _u01(_h32(a_, b_, 1000)) - 1.0) * 2.45
            gb = (_u01(_h32(a_, b_, 1002)) + _u01(_h32(a_, b_, 1004)) - 1.0) * 2.45
            c_, s_ = np.cos(Lc["th"][i]), np.sin(Lc["th"][i])
            mx = cx[i] + gb * CLUMP_SIGMA_M[1] * c_ - ga * CLUMP_SIGMA_M[0] * s_
            my = cy[i] + gb * CLUMP_SIGMA_M[1] * s_ + ga * CLUMP_SIGMA_M[0] * c_
            Q = np.column_stack([mx - ox, my - oy])
            hs = _h32(a_, b_, 1006)
            sp = _pick_species(CLUMP_SPECIES, _u01(hs))
            for q, sn, h, g in zip(Q, sp, hs, keep_ok(Q)):
                if g:
                    out.append((q, sn, int(h), "clump"))
    # --- fallow strips: samosiew
    sp_ = FALLOW_SPACING_M          # lattice in EPSG:2180 (the same nodes for every tile)
    fx, fy = np.meshgrid(np.arange(np.floor((x0 + ox) / sp_) * sp_ - ox, x0 + W, sp_),
                         np.arange(np.floor((y1 - H + oy) / sp_) * sp_ - oy, y1 + sp_, sp_))
    F = np.column_stack([fx.ravel(), fy.ravel()])
    F = F[shapely.contains_xy(arable_area, F[:, 0], F[:, 1])] if not arable_area.is_empty else F[:0]
    if len(F):
        ax, ay = F[:, 0] + ox, F[:, 1] + oy
        hj = _h32(np.floor(ax), np.floor(ay), 967)
        F = F + (np.column_stack([_u01(hj), _u01(_h32(np.floor(ax), np.floor(ay), 968))]) - 0.5) * FALLOW_SPACING_M * 0.8
        L = field_layout(F[:, 0] + ox, F[:, 1] + oy)
        use = field_use(L, True)
        u = _u01(_h32(np.floor(F[:, 0] + ox), np.floor(F[:, 1] + oy), 969))
        patch = _u01(_h32(np.floor((F[:, 0] + ox) / FALLOW_PATCH_M), np.floor((F[:, 1] + oy) / FALLOW_PATCH_M), 979))
        sel = (use == FIELD_USES.index("fallow")) & (u < FALLOW_KEEP) & (patch < FALLOW_PATCH_SHARE) & (L["block_edge"] > 3.0)
        sel &= np.minimum(L["across"], L["w"] - L["across"]) > 2.0
        Q = F[sel]
        ok = keep_ok(Q) & shapely.contains_xy(arable_area, Q[:, 0], Q[:, 1])
        hs = _h32(np.floor(Q[:, 0] + ox), np.floor(Q[:, 1] + oy), 971)
        sp = _pick_species(FALLOW_SPECIES, _u01(hs))
        for q, s_, h, g in zip(Q, sp, hs, ok):
            if g:
                out.append((q, s_, int(h), "fallow"))
    return out


# ADR 0298: self-seeded trees on BDOT10k OT_PTTR_A (land in agricultural use) - margins only. WORKING_VALUE.
SELF_SEED_EDGE_M = 8.0
SELF_SEED_EDGE_KEEP = 0.35
SELF_SEED_FIELD_KEEP = 0.02
SELF_SEED_PATCH_M = 60.0         # ADR 0334 r2 (rural strip farms): margin scrub in patches
SELF_SEED_PATCH_SHARE = 0.25
SELF_SEED_PATCH_KEEP = 0.90


# ------------------------------------------------------------------------------------------- farmland (ADR 0295, P1-4)
# Review 2026-11-18 P1-4: the dryness mask (COLOR_0.b) was the same 8 m / 2.5 m patch noise on every square metre away
# from the roads, so meadows and arable land read as one mottled carpet from the roundabout to the horizon; the owner's
# drone photo 11 and the GUGiK orthophoto show smooth strip fields, each of one tone, with sharp baulks. Inside BDOT10k
# OT_PTTR_A (grassland / arable land) the mask is now a mosaic of fields: one dryness level per field, a faint 40 m
# drift inside it and a rough baulk line between neighbours.
# The field LAYOUT is ESTIMATED: the repo has no cadastral parcels (EGiB), so blocks of parallel strips are laid out
# as a function of the EPSG:2180 position only (same pattern on both sides of a tile seam). Sizes WORKING_VALUE, read
# off the orthophoto of Knyszyn (strips 20-45 m wide, blocks 200-400 m).
FIELD_BLOCK_M = 300.0           # mean size of a block of parallel strips, m
FIELD_STRIP_M = (16.0, 40.0)    # strip width range per block, m (ADR 0334: narrower Podlasie strips)
FIELD_BAULK_M = 1.0             # half-width of the rough baulk line between two fields, m (mask grid = 1 m)
FIELD_BAULK_B = 0.78
FIELD_ROAD_M = 4.0              # the verge rule keeps the first metres beside a road
# dryness (COLOR_0.b) of a field by BDOT10k RODZAJ: lush sward ... dry, unmown meadow (VegetationGround.hlsl: gain
# 0.70 + 0.60 x smoothstep(0.05, 0.95, b))
FIELD_LEVELS = {"roślinność trawiasta": (0.06, 0.10, 0.16, 0.22, 0.30, 0.42, 0.58),
                "uprawa na gruntach ornych": (0.04, 0.08, 0.14, 0.24, 0.50)}
FIELD_DRIFT = 0.06              # peak-to-peak drift of the level inside one field
FIELD_STRIP_DEV = 0.05          # a strip differs from its block by up to this
FIELD_OWN_SHARE = 0.2           # share of strips with a use of their own
# Residential land (BDOT10k OT_PTZB_A of a housing RODZAJ) away from the roads = gardens and yards between houses:
# on the orthophoto mostly kept sward. Dryness GARDEN_B[0] + GARDEN_B[1] x (18 m patches with a little 2.5 m detail)
# instead of 0.25 + 0.75 x (8 m patches): the straw patches of unmanaged ground do not belong there. WORKING_VALUE.
GARDEN_RODZAJ = ("jednorodzinna", "wielorodzinna", "zagrodowa")
GARDEN_B = (0.12, 0.30)
# ADR 0298 (knyszyn-p2-s24, review 2026-11-18 N1 / N3): the mosaic levels above no longer reach the mesh. The High terrain
# band keeps 1 m vertices only near the roads (8 m elsewhere), Low is 2 m: the per-field level baked into COLOR_0.b lost
# its 2 m baulks and read as smudges, and the apron outside the tile could not carry it at all (hard seam on every tile
# edge). Farmland now carries a FLAG in COLOR_0.b and Kamion/World PBR draws the mosaic per pixel from the EPSG:2180
# position (game/Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl: same field on both sides of any seam). Every
# other ground keeps B <= GROUND_B_MAX so it never reads as a flag.
# ADR 0334 r3 (fields3-s24, critic wave10-pre P0 "prostokątna zielona łatka", dk65-07 f2_obl_maize = E 58 N 526, the
# border of a hay meadow and an arable field): grassland was 0.90 - on the mesh ramp from arable 1.00 down to a meadow
# the shader could not tell "meadow" from "leaving the farmland"; its margin rule (per-triangle flag gradient) painted
# the straddling 1 m terrain cells of the stair-stepped border as rough grass - hard-edged rectangles of a few metres
# (and cell-sized ones at the coarser terrain LODs). Grassland is now the LOW
# end of the channel: every ramp below the arable code leaves the farmland, and the cell between an arable field and a
# meadow is open rough grass (a baulk). Every other ground keeps GROUND_B_MIN <= B <= GROUND_B_MAX.
FIELD_FLAG_B = {"roślinność trawiasta": 0.00, "uprawa na gruntach ornych": 1.00}
GROUND_B_MAX = 0.80
GROUND_B_MIN = 0.07             # shader: grassland flag below KF_MEADOW_B0 .. KF_MEADOW_B1 = 0.020 .. 0.050
# r3: ragged field margins. A BDOT polygon edge is a ruler line on the 10 m+ scale (critic: "ostra, wektorowa krawędź"
# of a stubble field 300 m away); the crop now stops 1 .. 1 + FIELD_MARGIN_M[0] + FIELD_MARGIN_M[1] m short of the
# polygon / verge line, by a smooth EPSG:2180 noise of two scales (same on both sides of a tile seam), each BDOT kind on
# its own - between an arable field and a meadow a wavy strip of rough grass is left. WORKING_VALUE.
FIELD_MARGIN_M = (3.5, 1.5)
FIELD_MARGIN_CELL_M = (64.0, 19.0)
# r3 strip stubs: a strip of the layout that the outline of the farmland (BDOT polygon edge, road verge, wood) cuts
# down to a sliver - a few hundred m2 of another crop wedged into a field corner - is drawn by the shader as a small
# ruler-edged patch of its own colour. Nobody works a separate crop on 0.05 ha: a connected piece of one strip smaller
# than FIELD_STUB_M2 that the outline cuts (and that is not cut by the tile edge, where it goes on in the neighbour)
# is open rough ground - the unworked corner - and the margin rule then frays the crop edge beside it. First value
# 2500 m2 took 41 % of the farmland of dk65-07 (roads and woods cut most strips there); 600 m2. WORKING_VALUE.
FIELD_STUB_M2 = 600.0


def _h32(a, b, salt):
    h = (a.astype(np.int64).astype(np.uint32) * np.uint32(1597334677)
         ^ b.astype(np.int64).astype(np.uint32) * np.uint32(3812015801) ^ np.uint32(salt))
    h ^= h >> np.uint32(16)
    h *= np.uint32(2246822519)
    h ^= h >> np.uint32(13)
    return h


def _u01(h):
    return (h & np.uint32(0xFFFFFF)).astype(np.float64) / float(0xFFFFFF)


# ADR 0334 (fields-s24, critic build #5 pt 3): the shader draws a USE per strip (KamionFieldMosaic.hlsl KFUse); the
# generator mirrors it to put plants where the use / layout calls for them (baulk scrub, samosiew on fallow).
# (name, cumulative share) in shader order; arable 0..10, grassland 11..15. Shares WORKING_VALUE (see the shader).
FIELD_USES_ARABLE = (("cereal_ripe", 0.18), ("cereal_pale", 0.26), ("stubble", 0.44), ("stubble_baled", 0.50),
                     ("rape_stubble", 0.54), ("maize", 0.74), ("roots", 0.78), ("disked", 0.86), ("catch_crop", 0.90),
                     ("grass_ley", 0.96), ("fallow", 1.0))
FIELD_USES_GRASS = (("meadow_regrowth", 0.30), ("pasture", 0.50), ("meadow_mown", 0.62), ("meadow_hay", 0.72),
                    ("meadow_uncut", 1.0))
FIELD_USES = tuple(n for n, _ in FIELD_USES_ARABLE + FIELD_USES_GRASS)
FIELD_OWN_SHARE_SHADER = 0.55   # KF_OWN_SHARE
FIELD_BAULK_W = (0.4, 0.8)      # KF_BAULK_MIN_M, KF_BAULK_SPAN_M (r4b: 0.4-1.2 m per strip edge, was 1.0-2.6)


def _h32s(a, b, salt):
    """_h32 with a per-element salt (uint32 array)."""
    h = (a.astype(np.int64).astype(np.uint32) * np.uint32(1597334677)
         ^ b.astype(np.int64).astype(np.uint32) * np.uint32(3812015801) ^ salt.astype(np.uint32))
    h ^= h >> np.uint32(16)
    h *= np.uint32(2246822519)
    h ^= h >> np.uint32(13)
    return h


def _nearest2(x, y, cell, seed_fn):
    """Nearest and second-nearest jittered lattice seed (3 x 3 search) - the shader's loop. seed_fn(i, j) -> (sx, sy).
    Returns (i, j, s1x, s1y, s2x, s2y, d1, d2) arrays (squared distances)."""
    cx, cy = np.floor(x / cell), np.floor(y / cell)
    d1, d2 = np.full(x.shape, np.inf), np.full(x.shape, np.inf)
    s1x, s1y, s2x, s2y = (np.zeros(x.shape) for _ in range(4))
    bi, bj = np.zeros(x.shape), np.zeros(x.shape)
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            i, j = cx + di, cy + dj
            sx, sy = seed_fn(i, j)
            dd = (x - sx) ** 2 + (y - sy) ** 2
            m1 = dd < d1
            m2 = ~m1 & (dd < d2)
            d2 = np.where(m1, d1, np.where(m2, dd, d2))
            s2x = np.where(m1, s1x, np.where(m2, sx, s2x))
            s2y = np.where(m1, s1y, np.where(m2, sy, s2y))
            d1 = np.where(m1, dd, d1)
            s1x, s1y = np.where(m1, sx, s1x), np.where(m1, sy, s1y)
            bi, bj = np.where(m1, i, bi), np.where(m1, j, bj)
    return bi, bj, s1x, s1y, s2x, s2y, d1, d2


# ADR 0334 r2 (fields2-s24): KF_WOB_* - the strip coordinate meanders (cell m, amplitude m peak-to-peak, shader salt)
FIELD_WOBBLE = ((71.0, 1.8, 983), (17.0, 0.5, 953), (5.0, 0.12, 951))


def _kf_noise(x, y, s, salt):
    """KFNoise of the shader: value noise on an EPSG:2180 lattice of s metres, 0..1."""
    gx, gy = np.floor(x / s), np.floor(y / s)
    fx, fy = x / s - gx, y / s - gy
    fx, fy = fx * fx * (3.0 - 2.0 * fx), fy * fy * (3.0 - 2.0 * fy)
    a, b = _u01(_h32(gx, gy, salt)), _u01(_h32(gx + 1, gy, salt))
    c, d = _u01(_h32(gx, gy + 1, salt)), _u01(_h32(gx + 1, gy + 1, salt))
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def field_wobble(x, y):
    """Metres added to the across-strip coordinate at EPSG:2180 x, y (the shader's `wob`): the strip edges meander."""
    x, y = np.asarray(x, np.float64), np.asarray(y, np.float64)
    return sum((_kf_noise(x, y, s, salt) - 0.5) * a for s, a, salt in FIELD_WOBBLE)


# ADR 0334 r3 (fields3-s24): KF_WARP_* - the layout is looked up at a warped position (cell m, amplitude m peak-to-peak
# per axis, salts of the E and N component), so field edges bow by metres over 50-250 m
FIELD_WARP = ((230.0, 10.0, 1011, 1013), (53.0, 3.0, 1015, 1017))
# ADR 0334 r4 (fields4-s24): KF_WARP_X_M / KF_WARP_AX - a wide octave, so a block border 300-1000 m out is no ruled line
FIELD_WARP_FAR = ((610.0, 28.0, 1061, 1063),)


def field_warp(x, y):
    """(dE, dN) metres added to an EPSG:2180 position before the layout lookup (the shader's `lw - local`)."""
    x, y = np.asarray(x, np.float64), np.asarray(y, np.float64)
    dx = sum((_kf_noise(x, y, s, sa) - 0.5) * a for s, a, sa, _ in FIELD_WARP + FIELD_WARP_FAR)
    dy = sum((_kf_noise(x, y, s, sb) - 0.5) * a for s, a, _, sb in FIELD_WARP + FIELD_WARP_FAR)
    return dx, dy


def field_unwarp(xw, yw, wob_n=None, rounds=10):
    """EPSG:2180 position whose warped image is (xw, yw): fixed point of p = pw - warp(p) (Lipschitz ~0.2)."""
    x, y = np.array(xw, np.float64), np.array(yw, np.float64)
    for _ in range(rounds):
        dx, dy = field_warp(x, y)
        x, y = xw - dx, yw - dy
    return x, y


FIELD_DISTRICT_M = 1600.0       # KF_DISTRICT_M: one strip direction per district (a village's fields)
FIELD_BLOCK_HASH_OFS = 4096     # KF_BLOCK_HASH_OFS: _h32(i, j) == _h32(-i, -j), so signed block indices are offset
FIELD_STRETCH = 3.0             # KF_STRETCH: blocks 3x longer along the strips than across


def field_layout(x, y):
    """Strip layout of the farmland mosaic at EPSG:2180 positions x, y (arrays of one shape) - the exact mirror of
    KamionFieldMosaic.hlsl (ADR 0334): district (FIELD_DISTRICT_M lattice) -> long axis of the strips; blocks = Voronoi
    cells of the FIELD_BLOCK_M lattice in the frame stretched FIELD_STRETCH x along that axis; strip normal th (+-5.7 deg
    per block), width w; across = projection of (P - block seed) on the normal plus field_wobble (r2), modulo w. Returns a dict of arrays: fid,
    bid (uint32), k (strip index), across (m from the strip's lower edge), along (m), w, th, block_edge (m to the block
    / district border), sx, sy (block seed, EPSG:2180)."""
    x0_, y0_ = np.asarray(x, np.float64), np.asarray(y, np.float64)
    wdx, wdy = field_warp(x0_, y0_)
    x, y = x0_ + wdx, y0_ + wdy         # r3: the layout frame is the warped position (shader `lw`)
    DM = FIELD_DISTRICT_M
    di_, dj_, sdx, sdy, sdx2, sdy2, e1, e2 = _nearest2(
        x, y, DM, lambda i, j: ((i + 0.15 + 0.7 * _u01(_h32(i, j, 971))) * DM, (j + 0.15 + 0.7 * _u01(_h32(i, j, 973))) * DM))
    district_edge = (e2 - e1) / np.maximum(2.0 * np.hypot(sdx2 - sdx, sdy2 - sdy), 1e-3)
    dsalt = _h32(di_, dj_, 977)
    thD = np.pi * _u01(_h32(di_, dj_, 975))
    ax, ay = np.cos(thD), np.sin(thD)
    nx, ny = -ay, ax
    r0x, r0y = x - sdx, y - sdy
    qx = (r0x * ax + r0y * ay) / FIELD_STRETCH
    qy = r0x * nx + r0y * ny
    BM = FIELD_BLOCK_M
    HO = FIELD_BLOCK_HASH_OFS
    bi, bj, s1x, s1y, s2x, s2y, d1, d2 = _nearest2(
        qx, qy, BM, lambda i, j: ((i + 0.15 + 0.7 * _u01(_h32s(i + HO, j + HO, np.uint32(911) ^ dsalt))) * BM,
                                  (j + 0.15 + 0.7 * _u01(_h32s(i + HO, j + HO, np.uint32(913) ^ dsalt))) * BM))
    bi, bj = bi + HO, bj + HO           # hashed indices (the shader's hb)
    L = np.maximum(np.hypot(s2x - s1x, s2y - s1y), 1e-3)
    nqx, nqy = (s2x - s1x) / L, (s2y - s1y) / L
    block_edge = (d2 - d1) / np.maximum(2.0 * L, 1e-3) / np.hypot(nqx / FIELD_STRETCH, nqy)
    block_edge = np.minimum(block_edge, district_edge)
    th = thD + 0.5 * np.pi + (_u01(_h32s(bi, bj, np.uint32(917) ^ dsalt)) - 0.5) * 0.2
    w = FIELD_STRIP_M[0] + (FIELD_STRIP_M[1] - FIELD_STRIP_M[0]) * _u01(_h32s(bi, bj, np.uint32(919) ^ dsalt))
    sx = sdx + ax * (s1x * FIELD_STRETCH) + nx * s1y
    sy = sdy + ay * (s1x * FIELD_STRETCH) + ny * s1y
    rx, ry = x - sx, y - sy
    wob = field_wobble(x0_, y0_)       # the wobble noise is read at the true position (shader: KFNoise(local))
    t = (rx * np.cos(th) + ry * np.sin(th) + wob) / w
    k = np.floor(t)
    bid = _h32s(bi, bj, np.uint32(923) ^ dsalt)
    fid = _h32(bid.astype(np.float64), k, 929)
    return {"fid": fid, "bid": bid, "k": k, "across": (t - k) * w, "along": -rx * np.sin(th) + ry * np.cos(th),
            "w": w, "th": th, "block_edge": block_edge, "sx": sx, "sy": sy, "wob": wob}


def field_ids(x, y):
    """(field id, block id), uint32, at EPSG:2180 positions x, y: the strip of the mosaic block (field_layout). A pure
    function of the position, so two tiles agree along their seam."""
    L = field_layout(x, y)
    return L["fid"], L["bid"]


def field_use(L, arable):
    """Use index (FIELD_USES) of the strips of layout L (field_layout); arable: bool array / scalar (BDOT rodzaj)."""
    fid = L["fid"].astype(np.float64)
    bid = L["bid"].astype(np.float64)
    zero = np.zeros(fid.shape)
    own = _u01(_h32(fid, zero, 931)) < FIELD_OWN_SHARE_SHADER
    r = np.where(own, _u01(_h32(fid, zero, 937)), _u01(_h32(bid, zero, 939)))
    ca = np.array([c for _, c in FIELD_USES_ARABLE])
    cg = np.array([c for _, c in FIELD_USES_GRASS])
    ua = np.minimum(np.searchsorted(ca, r, side="right"), len(ca) - 1)
    ug = len(ca) + np.minimum(np.searchsorted(cg, r, side="right"), len(cg) - 1)
    return np.where(np.asarray(arable, bool), ua, ug)


def field_mosaic(src, origin, hf, with_kind=False, with_fid=False):
    """(level, inside[, kind]): dryness level (H, W) of the farmland mosaic and its mask - the cells inside BDOT10k
    OT_PTTR_A; kind = 1-based index into sorted(FIELD_LEVELS). level carries the baulks and the in-field drift (QA
    reference of the per-pixel shader since ADR 0298; the mesh gets the flag only)."""
    H, W = hf.z.shape
    feats = (src.get("bdot10k") or {}).get("OT_PTTR_A") or []
    inside = np.zeros((H, W), bool)
    kind = np.zeros((H, W), np.uint8)
    kinds = sorted(FIELD_LEVELS)
    for n, rodzaj in enumerate(kinds, 1):
        m = PV.rasterize_polys([PV._poly_local(f["geometry"]["coordinates"], origin) for f in feats
                                if (f.get("props") or {}).get("rodzaj") == rodzaj], hf)
        kind[m] = n
        inside |= m
    if not inside.any():
        return (np.zeros((H, W), np.float32), inside) + ((kind,) if with_kind else ()) \
            + ((np.zeros((H, W), np.uint32),) if with_fid else ())
    X = origin[0] + hf.x0 + np.arange(W)[None, :] + np.zeros((H, 1))
    Y = origin[1] + hf.y1 - np.arange(H)[:, None] + np.zeros((1, W))
    fid, bid = field_ids(X, Y)
    zero = np.zeros(fid.shape)
    # a block of strips is mostly one use (the orthophoto: neighbouring strips of a block differ a little, blocks
    # differ a lot): the block draws the level, a strip moves it by +-FIELD_STRIP_DEV, FIELD_OWN_SHARE of the strips
    # draw their own
    own = _u01(_h32(fid.astype(np.float64), zero, 931)) < FIELD_OWN_SHARE
    r = np.where(own, _u01(_h32(fid.astype(np.float64), zero, 937)), _u01(_h32(bid.astype(np.float64), zero, 939)))
    dev = (_u01(_h32(fid.astype(np.float64), zero, 943)) - 0.5) * 2.0 * FIELD_STRIP_DEV
    level = np.zeros((H, W), np.float64)
    for n, rodzaj in enumerate(kinds, 1):
        lv = np.asarray(FIELD_LEVELS[rodzaj])
        level = np.where(kind == n, lv[np.minimum((r * len(lv)).astype(int), len(lv) - 1)] + dev, level)
    level += FIELD_DRIFT * (metric_patch_field(hf.x0 + np.arange(W), hf.y1 - np.arange(H), 40.0, 941) - 0.5)
    edge = np.zeros((H, W), bool)                    # baulk: a neighbour cell belongs to another field or land class
    key = fid.astype(np.int64) * 4 + kind
    edge[:, 1:] |= key[:, 1:] != key[:, :-1]
    edge[1:, :] |= key[1:, :] != key[:-1, :]
    baulk = ndimage.distance_transform_edt(~edge) <= FIELD_BAULK_M
    level = np.where(baulk, FIELD_BAULK_B, level)
    return (np.clip(level, 0.0, 1.0).astype(np.float32), inside) + ((kind,) if with_kind else ()) \
        + ((fid,) if with_fid else ())


def ground_masks(src, origin, hf, dist_road, forests, cleared=(), report=None):
    """(H, W, 4) float32 terrain vertex colours (see module doc)."""
    H, W = hf.z.shape
    R = np.clip(dist_road / 20.0, 0, 1)
    G = PV.rasterize_polys(forests, hf).astype(float)
    lawns = [PV._poly_local(a["geometry"]["coordinates"], origin) for a in src["osm"]["areas"]
             if a["tags"].get("landuse") == "grass" or a["tags"].get("leisure") in ("park", "playground", "pitch")]
    mapped_lawn = PV.rasterize_polys(lawns, hf)
    east = hf.x0 + np.arange(W)
    north = hf.y1 - np.arange(H)
    # ADR0109 r1: road proximity is not evidence of a uniformly maintained lawn.
    # Keep the mapped lawns quieter, but let the verges retain metre-scale
    # patches of green regrowth and straw. The secondary field breaks the large
    # cell shape without leaf-sized procedural noise. All values WORKING_VALUE,
    # not surveyed moisture, salt damage or pedestrian paths.
    large = metric_patch_field(east, north, 8.0, 881)
    small = metric_patch_field(east, north, 2.5, 883)
    dry = np.clip((.8 * large + .2 * small - .5) * 2.4 + .5, 0, 1)
    B = np.where(mapped_lawn, .06 + dry * .40,
                 np.where(dist_road < 4.0, .08 + dry * .84, .25 + dry * .75))
    # ADR 0295 (review 2026-11-18 P1-4): farmland = a mosaic of fields, not the patch noise
    flevel, finside, fkind, ffid = field_mosaic(src, origin, hf, with_kind=True, with_fid=True)
    fields = finside & ~mapped_lawn & (dist_road >= FIELD_ROAD_M) & ~G.astype(bool)
    n_stub = 0
    if fields.any():
        # r3 strip stubs (FIELD_STUB_M2): connected pieces of one strip and one kind, split along the strip seams
        key = ffid.astype(np.int64) * 4 + fkind
        seam = np.zeros((H, W), bool)
        seam[:, 1:] |= key[:, 1:] != key[:, :-1]
        seam[1:, :] |= key[1:, :] != key[:-1, :]
        lab, nlab = ndimage.label(fields & ~seam)
        if nlab:
            area = np.bincount(lab.ravel(), minlength=nlab + 1)
            edge_lab = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
            tiny = area < FIELD_STUB_M2
            tiny[0] = False
            tiny[edge_lab] = False
            # only pieces cut by the OUTLINE of the farmland (short strips at a block corner inside a field stay)
            cut = np.zeros(nlab + 1, bool)
            cut[np.unique(lab[ndimage.binary_dilation(~fields, iterations=2)])] = True
            tiny &= cut
            stub = tiny[lab]
            if stub.any():
                # the seam cells around a stub go with it (a seam between a stub and a kept strip stays with the strip)
                grown = ndimage.binary_dilation(stub, iterations=1) & fields & seam
                kept = ndimage.binary_dilation((lab > 0) & ~stub, iterations=1)
                stub |= grown & ~kept
                n_stub = int(tiny.sum())
                fields &= ~stub
    if fields.any():
        # r3 ragged margin (FIELD_MARGIN_M): distance to the edge of the own kind, compared with a smooth noise
        ex, ny = np.meshgrid(origin[0] + east, origin[1] + north)
        mw = 1.0 + FIELD_MARGIN_M[0] * _kf_noise(ex, ny, FIELD_MARGIN_CELL_M[0], 1031) ** 1.5 \
            + FIELD_MARGIN_M[1] * _kf_noise(ex, ny, FIELD_MARGIN_CELL_M[1], 1033)
        keep = np.zeros_like(fields)
        for n in (1, 2):
            fk = fields & (fkind == n)
            if fk.any():
                # the array border is not a field edge (the field goes on in the neighbouring tile)
                d_in = ndimage.distance_transform_edt(np.pad(fk, 1, constant_values=True))[1:-1, 1:-1]
                keep |= fk & (d_in > mw)
        fields = keep
    if report is not None:
        report["farmland"] = {"cells_m2": int(fields.sum()), "share": round(float(fields.mean()), 4),
                              "b_std_before": round(float(B[fields].std()), 4) if fields.any() else None,
                              "b_std_after": round(float(flevel[fields].std()), 4) if fields.any() else None,
                              "b_mean_before": round(float(B[fields].mean()), 4) if fields.any() else None,
                              "b_mean_after": round(float(flevel[fields].mean()), 4) if fields.any() else None,
                              "layout": "ESTIMATED strips (no cadastral parcels in the repo)",
                              "strip_stubs_removed": n_stub}
    gardens = PV.rasterize_polys([PV._poly_local(f["geometry"]["coordinates"], origin)
                                  for f in (src.get("bdot10k") or {}).get("OT_PTZB_A") or []
                                  if str((f.get("props") or {}).get("rodzaj", "")).strip() in GARDEN_RODZAJ], hf)
    gardens &= ~fields & ~mapped_lawn & (dist_road >= FIELD_ROAD_M) & ~G.astype(bool)
    calm = GARDEN_B[0] + GARDEN_B[1] * (.75 * metric_patch_field(east, north, 18.0, 947) + .25 * small)
    if report is not None:
        report["farmland"].update({"garden_cells_m2": int(gardens.sum()),
                                   "garden_b_mean_before": round(float(B[gardens].mean()), 4) if gardens.any() else None,
                                   "garden_b_mean_after": round(float(calm[gardens].mean()), 4) if gardens.any() else None,
                                   "garden_b_std_before": round(float(B[gardens].std()), 4) if gardens.any() else None,
                                   "garden_b_std_after": round(float(calm[gardens].std()), 4) if gardens.any() else None})
    flag = np.zeros((H, W), np.float32)
    kinds = sorted(FIELD_LEVELS)
    for n, rodzaj in enumerate(kinds, 1):
        flag = np.where(fkind == n, FIELD_FLAG_B[rodzaj], flag)
    if report is not None:
        report["farmland"]["encoding"] = "COLOR_0.b flag (0.00 grassland, 1.00 arable), mosaic per pixel (ADR 0298 / 0334 r3)"
    B = np.where(fields, flag, np.clip(np.where(gardens, calm, B), GROUND_B_MIN, GROUND_B_MAX))
    bare_polys = [PV._poly_local(f["geometry"]["coordinates"], origin) for f in src["bdot10k"]["OT_PTNZ_A"]]
    bare_polys += [PV._poly_local(a["geometry"]["coordinates"], origin) for a in src["osm"]["areas"]
                   if a["tags"].get("landuse") in ("construction", "brownfield")]
    bare_polys += list(cleared)             # authored forest clearings (ADR 0163): sand on the orthophoto
    A = PV.rasterize_polys(bare_polys, hf).astype(float)
    A *= .40 + .60 * metric_patch_field(east, north, 3.5, 882)
    C = np.stack([R, G, B, A], axis=-1)
    C = ndimage.gaussian_filter(C, sigma=(1.5, 1.5, 0))
    C[..., 0] = np.where(dist_road <= 0.0, 0.0, C[..., 0])      # exactly 0 under roads / yards (no grass there)
    return C.astype(np.float32)


def authored_meadow(col, hf, origin, overrides, hard_mask):
    """Feather the mown sward into the existing terrain masks using world-space stations."""
    for item in overrides:
        if item.get("kind") != "mown_meadow":
            continue
        ring = shapely.geometry.Polygon(np.asarray(item["polygon_epsg2180"], float))
        feather = float(item["feather_m"])
        if not ring.is_valid or ring.is_empty or not np.isfinite(feather) or feather <= 0:
            raise ValueError(f"{item['id']}: invalid mown meadow or feather")
        e = origin[0] + hf.x0 + np.arange(hf.z.shape[1])
        n = origin[1] + hf.y1 - np.arange(hf.z.shape[0])
        west, south, east, north = ring.bounds
        cols = np.flatnonzero((e >= west) & (e <= east))
        rows = np.flatnonzero((n >= south) & (n <= north))
        if not len(rows) or not len(cols):
            continue
        window = np.ix_(rows, cols)
        x, y = np.meshgrid(e[cols], n[rows])
        inside = shapely.contains_xy(ring, x, y) & ~hard_mask[window]
        dist = shapely.distance(shapely.points(x[inside], y[inside]), ring.boundary)
        weight = np.clip(dist / feather, 0., 1.)
        weight = weight * weight * (3. - 2. * weight)
        # WORKING_VALUE, K64-015: muted dry sward with wide gentle variations.
        patch = metric_patch_field(e[cols], n[rows], 23., 1055)[inside]
        ij = rows[np.nonzero(inside)[0]], cols[np.nonzero(inside)[1]]
        col[ij + (2,)] += weight * (0.32 + 0.16 * patch - col[ij + (2,)])
        col[ij + (3,)] *= 1. - weight


def authored_bare_ground(col, hf, origin, overrides, hard_mask):
    """Colour opted-in planting islands as bare soil without adding hard geometry.

    The alpha channel is the existing terrain bare-soil mask. The painted area
    is limited to the authored rings and never modifies hard surfaces, the hard
    mask, collision, or vegetation placement. No opt-in means an exact no-op.
    """
    from shapely.geometry import Polygon

    origin = np.asarray(origin, float)
    polys = []
    for o in overrides or []:
        if o.get("kind") == "paved_area" and o.get("bare_soil_holes") is True:
            polys.extend(Polygon(np.asarray(h, float) - origin) for h in o.get("holes_epsg2180", []))
        elif o.get("kind") == "unpaved_area" and o.get("bare_soil") is True:
            ring = np.asarray(o["polygon_en"], float) if "polygon_en" in o else np.asarray(o["polygon_epsg2180"], float) - origin
            polys.append(Polygon(ring))
    if not polys:
        return col
    if any(not p.is_valid or p.is_empty or p.area <= 0 for p in polys):
        raise ValueError("authored bare-soil polygon is invalid")
    soil = PV.rasterize_polys(polys, hf) & ~np.asarray(hard_mask, dtype=bool)
    if not soil.any():
        return col
    # WORKING_VALUE: strong soil coverage on opted-in cells. Terrain vertex
    # interpolation softens the boundary; never paint across the hard mask.
    out = col.copy()
    out[..., 3][soil] = np.maximum(out[..., 3][soil], .94)
    out[..., 1][soil] = 0.0
    return out


# ADR 0163 (corrects ADR 0154): ceilings of mature city trees, G7 # 12 (Ebben S01-S07, measurement G7-T03). ADR 0154
# used birch 23 m and raised / widened the garden crowns of the tree library (x 1.2-1.35, up to 20.4 m): on their
# sparse stems they read as stone pines (review 2026-11-13). The broadleaf garden trees of a region with an
# orthophoto canopy are kit trees now (streetscape.plantings.garden_trees); what is left here are the rule-placed
# instances of regions without one.
MATURE_H_M = {"birch": 20.0, "linden": 24.0, "maple": 22.0, "pine": 24.0}


# ADR 0352 (critic s24 wave 11 # 10: every roadside broadleaf was a linden, a maple, a birch or an alder - no tree with a
# lobed blade and a broad, heavy crown). Pedunculate oak is the commonest big field / roadside / manor tree of Podlasie
# after the linden, and it comes in groups (an avenue stretch, a clump at a farm), not salt-and-pepper: mature lindens
# and maples OUTSIDE forest stands turn into oaks inside the patches of a smooth position noise. Forest trees (they
# carry the stand category `fk` / the HLOD cell `fc`: HLOD bakes, crown line, CHM rules), garden library trees
# (`tier: high`: the crown radius is the orthophoto's) and authored / OSM-tagged trees keep their species.
# WORKING_VALUE (no species survey of the tiles): ~1 in 4 of the candidates.
OAK_FROM = ("tree_linden", "tree_maple")
OAK_PATCH = (150.0, 0.60, 0.85)     # noise period m, threshold, share of the candidates of a patch that turn oak
OAK_MIN_H_M = 9.0                   # smaller trees stay (the oak prototype is the mature open-grown form)
OAK_KEEP_SRC = ("override:", "osm:", "plot:")


def oak_share(trees, report):
    """ADR 0352: tree records with a share of the mature lindens / maples outside forest stands replaced by oaks
    (see OAK_FROM). Position hash only: no random stream is consumed, other trees are unchanged. Order kept."""
    out, n = [], 0
    href = proto_href().get("oak") or [HREF_DEFAULT["oak"]] * NVAR["oak"]
    for t in trees:
        src = str(t.get("src", ""))
        if (t.get("p") in OAK_FROM and "fk" not in t and "fc" not in t and t.get("tier") is None
                and float(t.get("h", 0.0)) >= OAK_MIN_H_M and not src.startswith(OAK_KEEP_SRC)
                and _vnoise(float(t["e"]), float(t["n"]), OAK_PATCH[0], "oak") > OAK_PATCH[1]
                and _hash01(f"oak:{t['e']},{t['n']}") < OAK_PATCH[2]):
            v = int(_hash01(f"oakv:{t['e']},{t['n']}") * NVAR["oak"]) % NVAR["oak"]
            t = dict(t, p="tree_oak", v=v, h=round(min(float(t["h"]), CHM_MAX_SCALE * href[min(v, len(href) - 1)]), 1))
            n += 1
        out.append(t)
    report["oak_share"] = {"oaks": n, "candidates_from": list(OAK_FROM), "patch": list(OAK_PATCH)}
    return out


def garden_canopies(trees, rp, report, parts=()):
    """Garden trees that are still instances of the tree library (rule path, `tier: high`): the height is capped at
    the species ceiling of G7 # 12; nothing is widened, raised, moved or added. Other records pass through."""
    lookup = {f"plot:{p['id']}" for p in rp.get("plots", [])}
    rows, result = [], []
    for tree in trees:
        species = str(tree.get("p", "")).removeprefix("tree_")
        if tree.get("tier") != "high" or tree.get("src", "").rsplit(":", 1)[0] not in lookup or species not in MATURE_H_M:
            result.append(tree)
            continue
        changed = dict(tree)
        changed["h"] = round(min(float(tree["h"]), MATURE_H_M[species]), 1)
        result.append(changed)
        if changed["h"] != tree["h"]:
            rows.append({"src": tree["src"], "species": species, "height_before_m": tree["h"], "height_after_m": changed["h"]})
    report["garden_canopies"] = {"source": "G7 # 12 ceilings (research/g7-street-greenery/README.md)", "instances": len(result),
                                 "capped": len(rows), "added_instances": 0, "widened": 0, "list": rows}
    return result


# ADR 0308 / 0347: clearance of the carriageway (owner s24, DK65: crowns hang over the road at cab height; critic build #8
# t=2260: a roadside crown filled a quarter of the windscreen). Gauge 4.5 m (Dz.U. 2022 poz. 1518 par. 80 ust. 1 pkt 2) +
# 0.2 m; the reach of a tree below the gauge is MEASURED from the library mesh (tree_crown_profile.py), CROWN_FORM below is
# only the nominal envelope (garden library instances, species without a mesh).
CLEAR_H_M = 4.7            # WORKING_VALUE: 4.5 m clearance gauge of a rural road (Dz.U. 2022 poz. 1518) + 0.2 m
CLEAR_MIN_SCALE = 0.6      # ADR 0347: shifted + shrunk trees keep at least this share of their height (see below)
CROWN_FORM = {"linden": (0.33, 0.17), "maple": (0.375, 0.18), "birch": (0.235, 0.27), "alder": (0.24, 0.22),
              "poplar": (0.195, 0.19), "pine": (0.22, 0.48), "spruce": (0.185, 0.05), "willow": (0.48, 0.20),
              "pineyoung": (0.34, 0.08), "birchyoung": (0.27, 0.16), "oak": (0.47, 0.16)}


CLEAR_EDGE_MARGIN_M = 1.5  # WORKING_VALUE (ADR 0347): foliage stays this far from the asphalt edge below CLEAR_H_M - a truck
#                            rides 0.5 m inside the edge line of a 3.5 m lane (2.55 m body, mirrors 0.25 m out), so 1.5 m keeps
#                            the foliage ~0.75 m from the mirror and out of the right quarter of the cab-view windscreen
#                            (0.5 m left a linden 6 m / 3.3 m off the edge in the t=2260 frame, critic build #8)
CLEAR_MAX_SHIFT_M = 1.2    # WORKING_VALUE: a tree is first moved this far away from the carriageway (ADR 0347)
CLEAR_MIN_SHRINK = 0.75    # ... then shrunk to this share of its height; and shifted + shrunk down to CLEAR_MIN_SCALE
CLEAR_STEP = 0.02


def _tree_reach(t, h):
    """Reach (m) of tree record t, height h, below CLEAR_H_M from its trunk axis; None = not a clearance subject.
    Measured mesh silhouette (tree_crown_profile) where the library has the species, nominal CROWN_FORM otherwise."""
    from . import tree_crown_profile as TCP
    p = str(t.get("p", ""))
    if not p.startswith("tree_"):
        return None
    sp = p[5:]
    proto = TCP.proto_name(sp, t.get("v", 0)) if sp != "floor" else None
    if proto is not None:
        return TCP.low_radius(proto, TCP.scale_for(proto, h), CLEAR_H_M)
    if sp in CROWN_FORM:
        k, bole = CROWN_FORM[sp]
        return 0.0 if bole * h >= CLEAR_H_M else k * h
    return None


def road_clearance(trees, carriage, report, free_fn=None):
    """ADR 0347 (supersedes the nominal radii of ADR 0308): no leaf or stem below CLEAR_H_M (4.5 m gauge + 0.2 m) comes
    nearer than CLEAR_EDGE_MARGIN_M to the carriageway. A tree that does is, in this order, moved away from the
    asphalt by <= CLEAR_MAX_SHIFT_M (only onto a cell free_fn(e, n) accepts), shrunk to >= CLEAR_MIN_SHRINK of its height,
    shifted and shrunk to >= CLEAR_MIN_SCALE, or removed. Returns the new list (records are copied when changed, order
    kept); report["road_clearance"] = counts. Deterministic."""
    rep = {"checked": 0, "shifted": 0, "lowered": 0, "shifted_lowered": 0, "removed": 0, "clear_h_m": CLEAR_H_M,
           "edge_margin_m": CLEAR_EDGE_MARGIN_M, "max_shift_m": CLEAR_MAX_SHIFT_M}
    report["road_clearance"] = rep
    if carriage is None or carriage.is_empty or not trees:
        return trees
    import shapely
    shapely.prepare(carriage)
    idx = [i for i, t in enumerate(trees) if _tree_reach(t, float(t["h"])) is not None]
    if not idx:
        return trees
    pts = shapely.points([trees[i]["e"] for i in idx], [trees[i]["n"] for i in idx])
    d = shapely.distance(carriage, pts)
    near = shapely.shortest_line(carriage, pts)         # carriageway point -> tree
    out = list(trees)
    drop = set()
    for i, dist, ln in zip(idx, d, near):
        t = trees[i]
        h = float(t["h"])
        rep["checked"] += 1
        dist = float(dist)
        if _tree_reach(t, h) + CLEAR_EDGE_MARGIN_M <= dist:
            continue
        # unit vector away from the nearest carriageway point (a tree on the asphalt has none: removed)
        (x0, y0), (x1, y1) = ln.coords[0][:2], ln.coords[-1][:2]
        L = float(np.hypot(x1 - x0, y1 - y0)) if dist > 0 else 0.0
        ux, uy = ((x1 - x0) / L, (y1 - y0) / L) if L > 1e-6 else (0.0, 0.0)

        def spot(s):            # tree moved s metres away from the road, None when that cell is not free
            if s <= 0:
                return t["e"], t["n"]
            e, n = round(t["e"] + ux * s, 2), round(t["n"] + uy * s, 2)
            if free_fn is not None and not bool(np.asarray(free_fn(np.array([[e, n]])))[0]):
                return None
            return e, n

        def fits(hh, s):
            return _tree_reach(t, hh) + CLEAR_EDGE_MARGIN_M <= dist + s - 1e-6

        done = None
        if L > 1e-6:
            need = _tree_reach(t, h) + CLEAR_EDGE_MARGIN_M - dist
            if need <= CLEAR_MAX_SHIFT_M:                                  # 1. move away, size untouched
                s = round(need + 0.05, 2)
                if (p := spot(s)) is not None:
                    done = ("shifted", h, p)
        if done is None:                                                   # 2. shrink in place
            f = 1.0 - CLEAR_STEP
            while f >= CLEAR_MIN_SHRINK - 1e-9:
                if fits(round(h * f, 1), 0.0):
                    done = ("lowered", round(h * f, 1), (t["e"], t["n"]))
                    break
                f -= CLEAR_STEP
        if done is None and L > 1e-6:                                      # 3. shift (<= max) and shrink
            for s in (CLEAR_MAX_SHIFT_M, CLEAR_MAX_SHIFT_M * 0.5):
                p = spot(s)
                if p is None:
                    continue
                f = 1.0 - CLEAR_STEP
                while f >= CLEAR_MIN_SCALE - 1e-9:
                    if fits(round(h * f, 1), s):
                        done = ("shifted_lowered", round(h * f, 1), p)
                        break
                    f -= CLEAR_STEP
                if done:
                    break
        if done is None:
            drop.add(i)
            rep["removed"] += 1
        else:
            kind, h2, (e2, n2) = done
            out[i] = dict(t, h=h2, e=e2, n=n2)
            rep[kind] += 1
    res = [t for i, t in enumerate(out) if i not in drop]
    # final sweep (fala 10, s24): a shift away from the NEAREST edge can bring a tree within reach of another edge of the
    # carriageway (bends, junctions, parallel roads); such leftovers are removed so the final list has 0 violations
    left = clearance_violations(res, carriage, tol=0.011)                              # 1 cm = position rounding
    rep["removed_final"] = len(left)
    if left:
        gone = {i for i, _, _ in left}
        res = [t for i, t in enumerate(res) if i not in gone]
        rep["removed"] += len(left)
    rep["violations_after"] = len(clearance_violations(res, carriage, tol=0.011))
    return res


def clearance_violations(trees, carriage, tol=1e-6):
    """Trees whose measured reach below CLEAR_H_M is nearer than CLEAR_EDGE_MARGIN_M to the carriageway (the check the
    regression test and the stage run on the FINAL instance list). Returns [(index, distance_m, reach_m)]."""
    if carriage is None or carriage.is_empty or not trees:
        return []
    idx = [i for i, t in enumerate(trees) if _tree_reach(t, float(t["h"])) is not None]
    if not idx:
        return []
    d = shapely.distance(carriage, shapely.points([trees[i]["e"] for i in idx], [trees[i]["n"] for i in idx]))
    bad = []
    for i, dist in zip(idx, d):
        r = _tree_reach(trees[i], float(trees[i]["h"]))
        if r + CLEAR_EDGE_MARGIN_M > float(dist) + tol:
            bad.append((i, float(dist), r))
    return bad
