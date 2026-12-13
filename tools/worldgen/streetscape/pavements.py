"""Sidewalk surface types and kerb drops at pedestrian crossings (ADR 0237, research R6 pavements-kerbs).

Scope: rules and data only. The kerbs and the roadside footway strips are meshed by roads.meshing; this module
  * lowers kerbs at marked pedestrian crossings (`crossing_drops`): entries for streetscape.plots.apply_drops, added
    to the driveway drops of ADR 0114 by streetscape.stage.plan_plots, so they reach the `side_edit` of pass 2 of
    build_world without a change there. Heights of existing stations only - the number of triangles cannot grow;
  * assigns footway types for export (`retype_sidewalks`). The legacy route sets `Part.export_mat`. Town rules
    encode the type into COLOR_0 and keep the same material. Both keep `sidewalk_paving` for QA / fidelity / cull.

Both are opt-in per region: an `overrides.yaml` entry `kind: pavement_rules` switches them on (bialystok-industrial-c,
bialystok-dojlidy). A region without it is built exactly as before.

Sidewalk surface of a footway triangle, first match wins (`classify`):
  1. authored `kind: sidewalk_surface` override (polygon_en, or target.osm_way of the carriageway it runs along);
  2. OSM `surface` of a mapped footway within OSM_SNAP_M (only when osm_context.json carries the tag);
  3. BDOT10k OT_SKRP_L `materialnawierzchni` of the footway line ("aleja lub pasaż") within BDOT_SNAP_M;
  4. street class + building typology: a local street (residential / living_street / service) beside blocks of flats
     -> 35 x 35 cm slabs (only with `estate_slabs: true`; WORKING_VALUE, see ESTATE_*);
  5. grey 20 x 10 cm blocks (`sidewalk_paving`, the generator default since ADR 0063).

Override schema (Data/Regions/<id>/overrides.yaml):
  - id: ...
    kind: pavement_rules
    sidewalk_bdot: true              # rule 3
    estate_slabs: false              # rule 4
    mixed_sidewalks: true            # shared material and local-street fallback
    older_sidewalks: true            # allow slabs/asphalt in the local-street fallback
    crossing_kerb_drops: true        # kerbs lowered at marked pedestrian crossings
    cycle_bdot_surface: true        # classify BDOT cycleway surfaces; false preserves the original red finish
    cycle_paver_material: cycle_red  # material of a BDOT10k cycle path laid in blocks (cycle_red | sidewalk_paving)
  - id: ...
    kind: sidewalk_surface
    surface: paving_grey | paving_red | slabs | asphalt
    polygon_en: [[e, n], ...]        # region-local metres; or
    target: {osm_way: [...]}         # carriageway ways: the footway strips of their ribbons
"""

from __future__ import annotations

from hashlib import blake2s
import re

import numpy as np
import shapely
import shapely.affinity
import shapely.geometry
from shapely.geometry import LineString, Polygon

from . import built_up as BU
from . import sources as SRC

# ------------------------------------------------------------------------------------------------ kerbs: sources
# Research R6 (research/cloud2/pavements-kerbs/manifest.csv on origin/research/cloud2-pavements-kerbs, PR #65;
# review docs/reports/REVIEW-2026-11-15-s21-cloudD-65-pavements-kerbs.md: 5 of 5 quotes checked in the PDFs).
KERB_SOURCES = {
    # kerb reveal ("światło krawężnika") above the carriageway
    "reveal_default_m": {"value": (0.10, 0.12), "status": "SOURCED", "row": "R6-001",
                         "src": "OST D-08.01.01b Ustawienie krawężników betonowych (GDDKiA 2008), pkt 5.5.1"},
    "reveal_exception_m": {"value": (0.06, 0.16), "status": "SOURCED", "row": "R6-002 / R6-003",
                           "src": "OST D-08.01.01b pkt 5.5.1; Dz.U. 2016 poz. 124 § 43 ust. 5 (repealed act: the design "
                                  "basis of streets built before 2022-09-21)"},
    # Dz.U. 2022 poz. 1518 gives NO kerb height of a carriageway (R6-005, negative result confirmed by the review:
    # only § 36 ust. 3 "uskok ... o wysokości dostosowanej do potrzeb osób z niepełnosprawnościami wzroku",
    # § 42 ust. 5 <= 0.05 m, § 45 ust. 4 <= 0.01 m, § 89 ust. 2 >= 0.12 m). WR-D texts were not reachable (R6 README).
    "act_2022_number": {"value": None, "status": "SOURCED (negative)", "row": "R6-005",
                        "src": "Dz.U. 2022 poz. 1518 § 36 ust. 3"},
    "generator_m": {"value": 0.13, "status": "WORKING_VALUE", "row": "R6-001/002",
                    "src": "roads.standards.KERB_HEIGHT: 1 cm above the OST default range, inside 6-16 cm; kept "
                           "(ADR 0237: changing it moves every kerb of every region; needs a visual review)"},
    "crossing_m": {"value": 0.02, "status": "SOURCED for islands / medians, WORKING_VALUE for the outer kerbs",
                   "row": "R6-004",
                   "src": "Dz.U. 2016 poz. 124 § 127 ust. 10: 'Wyniesienie krawężnika wyspy albo pasa dzielącego na "
                          "przejściu dla pieszych nie powinno być większe niż 2 cm' (repealed; the act of 2022 names no "
                          "number, § 36 ust. 3)"},
    "cycle_crossing_m": {"value": 0.01, "status": "SOURCED", "row": "R6-006",
                         "src": "Dz.U. 2022 poz. 1518 § 45 ust. 4 (<= 0.01 m in difficult conditions, otherwise flush)"},
    "driveway_m": {"value": 0.03, "status": "WORKING_VALUE", "row": "R6-015 / R6-011",
                   "src": "streetscape.plots.DROP_H_M; ZDM Białystok guidelines drawing 9: drive-over kerb k1 "
                          "25x12x100 cm, levels 0 -> +3 (unit of the levels not written on the drawing: ESTIMATED cm); "
                          "OST D-08.01.01b zał. 4 lit. g: street kerb 20 x 30 cm laid flat at a gateway (no number)"},
    "ramp_m": {"value": 1.0, "status": "WORKING_VALUE", "row": "R6-009",
               "src": "one precast kerb unit (l = 100 cm, OST D-08.01.01b zał. 3) as the transition piece on either "
                      "side; no source gives the length of the ramp"},
}
CROSSING_KERB_M = KERB_SOURCES["crossing_m"]["value"]
CROSSING_RAMP_M = KERB_SOURCES["ramp_m"]["value"]
CROSSING_MIN_HALF_M = 0.5    # WORKING_VALUE: a flat part shorter than 1 m is not a crossing kerb -> no drop
CROSSING_SNAP_M = 0.5        # node this far outside the carriageway edge still belongs to it (= roads.markings)
SKIP_CROSSING = ("unmarked", "no", "informal")     # = roads.markings: no zebra is painted there either

