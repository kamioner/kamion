"""Region registry for TRUCK SIM PL worldgen.

A region is a rectangular tile in EPSG:2180 (PL-1992; x = easting, y = northing, metres). Everything
downstream (ingest, build, QA, tests) reads the bbox from here, so switching the start area from
candidate C to A or B means adding one entry and re-running two commands.

How the C tile was chosen (reproducible: `uv run tools/worldgen/regions.py --derive C_andersa_putry`):
  1. Route = shortest truck path through the candidate waypoints of `analyze_candidates.py`
     (Kwadrat Park gate -> Rondo Bieżeństwa -> Andersa -> Rondo Putry -> Al. Tysiąclecia / DK8+DK19).
     Route bounds: x 777258.6..778732.0, y 595528.7..596917.3 (1473 x 1389 m).
  2. Tile = 2048 x 2048 m square centred on the route bounds (centre rounded to 1 m).
     2048 m at 1 m spacing = 2049 height samples per side = a valid Unity terrain heightmap resolution
     (2^n + 1). Resulting margin around the route: >= 287 m east/west, >= 330 m north/south
     (task asked for ~300 m; 287 m is the price of the power-of-two tile, accepted).
  3. Floating-origin anchor (ADR 0003) = tile centre, integer metres.
"""

from __future__ import annotations

import argparse
import json
from dataclasses import dataclass
from pathlib import Path


@dataclass(frozen=True)
class Region:
    id: str
    title: str
    candidate: str                          # id in analyze_candidates.CANDIDATES
    bbox: tuple[float, float, float, float]  # EPSG:2180 xmin, ymin, xmax, ymax
    origin: tuple[float, float]             # floating-origin anchor, EPSG:2180
    teryt_powiat: str                       # GUGiK per-powiat datasets (BDOT10k, LoD1/2, trees)
    status: str
    min_route_margin_m: float = 280.0
    # ADR 0208: a tile across a powiat boundary (bialystok-knyszynska: city 2061 + powiat 2002) reads the BDOT10k /
    # LoD1 / LoD2 of every listed powiat; () = single-powiat region, outputs byte-identical to before the field.
    teryt_powiat_extra: tuple[str, ...] = ()
    water: bool = False                     # ADR 0210: surface-water stage (rivers, ponds) opt-in per region
    rail: bool = False                      # ADR 0217: railway track bed + level crossings, opt-in per region
    # ADR 0321: per-region water material overrides ((key, value) pairs, keys of build_world.WATER_OVERRIDE_KEYS),
    # written by build_region into region.yaml `water.material`; () = the default ADR 0213 body
    water_material: tuple = ()

    @property
    def powiaty(self) -> tuple[str, ...]:
        return (self.teryt_powiat,) + tuple(self.teryt_powiat_extra)

    @property
    def width(self) -> float:
        return self.bbox[2] - self.bbox[0]

    @property
    def height(self) -> float:
        return self.bbox[3] - self.bbox[1]


