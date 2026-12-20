# ADR 1066 — region `s8-zambrow-23`: S8 Jeżewo – Zambrów, odcinek 23 (etap 8)
Status: Proposed (zbudowany offline bez importu Win64, gałąź `tile-s8-zambrow-23-s25`), 2026-12-20. Do scalenia i odbioru w playerze przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166, ADR 0203 (siatka kafli), ADR 0209, ADR 0960.

## Kontekst
Kafel `s8-zambrow-23` jest ostatnim (23.) nowym kaflem korytarza etapu 8 planu Podlasia (`d67-etap8`, S8 Jeżewo – Zambrów). Zależność kolejki: `s8-zambrow-22` (szew wschodni `E = 719627`). Dane przygotowano w prywatnym stagingu z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-23` po odpięciu junctionów `Data/raw/{derived,gugik,osm}` wyłącznie w worktree.

## Decyzja
1. **Kafel i układ współrzędnych:** komórka `(-29, -10)` siatki ADR 0203, EPSG:2180 `[717579, 574719, 719627, 576767]` (2048 × 2048 m), kotwica `(718603.0, 575743.0)`, `origin.z = 128.63 m` (PL-EVRF2007-NH, EPSG:9651). Powiat rdzenia: TERYT `2014` (otoczenie `far_field`: `2014` i `2007`).
2. **Źródła offline i izolacja:** 15 plików skopiowano do prywatnego `Data/raw/{gugik,osm}` (429,46 MiB GUGiK + 74,32 MiB OSM), weryfikacja SHA-256 i rozmiarów względem `Data/SourceManifests/`: **15/15 OK**. Pipeline uruchomiono z `--offline-index`:
   - OSM: `podlaskie-261108.osm.pbf` (`© OpenStreetMap contributors`, ODbL 1.0).
   - NMT 1 m PL-EVRF2007-NH: `N-34-105-C-d-4-4` (`akt_data 2025-05-01`, `blad_sr_wys 0.04 m`, seria `82687`), `N-34-105-D-c-3-3`, `N-34-117-A-b-2-2`, `N-34-117-B-a-1-1` (`akt_data 2025-04-26`, `blad_sr_wys 0.12 m`, seria `82241`). Brak `sources.authored.json` (nie było pinu roku NMT).
   - Orto RGB 0,25 m (`2024-05-27`): te same cztery godła; wyłącznie referencja wyrównania i QA.
   - BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2014` (rdzeń + `far_field`) i `2007` (`far_field`).
3. **Trasa startowa (`route_endpoints.json` → `route_start.json`):** od węzła brzegowego szwu `s8-zambrow-22 / 23` `Bw186421948:1942878619-2012727867:0s` (`719627.0, 576007.709122`) do `n2012727867` (`717928.758, 575339.44`) tuż przed wiaduktem S8 (`1827,26 m`, 914 punktów co 2 m).

## Wyniki weryfikacji
- **Szew `s8-zambrow-22 / 23` (`E = 719627`):** 10 węzłów brzegowych w `roads.graph.json`. Obie jezdnie S8 zgodne z planem:
  - `tam` (`way 186421948`, wlot): `719627.0, 576007.709` (`dE = 0,000 m`, `dN = -0,000122 m`), kąt `19,45°`.
  - `powrot` (`way 190633579`, wylot): `719627.0, 575996.637` (`dE = 0,000 m`, `dN = -0,000410 m`), kąt `20,18°`.
  - Rozstaw osi na szwie: `11,072 m`.
