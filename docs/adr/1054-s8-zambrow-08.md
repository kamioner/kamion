# ADR 1054 — S8 Jeżewo – Zambrów, odcinek 8 (`s8-zambrow-08`)

Status: propozycja do odbioru (gałąź `tile-s8-zambrow-08-s25`, 2026-12-20). Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209, ADR 0960 (luki NMT / PRG), plan `Data/Plans/d67-etap8/PLAN.md`.

## Zakres i źródła

- Komórka siatki ADR 0203 `(-20, -4)`, EPSG:2180 bbox `[736011, 587007, 738059, 589055]`, kotwica `(737035.0, 588031.0)`, rzędna `origin.z = 130.37 m` (PL-EVRF2007-NH).
- Powiaty TERYT: `2014` (główny) oraz `2002` (`teryt_powiat_extra`), w otoczeniu również `2013` (wg `pokrycie.csv` planu).
- Dane OSM: `podlaskie-261108.osm.pbf` (© OpenStreetMap contributors, ODbL 1.0), bez zmian w źródłach wspólnych.
- Izolacja `Data/raw/{derived,gugik,osm}`: odpięte junctiony, prywatna kopia z `F:\kamion-archiwum\cache-prep\s8-zambrow-08` (SHA-256 i rozmiary 18/18 zgodne z manifestami). Przebieg `--offline-index`.
- NMT 1 m (`wave-offline-nmt-s8-zambrow-08`): wszystkie 4 arkusze (`N-34-106-C-a-3-1..4`) z rocznika **2025** (`akt_data = 2025-05-01`, `dt_pzgik = 2025-09-24`) — brak styków roczników wewnątrz kafla. `missing_samples: 0`, zakres `113,86–137,52 m`, średnia `126,567 m`.
- Ortofoto RGB 0,25 m (`wave-offline-orto-s8-zambrow-08`): wszystkie 4 arkusze (`N-34-106-C-a-3-1..4`) z rocznika **2024** (`akt_data = 2024-05-27`, `dt_pzgik = 2025-04-09`). `missing_pixels: 0 / 67108864`. Wyłącznie referencja/QA.
- Budynki (`buildings.geojson`): 111 obiektów — 101 z BDOT10k (`bdot10k_storeys`, h = 4,5–10,5 m) i 10 z OSM (`default`); 74 gospodarcze, 27 jednorodzinnych, 10 `yes`. W tym 1 obiekt ze stanem `w budowie` (`bdot:31dc1b4a-357c-11ef-8dbd-480fcf3c9bd7`, `osm_building: construction`, 96,3 m²). LoD1 2024 / LoD2 2017 powiatu 2014 nie dopasowały się po UUID po aktualizacji BDOT10k (0 trafień).

## Graf drogowy, szwy, mosty i ograniczenia HGV

- Graf (`roads.graph.json`): 46 węzłów, 45 krawędzi, łączna długość 11 351,84 m (`motorway` 4 318,24 m / 6, `service` 2 854,06 m / 21, `tertiary` 2 676,35 m / 10, `unclassified` 833,78 m / 3, `residential` 669,42 m / 5).
- Obie jezdnie S8 ciągłe w obu kierunkach:
  - **tam (`07→08→09`)**: 4 węzły, **2 158,749 m** (plan `przejazd.csv`: 2 158,748 m, Δ = 0,001 m); `ways` `561339928` (145,79 m), `519311371` (44,85 m, `viaduct`), `519311370` (1 968,10 m).
  - **powrót (`09→08→07`)**: 4 węzły, **2 159,489 m** (plan `przejazd.csv`: 2 159,489 m, Δ = 0,000 m); `ways` `441007387` (1 974,79 m), `519311376` (44,66 m, `viaduct`), `561339930` (140,04 m).
- Szwy planu (EPSG:2180):

| Szew | Kierunek | Plan Y [m] | Graf Y [m] | Δ [mm] | Kąt [°] (plan / graf) | Rozstaw [m] (plan / graf) | NMT [m] |
|---|---|---:|---:|---:|---|---|---:|
| E `07→08` (X=738059) | tam (`561339928`) | 588082,473953 | 588082,474000 | 0,047 | 20,55 / 20,55 | 17,185 / 17,185 | 137,490 |
| E `07→08` (X=738059) | powrót (`561339930`) | 588065,288649 | 588065,289000 | 0,351 | 21,02 / 21,02 | 17,185 / 17,185 | 137,400 |
| W `08→09` (X=736011) | tam (`519311370`) | 587400,523726 | 587400,524000 | 0,274 | 16,81 / 16,81 | 19,335 / 19,336 | 120,510 |
| W `08→09` (X=736011) | powrót (`441007387`) | 587381,188386 | 587381,188000 | 0,386 | 16,58 / 16,58 | 19,335 / 19,336 | 120,520 |

