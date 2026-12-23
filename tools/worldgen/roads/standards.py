"""Numeric design values for road geometry and horizontal markings, with their sources.

Every value is either cited (regulation + paragraph / figure) or marked WORKING_VALUE (our choice,
to be confirmed by the owner's photos or a measurement). Nothing in the generator uses a magic
number for road dimensions that is not defined here.

Sources (texts read 2026-11-09):
  [PTB2022]  Rozporządzenie Ministra Infrastruktury z dnia 24 czerwca 2022 r. w sprawie przepisów
             techniczno-budowlanych dotyczących dróg publicznych (Dz.U. 2022 poz. 1518),
             https://eli.gov.pl/eli/DU/2022/1518/ogl/pol/pdf . Amended by Dz.U. 2025 poz. 1352
             (concerns lane width on curves, § 17 ust. 5) – values used here are unaffected.
  [ZNAKI-Z2] Załącznik nr 2 „Szczegółowe warunki techniczne dla znaków drogowych poziomych i warunki
             ich umieszczania na drogach” do rozporządzenia Ministra Infrastruktury z dnia 3 lipca 2003 r.
             w sprawie szczegółowych warunków technicznych dla znaków i sygnałów drogowych oraz urządzeń
             bezpieczeństwa ruchu drogowego i warunków ich umieszczania na drogach (t.j. Dz.U. 2019
             poz. 2311 with later amendments). Copy read: KRBRD PDF (consolidated, 381 pages). Dimensions
             below are read from the figures (rys.) of that annex.
"""

from __future__ import annotations

import math

# --------------------------------------------------------------------------------------------
# Road class mapping. OSM `highway` -> Polish technical class (PTB2022 § 11). WORKING_VALUE:
# the mapping is ours (OSM classes are functional, not technical). Urban Białystok assumed.
OSM_TO_CLASS = {
    "motorway": "A", "motorway_link": "A",
    "trunk": "GP", "trunk_link": "GP",
    "primary": "G", "primary_link": "G",
    "secondary": "G", "secondary_link": "G",
    "tertiary": "Z", "tertiary_link": "Z",
    "unclassified": "L", "residential": "L",
    "living_street": "D", "service": "D",
}

# PTB2022 § 17 ust. 1 – lane width on a carriageway with >= 2 lanes: (standard, difficult conditions)
LANE_WIDTH = {
    "A": (3.75, 3.50), "S": (3.50, 3.25), "GP": (3.50, 3.25), "G": (3.50, 3.00),
    "Z": (3.00, 2.75), "L": (2.75, 2.50), "D": (2.50, 2.25),
}
# PTB2022 § 17 ust. 1 (text re-read 2026-11-19, ADR 0301): the widest value the regulation allows ("dopuszcza się")
# per class: S 3.75, Z / L / D 3.50 m. A, GP and G name no wider value -> std + 0.25 m (WORKING_VALUE, as before).
# ADR 0306 (CI regression of tile C after ADR 0301): L / D (residential, living street, service) keep std + 0.25 m as before
# ADR 0301. BDOT10k SZEROKOSCNAWIERZCHNI of such ways counts the whole paved strip (parking bays, yard fronts): with the
# 3.50 m cap consecutive edges of one service way came out 5.5 / 6.5 / 7.0 m wide and the lane paths through their
# junctions ran into kerbs (road_consistency lane_blind_end 54 -> 57, 2 of them next to the start route). Not measured
# on the orthophoto for these classes (ADR 0301 measured GP / G only).
LANE_WIDTH_MAX = {"A": 4.00, "S": 3.75, "GP": 3.75, "G": 3.75, "Z": 3.50, "L": 3.00, "D": 2.75}
# ADR 0301: the lower bound of a lane width derived from BDOT10k SZEROKOSCNAWIERZCHNI on a multi-lane carriageway.
# Measured on the GUGiK orthophoto 0.08 m along the start route (tools/worldgen/qa/lane_width_audit.py, 2026-11-19):
# BDOT gives 3.0-3.25 m per lane on the one-way carriageways of DK8 Maczka / Kleeberga (class GP), the painted lanes
# are 3.55-3.80 m. On one-way carriageways of A / S / GP BDOT therefore may widen a lane up to LANE_WIDTH_MAX but never
# narrows it below the class standard. Everywhere else the "difficult conditions" value stays the floor: on the two-way
# class G Szosa Knyszyńska / Ełcka (BDOT 6.0 m) the painted edge lines are 6.3-6.5 m apart, i.e. BDOT is right there
# (3.00 m lanes); one-way G / Z / L / D: not measured.
LANE_WIDTH_BDOT_FLOOR = {"A": 3.75, "S": 3.50, "GP": 3.50}


def bdot_lane_floor(cls: str, oneway: bool) -> float:
    """Lower bound of a BDOT10k-derived lane width (ADR 0301)."""
    return LANE_WIDTH_BDOT_FLOOR[cls] if oneway and cls in LANE_WIDTH_BDOT_FLOOR else LANE_WIDTH[cls][1]
