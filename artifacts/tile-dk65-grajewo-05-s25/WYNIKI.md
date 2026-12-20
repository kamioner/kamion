# WYNIKI — `tile-dk65-grajewo-05-s25` (`dk65-grajewo-05`)

- **Gałąź / worktree:** `tile-dk65-grajewo-05-s25` (`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-05-s25`)
- **Region:** `dk65-grajewo-05` — DK65 Mońki – Grajewo, odcinek 05 (`d67-etap3`, komórka (-16,15), powiat 2008), bbox EPSG:2180 [744203, 625919, 746251, 627967], kotwica (745227, 626943, **128.84 m** EVRF2007)
- **ADR:** [docs/adr/0985-region-dk65-grajewo-05.md](../../docs/adr/0985-region-dk65-grajewo-05.md)
- **Wynik:** **PASS offline (staging → ingest → build_region → build_world → export-route → check-route → pytest budżetowy → QA szwów/PBF → topview obejrzane)**. Import Win64 i odbiór playera **oczekujące** (nie wykonywane bez uzgodnienia z liderem).

## Podsumowanie liczb (zmierzone)

| Element | Przed | Po |
|---|---|---|
| Status regionu | `definition_only: true`, bez produktów | produkty wygenerowane, `origin.z = 128.84 m` |
| Staging prywatny `Data/raw` | junctiony do main (`gugik`, `osm`, `derived`) | prywatne katalogi, **12/12** plików z `F:\kamion-archiwum\cache-prep\dk65-grajewo-05` (SHA-256 + rozmiar zgodne przed/po kopii) + kesz OSM `pkl` (101 898 964 B) |
| NMT (`wave-offline-nmt-dk65-grajewo-05`) | brak | 2049×2049, `missing_samples=0`, 111.73–138.82 m (śr. 127.07), 4/4 arkusze **2024-06-27** PL-EVRF2007-NH, kafel+32 m pokryte |
| ORTO (`wave-offline-orto-dk65-grajewo-05`) | brak | 8192×8192 @0.25 m, `missing_pixels=0 / 67 108 864`; 3 arkusze 2024 + N-34-94-C-b-4-1 **2025** (styk roczników w SE) |
| BDOT10k/LoD1/LoD2 | brak | paczki 2008 (SHA OK z manifestów) |
| Graf drogowy | brak | **60 węzłów, 57 krawędzi, 6604.9 m**; DK65 ref=65: 13 krawędzi, 2386.5 m, 2 pasy, `oneway=no`, maxaxleload=10, maxspeed=90 |
| Budynki | brak | **94** (86 BDOT10k + 8 OSM; wysokości: 76 LoD1-2024, 10 BDOT, 1 OSM, 7 default; p50 4.86 m, max 10.43 m) |
| `build_region --offline-index` | — | exit 0, **30.6 s** |
| `build_world --context --refresh-restrictions` | — | exit 0, **801.2 s** (slot heavy zajęty/zwolniony) |
| Chunki GLB (64) | — | **368.77 MiB High / 108.50 MiB Low**; `world/` 528.80 MiB; **184 297** instancji |
| `far_field` | — | 4.37 MiB High (63 338 tris) / 367 KiB Low (6 932 tris) |
| `export-route.py` | brak | **1194 pkt, 2386.7 m** → `route_start.json`; `build_world --check-route`: **„trasa OK (14 węzłów)”** |
| `terrain_walls_qa` | — | **0** ścian > 0.15 m (max 0.0) |
| `road_consistency_qa` | — | 3 `lane_blind_end`, **0 na trasie** |
| `route_obstacles` (trasa 2386 m) | — | **colliders 0, visual 0, no-surface 3** |
| KRTG v2 | — | 3706 B (niecommitowany, ADR 0166); reachability: główna SCC 55 węzłów/54 krawędzie |
| Testy budżetowe GIS | — | **`75 passed, 2 skipped` w 93.58 s** (exit 0, pod slotem heavy) |

## Szwy, HGV, mosty, budowa, kolej, woda