REGIONS: dict[str, Region] = {
    "bialystok-industrial-c": Region(
        id="bialystok-industrial-c",
        title="Białystok — Kwadrat Park / Andersa / Rondo Putry → DK8/DK19 (kandydat C)",
        candidate="C_andersa_putry",
        bbox=(776971.0, 595199.0, 779019.0, 597247.0),
        origin=(777995.0, 596223.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (lead), owner decision on D4 pending — see docs/map-decisions.md",
    ),
    # ADR 0166 (owner D60): Dojlidy/Krywlany. Tile on the 2048 m lattice anchored at tile C
    # (x = 776971 + 2048*i, y = 595199 + 2048*j); here i = +1, j = -3. Covers the SSSE Dojlidy/Krywlany
    # cluster (KAN, Rosti, Bravilor, Masterpress, Odlewnia, Bison, PSS Społem DC, BPN-T) on Kuronia /
    # Dywizjonu 303 and the east half of Krywlany aerodrome (both runways' 27 ends). Browar Dojlidy and
    # Biawar fall in lattice tile (+2,-3); aeroklub hangars + rondo Wünschego in (0,-3). See ADR 0166.
    "bialystok-dojlidy": Region(
        id="bialystok-dojlidy",
        title="Białystok — Dojlidy/Krywlany: Kuronia / Dywizjonu 303 / SSSE + lotnisko Krywlany (wsch.)",
        candidate="D_dojlidy_krywlany",
        bbox=(779019.0, 589055.0, 781067.0, 591103.0),
        origin=(780043.0, 590079.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0166, owner D60 chose the area; exact tile = agent proposal)",
    ),
    # ADR 0205 (owner D64): first DK65 corridor tile past the Białystok city limit, lattice (-4,0) of the
    # ADR 0203 plan (route variant A km 8.76-9.39: Szosa Knyszyńska clips the NE corner, 631 m). Powiat 2002.
    "dk65-01": Region(
        id="dk65-01",
        title="DK65 korytarz 01 — Szosa Knyszyńska za granicą Białegostoku (gm. Dobrzyniewo Duże)",
        candidate="F_dk65_corridor",
        bbox=(768779.0, 595199.0, 770827.0, 597247.0),
        origin=(769803.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0205, owner D64; tile = lattice (-4,0) of the ADR 0203 plan)",
        rail=True,       # ADR 0223: railway line 38 (OSM relation 2316318) + level crossings, sources OSM API 0.6
    ),
    # ADR 0203 (owner D64): first Białystok tile on the truck route to Knyszyn, lattice i = -1, j = 0 (shares its
    # east edge x = 776971 with tile C). DK8/DK65 Gen. Maczka ("Trasa Generalska"), 2.05 km of dual carriageway
    # with grade-separated junctions. Route + tile plan: tools/worldgen/qa/dk65_route_plan.py,
    # docs/reports/map/dk65_route_plan.json. Next tiles (-2,0) bialystok-kleeberga, (-3,0) bialystok-knyszynska.
    "bialystok-maczka": Region(
        id="bialystok-maczka",
        title="Białystok — DK8/DK65 Gen. Maczka (Trasa Generalska), kafel na zachód od C w stronę Knyszyna",
        candidate="E_dk65_maczka",
        bbox=(774923.0, 595199.0, 776971.0, 597247.0),
        origin=(775947.0, 596223.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0203, owner D64 chose the direction; tile = lattice neighbour of C)",
    ),
    # ADR 0208 (owner D64): third Białystok tile on the truck route to Knyszyn, lattice (-3,0) of the ADR 0203 plan
    # (route variant A km 5.80-8.76: end of Kleeberga, slip road, rondo Pamięci Męczeństwa Kresowian, Szosa Ełcka,
    # city limit at 772066, Szosa Knyszyńska). Shares x = 772875 with bialystok-kleeberga (ADR 0206) and
    # x = 770827 with dk65-01 (ADR 0205). Two powiaty: Białystok 2061 + powiat białostocki 2002.
    "bialystok-knyszynska": Region(
        id="bialystok-knyszynska",
        title="Białystok — Kleeberga / rondo Pamięci Męczeństwa Kresowian / Szosa Ełcka → Szosa Knyszyńska (granica miasta)",
        candidate="F_dk65_corridor",
        bbox=(770827.0, 595199.0, 772875.0, 597247.0),
        origin=(771851.0, 596223.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (ADR 0208, owner D64; tile = lattice (-3,0) of the ADR 0203 plan)",
    ),
    # ADR 0204 (owner D64): Knyszyn. Two tiles of the 2048 m lattice reserved by ADR 0203 (x = 776971 + 2048*i,
    # y = 595199 + 2048*j). `knyszyn` (i = -8, j = 8): the town - Rynek, DW671 Tykocka/Bialostocka, the DK65/DW671
    # roundabout (37 m inside the west edge). `knyszyn-s` (i = -8, j = 7): DK65 inlet from the corridor seam
    # (x = 762635) and the expressway construction zone (roundabout under construction at 762502, 609913).
    # Powiat moniecki 2008; the SE corner of knyszyn-s lies in powiat 2002 (see ADR 0204).
    "knyszyn": Region(
        id="knyszyn",
        title="Knyszyn — miasto: Rynek, DW671, rondo DK65/DW671",
        candidate="K_knyszyn",
        bbox=(760587.0, 611583.0, 762635.0, 613631.0),
        origin=(761611.0, 612607.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0204, owner D64; tile = lattice (-8,8) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Jaskrzanka (2.4 km) and the Zalew Miejski ponds
    ),
    "knyszyn-s": Region(
        id="knyszyn-s",
        title="Knyszyn — wlot DK65 od Białegostoku i strefa budowy ekspresówki",
        candidate="K_knyszyn_s",
        bbox=(760587.0, 609535.0, 762635.0, 611583.0),
        origin=(761611.0, 610559.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0204, owner D64; tile = lattice (-8,7) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Jaskrzanka under the DK65 bridge and ponds (BDOT 87 500 m²)
    ),
    # ADR 0209 (owner D64): west part of Knyszyn, lattice (-9,8) (shares its east edge x = 760587 with `knyszyn`, 37 m
    # west of the DK65/DW671 roundabout). DK65 outlet towards Monki, DW671 towards Tykocin, west streets of the town.
    # 100 % powiat moniecki 2008 (OSM admin relations: gmina Knyszyn 97.6 %, gmina Krypno 2.4 %).
    "knyszyn-w": Region(
        id="knyszyn-w",
        title="Knyszyn — zachód: wylot DK65 na Mońki, DW671 na Tykocin",
        candidate="K_knyszyn_w",
        bbox=(758539.0, 611583.0, 760587.0, 613631.0),
        origin=(759563.0, 612607.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0209, owner D64; tile = lattice (-9,8) of the ADR 0203 plan)",
    ),
    # ADR 0212 (owner D64): lattice (-9,9), north of `knyszyn-w` (shared edge y = 613631): DK65 further towards Monki
    # through the fields NW of Knyszyn. Powiat moniecki 2008. NMT survey year pinned to 2022 (sources.authored.json)
    # like knyszyn-w, so the terrain of the shared edge comes from the same sheets.
    "dk65-monki-01": Region(
        id="dk65-monki-01",
        title="DK65 w stronę Moniek 01 — pola na północny zachód od Knyszyna",
        candidate="K_knyszyn_w",
        bbox=(758539.0, 613631.0, 760587.0, 615679.0),
        origin=(759563.0, 614655.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0212, owner D64; tile = lattice (-9,9) of the ADR 0203 plan)",
    ),
    # ADR 0212: lattice (-9,7), south of `knyszyn-w` (y = 611583) and west of `knyszyn-s` (x = 760587): DW671 Tykocka
    # from Knyszyn towards Tykocin. Powiat moniecki 2008. NMT pinned to 2022 like both neighbours.
    "dw671-tykocin-01": Region(
        id="dw671-tykocin-01",
        title="DW671 w stronę Tykocina 01 — na południowy zachód od Knyszyna",
        candidate="K_knyszyn_w",
        bbox=(758539.0, 609535.0, 760587.0, 611583.0),
        origin=(759563.0, 610559.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0212, owner D64; tile = lattice (-9,7) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: fish ponds SW of Knyszyn (BDOT 0.83 km²) and the Jaskrzanka
        rail=True,          # ADR 0217: line 38 + the DW671 level crossing (first and only region with the stage)
    ),
    # ADR 0207 (owner D64): DK65 corridor tile, lattice (-4,1) of the ADR 0203 plan, route variant A km 9.39-11.80. Powiat 2002.
    "dk65-02": Region(
        id="dk65-02",
        title="DK65 korytarz 02 — Szosa Knyszyńska / Ełcka przez Fasty (południe), most km 10,85 (gm. Dobrzyniewo Duże)",
        candidate="F_dk65_corridor",
        bbox=(768779.0, 597247.0, 770827.0, 599295.0),
        origin=(769803.0, 598271.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0207, owner D64; tile = lattice (-4,1) of the ADR 0203 plan)",
        water=True,      # ADR 0210: Supraśl + Biała under the DK65 bridge (km 10.85)
        rail=True,       # ADR 0223: railway line 38 (OSM relation 2316318) + level crossings, sources OSM API 0.6
    ),
    # ADR 0207 (owner D64): DK65 corridor tile, lattice (-5,1) of the ADR 0203 plan, route variant A km 11.80-12.28. Powiat 2002.
    "dk65-03": Region(
        id="dk65-03",
        title="DK65 korytarz 03 — Ełcka na północ od Fast (gm. Dobrzyniewo Duże)",
        candidate="F_dk65_corridor",
        bbox=(766731.0, 597247.0, 768779.0, 599295.0),
        origin=(767755.0, 598271.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0207, owner D64; tile = lattice (-5,1) of the ADR 0203 plan)",
        water=True,      # ADR 0213: the Supraśl continues west of the dk65-02 confluence (level continuous at the seam)
        rail=True,       # ADR 0223: railway line 38 (OSM relation 2316318) + level crossings, sources OSM API 0.6
    ),
    # ADR 0207 (owner D64): DK65 corridor tile, lattice (-5,2) of the ADR 0203 plan, route variant A km 12.28-14.36. Powiat 2002.
    "dk65-04": Region(
        id="dk65-04",
        title="DK65 korytarz 04 — Ełcka przez Fasty (północ): Białostocka/Kościelna, Szkolna (gm. Dobrzyniewo Duże)",
        candidate="F_dk65_corridor",
        bbox=(766731.0, 599295.0, 768779.0, 601343.0),
        origin=(767755.0, 600319.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0207, owner D64; tile = lattice (-5,2) of the ADR 0203 plan)",
        rail=True,       # ADR 0223: railway line 38 (OSM relation 2316318) + level crossings, sources OSM API 0.6
    ),
    # ADR 0207 (owner D64): DK65 corridor tile, lattice (-5,3) of the ADR 0203 plan, route variant A km 14.36-16.56. Powiat 2002.
    "dk65-05": Region(
        id="dk65-05",
        title="DK65 korytarz 05 — Ełcka/Studzienna przez Dobrzyniewo Duże (gm. Dobrzyniewo Duże)",
        candidate="F_dk65_corridor",
        bbox=(766731.0, 601343.0, 768779.0, 603391.0),
        origin=(767755.0, 602367.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0207, owner D64; tile = lattice (-5,3) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-5,4) of the ADR 0203 plan, route variant A km 16.56-18.26
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2002.
    "dk65-06": Region(
        id="dk65-06",
        title="DK65 korytarz 06 — stara DK65, km 16,6–18,3",
        candidate="F_dk65_corridor",
        bbox=(766731.0, 603391.0, 768779.0, 605439.0),
        origin=(767755.0, 604415.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-5,4) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-6,4) of the ADR 0203 plan, route variant A km 18.26-19.13
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2002.
    "dk65-07": Region(
        id="dk65-07",
        title="DK65 korytarz 07 — stara DK65, km 18,3–19,1",
        candidate="F_dk65_corridor",
        bbox=(764683.0, 603391.0, 766731.0, 605439.0),
        origin=(765707.0, 604415.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-6,4) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-6,5) of the ADR 0203 plan, route variant A km 19.13-21.49
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2002.
    "dk65-08": Region(
        id="dk65-08",
        title="DK65 korytarz 08 — stara DK65, km 19,1–21,5",
        candidate="F_dk65_corridor",
        bbox=(764683.0, 605439.0, 766731.0, 607487.0),
        origin=(765707.0, 606463.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-6,5) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-7,5) of the ADR 0203 plan, route variant A km 21.49-21.84
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2002.
    "dk65-09": Region(
        id="dk65-09",
        title="DK65 korytarz 09 — stara DK65, km 21,5–21,8",
        candidate="F_dk65_corridor",
        bbox=(762635.0, 605439.0, 764683.0, 607487.0),
        origin=(763659.0, 606463.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-7,5) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-7,6) of the ADR 0203 plan, route variant A km 21.84-24.45
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2002: land cover 62 % 2002 / 32 % 2008;
    # the route crosses into powiat 2008 at km 23.67 (one teryt per region - see ADR 0214).
    "dk65-10": Region(
        id="dk65-10",
        title="DK65 korytarz 10 — stara DK65, km 21,8–24,4",
        candidate="F_dk65_corridor",
        bbox=(762635.0, 607487.0, 764683.0, 609535.0),
        origin=(763659.0, 608511.0),
        teryt_powiat="2002",
        teryt_powiat_extra=("2008",),      # ADR 0208 mechanism: the route crosses into powiat moniecki at km 23.67
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-7,6) of the ADR 0203 plan)",
    ),
    # ADR 0214 (owner D64/D65): DK65 corridor tile, lattice (-7,7) of the ADR 0203 plan, route variant A km 24.45-24.83
    # (old DK65, D65 p.4: no diversion, expressway sites beside the road). Powiat 2008: BDOT10k land cover 75 % 2008 / 25 % 2002,
    # the route of the tile lies in powiat moniecki (admin crossings km 23.67 / 25.22 of the plan).
    "dk65-11": Region(
        id="dk65-11",
        title="DK65 korytarz 11 — stara DK65, km 24,4–24,8",
        candidate="F_dk65_corridor",
        bbox=(762635.0, 609535.0, 764683.0, 611583.0),
        origin=(763659.0, 610559.0),
        teryt_powiat="2008",
        teryt_powiat_extra=("2002",),      # ADR 0208 mechanism: 25 % of the tile is powiat białostocki
        status="WORKING_ASSUMPTION (ADR 0214, owner D64/D65; tile = lattice (-7,7) of the ADR 0203 plan)",
    ),
    # ADR 0206 (owner D64): second Białystok tile on the truck route to Knyszyn, lattice i = -2, j = 0 (shares its
    # east edge x = 774923 with bialystok-maczka). DK8/DK65: west end of Gen. Maczka, Gen. Kleeberga with the
    # interchange towards rondo Pamięci Męczeństwa Kresowian (km 3.58-5.80 of route variant A, ADR 0203 plan).
    "bialystok-kleeberga": Region(
        id="bialystok-kleeberga",
        title="Białystok — DK8/DK65 Gen. Maczka (zachód) i Gen. Kleeberga, kafel -2,0 w stronę Knyszyna",
        candidate="E_dk65_kleeberga",
        bbox=(772875.0, 595199.0, 774923.0, 597247.0),
        origin=(773899.0, 596223.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0206, tile id/bbox reserved by the ADR 0203 plan, lattice -2,0)",
    ),
    # ADR 0231 (owner D63/D64): next ring past Knyszyn, ROUGH DEFINITION ONLY (not ingested, not built). Tiles of the
    # 2048 m lattice of ADR 0203 that DK65 (towards Monki, from the west edge of dk65-monki-01), DW671 (towards Tykocin,
    # from the south edge of dw671-tykocin-01) and DW671 north of Knyszyn (towards Jasionowka, from the north edge of
    # knyszyn) pass through, in driving order. Generated by tools/worldgen/qa/ring_0231_plan.py --print-regions from the
    # OSM extract in git (Data/Plans/ring-0231/); powiat = largest area share of the tile in OSM admin_level=6
    # relations, a second powiat from 5 % (WORKING_VALUE). Corner tiles with < 0.5 km of road (dk65-monki-03/-05,
    # monki-e, dw671-tykocin-02) exist only to keep the road continuous across lattice seams.
    "dk65-monki-02": Region(
        id="dk65-monki-02",
        title="DK65 w stronę Moniek 02 — km 0,0–2,1 za dk65-monki-01, most na Nareśli",
        candidate="M_dk65_monki",
        bbox=(756491.0, 613631.0, 758539.0, 615679.0),
        origin=(757515.0, 614655.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-10,9) of the ADR 0203 plan)",
    ),
    "dk65-monki-03": Region(
        id="dk65-monki-03",
        title="DK65 w stronę Moniek 03 — narożnik kafla, km 2,1–2,5 (w kaflu Czechowizna)",
        candidate="M_dk65_monki",
        bbox=(756491.0, 615679.0, 758539.0, 617727.0),
        origin=(757515.0, 616703.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-10,10) of the ADR 0203 plan)",
    ),
    "dk65-monki-04": Region(
        id="dk65-monki-04",
        title="DK65 w stronę Moniek 04 — km 2,5–5,4 (w kaflu linia kolejowa)",
        candidate="M_dk65_monki",
        bbox=(754443.0, 615679.0, 756491.0, 617727.0),
        origin=(755467.0, 616703.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-11,10) of the ADR 0203 plan)",
    ),
    "dk65-monki-05": Region(
        id="dk65-monki-05",
        title="DK65 w stronę Moniek 05 — narożnik kafla, km 5,4–5,5 (w kaflu Konopczyn, Przytulanka)",
        candidate="M_dk65_monki",
        bbox=(754443.0, 617727.0, 756491.0, 619775.0),
        origin=(755467.0, 618751.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-11,11) of the ADR 0203 plan)",
    ),
    "dk65-monki-06": Region(
        id="dk65-monki-06",
        title="DK65 w stronę Moniek 06 — km 5,5–7,6 (w kaflu Magnusze)",
        candidate="M_dk65_monki",
        bbox=(752395.0, 617727.0, 754443.0, 619775.0),
        origin=(753419.0, 618751.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-12,11) of the ADR 0203 plan)",
    ),
    "dk65-monki-07": Region(
        id="dk65-monki-07",
        title="DK65 w stronę Moniek 07 — km 7,6–9,9, wjazd do Moniek (Białostocka; w kaflu Ciesze)",
        candidate="M_dk65_monki",
        bbox=(752395.0, 619775.0, 754443.0, 621823.0),
        origin=(753419.0, 620799.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-12,12) of the ADR 0203 plan)",
    ),
    "monki-e": Region(
        id="monki-e",
        title="Mońki wschód — DK65 Białostocka, narożnik kafla km 9,9–10,2 (w kaflu Świerzbienie)",
        candidate="M_dk65_monki",
        bbox=(752395.0, 621823.0, 754443.0, 623871.0),
        origin=(753419.0, 622847.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-12,13) of the ADR 0203 plan)",
    ),
    "monki": Region(
        id="monki",
        title="Mońki — DK65 Białostocka/Ełcka przez miasto, przejazd kolejowy, km 10,2–12,9",
        candidate="M_dk65_monki",
        bbox=(750347.0, 621823.0, 752395.0, 623871.0),
        origin=(751371.0, 622847.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-13,13) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-02": Region(
        id="dw671-tykocin-02",
        title="DW671 w stronę Tykocina 02 — narożnik kafla (0,1 km), linia kolejowa",
        candidate="T_dw671_tykocin",
        bbox=(758539.0, 607487.0, 760587.0, 609535.0),
        origin=(759563.0, 608511.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-9,6) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Jaskrzanka (2.1 km) and ponds
    ),
    "dw671-tykocin-03": Region(
        id="dw671-tykocin-03",
        title="DW671 w stronę Tykocina 03 — km 0,1–2,3 (w kaflu Krypno Kościelne, Krypno Wielkie)",
        candidate="T_dw671_tykocin",
        bbox=(756491.0, 607487.0, 758539.0, 609535.0),
        origin=(757515.0, 608511.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-10,6) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-04": Region(
        id="dw671-tykocin-04",
        title="DW671 w stronę Tykocina 04 — km 2,3–4,2",
        candidate="T_dw671_tykocin",
        bbox=(756491.0, 605439.0, 758539.0, 607487.0),
        origin=(757515.0, 606463.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-10,5) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-05": Region(
        id="dw671-tykocin-05",
        title="DW671 w stronę Tykocina 05 — km 4,2–4,9",
        candidate="T_dw671_tykocin",
        bbox=(754443.0, 605439.0, 756491.0, 607487.0),
        origin=(755467.0, 606463.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-11,5) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-06": Region(
        id="dw671-tykocin-06",
        title="DW671 w stronę Tykocina 06 — km 4,9–7,0 (w kaflu Zygmunty)",
        candidate="T_dw671_tykocin",
        bbox=(754443.0, 603391.0, 756491.0, 605439.0),
        origin=(755467.0, 604415.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-11,4) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-07": Region(
        id="dw671-tykocin-07",
        title="DW671 w stronę Tykocina 07 — km 7,0–8,0 (w kaflu Morusy)",
        candidate="T_dw671_tykocin",
        bbox=(752395.0, 603391.0, 754443.0, 605439.0),
        origin=(753419.0, 604415.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-12,4) of the ADR 0203 plan)",
    ),
    "dw671-tykocin-08": Region(
        id="dw671-tykocin-08",
        title="DW671 w stronę Tykocina 08 — km 8,0–9,7",
        candidate="T_dw671_tykocin",
        bbox=(752395.0, 601343.0, 754443.0, 603391.0),
        origin=(753419.0, 602367.0),
        teryt_powiat="2008",
        teryt_powiat_extra=('2002',),
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-12,3) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Stara Narew oxbows and ponds (BDOT 32 900 m²), canals
    ),
    "dw671-tykocin-09": Region(
        id="dw671-tykocin-09",
        title="DW671 w stronę Tykocina 09 — km 9,7–10,8 (w kaflu Tatary)",
        candidate="T_dw671_tykocin",
        bbox=(750347.0, 601343.0, 752395.0, 603391.0),
        origin=(751371.0, 602367.0),
        teryt_powiat="2002",
        teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-13,3) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Nereśl (BDOT 24 400 m², 2.8 km axis) flowing to the Narew in tykocin (level continuous at the seam)
    ),
    "tykocin": Region(
        id="tykocin",
        title="Tykocin — DW671 przez miasto i most na Narwi, km 10,8–13,3",
        candidate="T_dw671_tykocin",
        bbox=(750347.0, 599295.0, 752395.0, 601343.0),
        origin=(751371.0, 600319.0),
        teryt_powiat="2002",
        # PRG: 3.95 % of the tile bbox lies in powiat 2008 (west bank of the Narew; powiaty.powiat_shares, world2-finish
        # 2026-11-17) - its BDOT10k / LoD1/LoD2 are read too (ADR 0208), as for dw671-tykocin-08/-09
        teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-13,2) of the ADR 0203 plan)",
        water=True,      # water-tykocin-s24: the Narew + oxbows under the DW671 bridge (ul. Puchalskiego), Nereśl
        # ADR 0321: the Narew on Commons Tykocin_Most_drogowy_03 reads blue-grey (sRGB ~98/115/121 at a low angle), not
        # the brown-olive humic Supraśl the default body was tuned on - cooler, slightly clearer body (WORKING_VALUE)
        # ADR 0324: the Narew at Tykocin is ~48 m wide between low banks (reed belt 2 m, meadows): from the bridge
        # deck and the promenade the sheet mirrors the sky down to a few degrees above the far shore (Commons 03 / 05:
        # pale blue-grey water right under the spans) - the default far-bank horizon 0.10 (narrow wooded Supraśl)
        # turned most of the visible reach into the dark bank tint (WORKING_VALUE)
        water_material=(("color", (0.095, 0.118, 0.128)), ("shallow", (0.120, 0.135, 0.115)),
                        ("bank_horizon", 0.04), ("reflect", 0.92)),
    ),
    "dw671-jasionowka-01": Region(
        id="dw671-jasionowka-01",
        title="DW671 w stronę Jasionówki 01 — Grodzieńska na północ od Knyszyna, km 0,0–2,4",
        candidate="J_dw671_jasionowka",
        bbox=(760587.0, 613631.0, 762635.0, 615679.0),
        origin=(761611.0, 614655.0),
        teryt_powiat="2008",
        status="WORKING_ASSUMPTION (ADR 0231, owner D63/D64; tile = lattice (-8,9) of the ADR 0203 plan)",
    ),
    # ADR 0278 (owner D63 "drivable first"): map plan after d67-full + the ring of ADR 0231, ROUGH DEFINITION ONLY (not
    # ingested, not built) of its first 3 tiles on the 2048 m lattice of ADR 0203. Generated by
    # tools/worldgen/qa/map_plan_0278.py --print-regions from the OSM API 0.6 extract in git (Data/Plans/map-plan-0278/);
    # powiat = largest area share of the tile in the PRG powiaty (Data/Admin/powiaty_prg.geojson); every other powiat
    # the tile overlaps goes to teryt_powiat_extra (ADR 0219, tools/worldgen/powiaty.py).
    # bialystok-porosly + dk8-s8-jeroniki: DK8 Kleeberga from bialystok-knyszynska to the S8 junction at the S edge of
    # dk65-01 (loop S8 - Kleeberga - Szosa Knyszynska); bialystok-dojlidy-gorne: Kuronia from Dojlidy to DK19 south.
    "bialystok-porosly": Region(
        id="bialystok-porosly",
        title="Białystok — DK8 Kleeberga na południe od ronda Kresowian w stronę S8, strefa przemysłowa (Porosły)",
        candidate="P_s8_zachod",
        bbox=(770827.0, 593151.0, 772875.0, 595199.0),
        origin=(771851.0, 594175.0),
        teryt_powiat="2002",
        teryt_powiat_extra=("2061",),
        status="WORKING_ASSUMPTION (ADR 0278, owner D63; tile = lattice (-3,-1) of the ADR 0203 plan)",
    ),
    "dk8-s8-jeroniki": Region(
        id="dk8-s8-jeroniki",
        title="DK8 → S8 — węzeł na południe od dk65-01, łącznik ekspresówki z Kleeberga (Jeroniki, Sienkiewicze)",
        candidate="P_s8_zachod",
        bbox=(768779.0, 593151.0, 770827.0, 595199.0),
        origin=(769803.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0278, owner D63; tile = lattice (-4,-1) of the ADR 0203 plan)",
    ),
    # ADR 0278 tiles 5-7 (owner D81: truck route C <-> Dojlidy over DK19 Andersa - Sosabowskiego - Piastowska -
    # pl. Antonowicza - Branickiego - rondo Meyera - Ciolkowskiego). Generated by tools/worldgen/qa/dk19_tiles_0278.py
    # --print-regions from the plan json (docs/reports/map/map_plan_0278.json).
    "bialystok-wygoda": Region(
        id="bialystok-wygoda",
        title="Białystok — DK19/DK65 Andersa na wschód od C, narożnik trasy C ↔ Dojlidy (Wygoda)",
        candidate="P_g10_c_dojlidy",
        bbox=(779019.0, 595199.0, 781067.0, 597247.0),
        origin=(780043.0, 596223.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0278, owner D81; tile = lattice (1,0) of the ADR 0203 plan)",
    ),
    "bialystok-bojary": Region(
        id="bialystok-bojary",
        title="Białystok — DK19 Andersa, Sosabowskiego i Piastowska (Bojary)",
        candidate="P_g10_c_dojlidy",
        bbox=(779019.0, 593151.0, 781067.0, 595199.0),
        origin=(780043.0, 594175.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0278, owner D81; tile = lattice (1,-1) of the ADR 0203 plan)",
    ),
    "bialystok-mickiewicza": Region(
        id="bialystok-mickiewicza",
        title="Białystok — DK19 Piastowska, pl. Antonowicza, Branickiego, rondo Meyera, Ciołkowskiego DW678 (Mickiewicza)",
        candidate="P_g10_c_dojlidy",
        bbox=(779019.0, 591103.0, 781067.0, 593151.0),
        origin=(780043.0, 592127.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0278, owner D81; tile = lattice (1,-2) of the ADR 0203 plan)",
    ),
    "bialystok-krywlany": Region(
        id="bialystok-krywlany",
        title="Białystok — Ciołkowskiego DW678, rondo Wünschego i Dywizjonu 303 przy lotnisku Krywlany, zachodni sąsiad Dojlid (Krywlany)",
        candidate="P_g10_c_dojlidy",
        bbox=(776971.0, 589055.0, 779019.0, 591103.0),
        origin=(777995.0, 590079.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (ADR 0278 tile 4, owner D81/D93; tile = lattice (0,-3) of the ADR 0203 plan)",
    ),
    # Etap 1 (2026-11-30): DW669 + wlot DW678, cztery komórki siatki ADR 0203.
    "dk65-grajewo-01": Region(
        id="dk65-grajewo-01", title="DK65 Mońki – Grajewo, odcinek 01", candidate="M_dk65_grajewo",
        bbox=(748299, 621823, 750347, 623871), origin=(749323, 622847),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-14,13), powiaty: PRG)",
    ),
    "dk65-grajewo-02": Region(
        id="dk65-grajewo-02", title="DK65 Mońki – Grajewo, odcinek 02", candidate="M_dk65_grajewo",
        bbox=(748299, 623871, 750347, 625919), origin=(749323, 624895),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-14,14), powiaty: PRG)",
    ),
    "dk65-grajewo-03": Region(
        id="dk65-grajewo-03", title="DK65 Mońki – Grajewo, odcinek 03", candidate="M_dk65_grajewo",
        bbox=(746251, 623871, 748299, 625919), origin=(747275, 624895),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-15,14), powiaty: PRG)",
    ),
    "dk65-grajewo-04": Region(
        id="dk65-grajewo-04", title="DK65 Mońki – Grajewo, odcinek 04", candidate="M_dk65_grajewo",
        bbox=(746251, 625919, 748299, 627967), origin=(747275, 626943),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-15,15), powiaty: PRG)",
    ),
    "dk65-grajewo-05": Region(
        id="dk65-grajewo-05", title="DK65 Mońki – Grajewo, odcinek 05", candidate="M_dk65_grajewo",
        bbox=(744203, 625919, 746251, 627967), origin=(745227, 626943),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-16,15), powiaty: PRG)",
    ),
    "dk65-grajewo-06": Region(
        id="dk65-grajewo-06", title="DK65 Mońki – Grajewo, odcinek 06", candidate="M_dk65_grajewo",
        bbox=(744203, 627967, 746251, 630015), origin=(745227, 628991),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-16,16), powiaty: PRG)",
    ),
    "dk65-grajewo-07": Region(
        id="dk65-grajewo-07", title="DK65 Mońki – Grajewo, odcinek 07", candidate="M_dk65_grajewo",
        bbox=(742155, 627967, 744203, 630015), origin=(743179, 628991),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-17,16), powiaty: PRG)",
        rail=True,
    ),
    "dk65-grajewo-08": Region(
        id="dk65-grajewo-08", title="DK65 Mońki – Grajewo, odcinek 08", candidate="M_dk65_grajewo",
        bbox=(740107, 627967, 742155, 630015), origin=(741131, 628991),
        teryt_powiat="2008", teryt_powiat_extra=('2004',),
        status="WORKING_ASSUMPTION (etap 3, komórka (-18,16), powiaty: PRG)",
        rail=True,
    ),
    "dk65-grajewo-09": Region(
        id="dk65-grajewo-09", title="DK65 Mońki – Grajewo, odcinek 09", candidate="M_dk65_grajewo",
        bbox=(740107, 630015, 742155, 632063), origin=(741131, 631039),
        teryt_powiat="2008", teryt_powiat_extra=('2004',),
        status="WORKING_ASSUMPTION (etap 3, komórka (-18,17), powiaty: PRG)",
        water=True,      # Biebrza below the authored DK65 and Osowiec railway spans.
    ),
    "dk65-grajewo-10": Region(
        id="dk65-grajewo-10", title="DK65 Mońki – Grajewo, odcinek 10", candidate="M_dk65_grajewo",
        bbox=(738059, 630015, 740107, 632063), origin=(739083, 631039),
        teryt_powiat="2004", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (etap 3, komórka (-19,17), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-11": Region(
        id="dk65-grajewo-11", title="DK65 Mońki – Grajewo, odcinek 11", candidate="M_dk65_grajewo",
        bbox=(738059, 632063, 740107, 634111), origin=(739083, 633087),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-19,18), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-12": Region(
        id="dk65-grajewo-12", title="DK65 Mońki – Grajewo, odcinek 12", candidate="M_dk65_grajewo",
        bbox=(736011, 632063, 738059, 634111), origin=(737035, 633087),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-20,18), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-13": Region(
        id="dk65-grajewo-13", title="DK65 Mońki – Grajewo, odcinek 13", candidate="M_dk65_grajewo",
        bbox=(736011, 634111, 738059, 636159), origin=(737035, 635135),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-20,19), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-14": Region(
        id="dk65-grajewo-14", title="DK65 Mońki – Grajewo, odcinek 14", candidate="M_dk65_grajewo",
        bbox=(733963, 634111, 736011, 636159), origin=(734987, 635135),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-21,19), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-15": Region(
        id="dk65-grajewo-15", title="DK65 Mońki – Grajewo, odcinek 15", candidate="M_dk65_grajewo",
        bbox=(733963, 636159, 736011, 638207), origin=(734987, 637183),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-21,20), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-16": Region(
        id="dk65-grajewo-16", title="DK65 Mońki – Grajewo, odcinek 16", candidate="M_dk65_grajewo",
        bbox=(733963, 638207, 736011, 640255), origin=(734987, 639231),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-21,21), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-17": Region(
        id="dk65-grajewo-17", title="DK65 Mońki – Grajewo, odcinek 17", candidate="M_dk65_grajewo",
        bbox=(731915, 638207, 733963, 640255), origin=(732939, 639231),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-22,21), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-18": Region(
        id="dk65-grajewo-18", title="DK65 Mońki – Grajewo, odcinek 18", candidate="M_dk65_grajewo",
        bbox=(731915, 640255, 733963, 642303), origin=(732939, 641279),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-22,22), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-19": Region(
        id="dk65-grajewo-19", title="DK65 Mońki – Grajewo, odcinek 19", candidate="M_dk65_grajewo",
        bbox=(731915, 642303, 733963, 644351), origin=(732939, 643327),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-22,23), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-20": Region(
        id="dk65-grajewo-20", title="DK65 Mońki – Grajewo, odcinek 20", candidate="M_dk65_grajewo",
        bbox=(729867, 642303, 731915, 644351), origin=(730891, 643327),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-23,23), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-21": Region(
        id="dk65-grajewo-21", title="DK65 Mońki – Grajewo, odcinek 21", candidate="M_dk65_grajewo",
        bbox=(729867, 644351, 731915, 646399), origin=(730891, 645375),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-23,24), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-22": Region(
        id="dk65-grajewo-22", title="DK65 Mońki – Grajewo, odcinek 22", candidate="M_dk65_grajewo",
        bbox=(729867, 646399, 731915, 648447), origin=(730891, 647423),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-23,25), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dk65-grajewo-23": Region(
        id="dk65-grajewo-23", title="DK65 Mońki – Grajewo, odcinek 23", candidate="M_dk65_grajewo",
        bbox=(727819, 646399, 729867, 648447), origin=(728843, 647423),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 3, komórka (-24,25), powiaty: UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG)",
    ),
    "dw676-suprasl-01": Region(
        id="dw676-suprasl-01", title="DW676 — Wygoda → Supraśl, odcinek 1", candidate="DW676_etap4",
        bbox=(779019, 597247, 781067, 599295), origin=(780043, 598271),
        teryt_powiat="2061", teryt_powiat_extra=('2002',),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (1,1))", water=False,
    ),
    "dw676-suprasl-02": Region(
        id="dw676-suprasl-02", title="DW676 — Wygoda → Supraśl, odcinek 2", candidate="DW676_etap4",
        bbox=(781067, 597247, 783115, 599295), origin=(782091, 598271),
        teryt_powiat="2002", teryt_powiat_extra=('2061',),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (2,1))", water=False,
    ),
    "dw676-suprasl-03": Region(
        id="dw676-suprasl-03", title="DW676 — Wygoda → Supraśl, odcinek 3", candidate="DW676_etap4",
        bbox=(783115, 597247, 785163, 599295), origin=(784139, 598271),
        teryt_powiat="2002", teryt_powiat_extra=('2061',),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (3,1))", water=False,
    ),
    "dw676-suprasl-04": Region(
        id="dw676-suprasl-04", title="DW676 — Wygoda → Supraśl, odcinek 4", candidate="DW676_etap4",
        bbox=(783115, 599295, 785163, 601343), origin=(784139, 600319),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (3,2))", water=False,
    ),
    "dw676-suprasl-05": Region(
        id="dw676-suprasl-05", title="DW676 — Wygoda → Supraśl, odcinek 5", candidate="DW676_etap4",
        bbox=(785163, 599295, 787211, 601343), origin=(786187, 600319),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (4,2))", water=False,
    ),
    "dw676-suprasl-06": Region(
        id="dw676-suprasl-06", title="DW676 — Wygoda → Supraśl, odcinek 6", candidate="DW676_etap4",
        bbox=(787211, 599295, 789259, 601343), origin=(788235, 600319),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (5,2))", water=False,
    ),
    "dw676-suprasl-07": Region(
        id="dw676-suprasl-07", title="DW676 — Wygoda → Supraśl, odcinek 7", candidate="DW676_etap4",
        bbox=(787211, 601343, 789259, 603391), origin=(788235, 602367),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (5,3))", water=False,
    ),
    "dw676-suprasl-08": Region(
        id="dw676-suprasl-08", title="DW676 — Wygoda → Supraśl, odcinek 8", candidate="DW676_etap4",
        bbox=(789259, 601343, 791307, 603391), origin=(790283, 602367),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 4, ADR 0203, komórka (6,3))", water=True,
    ),
    "dw669-bacieczki": Region(
        id="dw669-bacieczki",
        title="DW669 — Bacieczki, Narodowych Sił Zbrojnych",
        candidate="L_dw669_etap1",
        bbox=(772875.0, 593151.0, 774923.0, 595199.0),
        origin=(773899.0, 594175.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (decyzja właściciela 2026-11-30; etap 1; ADR 0203, komórka (-2,-1))",
    ),
    "dw669-starosielce": Region(
        id="dw669-starosielce",
        title="DW669 — Niepodległości, Starosielce",
        candidate="L_dw669_etap1",
        bbox=(772875.0, 591103.0, 774923.0, 593151.0),
        origin=(773899.0, 592127.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (decyzja właściciela 2026-11-30; etap 1; ADR 0203, komórka (-2,-2))",
    ),
    "dw669-paderewskiego": Region(
        id="dw669-paderewskiego",
        title="DW669 — Paderewskiego, narożnik korytarza",
        candidate="L_dw669_etap1",
        bbox=(772875.0, 589055.0, 774923.0, 591103.0),
        origin=(773899.0, 590079.0),
        teryt_powiat="2002",
        teryt_powiat_extra=('2061',),
        status="WORKING_ASSUMPTION (decyzja właściciela 2026-11-30; etap 1; ADR 0203, komórka (-2,-3))",
    ),
    "dw669-wiadukt": Region(
        id="dw669-wiadukt",
        title="DW669/DW678 — węzeł Wiadukt, w stronę Krywlan",
        candidate="L_dw669_etap1",
        bbox=(774923.0, 589055.0, 776971.0, 591103.0),
        origin=(775947.0, 590079.0),
        teryt_powiat="2061",
        teryt_powiat_extra=('2002',),
        status="WORKING_ASSUMPTION (decyzja właściciela 2026-11-30; etap 1; ADR 0203, komórka (-1,-3))",
    ),
    # ---- BEGIN ADR 0288 (owner D82/D63): loop S8 <-> DW671 <-> Tykocin, 15 tiles in driving order from dk65-01. ----
    # Generated by tools/worldgen/qa/s8_loop_plan.py --print-regions from the pinned pbf; ids = research pack
    # research/mistral-s8-loop-s23 (tiles.json). Built: s8-01..05; s8-06..12 + dw671-jezewo-01..03 = definition only
    # (s8-09..12, dw671-jezewo-* need osm_extract.BBOX_WGS84 west of 22.80 E - branch world2-s23 has it).
    "s8-01": Region(
        id="s8-01",
        title="S8 pętla 01 — węzeł Choroszcz, od szwu z dk65-01 na zachód (strefa przemysłowa przy Białymstoku)",
        candidate="L_s8_loop",
        bbox=(766731.0, 595199.0, 768779.0, 597247.0),
        origin=(767755.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-5,0) of the ADR 0203 plan, loop tile 1/15)",
    ),
    "s8-02": Region(
        id="s8-02",
        title="S8 pętla 02 — od węzła Choroszcz w stronę Złotorii",
        candidate="L_s8_loop",
        bbox=(764683.0, 595199.0, 766731.0, 597247.0),
        origin=(765707.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-6,0) of the ADR 0203 plan, loop tile 2/15)",
    ),
    "s8-03": Region(
        id="s8-03",
        title="S8 pętla 03 — węzeł Tykocin (Złotoria) i MOP Złotoria",
        candidate="L_s8_loop",
        bbox=(762635.0, 595199.0, 764683.0, 597247.0),
        origin=(763659.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-7,0) of the ADR 0203 plan, loop tile 3/15)",
    ),
    "s8-04": Region(
        id="s8-04",
        title="S8 pętla 04 — od węzła Tykocin w stronę Rzędzian (Babino)",
        candidate="L_s8_loop",
        bbox=(760587.0, 595199.0, 762635.0, 597247.0),
        origin=(761611.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-8,0) of the ADR 0203 plan, loop tile 4/15)",
    ),
    "s8-05": Region(
        id="s8-05",
        title="S8 pętla 05 — narożnik kafla, S8 skręca na południowy zachód",
        candidate="L_s8_loop",
        bbox=(758539.0, 595199.0, 760587.0, 597247.0),
        origin=(759563.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-9,0) of the ADR 0203 plan, loop tile 5/15)",
    ),
    "s8-06": Region(
        id="s8-06",
        title="S8 pętla 06 — S8 ku węzłowi Rzędziany",
        candidate="L_s8_loop",
        bbox=(758539.0, 593151.0, 760587.0, 595199.0),
        origin=(759563.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-9,-1) of the ADR 0203 plan, loop tile 6/15)",
    ),
    "s8-07": Region(
        id="s8-07",
        title="S8 pętla 07 — węzeł Rzędziany",
        candidate="L_s8_loop",
        bbox=(756491.0, 593151.0, 758539.0, 595199.0),
        origin=(757515.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-10,-1) of the ADR 0203 plan, loop tile 7/15)",
    ),
    "s8-08": Region(
        id="s8-08",
        title="S8 pętla 08 — od Rzędzian ku Jeżewu",
        candidate="L_s8_loop",
        bbox=(754443.0, 593151.0, 756491.0, 595199.0),
        origin=(755467.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-11,-1) of the ADR 0203 plan, loop tile 8/15)",
    ),
    "s8-09": Region(
        id="s8-09",
        title="S8 pętla 09 — MOP Radule",
        candidate="L_s8_loop",
        bbox=(752395.0, 593151.0, 754443.0, 595199.0),
        origin=(753419.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-12,-1) of the ADR 0203 plan, loop tile 9/15)",
    ),
    "s8-10": Region(
        id="s8-10",
        title="S8 pętla 10 — S8 ku węzłowi Jeżewo",
        candidate="L_s8_loop",
        bbox=(752395.0, 591103.0, 754443.0, 593151.0),
        origin=(753419.0, 592127.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-12,-2) of the ADR 0203 plan, loop tile 10/15)",
    ),
    "s8-11": Region(
        id="s8-11",
        title="S8 pętla 11 — węzeł Jeżewo, strona wschodnia (S8 + DW671)",
        candidate="L_s8_loop",
        bbox=(750347.0, 591103.0, 752395.0, 593151.0),
        origin=(751371.0, 592127.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-13,-2) of the ADR 0203 plan, loop tile 11/15)",
    ),
    "s8-12": Region(
        id="s8-12",
        title="S8 pętla 12 — węzeł Jeżewo (S8 / DK64 / DW671), Jeżewo Stare — zawrotka pętli na DW671",
        candidate="L_s8_loop",
        bbox=(748299.0, 591103.0, 750347.0, 593151.0),
        origin=(749323.0, 592127.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-14,-2) of the ADR 0203 plan, loop tile 12/15)",
    ),
    "dw671-jezewo-01": Region(
        id="dw671-jezewo-01",
        title="DW671 Jeżewo–Tykocin 01 — od węzła Jeżewo na północ",
        candidate="L_s8_loop",
        bbox=(750347.0, 593151.0, 752395.0, 595199.0),
        origin=(751371.0, 594175.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-13,-1) of the ADR 0203 plan, loop tile 13/15)",
    ),
    "dw671-jezewo-02": Region(
        id="dw671-jezewo-02",
        title="DW671 Jeżewo–Tykocin 02 — odcinek środkowy",
        candidate="L_s8_loop",
        bbox=(750347.0, 595199.0, 752395.0, 597247.0),
        origin=(751371.0, 596223.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-13,0) of the ADR 0203 plan, loop tile 14/15)",
    ),
    "dw671-jezewo-03": Region(
        id="dw671-jezewo-03",
        title="DW671 Jeżewo–Tykocin 03 — do szwu z kaflem tykocin (pierścień ADR 0231)",
        candidate="L_s8_loop",
        bbox=(750347.0, 597247.0, 752395.0, 599295.0),
        origin=(751371.0, 598271.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (ADR 0288, owner D82/D63; tile = lattice (-13,1) of the ADR 0203 plan, loop tile 15/15)",
    ),
    # ---- END ADR 0288 ----
    # ---- BEGIN s8-north-s24 (owner D93 p.4, D95 p.4, D63): DK8 north out of Bialystok -> Wasilkow -> Korycin, 4 tiles
    # in driving order from bialystok-industrial-c (north seam). Generated by tools/worldgen/qa/dk8_north_plan.py
    # --print-regions from the pinned pbf (S8 ends at Bialystok Zachod; the S19 north of dk65-02 is highway=construction).
    "dk8-wasilkow-01": Region(
        id="dk8-wasilkow-01",
        title="DK8/DK19 Al. Tysiąclecia Państwa Polskiego na północ od kafla C, wylot z Białegostoku (Wysoki Stoczek, Dziesięciny)",
        candidate="P_dk8_wasilkow",
        bbox=(776971.0, 597247.0, 779019.0, 599295.0),
        origin=(777995.0, 598271.0),
        teryt_powiat="2002",
        teryt_powiat_extra=("2061",),
        status="WORKING_ASSUMPTION (s8-north-s24, owner D93/D95/D63; tile = lattice (0,1) of the ADR 0203 plan)",
    ),
    "dk8-wasilkow-02": Region(
        id="dk8-wasilkow-02",
        title="DK8/DK19 Białostocka — Wasilków południe, węzeł Jurowiecka / Wasilkowska",
        candidate="P_dk8_wasilkow",
        bbox=(776971.0, 599295.0, 779019.0, 601343.0),
        origin=(777995.0, 600319.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (s8-north-s24, owner D93/D95/D63; tile = lattice (0,2) of the ADR 0203 plan)",
    ),
    "dk8-wasilkow-03": Region(
        id="dk8-wasilkow-03",
        title="Węzeł Wasilków — rozdział DK8 (Korycin, Augustów) i DK19 (Sokółka)",
        candidate="P_dk8_wasilkow",
        bbox=(776971.0, 601343.0, 779019.0, 603391.0),
        origin=(777995.0, 602367.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (s8-north-s24, owner D93/D95/D63; tile = lattice (0,3) of the ADR 0203 plan)",
    ),
    "dk8-korycin-01": Region(
        id="dk8-korycin-01",
        title="DK8 za Wasilkowem w stronę Korycina — wyjazd na zachodni szew",
        candidate="P_dk8_wasilkow",
        bbox=(776971.0, 603391.0, 779019.0, 605439.0),
        origin=(777995.0, 604415.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (s8-north-s24, owner D93/D95/D63; tile = lattice (0,4) of the ADR 0203 plan)",
    ),
    # ---- END s8-north-s24 ----
    # DW678 etap 2
    "dw678-01": Region(
        id="dw678-01", title="DW678 — Krywlany → Łupianka Stara, odcinek 1", candidate="L_dw678_etap2",
        bbox=(774923.0, 587007.0, 776971.0, 589055.0), origin=(775947, 588031),
        teryt_powiat="2002", teryt_powiat_extra=('2061',),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-1,-4))",
    ),
    "dw678-02": Region(
        id="dw678-02", title="DW678 — Krywlany → Łupianka Stara, odcinek 2", candidate="L_dw678_etap2",
        bbox=(772875.0, 587007.0, 774923.0, 589055.0), origin=(773899, 588031),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-2,-4))",
    ),
    "dw678-03": Region(
        id="dw678-03", title="DW678 — Krywlany → Łupianka Stara, odcinek 3", candidate="L_dw678_etap2",
        bbox=(772875.0, 584959.0, 774923.0, 587007.0), origin=(773899, 585983),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-2,-5))",
    ),
    "dw678-04": Region(
        id="dw678-04", title="DW678 — Krywlany → Łupianka Stara, odcinek 4", candidate="L_dw678_etap2",
        bbox=(770827.0, 584959.0, 772875.0, 587007.0), origin=(771851, 585983),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-3,-5))",
    ),
    "dw678-05": Region(
        id="dw678-05", title="DW678 — Krywlany → Łupianka Stara, odcinek 5", candidate="L_dw678_etap2",
        bbox=(770827.0, 582911.0, 772875.0, 584959.0), origin=(771851, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-3,-6))",
    ),
    "dw678-06": Region(
        id="dw678-06", title="DW678 — Krywlany → Łupianka Stara, odcinek 6", candidate="L_dw678_etap2",
        bbox=(768779.0, 582911.0, 770827.0, 584959.0), origin=(769803, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-4,-6))",
    ),
    "dw678-07": Region(
        id="dw678-07", title="DW678 — Krywlany → Łupianka Stara, odcinek 7", candidate="L_dw678_etap2",
        bbox=(766731.0, 582911.0, 768779.0, 584959.0), origin=(767755, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-5,-6))",
    ),
    "dw678-08": Region(
        id="dw678-08", title="DW678 — Krywlany → Łupianka Stara, odcinek 8", candidate="L_dw678_etap2",
        bbox=(764683.0, 582911.0, 766731.0, 584959.0), origin=(765707, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-6,-6))",
    ),
    "dw678-09": Region(
        id="dw678-09", title="DW678 — Krywlany → Łupianka Stara, odcinek 9", candidate="L_dw678_etap2",
        bbox=(762635.0, 582911.0, 764683.0, 584959.0), origin=(763659, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-7,-6))",
    ),
    "dw678-10": Region(
        id="dw678-10", title="DW678 — Krywlany → Łupianka Stara, odcinek 10", candidate="L_dw678_etap2",
        bbox=(760587.0, 582911.0, 762635.0, 584959.0), origin=(761611, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-8,-6))",
    ),
    "dw678-11": Region(
        id="dw678-11", title="DW678 — Krywlany → Łupianka Stara, odcinek 11", candidate="L_dw678_etap2",
        bbox=(760587.0, 580863.0, 762635.0, 582911.0), origin=(761611, 581887),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-8,-7))",
    ),
    "dw678-12": Region(
        id="dw678-12", title="DW678 — Krywlany → Łupianka Stara, odcinek 12", candidate="L_dw678_etap2",
        bbox=(758539.0, 580863.0, 760587.0, 582911.0), origin=(759563, 581887),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-9,-7))",
    ),
    "dw678-13": Region(
        id="dw678-13", title="DW678 — Krywlany → Łupianka Stara, odcinek 13", candidate="L_dw678_etap2",
        bbox=(756491.0, 580863.0, 758539.0, 582911.0), origin=(757515, 581887),
        teryt_powiat="2002", teryt_powiat_extra=('2013',),
        status="WORKING_ASSUMPTION (etap 2, ADR 0203, komórka (-10,-7))",
    ),
    # Koniec DW678 etap 2
    "dk8-korycin-02": Region(
        id="dk8-korycin-02", title="DK8 — Katrynka → Korycin, odcinek 1", candidate="DK8_etap5",
        bbox=(774923, 603391, 776971, 605439), origin=(775947, 604415),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-1,4))", water=False,
    ),
    "dk8-korycin-03": Region(
        id="dk8-korycin-03", title="DK8 — Katrynka → Korycin, odcinek 2", candidate="DK8_etap5",
        bbox=(774923, 605439, 776971, 607487), origin=(775947, 606463),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-1,5))", water=False,
    ),
    "dk8-korycin-04": Region(
        id="dk8-korycin-04", title="DK8 — Katrynka → Korycin, odcinek 3", candidate="DK8_etap5",
        bbox=(774923, 607487, 776971, 609535), origin=(775947, 608511),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-1,6))", water=False,
    ),
    "dk8-korycin-05": Region(
        id="dk8-korycin-05", title="DK8 — Katrynka → Korycin, odcinek 4", candidate="DK8_etap5",
        bbox=(772875, 607487, 774923, 609535), origin=(773899, 608511),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,6))", water=False,
    ),
    "dk8-korycin-06": Region(
        id="dk8-korycin-06", title="DK8 — Katrynka → Korycin, odcinek 5", candidate="DK8_etap5",
        bbox=(772875, 609535, 774923, 611583), origin=(773899, 610559),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,7))", water=False,
    ),
    "dk8-korycin-07": Region(
        id="dk8-korycin-07", title="DK8 — Katrynka → Korycin, odcinek 6", candidate="DK8_etap5",
        bbox=(772875, 611583, 774923, 613631), origin=(773899, 612607),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,8))", water=False,
    ),
    "dk8-korycin-08": Region(
        id="dk8-korycin-08", title="DK8 — Katrynka → Korycin, odcinek 7", candidate="DK8_etap5",
        bbox=(772875, 613631, 774923, 615679), origin=(773899, 614655),
        teryt_powiat="2008", teryt_powiat_extra=('2002',),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,9))", water=False,
    ),
    "dk8-korycin-09": Region(
        id="dk8-korycin-09", title="DK8 — Katrynka → Korycin, odcinek 8", candidate="DK8_etap5",
        bbox=(772875, 615679, 774923, 617727), origin=(773899, 616703),
        teryt_powiat="2011", teryt_powiat_extra=('2002', '2008'),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,10))", water=False,
    ),
    "dk8-korycin-10": Region(
        id="dk8-korycin-10", title="DK8 — Katrynka → Korycin, odcinek 9", candidate="DK8_etap5",
        bbox=(770827, 615679, 772875, 617727), origin=(771851, 616703),
        teryt_powiat="2008", teryt_powiat_extra=('2011',),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-3,10))", water=True,
    ),
    "dk8-korycin-11": Region(
        id="dk8-korycin-11", title="DK8 — Katrynka → Korycin, odcinek 10", candidate="DK8_etap5",
        bbox=(770827, 617727, 772875, 619775), origin=(771851, 618751),
        teryt_powiat="2008", teryt_powiat_extra=('2011',),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-3,11))", water=False,
    ),
    "dk8-korycin-12": Region(
        id="dk8-korycin-12", title="DK8 — Katrynka → Korycin, odcinek 11", candidate="DK8_etap5",
        bbox=(772875, 617727, 774923, 619775), origin=(773899, 618751),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,11))", water=False,
    ),
    "dk8-korycin-13": Region(
        id="dk8-korycin-13", title="DK8 — Katrynka → Korycin, odcinek 12", candidate="DK8_etap5",
        bbox=(772875, 619775, 774923, 621823), origin=(773899, 620799),
        teryt_powiat="2011", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,12))", water=False,
    ),
    "dk8-korycin-14": Region(
        id="dk8-korycin-14", title="DK8 — Katrynka → Korycin, odcinek 13", candidate="DK8_etap5",
        bbox=(772875, 621823, 774923, 623871), origin=(773899, 622847),
        teryt_powiat="2011", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,13))", water=True,
    ),
    "dk8-korycin-15": Region(
        id="dk8-korycin-15", title="DK8 — Katrynka → Korycin, odcinek 14", candidate="DK8_etap5",
        bbox=(772875, 623871, 774923, 625919), origin=(773899, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-2,14))", water=False,
    ),
    "dk8-korycin-16": Region(
        id="dk8-korycin-16", title="DK8 — Katrynka → Korycin, odcinek 15", candidate="DK8_etap5",
        bbox=(770827, 623871, 772875, 625919), origin=(771851, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-3,14))", water=False,
    ),
    "dk8-korycin-17": Region(
        id="dk8-korycin-17", title="DK8 — Katrynka → Korycin, odcinek 16", candidate="DK8_etap5",
        bbox=(770827, 625919, 772875, 627967), origin=(771851, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-3,15))", water=False,
    ),
    "dk8-korycin-18": Region(
        id="dk8-korycin-18", title="DK8 — Katrynka → Korycin, odcinek 17", candidate="DK8_etap5",
        bbox=(770827, 627967, 772875, 630015), origin=(771851, 628991),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 5, ADR 0203, komórka (-3,16))", water=True,
    ),
    # DW670 etap 6
    "dw670-01": Region(
        id="dw670-01", title="DW670 — Goniądz → okolice Suchowoli, odcinek 1", candidate="L_dw670_etap6",
        bbox=(744203.0, 630015.0, 746251.0, 632063.0), origin=(745227, 631039),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-16,17))",
    ),
    "dw670-02": Region(
        id="dw670-02", title="DW670 — Goniądz → okolice Suchowoli, odcinek 2", candidate="L_dw670_etap6",
        bbox=(746251.0, 630015.0, 748299.0, 632063.0), origin=(747275, 631039),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-15,17))",
    ),
    "dw670-03": Region(
        id="dw670-03", title="DW670 — Goniądz → okolice Suchowoli, odcinek 3", candidate="L_dw670_etap6",
        bbox=(748299.0, 630015.0, 750347.0, 632063.0), origin=(749323, 631039),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-14,17))",
    ),
    "dw670-04": Region(
        id="dw670-04", title="DW670 — Goniądz → okolice Suchowoli, odcinek 4", candidate="L_dw670_etap6",
        bbox=(748299.0, 632063.0, 750347.0, 634111.0), origin=(749323, 633087),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-14,18))",
    ),
    "dw670-05": Region(
        id="dw670-05", title="DW670 — Goniądz → okolice Suchowoli, odcinek 5", candidate="L_dw670_etap6",
        bbox=(750347.0, 632063.0, 752395.0, 634111.0), origin=(751371, 633087),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-13,18))",
    ),
    "dw670-06": Region(
        id="dw670-06", title="DW670 — Goniądz → okolice Suchowoli, odcinek 6", candidate="L_dw670_etap6",
        bbox=(752395.0, 632063.0, 754443.0, 634111.0), origin=(753419, 633087),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-12,18))",
    ),
    "dw670-07": Region(
        id="dw670-07", title="DW670 — Goniądz → okolice Suchowoli, odcinek 7", candidate="L_dw670_etap6",
        bbox=(752395.0, 634111.0, 754443.0, 636159.0), origin=(753419, 635135),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-12,19))",
    ),
    "dw670-08": Region(
        id="dw670-08", title="DW670 — Goniądz → okolice Suchowoli, odcinek 8", candidate="L_dw670_etap6",
        bbox=(754443.0, 634111.0, 756491.0, 636159.0), origin=(755467, 635135),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-11,19))",
    ),
    "dw670-09": Region(
        id="dw670-09", title="DW670 — Goniądz → okolice Suchowoli, odcinek 9", candidate="L_dw670_etap6",
        bbox=(756491.0, 634111.0, 758539.0, 636159.0), origin=(757515, 635135),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-10,19))",
    ),
    "dw670-10": Region(
        id="dw670-10", title="DW670 — Goniądz → okolice Suchowoli, odcinek 10", candidate="L_dw670_etap6",
        bbox=(756491.0, 636159.0, 758539.0, 638207.0), origin=(757515, 637183),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-10,20))",
    ),
    "dw670-11": Region(
        id="dw670-11", title="DW670 — Goniądz → okolice Suchowoli, odcinek 11", candidate="L_dw670_etap6",
        bbox=(758539.0, 636159.0, 760587.0, 638207.0), origin=(759563, 637183),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-9,20))",
    ),
    "dw670-12": Region(
        id="dw670-12", title="DW670 — Goniądz → okolice Suchowoli, odcinek 12", candidate="L_dw670_etap6",
        bbox=(760587.0, 636159.0, 762635.0, 638207.0), origin=(761611, 637183),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-8,20))",
    ),
    "dw670-13": Region(
        id="dw670-13", title="DW670 — Goniądz → okolice Suchowoli, odcinek 13", candidate="L_dw670_etap6",
        bbox=(760587.0, 638207.0, 762635.0, 640255.0), origin=(761611, 639231),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-8,21))",
    ),
    "dw670-14": Region(
        id="dw670-14", title="DW670 — Goniądz → okolice Suchowoli, odcinek 14", candidate="L_dw670_etap6",
        bbox=(762635.0, 638207.0, 764683.0, 640255.0), origin=(763659, 639231),
        teryt_powiat="2008", teryt_powiat_extra=('2011',),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-7,21))",
    ),
    "dw670-15": Region(
        id="dw670-15", title="DW670 — Goniądz → okolice Suchowoli, odcinek 15", candidate="L_dw670_etap6",
        bbox=(762635.0, 640255.0, 764683.0, 642303.0), origin=(763659, 641279),
        teryt_powiat="2008", teryt_powiat_extra=('2011',),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-7,22))",
    ),
    "dw670-16": Region(
        id="dw670-16", title="DW670 — Goniądz → okolice Suchowoli, odcinek 16", candidate="L_dw670_etap6",
        bbox=(764683.0, 640255.0, 766731.0, 642303.0), origin=(765707, 641279),
        teryt_powiat="2011", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-6,22))",
    ),
    "dw670-17": Region(
        id="dw670-17", title="DW670 — Goniądz → okolice Suchowoli, odcinek 17", candidate="L_dw670_etap6",
        bbox=(766731.0, 640255.0, 768779.0, 642303.0), origin=(767755, 641279),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-5,22))",
    ),
    "dw670-18": Region(
        id="dw670-18", title="DW670 — Goniądz → okolice Suchowoli, odcinek 18", candidate="L_dw670_etap6",
        bbox=(766731.0, 642303.0, 768779.0, 644351.0), origin=(767755, 643327),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-5,23))",
        water=True,      # Brzozówka below DW670 bridge 407755676 (ADR 0210).
    ),
    "dw670-19": Region(
        id="dw670-19", title="DW670 — Goniądz → okolice Suchowoli, odcinek 19", candidate="L_dw670_etap6",
        bbox=(768779.0, 642303.0, 770827.0, 644351.0), origin=(769803, 643327),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-4,23))",
    ),
    "dw670-20": Region(
        id="dw670-20", title="DW670 — Goniądz → okolice Suchowoli, odcinek 20", candidate="L_dw670_etap6",
        bbox=(770827.0, 642303.0, 772875.0, 644351.0), origin=(771851, 643327),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-3,23))",
    ),
    "dw670-21": Region(
        id="dw670-21", title="DW670 — Goniądz → okolice Suchowoli, odcinek 21", candidate="L_dw670_etap6",
        bbox=(770827.0, 644351.0, 772875.0, 646399.0), origin=(771851, 645375),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (etap 6, ADR 0203, komórka (-3,24))",
    ),
    # Koniec DW670 etap 6
    # BEGIN d67-etap9 (plan.py)
    "dk19-sokolka-01": Region(
        id="dk19-sokolka-01", title="DK19 Wasilków – Sokółka, odcinek 1", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(779019, 601343, 781067, 603391), origin=(780043, 602367),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (1, 3))",
    ),
    "dk19-sokolka-02": Region(
        id="dk19-sokolka-02", title="DK19 Wasilków – Sokółka, odcinek 2", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(781067, 601343, 783115, 603391), origin=(782091, 602367),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (2, 3))",
    ),
    "dk19-sokolka-03": Region(
        id="dk19-sokolka-03", title="DK19 Wasilków – Sokółka, odcinek 3", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(781067, 603391, 783115, 605439), origin=(782091, 604415),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (2, 4))",
    ),
    "dk19-sokolka-04": Region(
        id="dk19-sokolka-04", title="DK19 Wasilków – Sokółka, odcinek 4", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(781067, 605439, 783115, 607487), origin=(782091, 606463),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (2, 5))",
    ),
    "dk19-sokolka-05": Region(
        id="dk19-sokolka-05", title="DK19 Wasilków – Sokółka, odcinek 5", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(783115, 605439, 785163, 607487), origin=(784139, 606463),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (3, 5))",
    ),
    "dk19-sokolka-06": Region(
        id="dk19-sokolka-06", title="DK19 Wasilków – Sokółka, odcinek 6", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(783115, 607487, 785163, 609535), origin=(784139, 608511),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (3, 6))",
    ),
    "dk19-sokolka-07": Region(
        id="dk19-sokolka-07", title="DK19 Wasilków – Sokółka, odcinek 7", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(783115, 609535, 785163, 611583), origin=(784139, 610559),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (3, 7))",
    ),
    "dk19-sokolka-08": Region(
        id="dk19-sokolka-08", title="DK19 Wasilków – Sokółka, odcinek 8", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(785163, 609535, 787211, 611583), origin=(786187, 610559),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (4, 7))",
    ),
    "dk19-sokolka-09": Region(
        id="dk19-sokolka-09", title="DK19 Wasilków – Sokółka, odcinek 9", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(785163, 611583, 787211, 613631), origin=(786187, 612607),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=True,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (4, 8))",
    ),
    "dk19-sokolka-10": Region(
        id="dk19-sokolka-10", title="DK19 Wasilków – Sokółka, odcinek 10", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(787211, 611583, 789259, 613631), origin=(788235, 612607),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (5, 8))",
    ),
    "dk19-sokolka-11": Region(
        id="dk19-sokolka-11", title="DK19 Wasilków – Sokółka, odcinek 11", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(787211, 613631, 789259, 615679), origin=(788235, 614655),
        teryt_powiat="2002", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (5, 9))",
    ),
    "dk19-sokolka-12": Region(
        id="dk19-sokolka-12", title="DK19 Wasilków – Sokółka, odcinek 12", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(789259, 613631, 791307, 615679), origin=(790283, 614655),
        teryt_powiat="2002", teryt_powiat_extra=('2011',),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (6, 9))",
    ),
    "dk19-sokolka-13": Region(
        id="dk19-sokolka-13", title="DK19 Wasilków – Sokółka, odcinek 13", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(789259, 615679, 791307, 617727), origin=(790283, 616703),
        teryt_powiat="2002", teryt_powiat_extra=('2011',),
        water=True, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (6, 10))",
    ),
    "dk19-sokolka-14": Region(
        id="dk19-sokolka-14", title="DK19 Wasilków – Sokółka, odcinek 14", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(791307, 615679, 793355, 617727), origin=(792331, 616703),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (7, 10))",
    ),
    "dk19-sokolka-15": Region(
        id="dk19-sokolka-15", title="DK19 Wasilków – Sokółka, odcinek 15", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(791307, 617727, 793355, 619775), origin=(792331, 618751),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=True, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (7, 11))",
    ),
    "dk19-sokolka-16": Region(
        id="dk19-sokolka-16", title="DK19 Wasilków – Sokółka, odcinek 16", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(793355, 617727, 795403, 619775), origin=(794379, 618751),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (8, 11))",
    ),
    "dk19-sokolka-17": Region(
        id="dk19-sokolka-17", title="DK19 Wasilków – Sokółka, odcinek 17", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(793355, 619775, 795403, 621823), origin=(794379, 620799),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (8, 12))",
    ),
    "dk19-sokolka-18": Region(
        id="dk19-sokolka-18", title="DK19 Wasilków – Sokółka, odcinek 18", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(793355, 621823, 795403, 623871), origin=(794379, 622847),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (8, 13))",
    ),
    "dk19-sokolka-19": Region(
        id="dk19-sokolka-19", title="DK19 Wasilków – Sokółka, odcinek 19", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(795403, 621823, 797451, 623871), origin=(796427, 622847),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (9, 13))",
    ),
    "dk19-sokolka-20": Region(
        id="dk19-sokolka-20", title="DK19 Wasilków – Sokółka, odcinek 20", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(795403, 623871, 797451, 625919), origin=(796427, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=False, rail=False,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (9, 14))",
    ),
    "dk19-sokolka-21": Region(
        id="dk19-sokolka-21", title="DK19 Wasilków – Sokółka, odcinek 21", candidate="DK19_wasilkow_sokolka_etap9",
        bbox=(797451, 623871, 799499, 625919), origin=(798475, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        water=True, rail=True,
        status="WORKING_ASSUMPTION (etap 9, ADR 0203, komórka (10, 14))",
    ),
    # END d67-etap9
    # S8 Jeżewo – Zambrów, etap 8
    "s8-zambrow-01": Region(
        id="s8-zambrow-01", title="S8 Jeżewo – Zambrów, odcinek 1", candidate="S8_etap8",
        bbox=(746251.0, 591103.0, 748299.0, 593151.0), origin=(747275.0, 592127.0), teryt_powiat="2002",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-15,-2))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2013',),
    ),
    "s8-zambrow-02": Region(
        id="s8-zambrow-02", title="S8 Jeżewo – Zambrów, odcinek 2", candidate="S8_etap8",
        bbox=(746251.0, 589055.0, 748299.0, 591103.0), origin=(747275.0, 590079.0), teryt_powiat="2013",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-15,-3))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2002',),
    ),
    "s8-zambrow-03": Region(
        id="s8-zambrow-03", title="S8 Jeżewo – Zambrów, odcinek 3", candidate="S8_etap8",
        bbox=(744203.0, 589055.0, 746251.0, 591103.0), origin=(745227.0, 590079.0), teryt_powiat="2013",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-16,-3))", min_route_margin_m=0.0,
        water=True,
    ),
    "s8-zambrow-04": Region(
        id="s8-zambrow-04", title="S8 Jeżewo – Zambrów, odcinek 4", candidate="S8_etap8",
        bbox=(742155.0, 589055.0, 744203.0, 591103.0), origin=(743179.0, 590079.0), teryt_powiat="2013",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-17,-3))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-05": Region(
        id="s8-zambrow-05", title="S8 Jeżewo – Zambrów, odcinek 5", candidate="S8_etap8",
        bbox=(740107.0, 589055.0, 742155.0, 591103.0), origin=(741131.0, 590079.0), teryt_powiat="2002",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-18,-3))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2013',),
        water=True,
    ),
    "s8-zambrow-06": Region(
        id="s8-zambrow-06", title="S8 Jeżewo – Zambrów, odcinek 6", candidate="S8_etap8",
        bbox=(740107.0, 587007.0, 742155.0, 589055.0), origin=(741131.0, 588031.0), teryt_powiat="2013",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-18,-4))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2002', '2014'),
    ),
    "s8-zambrow-07": Region(
        id="s8-zambrow-07", title="S8 Jeżewo – Zambrów, odcinek 7", candidate="S8_etap8",
        bbox=(738059.0, 587007.0, 740107.0, 589055.0), origin=(739083.0, 588031.0), teryt_powiat="2002",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-19,-4))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2014',),
    ),
    "s8-zambrow-08": Region(
        id="s8-zambrow-08", title="S8 Jeżewo – Zambrów, odcinek 8", candidate="S8_etap8",
        bbox=(736011.0, 587007.0, 738059.0, 589055.0), origin=(737035.0, 588031.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-20,-4))", min_route_margin_m=0.0,
        teryt_powiat_extra=('2002',),
    ),
    "s8-zambrow-09": Region(
        id="s8-zambrow-09", title="S8 Jeżewo – Zambrów, odcinek 9", candidate="S8_etap8",
        bbox=(733963.0, 587007.0, 736011.0, 589055.0), origin=(734987.0, 588031.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-21,-4))", min_route_margin_m=0.0,
        water=True,
    ),
    "s8-zambrow-10": Region(
        id="s8-zambrow-10", title="S8 Jeżewo – Zambrów, odcinek 10", candidate="S8_etap8",
        bbox=(733963.0, 584959.0, 736011.0, 587007.0), origin=(734987.0, 585983.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-21,-5))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-11": Region(
        id="s8-zambrow-11", title="S8 Jeżewo – Zambrów, odcinek 11", candidate="S8_etap8",
        bbox=(731915.0, 584959.0, 733963.0, 587007.0), origin=(732939.0, 585983.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-22,-5))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-12": Region(
        id="s8-zambrow-12", title="S8 Jeżewo – Zambrów, odcinek 12", candidate="S8_etap8",
        bbox=(729867.0, 584959.0, 731915.0, 587007.0), origin=(730891.0, 585983.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-23,-5))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-13": Region(
        id="s8-zambrow-13", title="S8 Jeżewo – Zambrów, odcinek 13", candidate="S8_etap8",
        bbox=(729867.0, 582911.0, 731915.0, 584959.0), origin=(730891.0, 583935.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-23,-6))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-14": Region(
        id="s8-zambrow-14", title="S8 Jeżewo – Zambrów, odcinek 14", candidate="S8_etap8",
        bbox=(727819.0, 582911.0, 729867.0, 584959.0), origin=(728843.0, 583935.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-24,-6))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-15": Region(
        id="s8-zambrow-15", title="S8 Jeżewo – Zambrów, odcinek 15", candidate="S8_etap8",
        bbox=(727819.0, 580863.0, 729867.0, 582911.0), origin=(728843.0, 581887.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-24,-7))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-16": Region(
        id="s8-zambrow-16", title="S8 Jeżewo – Zambrów, odcinek 16", candidate="S8_etap8",
        bbox=(725771.0, 580863.0, 727819.0, 582911.0), origin=(726795.0, 581887.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-25,-7))", min_route_margin_m=0.0,
        water=True,
        rail=True,
    ),
    "s8-zambrow-17": Region(
        id="s8-zambrow-17", title="S8 Jeżewo – Zambrów, odcinek 17", candidate="S8_etap8",
        bbox=(723723.0, 580863.0, 725771.0, 582911.0), origin=(724747.0, 581887.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-26,-7))", min_route_margin_m=0.0,
        rail=True,
    ),
    "s8-zambrow-18": Region(
        id="s8-zambrow-18", title="S8 Jeżewo – Zambrów, odcinek 18", candidate="S8_etap8",
        bbox=(723723.0, 578815.0, 725771.0, 580863.0), origin=(724747.0, 579839.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-26,-8))", min_route_margin_m=0.0,
        rail=True,
    ),
    "s8-zambrow-19": Region(
        id="s8-zambrow-19", title="S8 Jeżewo – Zambrów, odcinek 19", candidate="S8_etap8",
        bbox=(721675.0, 578815.0, 723723.0, 580863.0), origin=(722699.0, 579839.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-27,-8))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-20": Region(
        id="s8-zambrow-20", title="S8 Jeżewo – Zambrów, odcinek 20", candidate="S8_etap8",
        bbox=(721675.0, 576767.0, 723723.0, 578815.0), origin=(722699.0, 577791.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-27,-9))", min_route_margin_m=0.0,
    ),
    "s8-zambrow-21": Region(
        id="s8-zambrow-21", title="S8 Jeżewo – Zambrów, odcinek 21", candidate="S8_etap8",
        bbox=(719627.0, 576767.0, 721675.0, 578815.0), origin=(720651.0, 577791.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-28,-9))", min_route_margin_m=0.0,
        water=True,
    ),
    "s8-zambrow-22": Region(
        id="s8-zambrow-22", title="S8 Jeżewo – Zambrów, odcinek 22", candidate="S8_etap8",
        bbox=(719627.0, 574719.0, 721675.0, 576767.0), origin=(720651.0, 575743.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-28,-10))", min_route_margin_m=0.0,
        water=True,
    ),
    "s8-zambrow-23": Region(
        id="s8-zambrow-23", title="S8 Jeżewo – Zambrów, odcinek 23", candidate="S8_etap8",
        bbox=(717579.0, 574719.0, 719627.0, 576767.0), origin=(718603.0, 575743.0), teryt_powiat="2014",
        status="WORKING_ASSUMPTION (etap 8, ADR 0203, komórka (-29,-10))", min_route_margin_m=0.0,
    ),
    # Koniec etapu 8
    # Fala 25: Białystok Zachód – Dobrzyniewo – Krynice, siatka ADR 0203.
    "s19-krynice-01": Region(
        id="s19-krynice-01", title="S19 — na północ od Fast", candidate="L_s19_etap7",
        bbox=(768779.0, 599295.0, 770827.0, 601343.0), origin=(769803.0, 600319.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (etap 7, ADR 0203, komórka (-4,2))",
    ),
    "s19-krynice-02": Region(
        id="s19-krynice-02", title="S19 — węzeł Dobrzyniewo", candidate="L_s19_etap7",
        bbox=(768779.0, 601343.0, 770827.0, 603391.0), origin=(769803.0, 602367.0),
        teryt_powiat="2002",
        status="WORKING_ASSUMPTION (etap 7, ADR 0203, komórka (-4,3))",
    ),
    # Białystok city coverage, on the ADR 0203 lattice.
    "bialystok-skorupy": Region(
        id="bialystok-skorupy", title="Białystok — Skorupy", candidate="bialystok-skorupy",
        bbox=(781067.0, 591103.0, 783115.0, 593151.0), origin=(782091.0, 592127.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-kolonia": Region(
        id="bialystok-dojlidy-kolonia", title="Białystok — Dojlidy-Kolonia", candidate="bialystok-dojlidy-kolonia",
        bbox=(781067.0, 589055.0, 783115.0, 591103.0), origin=(782091.0, 590079.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-antoniuk": Region(
        id="bialystok-antoniuk", title="Białystok — Antoniuk", candidate="bialystok-antoniuk",
        bbox=(774923.0, 593151.0, 776971.0, 595199.0), origin=(775947.0, 594175.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-sienkiewicza": Region(
        id="bialystok-sienkiewicza", title="Białystok — Sienkiewicza", candidate="bialystok-sienkiewicza",
        bbox=(776971.0, 593151.0, 779019.0, 595199.0), origin=(777995.0, 594175.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bema": Region(
        id="bialystok-bema", title="Białystok — Bema", candidate="bialystok-bema",
        bbox=(774923.0, 591103.0, 776971.0, 593151.0), origin=(775947.0, 592127.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-piaski": Region(
        id="bialystok-piaski", title="Białystok — Piaski", candidate="bialystok-piaski",
        bbox=(776971.0, 591103.0, 779019.0, 593151.0), origin=(777995.0, 592127.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-pieczurki": Region(
        id="bialystok-pieczurki", title="Białystok — Pieczurki", candidate="bialystok-pieczurki",
        bbox=(781067.0, 593151.0, 783115.0, 595199.0), origin=(782091.0, 594175.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bagnowka": Region(
        id="bialystok-bagnowka", title="Białystok — Bagnówka", candidate="bialystok-bagnowka",
        bbox=(781067.0, 595199.0, 783115.0, 597247.0), origin=(782091.0, 596223.0),
        teryt_powiat="2061",
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-starosielce-zachod": Region(
        id="bialystok-starosielce-zachod", title="Białystok — Starosielce Zachód", candidate="bialystok-starosielce-zachod",
        bbox=(770827.0, 591103.0, 772875.0, 593151.0), origin=(771851.0, 592127.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-gorne": Region(
        id="bialystok-dojlidy-gorne", title="Białystok — Dojlidy Górne", candidate="bialystok-dojlidy-gorne",
        bbox=(781067.0, 587007.0, 783115.0, 589055.0), origin=(782091.0, 588031.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-stoczni": Region(
        id="bialystok-dojlidy-stoczni", title="Białystok — Dojlidy / Stoczni Gdańskiej", candidate="bialystok-dojlidy-stoczni",
        bbox=(783115.0, 589055.0, 785163.0, 591103.0), origin=(784139.0, 590079.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-zabludowska": Region(
        id="bialystok-dojlidy-zabludowska", title="Białystok — Dojlidy / Zabłudowska", candidate="bialystok-dojlidy-zabludowska",
        bbox=(783115.0, 587007.0, 785163.0, 589055.0), origin=(784139.0, 588031.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-pieczurki-grabowka": Region(
        id="bialystok-pieczurki-grabowka", title="Białystok — Pieczurki / Grabówka", candidate="bialystok-pieczurki-grabowka",
        bbox=(783115.0, 593151.0, 785163.0, 595199.0), origin=(784139.0, 594175.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bacieczki-polnoc": Region(
        id="bialystok-bacieczki-polnoc", title="Białystok — Bacieczki Północ", candidate="bialystok-bacieczki-polnoc",
        bbox=(772875.0, 597247.0, 774923.0, 599295.0), origin=(773899.0, 598271.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-zawady-zachod": Region(
        id="bialystok-zawady-zachod", title="Białystok — Zawady Zachód", candidate="bialystok-zawady-zachod",
        bbox=(774923.0, 597247.0, 776971.0, 599295.0), origin=(775947.0, 598271.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-krywlany-olmonty": Region(
        id="bialystok-krywlany-olmonty", title="Białystok — Krywlany / Olmonty", candidate="bialystok-krywlany-olmonty",
        bbox=(776971.0, 587007.0, 779019.0, 589055.0), origin=(777995.0, 588031.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-izabelin": Region(
        id="bialystok-dojlidy-izabelin", title="Białystok — Dojlidy / Izabelin", candidate="bialystok-dojlidy-izabelin",
        bbox=(779019.0, 587007.0, 781067.0, 589055.0), origin=(780043.0, 588031.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bagnowka-sowlany": Region(
        id="bialystok-bagnowka-sowlany", title="Białystok — Bagnówka / Sowlany", candidate="bialystok-bagnowka-sowlany",
        bbox=(783115.0, 595199.0, 785163.0, 597247.0), origin=(784139.0, 596223.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bacieczki-dobrzyniewo": Region(
        id="bialystok-bacieczki-dobrzyniewo", title="Białystok — Bacieczki / Dobrzyniewo", candidate="bialystok-bacieczki-dobrzyniewo",
        bbox=(770827.0, 597247.0, 772875.0, 599295.0), origin=(771851.0, 598271.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-dojlidy-solniczki": Region(
        id="bialystok-dojlidy-solniczki", title="Białystok — Dojlidy / Solniczki", candidate="bialystok-dojlidy-solniczki",
        bbox=(781067.0, 584959.0, 783115.0, 587007.0), origin=(782091.0, 585983.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-starosielce-klepacze": Region(
        id="bialystok-starosielce-klepacze", title="Białystok — Starosielce / Klepacze", candidate="bialystok-starosielce-klepacze",
        bbox=(770827.0, 589055.0, 772875.0, 591103.0), origin=(771851.0, 590079.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "bialystok-bacieczki-lence": Region(
        id="bialystok-bacieczki-lence", title="Białystok — Bacieczki / Leńce", candidate="bialystok-bacieczki-lence",
        bbox=(772875.0, 599295.0, 774923.0, 601343.0), origin=(773899.0, 600319.0),
        teryt_powiat="2061",
        teryt_powiat_extra=("2002",),
        status="WORKING_ASSUMPTION (Białystok city coverage, ADR 0203)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-096": Region(
        id="podlaskie-104-096", title="Podlasie 104-096", candidate="podlaskie-104-096",
        bbox=(785163, 587007, 787211, 589055), origin=(786187, 588031),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 01)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-095": Region(
        id="podlaskie-104-095", title="Podlasie 104-095", candidate="podlaskie-104-095",
        bbox=(785163, 584959, 787211, 587007), origin=(786187, 585983),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 02)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-095": Region(
        id="podlaskie-105-095", title="Podlasie 105-095", candidate="podlaskie-105-095",
        bbox=(787211, 584959, 789259, 587007), origin=(788235, 585983),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 03)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-094": Region(
        id="podlaskie-105-094", title="Podlasie 105-094", candidate="podlaskie-105-094",
        bbox=(787211, 582911, 789259, 584959), origin=(788235, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 04)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-093": Region(
        id="podlaskie-105-093", title="Podlasie 105-093", candidate="podlaskie-105-093",
        bbox=(787211, 580863, 789259, 582911), origin=(788235, 581887),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 05)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-093": Region(
        id="podlaskie-106-093", title="Podlasie 106-093", candidate="podlaskie-106-093",
        bbox=(789259, 580863, 791307, 582911), origin=(790283, 581887),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 06)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-092": Region(
        id="podlaskie-106-092", title="Podlasie 106-092", candidate="podlaskie-106-092",
        bbox=(789259, 578815, 791307, 580863), origin=(790283, 579839),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 07)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-091": Region(
        id="podlaskie-106-091", title="Podlasie 106-091", candidate="podlaskie-106-091",
        bbox=(789259, 576767, 791307, 578815), origin=(790283, 577791),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 08)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-090": Region(
        id="podlaskie-106-090", title="Podlasie 106-090", candidate="podlaskie-106-090",
        bbox=(789259, 574719, 791307, 576767), origin=(790283, 575743),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 09)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-090": Region(
        id="podlaskie-105-090", title="Podlasie 105-090", candidate="podlaskie-105-090",
        bbox=(787211, 574719, 789259, 576767), origin=(788235, 575743),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 10)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-089": Region(
        id="podlaskie-105-089", title="Podlasie 105-089", candidate="podlaskie-105-089",
        bbox=(787211, 572671, 789259, 574719), origin=(788235, 573695),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 11)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-089": Region(
        id="podlaskie-104-089", title="Podlasie 104-089", candidate="podlaskie-104-089",
        bbox=(785163, 572671, 787211, 574719), origin=(786187, 573695),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 12)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-088": Region(
        id="podlaskie-104-088", title="Podlasie 104-088", candidate="podlaskie-104-088",
        bbox=(785163, 570623, 787211, 572671), origin=(786187, 571647),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 13)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-087": Region(
        id="podlaskie-104-087", title="Podlasie 104-087", candidate="podlaskie-104-087",
        bbox=(785163, 568575, 787211, 570623), origin=(786187, 569599),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 14)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-087": Region(
        id="podlaskie-103-087", title="Podlasie 103-087", candidate="podlaskie-103-087",
        bbox=(783115, 568575, 785163, 570623), origin=(784139, 569599),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 15)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-086": Region(
        id="podlaskie-103-086", title="Podlasie 103-086", candidate="podlaskie-103-086",
        bbox=(783115, 566527, 785163, 568575), origin=(784139, 567551),
        teryt_powiat="2003", teryt_powiat_extra=('2002',),
        status="WORKING_ASSUMPTION (Podlasie, karta 16)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-085": Region(
        id="podlaskie-103-085", title="Podlasie 103-085", candidate="podlaskie-103-085",
        bbox=(783115, 564479, 785163, 566527), origin=(784139, 565503),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 17)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-085": Region(
        id="podlaskie-102-085", title="Podlasie 102-085", candidate="podlaskie-102-085",
        bbox=(781067, 564479, 783115, 566527), origin=(782091, 565503),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 18)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-084": Region(
        id="podlaskie-102-084", title="Podlasie 102-084", candidate="podlaskie-102-084",
        bbox=(781067, 562431, 783115, 564479), origin=(782091, 563455),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 19)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-083": Region(
        id="podlaskie-102-083", title="Podlasie 102-083", candidate="podlaskie-102-083",
        bbox=(781067, 560383, 783115, 562431), origin=(782091, 561407),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 20)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-090": Region(
        id="podlaskie-070-090", title="Podlasie 070-090", candidate="podlaskie-070-090",
        bbox=(715531, 574719, 717579, 576767), origin=(716555, 575743),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 21)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-089": Region(
        id="podlaskie-070-089", title="Podlasie 070-089", candidate="podlaskie-070-089",
        bbox=(715531, 572671, 717579, 574719), origin=(716555, 573695),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 22)", min_route_margin_m=0.0,
    ),
    "podlaskie-069-089": Region(
        id="podlaskie-069-089", title="Podlasie 069-089", candidate="podlaskie-069-089",
        bbox=(713483, 572671, 715531, 574719), origin=(714507, 573695),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 23)", min_route_margin_m=0.0,
    ),
    "podlaskie-069-088": Region(
        id="podlaskie-069-088", title="Podlasie 069-088", candidate="podlaskie-069-088",
        bbox=(713483, 570623, 715531, 572671), origin=(714507, 571647),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 24)", min_route_margin_m=0.0,
    ),
    "podlaskie-069-087": Region(
        id="podlaskie-069-087", title="Podlasie 069-087", candidate="podlaskie-069-087",
        bbox=(713483, 568575, 715531, 570623), origin=(714507, 569599),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 25)", min_route_margin_m=0.0,
    ),
    "podlaskie-068-087": Region(
        id="podlaskie-068-087", title="Podlasie 068-087", candidate="podlaskie-068-087",
        bbox=(711435, 568575, 713483, 570623), origin=(712459, 569599),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 26)", min_route_margin_m=0.0,
    ),
    "podlaskie-068-086": Region(
        id="podlaskie-068-086", title="Podlasie 068-086", candidate="podlaskie-068-086",
        bbox=(711435, 566527, 713483, 568575), origin=(712459, 567551),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 27)", min_route_margin_m=0.0,
    ),
    "podlaskie-067-086": Region(
        id="podlaskie-067-086", title="Podlasie 067-086", candidate="podlaskie-067-086",
        bbox=(709387, 566527, 711435, 568575), origin=(710411, 567551),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 28)", min_route_margin_m=0.0,
    ),
    "podlaskie-067-085": Region(
        id="podlaskie-067-085", title="Podlasie 067-085", candidate="podlaskie-067-085",
        bbox=(709387, 564479, 711435, 566527), origin=(710411, 565503),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 29)", min_route_margin_m=0.0,
    ),
    "podlaskie-066-085": Region(
        id="podlaskie-066-085", title="Podlasie 066-085", candidate="podlaskie-066-085",
        bbox=(707339, 564479, 709387, 566527), origin=(708363, 565503),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 30)", min_route_margin_m=0.0,
    ),
    "podlaskie-066-084": Region(
        id="podlaskie-066-084", title="Podlasie 066-084", candidate="podlaskie-066-084",
        bbox=(707339, 562431, 709387, 564479), origin=(708363, 563455),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 31)", min_route_margin_m=0.0,
    ),
    "podlaskie-065-084": Region(
        id="podlaskie-065-084", title="Podlasie 065-084", candidate="podlaskie-065-084",
        bbox=(705291, 562431, 707339, 564479), origin=(706315, 563455),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 32)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-084": Region(
        id="podlaskie-064-084", title="Podlasie 064-084", candidate="podlaskie-064-084",
        bbox=(703243, 562431, 705291, 564479), origin=(704267, 563455),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 33)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-083": Region(
        id="podlaskie-064-083", title="Podlasie 064-083", candidate="podlaskie-064-083",
        bbox=(703243, 560383, 705291, 562431), origin=(704267, 561407),
        teryt_powiat="2014", teryt_powiat_extra=("1416",),
        status="WORKING_ASSUMPTION (Podlasie, karta 34)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-082": Region(
        id="podlaskie-064-082", title="Podlasie 064-082", candidate="podlaskie-064-082",
        bbox=(703243, 558335, 705291, 560383), origin=(704267, 559359),
        teryt_powiat="2014", teryt_powiat_extra=("1416",),
        status="WORKING_ASSUMPTION (Podlasie, karta 35)", min_route_margin_m=0.0,
    ),
    "podlaskie-095-099": Region(
        id="podlaskie-095-099", title="Podlasie 095-099", candidate="podlaskie-095-099",
        bbox=(766731, 593151, 768779, 595199), origin=(767755, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 36)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-083": Region(
        id="podlaskie-101-083", title="Podlasie 101-083", candidate="podlaskie-101-083",
        bbox=(779019, 560383, 781067, 562431), origin=(780043, 561407),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 37)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-082": Region(
        id="podlaskie-101-082", title="Podlasie 101-082", candidate="podlaskie-101-082",
        bbox=(779019, 558335, 781067, 560383), origin=(780043, 559359),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 38)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-082": Region(
        id="podlaskie-102-082", title="Podlasie 102-082", candidate="podlaskie-102-082",
        bbox=(781067, 558335, 783115, 560383), origin=(782091, 559359),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 39)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-081": Region(
        id="podlaskie-102-081", title="Podlasie 102-081", candidate="podlaskie-102-081",
        bbox=(781067, 556287, 783115, 558335), origin=(782091, 557311),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 40)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-080": Region(
        id="podlaskie-102-080", title="Podlasie 102-080", candidate="podlaskie-102-080",
        bbox=(781067, 554239, 783115, 556287), origin=(782091, 555263),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 41)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-080": Region(
        id="podlaskie-101-080", title="Podlasie 101-080", candidate="podlaskie-101-080",
        bbox=(779019, 554239, 781067, 556287), origin=(780043, 555263),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 42)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-079": Region(
        id="podlaskie-101-079", title="Podlasie 101-079", candidate="podlaskie-101-079",
        bbox=(779019, 552191, 781067, 554239), origin=(780043, 553215),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 43)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-078": Region(
        id="podlaskie-101-078", title="Podlasie 101-078", candidate="podlaskie-101-078",
        bbox=(779019, 550143, 781067, 552191), origin=(780043, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 44)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-077": Region(
        id="podlaskie-101-077", title="Podlasie 101-077", candidate="podlaskie-101-077",
        bbox=(779019, 548095, 781067, 550143), origin=(780043, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 45)", min_route_margin_m=0.0,
    ),
    "podlaskie-100-077": Region(
        id="podlaskie-100-077", title="Podlasie 100-077", candidate="podlaskie-100-077",
        bbox=(776971, 548095, 779019, 550143), origin=(777995, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 46)", min_route_margin_m=0.0,
    ),
    "podlaskie-100-076": Region(
        id="podlaskie-100-076", title="Podlasie 100-076", candidate="podlaskie-100-076",
        bbox=(776971, 546047, 779019, 548095), origin=(777995, 547071),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 47)", min_route_margin_m=0.0,
    ),
    "podlaskie-100-075": Region(
        id="podlaskie-100-075", title="Podlasie 100-075", candidate="podlaskie-100-075",
        bbox=(776971, 543999, 779019, 546047), origin=(777995, 545023),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 48)", min_route_margin_m=0.0,
    ),
    "podlaskie-099-075": Region(
        id="podlaskie-099-075", title="Podlasie 099-075", candidate="podlaskie-099-075",
        bbox=(774923, 543999, 776971, 546047), origin=(775947, 545023),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 49)", min_route_margin_m=0.0,
    ),
    "podlaskie-099-074": Region(
        id="podlaskie-099-074", title="Podlasie 099-074", candidate="podlaskie-099-074",
        bbox=(774923, 541951, 776971, 543999), origin=(775947, 542975),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 50)", min_route_margin_m=0.0,
    ),
    "podlaskie-099-073": Region(
        id="podlaskie-099-073", title="Podlasie 099-073", candidate="podlaskie-099-073",
        bbox=(774923, 539903, 776971, 541951), origin=(775947, 540927),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 51)", min_route_margin_m=0.0,
    ),
    "podlaskie-099-072": Region(
        id="podlaskie-099-072", title="Podlasie 099-072", candidate="podlaskie-099-072",
        bbox=(774923, 537855, 776971, 539903), origin=(775947, 538879),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 52)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-072": Region(
        id="podlaskie-098-072", title="Podlasie 098-072", candidate="podlaskie-098-072",
        bbox=(772875, 537855, 774923, 539903), origin=(773899, 538879),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 53)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-071": Region(
        id="podlaskie-098-071", title="Podlasie 098-071", candidate="podlaskie-098-071",
        bbox=(772875, 535807, 774923, 537855), origin=(773899, 536831),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 54)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-070": Region(
        id="podlaskie-098-070", title="Podlasie 098-070", candidate="podlaskie-098-070",
        bbox=(772875, 533759, 774923, 535807), origin=(773899, 534783),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 55)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-069": Region(
        id="podlaskie-098-069", title="Podlasie 098-069", candidate="podlaskie-098-069",
        bbox=(772875, 531711, 774923, 533759), origin=(773899, 532735),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 56)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-069": Region(
        id="podlaskie-097-069", title="Podlasie 097-069", candidate="podlaskie-097-069",
        bbox=(770827, 531711, 772875, 533759), origin=(771851, 532735),
        teryt_powiat="2003", teryt_powiat_extra=("2010",),
        status="WORKING_ASSUMPTION (Podlasie, karta 57)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-068": Region(
        id="podlaskie-097-068", title="Podlasie 097-068", candidate="podlaskie-097-068",
        bbox=(770827, 529663, 772875, 531711), origin=(771851, 530687),
        teryt_powiat="2003", teryt_powiat_extra=("2010",),
        status="WORKING_ASSUMPTION (Podlasie, karta 58)", min_route_margin_m=0.0,
    ),
    "podlaskie-096-068": Region(
        id="podlaskie-096-068", title="Podlasie 096-068", candidate="podlaskie-096-068",
        bbox=(768779, 529663, 770827, 531711), origin=(769803, 530687),
        teryt_powiat="2010", teryt_powiat_extra=("2003",),
        status="WORKING_ASSUMPTION (Podlasie, karta 59)", min_route_margin_m=0.0,
    ),
    "podlaskie-096-067": Region(
        id="podlaskie-096-067", title="Podlasie 096-067", candidate="podlaskie-096-067",
        bbox=(768779, 527615, 770827, 529663), origin=(769803, 528639),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 60)", min_route_margin_m=0.0,
    ),
    "podlaskie-095-067": Region(
        id="podlaskie-095-067", title="Podlasie 095-067", candidate="podlaskie-095-067",
        bbox=(766731, 527615, 768779, 529663), origin=(767755, 528639),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 61)", min_route_margin_m=0.0,
    ),
    "podlaskie-095-066": Region(
        id="podlaskie-095-066", title="Podlasie 095-066", candidate="podlaskie-095-066",
        bbox=(766731, 525567, 768779, 527615), origin=(767755, 526591),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 62)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-066": Region(
        id="podlaskie-094-066", title="Podlasie 094-066", candidate="podlaskie-094-066",
        bbox=(764683, 525567, 766731, 527615), origin=(765707, 526591),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 63)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-065": Region(
        id="podlaskie-094-065", title="Podlasie 094-065", candidate="podlaskie-094-065",
        bbox=(764683, 523519, 766731, 525567), origin=(765707, 524543),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 64)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-065": Region(
        id="podlaskie-093-065", title="Podlasie 093-065", candidate="podlaskie-093-065",
        bbox=(762635, 523519, 764683, 525567), origin=(763659, 524543),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 65)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-064": Region(
        id="podlaskie-093-064", title="Podlasie 093-064", candidate="podlaskie-093-064",
        bbox=(762635, 521471, 764683, 523519), origin=(763659, 522495),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 66)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-063": Region(
        id="podlaskie-093-063", title="Podlasie 093-063", candidate="podlaskie-093-063",
        bbox=(762635, 519423, 764683, 521471), origin=(763659, 520447),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 67)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-062": Region(
        id="podlaskie-093-062", title="Podlasie 093-062", candidate="podlaskie-093-062",
        bbox=(762635, 517375, 764683, 519423), origin=(763659, 518399),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 68)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-062": Region(
        id="podlaskie-092-062", title="Podlasie 092-062", candidate="podlaskie-092-062",
        bbox=(760587, 517375, 762635, 519423), origin=(761611, 518399),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 69)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-061": Region(
        id="podlaskie-092-061", title="Podlasie 092-061", candidate="podlaskie-092-061",
        bbox=(760587, 515327, 762635, 517375), origin=(761611, 516351),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 70)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-060": Region(
        id="podlaskie-092-060", title="Podlasie 092-060", candidate="podlaskie-092-060",
        bbox=(760587, 513279, 762635, 515327), origin=(761611, 514303),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 71)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-060": Region(
        id="podlaskie-093-060", title="Podlasie 093-060", candidate="podlaskie-093-060",
        bbox=(762635, 513279, 764683, 515327), origin=(763659, 514303),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 72)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-059": Region(
        id="podlaskie-093-059", title="Podlasie 093-059", candidate="podlaskie-093-059",
        bbox=(762635, 511231, 764683, 513279), origin=(763659, 512255),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 73)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-058": Region(
        id="podlaskie-093-058", title="Podlasie 093-058", candidate="podlaskie-093-058",
        bbox=(762635, 509183, 764683, 511231), origin=(763659, 510207),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 74)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-057": Region(
        id="podlaskie-093-057", title="Podlasie 093-057", candidate="podlaskie-093-057",
        bbox=(762635, 507135, 764683, 509183), origin=(763659, 508159),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 75)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-056": Region(
        id="podlaskie-093-056", title="Podlasie 093-056", candidate="podlaskie-093-056",
        bbox=(762635, 505087, 764683, 507135), origin=(763659, 506111),
        teryt_powiat="1410", teryt_powiat_extra=("2010",),
        status="WORKING_ASSUMPTION (Podlasie, karta 76)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-117": Region(
        id="podlaskie-097-117", title="Podlasie 097-117", candidate="podlaskie-097-117",
        bbox=(770827, 630015, 772875, 632063), origin=(771851, 631039),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 77)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-118": Region(
        id="podlaskie-097-118", title="Podlasie 097-118", candidate="podlaskie-097-118",
        bbox=(770827, 632063, 772875, 634111), origin=(771851, 633087),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 78)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-119": Region(
        id="podlaskie-097-119", title="Podlasie 097-119", candidate="podlaskie-097-119",
        bbox=(770827, 634111, 772875, 636159), origin=(771851, 635135),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 79)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-120": Region(
        id="podlaskie-097-120", title="Podlasie 097-120", candidate="podlaskie-097-120",
        bbox=(770827, 636159, 772875, 638207), origin=(771851, 637183),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 80)", min_route_margin_m=0.0,
    ),
    "podlaskie-065-099": Region(
        id="podlaskie-065-099", title="Podlasie 065-099", candidate="podlaskie-065-099",
        bbox=(705291, 593151, 707339, 595199), origin=(706315, 594175),
        teryt_powiat="2062", teryt_powiat_extra=('2007',),
        status="WORKING_ASSUMPTION (Podlasie, karta 81)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-099": Region(
        id="podlaskie-064-099", title="Podlasie 064-099", candidate="podlaskie-064-099",
        bbox=(703243, 593151, 705291, 595199), origin=(704267, 594175),
        teryt_powiat="2062", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 82)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-098": Region(
        id="podlaskie-064-098", title="Podlasie 064-098", candidate="podlaskie-064-098",
        bbox=(703243, 591103, 705291, 593151), origin=(704267, 592127),
        teryt_powiat="2062", teryt_powiat_extra=('2007',),
        status="WORKING_ASSUMPTION (Podlasie, karta 83)", min_route_margin_m=0.0,
    ),
    "podlaskie-064-100": Region(
        id="podlaskie-064-100", title="Podlasie 064-100", candidate="podlaskie-064-100",
        bbox=(703243, 595199, 705291, 597247), origin=(704267, 596223),
        teryt_powiat="2062", teryt_powiat_extra=('2007',),
        status="WORKING_ASSUMPTION (Podlasie, karta 84)", min_route_margin_m=0.0,
    ),
    "podlaskie-065-100": Region(
        id="podlaskie-065-100", title="Podlasie 065-100", candidate="podlaskie-065-100",
        bbox=(705291, 595199, 707339, 597247), origin=(706315, 596223),
        teryt_powiat="2007", teryt_powiat_extra=('2062',),
        status="WORKING_ASSUMPTION (Podlasie, karta 85)", min_route_margin_m=0.0,
    ),
    "podlaskie-090-151": Region(
        id="podlaskie-090-151", title="Podlasie 090-151", candidate="podlaskie-090-151",
        bbox=(756491, 699647, 758539, 701695), origin=(757515, 700671),
        teryt_powiat="2063", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 86)", min_route_margin_m=0.0,
    ),
    "podlaskie-090-150": Region(
        id="podlaskie-090-150", title="Podlasie 090-150", candidate="podlaskie-090-150",
        bbox=(756491, 697599, 758539, 699647), origin=(757515, 698623),
        teryt_powiat="2063", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 87)", min_route_margin_m=0.0,
    ),
    "podlaskie-089-151": Region(
        id="podlaskie-089-151", title="Podlasie 089-151", candidate="podlaskie-089-151",
        bbox=(754443, 699647, 756491, 701695), origin=(755467, 700671),
        teryt_powiat="2063", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 88)", min_route_margin_m=0.0,
    ),
    "podlaskie-089-150": Region(
        id="podlaskie-089-150", title="Podlasie 089-150", candidate="podlaskie-089-150",
        bbox=(754443, 697599, 756491, 699647), origin=(755467, 698623),
        teryt_powiat="2063", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 89)", min_route_margin_m=0.0,
    ),
    "podlaskie-090-152": Region(
        id="podlaskie-090-152", title="Podlasie 090-152", candidate="podlaskie-090-152",
        bbox=(756491, 701695, 758539, 703743), origin=(757515, 702719),
        teryt_powiat="2063", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 90)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-137": Region(
        id="podlaskie-092-137", title="Podlasie 092-137", candidate="podlaskie-092-137",
        bbox=(760587, 670975, 762635, 673023), origin=(761611, 671999),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 91)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-136": Region(
        id="podlaskie-092-136", title="Podlasie 092-136", candidate="podlaskie-092-136",
        bbox=(760587, 668927, 762635, 670975), origin=(761611, 669951),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 92)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-137": Region(
        id="podlaskie-093-137", title="Podlasie 093-137", candidate="podlaskie-093-137",
        bbox=(762635, 670975, 764683, 673023), origin=(763659, 671999),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 93)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-137": Region(
        id="podlaskie-091-137", title="Podlasie 091-137", candidate="podlaskie-091-137",
        bbox=(758539, 670975, 760587, 673023), origin=(759563, 671999),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 94)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-136": Region(
        id="podlaskie-093-136", title="Podlasie 093-136", candidate="podlaskie-093-136",
        bbox=(762635, 668927, 764683, 670975), origin=(763659, 669951),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 95)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-079": Region(
        id="podlaskie-102-079", title="Podlasie 102-079", candidate="podlaskie-102-079",
        bbox=(781067, 552191, 783115, 554239), origin=(782091, 553215),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 96)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-078": Region(
        id="podlaskie-102-078", title="Podlasie 102-078", candidate="podlaskie-102-078",
        bbox=(781067, 550143, 783115, 552191), origin=(782091, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 97)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-079": Region(
        id="podlaskie-103-079", title="Podlasie 103-079", candidate="podlaskie-103-079",
        bbox=(783115, 552191, 785163, 554239), origin=(784139, 553215),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 98)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-078": Region(
        id="podlaskie-103-078", title="Podlasie 103-078", candidate="podlaskie-103-078",
        bbox=(783115, 550143, 785163, 552191), origin=(784139, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 99)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-078": Region(
        id="podlaskie-115-078", title="Podlasie 115-078", candidate="podlaskie-115-078",
        bbox=(807691, 550143, 809739, 552191), origin=(808715, 551167),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 100)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-079": Region(
        id="podlaskie-115-079", title="Podlasie 115-079", candidate="podlaskie-115-079",
        bbox=(807691, 552191, 809739, 554239), origin=(808715, 553215),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 101)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-077": Region(
        id="podlaskie-115-077", title="Podlasie 115-077", candidate="podlaskie-115-077",
        bbox=(807691, 548095, 809739, 550143), origin=(808715, 549119),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 102)", min_route_margin_m=0.0,
    ),
    "podlaskie-116-079": Region(
        id="podlaskie-116-079", title="Podlasie 116-079", candidate="podlaskie-116-079",
        bbox=(809739, 552191, 811787, 554239), origin=(810763, 553215),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 103)", min_route_margin_m=0.0,
    ),
    "podlaskie-071-089": Region(
        id="podlaskie-071-089", title="Podlasie 071-089", candidate="podlaskie-071-089",
        bbox=(717579, 572671, 719627, 574719), origin=(718603, 573695),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 104)", min_route_margin_m=0.0,
    ),
    "podlaskie-071-088": Region(
        id="podlaskie-071-088", title="Podlasie 071-088", candidate="podlaskie-071-088",
        bbox=(717579, 570623, 719627, 572671), origin=(718603, 571647),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 105)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-088": Region(
        id="podlaskie-070-088", title="Podlasie 070-088", candidate="podlaskie-070-088",
        bbox=(715531, 570623, 717579, 572671), origin=(716555, 571647),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 106)", min_route_margin_m=0.0,
    ),
    "podlaskie-076-126": Region(
        id="podlaskie-076-126", title="Podlasie 076-126", candidate="podlaskie-076-126",
        bbox=(727819, 648447, 729867, 650495), origin=(728843, 649471),
        teryt_powiat="2004", teryt_powiat_extra=('2805',),
        status="WORKING_ASSUMPTION (Podlasie, karta 107)", min_route_margin_m=0.0,
    ),
    "podlaskie-075-125": Region(
        id="podlaskie-075-125", title="Podlasie 075-125", candidate="podlaskie-075-125",
        bbox=(725771, 646399, 727819, 648447), origin=(726795, 647423),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 108)", min_route_margin_m=0.0,
    ),
    "podlaskie-076-124": Region(
        id="podlaskie-076-124", title="Podlasie 076-124", candidate="podlaskie-076-124",
        bbox=(727819, 644351, 729867, 646399), origin=(728843, 645375),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 109)", min_route_margin_m=0.0,
    ),
    "podlaskie-075-126": Region(
        id="podlaskie-075-126", title="Podlasie 075-126", candidate="podlaskie-075-126",
        bbox=(725771, 648447, 727819, 650495), origin=(726795, 649471),
        teryt_powiat="2004", teryt_powiat_extra=('2805',),
        status="WORKING_ASSUMPTION (Podlasie, karta 110)", min_route_margin_m=0.0,
    ),
    "podlaskie-111-114": Region(
        id="podlaskie-111-114", title="Podlasie 111-114", candidate="podlaskie-111-114",
        bbox=(799499, 623871, 801547, 625919), origin=(800523, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 111)", min_route_margin_m=0.0,
    ),
    "podlaskie-111-113": Region(
        id="podlaskie-111-113", title="Podlasie 111-113", candidate="podlaskie-111-113",
        bbox=(799499, 621823, 801547, 623871), origin=(800523, 622847),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 112)", min_route_margin_m=0.0,
    ),
    "podlaskie-110-113": Region(
        id="podlaskie-110-113", title="Podlasie 110-113", candidate="podlaskie-110-113",
        bbox=(797451, 621823, 799499, 623871), origin=(798475, 622847),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 113)", min_route_margin_m=0.0,
    ),
    "podlaskie-111-115": Region(
        id="podlaskie-111-115", title="Podlasie 111-115", candidate="podlaskie-111-115",
        bbox=(799499, 625919, 801547, 627967), origin=(800523, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 114)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-059": Region(
        id="podlaskie-092-059", title="Podlasie 092-059", candidate="podlaskie-092-059",
        bbox=(760587, 511231, 762635, 513279), origin=(761611, 512255),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 115)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-061": Region(
        id="podlaskie-093-061", title="Podlasie 093-061", candidate="podlaskie-093-061",
        bbox=(762635, 515327, 764683, 517375), origin=(763659, 516351),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 116)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-060": Region(
        id="podlaskie-091-060", title="Podlasie 091-060", candidate="podlaskie-091-060",
        bbox=(758539, 513279, 760587, 515327), origin=(759563, 514303),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 117)", min_route_margin_m=0.0,
    ),
    "podlaskie-087-112": Region(
        id="podlaskie-087-112", title="Podlasie 087-112", candidate="podlaskie-087-112",
        bbox=(750347, 619775, 752395, 621823), origin=(751371, 620799),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 118)", min_route_margin_m=0.0,
    ),
    "podlaskie-089-112": Region(
        id="podlaskie-089-112", title="Podlasie 089-112", candidate="podlaskie-089-112",
        bbox=(754443, 619775, 756491, 621823), origin=(755467, 620799),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 119)", min_route_margin_m=0.0,
    ),
    "podlaskie-089-113": Region(
        id="podlaskie-089-113", title="Podlasie 089-113", candidate="podlaskie-089-113",
        bbox=(754443, 621823, 756491, 623871), origin=(755467, 622847),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 120)", min_route_margin_m=0.0,
    ),
    "podlaskie-059-112": Region(
        id="podlaskie-059-112", title="Podlasie 059-112", candidate="podlaskie-059-112",
        bbox=(693003, 619775, 695051, 621823), origin=(694027, 620799),
        teryt_powiat="2006", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 121)", min_route_margin_m=0.0,
    ),
    "podlaskie-060-112": Region(
        id="podlaskie-060-112", title="Podlasie 060-112", candidate="podlaskie-060-112",
        bbox=(695051, 619775, 697099, 621823), origin=(696075, 620799),
        teryt_powiat="2006", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 122)", min_route_margin_m=0.0,
    ),
    "podlaskie-059-111": Region(
        id="podlaskie-059-111", title="Podlasie 059-111", candidate="podlaskie-059-111",
        bbox=(693003, 617727, 695051, 619775), origin=(694027, 618751),
        teryt_powiat="2006", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 123)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-152": Region(
        id="podlaskie-103-152", title="Podlasie 103-152", candidate="podlaskie-103-152",
        bbox=(783115, 701695, 785163, 703743), origin=(784139, 702719),
        teryt_powiat="2009", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 124)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-152": Region(
        id="podlaskie-102-152", title="Podlasie 102-152", candidate="podlaskie-102-152",
        bbox=(781067, 701695, 783115, 703743), origin=(782091, 702719),
        teryt_powiat="2009", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 125)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-151": Region(
        id="podlaskie-103-151", title="Podlasie 103-151", candidate="podlaskie-103-151",
        bbox=(783115, 699647, 785163, 701695), origin=(784139, 700671),
        teryt_powiat="2009", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 126)", min_route_margin_m=0.0,
    ),
    "podlaskie-079-086": Region(
        id="podlaskie-079-086", title="Podlasie 079-086", candidate="podlaskie-079-086",
        bbox=(733963, 566527, 736011, 568575), origin=(734987, 567551),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 127)", min_route_margin_m=0.0,
    ),
    "podlaskie-080-086": Region(
        id="podlaskie-080-086", title="Podlasie 080-086", candidate="podlaskie-080-086",
        bbox=(736011, 566527, 738059, 568575), origin=(737035, 567551),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 128)", min_route_margin_m=0.0,
    ),
    "podlaskie-080-085": Region(
        id="podlaskie-080-085", title="Podlasie 080-085", candidate="podlaskie-080-085",
        bbox=(736011, 564479, 738059, 566527), origin=(737035, 565503),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 129)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-077": Region(
        id="podlaskie-091-077", title="Podlasie 091-077", candidate="podlaskie-091-077",
        bbox=(758539, 548095, 760587, 550143), origin=(759563, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 130)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-099": Region(
        id="podlaskie-094-099", title="Podlasie 094-099", candidate="podlaskie-094-099",
        bbox=(764683, 593151, 766731, 595199), origin=(765707, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 131)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-098": Region(
        id="podlaskie-094-098", title="Podlasie 094-098", candidate="podlaskie-094-098",
        bbox=(764683, 591103, 766731, 593151), origin=(765707, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 132)", min_route_margin_m=0.0,
    ),
    "podlaskie-080-073": Region(
        id="podlaskie-080-073", title="Podlasie 080-073", candidate="podlaskie-080-073",
        bbox=(736011, 539903, 738059, 541951), origin=(737035, 540927),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 133)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-108": Region(
        id="podlaskie-103-108", title="Podlasie 103-108", candidate="podlaskie-103-108",
        bbox=(783115, 611583, 785163, 613631), origin=(784139, 612607),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 134)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-127": Region(
        id="podlaskie-104-127", title="Podlasie 104-127", candidate="podlaskie-104-127",
        bbox=(785163, 650495, 787211, 652543), origin=(786187, 651519),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 135)", min_route_margin_m=0.0,
    ),
    "podlaskie-086-058": Region(
        id="podlaskie-086-058", title="Podlasie 086-058", candidate="podlaskie-086-058",
        bbox=(748299, 509183, 750347, 511231), origin=(749323, 510207),
        teryt_powiat="2010", teryt_powiat_extra=('1426',),
        status="WORKING_ASSUMPTION (Podlasie, karta 136)", min_route_margin_m=0.0,
    ),
    "podlaskie-085-118": Region(
        id="podlaskie-085-118", title="Podlasie 085-118", candidate="podlaskie-085-118",
        bbox=(746251, 632063, 748299, 634111), origin=(747275, 633087),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 137)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-117": Region(
        id="podlaskie-101-117", title="Podlasie 101-117", candidate="podlaskie-101-117",
        bbox=(779019, 630015, 781067, 632063), origin=(780043, 631039),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 138)", min_route_margin_m=0.0,
    ),
    "podlaskie-072-105": Region(
        id="podlaskie-072-105", title="Podlasie 072-105", candidate="podlaskie-072-105",
        bbox=(719627, 605439, 721675, 607487), origin=(720651, 606463),
        teryt_powiat="2007", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 139)", min_route_margin_m=0.0,
    ),
    "podlaskie-107-069": Region(
        id="podlaskie-107-069", title="Podlasie 107-069", candidate="podlaskie-107-069",
        bbox=(791307, 531711, 793355, 533759), origin=(792331, 532735),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 140)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-115": Region(
        id="podlaskie-098-115", title="Podlasie 098-115", candidate="podlaskie-098-115",
        bbox=(772875, 625919, 774923, 627967), origin=(773899, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 141)", min_route_margin_m=0.0,
    ),
    "podlaskie-120-107": Region(
        id="podlaskie-120-107", title="Podlasie 120-107", candidate="podlaskie-120-107",
        bbox=(817931, 609535, 819979, 611583), origin=(818955, 610559),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 142)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-091": Region(
        id="podlaskie-091-091", title="Podlasie 091-091", candidate="podlaskie-091-091",
        bbox=(758539, 576767, 760587, 578815), origin=(759563, 577791),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 143)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-090": Region(
        id="podlaskie-091-090", title="Podlasie 091-090", candidate="podlaskie-091-090",
        bbox=(758539, 574719, 760587, 576767), origin=(759563, 575743),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 144)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-132": Region(
        id="podlaskie-106-132", title="Podlasie 106-132", candidate="podlaskie-106-132",
        bbox=(789259, 660735, 791307, 662783), origin=(790283, 661759),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 145)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-094": Region(
        id="podlaskie-115-094", title="Podlasie 115-094", candidate="podlaskie-115-094",
        bbox=(807691, 582911, 809739, 584959), origin=(808715, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 146)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-087": Region(
        id="podlaskie-113-087", title="Podlasie 113-087", candidate="podlaskie-113-087",
        bbox=(803595, 568575, 805643, 570623), origin=(804619, 569599),
        teryt_powiat="2005", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 147)", min_route_margin_m=0.0,
    ),
    "podlaskie-058-102": Region(
        id="podlaskie-058-102", title="Podlasie 058-102", candidate="podlaskie-058-102",
        bbox=(690955, 599295, 693003, 601343), origin=(691979, 600319),
        teryt_powiat="2007", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 148)", min_route_margin_m=0.0,
    ),
    "podlaskie-083-130": Region(
        id="podlaskie-083-130", title="Podlasie 083-130", candidate="podlaskie-083-130",
        bbox=(742155, 656639, 744203, 658687), origin=(743179, 657663),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 149)", min_route_margin_m=0.0,
    ),
    "podlaskie-067-110": Region(
        id="podlaskie-067-110", title="Podlasie 067-110", candidate="podlaskie-067-110",
        bbox=(709387, 615679, 711435, 617727), origin=(710411, 616703),
        teryt_powiat="2006", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 150)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-122": Region(
        id="podlaskie-097-122", title="Podlasie 097-122", candidate="podlaskie-097-122",
        bbox=(770827, 640255, 772875, 642303), origin=(771851, 641279),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 151)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-104": Region(
        id="podlaskie-106-104", title="Podlasie 106-104", candidate="podlaskie-106-104",
        bbox=(789259, 603391, 791307, 605439), origin=(790283, 604415),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 152)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-120": Region(
        id="podlaskie-070-120", title="Podlasie 070-120", candidate="podlaskie-070-120",
        bbox=(715531, 636159, 717579, 638207), origin=(716555, 637183),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 153)", min_route_margin_m=0.0,
    ),
    "podlaskie-096-128": Region(
        id="podlaskie-096-128", title="Podlasie 096-128", candidate="podlaskie-096-128",
        bbox=(768779, 652543, 770827, 654591), origin=(769803, 653567),
        teryt_powiat="2001", teryt_powiat_extra=('2011',),
        status="WORKING_ASSUMPTION (Podlasie, karta 154)", min_route_margin_m=0.0,
    ),
    "podlaskie-101-102": Region(
        id="podlaskie-101-102", title="Podlasie 101-102", candidate="podlaskie-101-102",
        bbox=(779019, 599295, 781067, 601343), origin=(780043, 600319),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 155)", min_route_margin_m=0.0,
    ),
    "podlaskie-107-093": Region(
        id="podlaskie-107-093", title="Podlasie 107-093", candidate="podlaskie-107-093",
        bbox=(791307, 580863, 793355, 582911), origin=(792331, 581887),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 156)", min_route_margin_m=0.0,
    ),
    "podlaskie-107-094": Region(
        id="podlaskie-107-094", title="Podlasie 107-094", candidate="podlaskie-107-094",
        bbox=(791307, 582911, 793355, 584959), origin=(792331, 583935),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 157)", min_route_margin_m=0.0,
    ),
    "podlaskie-065-101": Region(
        id="podlaskie-065-101", title="Podlasie 065-101", candidate="podlaskie-065-101",
        bbox=(705291, 597247, 707339, 599295), origin=(706315, 598271),
        teryt_powiat="2007", teryt_powiat_extra=('2062',),
        status="WORKING_ASSUMPTION (Podlasie, karta 158)", min_route_margin_m=0.0,
    ),
    "podlaskie-075-101": Region(
        id="podlaskie-075-101", title="Podlasie 075-101", candidate="podlaskie-075-101",
        bbox=(725771, 597247, 727819, 599295), origin=(726795, 598271),
        teryt_powiat="2007", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 159)", min_route_margin_m=0.0,
    ),
    "podlaskie-084-099": Region(
        id="podlaskie-084-099", title="Podlasie 084-099", candidate="podlaskie-084-099",
        bbox=(744203, 593151, 746251, 595199), origin=(745227, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 160)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-098": Region(
        id="podlaskie-103-098", title="Podlasie 103-098", candidate="podlaskie-103-098",
        bbox=(783115, 591103, 785163, 593151), origin=(784139, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 161)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-098": Region(
        id="podlaskie-104-098", title="Podlasie 104-098", candidate="podlaskie-104-098",
        bbox=(785163, 591103, 787211, 593151), origin=(786187, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 162)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-098": Region(
        id="podlaskie-105-098", title="Podlasie 105-098", candidate="podlaskie-105-098",
        bbox=(787211, 591103, 789259, 593151), origin=(788235, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 163)", min_route_margin_m=0.0,
    ),
    "podlaskie-105-099": Region(
        id="podlaskie-105-099", title="Podlasie 105-099", candidate="podlaskie-105-099",
        bbox=(787211, 593151, 789259, 595199), origin=(788235, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 164)", min_route_margin_m=0.0,
    ),
    "podlaskie-106-099": Region(
        id="podlaskie-106-099", title="Podlasie 106-099", candidate="podlaskie-106-099",
        bbox=(789259, 593151, 791307, 595199), origin=(790283, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 165)", min_route_margin_m=0.0,
    ),
    "podlaskie-107-099": Region(
        id="podlaskie-107-099", title="Podlasie 107-099", candidate="podlaskie-107-099",
        bbox=(791307, 593151, 793355, 595199), origin=(792331, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 166)", min_route_margin_m=0.0,
    ),
    "podlaskie-108-099": Region(
        id="podlaskie-108-099", title="Podlasie 108-099", candidate="podlaskie-108-099",
        bbox=(793355, 593151, 795403, 595199), origin=(794379, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 167)", min_route_margin_m=0.0,
    ),
    "podlaskie-109-099": Region(
        id="podlaskie-109-099", title="Podlasie 109-099", candidate="podlaskie-109-099",
        bbox=(795403, 593151, 797451, 595199), origin=(796427, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 168)", min_route_margin_m=0.0,
    ),
    "podlaskie-110-099": Region(
        id="podlaskie-110-099", title="Podlasie 110-099", candidate="podlaskie-110-099",
        bbox=(797451, 593151, 799499, 595199), origin=(798475, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 169)", min_route_margin_m=0.0,
    ),
    "podlaskie-110-100": Region(
        id="podlaskie-110-100", title="Podlasie 110-100", candidate="podlaskie-110-100",
        bbox=(797451, 595199, 799499, 597247), origin=(798475, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 170)", min_route_margin_m=0.0,
    ),
    "podlaskie-111-100": Region(
        id="podlaskie-111-100", title="Podlasie 111-100", candidate="podlaskie-111-100",
        bbox=(799499, 595199, 801547, 597247), origin=(800523, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 171)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-100": Region(
        id="podlaskie-112-100", title="Podlasie 112-100", candidate="podlaskie-112-100",
        bbox=(801547, 595199, 803595, 597247), origin=(802571, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 172)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-100": Region(
        id="podlaskie-113-100", title="Podlasie 113-100", candidate="podlaskie-113-100",
        bbox=(803595, 595199, 805643, 597247), origin=(804619, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 173)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-099": Region(
        id="podlaskie-113-099", title="Podlasie 113-099", candidate="podlaskie-113-099",
        bbox=(803595, 593151, 805643, 595199), origin=(804619, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 174)", min_route_margin_m=0.0,
    ),
    "podlaskie-114-099": Region(
        id="podlaskie-114-099", title="Podlasie 114-099", candidate="podlaskie-114-099",
        bbox=(805643, 593151, 807691, 595199), origin=(806667, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 175)", min_route_margin_m=0.0,
    ),
    "podlaskie-085-099": Region(
        id="podlaskie-085-099", title="Podlasie 085-099", candidate="podlaskie-085-099",
        bbox=(746251, 593151, 748299, 595199), origin=(747275, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 176)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-099": Region(
        id="podlaskie-115-099", title="Podlasie 115-099", candidate="podlaskie-115-099",
        bbox=(807691, 593151, 809739, 595199), origin=(808715, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 177)", min_route_margin_m=0.0,
    ),
    "podlaskie-115-098": Region(
        id="podlaskie-115-098", title="Podlasie 115-098", candidate="podlaskie-115-098",
        bbox=(807691, 591103, 809739, 593151), origin=(808715, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 178)", min_route_margin_m=0.0,
    ),
    "podlaskie-116-098": Region(
        id="podlaskie-116-098", title="Podlasie 116-098", candidate="podlaskie-116-098",
        bbox=(809739, 591103, 811787, 593151), origin=(810763, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 179)", min_route_margin_m=0.0,
    ),
    "podlaskie-083-099": Region(
        id="podlaskie-083-099", title="Podlasie 083-099", candidate="podlaskie-083-099",
        bbox=(742155, 593151, 744203, 595199), origin=(743179, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 180)", min_route_margin_m=0.0,
    ),
    "podlaskie-083-100": Region(
        id="podlaskie-083-100", title="Podlasie 083-100", candidate="podlaskie-083-100",
        bbox=(742155, 595199, 744203, 597247), origin=(743179, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 181)", min_route_margin_m=0.0,
    ),
    "podlaskie-117-098": Region(
        id="podlaskie-117-098", title="Podlasie 117-098", candidate="podlaskie-117-098",
        bbox=(811787, 591103, 813835, 593151), origin=(812811, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 182)", min_route_margin_m=0.0,
    ),
    "podlaskie-082-100": Region(
        id="podlaskie-082-100", title="Podlasie 082-100", candidate="podlaskie-082-100",
        bbox=(740107, 595199, 742155, 597247), origin=(741131, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 183)", min_route_margin_m=0.0,
    ),
    "podlaskie-082-101": Region(
        id="podlaskie-082-101", title="Podlasie 082-101", candidate="podlaskie-082-101",
        bbox=(740107, 597247, 742155, 599295), origin=(741131, 598271),
        teryt_powiat="2002", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (Podlasie, karta 184)", min_route_margin_m=0.0,
    ),
    "podlaskie-118-098": Region(
        id="podlaskie-118-098", title="Podlasie 118-098", candidate="podlaskie-118-098",
        bbox=(813835, 591103, 815883, 593151), origin=(814859, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 185)", min_route_margin_m=0.0,
    ),
    "podlaskie-081-101": Region(
        id="podlaskie-081-101", title="Podlasie 081-101", candidate="podlaskie-081-101",
        bbox=(738059, 597247, 740107, 599295), origin=(739083, 598271),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 186)", min_route_margin_m=0.0,
    ),
    "podlaskie-119-098": Region(
        id="podlaskie-119-098", title="Podlasie 119-098", candidate="podlaskie-119-098",
        bbox=(815883, 591103, 817931, 593151), origin=(816907, 592127),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 187)", min_route_margin_m=0.0,
    ),
    "podlaskie-119-099": Region(
        id="podlaskie-119-099", title="Podlasie 119-099", candidate="podlaskie-119-099",
        bbox=(815883, 593151, 817931, 595199), origin=(816907, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 188)", min_route_margin_m=0.0,
    ),
    "podlaskie-111-116": Region(
        id="podlaskie-111-116", title="Podlasie 111-116", candidate="podlaskie-111-116",
        bbox=(799499, 627967, 801547, 630015), origin=(800523, 628991),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 189)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-116": Region(
        id="podlaskie-112-116", title="Podlasie 112-116", candidate="podlaskie-112-116",
        bbox=(801547, 627967, 803595, 630015), origin=(802571, 628991),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 190)", min_route_margin_m=0.0,
    ),
    "podlaskie-080-101": Region(
        id="podlaskie-080-101", title="Podlasie 080-101", candidate="podlaskie-080-101",
        bbox=(736011, 597247, 738059, 599295), origin=(737035, 598271),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 191)", min_route_margin_m=0.0,
    ),
    "podlaskie-120-099": Region(
        id="podlaskie-120-099", title="Podlasie 120-099", candidate="podlaskie-120-099",
        bbox=(817931, 593151, 819979, 595199), origin=(818955, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 192)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-117": Region(
        id="podlaskie-112-117", title="Podlasie 112-117", candidate="podlaskie-112-117",
        bbox=(801547, 630015, 803595, 632063), origin=(802571, 631039),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 193)", min_route_margin_m=0.0,
    ),
    "podlaskie-079-101": Region(
        id="podlaskie-079-101", title="Podlasie 079-101", candidate="podlaskie-079-101",
        bbox=(733963, 597247, 736011, 599295), origin=(734987, 598271),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 194)", min_route_margin_m=0.0,
    ),
    "podlaskie-121-099": Region(
        id="podlaskie-121-099", title="Podlasie 121-099", candidate="podlaskie-121-099",
        bbox=(819979, 593151, 822027, 595199), origin=(821003, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 195)", min_route_margin_m=0.0,
    ),
    "podlaskie-079-102": Region(
        id="podlaskie-079-102", title="Podlasie 079-102", candidate="podlaskie-079-102",
        bbox=(733963, 599295, 736011, 601343), origin=(734987, 600319),
        teryt_powiat="2002", teryt_powiat_extra=('2008',),
        status="WORKING_ASSUMPTION (Podlasie, karta 196)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-121": Region(
        id="podlaskie-097-121", title="Podlasie 097-121", candidate="podlaskie-097-121",
        bbox=(770827, 638207, 772875, 640255), origin=(771851, 639231),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 197)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-117": Region(
        id="podlaskie-113-117", title="Podlasie 113-117", candidate="podlaskie-113-117",
        bbox=(803595, 630015, 805643, 632063), origin=(804619, 631039),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 198)", min_route_margin_m=0.0,
    ),
    "podlaskie-078-101": Region(
        id="podlaskie-078-101", title="Podlasie 078-101", candidate="podlaskie-078-101",
        bbox=(731915, 597247, 733963, 599295), origin=(732939, 598271),
        teryt_powiat="2002", teryt_powiat_extra=('2007', '2014'),
        status="WORKING_ASSUMPTION (Podlasie, karta 199)", min_route_margin_m=0.0,
    ),
    "podlaskie-100-078": Region(
        id="podlaskie-100-078", title="Podlasie 100-078", candidate="podlaskie-100-078",
        bbox=(776971, 550143, 779019, 552191), origin=(777995, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 200)", min_route_margin_m=0.0,
    ),
    "podlaskie-099-078": Region(
        id="podlaskie-099-078", title="Podlasie 099-078", candidate="podlaskie-099-078",
        bbox=(774923, 550143, 776971, 552191), origin=(775947, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 201)", min_route_margin_m=0.0,
    ),
    "podlaskie-122-099": Region(
        id="podlaskie-122-099", title="Podlasie 122-099", candidate="podlaskie-122-099",
        bbox=(822027, 593151, 824075, 595199), origin=(823051, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 202)", min_route_margin_m=0.0,
    ),
    "podlaskie-078-102": Region(
        id="podlaskie-078-102", title="Podlasie 078-102", candidate="podlaskie-078-102",
        bbox=(731915, 599295, 733963, 601343), origin=(732939, 600319),
        teryt_powiat="2008", teryt_powiat_extra=('2002', '2007'),
        status="WORKING_ASSUMPTION (Podlasie, karta 203)", min_route_margin_m=0.0,
    ),
    "podlaskie-098-078": Region(
        id="podlaskie-098-078", title="Podlasie 098-078", candidate="podlaskie-098-078",
        bbox=(772875, 550143, 774923, 552191), origin=(773899, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 204)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-078": Region(
        id="podlaskie-097-078", title="Podlasie 097-078", candidate="podlaskie-097-078",
        bbox=(770827, 550143, 772875, 552191), origin=(771851, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 205)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-118": Region(
        id="podlaskie-113-118", title="Podlasie 113-118", candidate="podlaskie-113-118",
        bbox=(803595, 632063, 805643, 634111), origin=(804619, 633087),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 206)", min_route_margin_m=0.0,
    ),
    "podlaskie-096-078": Region(
        id="podlaskie-096-078", title="Podlasie 096-078", candidate="podlaskie-096-078",
        bbox=(768779, 550143, 770827, 552191), origin=(769803, 551167),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 207)", min_route_margin_m=0.0,
    ),
    "podlaskie-077-101": Region(
        id="podlaskie-077-101", title="Podlasie 077-101", candidate="podlaskie-077-101",
        bbox=(729867, 597247, 731915, 599295), origin=(730891, 598271),
        teryt_powiat="2014", teryt_powiat_extra=('2007', '2002'),
        status="WORKING_ASSUMPTION (Podlasie, karta 208)", min_route_margin_m=0.0,
    ),
    "podlaskie-113-119": Region(
        id="podlaskie-113-119", title="Podlasie 113-119", candidate="podlaskie-113-119",
        bbox=(803595, 634111, 805643, 636159), origin=(804619, 635135),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 209)", min_route_margin_m=0.0,
    ),
    "podlaskie-123-099": Region(
        id="podlaskie-123-099", title="Podlasie 123-099", candidate="podlaskie-123-099",
        bbox=(824075, 593151, 826123, 595199), origin=(825099, 594175),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 210)", min_route_margin_m=0.0,
    ),
    "podlaskie-123-100": Region(
        id="podlaskie-123-100", title="Podlasie 123-100", candidate="podlaskie-123-100",
        bbox=(824075, 595199, 826123, 597247), origin=(825099, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 211)", min_route_margin_m=0.0,
    ),
    "podlaskie-102-077": Region(
        id="podlaskie-102-077", title="Podlasie 102-077", candidate="podlaskie-102-077",
        bbox=(781067, 548095, 783115, 550143), origin=(782091, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 212)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-077": Region(
        id="podlaskie-103-077", title="Podlasie 103-077", candidate="podlaskie-103-077",
        bbox=(783115, 548095, 785163, 550143), origin=(784139, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 213)", min_route_margin_m=0.0,
    ),
    "podlaskie-096-077": Region(
        id="podlaskie-096-077", title="Podlasie 096-077", candidate="podlaskie-096-077",
        bbox=(768779, 548095, 770827, 550143), origin=(769803, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 214)", min_route_margin_m=0.0,
    ),
    "podlaskie-095-077": Region(
        id="podlaskie-095-077", title="Podlasie 095-077", candidate="podlaskie-095-077",
        bbox=(766731, 548095, 768779, 550143), origin=(767755, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 215)", min_route_margin_m=0.0,
    ),
    "podlaskie-114-119": Region(
        id="podlaskie-114-119", title="Podlasie 114-119", candidate="podlaskie-114-119",
        bbox=(805643, 634111, 807691, 636159), origin=(806667, 635135),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 216)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-077": Region(
        id="podlaskie-094-077", title="Podlasie 094-077", candidate="podlaskie-094-077",
        bbox=(764683, 548095, 766731, 550143), origin=(765707, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 217)", min_route_margin_m=0.0,
    ),
    "podlaskie-124-100": Region(
        id="podlaskie-124-100", title="Podlasie 124-100", candidate="podlaskie-124-100",
        bbox=(826123, 595199, 828171, 597247), origin=(827147, 596223),
        teryt_powiat="2002", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 218)", min_route_margin_m=0.0,
    ),
    "podlaskie-076-101": Region(
        id="podlaskie-076-101", title="Podlasie 076-101", candidate="podlaskie-076-101",
        bbox=(727819, 597247, 729867, 599295), origin=(728843, 598271),
        teryt_powiat="2007", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 219)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-077": Region(
        id="podlaskie-093-077", title="Podlasie 093-077", candidate="podlaskie-093-077",
        bbox=(762635, 548095, 764683, 550143), origin=(763659, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 220)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-076": Region(
        id="podlaskie-103-076", title="Podlasie 103-076", candidate="podlaskie-103-076",
        bbox=(783115, 546047, 785163, 548095), origin=(784139, 547071),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 221)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-076": Region(
        id="podlaskie-104-076", title="Podlasie 104-076", candidate="podlaskie-104-076",
        bbox=(785163, 546047, 787211, 548095), origin=(786187, 547071),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 222)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-077": Region(
        id="podlaskie-092-077", title="Podlasie 092-077", candidate="podlaskie-092-077",
        bbox=(760587, 548095, 762635, 550143), origin=(761611, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 223)", min_route_margin_m=0.0,
    ),
    "podlaskie-114-120": Region(
        id="podlaskie-114-120", title="Podlasie 114-120", candidate="podlaskie-114-120",
        bbox=(805643, 636159, 807691, 638207), origin=(806667, 637183),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 224)", min_route_margin_m=0.0,
    ),
    "podlaskie-090-077": Region(
        id="podlaskie-090-077", title="Podlasie 090-077", candidate="podlaskie-090-077",
        bbox=(756491, 548095, 758539, 550143), origin=(757515, 549119),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 225)", min_route_margin_m=0.0,
    ),
    "podlaskie-097-125": Region(
        id="podlaskie-097-125", title="Podlasie 097-125", candidate="podlaskie-097-125",
        bbox=(770827, 646399, 772875, 648447), origin=(771851, 647423),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 226)", min_route_margin_m=0.0,
    ),
    "podlaskie-114-121": Region(
        id="podlaskie-114-121", title="Podlasie 114-121", candidate="podlaskie-114-121",
        bbox=(805643, 638207, 807691, 640255), origin=(806667, 639231),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 227)", min_route_margin_m=0.0,
    ),
    "podlaskie-104-075": Region(
        id="podlaskie-104-075", title="Podlasie 104-075", candidate="podlaskie-104-075",
        bbox=(785163, 543999, 787211, 546047), origin=(786187, 545023),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 228)", min_route_margin_m=0.0,
    ),
    "podlaskie-108-114": Region(
        id="podlaskie-108-114", title="Podlasie 108-114", candidate="podlaskie-108-114",
        bbox=(793355, 623871, 795403, 625919), origin=(794379, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 229)", min_route_margin_m=0.0,
    ),
    "podlaskie-109-115": Region(
        id="podlaskie-109-115", title="Podlasie 109-115", candidate="podlaskie-109-115",
        bbox=(795403, 625919, 797451, 627967), origin=(796427, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 230)", min_route_margin_m=0.0,
    ),
    "podlaskie-110-115": Region(
        id="podlaskie-110-115", title="Podlasie 110-115", candidate="podlaskie-110-115",
        bbox=(797451, 625919, 799499, 627967), origin=(798475, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 231)", min_route_margin_m=0.0,
    ),
    "podlaskie-088-114": Region(
        id="podlaskie-088-114", title="Podlasie 088-114", candidate="podlaskie-088-114",
        bbox=(752395, 623871, 754443, 625919), origin=(753419, 624895),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 232)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-114": Region(
        id="podlaskie-112-114", title="Podlasie 112-114", candidate="podlaskie-112-114",
        bbox=(801547, 623871, 803595, 625919), origin=(802571, 624895),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 233)", min_route_margin_m=0.0,
    ),
    "podlaskie-110-116": Region(
        id="podlaskie-110-116", title="Podlasie 110-116", candidate="podlaskie-110-116",
        bbox=(797451, 627967, 799499, 630015), origin=(798475, 628991),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 234)", min_route_margin_m=0.0,
    ),
    "podlaskie-087-114": Region(
        id="podlaskie-087-114", title="Podlasie 087-114", candidate="podlaskie-087-114",
        bbox=(750347, 623871, 752395, 625919), origin=(751371, 624895),
        teryt_powiat="2008", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 235)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-115": Region(
        id="podlaskie-112-115", title="Podlasie 112-115", candidate="podlaskie-112-115",
        bbox=(801547, 625919, 803595, 627967), origin=(802571, 626943),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 236)", min_route_margin_m=0.0,
    ),
    "podlaskie-103-080": Region(
        id="podlaskie-103-080", title="Podlasie 103-080", candidate="podlaskie-103-080",
        bbox=(783115, 554239, 785163, 556287), origin=(784139, 555263),
        teryt_powiat="2003", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 237)", min_route_margin_m=0.0,
    ),
    "podlaskie-081-085": Region(
        id="podlaskie-081-085", title="Podlasie 081-085", candidate="podlaskie-081-085",
        bbox=(738059, 564479, 740107, 566527), origin=(739083, 565503),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 238)", min_route_margin_m=0.0,
    ),
    "podlaskie-081-086": Region(
        id="podlaskie-081-086", title="Podlasie 081-086", candidate="podlaskie-081-086",
        bbox=(738059, 566527, 740107, 568575), origin=(739083, 567551),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 239)", min_route_margin_m=0.0,
    ),
    "podlaskie-080-087": Region(
        id="podlaskie-080-087", title="Podlasie 080-087", candidate="podlaskie-080-087",
        bbox=(736011, 568575, 738059, 570623), origin=(737035, 569599),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 240)", min_route_margin_m=0.0,
    ),
    "podlaskie-079-087": Region(
        id="podlaskie-079-087", title="Podlasie 079-087", candidate="podlaskie-079-087",
        bbox=(733963, 568575, 736011, 570623), origin=(734987, 569599),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 241)", min_route_margin_m=0.0,
    ),
    "podlaskie-081-084": Region(
        id="podlaskie-081-084", title="Podlasie 081-084", candidate="podlaskie-081-084",
        bbox=(738059, 562431, 740107, 564479), origin=(739083, 563455),
        teryt_powiat="2013", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 242)", min_route_margin_m=0.0,
    ),
    "podlaskie-072-087": Region(
        id="podlaskie-072-087", title="Podlasie 072-087", candidate="podlaskie-072-087",
        bbox=(719627, 568575, 721675, 570623), origin=(720651, 569599),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 243)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-091": Region(
        id="podlaskie-070-091", title="Podlasie 070-091", candidate="podlaskie-070-091",
        bbox=(715531, 576767, 717579, 578815), origin=(716555, 577791),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 244)", min_route_margin_m=0.0,
    ),
    "podlaskie-078-124": Region(
        id="podlaskie-078-124", title="Podlasie 078-124", candidate="podlaskie-078-124",
        bbox=(731915, 644351, 733963, 646399), origin=(732939, 645375),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 245)", min_route_margin_m=0.0,
    ),
    "podlaskie-070-087": Region(
        id="podlaskie-070-087", title="Podlasie 070-087", candidate="podlaskie-070-087",
        bbox=(715531, 568575, 717579, 570623), origin=(716555, 569599),
        teryt_powiat="2014", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 246)", min_route_margin_m=0.0,
    ),
    "podlaskie-076-123": Region(
        id="podlaskie-076-123", title="Podlasie 076-123", candidate="podlaskie-076-123",
        bbox=(727819, 642303, 729867, 644351), origin=(728843, 643327),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 247)", min_route_margin_m=0.0,
    ),
    "podlaskie-066-097": Region(
        id="podlaskie-066-097", title="Podlasie 066-097", candidate="podlaskie-066-097",
        bbox=(707339, 589055, 709387, 591103), origin=(708363, 590079),
        teryt_powiat="2007", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 248)", min_route_margin_m=0.0,
    ),
    "podlaskie-075-124": Region(
        id="podlaskie-075-124", title="Podlasie 075-124", candidate="podlaskie-075-124",
        bbox=(725771, 644351, 727819, 646399), origin=(726795, 645375),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 249)", min_route_margin_m=0.0,
    ),
    "podlaskie-077-126": Region(
        id="podlaskie-077-126", title="Podlasie 077-126", candidate="podlaskie-077-126",
        bbox=(729867, 648447, 731915, 650495), origin=(730891, 649471),
        teryt_powiat="2004", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 250)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-135": Region(
        id="podlaskie-091-135", title="Podlasie 091-135", candidate="podlaskie-091-135",
        bbox=(758539, 666879, 760587, 668927), origin=(759563, 667903),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 251)", min_route_margin_m=0.0,
    ),
    "podlaskie-076-128": Region(
        id="podlaskie-076-128", title="Podlasie 076-128", candidate="podlaskie-076-128",
        bbox=(727819, 652543, 729867, 654591), origin=(728843, 653567),
        teryt_powiat="2805", teryt_powiat_extra=("2004",),
        status="WORKING_ASSUMPTION (Podlasie, karta 252)", min_route_margin_m=0.0,
    ),
    "podlaskie-093-138": Region(
        id="podlaskie-093-138", title="Podlasie 093-138", candidate="podlaskie-093-138",
        bbox=(762635, 673023, 764683, 675071), origin=(763659, 674047),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 253)", min_route_margin_m=0.0,
    ),
    "podlaskie-092-138": Region(
        id="podlaskie-092-138", title="Podlasie 092-138", candidate="podlaskie-092-138",
        bbox=(760587, 673023, 762635, 675071), origin=(761611, 674047),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 254)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-138": Region(
        id="podlaskie-091-138", title="Podlasie 091-138", candidate="podlaskie-091-138",
        bbox=(758539, 673023, 760587, 675071), origin=(759563, 674047),
        teryt_powiat="2001", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 255)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-061": Region(
        id="podlaskie-094-061", title="Podlasie 094-061", candidate="podlaskie-094-061",
        bbox=(764683, 515327, 766731, 517375), origin=(765707, 516351),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 256)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-061": Region(
        id="podlaskie-091-061", title="Podlasie 091-061", candidate="podlaskie-091-061",
        bbox=(758539, 515327, 760587, 517375), origin=(759563, 516351),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 257)", min_route_margin_m=0.0,
    ),
    "podlaskie-094-060": Region(
        id="podlaskie-094-060", title="Podlasie 094-060", candidate="podlaskie-094-060",
        bbox=(764683, 513279, 766731, 515327), origin=(765707, 514303),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 258)", min_route_margin_m=0.0,
    ),
    "podlaskie-091-059": Region(
        id="podlaskie-091-059", title="Podlasie 091-059", candidate="podlaskie-091-059",
        bbox=(758539, 511231, 760587, 513279), origin=(759563, 512255),
        teryt_powiat="2010", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 259)", min_route_margin_m=0.0,
    ),
    "podlaskie-112-112": Region(
        id="podlaskie-112-112", title="Podlasie 112-112", candidate="podlaskie-112-112",
        bbox=(801547, 619775, 803595, 621823), origin=(802571, 620799),
        teryt_powiat="2011", teryt_powiat_extra=(),
        status="WORKING_ASSUMPTION (Podlasie, karta 260)", min_route_margin_m=0.0,
    ),
}