# D94 / ADR 0306 - GAMEPLAY_WIDEN, NOT a measured fact: every lane is built this much wider than the measured or rule
# width (orthophoto lane_edges of ADR 0301, BDOT10k, OSM, PTB2022 rules and authored overrides are the base; this is
# the delta on top, applied once in network.load after all overrides). Owner decision D94 (2026-11-19): a 16.5 m
# tractor + semitrailer must be easy to keep in lane; layout (lane count, alignment, position) stays as measured.
# Set to 0.0 to get the measured cross-sections (QA against the orthophoto, tests of measured widths): 0 also switches
# off the other D94 rules (network.curve_widen, compact_roundabout truck kerb returns).
GAMEPLAY_LANE_WIDEN_DEFAULT_M = 0.25
GAMEPLAY_LANE_WIDEN_M = GAMEPLAY_LANE_WIDEN_DEFAULT_M
# D94 / ADR 0306 curve widening of two-way 2-lane GP / G / Z carriageways (network.curve_widen), GAMEPLAY_WIDEN /
# WORKING_VALUE: bends tighter than CURVE_WIDEN_R_M; lane >= TRUCK_TYRE_W_M + 2 x (off-tracking + CURVE_WIDEN_TOL_M);
# at most CURVE_WIDEN_MAX_M per lane; none within the skip distances of junction nodes / tile seams.
CURVE_WIDEN_R_M = 200.0
WIDEN_NEIGHBOUR_SEARCH_M = 40.0  # ADR 0306: same-level parallel roads, including parking/service carriageways
WIDEN_SEPARATOR_RESERVE_M = 12.0 # other neighbours: reserve close separators; opposing oneways keep their WHOLE gap
TRUCK_TYRE_W_M = 2.48           # outer edges of the drive duals (roads.swept_path.Combination.rear_outer_half x 2)
CURVE_WIDEN_TOL_M = 0.10
CURVE_WIDEN_MAX_M = 1.0
CURVE_WIDEN_JUNCTION_SKIP_M = 15.0
CURVE_WIDEN_SEAM_SKIP_M = 40.0
# PTB2022 § 17 ust. 3 – single-lane carriageway: < two lanes but >= 3.50 m.
SINGLE_LANE_MIN = 3.50
SINGLE_LANE_DEFAULT = 4.00          # WORKING_VALUE (between 3.50 and 2 x lane)
# BDOT10k SZEROKOSCNAWIERZCHNI below this is a data anomaly (a footpath or yard aisle measured as a road), never a
# carriageway width: network.edge_section rejects it and falls back to the class standard (24 edges bw=2,0 m,
# helium-przeglad-szerokosci-s25 wada 2).
BDOT_WIDTH_MIN_M = 2.50
# Per-lane floor of the ADR 0301 BDOT10k branch in network.edge_section: a two-lane carriageway needs at least
# 2 x this (+ edge strips). A narrower measured two-way L/D carriageway is a single-lane road (PTB2022 §17 ust.3),
# not two sub-floor lanes (helium-przeglad-szerokosci-s25 wada 1: lanes=2 at 3,50-4,79 m).
BDOT_PER_LANE_MIN_M = 2.40
# Widths of lanes are measured between line axes ([ZNAKI-Z2] pkt 2.2.1).

# Edge strip (opaska) between the outer lane line axis and the kerb face. PTB2022 § 23 ust. 7-8: opaska
# zewnętrzna/wewnętrzna GP 0.75 m standard, 0.50 m in difficult conditions; G/Z 0.50 m. On kerbed
# streets § 23 ust. 4 allows other solutions. WORKING_VALUE: GP 0.50 m (urban, difficult), G 0.25 m,
# lower classes 0 (lane runs to the kerb).
EDGE_STRIP = {"A": 0.75, "S": 0.75, "GP": 0.50, "G": 0.25, "Z": 0.0, "L": 0.0, "D": 0.0}

# PTB2022 § 20 ust. 2 – max longitudinal grade by design speed (km/h): (standard, difficult)
MAX_GRADE_BY_VP = [(130, 0.04, 0.05), (110, 0.05, 0.06), (90, 0.06, 0.07), (70, 0.07, 0.08),
                   (60, 0.08, 0.10), (50, 0.09, 0.11), (0, 0.10, 0.12)]
# PTB2022 § 62 ust. 2 – ramps (łącznice) of WB/WC interchanges: <= 7 %.
MAX_GRADE_RAMP = 0.07
# Service roads / yards: not regulated as public roads. WORKING_VALUE.
MAX_GRADE_SERVICE = 0.12

# Vertical curve minimum radii (convex/concave), metres. The 2022 regulation is performance-based
# (§ 20 ust. 1 "załamania niwelety wyokrągla się krzywymi") and gives no table -> WORKING_VALUE.
# Kept moderate so the profile follows the surveyed road (NMT error 0.09 m) instead of an idealised
# design: with 1500 m on GP the profile left the NMT by up to 1.5 m on Andersa (rendered + measured).
VCURVE_MIN_R = {"GP": 800.0, "G": 600.0, "Z": 400.0, "L": 250.0, "D": 150.0, "A": 2000.0, "S": 1500.0}

# Crossfall. PTB2022 § 18 is performance-based ("zapewnić skuteczne odwodnienie"). 2 % is common Polish
# practice for asphalt (and was the value of the repealed 1999 regulation) -> WORKING_VALUE.
CROSSFALL = 0.02
CROSSFALL_CURVE = 0.025             # WORKING_VALUE: one-sided superelevation on curves R < CURVE_R
CURVE_R = 400.0                     # WORKING_VALUE
CROSSFALL_RAMP_SIGMA_M = 10.0       # WORKING_VALUE: smoothing of the crossfall change (rampa przechyłkowa)
CROSSFALL_MATCH_M = 20.0            # WORKING_VALUE: ramp length matching crossfall of through chains at a node

