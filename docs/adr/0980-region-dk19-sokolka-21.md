# ADR 0980 — region `dk19-sokolka-21`: DK19 Wasilków – Sokółka, odcinek 21 (Sokółka)
Status: Proposed (agent CLI `tile-dk19-sokolka-21-s25`, 2026-12-20). Do odbioru lidera po imporcie Win64 i visual-qa High (`clear`/`overcast`).
Powiązane: ADR 0203 (siatka kafli 2048 m), ADR 0166 (potok ≠ C), ADR 0209 (`sources.authored.json` pin NMT), ADR 0210 (woda), ADR 0217/0223 (kolej), ADR 0960 (luki NMT / PRG), plan `Data/Plans/d67-etap9/PLAN.md`.

## Kontekst
Odcinek 21 (komórka `(10, 14)` siatki ADR 0203) kończy korytarz DK19 Wasilków – Czarna Białostocka – Sokółka w mieście Sokółka (od szwu zachodniego z `dk19-sokolka-20` na ul. Białostockiej do węzła `n308665261` na ul. Grodzieńskiej). Region ma włączone moduły wody (`water: true`, Kanał Sokółka) oraz kolei (`rail: true`, dwa bliskie przejazdy na DK19).

## Decyzja i dane wejściowe
- **Region**: `dk19-sokolka-21`, EPSG:2180 bbox `[797451, 623871, 799499, 625919]`, kotwica `(798475, 624895, z=167.27 m)`, TERYT powiatu `2011` (100 %). WGS84: lon `23.47595..23.50861`, lat `53.39473..53.41425` (wewnątrz `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`).
- **Izolacja i staging**: odpięto junctiony `Data\raw\{gugik,osm,derived,nmt-grajewo-2025}` (`[IO.Directory]::Delete`, main nietknięty). Skopiowano 12/12 plików z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\dk19-sokolka-21` (SHA-256 i rozmiary zgodne z manifestami: `wave-offline-nmt-dk19-sokolka-21`, `wave-offline-orto-dk19-sokolka-21`, `gugik-bdot10k-2011`, `gugik-lod1-2024-2011`, `gugik-lod2-2017-2011`, `osm-geofabrik-podlaskie`) oraz kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B).
- **Pin NMT**: zachowano `sources.authored.json` (`nmt_year: "2025"`). Wszystkie 4 arkusze NMT (`N-34-95-D-d-2-2`, `N-34-95-D-d-2-4`, `N-34-96-C-c-1-1`, `N-34-96-C-c-1-3`) pochodzą z `2025-08-09`; 2 wspólne z `dk19-sokolka-20` mają identyczną datę (`2025-08-09`). Wszystkie 4 arkusze orto RGB 0,25 m pochodzą z `2024-05-27`.
- **NMT / orto**: `missing_samples=0` (149,81–194,75 m EVRF2007, śr. 165,492 m), `missing_pixels=0 / 67 108 864` (8192×8192 @ 0,25 m).
- **Ograniczenia i obiekty**:
  - DK19 (`ref=19`): 47 krawędzi, 2642,56 m (obie jezdnie/łącznice), `trunk`, `maxaxleload=11.5`, `maxspeed=50`, `asphalt`, **0** `hgv=no`/`maxweight`/`maxheight`, **0** `construction`/`proposed`.
  - Mosty: 4 (w tym DK19 `way=33083847` ul. Białostocka **6,72 m** OSM / 6,5 m chain nad Kanałem Sokółka, `bridge=yes`, `layer=1`). Tunele `building_passage`: 3 (`service`).
  - Niezgodności nawierzchni OSM vs BDOT10k w całym grafie: **0**.
  - `turn_restrictions.json`: 7 relacji OSM (3 dotykają DK19: `18943487` `only_right_turn`, `19856237` `no_u_turn`, `19856238` `no_u_turn`; 5 zmapowanych `via-node`, 2 niezmapowane).
  - Kolej (`rail_sources.json` / `rail.json`): 19 torów, 8,93 km, 4 przejazdy (`missed: []`, `kerb_cut_m: 84,9 m`). Dwie bliskie pary przejazdów: na DK19 `ref=006 216 890` (`60038665` i `3310608852`, **6,27 m**, `double_half` + `light`) oraz poza DK19 `ref=006 217 421` (**4,46 m**, `full`).
  - Woda (`water_sources.json` / `water_qa.json`): 33 obiekty, 19 158 węzłów, 7 osi (m.in. Kanał Sokółka), powierzchnia tafli 25 669 m² / 11 761 tris; `bed_lowered_m_max=3,46 m`, `water_nodes_kept_by_road=427`.
  - Uwaga o szerokości `Grodzieńska way=34202938` (`trunk`, `lanes=3`, `oneway=yes`): BDOT10k zgłosił `w=4,0 m`, ale generator poprawnie zastosował `PTB2022 §17 ust.1` → **12,25 m**.

## Szew z `dk19-sokolka-20` (`x = 797451.0`)
Porównanie obu `roads.graph.json`: **10/10** dróg na krawędzi zachodniej `dk19-sokolka-21` i wschodniej `dk19-sokolka-20` zgodnych (`dy = 0.0000 m`, `dz = 0.0000 m`, te same `osm_way`, `highway`, `ref`, `lanes`, `oneway`, `width`, `surface`). Oś DK19 (`way=33083848`): `y=623938.670`, `z=160.34 m`, `lanes=2`, `width=8.2 m` (BDOT10k), `asphalt`. `--check-route` przeszedł w obie strony: tam **34 węzły**, powrót **32 węzły**.

Surowego pliku `heightmap_2049.r16` kafla `dk19-sokolka-20` nie było lokalnie w worktree ani w main — ciągłość NMT potwierdzona identyczną datą wspólnych arkuszy (`2025-08-09`) i `dz=0.0000 m` na wszystkich 10 węzłach brzegowych.

## Wynik `build_world` i testy (bez Unity)
- `build_region.py --offline-index`: **859 węzłów, 979 krawędzi (55 929,1 m), 3852 budynki** (`gugik_lod1_2024`: 2969, `osm_levels`: 396, `bdot10k_storeys`: 380, `default`: 101, `gugik_lod2_2017`: 6; wys. 2,05 / p50 5,38 / p95 10,51 / max 17,97 m), czas 58 s.
- `build_world.py --context --refresh-restrictions` (slot `heavy` 1/5 zajęty i zwolniony): `rc=0`, czas **18 346 s (~5 h 06 min; faza `plots` = 12 241 s dla 1439 działek)**, 64 GLB **924,06 MiB High / 437,65 MiB Low** (cały `world/` 1386,17 MiB), 25 128 instancji, 834 łańcuchy / 360 skrzyżowań, 17 kamer kontrolnych, `far_field` **43 382 High / 5018 Low** tris.
- `export-route.py`: **1036 pkt, 2070 m** → `route_start.json`.
- `KRTG v2` (`dk19-sokolka-21_route.bytes`, 83 023 B, **niecommitowany** zgodnie z ADR 0166): 859 węzłów / 979 krawędzi, główna składowa silnie spójna 822 węzłów / 952 krawędzi (12 składowych, 37 węzłów / 27 krawędzi off-reach).
- `route_obstacles.py`: `2067 m, colliders 0, visual 0, no-surface 0`.
- `road_consistency_qa.json`: 53 `lane_blind_end`, **0 na trasie**.
- `terrain_walls_qa.json`: 4 > 0,15 m (max 0,876 m na `cycle_asphalt` `osm:way/1328394506:0:ddr#2`; pozostałe na `yard_slabs`/`yard_asphalt`, żadna na jezdni DK19).
- `road clearance`: `violations_after: 0`.
- Testy budżetowe GIS (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`): **75 passed, 2 skipped w 60,95 s (`rc=0`)**.

## Przegląd topview (8 kadrów GLB vs orto 2024, `artifacts/tile-dk19-sokolka-21-s25/topview/`)
Obejrzano wszystkie 8 JPG:
- `j1_seam_20_21`: czysta ciągłość DK19 na `x=797451`, linie krawędziowe i oś przerywana zgodne z orto.
- `j2_rail_dk19`: przebieg drogi i linie `P-14` po obu stronach przejazdu `ref=006 216 890` zgodne z orto (tory nie są rysowane w `junction_topview`). Do obejrzenia w Unity: rozmieszczenie zapór i profil torowiska dla pary bliskich węzłów (6,27 m).
- `j3_bridge_kanal`: most `way=33083847` nad Kanałem Sokółka z przyczółkami i barierami po obu stronach zgodny z orto.
- `j4_rail_side`: skrzyżowanie przy `ref=006 217 421` (asfalt / żwir, zebra `P-10` na północnym ramieniu) zgodne z orto.
- `j5_grodzienska_3l`: 3 pasy (`12,25 m` z PTB2022), strzałki `P-8`, wysepka dzieląca i zebry zgodne z orto. Drobna uwaga: blisko położone podwójne linie `P-10`/stop na głównym ramieniu SW.
- `j6_route_end`: skrzyżowanie 4-wlotowe przy `n308665261` zgodne z orto; parking po stronie wschodniej uproszczony jako prostokątny plac `yard_asphalt`.
- `j7_roundabout_1` i `j8_roundabout_2`: oba ujęcia dotyczą tego samego ronda (`n2392385798` i `n311573234`); kształt pierścienia, wysp, zebr i drogi rowerowej SE zgodny z orto. **Drobny defekt**: mały trójkątny skrawek `cycle_red` przy południowo-wschodnim wlocie ronda oraz dwie linie `P-13` na ramieniu NW (jedna ~15 m przed wyspą).

## Otwarte (do odbioru lidera / Unity)
1. **Odbiór playera oczekujący**: brak importu Win64 i renderów Unity `visual-qa` High (`clear` / `overcast`) w tej sesji.
2. Kontrola w Unity obu bliskich par przejazdów kolejowych (zwłaszcza DK19 `60038665` / `3310608852`, 6,27 m), podsypki (`buried_crown_stations=501`, `open_toe_stations=181`), mostu nad Kanałem Sokółka, trójkąta `cycle_red` i podwójnego `P-13` na rondzie.
3. Sprawdzenie czasu generacji fazy `plots` (12 241 s dla 1439 działek w gęstym kaflu miejskim) — kandydat do optymalizacji przed kolejnymi dużymi miastami.
4. Surowe `Data/raw/derived/dk19-sokolka-21` pozostaje poza gitem (do `robocopy` do main przed importem).
5. Fizyczne włączenie do `route_links.yaml` / `tile_graph` i odbiór nośności/skrajni (HGV `UNVERIFIED` poza tagami OSM).
