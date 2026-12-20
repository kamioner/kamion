# ADR 1041 — region `dw676-suprasl-04`: DW676 (Wygoda → Supraśl, odcinek 4)

Status: Proposed (agent `tile-dw676-suprasl-04-s25`, gałąź `tile-dw676-suprasl-04-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap4/PLAN.md`.

## Kontekst
Kafel `dw676-suprasl-04` należy do etapu 4 planu Podlasia (`d67-etap4`, łańcuch DW676, zależność kolejki: `dw676-suprasl-03`). Przez południowo-wschodnią część kafla przebiega `1677,00 m` drogi wojewódzkiej DW676 (`highway=secondary`, `ref=676`, `surface=asphalt`, `oneway=no`, 13 krawędzi grafu, 2/3/4 pasy przy skrzyżowaniach). Pozostałą część zajmują zabudowa podmiejska/wiejska, drogi lokalne, pola i las (149 węzłów grafu, 154 krawędzie, 607 budynków).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(3,2)`, `EPSG:2180` bbox `[783115, 599295, 785163, 601343]` (2048 × 2048 m), kotwica `(784139, 600319)`, wysokość kotwicy z NMT `origin.z = 129,93 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`, dane main nienaruszone). Skopiowano 15/15 plików z `F:\kamion-archiwum\cache-prep\dw676-suprasl-04` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2002` i `2061`). Weryfikacja SHA-256 względem `Data/SourceManifests/`: `ok=15, bad=0, unmatched=0` (`artifacts/tile-dw676-suprasl-04-s25/staging_sha256.json`). Brak `sources.authored.json` (wszystkie arkusze NMT już z 2025 r., zgodnie z pinem 2025 w `dw676-suprasl-03`). `ingest.py` potwierdził indeks offline; użyto `build_region.py --region dw676-suprasl-04 --offline-index`.
3. **Powiat:** rdzeń w 100 % w powiecie `2002` (białostocki); `2061` używany przez otoczenie `far_field` (±4200 m). Wspólne manifesty `Data/SourceManifests/` nie zostały zmodyfikowane.
4. **Poprawka `route_endpoints.json` (usunięcie nawrotu 658 m):** pierwotne punkty `via_epsg2180` wypadały wewnątrz krawędzi `w398897515:4016320510-8955319498`, co w `_route_via_stops` spowodowało nawrót `n4016320510 → n8955319498 → n4016320510 → n8955319498` (`2336,57 m`, 16 węzłów). Przesunięto `via_epsg2180` na dokładne węzły grafu DW676 (`n5058478755`, `n8955319498`, `n4016320513`); po poprawce `check-route` i `export-route.py` dają `1677,74 m`, `839` punktów, `14` unikalnych węzłów i zero nawrotów.
5. **Rejestr i woda (do decyzji lidera):** `regions.py` ma `water=False` (bez zmian poza zakresem zadania), mimo że audyt PBF w buforze +50 m wykazał 80 obiektów wodnych, w tym rzekę **Supraśl** (`way=542750326`) i drugi `waterway=river` (`760397471`). `build_world.py` wyemitował geometrię wody automatycznie (w `streetscape_qa.json` `water` wynosi do `32 094` tris High). Decyzja o fladze `water=True` w `tools/worldgen/regions.py` należy do lidera.
6. **Brak importu Win64 w tym kroku:** odbiór w playerze Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dw676-suprasl-04_route.bytes` (`13 269 B`) nie jest commitowany (zgodnie z ADR 0166).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-dw676-suprasl-04`, 2025, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-A-d-4-2` (`2025-05-12`), `N-34-107-A-d-4-4` (`2025-04-18`), `N-34-107-B-c-3-1` (`2025-05-21`), `N-34-107-B-c-3-3` (`2025-05-21`). `2049×2049`, `missing_samples=0`, zakres `117,14–146,14 m` (śr. `128,154 m`).
- **Zgodność roczników i SHA na szwach NMT:**
  - `03–04` (S, `y=599295`): wspólne `N-34-107-A-d-4-4` (`2025-04-18`, `e6a00c9d3c80`) i `N-34-107-B-c-3-3` (`2025-05-21`, `846dc0413807`) — identyczne daty i SHA-256.
  - `04–05` (E, `x=785163`): wspólne `N-34-107-B-c-3-1` (`2025-05-21`, `befbcfde6d8d`) i `N-34-107-B-c-3-3` (`2025-05-21`, `846dc0413807`) — identyczne daty i SHA-256.
- **ORTO (`wave-offline-orto-dw676-suprasl-04`, RGB 0,25 m):** wszystkie 4 arkusze z `2024-05-26`, identyczne daty i SHA-256 na obu szwach `03–04` i `04–05`. Mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.23898, 53.18231, 23.27138, 53.20177]` i bufor ±4200 m `[23.17262, 53.14238, 23.33791, 53.24165]`.
- **Budynki:** 607 (`gugik_lod1_2024`: 393, `bdot10k_storeys`: 141, `default`: 59, `osm_levels`: 12, `gugik_lod2_2017`: 2; wys. `1,68–11,39 m`). W `world`: `house`: 367, `shed`: 163, `office`: 70, `hall`: 7, `docks`: 9.
- **Mosty, tunele, woda, kolej, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `11` mostów: **2 drogowe w grafie** (`tertiary` ul. Białostocka `w453383610`, `37,6 m`, `bridge=yes`; `residential` `w307301782`, `13,8 m`, `bridge=yes`), `5` `track`, `4` `path`. `0` mostów na osi DW676.
  - `1` tunel pieszy (`w967982567`, `footway`, `22,71 m`), `9` przepustów (`tunnel=culvert`).
  - `80` obiektów wodnych (`ditch`: 57, `natural=water`: 11, `stream`: 7, `drain`: 3, `river`: 2 — w tym rz. **Supraśl** `w542750326` i `w760397471`).
  - `0` linii kolejowych; `2` poligony `construction=retail` (`1448204511`, `1533851473`), `0` budów drogowych.
  - `0` relacji `type=restriction` (potwierdzone przez `--refresh-restrictions`).
  - `0` tagów `hgv`, `goods`, `maxweight`, `maxheight`, `maxwidth`, `maxlength`, `maxaxleload`; `7` tagów `access` na węzłach/bocznych `service` (`destination`/`customers`/`no`). Dopuszczalność HGV pozostaje `UNVERIFIED`.
  - `1` słupek kilometrowy (`n2349145063`, `ref=676`, `distance=14`, `784470.85, 599556.7`), `0` `street_lamp`, `17` `crossing`, `7` `bus_stop`, `0` `fuel`.