# ADR 0349 (dopisek neon-paving-s24): pas płytek ostrzegawczych na dojściu do przejścia dla pieszych
# (Dz.U. 2022 poz. 1518 § 36 ust. 3 / R6-005 — dostosowanie do potrzeb osób z niepełnosprawnościami wzroku;
# szerokość 0,50 m = 2 rzędy płyt 25 x 25 cm i odsunięcie 0,05 m za krawężnikiem 0,15 m: WORKING_VALUE).
TACTILE_SETBACK_M = 0.05
TACTILE_WIDTH_M = 0.50
TACTILE_LIFT_M = 0.008
TACTILE_MIN_WALK_M = 0.80
TACTILE_MAT = "sidewalk_tactile"

# ------------------------------------------------------------------------------------------------ sidewalk types
DEFAULT = "paving_grey"
MATERIAL = {
    "paving_grey": "sidewalk_paving",       # 20 x 10 cm grey blocks (R6-022, R6-108: 9 of 31 frames)
    "paving_red": "sidewalk_paving_red",    # the same blocks, red-brown (R6-111: frame F38, Mickiewicza)
    "slabs": "sidewalk_slabs",              # 35 x 35 cm concrete slabs (R6-025; R6-109: 3 of 31 frames)
    "asphalt": "path_asphalt",              # bituminous footway (BDOT10k "masa bitumiczna")
}
SIDEWALK_MATERIALS = tuple(MATERIAL.values())
BDOT_SIDEWALK = {"kostka prefabrykowana": "paving_grey", "płyty betonowe": "slabs", "masa bitumiczna": "asphalt"}
OSM_SIDEWALK = {"paving_stones": "paving_grey", "sett": "paving_grey", "bricks": "paving_grey",
                "asphalt": "asphalt", "concrete:plates": "slabs", "concrete:lanes": "slabs"}
BDOT_FOOTWAY_KINDS = ("aleja lub pasaż",)
BDOT_SNAP_M = 3.0            # WORKING_VALUE: 2 m strip behind the kerb + BDOT10k line accuracy (GUGiK: <= 1.5 m class)
OSM_SNAP_M = 3.0             # WORKING_VALUE, as above
# Rule 4. WORKING_VALUE: R6 has no count of slab footways per street type (R6-109: slabs on 3 of 31 frames, none of
# them in an estate; R6 README "płyta chodnikowa ... starsze chodniki ... UNVERIFIED"). Off unless a region asks for it.
ESTATE_CLASSES = ("residential", "living_street", "service")
ESTATE_BLOCK_FUNCS = ("budynek wielorodzinny",)
ESTATE_M = 30.0              # a block of flats within this distance of the footway
ESTATE_MIN_HEIGHT_M = 10.0   # 4 storeys and more (2.8 m storeys, buildings_mesh.STOREY_H): not a terraced house
LAYERS_RULES = ("road",)             # data rules: the footway strips of the road ribbons
LAYERS_OVERRIDE = ("road", "paved")  # authored polygons also reach set-back paths and cycle-path footways
SOURCE_MAT = "sidewalk_paving"
_WAY = re.compile(r"w(\d+)")


def rules_of(overrides) -> dict | None:
    """The region's `pavement_rules` entry, or None (the region is built as before ADR 0237)."""
    for o in overrides or []:
        if o.get("kind") == "pavement_rules":
            return o
    return None


def material_of(surface: str) -> str:
    """Material id of a sidewalk surface type; a material id is passed through."""
    if surface in MATERIAL:
        return MATERIAL[surface]
    if surface in SIDEWALK_MATERIALS or surface in ("cycle_red", "cycle_asphalt"):
        return surface
    raise ValueError(f"unknown sidewalk surface {surface!r} (one of {sorted(MATERIAL)})")