# Kerb ("krawężnik"). Height 0.12-0.15 m in Polish urban practice; PTB2022 § 89 ust. 2 pkt 1 treats a
# kerb >= 0.12 m as a (barrier-relevant) raised kerb. 0.13 m = WORKING_VALUE. Standard 15 x 30 cm kerb -> top width 0.15 m.
KERB_HEIGHT = 0.13
KERB_TOP_W = 0.15
# network._tight_side: chains sharing a node are left to the junction patch within this distance of it (WORKING_VALUE,
# about the largest junction cluster radius, junctions.py max cluster diameter 30 m)
ADJ_NODE_SKIP_M = 30.0
# profile.adjacent_targets: a chain solved after a parallel ground road whose edge it touches (gap < ADJ_TOUCH_M)
# takes that road's surface height at the shared edge, weight ADJ_WEIGHT against 1 for an NMT sample (WORKING_VALUEs)
ADJ_TOUCH_M = 0.5
ADJ_WEIGHT = 400.0
# ADR 0293 (B): a one-way carriageway running beside the main carriageway of a motorway / expressway in the same
# direction (OSM draws the deceleration / acceleration lane as its own *_link way from the diverge node; dk65-01
# S8 x Szosa Knyszynska: 1.4-3.1 m apart over ~200 m) shares that carriageway's surface: profile tie up to this gap
# between the edges, and the gap is an asphalt strip with P-21 hatching (gores "express"), never a raised kerb
# (PTB2022: no kerbs on A / S outside junction islands). 4.0 m = gores.GORE_MIN_NOSE_W. WORKING_VALUE
EXPRESS_PARALLEL_GAP_M = 4.0


def is_express_main(sec) -> bool:
    """Through carriageway of a motorway / expressway: class A (highway=motorway) or an S / A road number, not a link."""
    hw = str(getattr(sec, "highway", "") or "")
    if hw.endswith("_link"):
        return False
    ref = str(getattr(sec, "ref", "") or "")
    return sec.cls in ("A", "S") or any(r.strip()[:1] in ("S", "A") and r.strip()[1:2].isdigit() for r in ref.split(";"))
KERB_HEIGHT_APRON = 0.04            # WORKING_VALUE: roundabout truck apron kerb (mountable)
# Sidewalk. PTB2022 § 29 ust. 1: >= 1.80 m. 2.00 m = WORKING_VALUE. Crossfall towards the road
# <= 3 % (PTB2022 § 33); we use 2 %.
SIDEWALK_W = 2.00
SIDEWALK_CROSSFALL = 0.02
VERGE_W = 1.00                      # WORKING_VALUE: grass strip behind the kerb when no sidewalk
VERGE_SKIRT_SLOPE = 2.0              # WORKING_VALUE (ADR 0110): run per unit fall of the grass skirt of a verge strip
MEDIAN_VERGE_MAX = 3.00             # WORKING_VALUE (ADR 0110): grass strip behind a median kerb (two meet in the middle)
FLANGE_DEPTH = 0.50                 # vertical skirt under the outer edge (hides terrain/road seams)
TERRAIN_UNDER_ROAD = 0.35           # terrain pushed this far below the road surface inside footprint
# Rural profile (outside built-up area), PTB2022 § 23 ust. 10: unpaved shoulder. pkt 1: 1.25 m
# standard next to a pas awaryjny (A/S); pkt 2: 0.75 m standard (>= 0.50 m in difficult conditions)
# next to an opaska zewnętrzna (GP, and G/Z with a paved strip); pkt 3-5: 1.25 (G) / 1.00 (Z) /
# 0.75 (L, D) when no paved part is designed. (Dz.U. 2025 poz. 1352 deletes the "if no paved
# part" clause in pkt 5 only - values unchanged.)
SHOULDER_W = {"A": 1.25, "S": 1.25, "GP": 0.75, "G": 1.25, "Z": 1.00, "L": 0.75, "D": 0.75}
PAVED_SHOULDER = 1.00              # WORKING_VALUE: paved shoulder (pobocze utwardzone) of the rural GP profile
PAVED_SHOULDER_MEDIAN = 0.50       # WORKING_VALUE: inner paved strip next to a grass median (no kerb)
RURAL_MIN_SPEED = 70.0             # WORKING_VALUE: GP/G sections at >= 70 km/h without footways get the rural profile
RURAL_FOOT_M = 7.0                 # WORKING_VALUE: no footway/path within this distance of the carriageway edge
SHOULDER_CROSSFALL = 0.06           # WORKING_VALUE (unpaved shoulder, § 24 ust. 3: "skuteczne odwodnienie")
CHAMFER_RATIO = 4.0                 # WORKING_VALUE: kerb chamfer 1:4 where a carriageway narrows at a split (gate islands)
SWALE_DEPTH = 0.20                  # WORKING_VALUE: shallow swale instead of a ditch where a set-back path runs < 7 m away
DITCH_DEPTH = 0.60                  # WORKING_VALUE
DITCH_SLOPE = 1.5                   # 1 : 1.5, WORKING_VALUE
DITCH_BOTTOM_W = 0.40               # WORKING_VALUE
EMBANKMENT_SLOPE = 1.5              # 1 : 1.5 cut/fill slopes, WORKING_VALUE (§ 25 is performance-based)
BERM_W = 1.0                        # flat strip next to the road before the embankment slope starts

# Curb-return radii at junctions (promień łuku krawężnika), metres. WORKING_VALUE, chosen for a
# 16.5 m articulated truck; the regulation (§ 58 ust. 3) only requires passage of the design vehicle.
CURB_RADIUS = {"A": 20.0, "S": 20.0, "GP": 15.0, "G": 12.0, "Z": 10.0, "L": 8.0, "D": 8.0}
NOSE_MAX_ANGLE_DEG = 25.0           # corners narrower than this get a median/splitter nose
# Junction patch collision fill spacing (m). Was 6 m: on long patches (fork trims of 65-68 m) the linear 6 m facets
# left 5-6 cm steps under the wheels (route_start s = 1422 m, test_route_corridor). WORKING_VALUE.
PATCH_COLLISION_SPACING_M = 2.0
NOSE_MIN_GAP_M = 0.5                # ... if the clear width between the carriageways is at least this (WORKING_VALUE)
STRAIGHT_MIN_ANGLE_DEG = 155.0      # corners wider than this are a straight kerb (no fillet)
FORK_STRAIGHT_DEG = 150.0          # WORKING_VALUE: two chains this close to collinear at a node = one road
TAPER_RATIO = 10.0                 # WORKING_VALUE: taper length = 10 x width change (skos 1:10)
TAPER_MIN_M = 15.0                 # WORKING_VALUE
TAPER_MAX_DHW = 1.25               # WORKING_VALUE: larger half-width changes are lane additions (kept as is)
JUNCTION_MIN_TRIM = 2.0             # m, minimal junction size along each arm