- Pozostałe przecięcia brzegowe: E `561339927` (`588125,505`), `97642936` (`587620,260`); W `1421092983` (`587356,043`), `417266597` (`587431,968`), `97645039` (`587523,738`); brak przecięć S/N.
- Mosty/wiadukty i tunel: 2 wiadukty S8 (`w519311371` 44,85 m tam, `w519311376` 44,66 m powrót, `layer=1`) nad drogą lokalną `w1037367882` (`service`, `tunnel=yes`, `layer=-1`, 34,315 m, `profile_rms_vs_nmt_m = 1,272 m`, `max_grade = 0,1117`) oraz 1 wiadukt lokalny `w362621777` (`service`, `viaduct`, `layer=1`, 80,91 m) nad S8 (`pier guardrails`: 6 podpór).
- Ograniczenia HGV i budowa: brak `hgv=no`, `maxweight`, `maxheight`, `maxwidth`, `maxlength`, `construction`, `proposed` na drogach. `maxaxleload = 11.5` na 14 krawędziach (6 `motorway` + 8 `tertiary`), `toll:hgv = yes` na 6 krawędziach `motorway` (`authored_override`: `s8-etoll-mainline-to-choroszcz-dp2287b`). `turn_restrictions.json`: 0 relacji OSM. Legalność zakazów bez relacji, rzeczywiste oznakowanie i nośność konstrukcji pozostają **UNVERIFIED**.

## Budowa świata, QA i budżety offline

- `build_world.py --region s8-zambrow-08 --context --refresh-restrictions`: 803,6 s, **64 chunki GLB**, **372,56 MiB (High)** / **113,61 MiB (Low)**, 50 197 instancji. `far_field`: High 50 751 tris (3,49 MB), Low 5 684 tris (298 KB).
- `export-route.py --region s8-zambrow-08`: 1 080 pkt, 2 158,59 m (`route_start.json`). `--check-route`: `trasa OK (4 węzłów)`.
- `terrain_walls_qa.json`: **0 ścian > 0,15 m** (max 0,0 m; `steep_grass`: 1 na skarpie `c:w97642936`).
- `road_consistency_qa.json`: **1 przypadek** (`lane_blind_end` na `c:w362620663`, off-route), **0 na trasie kontrolnej**.
- `road_clearance`: 47 432 sprawdzonych, 8 przesuniętych, 0 usuniętych, 0 naruszeń po korekcie.
- `mesh_budget.frame_estimate` (szacunek offline, nie pomiar GPU): maksimum na `route_s0154` — **High 1 133 390 tris** (59 materiałów), **Low 385 578 tris** (59 materiałów).
- Testy budżetowe (`wgpy.cmd -m pytest -q`): `test_budget_0221.py` 7 passed (1,07 s), `test_typology_0238.py` 34 passed (80,64 s), `test_world_v31.py` 20 passed / 1 skipped (1,19 s), `test_hero_bridge.py` 14 passed / 1 skipped (3,39 s) — razem **75 passed, 2 skipped, 0 failed**.
- Wygenerowano także `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-08_route.bytes` (5 514 B, nie commitowane — zgodnie z zakresem oddania i ADR 0166, do regeneracji/dodania przy imporcie).

## Otwarte / do odbioru

- Import Win64 i `visual-qa` (High clear i overcast, obejrzenie PNG) nie zostały uruchomione — czekają na uzgodnienie z liderem. **Odbiór playera: oczekujący.**
- Przejazd zestawem po obu jezdniach S8, skrajnia pod wiaduktem `w362621777` i przez `w1037367882`, spójność wysokości z `s8-zambrow-07`/`s8-zambrow-09` po imporcie sąsiednich kafli (w `rzędne-szwów.csv` planu: 0,0 m) oraz nośność wiaduktów pozostają **UNVERIFIED**.
- Dopasowanie wysokości LoD1 2024 / LoD2 2017 do budynków BDOT10k 2014 (0 trafień UUID) — ewentualnie do korekty w generatorze/matcherze przestrzennym.