def bdot_cycle_material(overrides, materialnawierzchni):
    """Material of a BDOT10k "droga dla rowerów" line that no OSM way describes (paved.collect), None = not built.
    Without the region's pavement_rules: `cycle_red` for every paved one, as before ADR 0237. With them:
      * blocks -> `cycle_paver_material` of the rules (default cycle_red = red 20 x 10 blocks). bialystok-dojlidy sets
        sidewalk_paving: every cycle track on its frames is grey (R6-110, 7 of 7; ADR 0188), so an unverified one must
        not come out red there;
      * anything else paved -> `cycle_asphalt`, the warm-grey DDR asphalt of ADR 0188 (red asphalt only on the ways
        verified by M65, which are OSM ways with a `kind: cycleway` override)."""
    if materialnawierzchni == "grunt naturalny":
        return None
    r = rules_of(overrides)
    if r is None or not r.get("cycle_bdot_surface", True):
        return "cycle_red"
    if materialnawierzchni == "kostka prefabrykowana":
        return material_of(r["cycle_paver_material"]) if r.get("cycle_paver_material") else "cycle_red"
    return "cycle_asphalt"


def classify(*, override=None, osm_surface=None, bdot_material=None, highway=None, near_blocks=False,
             estate_slabs=False, use_bdot=True):
    """(surface type, provenance) of one piece of roadside footway - the rule of the module docstring."""
    if override:
        return override, "authored_override"
    if osm_surface in OSM_SIDEWALK:
        return OSM_SIDEWALK[osm_surface], "osm_surface"
    if use_bdot and bdot_material in BDOT_SIDEWALK:
        return BDOT_SIDEWALK[bdot_material], "bdot10k_SKRP"
    if estate_slabs and near_blocks and highway in ESTATE_CLASSES:
        return "slabs", "typology(WORKING_VALUE)"
    return DEFAULT, "default"


# ------------------------------------------------------------------------------------------------ implied sidewalks
# ADR 0237, addendum D38 (owner, Knyszyn s23: "chodniki wszędzie, obustronne, kostka"; docs/owner/
# KNYSZYN-OWNER-FEEDBACK-S21.md). OSM maps few town sidewalks (no footway, no sidewalk=* on Szkolna / Południowa,
# API 0.6 read 2026-11-16, docs/reports/knyszyn-szkolna/osm_api_extract.json), so a kerbed street of a small town got
# grass behind both kerbs. Rule, opt-in per region (`pavement_rules: implied_sidewalks: true`; a mapping overrides
# the lists below), per carriageway side and station, in roads.network.assign_sides:
#   1. OSM `sidewalk:left|right` > `sidewalk:both` > `sidewalk` of the way: no / none / separate -> no implied
#      sidewalk on that side (separate: the mapped footway is the sidewalk); left / right / both / yes -> yes;
#   2. untagged: a sidewalk where the section is a street (IMPLIED_HIGHWAYS), paved (not IMPLIED_UNPAVED), inside the
#      built-up zone (`built_up.Zone`, ADR 0279), not a fast open road (rural edge, ADR 0272), not a median and no mapped
#      footway / paved path within IMPLIED_CLEAR_M of the kerb (a set-back path is the sidewalk there).
# living_street is left out: a strefa zamieszkania (Prawo o ruchu drogowym art. 2 pkt 16) is one shared surface,
# usually without a raised sidewalk (WORKING_VALUE). track / service / path are never in the list.
IMPLIED_HIGHWAYS = ("residential", "tertiary", "secondary", "unclassified")
IMPLIED_UNPAVED = ("unpaved", "ground", "gravel", "dirt", "compacted", "fine_gravel", "sand", "grass", "mud")
IMPLIED_CLEAR_M = 6.0        # WORKING_VALUE: a mapped footway this near the kerb is the sidewalk of that side
IMPLIED_WIN_M = 20.0         # majority window along the chain (= the footway rule of assign_sides)
BUILT_UP_ROADSIDE_M = BU.ROADSIDE_M  # used with built_up_area by the orthophoto QA tool
SIDEWALK_YES = ("yes", "both", "left", "right")
SIDEWALK_NO = ("no", "none", "separate")


def implied_rules(overrides) -> dict | None:
    """The implied-sidewalk rule of a region (`pavement_rules: implied_sidewalks`), or None when it is off."""
    r = rules_of(overrides)
    v = (r or {}).get("implied_sidewalks")
    if not v:
        return None
    v = v if isinstance(v, dict) else {}
    return {"highways": tuple(v.get("highways", IMPLIED_HIGHWAYS)), "unpaved": tuple(v.get("unpaved", IMPLIED_UNPAVED)),
            "clear_m": float(v.get("clear_m", IMPLIED_CLEAR_M))}


def osm_sidewalk(tags: dict | None, side: str):
    """True / False from the OSM sidewalk tags of a way for its `side` ('left' / 'right', OSM way direction), None
    when the way says nothing about that side."""
    t = tags or {}
    for k in (f"sidewalk:{side}", "sidewalk:both"):
        v = t.get(k)
        if v in ("yes",) + SIDEWALK_NO:
            return v == "yes"
    v = t.get("sidewalk")
    if v in SIDEWALK_NO:
        return False
    if v in ("yes", "both"):
        return True
    if v in ("left", "right"):
        return v == side
    return None


