# ADR 0971 — DK19 Wasilków – Sokółka, odcinek 12 (`dk19-sokolka-12`)

Status: Proposed (agent `tile-dk19-sokolka-12-s25`, gałąź `tile-dk19-sokolka-12-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C, `.bytes` niecommitowane), ADR 0209 (pin NMT i kamery szwów), ADR 0960 (luki NMT/PRG), ADR 0970 (`dk19-sokolka-11`), ADR 0972 (`dk19-sokolka-13`), plan `Data/Plans/d67-etap9/PLAN.md`.

## Decyzja

Kafel `dk19-sokolka-12` budujemy na siatce ADR 0203: EPSG:2180 bbox [789259, 613631, 791307, 615679], kotwica (790283, 614655), komórka (6, 9), TERYT 2002 + 2011. Wysokość z NMT PL-EVRF2007-NH, cykl 2025 z pinem w `sources.authored.json` (`nmt_year: "2025"`). Flagi `rail` i `water` nie są włączone (0 kolei i 0 wód w PBF bbox+100 m). **Odbiór playera Win64 (import + visual-qa High clear/overcast) pozostaje oczekujący** do uzgodnienia z liderem.

## Dane, staging i pomiary

- **Staging prywatny:** cache `F:\kamion-archiwum\cache-prep\dk19-sokolka-12` (tylko odczyt), zweryfikowano 19/19 plików (rozmiar + SHA-256) względem `Data/SourceManifests`. Odpięto junctiony `Data/raw/{gugik,osm,derived}` (`cmd /c rmdir`, main nietknięty), skopiowano dane do prywatnego `Data/raw` oraz kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d{,_v1}.pkl` (101 898 964 B).
- **NMT i orto:** 6/6 arkuszy NMT (`N-34-107-B-a-2-1..4`, `N-34-107-B-b-1-1`, `N-34-107-B-b-1-3`) ma rocznik `2025-05-21`, brak styków mieszanych roczników (zgodne z pinem `2025` i sąsiadami `11`/`13`). Brak luk: `missing_samples=0` w rdzeniu (2049×2049 = 4 198 401) i `0` w rdzeniu + margines 32 m (2113×2113 = 4 464 769). Rzędne 139,32–174,99 m (śr. 146,978 m), kotwica `origin.z=144,33 m`. Orto 2024 RGB 0,25 m (6/6 arkuszy z `2024-05-26`): 8192×8192 px, `missing_pixels=0 / 67 108 864`.
- **Zakres OSM:** kafel WGS84 (lon 23,34371–23,37625 E, lat 53,30751–53,32699 N) mieści się wewnątrz nagłówka PBF `podlaskie-261108.osm.pbf` `[21.58465, 52.27112, 24.31467, 55.08646]`.
- **`build_region --offline-index` (39 s, exit 0):** 2 węzły, 1 krawędź (`w278995108:5476342275-2083364299`, `osm_way=278995108`, DK19 `trunk`, `ref=19`, 510,41 m, 2 pasy, `oneway=no`, `surface=asphalt`, `maxspeed=90`, `maxaxleload=11.5`, szer. BDOT10k 7,0 m / `dist_m=0.82 m`), 0 budynków w rdzeniu. Uwaga: `build_region` zdjął flagę `definition_only: true` i przepisał sekcję `rebuild:` na komendy online (stan jak w `dk19-sokolka-11`); status do odbioru lidera pozostaje roboczy.

## Szwy i audyt PBF

| Szew | Węzeł EPSG:2180 | Różnica vs sąsiad (XY / Z) | Odch. od planu | Kąt od norm. (plan) | Narożnik (plan) |
|---|---|---:|---:|---:|---:|
| `11→12` | `789259.000, 615314.650`, z=`152,74 m` | `0,000000 m` / `+0,0000 m` | `0,000287 m` | `45,38°` (`45,38°`) | `364,350 m` (`364,350 m`) |
| `12→13` | `789616.446, 615679.000`, z=`150,41 m` | `0,000000 m` / `+0,0000 m` | `0,000192 m` | `44,37°` (`44,37°`) | `357,446 m` (`357,446 m`) |

Rozstaw na obu szwach `0,000 m`, atrybuty DK19 identyczne w `11`, `12` i `13` (`way 278995108`, `trunk`, 2 pasy, `maxspeed=90`, `maxaxleload=11.5`, `asphalt`, BDOT `width=7.0 m`). W `roads_qa.json` zapisano `seam_tapers` na styku z `dk19-sokolka-13`: `width_own=8.0`, `width_other=8.0`, `width_seam=8.0`, korekta osi `0,25 m` na długości `12,5 m` w kaflu.

Audyt PBF (bbox + 100 m):
- `highway=construction`: **0**.
- Mosty/tunele istniejące: **0** (1 obiekt `way 780955126`, `highway=proposed`, `proposed=path`, `bridge=yes`, `description="Przejście dla zwierząt"`, 81,9 m od DK19 — nieistniejący obiekt planowany).
- Kolej: **0**. Woda/mokradła: **0**. Budynki: **0**. Relacje `restriction`: **0**.
- Pozostałe drogi: 6× `track`, 1× `proposed`.
- Ograniczenia HGV na `way 278995108`: brak tagów `hgv=no`, `maxweight`, `maxheight`; jest `maxaxleload=11.5` oraz **`maxspeed:hgv=70`, `maxspeed:trailer=70`, `maxspeed:bus=70`** przy ogólnym `maxspeed=90`. W `route_start.json` eksport ma ogólne `90 km/h` — obsługę limitu dla ciężarówki należy sprawdzić w playerze (jak w ADR 0972). Oznakowanie w terenie `UNVERIFIED`.

## Build świata, trasa i testy

- `build_world.py --region dk19-sokolka-12 --context --refresh-restrictions` (slot `heavy` 2/5, zwolniony w `finally`): **468,9 s** (402,7 s wewn.), **64 GLB: 297 MiB High / 50 MiB Low**. `far_field`: **85 510 High / 10 631 Low tris** (228 budynków, 564 poligony lasów, 40 linii energetycznych, 27 słupów; 184 budynki wykluczone przez deduplikację streamingu). Prywatny `Data/raw/derived/dk19-sokolka-12`: 468,6 MiB.
- `terrain_walls_qa`: **0** ścian > 0,15 m (`max=0.0`, `p99=0.0`). `verge_strips`: `skirt=0`, `steep_grass=3` (worst `[-678.6, 1023.9]` przy północnym szwie).
- `road_consistency_qa`: **0** przypadków (1530 próbek pasów, 25 propów). `road clearance`: `violations_after=0` (sprawdzono 277 828 drzew).
- Oznakowanie i wyposażenie: `P-1 centre line: 1`, `P-7b edge line: 2`, bariery nasypowe `296 m` (maks. spadek 3,55 m), słupki U-1a `7`, znaki prędkości `2`, latarnie `lamp_11m: 14` (regułowo w korytarzu leśnym — do weryfikacji wizualnej w playerze).
- Trasa (`--check-route` + `export-route.py`): w przód `11→12→13` OK (**2 węzły**), `route_start.json` **256 pkt / 510,39 m** bez duplikacji węzłów. Wstecz (testowy swap start/end) zwrócił 4 węzły przez wewnętrzny `via` na pojedynczej krawędzi (efekt jak w ADR 0972; oryginalny plik zachowany). `reachability`: 1 silnie spójna składowa (2/1, off-reach 0/0). `route_obstacles.py`: `510 m, colliders 0, visual 0, no-surface 0`.
- Testy budżetowe GIS (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`): **75 passed, 2 skipped w 99,48 s**.

## Kontrola ortofoto i otwarte uwagi do odbioru playera

Na 4 nakładkach z ortofoto GUGiK 2024 (`artifacts/tile-dk19-sokolka-12-s25/*.jpg`) oś DK19 i linia prawego pasa pokrywają się ze znakowaniem poziomym na obu szwach (`11→12` i `12→13`), bariery nasypowe trzymają się skarpy. Uwagi otwarte do oceny w Unity/playerze (niepoprawiane bez odbioru):
1. Na ortofoto widać szerokie **utwardzone pobocza** poza linią krawędziową `P-7b` (nasza jezdnia ma 8,0 m wg clampu PTB2022 z BDOT 7,0 m).
2. **14 latarni `lamp_11m`** ustawionych regułowo w korytarzu leśnym — do weryfikacji w High clear/overcast (czy występują w terenie — `UNVERIFIED` na orto 0,25 m).
3. `verge_strips` `steep_grass: 3` oraz `seam_tapers` (`0,25 m` na `12,5 m`) przy północnym szwie z `dk19-sokolka-13`.
4. Obsługa `maxspeed:hgv=70` / `maxspeed:trailer=70` vs ogólne `90 km/h` w `route_start.json`.
5. Brak importu Win64 i renderów visual-qa High clear/overcast (poza zakresem bez uzgodnienia z liderem). Kamery QA gotowe w `Data/Regions/dk19-sokolka-12/control_cameras_place.authored.json` (`dk19_west`, `dk19_north`, 150 m od szwów, oko 2,5 m, FOV 60°).
