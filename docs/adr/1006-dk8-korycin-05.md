# ADR 1006 — kafel korytarza `dk8-korycin-05` (DK8 Katrynka → Korycin, odcinek 4)

Status: Proposed (zadanie `tile-dk8-korycin-05-s25`, gałąź `tile-dk8-korycin-05-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli i plan DK8), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin rocznika NMT na szwach),
ADR 0960 (luki NMT / PRG — dla tego kafla brak luk i brak wyjątków), ADR 1005 (poprzedni kafel łańcucha), plan
`Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md`
(ADR 1006 przydzielony tam kaflowi `dk8-korycin-05`).

## Kontekst

Korytarz etapu 5 (d67): DK8 od Katrynki do Korycina. Kafel 05 to komórka (-2,6) siatki ADR 0203 — otwarte pola
między Rybnikami/Przewalanką a Korycinem. Rejestr `tools/worldgen/regions.py` i katalog `Data/Regions/dk8-korycin-05/`
istniały z definicją (`status: definition_only`); kafel nie był nigdy budowany. Zależność kolejki: `dk8-korycin-04`
(zbudowany na gałęzi `tile-dk8-korycin-04-s25`, ADR 1005 — spełniona; jeszcze nie zmergowany do main, więc test pary
szwu `seams.py` 04/05 wykonalny dopiero po scaleniu 04).

## Decyzja

1. **Geometria kafla** (z rejestru/zlecenia): EPSG:2180 bbox [772875 607487 774923 609535] (2048 × 2048 m),
   kotwica (origin) 773899 608511, wysokość Z z NMT PL-EVRF2007-NH (wyznacza `build_region`), TERYT powiat 2002
   (+2008 wyłącznie far_field wg `paczki-powiatowe.csv`). Osie Unity: X = wschód, Y = góra, Z = północ (ADR 0003).
   Bez flag `water`/`rail` w rejestrze.
2. **Źródła (offline, cache tylko do odczytu)**: OSM `podlaskie-261108.osm.pbf` (sha256 `0ff26cd4…c3869d`,
   manifest `osm-geofabrik-podlaskie`); NMT 1 m 2025 PL-EVRF2007-NH arkusze N-34-107-A-a-4-1, -4-2, -4-3, -4-4,
   A-b-3-1, A-b-3-3 (indeks `wave-offline-nmt-dk8-korycin-05`); ortofoto RGB 0,25 m 2024 te same godła
   (`wave-offline-orto-dk8-korycin-05`); paczki powiatowe 2002 + 2008: BDOT10k, LoD1 2024, LoD2 2017.
   Cache: `F:\kamion-archiwum\cache-prep\dk8-korycin-05`. Staging prywatny w worktree własnym skryptem
   `artifacts/tile-dk8-korycin-05-s25/stage-dk8-korycin-05.ps1` (`stage-podlasie.ps1` obsługuje wyłącznie
   `podlaskie-NNN-NNN`): odpięcie junctionów `Data/raw/{gugik,osm,derived}` (usunięcie samego linku, dane main
   nietknięte) i kopia **19 plików / 776 234 556 B** z cache do prywatnego `Data/raw`, SHA-256 **19/19 zgodne**
   z `Data/SourceManifests` przed i po kopii. Bez zapisu do wspólnych junctionów, junctiony NIE przestawiane na F:,
   cache read-only. `--offline-index`.
3. **Pin NMT**: `sources.authored.json` z `pins.nmt_year = "2025"` — cały łańcuch DK8 budowany z serii 2025
   (ADR 0209/0212); wszystkie 6 arkuszy kafla (z marginesem) jest z 2025, pin zgodny z indeksem. Kontrola
   `mosaic_nodes` z marginesem 32 m: NMT rdzeń 0 luk (heightmap 2049², `missing_samples: 0`), orto 8192²
   `missing_pixels: 0`, kafel w 100 % wewnątrz PRG (ADR 0960 pkt 3 — bez kontynuacji za granicą).
4. **Szwy planu** (EPSG:2180, kierunek do Korycina), sprawdzone w obu kierunkach na osi DK8 z lokalnego PBF
   (`artifacts/tile-dk8-korycin-05-s25/seam_audit.log`):
   - z `dk8-korycin-04` · do `dk8-korycin-05` · wschodnia krawędź x=774923 · plan 774923.0 608258.6 ·
     zmierzone przecięcie way 99899579 (ref=8, trunk, lanes=2) **774923.0 608258.6, Δ 0,03 m**;
   - z `dk8-korycin-05` · do `dk8-korycin-06` · północna krawędź y=609535 · plan 774620.5 609535.0 ·
     zmierzone przecięcie way 99899579 **774620.5 609535.0, Δ 0,02 m**.
   Pozostałe drogi przecinające boki: S 4 (tracki), N 2 (DK8 + path), W 3 (tracki), E 5 (DK8 + 1 service + 3 tracki).
   Oś DK8 ciągła przez kafel (jedna way 99899579, 1399 m w kaflu). Sąsiedzi: 04 zbudowany (na gałęzi, test pary
   po scaleniu), 06 jeszcze `definition_only` — UNVERIFIED do zbudowania 06.
5. **Trasa kontrolna** (`route_endpoints.json`, authored_override z `codex-road-dk8-north-s25/pomiar.json`):
   start 774923.0 608258.6 → end 774620.5 609535.0 (oba na szwach), via 3 punkty osi DK8 (wszystkie z `dist_to_way
   = 0,00 m`); `--check-route` zielony („trasa OK (6 węzłów)"). Export `route_start.json` **1612 pkt / 3223 m** —
   uwaga: ścieżka węzłów „odbija” (n3254494171→n5393967181→n3254494171→n5393967181, 3× krawędź 912 m), bo oba
   via-punkty leżą na tej samej krawędzi, a split kierunkowy w `_route_via_stops` (różnica float przy odwróceniu
   geometrii) wybiera tylko jeden kierunek. Rzeczywista droga E→N w kaflu to **1399 m** (3 krawędzie trunk:
   24,4 + 912,0 + 462,8 m). KRTG (nav, osobny graf) jest poprawny: 6 węzłów / 5 krawędzi. Odbicie w route_start
   do poprawy w pipeline (poza zakresem kafla) — zaznaczone jako otwarte; odbiór pasa i zestawu po imporcie UNVERIFIED.
6. **Potok** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, foreground, cwd = worktree, slot heavy przed `build_world`;
   uwaga środowiska: w Git Bash działa `cmd //c "C:\...\wgpy.cmd" <args>` — cytowane `cmd /c "..."` wchodzi
   w tryb interaktywny i python nie startuje):
   `wave_inputs.py Data/Plans/d67-etap5 --tiles dk8-korycin-05 --write` → `KAMION_OFFLINE=1 ingest.py --region
   dk8-korycin-05` („accepted offline index”) → `build_region.py --region dk8-korycin-05 --offline-index` →
   slot heavy → `build_world.py --region dk8-korycin-05 --check-route` → `--context --refresh-restrictions` →
   `export-route.py` → `qa_report.py`, `junction_topview.py` (z `junction_checks.authored.json`),
   `edge_closures_check.py`, `route_obstacles.py --tiles dk8-korycin-05`, `seam_audit.py` → testy budżetowe
   `tests/gis/test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → release slot.
7. **Wyniki** (logi w `artifacts/tile-dk8-korycin-05-s25/`): graf **6 węzłów / 5 krawędzi** (trunk ref=8 1399 m +
   2 service; track/path nie są w `DRIVABLE` — w kaflu 19 ways z PBF: 1 trunk, 13 track, 3 path, 2 service — otwarte
   pola), **5 budynków** (3 LoD1 2024, 1 LoD2 2017, 1 BDOT storeys); heightmap 2049² 0 braków, zakres
   **132,35–178,39 m**, kotwica z = **155,22 m** PL-EVRF2007-NH; orto 8192² 0 missing; **64 chunki GLB
   (High 300 MiB / Low 51 MiB)**, far_field **High 81 095 / Low 10 599 tris**; KRTG `dk8-korycin-05_route.bytes`
   0,8 KB (6/5, 3 krawędzie z limit-tagami, hgv=destination 0, `.meta` GUID `55a9171c644843dd958956208cb05904`
   unikalny), reachability **1 SCC (6/6)**; terrain walls 0; road consistency **0 na trasie**; 13 kamer
   kontrolnych (8 route + ortho_tile + 4 edge-*); edge closures **0 podejrzanych par**; route_obstacles
   3221 m — **0 kolizji / 0 wizualnych / 1 no-surface** (1/1612 próbek, na brzegu kafla); QA PNG obejrzane
   (hillshade/roads, ortho alignment: oś OSM na asfalcie, przes. mediana −6,12 m IQR 9,62 m, jezdnia ~18 m;
   buildings 5; roads confidence) — zgodne z orto; junctiony `zjazd-wschodni`/`zjazd-polnocny` zgodne z orto.
   Testy budżetowe **75 passed, 2 skipped in 127,07 s**.
8. **Zakres oddania**: tylko `Data/Regions/dk8-korycin-05/`, prywatne produkty `Data/raw/derived/dk8-korycin-05/`
   (poza gitem, w prywatnym `derived` worktree), `Data/SourceManifests/*dk8-korycin-05*.json`, ten ADR i `STATUS.md`.
   Bez zmian ProjectSettings / Packages / asmdef, bez kasowania `.meta`, bez merge i push. `docs/reports/map/
   dk8-korycin-05_*` pozostawione nieśledzone (jak w precedensach; kopie w `artifacts/.../qa_png` + `qa_report.json`).
   Import Win64 i visual-qa High clear/overcast wyłącznie po uzgodnieniu z liderem; bez importu odbiór playera
   oznaczony jako **oczekujący**.
9. **Ograniczenia dla ciężarówek** (audyt PBF, pas 300 m od osi, `seam_audit.log`): `maxaxleload=11.5` na odcinkach
   DK8 (w99899579, w99899994, w337082094 — odległość 0 m); `maxweight=10` na drodze bocznej w244405897 (wspólny
   węzeł z osią — wykluczyć skręt dla cięższych zestawów przy aktywacji zleceń); brak `hgv=no`, `maxheight`,
   `hazmat` w pasie. Mosty: DK8 w kaflu **bez mostu/wiaduktu**; 2 kładki piesze `bridge=yes layer=1`
   (w558898766 path na boku N, w612020724 path); brak `highway=construction` w bbox. Przejezdność konkretnej
   konfiguracji zestawu: UNVERIFIED (do odbioru po imporcie).