# Roundabouts: circulatory crossfall falls outwards (towards the outer kerb). WORKING_VALUE.
ROUNDABOUT_APRON_W = 2.0            # WORKING_VALUE: mountable apron around the central island
ROUNDABOUT_CROSSFALL = 0.02

# Bridges (low confidence: OSM only says bridge=viaduct + layer)
BRIDGE_DECK_THICKNESS = 1.20        # WORKING_VALUE
# Vertical clearance (skrajnia jezdni) under a structure: rozporządzenie Ministra Infrastruktury z dnia 24 czerwca
# 2022 r. w sprawie przepisów techniczno-budowlanych dotyczących dróg publicznych (Dz.U. 2022 poz. 1518, "PTB2022"),
# § 80 ust. 1: wysokość skrajni nie mniejsza niż 5,00 m dla jezdni drogi klasy A lub S (pkt 1) i 4,50 m dla jezdni
# drogi klasy GP, G, Z, L lub D (pkt 2); § 78 ust. 6: mierzona pionowo od nawierzchni. § 80 ust. 2 allows less only
# in difficult conditions / for existing structures with consent (not modelled). Read from the ISAP/ELI text of the
# regulation on 2026-11-09. v3 used a flat WORKING_VALUE 4.70 m (the figure of the repealed 2000 regulation on road
# engineering structures for A/S/GP, not re-read here: UNVERIFIED).
# BRIDGE_CLEARANCE_MARGIN 0.30 m: WORKING_VALUE (future overlay, crossfall, deck sag); the regulation has no such
# term. The real deck heights of the Andersa viaducts are not in the data (the NMT is the lidar ground class and
# has the ring roads, not the decks, at the crossings: checked, deck-minus-ring in the NMT 0.3-1.2 m = noise).
CLEARANCE_BY_CLASS = {"A": 5.00, "S": 5.00, "GP": 4.50, "G": 4.50, "Z": 4.50, "L": 4.50, "D": 4.50}
BRIDGE_CLEARANCE = 4.50             # minimum over the classes above (PTB2022 § 80 ust. 1 pkt 2)
BRIDGE_CLEARANCE_MARGIN = 0.30


def clearance_height(cls: str) -> float:
    return CLEARANCE_BY_CLASS.get(cls, BRIDGE_CLEARANCE)


# Raised ramps (layer >= 1, no bridge) built on retaining walls when the NMT has no fill under them
# (profile.mark_walled_ramps). WORKING_VALUE thresholds.
RAMP_WALL_MIN_H = 1.0
RAMP_WALL_FILL_FRAC = 0.35
BRIDGE_KERB_H = 0.20                # WORKING_VALUE (kapa chodnikowa)
BRIDGE_CAP_W = 1.50                 # WORKING_VALUE
BRIDGE_PARAPET_H = 1.10             # WORKING_VALUE (bariera / balustrada)
BRIDGE_PIER_SPACING = 30.0          # WORKING_VALUE
BRIDGE_PIER_W = 1.2                 # WORKING_VALUE

# --------------------------------------------------------------------------------------------
# Horizontal markings [ZNAKI-Z2]. All lengths in metres.
LINE_W_NARROW = 0.12                # rys. 2.2.1.1 / 2.2.1.2 / 2.2.1.6 (P-1a, P-1b, P-2a)
LINE_W_WIDE = 0.24                  # rys. 2.2.1.7 (P-2b), 2.2.2.2 (P-7a); pkt 2.2.2: P-7a/P-7b 0.24 m on
                                    # dual carriageways and roads with international route numbers