def eligible(highway: str, surface: str | None, rules: dict) -> bool:
    """A street that gets implied sidewalks where OSM is silent (class and surface part of the rule)."""
    return highway in rules["highways"] and (surface or "asphalt") not in rules["unpaved"]


def built_up_area(src, origin):
    """Residential land mask for the orthophoto QA tool."""
    return BU.area(src or {}, origin)


_PUTRY_ISLAND = "biezenstwa-n-slip-nose"
_PUTRY_ZEBRA = "P-10J@c:w177861600:1882953899-4391371827"


def _putry_landing(net):
    """ADR 0128, B-031: complete the authored island before gores.plan builds both render and collision."""
    import json
    from roads import pipeline, standards as S

    island = next((o for o in net.authored if o.get("id") == _PUTRY_ISLAND
                   and o.get("kind") == "traffic_island"), None)
    if not island or "kerb_drop" in island or not any(
            p["surface"] == SOURCE_MAT for p in island.get("patches", ())):
        return
    path = pipeline.REGIONS / net.region_id / "generated" / "osm_context.json"
    if not path.exists():
        return
    points = json.loads(path.read_text(encoding="utf-8"))["points"]
    node = next((p for p in points if p.get("osm_node") == 1882953931 and
                 p.get("kind") == "highway=crossing" and p.get("crossing") not in SKIP_CROSSING), None)
    if node is None:
        return
    # GUGiK c_12_02: first edge of the authored nose faces the slip. Project the
    # last P-10J stripe midpoint (measured at 3d783ddad) onto that edge.
    a, b = np.asarray(island["polygon_en"][:2], float)
    axis = (b - a) / np.linalg.norm(b - a)
    inward = np.array([axis[1], -axis[0]])
    stripe = np.array([534.872844, -688.140654])
    face = a + axis * ((stripe - a) @ axis)
    center = face + inward * (S.KERB_TOP_W + TACTILE_SETBACK_M)
    xy = np.array([node["x"], node["y"]]) - net.origin
    if np.linalg.norm(xy - stripe) > S.P10_WIDTH or not Polygon(island["polygon_en"]).contains(
            shapely.Point(center)):
        return
    island["kerb_drop"] = dict(center_en=center.tolist(), axis_bearing_deg=float(np.degrees(
        np.arctan2(*axis))), half_width_m=S.P10_WIDTH / 2, ramp_m=CROSSING_RAMP_M, height_m=CROSSING_KERB_M)


def implied_plan(net):
    """Plan the island landing before meshing and return optional implied sidewalk rules and zone."""
    if getattr(net, "region_id", None) == "bialystok-industrial-c" and getattr(net, "authored", None):
        _putry_landing(net)
    rules = implied_rules(getattr(net, "authored", None))
    if rules is None:
        return None
    zone = getattr(net, "_built_up_zone", None)
    if zone is not None:
        return rules, zone
    rid = getattr(net, "region_id", None)
    if rid:
        try:
            src = SRC.load(rid)
        except FileNotFoundError:
            pass
        else:
            return rules, BU.zone_for(net, src, net.origin)
    # Standalone networks can supply a residential mask in local coordinates.
    area = getattr(net, "built_up_area", None)
    if area is None:
        return rules, None
    return rules, BU.Zone(net, area, area)


def implied_mask(c, sgn, idx, sec_of, rules, zone, walk_tree, blocked):
    """Per dense station of chain `c`, side sign `sgn` (+1 left, -1 right of the chain): implied sidewalk.
    sec_of(i) -> (EdgeSection, OSM side 'left' / 'right' of that station); blocked: stations that must stay
    without one (median, rural open-road edge, roundabout). Returns (mask, forced_yes, forced_no) bool arrays."""
    n = len(c.line.s)
    yes, no, cand = np.zeros(n, bool), np.zeros(n, bool), np.zeros(n, bool)
    for i in range(n):
        sec, osm_side = sec_of(i)
        tag = osm_sidewalk(getattr(sec, "osm_sidewalk", None), osm_side)
        if tag is True:
            yes[i] = True
        elif tag is False:
            no[i] = True
        elif eligible(sec.highway, getattr(sec, "surface_osm", None), rules):
            cand[i] = True
    forced = yes & ~blocked
    if zone is None:
        return forced, forced, no
    hit = np.zeros(len(idx))
    for j, i in enumerate(idx):
        if not cand[i]:
            continue
        if walk_tree is not None:
            p = c.line.p[i] + c.line.n[i] * sgn * (c.hw[i] + 0.15)
            q = shapely.Point(*(p + c.line.n[i] * sgn * rules["clear_m"] / 2))
            if len(walk_tree.query(q.buffer(rules["clear_m"] / 2 + 0.5))):
                continue
        hit[j] = 1.0
    win = max(1, int(round(IMPLIED_WIN_M / 4.0)))
    sm = np.array([hit[max(0, j - win):j + win + 1].mean() for j in range(len(idx))]) > 0.45
    m = (np.interp(np.arange(n), idx, sm.astype(float)) > 0.5) & cand
    # Apply the boundary at dense stations after the majority filter so it cannot move the sign boundary.
    stations = np.flatnonzero(m)
    m[stations] = [zone.at(c, c.line.s[i]) for i in stations]
    return (m | yes) & ~no & ~blocked, forced, no


