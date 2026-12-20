# ADR 1053 — S8 Jeżewo – Zambrów, odcinek 7 (`s8-zambrow-07`)

Status: propozycja do odbioru (gałąź `tile-s8-zambrow-07-s25`, 2026-12-20). Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209, ADR 0960 (luki NMT / PRG), plan `Data/Plans/d67-etap8/PLAN.md`.

## Zakres i źródła

- Komórka siatki ADR 0203 `(-19, -4)`, EPSG:2180 bbox `[738059, 587007, 740107, 589055]`, kotwica `(739083.0, 588031.0)`, rzędna `origin.z = 137.50 m` (PL-EVRF2007-NH).
- Powiaty TERYT: `2002` (główny) oraz `2014` (`teryt_powiat_extra`), w otoczeniu także `2013` (wg `pokrycie.csv` planu).
- Zakres WGS84: rdzeń `22.5568–22.5889°E, 53.0952–53.1127°N`, z marginesem ±4200 m: `22.4911–22.6547°E, 53.0547–53.1531°N` — całkowicie wewnątrz `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)` ekstraktu OSM.
- Dane OSM: `podlaskie-261108.osm.pbf` (© OpenStreetMap contributors, ODbL 1.0), bez zmian w źródłach wspólnych.
- Izolacja `Data/raw/{derived,gugik,osm}`: odpięte junctiony (`cmd /c rmdir`), prywatna kopia z `F:\kamion-archiwum\cache-prep\s8-zambrow-07` — rozmiary i SHA-256 **18/18** zgodne z manifestami w `Data/SourceManifests/` (`artifacts/tile-s8-zambrow-07-s25/stage.log`). Przebieg `--offline-index`. Brak `sources.authored.json` (brak pinu NMT).
- NMT 1 m (`wave-offline-nmt-s8-zambrow-07`): wszystkie 4 arkusze (`N-34-106-C-a-3-2`, `-3-4`, `-4-1`, `-4-3`) z rocznika **2025** (`akt_data = 2025-05-01`, `dt_pzgik = 2025-09-24`) — brak styków roczników wewnątrz kafla. `missing_samples: 0`, zakres `125,96–144,00 m`, średnia `136,376 m`.
- Ortofoto RGB 0,25 m (`wave-offline-orto-s8-zambrow-07`): wszystkie 4 arkusze (`N-34-106-C-a-3-2`, `-3-4`, `-4-1`, `-4-3`) z rocznika **2024** (`akt_data = 2024-05-27`, `dt_pzgik = 2025-04-09`). `missing_pixels: 0 / 67108864`. Wyłącznie referencja/QA.
- Budynki (`buildings.geojson`): **174 obiekty** — 166 z BDOT10k, 8 z OSM; wysokości: `gugik_lod1_2024` 56, `bdot10k_storeys` 109, `default` 9 (`2,75–12,52 m`, średnia `5,85 m`). Wyróżniające: `stacja paliw` (444,9 m², 4,21 m), wiata `roof` (286,0 m², 6,0 m), `toaleta publiczna` (179,6 m², 4,5 m) przy MOP na wschodzie kafla, 2× `kościół`, `dom kultury`, `dzwonnica`. Brak obiektów `construction`.

## Graf drogowy, szwy, mosty i ograniczenia HGV

- Graf (`roads.graph.json`): **87 węzłów, 89 krawędzi, łączna długość 16 370,54 m** (`service` 3 985,30 m / 40, `tertiary` 4 096,18 m / 19, `motorway` 4 347,31 m / 14, `unclassified` 2 011,01 m / 6, `residential` 1 248,69 m / 6, `motorway_link` 682,05 m / 4 — zjazdy/wjazdy na MOP).
- Obie jezdnie S8 ciągłe w obu kierunkach:
  - **tam (`06→07→08`)**: 8 węzłów, **2 174,319 m** (plan `przejazd.csv`: `2 174,320 m`, Δ = `-0,001 m`); `ways`: `519311366` (400,30 m), `561339951` (280,32 m, **3 pasy** — pas wyłączania/MOP), `561339950` (473,43 m), `561339949` (17,89 m, `bridge=yes`), `561339952` (912,88 m), `561339931` (55,95 m, `bridge=yes`), `561339928` (33,54 m).
  - **powrót (`08→07→06`)**: 8 węzłów, **2 172,988 m** (plan `przejazd.csv`: `2 172,989 m`, Δ = `-0,001 m`); `ways`: `561339930` (39,49 m), `561339929` (56,78 m, `bridge=yes`), `519311382` (911,36 m), `561339948` (18,65 m, `bridge=yes`), `561339947` (452,01 m), `561339953` (109,86 m, **3 pasy** — pas włączania/MOP), `561339954` (584,83 m).
- Szwy planu (EPSG:2180):

| Szew | Kierunek | Plan Y [m] | Graf Y [m] | ΔY [mm] | Kąt [°] (plan / graf) | Rozstaw [m] (plan / graf) | NMT [m] |
|---|---|---:|---:|---:|---|---|---:|
| E `06→07` (X=740107) | tam (`519311366`) | 588809,716665 | 588809,717000 | +0,335 | 23,50 / 23,50 | 20,887 / 20,887 | 134,880 |
| E `06→07` (X=740107) | powrót (`561339954`) | 588788,830012 | 588788,830000 | −0,012 | 23,63 / 23,63 | 20,887 / 20,887 | 134,840 |
| W `07→08` (X=738059) | tam (`561339928`) | 588082,473953 | 588082,474000 | +0,047 | 20,55 / 20,55 | 17,185 / 17,185 | 137,490 |
| W `07→08` (X=738059) | powrót (`561339930`) | 588065,288649 | 588065,289000 | +0,351 | 21,02 / 21,02 | 17,185 / 17,185 | 137,400 |

