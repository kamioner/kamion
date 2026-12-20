# ADR 1072 — kafel `dk19-sokolka-09` (DK19 Wasilków – Sokółka, odcinek 9, plan d67-etap9)
Status: przyjęty do odbioru GIS (ten agent, gałąź `tile-dk19-sokolka-09-s25`, 2026-12-20); odbiór playera (import Win64 + `visual-qa` High clear/overcast) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, `.asmdef`.
Powiązane: ADR 0203 (siatka 2048 m), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0217 (kolej), 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap9/PLAN.md`, kolejka `queue.csv` (zależność: `dk19-sokolka-08`).

> Notatka numeracji (audyt 20.12 `codex-korytarze-dokoncz-s25`): numer zmieniony z `0968` na `1072` (kolizja z istniejącym ADR `0968`).

## Decyzja
1. **Region `dk19-sokolka-09`**: komórka `(4, 8)` siatki ADR 0203, EPSG:2180 `[785163, 611583, 787211, 613631]` (2048 × 2048 m), kotwica `(786187, 612607, 151.09 m)` PL-EVRF2007-NH z NMT, powiat `2002` (białostocki), flaga rejestru `rail.enabled: true` (ADR 0217/0223). Zachowano `sources.authored.json` (pin `pins.nmt_year: "2025"`, wspólny cykl NMT 2025 z kotwicą `dk8-wasilkow-03`).
2. **Staging prywatny** (cache F: tylko do odczytu): odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`; dane main nietknięte). Skopiowano 15/15 plików (695,6 MB) z `F:\kamion-archiwum\cache-prep\dk19-sokolka-09` do prywatnego `Data/raw` (4× NMT 2025-05-21, 4× ORTO 2024-05-26, OSM `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla 2002 i 2011). SHA-256 zweryfikowano 15/15 OK (`artifacts/tile-dk19-sokolka-09-s25/staging_sha256.json`).
3. **Wspólne arkusze NMT/ORTO z sąsiadami**:
   - `09` vs `08`: 3/3 wspólne arkusze NMT (`N-34-107-B-a-1-3`, `-1-4`, `-3-2`, wszystkie `2025-05-21`) i 3/3 ORTO (`2024-05-26`) — 100 % zgodne SHA-256.
   - `09` vs `10`: 3/3 wspólne arkusze NMT (`N-34-107-B-a-1-4`, `-2-3`, `-3-2`, wszystkie `2025-05-21`) i 3/3 ORTO (`2024-05-26`) — 100 % zgodne SHA-256.
4. **Build offline** (wszystko przez `wgpy.cmd`, cwd = worktree): `build_region.py --region dk19-sokolka-09 --offline-index` (exit 0, 2 min 2 s); `build_world.py --region dk19-sokolka-09 --context --refresh-restrictions` (exit 0, **2586,9 s**, slot `heavy` zwolniony); `--check-route` OK (21 węzłów); `export-route.py` → `1072 points, 2143 m -> route_start.json`.
5. **Poprawka schematu `junction_checks.authored.json`**: plik początkowo zapisany jako goła tablica JSON powodował `TypeError` w `junction_topview.py`; zmieniono go na schemat `truck-sim-pl/junction-checks/1` z polem `"junctions"`, zachowując te same 5 punktów QA.

## Wyniki (zmierzone, z `generated/*`, `docs/reports/map/` i logów)
- **Graf**: 300 węzłów, 327 krawędzi, **26,49 km** (`residential` 15 864,3 m, `service` 4 417,9 m, `tertiary` 2 203,5 m, `trunk` 2 142,9 m, `living_street` 1 863,6 m). 36 węzłów brzegowych, 12 słabych składowych (główna 271 węzłów), `strong_largest_nodes=270`.
- **DK19**: 20 krawędzi (`trunk`, `ref=19`), **2142,896 m**, 2 pasy, `surface=asphalt`, `maxspeed` 90/50/90 km/h, `maxaxleload=11.5` (20/20). Brak `hgv=no`, `maxweight`, `maxheight`, mostów (`bridges=0`) oraz relacji zakazu skrętu (`turn_restrictions.json`: 0).
- **Szwy planu** (odległość węzłów brzegowych od przecięć EPSG:2180):
  - `08→09 (S)`: plan `(785876.155930, 611583.000000)` → `Bw1111506728:770181560-131609446:0s` `(785876.156, 611583.000)`, **Δ = 0,000070 m**, `z = 153,170 m`, kąt tam/powrót 31,16°.
  - `09→10 (E)`: plan `(787211.000000, 613241.967691)` → `Bw278995108:5476342275-2083364299:0e` `(787211.000, 613241.968)`, **Δ = 0,000309 m**, `z = 167,550 m`, kąt tam/powrót 45,52°.
- **Teren i ortofoto**: NMT 2025 `2049 × 2049`, `missing_samples = 0`, 146,82–178,04 m (mean 156,053 m), `slope_deg_p50 = 3,26°`, `slope_deg_p99 = 18,81°`, na trasie 151,92–167,48 m. ORTO 2024 `8192 × 8192` @ 0,25 m, `missing_pixels = 0`. Ściany terenu > 0,15 m: **0** (`max = 0,0 m`).
- **Budynki**: **1454** (1325 BDOT10k, 129 OSM; wysokości: 1275 `gugik_lod1_2024`, 50 `bdot10k_storeys`, 47 `osm_levels`, 82 `default`; `roof_only = 3`, `p50 = 5,33 m`, `p95 = 9,83 m`, `max = 16,64 m`).
- **Kolej (ADR 0217)**: w `rail.json` wygenerowano **3 aktywne odcinki** linii kolejowej nr 6 (1435 mm, `contact_line`, 0,56 km, zachodnia część kafla), `crossings: []`, `approach_attach: {'crossings': 0, 'kerb_cut_m': 0.0, 'missed': []}`. Przecięcie z DK19 (`osm:node/2139391688`, `786175.017, 612077.426`) dotyczy **nieczynnej wąskotorówki** (`osm:way/1410839585`, `railway=disused`, `gauge=750`, `usage=tourism`), więc generator słusznie ją pomija (`why: railway=disused`) — nie stawia rogatek ani toru 1435 mm na DK19.
- **Budowa i cieki (OSM)**: `way 703128345` (`highway=construction`, 162,7 m, nie przecina DK19); ciek `Jurczycha` (`stream`, 201,7 m) oraz rowy `ditch` — żaden nie przecina DK19.
- **Świat GLB**: **64 chunki High (636,4 MiB) + 64 chunki Low (282,3 MiB) + `far_field.glb`/`far_field.low.glb` (7,7 MiB)** = 130 plików GLB (926,4 MiB). `far_field`: High 112 419 / Low 14 686. `road_consistency`: 14 `lane_blind_end`, **0 na trasie kontrolnej**. `overrides_stale: []`, `hero_bridges.stale: []`. Drobna uwaga: `cycleways.p23_off_surface: 1` (z 24 symboli P-23 na DDR).
- **KRTG**: `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk19-sokolka-09_route.bytes` (27 012 B / 26,4 KB) wygenerowany lokalnie, **nie commitowany** (zgodnie z ADR 0166).
- **Testy budżetowe**: `test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → **`75 passed, 2 skipped in 105.02s`** (exit 0).

## QA wizualne (offline — bez importu Unity)
- `qa_report.py` → 4 mapy w `docs/reports/map/dk19-sokolka-09_*.png` (obejrzane):
  - `hillshade_roads.png`: brak luk NMT, wyraźny przebieg linii kolejowej nr 6 po stronie zachodniej i łagodny łuk DK19 po stronie wschodniej.
  - `buildings_height_source.png`: pełne pokrycie Czarnej Białostockiej danymi `gugik_lod1_2024` (1275/1454).
  - `ortho_alignment.png`: na `Białostockiej` przesunięcie `+0,25 m`, na odkrytym `trunk` `−0,44 m`; na dolnym lewym `trunk` pod koronami drzew klasyfikator krawędzi daje `+5,00 m`, lecz wizualnie czerwona oś biegnie środkiem jezdni.
- `junction_topview.py` → 5/5 zestawień `orto | geometria GLB` (`artifacts/tile-dk19-sokolka-09-s25/junctions/*.jpg`, obejrzane):
  - `j1_seam_s_08_09` i `j5_seam_e_09_10`: czyste cięcia na granicach kafla zgodne z ortofoto (linie krawędziowe P-7b i osiowe P-1).
  - `j2_rail_crossing`: wierny układ skrzyżowania DK19 z drogami bocznymi, parkingiem i zebrą P-10 (`3076947867`); brak nieczynnych torów wąskotorowych w jezdni.
  - `j3_bialostocka_center` i `j4_bialostocka_north`: spójny układ ul. Białostockiej, chodników, wjazdów i wyjazdu 50→90 km/h.
- **Odbiór playera (import Win64 + `visual-qa` High clear/overcast) oznaczony jako oczekujący.**

## Otwarte
1. Import Win64 + `visual-qa` High `clear` i `overcast` (baza przed jeśli istnieje i po) oraz przejazd zestawem po obu kierunkach — po uzgodnieniu z liderem.
2. Dwustronny raport szwów `qa/seams.py` dla par `08/09` i `09/10` po zbudowaniu obu sąsiednich kafli.
3. Sprawdzenie z poziomu oczu w Unity: `cycleways.p23_off_surface = 1`, fragmentu oznakowania przy wlocie drogi północnej w `j4_bialostocka_north` oraz przejazdu przez węzeł `2139391688` (czy nie ma wizualnego artefaktu po pominiętej wąskotorówce `disused`).
4. `osm_audit` zgłasza `highway=construction` (`way 703128345`, 162,7 m) poza osią DK19 — do porównania z aktualnym stanem w terenie przy odbiorze fali.
