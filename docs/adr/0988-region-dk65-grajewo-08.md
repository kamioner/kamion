# ADR 0988 — region `dk65-grajewo-08` (DK65 Mońki – Grajewo, odcinek 08)

Status: proponowany (zadanie `tile-dk65-grajewo-08-s25`, gałąź `tile-dk65-grajewo-08-s25`, 2026-12-20). Siatka ADR 0203, potok ADR 0166, plan `Data/Plans/d67-etap3/PLAN.md`, luki NMT/PRG wg ADR 0960, kolej wg ADR 0217/0223. Do scalenia przez lidera. Bez importu Win64 — odbiór playera **oczekujący**.

## Definicja kafla
EPSG:2180 bbox [740107 627967 742155 630015] (2048 × 2048 m, komórka (-18,16)), kotwica (741131, 628991), **z = 109,51 m** z NMT PL-EVRF2007-NH (EPSG:9651). TERYT: powiat 2008 (rdzeń), `teryt_powiat_extra` 2004 (pierścień/far_field) — oba w PRG. `definition_only: true` do odbioru; rejestr: kolej włączona (ADR 0217), bez flagi water. Brak `sources.authored.json` → brak pinu roku NMT (`--offline-index` bierze wave-offline 2024).

## Źródła (staging prywatny z cache `F:\kamion-archiwum\cache-prep\dk65-grajewo-08`, **15/15 SHA-256 OK** wg manifestów; junctiony `Data/raw/{gugik,osm,derived}` odpięte, main nietknięty; dowód `artifacts/tile-dk65-grajewo-08-s25/sha-report.txt`)
- OSM `podlaskie-261108.osm.pbf` (`osm-geofabrik-podlaskie`, ODbL 1.0, sha256 0ff26cd4…3869d) + kesz warstw `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B) skopiowany z main.
- NMT 1 m **2024** (akt_data 2024-06-27): N-34-94-C-a-2-2, -C-a-2-4, -C-b-1-1, -C-b-1-3 (`wave-offline-nmt-dk65-grajewo-08`).
- Orto 0,25 m RGB: N-34-94-C-a-2-2 (2025), -C-b-1-1 (2025), -C-a-2-4 (2024), -C-b-1-3 (2024) (`wave-offline-orto-dk65-grajewo-08`).
- BDOT10k GPKG + LoD1 2024 + LoD2 2017 powiatów **2008 i 2004** (`gugik-bdot10k-2008/-2004`, `gugik-lod1-2024-2008/-2004`, `gugik-lod2-2017-2008/-2004`).

## Szwy planu (szwy.csv; oba kierunki przez węzły brzegowe grafu — patrz niżej)
| szew | przecięcie EPSG:2180 (plan) | osm_way | przecięcie grafu 08 | Δ |
|---|---|---|---|---|
| 07 → 08 (E, x=742155) | 742155.000 629629.222 | 272699574 | 742155.000 629629.222 | **0,0005 m** |
| 08 → 09 (N, y=630015) | 741928.116 630015.000 | 272699574 | 741928.116 630015.000 | **0,0002 m** |

Na E oprócz DK65 przecina jeszcze droga serwisowa w270229211 (y=628772.844); na N droga unclassified w98071491 (741967.389 — skrzyżowanie z DK65 tuż przed szwem). Te same 2 drogi przecinają y=630015 po stronie grafu `dk65-grajewo-09` w dokładnie tych samych punktach (741928.116 i 741967.389). `qa.seams --tiles dk65-grajewo-08,dk65-grajewo-09`: **1 szew, 2 drogi, FAIL rows 0** (1 PRZEJŚCIE szerokości — mostek generatora ADR 0275); DK65 na szwie: 2 × 3,50 m pasy, krawędź asfaltu 3,83 m, pobocze wiejskie, oś (741928.24, 630015.02), Z terenu 110,8 m — zgodne po obu stronach. Kafel 07 jest w tej gałęzi `definition_only` (zależność kolejki), więc szew 07/08 sprawdzony jednostronnie: przecięcie grafu 08 vs punkt planu. **Styki roczników NMT**: 07/08/09 mają wszystkie arkusze 2024; szw E dzieli arkusze C-b-1-1 i C-b-1-3, szw N dzieli C-a-2-2, C-b-1-1, C-b-1-3 — te same pliki po obu stronach (różnica 0,000 m na wspólnej kolumnie).

## Wyniki `build_region --region dk65-grajewo-08 --offline-index` (exit 0; ingest rc=1 „accepted offline index”)
- Graf: **16 węzłów / 17 krawędzi**; DK65 = w272699574 `primary ref=65 lanes=2 oneway=no`.
- Teren: 2049 × 2049 próbek, **`missing_samples=0`** (margines 32 m, ADR 0960), zakres **106,2–128,9 m** (śr. 110,172 m) EVRF2007-NH; kotwica `origin.z=109,51 m`. Orto: 8192 × 8192 px 0,25 m, **`missing_pixels=0 / 67 108 864`** (wszystkie 4 arkusze lokalne; 2025 a-2-2/b-1-1, 2024 a-2-4/b-1-3).
- Budynki: **1** (BDOT10k „koszary”, LoD1 2024 6,89 m, LoD2 7,19 m; wysokość 6,8 m) — kafel wiejski między Mońkami a Grajewem.
- `--check-route`: „trasa OK (3 węzły)”; ręcznie oba kierunki na grafie skierowanym (`seam_check.json`): start→end i end→start po **3 węzły / 474,898 m** każdy.
- Audyt OSM (bbox + 100 m, `osm_audit.json`): 16 dróg (8 w kaflu); **0 budów** (`highway=construction/proposed`, `landuse=construction`), **0 mostów/tuneli**; DK65: **`maxaxleload=10`**, brak `hgv=no`/`maxweight`/`maxheight` (zakazy dla ciężarówek: brak w OSM — UNVERIFIED, brak ≠ legalność); **0 relacji restriction** (`turn_restrictions.json` odświeżone `--refresh-restrictions`: 0).
- Kolej (ADR 0217, `generated/rail_sources.json`): linia 38 „Rail Baltica” (w1529391756/1529391757, tor 1) + bocznice/stacja Osowiec; **9 przejazdów** w buforze, w tym **2 na DK65**: n1134826743 (741934.27, 629896.10 — km 10,528) i n1124808606 (741933.88, 629930.36 — km 10,562), **34,3 m od siebie**, oba kategorii A (`crossing:barrier=full`; n1124808606 dodatkowo `crossing:bell/light=yes`). Zgodnie z PLAN.md: do odbioru wizualnego cała strefa przejazdu + skrzyżowanie przed szwem z 09. Koniec toru OSM 1529391757 na szwie 08→09: 106,55 m na zachód od osi DK65 (poza kaflem, w marginesie).

## Wyniki `build_world --region dk65-grajewo-08 --context --refresh-restrictions` (slot heavy, **593 s**, exit 0)
- **64 chunki GLB: 325 519 424 B (≈310 MiB) High / 59 302 352 B (≈56 MiB) Low**; `world/` 473 MB; far_field 61 009 tris High / 7 089 Low.
- Teren: ściany > 0,15 m: **0** (max 0,0). Road consistency: **0 przypadków**, 0 na trasie. Route obstacles: trasa 474 m — **colliders 0 / visual 0 / no-surface 2**.
- Kolej w świecie: 13 torów / 8,42 km, 9 przejazdów (2 na DK65 kat. A z rogatkami pełnymi), 23 markery; nasyp conform: abs_p95 1,158 m, cut_max 1,126 m, fill_max 2,511 m (87 094 węzły); skrajnia UNVERIFIED (uproszczona, ADR 0217).
- KRTG v2: `dk65-grajewo-08_route.bytes` **4,6 KB** (16 węzłów / 17 krawędzi; 2 składowe silne: główna 12/14, off-reach 4/3 — odcięte narożniki, artefakt granicy kafla); plik NIEcommitowany (ADR 0166). `export-route.py`: **237 pkt / 474 m** → `route_start.json`.
- Kamery kontrolne (generated/control_cameras.json): 8 = 3 kamery trasy (s0079/s0237/s0396, oko kierowcy 2,5 m) + `ortho_tile` + 4 krawędzie szwów (edge-west/east/south/north).
- Topview QA (`junction_checks.authored.json` + `junction_topview.py`, obejrzane 4 JPG obok orto): szwy E i N ciągłe, DK65 zgodna z asfaltem na orto, skrzyżowanie w98071491 przed szwem N poprawne, strefa przejazdów ciągła (tory nie są w palecie topview — osobno `rail.json`).

## Testy
`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` (slot heavy): **75 passed, 2 skipped w 84,69 s, rc=0**.

## Uwagi do odbioru
Przejazd kontrolny DK65 w obu kierunkach przez oba szwy, strefa obu przejazdów kolejowych (km 10,528/10,562) i skrzyżowanie w98071491 przed szwem z 09. Import Win64 i visual-qa (High clear + overcast, przed/po) wymagają uzgodnienia z liderem — **odbiór playera oczekujący**. Dowody: `artifacts/tile-dk65-grajewo-08-s25/` (stage.log, sha-report.txt, ingest.log, build_region.log, check-route.log, qa_report.log, osm_audit.json, seam_check.json, seams-08-09.{json,md}, build_world.log, export-route.log, krtg.log, pytest_budget.log, route_obstacles.json, junctions/*.jpg).