# ------------------------------------------------------------------------------------------------ kerb drops
def crossing_drops(net, ctx_points, overrides, stats: dict | None = None) -> list:
    """Kerb drops at the marked pedestrian crossings of the region, as streetscape.plots.apply_drops entries
    [{chain, side, s, half, h, ramp, kerb_only, src}]: both kerbs of the chain the OSM crossing node lies on (the snap
    of roads.markings, so the drop is where the zebra is). apply_drops edits the kerb height of EXISTING stations
    (the footway hangs on the kerb, so it comes down with it); no station is added, so the mesh keeps its triangle
    count. Empty unless the region's pavement_rules ask for `crossing_kerb_drops`.

    The drop with both ramps stays on the chain between its junction trims (as the driveway drops of
    plots.gate_access): the kerb is back at full height where the junction corner strips take over. A crossing
    closer to the trim than one ramp + CROSSING_MIN_HALF_M, inside a junction patch or on a bridge gets no drop
    (counted in `stats`); a crossing near the trim gets a shorter flat part."""
    from roads import standards as S
    r = rules_of(overrides)
    st = stats if stats is not None else {}
    st.update({"crossings": 0, "dropped": 0, "shortened": 0, "skipped_near_junction": 0, "skipped_bridge": 0,
               "skipped_off_chain": 0})
    if not r or not r.get("crossing_kerb_drops"):
        return []
    h = float(r.get("crossing_kerb_m", CROSSING_KERB_M))
    drops = []
    for p in ctx_points:
        if p.get("kind") != "highway=crossing" or p.get("crossing") in SKIP_CROSSING:
            continue
        st["crossings"] += 1
        q = np.array([p["e"], p["n"]], float)
        best = None
        for c in net.chains:
            if c.meta.get("absorbed") or c.line is None:
                continue
            lo, hi = c.line.p.min(0) - 12, c.line.p.max(0) + 12
            if not (lo[0] <= q[0] <= hi[0] and lo[1] <= q[1] <= hi[1]):
                continue
            s, lat = c.line.project(q)
            if abs(lat) <= float(c.hw_at(s)) + CROSSING_SNAP_M and (best is None or abs(lat) < best[2]):
                best = (c, float(s), abs(lat))
        if best is None:
            st["skipped_off_chain"] += 1
            continue
        c, s = best[0], best[1]
        room = min(s - c.t_a, c.length - c.t_b - s) - CROSSING_RAMP_M
        if room < CROSSING_MIN_HALF_M:
            st["skipped_near_junction"] += 1
            continue
        if c.bridge is not None and bool(c.bridge[int(c.idx(s))]):
            st["skipped_bridge"] += 1
            continue
        half = min(S.P10_WIDTH / 2, room)
        st["dropped"] += 1
        st["shortened"] += int(half < S.P10_WIDTH / 2)
        for side in "LR":
            drops.append({"chain": c.id, "side": side, "s": s, "half": half, "h": h, "ramp": CROSSING_RAMP_M,
                          "kerb_only": True, "src": f"crossing:n{p.get('osm_node')}"})
    return drops


# ------------------------------------------------------------------------------------------------ sidewalk zones
class Zones:
    """Everything `retype_sidewalks` needs, in region-local metres."""

    def __init__(self, rules, polys=(), ways=None, bdot=(), osm=(), blocks=(), way_highway=None):
        self.rules = rules or {}
        self.polys = list(polys)                    # [(id, Polygon, surface)]
        self.ways = dict(ways or {})                # {osm way id (int): (id, surface)}
        self.bdot = list(bdot)                      # [(LineString, materialnawierzchni)]
        self.osm = list(osm)                        # [(LineString, surface)]
        self.blocks = list(blocks)                  # [Polygon] blocks of flats
        self.way_highway = dict(way_highway or {})  # {osm way id (int): highway class}


def plan(overrides, origin=(0.0, 0.0), src=None, ctx=None, buildings=None, graph=None) -> Zones | None:
    """Zones of a region from its git data, or None when the region has no `pavement_rules`.
    src: streetscape_sources.json, ctx: osm_context.json, buildings: buildings.geojson, graph: roads.graph.json."""
    rules = rules_of(overrides)
    if rules is None:
        return None
    o = np.asarray(origin, float)
    polys, ways = [], {}
    for ov in overrides:
        if ov.get("kind") != "sidewalk_surface":
            continue
        material_of(ov["surface"])                  # fail on a typo before anything is built
        if "polygon_en" in ov:
            polys.append((ov["id"], shapely.make_valid(Polygon(np.asarray(ov["polygon_en"], float))), ov["surface"]))
        elif "polygon_epsg2180" in ov:
            polys.append((ov["id"], shapely.make_valid(Polygon(np.asarray(ov["polygon_epsg2180"], float) - o)),
                          ov["surface"]))
        for wid in (ov.get("target") or {}).get("osm_way", []):
            ways[int(wid)] = (ov["id"], ov["surface"])
    bdot, osm, blocks, way_hw = [], [], [], {}
    if src is not None and rules.get("sidewalk_bdot", True):
        for f in src["bdot10k"].get("OT_SKRP_L", []):
            pr = f["props"]
            if pr.get("rodzaj") in BDOT_FOOTWAY_KINDS and pr.get("materialnawierzchni") in BDOT_SIDEWALK:
                bdot.append((LineString(np.asarray(f["geometry"]["coordinates"], float) - o), pr["materialnawierzchni"]))
    if ctx is not None:
        for f in ctx.get("footways", []):
            if f.get("highway") in ("footway", "path") and f.get("surface") in OSM_SIDEWALK:
                osm.append((LineString(np.asarray(f["geometry"], float) - o), f["surface"]))
    if buildings is not None and rules.get("estate_slabs"):
        for f in buildings["features"]:
            p = f["properties"]
            if p.get("function") in ESTATE_BLOCK_FUNCS and (p.get("height_m") or 0.0) >= ESTATE_MIN_HEIGHT_M:
                g = shapely.geometry.shape(f["geometry"])
                blocks.append(shapely.affinity.translate(g, -o[0], -o[1]))
    if graph is not None:
        for e in graph["edges"]:
            way_hw[int(e["osm_way"])] = e["attrs"]["highway"]["v"]
    return Zones(rules, polys, ways, bdot, osm, blocks, way_hw)