## Szwy planu i trasa dwukierunkowa
- **`dw676-suprasl-03` ↔ `dw676-suprasl-04` (S, `y=599295`):** `10/10` dróg dopasowanych 1:1 z **`dx=0,0000 m, dz=0,0 m, same_way=True`**. DW676 `w350968544`: plan `(783745.411642, 599295.0)` vs graf `(783745.408, 599295.0)`, `z=142,30 m`, Δ=`0,0036 m`. Jedyna drobna różnica atrybutu: `w199908935` (Tęczowa) ma `width=None` w `03` i `width=4.0` w `04`.
- **`dw676-suprasl-04` ↔ `dw676-suprasl-05` (E, `x=785163`):** `9` dróg przecina krawędź W→E. DW676 `w672186795` (3 pasy): plan `(785163.0, 600123.675931)` vs graf `(785163.0, 600123.659)`, `z=131,59 m`, Δ=`0,0169 m`.
- **Ciągłość `route_start.json` (`03` koniec → `04` start):** `[783746.049, 599293.507]` vs `[783746.049, 599293.507]` (**Δ=`0,000 m`**).
- **Trasa dwukierunkowa:** `03→05` i `05→03` osiągalne w grafie skierowanym (`1676,998 m`, 13 krawędzi, `oneway=no`, `maxspeed` 70/50 km/h).
- **Szerokości wygenerowane DW676 (`roads_qa.json`):** po ograniczeniu `PTB2022 §17 ust.1` (ADR 0301): 2 pasy = `7,0 m`, 3 pasy = `11,75 m`, 4 pasy = `15,5 m`. Sprawdzić zgodność `11,75 m` na `w672186795` po stronie `dw676-suprasl-05`.

