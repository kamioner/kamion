# ADR 1008 — kafel korytarza `dk8-korycin-07` (DK8 Katrynka → Korycin, odcinek 6)

Status: Proposed (zadanie `tile-dk8-korycin-07-s25`, gałąź `tile-dk8-korycin-07-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli i plan DK8), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin rocznika NMT na szwach),
ADR 0960 (luki NMT / PRG — dla tego kafla brak luk i brak wyjątków), ADR 1007 (poprzedni kafel łańcucha), plan
`Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md`
(ADR 1008 przydzielony tam kaflowi `dk8-korycin-07`).

## Kontekst

Korytarz etapu 0 planu Podlasia, etap 5 (d67): DK8 od Katrynki do Korycina. Kafel 07 to komórka (-2,8) siatki ADR 0203.
Rejestr `tools/worldgen/regions.py` i katalog `Data/Regions/dk8-korycin-07/` istnieją z definicją
(`status: definition_only`); kafel nie był nigdy budowany (brak `build_manifest.json` przed zadaniem). Zależność kolejki:
`dk8-korycin-06` (zbudowany na gałęzi `tile-dk8-korycin-06-s25`, ADR 1007 — spełniona).

## Decyzja

1. **Geometria kafla** (z rejestru/zlecenia): EPSG:2180 bbox [772875 611583 774923 613631] (2048 × 2048 m),
   kotwica (origin) 773899 612607, wysokość Z z NMT PL-EVRF2007-NH (wyznacza `build_region` → **150,38 m**), TERYT powiat
   2002 (2008 i 2011 tylko far_field). Osie Unity: X = wschód, Y = góra, Z = północ (ADR 0003). Bez flag `water`/`rail`
   w rejestrze.
2. **Źródła (offline, z cache tylko do odczytu)**: OSM `podlaskie-261108.osm.pbf` (sha256 `0ff26cd4…c3869d`,
   manifest `osm-geofabrik-podlaskie`); NMT 1 m 2025 PL-EVRF2007-NH arkusze N-34-107-A-a-2-2, N-34-107-A-a-2-4,
   N-34-107-A-b-1-1, N-34-107-A-b-1-3 (indeks `wave-offline-nmt-dk8-korycin-07`); ortofoto RGB 0,25 m 2024 te same godła
   (indeks `wave-offline-orto-dk8-korycin-07`); paczki powiatowe BDOT10k / LoD1 2024 / LoD2 2017 dla 2002, 2008, 2011.
   Cache przygotowany: `F:\kamion-archiwum\cache-prep\dk8-korycin-07` (SHA zgodne z manifestami).
   Staging prywatny w worktree własnym skryptem `artifacts/tile-dk8-korycin-07-s25/stage-dk8-korycin-07.ps1`
   (`stage-podlasie.ps1` obsługuje wyłącznie `podlaskie-NNN-NNN`): odpięcie junctionów `Data/raw/{gugik,osm,derived}`
   (usunięcie samego linku, dane main nienaruszone — zweryfikowane po stagingu) i kopia **18 plików / 794 817 309 B**
   z cache do prywatnego `Data/raw`, SHA-256 **18/18 zgodne** przed i po kopii względem `Data/SourceManifests`
   (`staging.log`, `verify_cache.py`). Bez zapisu do wspólnych junctionów, junctiony NIE przestawiane na F:,
   cache tylko do odczytu. `--offline-index`.
3. **Pin NMT**: `sources.authored.json` z `pins.nmt_year = "2025"` — cały łańcuch DK8 budowany z serii 2025, więc
   wspólne kolumny szwów pochodzą z tych samych arkuszy (ADR 0209/0212). Wszystkie 4 arkusze kafla (z marginesem) są
   z 2025 — pin zgodny z indeksem. **Styki NMT z kaflem 06**: wspólne godła N-34-107-A-a-2-4 i N-34-107-A-b-1-3 mają
   identyczne SHA-256 i daty (2025-05-21 / 2025-05-12) po obu stronach szwu. Kontrola `mosaic_nodes` z marginesem
   32 m: NMT rdzeń 0 luk (heightmap 2049², `missing_samples=0`), orto 0 nodata (8192², 0/67 108 864 missing),
   kafel w 100 % wewnątrz PRG (ADR 0960 pkt 3 — bez kontynuacji za granicą).
4. **Szwy planu** (współrzędne EPSG:2180, kierunek do Korycina), sprawdzone w obu kierunkach na osi DK8 z lokalnego
   PBF (`artifacts/tile-dk8-korycin-07-s25/seam_audit.log`):
   - z `dk8-korycin-06` · do `dk8-korycin-07` · południowa krawędź y=611583 · plan 774725.1 611583.0 ·
     zmierzone przecięcie way 99899579 (ref=8, trunk, lanes=2, maxspeed=90) **774725.143 611583.000, Δ 0,043 m**;
   - z `dk8-korycin-07` · do `dk8-korycin-08` · północna krawędź y=613631 · plan 774834.9 613631.0 ·
     zmierzone przecięcie way 99899994 (ref=8, trunk, lanes=2, maxspeed=90) **774834.922 613631.000, Δ 0,022 m**.
   Oba przecięcia zgodne z węzłami granicznymi `roads.graph.json` (z_terrain 152,98 m / 153,91 m). Oś DK8 ciągła
   przez kafel (w99899579 105,5 m + w99899994 1945,5 m, ten sam PBF). Pozostałe drogi przecinające boki:
   S 5 (DK8 + 4 track), N 4 (DK8 + 3 track), W 3 track, E 4 track — same `track`, bez relacji z DK8 wewnątrz kafla
   (0 węzłów degree ≥ 3, `junction_checks.authored.json` puste). Sąsiad 06 zbudowany, 08 jeszcze `definition_only` —
   test pary szwu `seams.py --tiles dk8-korycin-06,dk8-korycin-07` możliwy po scaleniu 06; z 08 UNVERIFIED do zbudowania 08.
5. **Trasa kontrolna** (`route_endpoints.json`, authored_override z `codex-road-dk8-north-s25/pomiar.json`):
   start 774725.1 611583.0 → end 774834.9 613631.0 (oba na szwach), via 3 punkty osi DK8; `--check-route` zielony
   (5 węzłów na trasie); export `route_start.json` 2972 pkt / 5943 m (trasa kumulatywna łańcucha DK8). Odbiór pasa
   i zestawu po imporcie — UNVERIFIED.
6. **Potok** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, foreground, cwd = worktree, slot heavy przed `build_world`
   i zwolniony w finally): `wave_inputs.py Data/Plans/d67-etap5 --tiles dk8-korycin-07 --write` → `ingest.py --region
   dk8-korycin-07` (KAMION_OFFLINE=1, „accepted offline index”) → `build_region.py --region dk8-korycin-07
   --offline-index` → `build_world.py --region dk8-korycin-07 --check-route` → `--context --refresh-restrictions` →
   `export-route.py` → `junction_topview.py`, `edge_closures_check.py dk8-korycin-07`, `route_obstacles.py --tiles
   dk8-korycin-07` → testy budżetowe `tests/gis/test_budget_0221.py test_typology_0238.py test_world_v31.py
   test_hero_bridge.py`.
7. **Wyniki** (logi w `artifacts/tile-dk8-korycin-07-s25/`): graf 3 węzły / 2 krawędzie, 0 budynków w kaflu;
   heightmap 2049² 0 braków, zakres 145,59–179,38 m; orto 8192² 0 missing; kotwica z = **150,38 m** PL-EVRF2007-NH;
   `build_world` exit 0 w **429 s** (slot heavy): 64 chunki GLB (**302 MiB High / 52 MiB Low**), far_field
   **101 244 High / 13 105 Low** tris; terrain walls > 0,15 m: **0** (max 0,0); road consistency: **0** na trasie;
   edge closures: **0** podejrzanych par; route_obstacles 5943 m — **0 kolizji / 0 wizualnych / 1 no-surface**
   (trasa kumulatywna łańcucha — próbka poza kaflem, UNVERIFIED); turn_restrictions odświeżone z PBF: **0 relacji
   `type=restriction`**; KRTG `dk8-korycin-07_route.bytes` wygenerowany lokalnie (niecommitowany, ADR 0166);
   testy budżetowe **75 passed, 2 skipped** (92 s; 2 skippy z izolacji `Data/raw/derived` — jak w kaflach 04/06).
   `qa_report.py` zakończył się wyjątkiem `max() empty` — kafel ma 0 budynków, a raport zakłada ≥ 1
   (edge case narzędzia poza zakresem oddania; zgłoszone w STATUS/WYNIKI).
8. **Zakres oddania**: tylko `Data/Regions/dk8-korycin-07/`, prywatne produkty `Data/raw/derived/dk8-korycin-07/`
   (poza gitem, worktree), `Data/SourceManifests/*dk8-korycin-07*.json`, ten ADR i `STATUS.md`. Bez zmian
   ProjectSettings / Packages / asmdef, bez kasowania `.meta`, bez merge i push.
9. **Ograniczenia dla ciężarówek** (audyt PBF, pas 300 m od osi, `seam_audit.log`): `maxaxleload=11.5` na odcinkach
   DK8 (w99899579, w99899994, w337082087, w337082094 — odległość 0 m); `maxweight=10` na drodze bocznej w244405897
   (unclassified, wspólny węzeł z osią — wykluczyć skręt dla zestawów >10 t); brak `hgv=no`, `maxheight`, `hazmat`
   w pasie. Mosty/wiadukty: **0** w bbox+100 m; budowy `construction`: **0**. Przejezdność konkretnej konfiguracji
   zestawu: UNVERIFIED (do odbioru po imporcie).
10. **Wizualny odbiór**: import Win64 i visual-qa High (`clear` + `overcast`) wyłącznie po uzgodnieniu z liderem —
    bez importu odbiór playera oznaczony jako **oczekujący**. Bez Unity wykonano oględziny PNG z
    `junction_topview.py` (289 prymitywów, materiały road_asphalt/shoulder_gravel/marking_white/barrier_steel).

## Odtworzenie
```
pwsh -NoProfile -File artifacts/tile-dk8-korycin-07-s25/stage-dk8-korycin-07.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/wave_inputs.py Data/Plans/d67-etap5 --tiles dk8-korycin-07 --write
KAMION_OFFLINE=1 wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-07
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-07 --offline-index
pwsh -NoProfile -File artifacts/tile-dk8-korycin-07-s25/run_build_world.ps1   # slot heavy, build_world --context --refresh-restrictions, QA, pytest
```