EDGE_LINE_INSET_MINOR = 0.20        # WORKING_VALUE (ADR 0205): axis of an override edge line (0.12 m) inside the edge, class < GP
DASH = {                            # (dash, gap)
    "P-1a": (4.0, 8.0),             # rys. 2.2.1.1, roads > 70 km/h
    "P-1b": (2.0, 4.0),             # rys. 2.2.1.2, roads <= 70 km/h
    "P-1d": (1.0, 1.0),             # rys. 2.2.1.4, guiding through junctions
    "P-3a": (4.0, 2.0),             # rys. 2.2.1.8: broken half of the long one-sided line
    "P-3b": (1.0, 1.0),             # rys. 2.2.1.9: broken half of the short one-sided line
    "P-5": (4.0, 2.0),              # rys. 2.2.1.11: both stripes of each reversible-lane boundary
    "P-7a": (1.0, 1.0),             # rys. 2.2.2.2
    "P-6": (4.0, 2.0),              # ADR 0279: rys. 2.2.1.12 (zał. 2 PDF s. 16 = Dz.U. s. 541) linia ostrzegawcza
}
# ADR 0279 (pkt 2.2.1.12, s. 541): P-6 before P-2a / P-3a / P-4 at least 50 m (v <= 70) / 100 m (v > 70); in a
# built-up area P-6 may be omitted (P-4 straight after P-1b). Automatic placement remains a task under ADR 0279.
P6_MIN_LEN = {"le70": 50.0, "gt70": 100.0}
P1A_MIN_LEN, P1B_MIN_LEN = 120.0, 50.0   # pkt 2.2.1.1 / 2.2.1.2 (s. 533)
DOUBLE_LINE_GAP = 0.12              # rys. 2.2.1.8–2.2.1.11: gap between the two 0.12 m stripes
P4_LINE_GAP = DOUBLE_LINE_GAP
P2A_MIN_LEN = 20.0                  # pkt 2.2.1.6: P-2a at least 20 m
P10_STRIPE = 0.50                   # rys. 4.2.1.1: stripes 0.5 m, gaps 0.5 m, <= 0.5 m from the edge
P10_GAP = 0.50
P10_EDGE_MAX = 0.50
P10_WIDTH = 4.0                     # pkt 4.2.1: crossing width s = 4.0 m (>= 2.5 m in built-up areas)
P10_WIDTH_MIN_BUILT_UP, P10_WIDTH_MAX = 2.5, 16.0   # pkt 4.2.1 (zał. 2 s. 567), ADR 0279
P12_W = 0.50                        # rys. 4.2.3.1: STOP line 0.5 m
# P-11 cycle crossing: two rows of squares. [ZNAKI-Z2] rys. 4.2.2.1 (Dz.U. 2019 poz. 2311, str. 569, PDF
# D2019000231102.pdf on isap.sejm.gov.pl): 0.5 m squares with 0.5 m gaps; pkt 4.2.2 (str. 569): crossing
# width >= 1.8 m (one-way) / 3.0 m (two-way). Rows 2.0 m apart (inner edges) per ADR 0093.
P11_SQUARE, P11_GAP, P11_CLEAR = 0.50, 0.50, 2.0
# ADR 0188: a two-way cycle track crosses on a 3.0 m crossing (pkt 4.2.2, str. 569: >= 3.0 m two-way; re-read in
# research M52, branch research/mistral-p2-surfaces-2). One-way and unknown tracks keep the 2.0 m of ADR 0093.
P11_CLEAR_TWO_WAY = 3.0
P8_MIN_LANE_W = 2.5                 # ADR 0093: no arrow in a lane narrower than this (taper of a slip lane)
P13_BASE, P13_GAP, P13_H = 0.50, 0.25, 0.70   # rys. 4.2.4.1: triangles
P14_LEN, P14_GAP, P14_DEPTH = 0.75, 0.25, 0.50  # rys. 4.2.5.1: rectangles 0.5 deep (0.375 m2/mb)
P14_BEFORE_SIGNAL = 2.0             # pkt 4.2.5: >= 2.0 m before signals beside the carriageway
P14_BEFORE_CROSSING = 2.0           # pkt 4.2.5: >= 2.0 m before a pedestrian crossing
P14_BEFORE_OVERHEAD_SIGNAL = 8.0    # ADR 0279, pkt 4.2.5 (s. 573): >= 8.0 m before a signal head OVER the carriageway
                                    # (cantilever masts); measured from the outer edge of the line to the head face
ARROW_SHORT = {"len": 5.00, "head_len": 2.05, "head_w": 0.75, "shaft_w": 0.15}   # rys. 3.2.1.2 a)
ARROW_LONG = {"len": 7.50, "head_len": 2.05, "head_w": 0.75, "shaft_w": 0.15}    # rys. 3.2.1.2 b)
ARROW_SPACING = {"short": 15.0, "long": 30.0}   # pkt 3.2.1: 15 m (<= 70 km/h), 30 m (others)
MARKING_LIFT = 0.006                # m above the surface (paint 3 mm + bias), decal depth offset in engine
SEGREGATION_MIN_CARRIAGEWAY = 5.80  # pkt 2.2.1: no segregation lines on two-way carriageways < 5.80 m

# ============================================================================================
# Streetscape (tools/worldgen/streetscape). Sources:
#  [ZNAKI-Z1]  Załącznik nr 1 (vertical signs) to the same 2003 regulation as [ZNAKI-Z2], as amended by
#              Dz.U. 2021 poz. 2066 (Table 1.11 "Wysokość umieszczania znaków", pkt 1.5.3) – read
#              2026-11-09 at https://api.sejm.gov.pl/eli/acts/DU/2021/2066/text.html
# --------------------------------------------------------------------------------------------
# Paved areas (yards, parking lots). Not regulated geometry -> WORKING_VALUE.
PAVED_SMOOTH_M = 3.0        # sigma of the NMT smoothing under yards (NMT 1 m, sd 0.09 m) WORKING_VALUE
PAVED_BLEND_M = 12.0        # distance over which a yard blends into the adjacent road edge height WORKING_VALUE
PAVED_LIFT = 0.0            # yard surface = smoothed ground (terrain conformed TERRAIN_UNDER_ROAD below)
PAVED_FLANGE = 0.30         # vertical skirt under yard edges (hides the terrain seam)
EDGING_W = 0.08             # concrete edging (obrzeże betonowe 8 x 30 cm), common Polish practice WORKING_VALUE
EDGING_H = 0.03             # top of edging above the block paving WORKING_VALUE
SETBACK_PATH_W = 2.0        # default width of a set-back footpath without BDOT SZEROKOSC (PTB2022 § 29: >= 1.80 m)
SURFACE_OF = {"yard_paving": "paving", "yard_behaton": "paving", "sidewalk_paving": "paving",
              "apron_paving_light": "paving", "cycle_red": "asphalt",
              "cycle_asphalt": "asphalt", "cycle_asphalt_red": "asphalt",
              "yard_concrete": "asphalt", "yard_concrete_worn": "asphalt", "yard_slabs": "asphalt", "yard_asphalt": "asphalt",
              "path_asphalt": "asphalt", "yard_gravel": "grass",
              "plot_lawn": "grass"}   # -> collision_<x> materials

