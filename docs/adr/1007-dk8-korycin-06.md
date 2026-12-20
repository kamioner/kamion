# ADR 1007 — kafel korytarza `dk8-korycin-06` (DK8 Katrynka → Korycin, odcinek 5)

Status: Proposed (zadanie `tile-dk8-korycin-06-s25`, gałąź `tile-dk8-korycin-06-s25`, 2026-12-20). Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli i plan DK8), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin rocznika NMT na szwach),
ADR 0960 (luki NMT / PRG — dla tego kafla brak luk i brak wyjątków), ADR 1005 (poprzedni zbudowany kafel łańcucha
`dk8-korycin-04`), gałąź `tile-dk8-korycin-05-s25` (kafel 05), plan `Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych
`artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md` (ADR 1007 przydzielony tam kaflowi `dk8-korycin-06`).

## Kontekst

Korytarz etapu 0 planu Podlasia, etap 5 (d67-etap5): DK8 od Katrynki do Korycina. Kafel 06 to komórka (-2,7) siatki
ADR 0203. Rejestr `tools/worldgen/regions.py` i katalog `Data/Regions/dk8-korycin-06/` istnieją z definicją
(`status: definition_only`); kafel nie był nigdy budowany (brak `build_manifest.json`). Zależność kolejki:
`dk8-korycin-05` (gałąź `tile-dk8-korycin-05-s25`, zbudowany do `build_region` — spełniona na poziomie danych;
test pary szwu po scaleniu gałęzi 05).

## Decyzja

1. **Geometria kafla** (z rejestru/zlecenia): EPSG:2180 bbox [772875 609535 774923 611583] (2048 × 2048 m),
   kotwica (origin) 773899 610559, wysokość Z z NMT PL-EVRF2007-NH (wyznacza `build_region`), TERYT powiat 2002
   (2008 tylko w buforze far_field — `paczki-powiatowe.csv`). Osie Unity: X = wschód, Y = góra, Z = północ (ADR 0003).
   Bez flag `water`/`rail` w rejestrze.
2. **Źródła (offline, z cache tylko do odczytu)**: OSM `podlaskie-261108.osm.pbf` (sha256 `0ff26cd4…c3869d`);
   NMT 1 m 2025 PL-EVRF2007-NH arkusze N-34-107-A-a-2-4, N-34-107-A-a-4-2, N-34-107-A-b-1-3, N-34-107-A-b-3-1
   (indeks `wave-offline-nmt-dk8-korycin-06`); ortofoto RGB 0,25 m 2024 te same godła (indeks
   `wave-offline-orto-dk8-korycin-06`); paczki powiatowe 2002 (kafel + far_field) i 2008 (far_field): BDOT10k,
   LoD1 2024, LoD2 2017. Cache: `F:\kamion-archiwum\cache-prep\dk8-korycin-06`. Staging prywatny w worktree własnym
   skryptem `artifacts/tile-dk8-korycin-06-s25/stage-dk8-korycin-06.ps1` (`stage-podlasie.ps1` obsługuje wyłącznie
   `podlaskie-NNN-NNN`): odpięcie junctionów `Data/raw/{gugik,osm,derived}` (tylko link, dane main nienaruszone —
   sprawdzone: w main `Data/raw/derived/dk8-korycin-06` nie istnieje) i kopia **15 plików / 616 195 752 B** z cache
   do prywatnego `Data/raw`, SHA-256 **15/15 zgodne** przed i po kopii względem `Data/SourceManifests`
   (`staging.log`). Junctiony NIE przestawiane na F:, cache tylko do odczytu. `--offline-index`.
3. **Pin NMT**: `sources.authored.json` z `pins.nmt_year = "2025"` — cały łańcuch DK8 z serii 2025 (ADR 0209/0212).
   **Styki roczników NMT/orto z sąsiednimi kaflami 05 i 07: identyczne SHA-256 i daty na wszystkich wspólnych godłach**
   (NMT: A-b-3-1 i A-a-4-2 z 05; A-b-1-3 i A-a-2-4 z 07; orto analogicznie 2024) — weryfikacja skryptem względem
   manifestów `wave-offline-{nmt,orto}-dk8-korycin-0{5,6,7}`. Kontrola `mosaic_nodes` z marginesem 32 m: NMT rdzeń
   0 luk, orto 0 nodata (8192², 0/67 108 864 missing), kafel w 100 % wewnątrz PRG (ADR 0960 pkt 3).
   **Zakres OSM**: rdzeń kafla WGS84 [23.09487, 53.27953, 23.12729, 53.29896], bufor ±4200 m
   [23.02847, 53.23968, 23.19385, 53.33878] — oba w pełni wewnątrz `osm_extract.BBOX_WGS84` (22.19, 52.96, 23.65, 53.66).
4. **Szwy planu** (EPSG:2180, kierunek do Korycina), sprawdzone na osi DK8 z lokalnego PBF w obu kierunkach
   (`artifacts/tile-dk8-korycin-06-s25/seam_audit.log`):
   - z `dk8-korycin-05` · do `dk8-korycin-06` · południowa krawędź y=609535 · plan 774620.5 609535.0 ·
     zmierzone przecięcie way 99899579 (ref=8, trunk, lanes=2, oneway=no, maxspeed=90) **774620.522 609535.000, Δ 0,022 m**;
   - z `dk8-korycin-06` · do `dk8-korycin-07` · północna krawędź y=611583 · plan 774725.1 611583.0 ·
     zmierzone przecięcie way 99899579 **774725.143 611583.000, Δ 0,043 m**.
   Pozostałe drogi przecinające boki: S 2 (DK8 + path 558898766), N 5 (DK8 + 4 track), W 4 (3 track + unclassified
   w244405897), E 3 (track). Oś DK8 ciągła przez kafel (jedna way 99899579, 2150,8 m w kafle+50 m).
   Test par szwów `seams.py --tiles dk8-korycin-05,dk8-korycin-06` możliwy po scaleniu gałęzi 05 (ma graf);
   para 06|07 UNVERIFIED (07 jeszcze `definition_only`).
5. **Trasa kontrolna** (`route_endpoints.json`): start 774620.5 609535.0 (S) → end 774725.1 611583.0 (N), oba na szwach.
   **Authored override tego zadania:** `via_epsg2180` wyczyszczone — oba końce są na DK8, a jedyna ścieżka w grafie
   kafla S→N prowadzi DK8 (gałąź w244405897 kończy się na brzegu W); oryginalne 3 via-pointy (z `pomiar.json`)
   powodowały w `route_start` powrót S-szew → n1556277019 → S-szew (4579,5 m zamiast 2050,7 m). Po wyczyszczeniu:
   `--check-route` zielony (4 węzły), `route_start.json` **1026 pkt / 2050,68 m**, węzły
   [0e, n1556277019, n13852077970, 0s] — prosta trasa S→N. `route_obstacles` przejechał pełną trasę: **0 kolizji,
   0 wizualnych, 1 no-surface** (próbka na odcinku gruntowym). Odbiór pasa i zestawu po imporcie — UNVERIFIED.
6. **Potok** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, foreground, cwd = worktree; slot heavy przed `build_world`,
   zwolniony w finally): `wave_inputs.py Data/Plans/d67-etap5 --tiles dk8-korycin-06 --write` (SHA 15/15, akt_rok 2025
   zgodny z pinem) → `ingest.py --region dk8-korycin-06` (KAMION_OFFLINE=1, „accepted offline index”) →
   `build_region.py --region dk8-korycin-06 --offline-index` → `build_world.py --check-route` →
   `build_world.py --region dk8-korycin-06 --context --refresh-restrictions` (finalny przebieg po korekcie
   `route_endpoints.json`, 419 s) → `export-route.py` → `junction_topview.py` (z `junction_checks.authored.json`),
   `edge_closures_check.py dk8-korycin-06`, `route_obstacles.py --tiles dk8-korycin-06` → testy budżetowe
   `tests/gis/test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py`.
   `qa_report.py` **nie przeszedł** dla tego kafla: `ValueError: max() iterable argument is empty` w `stats()` —
   kafel ma 0 budynków (`buildings.geojson` puste), a raport zakłada niepustą listę; 3 PNG (`hillshade_roads`,
   `buildings_height_source`, `roads_confidence`) zostały wygenerowane przed crash-em i są w
   `artifacts/tile-dk8-korycin-06-s25/qa_png/` (nieśledzone w `docs/reports/map`, jak w precedensach).
7. **Wyniki** (logi w `artifacts/tile-dk8-korycin-06-s25/`): graf **6 węzłów / 5 krawędzi** (DK8 w99899579
   3 odcinki 1265,3 + 312,2 + 473,2 m + unclassified w244405897 1846,7 m maxweight=10 + service w1517430135 32,4 m),
   **0 budynków w kaflu** (BDOT10k 2002: 0 w kaflu, 5 w +500 m, 638 w +4200 m; OSM: 0 w kaflu, 1186 w +4200 m —
   kafel to otwarte pola między zabudową; kafel 05 obok: 6/5/5, więc rzadka siatka jest realna, nie błędem);
   heightmap 2049² missing_samples=0, zakres 132–184 m, kotwica z = **168,08 m** PL-EVRF2007-NH; orto 8192²
   0 missing; 64 chunki GLB (**303 MiB High / 53 MiB Low**); far_field **High 80 352 / Low 10 289 tris**; KRTG
   `dk8-korycin-06_route.bytes` 1,0 KB (6 węzłów, 5 krawędzi, 4 z limit-tagami, hgv=destination 0), reachability
   **1 SCC (6/6)** — przejezdna w obie strony; terrain walls > 0,15 m: **0** (max 0,0); road_consistency: **0** przypadków
   (także 0 na trasie); road clearance: 294 907 sprawdzonych, **violations_after: 0**; edge closures: 0 podejrzanych par;
   `turn_restrictions.json`: 0 relacji OSM; 12 kamer kontrolnych (7 route_s + ortho_tile + 4 edge-*).
   Estymacja klatki (`streetscape_qa.json` mesh_budget, 11 kamer): max tris **High 1 937 991** (`route_s0146`),
   **Low 404 518** (`route_s0146`), materiały max 16 — wobec hipotez `docs/06` §6 (High ≤ 1,5–2 mln, Low ≤ 400–600 tys.)
   High na górnej granicy hipotezy (lasy + teren), Low w normie. Testy budżetowe **75 passed, 2 skipped**
   (2 pominięcia z izolacji `Data/raw/derived` — brak `bialystok-industrial-c/world`).
8. **Zakres oddania**: tylko `Data/Regions/dk8-korycin-06/`, prywatne produkty `Data/raw/derived/dk8-korycin-06/`
   (poza gitem, ~485 MB w prywatnym `derived` worktree), `Data/SourceManifests/dk8-korycin-06-far-field.manifest.json`,
   `dk8-korycin-06_route.bytes` + `.meta` (GUID `2208c84d710647be9f91e841fbe340c0`, bez kolizji) w Nav, ten ADR
   i `STATUS.md`. Bez zmian ProjectSettings / Packages / asmdef, bez kasowania `.meta`, bez merge i push.
   Import Win64 i visual-qa High clear/overcast wyłącznie po uzgodnieniu z liderem; bez importu odbiór playera
   oznaczony jako **oczekujący**.
9. **Ograniczenia dla ciężarówek, mosty, stan budowy** (audyt PBF, pas 300 m od osi, `seam_audit.log`):
   `maxaxleload=11.5` na DK8 (w99899579, w99899994, w337082094 — odległość 0 m); `maxweight=10` na drodze bocznej
   w244405897 (unclassified, wspólny węzeł n1556277019 z DK8, przecina bok W w 772875.0 610654.7 — plan km 7,409;
   **wykluczyć ten skręt dla zestawów > 10 t** przy aktywacji zleceń). Brak `hgv=no`, `maxheight`, `hazmat`,
   `maxlength`/`maxwidth` w badanym paśmie. Mosty/wiadukty na DK8 w kaflu: **0**; jedyny `bridge=yes layer=1` to kładka
   piesza path 558898766 (przecina bok S w 773980.2 609535.0). `highway=construction`/`proposed` w bbox kafla: **0**.
   Przejezdność konkretnej konfiguracji zestawu: **UNVERIFIED** (do odbioru po imporcie).

## Otwarte

1. Import Win64 + visual-qa High (clear + overcast) przed/po — po uzgodnieniu z liderem; odbiór playera oczekujący.
2. Test pary szwu `seams.py --tiles dk8-korycin-05,dk8-korycin-06` po scaleniu gałęzi 05; 06|07 po zbudowaniu 07.
3. `qa_report.py` crash przy pustym `buildings.geojson` (max() na pustej liście) — do poprawki w generatorze (poza
   zakresem tego zadania); obejście: 3 PNG z `docs/reports/map` + kopie w `artifacts/.../qa_png/`.
4. `route_obstacles`: 1 próbka `no-surface` na trasie 2051 m (odcinek gruntowy) — do weryfikacji wzrokowej po imporcie.
5. `route_start` maxspeed = 90 km/h wszędzie (tag OSM `maxspeed=90` na DK8); na wlocie service brak tagu → default
   50 km/h. Zgodność z oznakowaniem zamiejskim DK8 — UNVERIFIED.