- Porównanie szwu W (`X=738059`) z istniejącym grafem sąsiada `s8-zambrow-08`: **4/4 drogi zgodne** (`way` `97642936`, `561339930`, `561339928`, `561339927`), `ΔY = 0,000 mm`, `ΔZ = 0,00 mm`. W `roads_qa.json` odnotowano automatyczny `seam_tapers` dla `w561339926` (`width_own=6.5, width_other=6.5, step_m=0.009`).
- Pozostałe przecięcia brzegowe: E (8 dodatkowych: 2 `residential`, 1 `tertiary`, 4 `service`, 1 `motorway_link`), W (2 dodatkowe: `tertiary`), N (5: 3 `unclassified`, 2 `service`), S (1: `unclassified`).
- Mosty/wiadukty (7 obiektów, `layer=1`):
  - Wiadukt nad S8: `w362621778` (`tertiary`, `bridge=viaduct`, 87,52 m, `width=5,0 m`).
  - Środkowe mosty: `w561339949` (17,89 m, S8 tam), `w561339948` (18,65 m, S8 powrót), `w561339935` (18,32 m, `tertiary`).
  - Zachodnie mosty (przy szwie z `08`): `w561339931` (55,95 m, S8 tam), `w561339929` (56,78 m, S8 powrót), `w561339926` (55,37 m, `tertiary`).
- Ograniczenia HGV i budowa: brak `hgv=no`, `maxweight`, `maxheight`, `maxwidth`, `maxlength`, `construction`, `proposed` na drogach i budynkach. `access=no` na 4 drogach `service` (węzeł/MOP). `maxaxleload=11.5` na 14 krawędziach `motorway` i 10 `tertiary`. `toll:hgv=yes` (`toll:hgv:osm=yes` + `authored_override`: `s8-etoll-mainline-to-choroszcz-dp2287b`) na 14 krawędziach `motorway`. `turn_restrictions.json`: 0 relacji OSM. Rzeczywiste zakazy, nośność mostów i skrajnia pod wiaduktem `w362621778` pozostają **UNVERIFIED**.

## Budowa świata, QA i budżety offline

- `build_world.py --region s8-zambrow-07 --context --refresh-restrictions`: **1 329,4 s**, **64 chunki GLB**, **413,06 MiB (High)** (`433 127 712 B`) / **144,79 MiB (Low)** (`151 823 380 B`), **27 074 instancje** w 64 plikach. `far_field`: High **54 371 tris** (`3,57 MiB`), Low **5 709 tris** (`293,5 KiB`).
- `export-route.py --region s8-zambrow-07`: **1 088 pkt, 2 174 m** (`route_start.json`). `--check-route`: `trasa OK (8 węzłów)`.
- `terrain_walls_qa.json`: **0 ścian > 0,15 m** (`max_m = 0,0`; `verge_strips.steep_grass: 7`, max `0,5 m` na `c:w1037367892:9556281272-9556281265:L:vg`).
- `road_consistency_qa.json`: **1 przypadek** (`lane_blind_end` na `c:w1195205548:9556281307-9556281286`, `on_route: False`), **0 na trasie kontrolnej**.
- `road_clearance`: 21 357 sprawdzonych, 23 przesuniętych, 14 przesuniętych i obniżonych, 4 usunięte, `violations_after: 0`.
- `route_obstacles.py`: `length_m = 2 174,3 m`, `colliders: 0`, `visual: 0`, `no_surface_samples: 1`.
- `mesh_budget.frame_estimate` (szacunek offline, nie pomiar GPU): maksimum na `route_s0155` — **High 1 389 074 tris** (68 materiałów), **Low 498 627 tris** (68 materiałów) — w normie hipotez `docs/06` §6.
- Testy budżetowe (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped, 0 failed in 159,30 s**.
- Wygenerowano również `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-07_route.bytes` (`11,0 KB`, nie commitowane zgodnie z ADR 0166 i zakresem oddania).
- Przegląd `junction_topview.py` (GLB vs ortofoto GUGiK 2024, `artifacts/tile-s8-zambrow-07-s25/topview/{e_seam_mop,viaduct_s8,mid_bridges,w_seam_bridges}.jpg`): osie S8, łącznice MOP, wiadukt nad S8, obie grupy mostów (18 m i 56 m) oraz szew W z `s8-zambrow-08` zgodne z ortofoto.

## Otwarte / do odbioru

- Import Win64 i `visual-qa` (High clear i overcast, obejrzenie PNG) nie zostały uruchomione — czekają na uzgodnienie z liderem. **Odbiór playera: oczekujący.**
- Backlog wizualny (poza główną jezdnią S8): oznakowanie miejsc postojowych i wysepki zielone na parkingu MOP, malowanie wyłączone P-21 przy klinach zjazdu na MOP, schody skarpowe przy wiadukcie `w362621778` oraz kontrola końcówek `barrier_steel` na krawędzi `X=738059` po wspólnym imporcie z `s8-zambrow-08`.
- Przejazd zestawem po obu jezdniach S8, skrajnia pod wiaduktem `w362621778`, nośność mostów oraz spójność szwu E po zbudowaniu `s8-zambrow-06` pozostają **UNVERIFIED**.