# Vertical signs [ZNAKI-Z1]. Table 1.11 (wording of Dz.U. 2022 poz. 2377, re-read ADR 0279): lower edge >= 2.00 m,
# 2.20 m when the sign stands on OR OVER a sidewalk; signs over the carriageway >= 5.00 m; exceptions (E-1 / E-2
# rural 1.00 m, G-1 1.00 / 0.50 m, several signs on one post 1.50 m) in streetscape.sign_norms.MOUNT_MIN_M.
SIGN_H_MIN = 2.00
SIGN_H_SIDEWALK = 2.20
SIGN_H_OVERHEAD = 5.00
# Sizes, grupa wielkości "średnie" (S) of [ZNAKI-Z1] pkt 1.2.1 (Dz.U. 2019 poz. 2311, printed pp. 2-3 /
# PDF pp. 7-8): medium on single-carriageway national and voivodeship roads — our region's DK8/DK19/DK65
# (OSM trunk -> class GP) and DW675 are modelled single-carriageway, city streets are lower classes;
# A-7/B-20 never smaller than medium (pkt 1.2.1). Dimensions: Tabela 1.1 (printed p. 4 / PDF p. 9) —
# A side 900 mm, B diameter 800 mm, D base 600+150n mm (n = 0 here); Tabela 5.1 (printed p. 173 / PDF p. 178)
# + pkt 5.2.1.1 (printed p. 180 / PDF p. 185) — D-1 side 600 mm (repeats 400 mm). B-20 octagon:
# pkt 3.1.1 (printed p. 91 / PDF p. 96) + Tabela 3.1 (printed p. 92 / PDF p. 97) — the 800 mm is the
# diameter of the circle INSCRIBED in the octagon, so the plate corner-to-corner = 800/cos(pi/8) mm.
# Mesh convention (props.plate, gate3_landmarks._outline, furniture stacking): the value is the plate's bounding size -
# disc diameter, square side, octagon corner-to-corner and DIAMOND DIAGONAL (vertices on the axes). D-1 side 600 mm
# -> diagonal 0.60*sqrt(2) = 0.849 m (integration r4: 0.60 here would make the D-1 side 0.42 m).
SIGN_SIZE = {"triangle": 0.90, "disc": 0.80, "square": 0.60,
             "octagon": 0.80 / math.cos(math.pi / 8), "diamond": 0.60 * math.sqrt(2)}
SIGN_LATERAL = 0.75         # WORKING_VALUE: plate edge 0.5-1.0 m behind the kerb face (never over the kerb)
SIGN_POST_D = 0.0603        # Ø60.3 mm galvanised tube, standard Polish sign post (catalogue) WORKING_VALUE
SPEED_SIGN_AFTER_JUNCTION = 30.0  # WORKING_VALUE distance; rule: a B-33 limit ends at the next junction
                                  # (rozporządzenie o znakach i sygnałach drogowych, Dz.U. 2019 poz. 2310
                                  # § 27 ust. 1), so the sign is repeated after every junction
# Street lighting. PN-EN 13201-2 lighting classes do not fix geometry; WORKING_VALUE from typical
# Polish municipal practice: galvanised conical steel columns, LED luminaire on a bracket.
# ADR 0162: GP 12 -> 11 m - ZDM Białystok PFU: luminaires "do 11 m" on city streets (research G5-010, SOURCED).
LAMP = {"GP": {"h": 11.0, "spacing": 36.0, "bracket": 1.5},
        "G": {"h": 10.0, "spacing": 33.0, "bracket": 1.5},
        "Z": {"h": 9.0, "spacing": 30.0, "bracket": 1.0},
        "L": {"h": 8.0, "spacing": 30.0, "bracket": 1.0},
        "D": {"h": 8.0, "spacing": 32.0, "bracket": 0.5}}
LAMP_OFFSET = 0.80          # WORKING_VALUE: column axis behind the kerb face (skrajnia >= 0.5 m)
# Traffic signals: S-1 three-aspect heads, Ø300 mm lenses (załącznik nr 3 of the 2003 regulation).
# Placement -> WORKING_VALUE until read.
SIGNAL_POLE_H = 4.3         # B-008 WORKING_VALUE: HY pole, P9 Wrocław proxy
SIGNAL_MAST_H = 7.5         # B-008 WORKING_VALUE: nominal cantilever mast, adjusted for road elevation
SIGNAL_ARM_DROP_M = 0.40                    # arm axis below the nominal mast height
SIGNAL_HEAD_ARM_OFFSET_M = 0.85             # arm axis to head centre (ADR 0172 mounting offset)
SIGNAL_HEAD_CENTER_H = SIGNAL_MAST_H - SIGNAL_ARM_DROP_M - SIGNAL_HEAD_ARM_OFFSET_M
SIGNAL_HEAD_CLEARANCE_M = 5.50               # B-008 design target for the lower edge (P9 proxy)
SIGNAL_CANTILEVER_LANES = 2 # WORKING_VALUE: approaches with >= 2 lanes get a cantilever head (ADR 0069: Mapillary
                            # p42 / p45 / p47 show curved mast arms over the 2-lane entries of Rondo Putry; was 3)
SIGNAL_MAST_BEND_R = 1.5    # WORKING_VALUE: bend radius of the mast arm, read off p42 against the 0.36 m head
# ADR 0279 P1 (D25): station of the signal post on its approach, shared by streetscape.furniture.signals (places it)
# and roads.markings (P-14 >= 2.0 m before a head beside the carriageway, >= 8.0 m before a head over it, measured
# from the outer edge of the line to the face plane of the head - zał. 2 pkt 4.2.5, Dz.U. s. 573).
SIGNAL_AFTER_TRIM = 1.0     # WORKING_VALUE: signal post this far (along the arm, outward) from the junction trim
SIGNAL_HEAD_FWD = 0.15      # WORKING_VALUE: side head face this far in front of the post (towards the driver)


def signal_lanes_in(sec, end: str) -> int:
    """Inbound lanes of an approach at its signal (furniture.signals: cantilever when >= SIGNAL_CANTILEVER_LANES)."""
    return int(sec.lanes if sec.oneway else max(1, sec.lanes_fwd if end == "b" else sec.lanes_bwd))


def signal_overhead(sec, end: str, emergency: bool = False) -> bool:
    """True when furniture.signals puts a head over the carriageway (cantilever mast) on this approach."""
    return (not emergency) and signal_lanes_in(sec, end) >= SIGNAL_CANTILEVER_LANES


