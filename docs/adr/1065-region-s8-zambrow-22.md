# ADR 1065 — region `s8-zambrow-22`: S8 Jeżewo – Zambrów, odcinek 22 (węzeł Zambrów Wschód i szew nad Dębem)

Status: Proposed (agent `tile-s8-zambrow-22-s25`, gałąź `tile-s8-zambrow-22-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0210 (woda), ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-22` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8 Jeżewo – Zambrów, zależność kolejki:
`s8-zambrow-21`). Obejmuje 1,95 km jezdni S8 w stronę Zambrowa i 1,97 km w stronę Jeżewa, **węzeł Zambrów Wschód**
(łącznice `motorway_link` typu trąbka na `ul. Białostocką` / `secondary`), dwie pary wiaduktów S8, północną dolinę
**rzeki Dąb** oraz **szew 21/22 przecinający oba pomosty S8 nad Dębem** (`osm_way=253656373` i `253656365`).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-28,-10)`, `EPSG:2180` bbox `[719627, 574719, 721675, 576767]`
   (2048 × 2048 m), kotwica `(720651.0, 575743.0)`, wysokość kotwicy z NMT `origin.z = 130.14 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data\raw\{derived,gugik,osm}` przez
   `cmd /c rmdir` (dane main nienaruszone; pozostałe junctiony `fab`, `gugik-wave21`, `mapillary`, `nmt-grajewo-2025`,
   `refs` nietknięte). Skopiowano 15/15 plików (470,08 MB) z `F:\kamion-archiwum\cache-prep\s8-zambrow-22` do prywatnego
   `Data/raw/`: 4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf` oraz BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów
   `2014` i `2013`. Zweryfikowano SHA-256 względem manifestów `Data/SourceManifests/`: **15/15 OK (`bad: 0`)**.
   Brak `sources.authored.json` (brak pinu NMT; `ingest.py` potwierdził accepted offline index i prywatny PBF).
   Wykonano `build_region.py --region s8-zambrow-22 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty:** `teryt_powiat: '2014'` (kafel i `far_field`); powiat `2013` wyłącznie w `far_field` (zgodnie z
   `paczki-powiatowe.csv`).
4. **Woda (ADR 0210):** włączona (`water.enabled: true`), `water_sources.json` obejmuje rzekę Dąb (`OT_SWRS_L` oraz OSM
   `waterway=river`, m.in. `622645815`, `622645812`, `622645813`, `622645824`, `622645834`, `622645842`, `622645844`,
   `257958689`, `1444238296`), 5 stawów BDOT10k `OT_PTWP_A` i 3 zbiorniki OSM (`653069259`, `653069260`, `1043263363`).
   W `build_world`: **6 ciał wodnych, 21 145 węzłów, arkusz wody `26 054 m²`, `10 183` tris**, `bed_nodes=18 207`,
   `bed_lowered_m_max=2,15 m`, `bank_nodes_lowered=8 771`, `water_nodes_kept_by_road=171`.
5. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oczekują na
   uzgodnienie z liderem. Odbiór playera **oczekujący**. Plik
   `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-22_route.bytes` (`12,4 KB`, KRTG v2) wygenerowany
   lokalnie, ale niecommitowany (zgodnie z ADR 0166 i zakresem oddania).

## Dane, styki NMT, budynki i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-22`, 2025, `PL-EVRF2007-NH`):** 4 arkusze `N-34-105-D-c-3-3`,
  `N-34-105-D-c-3-4`, `N-34-117-B-a-1-1`, `N-34-117-B-a-1-2` — wszystkie z daty nalotu **`2025-04-26`**.
  `2049×2049`, `missing_samples=0`, zakres `115,65–135,78 m` (śr. `128,666 m`, trasa `121,68–129,03 m`).
- **Styki roczników NMT z sąsiadami:**
  - `s8-zambrow-21` ↔ `s8-zambrow-22` (N, `y=576767`): współdzielone `N-34-105-D-c-3-3` i `N-34-105-D-c-3-4` (`2025-04-26`).
  - `s8-zambrow-22` ↔ `s8-zambrow-23` (W, `x=719627`): współdzielone `N-34-105-D-c-3-3` i `N-34-117-B-a-1-1` (`2025-04-26`).
  - Brak rozbieżności roczników NMT na obu szwach (`rzędne-szwów.csv`: `0,0 / 0,0 / 0,0`).