## Wyniki `build_world`, QA wizualne (ortofoto vs GLB) i testy
- `build_world.py --region dw676-suprasl-04 --context --refresh-restrictions` (slot `heavy`): EXIT 0, `990,8 s` (całość ze sprawdzeniem trasy i eksportem: `1004,7 s`; slot zwolniony w `finally`).
- Chunki: `64` GLB (`531,96 MiB` High / `236,50 MiB` Low), `71 333` instancji w `instances_*.json`.
- `far_field`: High `84 796` tris / Low `11 064` tris (`2192` budynków, `648` poligonów leśnych, `125` linii, `114` słupów, `3` kominy).
- `field_crops` (ADR 0334 r3): `105 384` tris; `forest_hlod`: `284` komórek, `45 765` tris (`43 876` drzew zastąpionych w oddali).
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (`max_m=0,0`).
- `road_consistency_qa.json`: `9` przypadków (`lane_blind_end: 9`), **`0` na trasie**.
- `road clearance`: `49 371` sprawdzonych, `169` przesuniętych, `7` obniżonych, `80` przesuniętych+obniżonych, `24` usuniętych, `removed_final=0`, `violations_after=0`.
- `roads_qa.json`: `123` łańcuchy, `grade_over_limit=None`, `axis_smoothing_dev_max_m` max `1,03 m` (p50 `0,0`, p95 `0,67`).
- `KRTG v2`: `13 269 B`, `149` węzłów / `154` krawędzi, 5 SCC (główna `142/150`, poza zasięgiem `6/3`: Myszołowa, Spacerowa).
- **Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`):**
  - `route_s0146`: High `1 873 097` / Low `514 503` tris (90 mat.)
  - `route_s0438`: High `1 591 174` / Low `454 204` tris (89 mat.)
  - `dw676_poludnie`: High `1 687 319` / Low `465 015` tris (90 mat.)
  - `dw676_skrzyzowanie_4p`: High `1 395 611` / Low `390 226` tris (73 mat.)
  - `dw676_srodek`: High `935 755` / Low `281 474` tris (67 mat.)
  - `dw676_wschod`: High `834 672` / Low `184 934` tris (61 mat.)
  - `bialostocka_most`: High `1 302 940` / Low `330 127` tris (65 mat.)
  - `edge-west/east/south/north`: High `270 886–1 059 022` / Low `67 924–202 779` tris.
- **Przegląd `junction_topview` (8 par orto 2024 vs GLB obejrzanych):**
  - `dw676_poludnie`, `wasilkowska_poludnie`, `karakule_poludnie`: osie, szerokości i posesje zgodne ze szwem `03–04`.
  - `dw676_skrzyzowanie_4p`: wlot 4-pasowy i 3 przejścia P-10 bardzo dobrze odpowiadają orto; brak ciągłości czerwonej DDR na narożniku NE i brak powierzchni wyłączonej P-21/strzałek.
  - `dw676_srodek`: oś i pobocze zgodne.
  - `dw676_wschod`: wlot 3-pasowy i przejście P-10 zgodne; brak linii krawędziowych P-7, strzałek oraz kontynuacji DDR po stronie S.
  - `bialostocka_most`: pomost betonowy 37,6 m z barierami zgodny z osią orto.
  - `most_307301782`: niezgodność nawierzchni — pomost szutrowy (`road_gravel`) między asfaltowymi dojazdami (na orto cała droga szutrowa).
- **Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`):** **75 passed, 2 skipped** w `125,18 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i `visual-qa` High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Decyzja lidera ws. flagi `water=True` w `tools/worldgen/regions.py` dla rzeki Supraśl (`w542750326`) i `w760397471`.
3. `generated/control_cameras.json` (i `route_s*` w `streetscape_qa.json`) powstały podczas `build_world` przed poprawką `route_endpoints.json` (stąd `route_s2189`); przy kolejnym przebiegu `build_world` zaktualizują się do `0..1678 m`. Samo `route_start.json` jest już poprawne (`1677,74 m`, 14 unikalnych węzłów).
4. Potwierdzić zgodność szerokości `11,75 m` (3 pasy) na `w672186795` na szwie `04–05` z kaflem `dw676-suprasl-05`.
5. Szlif wizualny: ciągłość DDR na narożniku w `dw676_skrzyzowanie_4p`, linie P-7/strzałki na 3-pasowym podejściu w `dw676_wschod`, jednolita szutrowa nawierzchnia dojazdów przy `most_307301782`, oraz weryfikacja `width=4.0` vs `None` na `w199908935` (Tęczowa) ze stroną `03`.
6. 9 przypadków `lane_blind_end` (`on_route: false`) poza trasą główną.
