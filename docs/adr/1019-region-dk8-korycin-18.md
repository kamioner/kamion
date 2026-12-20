# ADR 1019 — region `dk8-korycin-18` (DK8 Katrynka → Korycin, odcinek 17, plan d67-etap5)
Status: przyjęty do odbioru GIS (zadanie `tile-dk8-korycin-18-s25`, gałąź `tile-dk8-korycin-18-s25`, 2026-12-20); odbiór playera (import Win64 + visual-qa High clear/overcast) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef, bez kasowania `.meta`.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0210 (woda), 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap5/PLAN.md`, kolejka `queue.csv` (zależność: dk8-korycin-17).

## Decyzja
1. **Region** `dk8-korycin-18`: EPSG:2180 bbox [770827, 627967, 772875, 630015] (2048 × 2048 m, komórka (-3,16) siatki ADR 0203), origin (771851, 628991, **129,85 m** PL-EVRF2007-NH z NMT), powiat 2011 (2008 tylko w otoczeniu far_field), rejestr `water=True` (ADR 0210). Status regionu: `definition_only` do odbioru — definicja nie aktywuje regionu w playerze. **Brak `sources.authored.json` = brak pinu roku NMT** (mechanizm ADR 0209): wszystkie 4 godła kafla N-34-95-C-a-2-3/2-4/4-1/4-2 to akt_rok 2025 (`Data/Plans/d67-etap5/arkusze.csv`), a wspólne z sąsiednim dk8-korycin-17 godła 4-1/4-2 też 2025 — brak szwu roczników NMT. Orto: 2-3 z 2025, 2-4/4-1/4-2 z 2024. Indeks offline `wave-offline-nmt/orto-dk8-korycin-18`.
2. **Staging prywatny** (cache F: tylko do odczytu): własny skrypt `artifacts/tile-dk8-korycin-18-s25/stage.ps1` (`stage-podlasie.ps1` zna tylko `podlaskie-NNN-NNN`). CheckOnly i pełny przebieg: **15/15 plików** z `F:\kamion-archiwum\cache-prep\dk8-korycin-18` (4 NMT asc 2025, 4 orto tif, 6 paczek powiatowych bdot10k/lod1-2024/lod2-2017 dla 2008/2011, `podlaskie-261108.osm.pbf`), każdy SHA256+size zgodny z `Data/SourceManifests` przed i po kopii. Kesz OSM (`bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`, 101 898 964 B, SHA `edaf7652…`) skopiowany z main do prywatnego derived. Odpięte junctiony `Data/raw/{gugik,osm,derived}` (tylko reparse point); pozostałe junctiony nietknięte; nic nie zapisano do wspólnych junctionów ani do `Data/raw/derived` main.
3. **Build** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, cwd = worktree): `ingest.py --region dk8-korycin-18` → „accepted offline index”; `build_region.py --region dk8-korycin-18 --offline-index` exit 0 (margines 32 m OK, `missing_samples=0`); `build_world.py --region dk8-korycin-18 --check-route` → „trasa OK (12 węzłów)”; `build_world.py --region dk8-korycin-18 --context --refresh-restrictions` exit 0 w **471,9 s** pod slotem heavy (3/5, zwolniony po export-route); `export-route.py --region dk8-korycin-18` → 948 pkt, 1894 m → `route_start.json`.

## Wyniki (zmierzone, z generated/* i logów)
- Graf: **67 węzłów, 70 krawędzi**; trasa kontrolna 1137,3 m / 9 krawędzi. DK8 (ref zawiera token `8`, w tym `8;671`): **11 way, 2285,6 m** w kaflu. Pokrycie tagów na trasie: lanes 1.0, maxspeed 1.0, surface 1.0, turn:lanes 0.016.
- **Szew planu S 17→18** (oba punkty z `szwy.csv`, oba kierunki przejezdne): pkt1 (771659.7, 627967.0) = węzeł brzegowy `Bw1410844874:12963931388-12963931385:0s` (771659.737, 627967.0), Δ **0,037 m**, way 1410844874 (jezdnia do Korycina, 2 pasy na granicy); pkt2 (771650.95, 627967.0) = `Bw174038342:12963931383-2574158568:0e` (771650.947, 627967.0), Δ **0,003 m**, way 174038342 (jezdnia powrotna, 1 pas, 8,79 m od osi jezdni do Korycina). `route_endpoints.start` = pkt1 (Δ 0,0 m). Przejazd w obie strony po grafie: start→end 1119,1 m, end→start 1110,6 m (dwie jezdnie jednokierunkowe). DK8 wychodzi też krawędzią N (Bw475516632, 771310.431, 630015.0) — dalsza DK8 w kierunku Augustowa to decyzja etapu 6. Sąsiad 17 zbudowany w osobnym worktree — pełny raport `qa/seams.py` po wspólnym buildzie.
- **Mosty / budowy / HGV** (sonda `qa_probe.py`/`qa_probe2.py` z PBF, pas 300 m od osi DK8): **1 most na DK8** — way 319031289 (ref 8;671), krawędź `w319031289:2570369117-2570369121`, 49,6 m, `bridge=yes layer=1` — przeprawa nad **Kumiałką** (zgodnie z PLAN.md km 26,89). `highway=construction`: **0** w kaflu i paśmie; `proposed`: 4 way (w tym 424138203/424138206 ~5 km). Zakazy HGV: `maxaxleload=11.5` na wszystkich way DK8/8;671; `maxweight=10` na bocznej way 151082780 „Kumiała” (residential, wspólny węzeł z DK8, dist 0); **brak** `hgv=no`, `maxheight`, `hazmat`, `maxlength`, `maxwidth` w paśmie. Relacje zakazu skrętu: **1** — `only_straight_on` id 4429801 (from way 250634870 do 36957112 via node 2570369148, rozjazd DW671); `turn_restrictions.json` wygenerowany przez `--refresh-restrictions`. Brak tagów w OSM nie oznacza legalności — dopuszczalność HGV i skrajnia **UNVERIFIED**.
- Teren: NMT 2025, 2049×2049 próbek, `missing_samples = 0`, **121,75–155,96 m** EVRF2007-NH (śr. 130,6; kotwica 129,85; nachylenie p50 1,8°, p99 17,57°; rzędna trasy 123,6–130,54). Orto mozaika 8192×8192 px 0,25 m, `missing_pixels = 0`. Pokrycie rdzenia 100 % wg `pokrycie.csv`.
- Woda (ADR 0210): 6 zbiorników, 24 769 m² — Kumiałka 13 983 m² (woda płynąca, BDOT10k OT_PTWP_A) + 5 zbiorników stojących; `water carve`: dno obniżone max 2,2 m.
- Budynki: **313** (276 `gugik_lod1_2024`, 15 `bdot10k_storeys`, 16 default, 5 osm_levels, 1 lod2; obrysy BDOT10k 292 / OSM 21; wysokość p50 4,84 m, max 13,6 m).
- Świat: **64 chunki GLB, 431 MiB High / 164 MiB Low**; road consistency **0 na trasie**; ściany terenu > 0,15 m: **1** (max 0,322 m); far_field High 51 305 / Low 4 693 tris; KRTG v2 6,7 KB (67 węzłów / 70 krawędzi, 1 relacja OSM, 15 krawędzi z limitami) — Nav bytes wygenerowane, **nie commitowane** (ADR 0166).
- Budżet klatki (estymacja `streetscape_qa.json`): route_s0158 High 1 185 309 / Low 359 782 tris (78 mat.); route_s0473 953 174 / 250 225; route_s0789 383 566 / 105 963.
- QA (`qa_report.py`, PNG `docs/reports/map/dk8-korycin-18_*`, obejrzane): trasa 1137,3 m / 9 krawędzi, 1 most. Wyrównanie OSM–orto (przekroje trunk): przesunięcie osi −1,12 / +0,19 / −0,12 / +0,25 m (IQR 0,12–5,78); asfalt na orto ~7–11 m vs BDOT10k 8,0 m — ta sama klasa odchyłki jak w innych kaflach wiejskich (WORKING_VALUE). `junction_topview.py` (21 widoków z chunków GLB vs orto, `junction_checks.authored.json`): oba punkty szwu S 17→18 — DK8 ciągła do krawędzi kafla, oś zgodna z orto; most nad Kumiałką z barierami na pomoście, jezdnia ciągła; rozjazd DW671 (węzeł n2570369148 i koniec trasy) zgodny z orto (widełki + wyspa).
- Testy budżetowe: `test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → **75 passed, 2 skipped w 79,49 s** (exit 0).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
Jak w ADR 1009/1036: import Win64 i visual-qa High (clear + overcast) **oczekują na uzgodnienie z liderem**; zamiast tego qa_report (4 PNG) + 21 topview z GLB — wszystkie obejrzane. **Odbiór playera (High clear + overcast, przejazd szwu 17↔18 w obie strony, most nad Kumiałką, rozjazd DW671) oznaczony jako oczekujący.**