- **ORTO (`wave-offline-orto-s8-zambrow-22`, RGB 0,25 m):** 4 arkusze `2024-05-27`, `8192×8192`,
  `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zakres ekstraktu OSM (`audit_inputs.json`):** `tile_wgs84=[22.27355, 52.99195, 22.30543, 53.01118]` —
  `tile_inside_extract=True`. Natomiast `farfield_wgs84=[22.20826, 52.95249, 22.37088, 53.05059]` wystaje na samym
  południu o `~0,0075°` (~830 m) poza `osm_extract.BBOX_WGS84=[22.19, 52.96, 23.65, 53.66]` (`farfield_inside_extract=False`).
  Nie dotyka to rdzenia kafla ani trasy S8; `osm_extract.py` nie był zmieniany (poza zakresem oddania).
- **Graf dróg (`build_region`):** `87` węzłów, `86` krawędzi (`motorway`: 20 / `3 917,99 m`, `motorway_link`: 9 /
  `1 935,84 m`, `secondary`: 5 / `672,13 m`, `tertiary`: 18 / `4 960,11 m`, `residential`: 16 / `3 281,91 m`,
  `unclassified`: 7 / `1 605,61 m`, `service`: 11 / `2 624,30 m`). 18 krawędzi brzegowych.
- **Budynki:** `178` (`bdot10k`: 165, `osm`: 13). Źródła wysokości: **`bdot10k_storeys: 162`**, `default: 14`,
  `osm_levels: 2`, **`gugik_lod1_2024: 0`**, **`gugik_lod2_2017: 0`** (pomimo obecności SRS w `buildings.geojson`:
  `lod1` EPSG:2180/9651, `lod2` EPSG:2180/PL-KRON86-NH — do sprawdzenia w osobnym zadaniu dla powiatu `2014`). Wysokości:
  `p50=4,5 m`, `max=10,5 m`.
- **Mosty, kolej, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - **7 mostów** (wszystkie obecne w grafie i OSM):
    - na szwie `21/22` (N, `y=576767`): S8 `253656373` (tam, `2,319 m` w kaflu), S8 `253656365` (powrót, `14,115 m` w kaflu)
      oraz lokalny `tertiary` `253656392` (`20,036 m`);
    - wiadukt S8 `253656360` (tam, `48,652 m`, 2 pasy) / `253656366` (powrót, `48,007 m`, 3 pasy);
    - wiadukt S8 `186421947` (tam, `40,995 m`, 3 pasy) / `186421945` (powrót, `41,410 m`, 2 pasy).
  - **0 tuneli, 0 linii kolejowych, 0 budów (`highway=construction`/`proposed`, `landuse=construction`).**
  - **HGV / ograniczenia:** wszystkie odcinki S8 w kaflu mają `maxaxleload=11.5`, brak `hgv=no`, `maxweight`, `maxheight`.
    Poza głównym ciągiem S8: **`way 253712410` (`unclassified`) ma `maxheight=3`** (istotne dla zestawów wysokich!),
    węzeł `8909876756` (`721519.01, 574919.43`) ma `barrier=gate`.
  - **4 relacje `turn_restrictions`** (odświeżone `--refresh-restrictions`, wszystkie `hgv_only=false`):
    `4760475` (`only_straight_on`, `from_way=null` → `unmapped` w KRTG), `12093885`, `12093886`, `15044507` (`no_u_turn`).
    Dopuszczalność ruchu HGV w terenie i nośność konkretnych obiektów pozostają **UNVERIFIED**.

## Szwy planu i przejazd dwukierunkowy
- **`s8-zambrow-21 → s8-zambrow-22` (N, `y=576767`, oba pomosty S8 nad Dębem):**
  - tam: plan `(721410.819432, 576767.0)` vs graf `Bw253656373:1942878648-1942878646:0s`
    `(721410.819, 576767.0, z=122.79)`, `Δ = 0,0004 m`, `way=253656373`, `motorway`, `lanes=2`, `oneway=yes`, `bridge=yes`, `dir=out`.
  - powrót: plan `(721427.343741, 576767.0)` vs graf `Bw253656365:1961405029-1942878650:0e`
    `(721427.344, 576767.0, z=120.63)`, `Δ = 0,0003 m`, `way=253656365`, `motorway`, `lanes=2`, `oneway=yes`, `bridge=yes`, `dir=in`.
- **`s8-zambrow-22 → s8-zambrow-23` (W, `x=719627`):**
  - tam: plan `(719627.0, 576007.709122)` vs graf `Bw186421948:1942878619-2012727867:0e`
    `(719627.0, 576007.709, z=127.17)`, `Δ = 0,0001 m`, `way=186421948`, `motorway`, `lanes=2`, `oneway=yes`, `dir=in`.
  - powrót: plan `(719627.0, 575996.637410)` vs graf `Bw190633579:2012727861-3140537608:0s`
    `(719627.0, 575996.637, z=127.31)`, `Δ = 0,0004 m`, `way=190633579`, `motorway`, `lanes=2`, `oneway=yes`, `dir=out`.
- **Trasa dwukierunkowa na grafie skierowanym (`check_routes.py`):**
  - TAM (`21→23`): **`1 948,763 m`**, 10 krawędzi (`motorway`), mosty `[253656373, 253656360, 186421947]`
    (plan `przejazd.csv`: `1 948,762 m`, `Δ = 0,001 m`).
  - POWRÓT (`23→21`): **`1 969,229 m`**, 10 krawędzi (`motorway`), mosty `[186421945, 253656366, 253656365]`
    (plan `przejazd.csv`: `1 969,229 m`, `Δ = 0,000 m`).
- `build_world --check-route`: **`s8-zambrow-22: trasa OK (11 węzłów)`**.
- `export-route.py`: **`975 points, 1948 m -> Data/Regions/s8-zambrow-22/route_start.json`**.
- Sąsiedzi `s8-zambrow-21` i `s8-zambrow-23` są jeszcze `definition_only` — porównanie meshy i pełne `qa/seams.py` po ich zbudowaniu.

## Wyniki `build_world`, QA i testy
- `build_world.py --region s8-zambrow-22 --context --refresh-restrictions` pod slotem `heavy` (zwolniony w `finally`):
  **exit 0, `934,6 s` (15m 34s)**.
- Chunki: **64 GLB High (`412 MiB`) / 64 Low (`145 MiB`)**; `far_field`: High **`40 203` tris** / Low **`4 525` tris**
  (manifest `Data/SourceManifests/s8-zambrow-22-far-field.manifest.json`).
- `road_clearance`: `7 857` sprawdzonych, `shifted=38`, `lowered=2`, `shifted_lowered=30`, `removed=12`,
  **`removed_final=0`, `violations_after=0`**.
- `terrain_walls_qa.json`: **2 ściany > 0,15 m** (obie `steep_grass:verge_grass` na krawędzi N `n≈1024`, `e≈747`,
  max **`0,664 m`**).
- `road_consistency_qa.json`: **2 przypadki, `on_route={}` (0 na trasie!)** — `arrow_no_exit` (`w751860170`, `turn_lanes=right`)
  oraz `obstacle_in_lane` (`w253656392`/`w184472571`, most `tertiary` na krawędzi N).
- `route_obstacles.py --tiles s8-zambrow-22`: `route_start` 1948,2 m — **`colliders: 0`, `visual: 0`, `no_surface_samples: 3`**.
- Estymacja budżetu klatki (`streetscape_qa.json` `mesh_budget.frame_estimate`):
  - `route_s0162`: High `1 120 230` / Low **`440 848`** tris (66 mat.)
  - `route_s0487`: High **`1 162 086`** / Low `438 995` tris (71 mat.)
  - `route_s0812`: High `974 386` / Low `356 552` tris (67 mat.)
  - `route_s1137`: High `857 221` / Low `301 451` tris (64 mat.)
  - `route_s1462`: High `751 487` / Low `227 545` tris (56 mat.)
  - `route_s1786`: High `318 387` / Low `90 317` tris (37 mat.)
  (W normie względem hipotez `docs/06` §6: High ≤ 1,5–2,0 mln, Low ≤ 400–600 tys. tris; do pomiaru w playerze Win64.)
- **QA wizualne offline (obejrzane):** `junction_topview` (8 widoków w `artifacts/tile-s8-zambrow-22-s25/junctions/`):
  szwy `21/22` i `22/23`, obie pary wiaduktów S8 i 4 węzły łącznic węzła Zambrów Wschód + 4 mapy `qa_report`
  (przeniesione do `artifacts/tile-s8-zambrow-22-s25/map/`). Geometria, pasy, kliny P-21 i strzałki P-8 zgadzają się
  z ortofoto GUGiK 2024; drobna uwaga wizualna przy rozwidleniu ramp w `s8_link_n1949607747.jpg` (lewy górny róg) oraz
  minimalne wypustki barier na krawędzi N przy pomoście `253656373`.
- **Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py
  tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`):** **`75 passed, 2 skipped` w `124,29 s`**.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oraz przejazd obu szwów (`21/22` nad rzeką Dąb i
   `22/23`) w obie strony w playerze — po uzgodnieniu z liderem. **Odbiór playera oczekujący.**
2. Zbadanie `no_surface_samples=3` na `route_start` oraz `obstacle_in_lane` na sąsiednim moście `tertiary` `253656392`
   przy krawędzi N (wspólnie z `s8-zambrow-21`).
3. Sprawdzenie dlaczego `gugik_lod1_2024` i `gugik_lod2_2017` dały 0 dopasowań wysokości w powiecie `2014`
   (obecnie 162/178 budynków z `bdot10k_storeys`).
4. Sprawdzenie drobnego przecięcia krawędzi łącznic w lewym górnym rogu `s8_link_n1949607747.jpg`.
5. Południowy kraniec `far_field` (`52.95249`) wychodzi ~830 m poza `osm_extract.BBOX_WGS84` (`52.96`) — do uwzględnienia
   przy ewentualnej aktualizacji okna ekstraktu OSM.
6. Relacja `turn_restriction` `4760475` (`from_way=null`, `unmapped` w KRTG) oraz weryfikacja nośności mostów i ruchu HGV.