def _nearest(lines, pts, dmax):
    """Index of the nearest line within dmax for every point, -1 where there is none."""
    out = np.full(len(pts), -1)
    if not lines or not len(pts):
        return out
    tree = shapely.STRtree(lines)
    ip, il = tree.query_nearest(pts, max_distance=dmax, all_matches=False)
    out[ip] = il
    return out


MIXED_SURFACES = ("paving_grey", "paving_red", "slabs", "asphalt")
LOCAL_TOWN_STREETS = {"residential", "living_street", "unclassified", "service"}
OLDER_TOWN_STREETS = LOCAL_TOWN_STREETS | {"secondary", "tertiary"}


def _seed(key):
    return int.from_bytes(blake2s(str(key).encode("utf-8"), digest_size=4).digest(), "little") / 2**32


def _town_surface(way, zones):
    """Fallback for unmapped surfaces. Same OSM way, both sides and all chunks."""
    highway = zones.way_highway.get(way)
    older = zones.rules.get("older_sidewalks") and highway in OLDER_TOWN_STREETS
    local = highway in LOCAL_TOWN_STREETS
    if way is None or not (local or older):
        return DEFAULT
    roll = _seed(way)
    # Shares are WORKING_VALUE. Keep the older surfaces off streets covered by the owner's paving feedback.
    if older:
        if roll < 0.12:
            return "asphalt"
        if roll < 0.28:
            return "slabs"
    return "paving_red" if local and 0.28 <= roll < 0.46 else DEFAULT


def surface_types(cen, way, zones: Zones, layer="road"):
    """Surface type and provenance of footway triangles with centroids `cen` (n, 2) that belong to carriageway OSM
    way `way` (int or None). Returns (types (n,) of str, provenance (n,) of str, {override id: triangles})."""
    n = len(cen)
    typ = np.full(n, DEFAULT, dtype=object)
    prov = np.full(n, "default", dtype=object)
    hits = {}
    pts = shapely.points(np.asarray(cen, float).reshape(-1, 2))
    r = zones.rules
    if layer in LAYERS_RULES:
        if r.get("mixed_sidewalks"):
            fallback = _town_surface(way, zones)
            if fallback != DEFAULT:
                typ[:], prov[:] = fallback, "town_typology(WORKING_VALUE)"
        if r.get("estate_slabs") and zones.blocks and zones.way_highway.get(way) in ESTATE_CLASSES:
            near = _nearest(zones.blocks, pts, ESTATE_M) >= 0
            typ[near], prov[near] = "slabs", "typology(WORKING_VALUE)"
        if r.get("sidewalk_bdot", True):
            k = _nearest([ln for ln, _ in zones.bdot], pts, BDOT_SNAP_M)
            for i in np.flatnonzero(k >= 0):
                typ[i], prov[i] = BDOT_SIDEWALK[zones.bdot[k[i]][1]], "bdot10k_SKRP"
        k = _nearest([ln for ln, _ in zones.osm], pts, OSM_SNAP_M)
        for i in np.flatnonzero(k >= 0):
            typ[i], prov[i] = OSM_SIDEWALK[zones.osm[k[i]][1]], "osm_surface"
        if way in zones.ways:
            oid, surf = zones.ways[way]
            typ[:], prov[:] = surf, "authored_override"
            hits[oid] = n
    for oid, poly, surf in zones.polys:
        inside = shapely.contains(poly, pts)
        if inside.any():
            typ[inside], prov[inside] = surf, "authored_override"
            hits[oid] = hits.get(oid, 0) + int(inside.sum())
    return typ, prov, hits