def p14_before_signal_d(trim: float, sec, end: str) -> float:
    """Station (from the junction centre, along the arm) of the junction-side edge of P-14 before the signal of a
    signalised approach: 2.0 m before the side head (zał. 2 pkt 4.2.5 tiret 1), 8.0 m before the overhead head
    (tiret 3); the overhead head hangs at the post station (cantilever across the carriageway)."""
    post = trim + SIGNAL_AFTER_TRIM
    d = post + SIGNAL_HEAD_FWD + P14_BEFORE_SIGNAL
    if signal_overhead(sec, end):
        d = max(d, post + P14_BEFORE_OVERHEAD_SIGNAL)
    return d
# ADR 0172: mast prototypes by arm length (m). 6.0 = the rule mast (ADR 0069). 8.8 = the mast over the two northbound
# lanes of the Rondo Putry ring under the Andersa viaduct, measured on the GUGiK 0.08 m orthophoto 2024 (pole foot
# E -532.5 N 37.9, arm tip E -540.5 N 41.7, +-0.3 m; the top leans ~0.3 m from the nadir, not corrected).
SIGNAL_MAST_ARMS = {"signal_mast": 6.0, "signal_mast_9m": 8.8}
# Road restraint systems. GDDKiA "Wytyczne stosowania drogowych barier ochronnych na drogach krajowych"
# (2010): barrier warranted on embankments higher than ~2 m – WORKING_VALUE until the text is read.
GUARDRAIL_EMBANKMENT_H = 2.0
GUARDRAIL_H = 0.75          # top of W-beam (typical SP-05 system) WORKING_VALUE
GUARDRAIL_POST_SPACING = 2.0
GUARDRAIL_OFFSET = 0.60     # behind the kerb face / edge WORKING_VALUE
GUARDRAIL_TERMINAL_M = 4    # WORKING_VALUE (ADR 0110): free ground end of a W-beam turned down to the ground over this length
GUARDRAIL_TERMINAL_END_TOP = 0.12   # WORKING_VALUE (ADR 0159): beam top at the very end of a turned-down terminal (section 0.31 m: buried)
# M29 / ADR 0144 pkt 3: a deck barrier end where the road continues on the ground is not a real end. Rozporządzenie
# w sprawie warunków technicznych, jakim powinny odpowiadać drogowe obiekty inżynierskie i ich usytuowanie, § 80:
# "Bariery umieszczone na obiektach mostowych powinny stanowić przedłużenie barier na drodze. Jeżeli na drodze nie
# występują bariery, to bariery z obiektu mostowego powinny być przedłużone poza obiekt mostowy na odcinkach, jakie
# wynikają z wymagań określonych w § 262 ust. 2, i spełniać wymagania określone w § 262 ust. 4." (tekst jednolity;
# § 262 ust. 2/4 refers to the road-public: rozporządzenie o drogach publicznych). The approach length itself is not
# fixed by the act -> DECK_APPROACH_TRANSITION_M is WORKING_VALUE (12 m, the same approach extension the embankment
# rule uses). A free end that really is an end must be turned down / anchored: rozporządzenie o drogach publicznych
# § 129 ust. 6: "Bariera od strony najazdu i zakończenia powinna posiadać nachylone do powierzchni korony drogi
# odcinki końcowe zagłębione i zakotwione poniżej poziomu gruntu lub inne zakończenia spełniające wymagania normy
# przenoszącej normę EN 1317." Dz.U. 2019 poz. 2311 załącznik nr 4 pkt 7.1 (drogowe bariery ochronne): on obiektach
# mostowych dopuszcza się odległość lica bariery od krawędzi pasa ruchu min. 0,50 m przy a > 0,20 m (rys. 7.3-7.9).
# Integration r5 (2026-11-13): both acts quoted above (MTiGM 30.05.2000 on drogowe obiekty inżynierskie and MTiGM
# 2.03.1999 on drogi publiczne) were REPEALED by § 117 of PTB 2022 (Dz.U. 2022 poz. 1518, in force 21.09.2022), which
# has no explicit "bridge barrier continues onto the road" clause (§ 88-90: when a barrier is required, 0.50 m from
# the hard shoulder). The quotes are historical context, not a current rule - the transition is engineering practice,
# UNVERIFIED against GDDKiA guidelines; the zał. 4 pkt 7.1 reference was not checked by the integrator.
DECK_APPROACH_TRANSITION_M = 12.0  # WORKING_VALUE: ground length the deck barrier is extended onto past the structure end
GUARDRAIL_POST_SPACING_GROUND = 4.0   # WORKING_VALUE (ADR 0117): ground runs, posts every 4 m (SP-05/4 class; Mapillary
#                                       500263111404933 / 1259231227807789: 2-4 m read by eye); decks keep 2.0 m
CAP_GRIME = (1.0, 0.85)     # ADR 0123: road film on a bridge cap, COLOR_0.r at the kerb / at the outer edge (WORKING_VALUE)
BRIDGE_CLEAR_M = 0.30      # WORKING_VALUE: asphalt edge -> kerb, and cap -> neighbouring carriageway clearance
CAP_COAT_GRIME = (0.55, 0.2)   # ADR 0146: the same on a coated cap (bridge_style cap_mat): grit at the kerb, coat shows behind (WORKING_VALUE)
BRIDGE_BARRIER_H = 0.98     # WORKING_VALUE (ADR 0117): top of the deck posts and of the upper box beam above the W-beam
#                             (Mapillary 454716650857984: W-beam low, a second beam above it; 1.10 with a handrail in 0110)
BRIDGE_BARRIER_EDGE_M = 0.40  # WORKING_VALUE: barrier post line in from the outer edge of the cap (orthophoto 0.2-0.4 m)
BRIDGE_BARRIER_EDGE_MIN_M = 0.32  # ... on a narrow cap (ADR 0117: cap 1.0 m -> beam face 0.70 m behind the kerb face)
# ADR 0123 (REVIEW s10-0117 P1-3): 0.70 -> 0.42. Measured in the exported world (xsec_glb.py, deck station E 490 N -675):
# edge-line centre -> beam face was 1.02 m, -> post feet 1.37 m; the same image-row method of the review reads 1.69 m
# for those 1.37 m and 1.47 m on Mapillary 454716650857984, i.e. the photo has the barrier ~0.25-0.3 m closer.
BRIDGE_BARRIER_FACE_M = 0.42  # kerb face -> beam face on a narrow cap (bridge_style cap_w < 1.3 m), WORKING_VALUE +-0.2
RAILING_H = 1.10            # pedestrian railing U-12a WORKING_VALUE (catalogue 1.0-1.1 m)
# Fences (industrial plots) – catalogue values of 3D welded panel fences WORKING_VALUE
FENCE_PANEL_W = 2.50
FENCE_H = 2.03
FENCE_PLINTH_H = 0.20
CONCRETE_FENCE_H = 2.00     # prefabricated concrete panel fence (OSM barrier=wall around plots) WORKING_VALUE
CONCRETE_FENCE_POST = 2.00
NOISE_BARRIER_H = 4.0       # WORKING_VALUE (BDOT10k OT_OIKM_L has no height)
NOISE_BARRIER_POST = 4.0
# Loading docks (warehouse halls). WORKING_VALUE (catalogue values of dock equipment).
DOCK_FLOOR_H = 1.20         # dock floor above the yard (EUR semitrailer bed 1.1-1.3 m)
DOCK_PITCH = 4.0            # door spacing
DOCK_DOOR_W, DOCK_DOOR_H = 3.0, 3.0
DOCK_SHELTER_W, DOCK_SHELTER_H, DOCK_SHELTER_D = 3.40, 3.50, 0.60
DOCK_APRON_L = 18.0         # concrete apron in front of each dock


