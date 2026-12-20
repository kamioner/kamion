# ADR 1063 — region `s8-zambrow-20`: S8 Jeżewo – Zambrów, odcinek 20 (etap 8)
Status: Proposed (zbudowany offline bez importu Win64, gałąź `tile-s8-zambrow-20-s25`), 2026-12-20. Do scalenia i odbioru w playerze przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166, ADR 0203 (siatka kafli), ADR 0209, ADR 0211 (tunele), ADR 0960.

## Kontekst
Kafel `s8-zambrow-20` jest 20. nowym kaflem korytarza etapu 8 planu Podlasia (`d67-etap8`, S8 Jeżewo – Zambrów). Zależność kolejki: `s8-zambrow-19` (szew północny `N = 578815`); kolejny kafel w łańcuchu: `s8-zambrow-21` (szew zachodni `E = 721675`). Dane przygotowano w prywatnym stagingu z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-20` po odpięciu junctionów `Data/raw/{derived,gugik,osm}` wyłącznie w worktree (`cmd /c rmdir`, main nietknięty).

## Decyzja
1. **Kafel i układ współrzędnych:** komórka `(-27, -9)` siatki ADR 0203, EPSG:2180 `[721675, 576767, 723723, 578815]` (2048 × 2048 m), kotwica `(722699.0, 577791.0)`, `origin.z = 130.11 m` (PL-EVRF2007-NH, EPSG:9651). Powiat rdzenia i otoczenia: TERYT `2014`.
2. **Źródła offline i izolacja:** 12 plików skopiowano do prywatnego `Data/raw/{gugik,osm}` (`411 350 175 B` = `392,29 MiB`), weryfikacja SHA-256 i rozmiarów względem `Data/SourceManifests/`: **12/12 OK, 0 FAIL**. Pipeline uruchomiono z `--offline-index`:
   - OSM: `podlaskie-261108.osm.pbf` (`© OpenStreetMap contributors`, ODbL 1.0), wewnątrz `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`.
   - NMT 1 m PL-EVRF2007-NH: `N-34-105-D-c-3-2`, `N-34-105-D-c-4-1`, `N-34-105-D-c-4-3` (`akt_data 2025-05-01`, `blad_sr_wys 0.04 m`, seria `82687`) oraz `N-34-105-D-c-3-4` (`akt_data 2025-04-26`, `blad_sr_wys 0.12 m`, seria `82241`). Brak `sources.authored.json` (brak pinu roku NMT).
   - Orto RGB 0,25 m (`2024-05-27`): te same cztery godła; wyłącznie referencja wyrównania i QA.
   - BDOT10k / LoD1 2024 / LoD2 2017 dla powiatu `2014`.
3. **Trasa startowa (`route_endpoints.json` → `route_start.json`):** od węzła brzegowego szwu północnego `s8-zambrow-19 / 20` `(723405.521, 578815.0)` (`way 461156605`) przez `(722338.950328, 577909.035326)` do węzła brzegowego szwu zachodniego `s8-zambrow-20 / 21` `(721675.0, 577043.327)` (`way 183873238`): **`2497,22 m`**, `1249` punktów co `2 m`.

## Wyniki weryfikacji
- **Szew północny `s8-zambrow-19 / 20` (`N = 578815`):** 5 węzłów brzegowych w `roads.graph.json` (dwie jezdnie S8, `tertiary` ×2, `service` ×1). Obie jezdnie S8 zgodne z planem:
  - `tam` (`way 461156605`, wlot): `(723405.521, 578815.000)`, `dE = -0,0004 m`, `dN = 0,0000 m`, kąt `49,59°`.
  - `powrot` (`way 461156606`, wylot): `(723434.339, 578815.000)`, `dE = -0,0004 m`, `dN = 0,0000 m`, kąt `49,79°`.
  - Rozstaw osi na szwie: **`28,818 m`** (plan: `28,818 m`).
- **Szew zachodni `s8-zambrow-20 / 21` (`E = 721675`):** 7 węzłów brzegowych w `roads.graph.json` (dwie jezdnie S8, `tertiary` ×3, `service` ×2). Obie jezdnie S8 zgodne z planem:
  - `tam` (`way 183873238`, wylot): `(721675.000, 577043.327)`, `dE = 0,0000 m`, `dN = 0,0000 m`, kąt `51,47°`.
  - `powrot` (`way 253656379`, wlot): `(721675.000, 577026.485)`, `dE = 0,0000 m`, `dN = -0,0004 m`, kąt `51,94°`.
  - Rozstaw osi na szwie: **`16,842 m`** (plan: `16,842 m`).
  - Pozostałe krawędzie: `S` = 2, `E` = 2. Łącznie graf: **54 węzły, 50 krawędzi** (`13 223,57 m`: `tertiary 5035,28 m`, `motorway 5026,71 m`, `service 3084,14 m`, `unclassified 77,44 m`).
- **Teren i styk roczników NMT:** `2049 × 2049` (`missing_samples = 0`), zakres `119,83–142,42 m` (śr. `130,703 m`). Styk SW `82241` (`2025-04-26`) z NW/SE `82687` (`2025-05-01`, indeksy `i_seam = 527, j_seam = 859`):
  - Poziomy SW/NW (`n = 528`): mediana `|dz| = 0,0198 m` (kontrola NW: `0,0198 m`), `p95 = 0,0698 m` (vs `0,0800 m`), `max = 0,1500 m` (vs `0,2099 m`).
  - Pionowy SW/SE (`n = 1190`): mediana `|dz| = 0,0202 m` (kontrola SE: `0,0250 m`), `p95 = 0,1500 m` (vs `0,1056 m`), `max = 0,7102 m` (vs `0,5102 m`).
  - Łącznie (`n = 1718`): mediana `|dz| = 0,0202 m`, `p95 = 0,1099 m`, `max = 0,7102 m`. Brak widocznego szwu na `heightmap_hillshade.jpg`.
  - Orto: `8192 × 8192`, `missing_pixels = 0`.
- **Mosty, przejście dla zwierząt (ekodukt), HGV, budowa, woda:**
  - **Wiadukty (`roads_qa.json`):** 3 przęsła w rdzeniu nad drogą poprzeczną (po 2 filary, `confidence = low`, wysokość interpolowana z przyczółków):
    - S8 `c:w183873236:1942878674-1942878670` (`way 461139242`): `80,5 m` (w grafie `80,80 m`).
    - S8 `c:w253656379:1942878650-1942878672` (`way 461139244`): `81,5 m` (w grafie `81,95 m`).
    - `tertiary` `c:w461139237:4566836573-2595557894` (`way 461139239`): `62,0 m` (w grafie `62,79 m`).
  - **Przejście dla zwierząt / zielony most (`tunnel0`, ADR 0211):** OSM taguje S8 (`461145067` `73,38 m`, `688420894` `75,45 m`), `service` (`688420892` `81,19 m`) i `tertiary` (`688420898` `82,52 m`) jako `tunnel=yes, layer=-1`. Generator wygenerował `tunnel0`: `footprint_m2 = 5439`, `clearance_m = 4,7 m`, `cover_m = [2,89, 3,86] m`, `nodes_lowered = 3526`, `max_drop_m = 5,81 m`, `cover_tris = 14 528`, **`wall_gaps = []`**.
  - **Ograniczenia na S8:** 15 krawędzi `motorway` (`5026,71 m`), `lanes = 2`, `oneway = yes`, `maxspeed = 120`, `width = 10,0 m`, `maxaxleload = 11.5`, `toll:hgv = yes`. Przejazdy awaryjne `1444238307` (`25,23 m`) i `1444238308` (`33,10 m`) mają `access = no`. Skan PBF (`bbox + 100 m`): **0** `hgv=no`, **0** `maxweight`, **0** `maxheight`, **0** `construction`, **0** `proposed`, **0** `railway`, **0** `turn_restrictions`.
  - **Woda:** mimo braku flagi `water` w rejestrze, PBF zawiera 57 obiektów `waterway` (w tym rzekę Dąb), a `mesh_budget.frame_estimate` notuje kategorię `water: 4200` tris na High (`0` na Low).
- **Budowa świata (`build_world.py --region s8-zambrow-20 --context --refresh-restrictions`, `872,1 s`):**
  - 64 chunki GLB: **`368,02 MiB` High / `104,43 MiB` Low**.
  - `far_field`: **`48 590` tris (`3,22 MiB`) High / `4 860` tris (`0,26 MiB`) Low** (`1093` budynki, `366` poligonów lasu, `88` linii energetycznych).
  - `terrain walls > 0,15 m`: **`0` (`max 0,0 m`)**.
  - `road consistency`: **`5` przypadków `obstacle_in_lane` (`what: "none"`), `0` na trasie** — wszystkie 5 potwierdzone wizualnie na krawędzi kafla (`n = 1023.82..1023.91` na szwie N oraz `e = -1023.85` na szwie W, artefakt przycinania).
  - `road clearance`: `59 496` sprawdzonych, **`violations_after = 0`**.
  - `mesh_budget.frame_estimate`: max High **`1 377 422` tris** (`route_s0468`), max Low **`410 307` tris** (`route_s0156`) — oba w hipotezach `docs/06 §6` (High ≤ 1,5–2 mln, Low ≤ 400–600 tys.).
  - KRTG v2: `s8-zambrow-20_route.bytes` (`5750 B`, 54 węzły, 50 krawędzi, 15 `oneway`, 15 `limit-tagged`, niecommitowane przed importem/.meta zgodnie z ADR 0166).
- **Testy budżetowe GIS (`wgpy.cmd -m pytest`):** `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py` → **`75 passed, 2 skipped` (`121,31 s`)**.
- **Kontrola wizualna danych i siatek GLB (≤ 960 px):** obejrzano `heightmap_hillshade.jpg`, `ortho_graph_overlay.jpg` oraz 5 paneli porównawczych GLB High vs ortofoto GUGiK 2024 (`01_seam_19_20.jpg`, `02_tunnel0_ecoduct.jpg`, `03_viaduct_s8.jpg`, `04_seam_20_21.jpg`, `05_full_s8_village_edge.jpg`).

## Znalezione problemy / otwarte kwestie
1. **Brak dopasowania ID BDOT10k 2014 do LoD1 2024 / LoD2 2017 (jak ADR 1066):** w powiecie `2014` **0 / 184** budynków BDOT10k w rdzeniu (wszystkie `184 bdot10k_storeys`, `10 osm default`) i **0 / 1093** w `far_field` (`630 WORKING_VALUE-bdot-storeys-typology`, `463 WORKING_VALUE-osm-storeys-typology`) uzyskało wysokości LoD. Do naprawy osobnym zadaniem (fallback przestrzenny w `buildings.py`).
2. **Wygląd przejścia dla zwierząt `tunnel0` (backlog szlifu wizualnego):** na ortofoto GUGiK 2024 ekodukt ma łukowe mury oporowe i trawiasty nasyp; w GLB wygenerowano prostokątny strop tunelowy (ADR 0211, bezpieczny prześwit `4,7 m`, brak luk w ścianach). Do oceny podczas odbioru `High clear/overcast`.
3. **Brak flagi `water` w rejestrze:** rzeka Dąb i 56 cieków w PBF; `frame_estimate` pokazuje `water: 4200` tris na High.
4. **Artefakty krawędziowe `road_consistency`:** 5 × `obstacle_in_lane` (`what: "none"`) dokładnie 0,1–0,2 m od krawędzi szwów N i W — do potwierdzenia po połączeniu z `s8-zambrow-19` i `s8-zambrow-21`.
5. **Import Win64 / odbiór playera / visual-qa:** oczekuje na uzgodnienie z liderem (`UNVERIFIED`). Nośność mostów i ograniczenia poza PBF pozostają `UNVERIFIED` zgodnie z planem `d67-etap8`.

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-20 --offline-index
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-20-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-20 --check-route
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-20 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-20
  & $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
  pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-20-s25
}
```