def retype_sidewalks(parts: list, zones: Zones | None) -> dict:
    """Give the footway triangles of `parts` (a MeshBuf.parts list, edited in place) their surface type.

    A part with multiple types is split into groups of triangles with the same type. Each group retains the
    original geometry and gets either `export_mat` or a constant COLOR_0 surface code (mixed town mode).
    `mat` stays `sidewalk_paving`. In mixed mode the existing kerb strips also receive a tone/spall seed."""
    from roads.meshing import Part
    rep = {"enabled": zones is not None, "tris_in": 0, "tris_out": 0, "tris_by_material": {}, "m2_by_material": {},
           "tris_by_provenance": {}, "overrides_applied": [], "overrides_stale": []}
    if zones is None:
        return rep
    mixed = zones.rules.get("mixed_sidewalks", False)
    if mixed:
        rep["mixed_sidewalks"] = True
        rep["kerb_tris_with_detail"] = 0
    new, hits_all = [], {}
    for p in parts:
        if p.T is None or len(p.T) == 0:
            continue  # s25: empty part (e.g. kerb strip fully trimmed in knyszyn) - nothing to retype, np.min would fail
        if mixed and p.layer == "road" and p.mat == "curb_concrete" and p.UV1 is not None:
            # UV1 from the side strip: metres along the edge and distance from its gutter.
            # Flanges at the back of the sidewalk and unparameterized meshes retain their old finish.
            if np.min(np.abs(p.UV1[p.T, 1])) < 0.30:
                p.COL = np.tile([_seed(p.src), 0., 0., 1.], (len(p.V), 1))
                rep["kerb_tris_with_detail"] += len(p.T)
        if p.mat != SOURCE_MAT or p.layer not in LAYERS_OVERRIDE or getattr(p, "export_mat", None):
            continue
        tri = p.V[p.T]
        cen = tri.mean(axis=1)[:, :2]
        area = 0.5 * np.linalg.norm(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]), axis=1)
        m = _WAY.search(str(p.src))
        typ, prov, hits = surface_types(cen, int(m.group(1)) if m else None, zones, p.layer)
        for k, v in hits.items():
            hits_all[k] = hits_all.get(k, 0) + v
        rep["tris_in"] += len(p.T)
        mats = np.array([MATERIAL[t] for t in typ], dtype=object)
        for pv in sorted(set(prov)):
            rep["tris_by_provenance"][pv] = rep["tris_by_provenance"].get(pv, 0) + int((prov == pv).sum())
        T0 = p.T
        for surface in MIXED_SURFACES:
            mat = MATERIAL[surface]
            sel = mats == mat
            if not sel.any():
                continue
            rep["tris_by_material"][mat] = rep["tris_by_material"].get(mat, 0) + int(sel.sum())
            rep["m2_by_material"][mat] = rep["m2_by_material"].get(mat, 0.0) + float(area[sel].sum())
        if mixed:
            if len(set(typ)) == 1:
                p.COL = np.tile([MIXED_SURFACES.index(typ[0]) / 3., 0., 0., 1.], (len(p.V), 1))
                rep["tris_out"] += len(T0)
                continue
            for code, surface in enumerate(MIXED_SURFACES):
                face = T0[typ == surface]
                if len(face):
                    col = np.tile([code / 3., 0., 0., 1.], (len(p.V), 1))
                    new.append(Part(p.layer, p.mat, p.V, p.UV, face, p.footprint, p.src, p.UV1, col))
            p.T = T0[:0]
        else:
            for mat in sorted(set(mats) - {SOURCE_MAT}):
                q = Part(p.layer, p.mat, p.V, p.UV, T0[mats == mat], p.footprint, p.src, p.UV1, p.COL)
                q.export_mat = mat
                new.append(q)
            p.T = T0[mats == SOURCE_MAT]
        rep["tris_out"] += len(p.T)
    rep["tris_out"] += sum(len(q.T) for q in new)
    parts[:] = [p for p in parts if len(p.T)] + new
    rep["m2_by_material"] = {k: round(v, 1) for k, v in sorted(rep["m2_by_material"].items())}
    ids = [oid for oid, _, _ in zones.polys] + [oid for oid, _ in zones.ways.values()]
    rep["overrides_applied"] = sorted({i for i in ids if hits_all.get(i)})
    rep["overrides_stale"] = sorted({i for i in ids if not hits_all.get(i)})
    return rep