## Pliki oddane
`Data/Regions/dk8-korycin-18/` (region.yaml, overrides.yaml, route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk8-korycin-18-far-field.manifest.json` (+ istniejące `*dk8-korycin-18*.json`), `docs/reports/map/dk8-korycin-18_*` (qa.json + 4 PNG), ten ADR, STATUS.md. Dowody: `artifacts/tile-dk8-korycin-18-s25/` (worktree + kopia w main): stage.ps1, stage.log, ingest.log, build_region.log, check_route.log, qa_probe.py, qa_probe.json/.log, qa_probe2.py/.json/.log, build_world.log, export_route.log, pytest_gis.log, qa_report.log, gen_junction_checks.py, topview.log, topview/*.jpg (21), qa/*.jpg (10, 960 px), WYNIKI.md. Duże produkty (derived: heightmap/orto/GLB ~600 MB) tylko w worktree — poza gitem, do odtworzenia komendami niżej. Nav bytes `game/.../Nav/dk8-korycin-18_route.bytes` wygenerowane, nie commitowane (ADR 0166).

## Otwarte
1. Import Win64 + visual-qa High clear/overcast i przejazd szwu 17↔18 w obie strony oraz mostu nad Kumiałką w playerze — po uzgodnieniu z liderem.
2. Pełny raport szwów `qa/seams.py` dla pary 17/18 po wspólnym buildzie sąsiada.
3. `maxweight=10` na bocznej way 151082780 „Kumiała” (wspólny węzeł z DK8) — wykluczyć skręt dla zestawów > 10 t; relacja `only_straight_on` 4429801 na rozjeździe DW671.
4. 1 ściana terenu > 0,15 m (max 0,322 m) — do odbioru wizualnego.
5. `turn:lanes` ~0 na trasie — strzałki kierunkowe na wlotach nieodtworzone (jak w innych kaflach korytarza).
6. DK8 wychodzi krawędzią N kafla (Bw475516632) — łącznik w kierunku Augustowa to decyzja etapu 6 (plan: „dalsza DK8 pozostaje do kolejnej decyzji właściciela”).

## Odtworzenie
```
pwsh artifacts/tile-dk8-korycin-18-s25/stage.ps1            # staging prywatny z cache F: (po odpięciu junctionów)
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-18
cmd /c ...\wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-18 --offline-index
cmd /c ...\wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-18 --check-route
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-dk8-korycin-18-s25
cmd /c ...\wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-18 --context --refresh-restrictions
cmd /c ...\wgpy.cmd scripts/export-route.py --region dk8-korycin-18
cmd /c ...\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
pwsh scripts/unity-slot.ps1 -Release -Owner tile-dk8-korycin-18-s25
cmd /c ...\wgpy.cmd tools/worldgen/qa_report.py --region dk8-korycin-18
cmd /c ...\wgpy.cmd artifacts/tile-dk8-korycin-18-s25/gen_junction_checks.py
cmd /c ...\wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-18 --out artifacts/tile-dk8-korycin-18-s25/topview
```