- **Szew E `dk65-grajewo-04 → 05` (x=746251):** plan (746251.000, 626657.324), way 1471753530 → węzeł grafu delta **0.0000 m**, z=129.13 m; way przechodzi przez krawędź w obie strony (OSM).
- **Szew N `dk65-grajewo-05 → 06` (y=627967):** plan (744260.044, 627967.000), way 272699574 → delta **0.0000 m**, z=114.01 m; way przechodzi w obie strony.
- **Trasa DK65 dwukierunkowo:** start→end = end→start = **14 węzłów / 2386.492 m**.
- **HGV:** `maxaxleload=10`, `maxspeed=90` na DK65; brak `hgv=no`/`maxweight`/`maxheight`; 0 relacji restriction; 2 węzły `barrier=gate`. Legalność HGV poza maxaxleload: UNVERIFIED.
- **Mosty/tunele: 0, budowy/proposed: 0, woda: 0** (kafel + 100 m). **Kolej:** Rail Baltica w166369633 min. **380.17 m** od DK65, bez przecięcia (poza kaflem) — zgodne z rejestrem bez flagi rail.

## Zmienione pliki (w gicie)

- `Data/Regions/dk65-grajewo-05/` (`region.yaml` — origin.z, `build_manifest.json`, `buildings.geojson`, `ortho.json`, `roads.graph.json`, `terrain.json`, `route_start.json`, `generated/*.json`)
- `Data/SourceManifests/dk65-grajewo-05-far-field.manifest.json`
- `docs/reports/map/dk65-grajewo-05_{hillshade_roads,buildings_height_source,roads_confidence,ortho_alignment}.png` + `dk65-grajewo-05_qa.json`
- `docs/adr/0985-region-dk65-grajewo-05.md`
- `STATUS.md`, skrypty/dowody w `artifacts/tile-dk65-grajewo-05-s25/`

Poza gitem (lokalne, worktree): `Data/raw/{gugik,osm,derived}` prywatne (12 plików + pkl + `derived/dk65-grajewo-05/` ~529 MiB), `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk65-grajewo-05_route.bytes` (niecommitowany, ADR 0166).

Nie zmieniano: `game/ProjectSettings/`, `game/Packages/`, `.asmdef`, `.meta`, wspólnych junctionów `Data/raw` (main na C: nietknięty), innych worktree. Bez merge i push.

## Dowody (`artifacts/tile-dk65-grajewo-05-s25/` w worktree + kopia w main)

- `stage.ps1` / `stage.log` (12/12 SHA), `ingest.log`, `build_region.log`, `build_world.log` + `build_world.rc.txt` (exit 0, 801.2 s), `export_route.log`, `check_route_post.log` („trasa OK (14 węzłów)”), `pytest_budget.log` + `.rc.txt` (75 passed, 2 skipped), `qa_report.log`, `measure_summary.log`, `route_obstacles.log`
- `audit_pbf_and_seams.py` / `.log`, `seam_osm_check.py` / `.log`, `rail_check.py`
- `topview/01..06_*.jpg` (obejrzane — DK65 zgodne z orto, szwy na przecięciach planu)
- `render_topviews.py`, `run_build_world.ps1`, `run_pytest.ps1`, `measure_summary.py`

## Czego nie zrobiono

- Import Win64 i `visual-qa` High (clear/overcast, przed/po) w Unity — oczekujące na uzgodnienie z liderem; odbiór playera oznaczony jako oczekujący.
- Pełny raport `qa/seams.py` dla par 04/05 i 05/06 — sąsiedzi nie mają jeszcze `derived` w main (sprawdzono: plan + OSM + węzły brzegowe, delta 0.0000 m).
- 3 próbki `no-surface` na trasie — do odczytu w playerze.

## Następny krok dla lidera

Po scaleniu `tile-dk65-grajewo-05-s25` i skopiowaniu `Data/raw/derived/dk65-grajewo-05` z worktree do main (przed usunięciem worktree) wykonać:
```powershell
pwsh scripts/import-region.ps1 -Region dk65-grajewo-05
pwsh scripts/visual-qa.ps1 -Scene World_dk65-grajewo-05 -Tier High -Lighting clear -OutputDir artifacts/tile-dk65-grajewo-05-s25/vqa-High-clear
pwsh scripts/visual-qa.ps1 -Scene World_dk65-grajewo-05 -Tier High -Lighting overcast -OutputDir artifacts/tile-dk65-grajewo-05-s25/vqa-High-overcast
```
oraz przejazd obu szwów w obie kierunki i wpisanie potwierdzonych `route_links`.