def crossing_tactile_strips(w, overrides) -> dict:
    """ADR 0349 (dopisek neon-paving-s24): tactile warning strips (`pas płytek ostrzegawczych`) behind lowered kerbs
    at marked pedestrian crossings. Opt-in via `pavement_rules.crossing_tactile: true`. Draped at TACTILE_LIFT_M over
    the meshed road/sidewalk surface (SurfaceTop) in layer `markings`, material `sidewalk_tactile`."""
    from roads import meshing as M
    from roads import network as NW
    from roads import standards as S
    from streetscape import furniture as FU

    r = rules_of(overrides)
    if not r or not r.get("crossing_tactile"):
        return {"strips": 0, "tris": 0}
    drops = [d for d in (getattr(w, "plot_plan", None) or {}).get("drops", [])
             if d.get("kerb_only") and str(d.get("src", "")).startswith("crossing:")]
    if not drops:
        return {"strips": 0, "tris": 0}
    chains = {c.id: c for c in w.net.chains}
    surf_top = FU.SurfaceTop([p for p in w.buf.parts if p.layer == "road"])
    strips, tris_tot = 0, 0
    at: list = []
    for dr in drops:
        c = chains.get(dr["chain"])
        if c is None or c.line is None:
            continue
        sd = dr["side"]
        sgn = 1.0 if sd == "L" else -1.0
        s_mid, half = float(dr["s"]), float(dr["half"])
        kind, h0, w0, _, mat0 = NW.side_params(c, sd, s_mid)
        if kind != NW.URBAN or mat0 != 1 or w0 < TACTILE_MIN_WALK_M:
            continue
        u0 = S.KERB_TOP_W + TACTILE_SETBACK_M
        u1 = min(u0 + TACTILE_WIDTH_M, S.KERB_TOP_W + w0 - 0.05)
        if u1 - u0 < 0.25:
            continue
        n_st = max(2, int(round(2.0 * half / 0.5)) + 1)
        ss = np.linspace(s_mid - half, s_mid + half, n_st)
        us = np.array([u0, 0.5 * (u0 + u1), u1])
        _, N_v = c.line.frame(ss)
        P_c = c.line.point(ss)
        hw = np.array([float(c.hw_at(s_)) for s_ in ss])
        zc = np.interp(ss, c.line.s, c.z) if getattr(c, "z", None) is not None else np.zeros(n_st)
        rows, uvs = [], []
        for k in range(n_st):
            g = P_c[k] + N_v[k] * sgn * hw[k]
            out = N_v[k] * sgn
            _, hk, _, _, _ = NW.side_params(c, sd, float(ss[k]))
            z_gutter = float(zc[k]) - hw[k] * S.CROSSFALL
            row, urow = [], []
            for u in us:
                xy = g + out * u
                zt = surf_top.top(float(xy[0]), float(xy[1]))
                if not np.isfinite(zt):
                    zt = z_gutter + hk + (u - S.KERB_TOP_W) * S.CROSSFALL
                row.append([float(xy[0]), float(xy[1]), float(zt) + TACTILE_LIFT_M])
                urow.append([float(ss[k] - ss[0]), float(u - u0)])
            rows.append(row)
            uvs.append(urow)
        V = np.asarray(rows, float).reshape(-1, 3)
        UV = np.asarray(uvs, float).reshape(-1, 2)
        T = M.grid_tris(n_st, len(us), flip=(sgn < 0))
        w.buf.add("markings", TACTILE_MAT, V, UV, T, footprint=False, src=f"{dr['src']}:tactile:{sd}")
        strips += 1
        tris_tot += len(T)
        at.append([round(float(P_c[n_st // 2][0]), 1), round(float(P_c[n_st // 2][1]), 1), sd])
    return {"strips": strips, "tris": tris_tot, "at_en": at}


def _putry_tactile(w):
    """Clip the warning band to each actual paved triangle, retaining its plane under the viaduct."""
    island = next((i for i in w.gore_plan.islands if i.id == _PUTRY_ISLAND and i.built), None)
    if not island or not island.kerb_drop:
        return 0
    d = island.kerb_drop
    if not any(p.layer == "markings" and p.src == _PUTRY_ZEBRA and
               shapely.MultiPoint(p.V[:, :2]).convex_hull.distance(shapely.Point(d.center)) <= d.half_width
               for p in w.buf.parts):
        return 0
    inward = np.array([d.axis[1], -d.axis[0]])
    basis = np.stack([d.axis, inward])
    band = shapely.box(-d.half_width, 0, d.half_width, TACTILE_WIDTH_M)
    vertices, uv, faces = [], [], []
    for p in w.buf.parts:
        if p.layer != "road" or p.src != "island:" + island.id or p.mat != SOURCE_MAT:
            continue
        for tri in p.V[p.T]:
            xy = (tri[:, :2] - d.center) @ basis.T
            piece = Polygon(xy).intersection(band)
            if piece.area <= 1e-6:
                continue
            # The inward basis reverses winding. Keep the world triangles facing up.
            coords = np.asarray(shapely.orient_polygons(piece, exterior_cw=True).exterior.coords)[:-1]
            slope = np.linalg.solve(xy[1:] - xy[0], tri[1:, 2] - tri[0, 2])
            z = tri[0, 2] + (coords - xy[0]) @ slope + TACTILE_LIFT_M
            start = len(vertices)
            vertices.extend(np.column_stack([d.center + coords @ basis, z]))
            uv.extend(coords + [d.half_width, 0])
            faces.extend((start, k, k + 1) for k in range(start + 1, len(vertices) - 1))
    if faces:
        w.buf.add("markings", TACTILE_MAT, vertices, uv, faces, src="crossing:n1882953931:tactile:SSW")
        return len(w.buf.parts[-1].T)
    return 0


def run(w, region_id: str, log=lambda *a: None) -> dict:
    """build_world hook: plan the zones of the region from its git data and retype the footways of w.buf."""
    import json

    from roads import pipeline
    from streetscape import sources as SRC
    overrides = pipeline.load_overrides(region_id)
    rules = rules_of(overrides)
    if rules is None:
        return {"enabled": False}
    rdir = pipeline.REGIONS / region_id

    def _json(path):
        return json.loads(path.read_text(encoding="utf-8")) if path.exists() else None
    zones = plan(overrides, w.origin, SRC.load(region_id), _json(rdir / "generated" / "osm_context.json"),
                 _json(rdir / "buildings.geojson"), _json(rdir / "roads.graph.json"))
    rep = retype_sidewalks(w.buf.parts, zones)
    if region_id == "bialystok-industrial-c":
        rep["putry_tactile_tris"] = _putry_tactile(w)
    if rules.get("crossing_tactile"):
        rep["tactile"] = crossing_tactile_strips(w, overrides)
        log("crossing tactile strips (ADR 0349):", rep["tactile"])
    log("sidewalk surfaces (ADR 0237):", rep["m2_by_material"], "stale", rep["overrides_stale"])
    if rep["tris_in"] != rep["tris_out"]:
        raise RuntimeError(f"sidewalk retype changed the triangle count: {rep['tris_in']} -> {rep['tris_out']}")
    return rep