- **Zachodnia krawędź (`E = 717579`):** 5 węzłów brzegowych, w tym obie jezdnie S8 (`w190633575` `575110,275`, `w190633581` `575123,708`).
- **Teren i styk roczników NMT:** `4 198 401 / 4 198 401` węzłów pokrytych (`missing_samples = 0`), zakres `114,24–135,11 m` (śr. `127,169 m`). Styk `NW (2025-05-01, 82687)` z `NE/SW/SE (2025-04-26, 82241)`: brak zakładki z ważnymi danymi; po sąsiednich węzłach `heightmap_2049.r16` (`n = 1832`) mediana `|dz| = 0,0300 m` (identyczna jak kontrola we wnętrzu NW `0,0300 m`), `p95 = 0,1600 m` (vs `0,1099 m`), `max = 1,2700 m` (vs `1,3598 m`). Orto `8192 × 8192`, `missing_pixels = 0`.
- **Mosty, HGV, budowa, woda:**
  - Dwa wiadukty S8 w rdzeniu na zachód od `end_epsg2180`: `w190633578` (`bridge=viaduct`, `layer=1`, `65,7 m` w grafie / przęsło `65,0 m`, 2 filary) i `w190633583` (`68,0 m` / przęsło `67,5 m`, 2 filary). Wysokości pomostów interpolowane z przyczółków (`confidence=low`, `nmt_nodes_replaced_under_decks = 1235`).
  - Ograniczenia na S8: 6 krawędzi `motorway` (`4476,6 m`), `lanes = 2`, `oneway = yes`, `maxspeed = 120`, `maxaxleload = 11.5`, `toll:hgv = yes` (override `s8-etoll-mainline-to-choroszcz-dp2287b`). Brak `hgv=no`, `maxweight`, `maxheight`, `construction`, `proposed`, `railway` w skanie PBF (`bbox + 100 m`). `turn_restrictions = 0`.
  - Woda: mimo braku flagi `water` w rejestrze, PBF zawiera 52 obiekty `waterway` (m.in. rzeka Dąb `622645812`), a `build_world` wygenerował siatkę brzegów (`banks: 167 072` tris) i kategorię wody w `mesh_budget` (`19 145–51 369` tris w kamerach trasy).
- **Budowa świata (`build_world.py --region s8-zambrow-23 --context --refresh-restrictions`, `1376,1 s`):**
  - 64 chunki GLB: `531,8 MiB` High / `239,4 MiB` Low; `far_field`: High `35 382` tris (`2,50 MB`) / Low `4 228` tris (`0,26 MB`).
  - `terrain walls > 0,15 m`: **0** (`max 0,0 m`).
  - `road consistency`: **4** off-route (`2 × lane_blind_end` na `w186421943` przy `j:n7357008349`, `2 × obstacle_in_lane` / `verge_grass` na `w804727611`), **0 na trasie**.
  - `road clearance`: `29 874` sprawdzonych, `violations_after = 0`.
  - `mesh_budget.frame_estimate`: max High `1 346 387` tris (`route_s0152`), max Low `458 273` tris (`route_s0761`) — oba w hipotezach `docs/06 §6`.
  - KRTG v2: `s8-zambrow-23_route.bytes` (`13 698 B`, 157 węzłów, 160 krawędzi, 6 `limit-tagged`, niecommitowane przed importem/.meta zgodnie z ADR 0166).
- **Testy budżetowe GIS (`wgpy.cmd -m pytest`):** `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py` → **75 passed, 2 skipped** (`134,64 s`).
- **Kontrola wizualna danych wejściowych:** obejrzano `ortho_graph_overlay.jpg` (osie S8, drogi poprzecznej pod wiaduktami, drogi wojewódzkiej/powiatowej i ronda pokrywają się z ortofoto GUGiK 2024) oraz `heightmap_hillshade.jpg` (brak szwów między arkuszami NMT, ciągła dolina Dębu i przekop pod wiaduktami).

## Znalezione problemy / otwarte kwestie
1. **Brak dopasowania ID BDOT10k 2014 do LoD1 2024 / LoD2 2017:** w powiecie `2014` (zambrowski) `OT_BUBD_A` ma przeładowane UUIDv1 (`11ef`), podczas gdy LoD1 2024 używa UUIDv4 (`wersjaId=2022-10-27`), a LoD2 2017 Oracle GUID (`wersjaId=2013-01-01`). Ponieważ `tools/worldgen/buildings.py` łączy wyłącznie po ID, **0 / 452** budynków BDOT10k w rdzeniu i **0 / 2740** w `far_field` dostało wysokości LoD (wszystkie przeszły na `bdot10k_storeys` / `default` / `WORKING_VALUE`). Do naprawy osobnym zadaniem przez fallback przestrzenny w `buildings.py`.
2. **Brak flagi `water` w rejestrze:** rzeka Dąb i cieki generują siatkę brzegów i wodę — do weryfikacji przy odbiorze `High clear/overcast`.
3. **Import Win64 / odbiór playera / visual-qa:** oczekuje na uzgodnienie z liderem. Status regionu do odbioru w playerze pozostaje niezatwierdzony (`UNVERIFIED`).
4. **Nośność mostów i ograniczenia przy węzłach poza PBF:** pozostają `UNVERIFIED` zgodnie z planem `d67-etap8`.

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-23 --offline-index
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-23-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-23 --check-route
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-23 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-23
  & $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
  pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-23-s25
}
```