def road_class(highway: str) -> str:
    return OSM_TO_CLASS.get(highway, "D")


def design_speed(highway: str, maxspeed: float | None) -> float:
    v = maxspeed or 50.0
    return float(v)


def grade_limit(highway: str, maxspeed: float | None) -> tuple[float, float]:
    """(standard, difficult) max grade for a road (PTB2022 § 20 ust. 2 / § 62 ust. 2)."""
    if highway == "service" or highway == "living_street":
        return MAX_GRADE_SERVICE, MAX_GRADE_SERVICE
    if highway.endswith("_link"):
        return MAX_GRADE_RAMP, MAX_GRADE_RAMP
    vp = design_speed(highway, maxspeed)
    for v, std, diff in MAX_GRADE_BY_VP:
        if vp >= v:
            return std, diff
    return MAX_GRADE_BY_VP[-1][1:]


# Recently resurfaced carriageways (ADR 0019). There is no resurfacing date in OSM / BDOT10k, so a share of the public
# road chains (class Z and up, not roundabouts, not bridges) gets the fresh SMA wearing course (material
# road_asphalt_new, texture set asphalt_sma_fresh); junction patches keep the worn surface of the majority of their
# arms (resurfacing usually stops at the junction). The share and the classes are WORKING_VALUE; an authored override
# `surface: asphalt_new` / `surface: asphalt` on the edges wins.
NEW_ASPHALT_SHARE = 0.25
NEW_ASPHALT_CLASSES = ("A", "S", "GP", "G", "Z")
NEW_ASPHALT_MIN_LEN_M = 120.0   # WORKING_VALUE (ADR 0110): a shorter chain is never "resurfaced" on its own - a 20 m
#                                 chain between two plates (Putry N southbound, N 100-120) read as a patch rectangle


def surface_material(chain, sec):
    """Engine surface material of a carriageway chain: the section's material, with worn asphalt switched to
    road_asphalt_new for the resurfaced share (deterministic hash of the chain id)."""
    import hashlib
    m = sec.surface_mat
    if m != "road_asphalt" or sec.provenance.get("surface_override"):
        return m
    br = getattr(chain, "bridge", None)
    if chain.roundabout or sec.cls not in NEW_ASPHALT_CLASSES or (br is not None and bool(br.any())):
        return m
    if float(getattr(chain, "length", 1e9)) < NEW_ASPHALT_MIN_LEN_M:
        return m
    h = int(hashlib.sha1(f"{chain.id}:asphalt_new".encode()).hexdigest()[:8], 16) / 0xFFFFFFFF
    return "road_asphalt_new" if h < NEW_ASPHALT_SHARE else m


# Height of ground-standing props above their base (m), for "does it pierce a deck above" checks (ADR 0076).
# Lamps carry their height in the prototype name; the rest are WORKING_VALUEs read off the prop generator.
# ADR 0162: power_pole 10 -> 12 m = the one height of props.power_pole (mesh, wires and this check; UNVERIFIED series).
GROUND_PROP_H = {"signal_mast": SIGNAL_MAST_H, "signal_pole": SIGNAL_POLE_H, "sign_post": 3.6, "power_pole": 12.0,
                 "pylon": 30.0, "bollard": 1.0, "bus_shelter": 2.8, "bench": 0.9, "waste_bin": 1.0,
                 "street_cabinet_gas": 0.60, "street_cabinet_telecom": 1.523, "street_cabinet": 1.4,
                 "fire_hydrant": 0.65, "bike_rack": 0.80, "gantry_footing": 1.0}


def ground_prop_height(proto: str) -> float:
    import re
    if proto.startswith("lamp_"):
        m = re.search(r"_(\d+)m$", proto)
        return float(m.group(1)) if m else 10.0
    for k, v in GROUND_PROP_H.items():
        if proto.startswith(k):
            return v
    return 3.0