TILE_SIZE_M = 2048.0
WORK_CRS = "EPSG:2180"
# Compound horizontal + vertical CRS of GUGiK NMT/NMPT/LiDAR (PL-1992 + PL-EVRF2007-NH).
HEIGHT_CRS = "EPSG:9651"   # EVRF2007-PL height (= GUGiK "PL-EVRF2007-NH")
COMPOUND_CRS = "EPSG:2180+9651"  # no single EPSG code exists for CS92 + EVRF2007-PL (checked in PROJ db)


def authored_sources(region_id: str) -> dict:
    p = Path(__file__).resolve().parents[2] / "Data" / "Regions" / region_id / "sources.authored.json"
    return json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}


def source_pins(region_id: str) -> dict:
    """ADR 0209: optional authored source pins of a region (Data/Regions/<id>/sources.authored.json), e.g.
    {"nmt_year": "2022"} = take that NMT survey year instead of the newest one. Empty dict when absent."""
    return authored_sources(region_id).get("pins", {})


def get(region_id: str) -> Region:
    try:
        return REGIONS[region_id]
    except KeyError:
        raise SystemExit(f"unknown region {region_id!r}; known: {', '.join(REGIONS)}") from None


def derive_tile(route_bounds: tuple[float, float, float, float], size: float = TILE_SIZE_M):
    """Square tile of `size` metres centred on route bounds; returns (bbox, origin)."""
    x0, y0, x1, y1 = route_bounds
    cx, cy = round((x0 + x1) / 2), round((y0 + y1) / 2)
    h = size / 2
    return (cx - h, cy - h, cx + h, cy + h), (float(cx), float(cy))


def route_for(region: Region):
    """Recompute the candidate route (OSM graph). Returns (node_path, coords, graph)."""
    import analyze_candidates as ac
    import osm_extract as oe
    layers = oe.load_layers()
    g, coords, snap = ac.build_graph(layers["roads"])
    cand = next(c for c in ac.CANDIDATES if c["id"] == region.candidate)
    path = ac.route_through(g, coords, snap, cand["waypoints"])
    return path, coords, g


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--derive", metavar="REGION_ID", help="recompute tile bbox from the route")
    a = ap.parse_args()
    if a.derive:
        r = get(a.derive)
        endpoints = Path(__file__).resolve().parents[2] / "Data/Regions" / r.id / "route_endpoints.json"
        exported = endpoints.with_name("route_start.json")
        if exported.is_file():
            route = json.loads(exported.read_text(encoding="utf8"))
            points = [(r.origin[0] + e, r.origin[1] + n) for e, n in route["points_en"]]
            print("route source: exported route_start.json")
        elif endpoints.is_file():
            route = json.loads(endpoints.read_text(encoding="utf8"))
            points = [route["start_epsg2180"], *route.get("via_epsg2180", []), route["end_epsg2180"]]
            print("route source: authored EPSG:2180 points")
        else:
            path, coords, _ = route_for(r)
            points = [coords[n] for n in path]
        xs, ys = zip(*points)
        rb = (min(xs), min(ys), max(xs), max(ys))
        bbox, origin = derive_tile(rb)
        print("route bounds", [round(v, 1) for v in rb])
        print("tile bbox", bbox, "origin", origin, "registered", r.bbox, r.origin)
        print("margins W/S/E/N", [round(v, 1) for v in (rb[0] - bbox[0], rb[1] - bbox[1], bbox[2] - rb[2], bbox[3] - rb[3])])
    else:
        for r in REGIONS.values():
            print(r.id, r.bbox, r.origin, r.status)


if __name__ == "__main__":
    main()
