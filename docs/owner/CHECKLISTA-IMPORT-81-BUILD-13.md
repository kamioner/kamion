# Checklista pełnego importu 81 regionów i buildu Windows #13

Stan na `main=bc76fda498` (2026-12-22 08:20 UTC). Procedura złożona wyłącznie z istniejących skryptów i raportów:
`docs/owner/BUILD-12.md`, `artifacts/regen-wave-18-s25/reimport-all.ps1` + `reimport-worker.ps1` + `common.ps1`,
`scripts/build12-scope.py`, `scripts/build-12.ps1`, `scripts/import-region.ps1`, `scripts/build-windows.ps1`,
`artifacts/build11-s25/README.md` + `measure.ps1`, `artifacts/build11-s25`, `build12-s25`,
`codex-tekstury-wspolne-s25`, `codex-kafle-przebudowa12-s25`, `helium-rozmiar-buildu-s25`, `helium-katalog-build13-s25`,
`helium-rozmiar-dalej-s25`, `codex-siatki-wspolne-s25`, `codex-siatki-pomiar-s25`.
Każda komenda i parametr sprawdzona w kodzie (źródła w nawiasach). **Nic w tym zadaniu nie uruchomiono.**
`UNVERIFIED` = niepotwierdzone wykonaniem, `WORKING_VALUE` = wartość robocza z raportu.

Zakres 81 = `artifacts/regen-wave-18-s25/queue-full.csv` (54 kafle, wymusza to `common.ps1:15-16`) +
`Data/Plans/d67-etap1/queue.csv` (14) + `Data/Plans/d67-etap2/queue.csv` (13); razem 81 kafli etapów 1+2,
324 sceny regionów (po 4 na region: `World_<id>.unity`, `_Tile`, `_High`, `_High_Tile` — `reimport-files.ps1:15-25`)
plus Boot i DrivingLab (`build12-scope.py` `STARTUP_SCENES`). Wariant 68 kafli = sam etap 1 (`--stage 1`).

## 0. Warunki startu (wszystkie muszą być zielone przed pierwszym Unity)

1. **Baza main z `_Shared` — JUŻ W MAIN:** gałąź `codex-tekstury-wspolne-s25` (`a754e4f067`) jest scalona do main
   jako merge `45cde7b477` (sprawdzone `git branch --contains a754e4f067` → `main` na `bc76fda498`; kod `_Shared`
   w `WorldPbrMaterials.cs:22`, `RegionImporter.cs:50`). Bez `_Shared` build 81 kafli ma `data.unity3d` ≈ 43,24 GB
   > limit D74 25 GB (`helium-katalog-build13-s25/WYNIKI.md:87,124`).
2. **Bramka rozmiaru — aktualne szacunki (`WORKING_VALUE`/`UNVERIFIED`):** z `_Shared` 81 kafli to ok. **23,18 GB**
   (`codex-tekstury-wspolne-s25/WYNIKI.md:28` — ostrożny przelicznik reszty 0,8738 `UNVERIFIED`; stary szacunek
   14,89 GB przy kompresji LZ4HC 0,5612 był niepotwierdzony i go nie używamy). 136 kafli (W2b = 81 + 55 rural):
   **30,55–34,66 GB** (`helium-rozmiar-dalej-s25/WYNIKI.md:16,63-64`: wariant A1 0,8738 → 34,66 GB, hybryda
   23,18 + 55×0,5612 → 30,55 GB; `codex-siatki-wspolne-s25/WYNIKI.md` szacunek wspólnych siatek: 81 → 22,28–23,18 GB,
   136 → 33,14–34,66 GB). Oba warianty 136 kafli są powyżej limitu D74 25 GB, a 81 kafli (23,18 GB) jest blisko
   limitu — prawdziwy współczynnik kompresji poznamy dopiero po pełnym buildzie Win64 81 kafli.
3. **Bramka siatek — pełny import dopiero po werdykcie `codex-siatki-pomiar-s25`:** gałąź `codex-siatki-wspolne-s25`
   jest jeszcze poza main (nie w `git branch --contains` main); zlecenie pomiarowe ma tylko
   `artifacts/codex-siatki-pomiar-s25/task.md` — brak `WYNIKI.md`, werdykt `UNVERIFIED`. Zakres werdyktu wg task.md:
   EditMode + import knyszyn-w i tykocin + build Win64 + porównanie `data.unity3d` z 541 971 289 B + kadry
   przed/po + kolizje w playerze. Pełny import 81 regionów startuje dopiero po PASS tego werdyktu.
4. **Nie kasować `World/_Shared` razem z regionem:** `_Shared` leży obok katalogów kafli w
   `game/Assets/_Generated/World/` (gitignored) i ma przeżyć reimport każdego regionu — `Publish-TileImport`
   (`reimport-files.ps1:97-135`) czyści tylko wnętrze `World/<tile>` i rzuca „Ścieżka poza katalogiem docelowym
   kafla”, gdy coś wskazuje poza nie. Ręczne czyszczenie globu `World/*` SKASUJE `_Shared` — wtedy wszystkie
   regiony tracą wspólne tekstury/siatki i trzeba robić pełny reimport. „Zachować _Shared razem ze scenami i meta”
   (`codex-tekstury-wspolne-s25/WYNIKI.md:30`; `codex-siatki-wspolne-s25/WYNIKI.md` cc1bfd3743).
5. **EditMode TreeImpostorImportTests przed importem:** test jest w main od `45cde7b477`
   (`game/Assets/_Project/Tests/EditMode/TreeImpostorImportTests.cs`); komenda (parametr sprawdzony:
   `test.ps1:14` `[string]$Filter`, `test.ps1:31` → `-testFilter`):
   `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter TreeImpostorImportTests` → exit 0.
6. **Worktree budujący na dysku E:** `pwsh scripts/new-agent-worktree.ps1 -Name <nazwa> -Base <releaseSha> -Drive E [-NoLibrary]`
   (`BUILD-12.md` §2: reimport mierzy wolumin z litery ścieżki — pracować z fizycznej ścieżki `E:/kamion-wt/<nazwa>`).
   **Pułapka kodu:** `reimport-all.ps1 -Build12Stage 2` wymaga, żeby gałąź worktree nazywała się dokładnie
   `build12-s25` (`common.ps1` `Initialize-WaveRuntime` sprawdza `git branch --show-current -cne $waveName`,
   a `reimport-all.ps1:16-19` ustawia `$waveName='build12-s25'`). Dla worktree `build13-s25` ten check FAILuje —
   lider musi albo nazwać gałąź `build12-s25`, albo zlecić drobną parametryzację nazwy. `UNVERIFIED` po zmianie nazwy.
7. **`Data/raw/derived` = junction do main** (`common.ps1` `Initialize-WaveRuntime:47-51` to wymusza; pomiar dziś:
   ~55 GB, 95 wpisów w tym `cache`). Nie pisać do `Data/raw/derived` ani `Data/Regions/*/generated`.
8. `pwsh scripts/doctor.ps1` → exit 0.
9. `pwsh scripts/cab-lod0.ps1 -Require` → exit 0 (FBX `art-source/truck/interior/export/SM_CabInterior_LOD0.fbx`;
   brak = `pwsh scripts/cab-lod0.ps1 -Build`, ~9 min Blender 4.2).
10. Brak locka `artifacts/locks/PHONE_RUN` w main; jeśli jest — pętla `while (Test-Path ...) { Start-Sleep 60 }`
   (`BUILD-12.md` §2; slot pool `unity` też się na nim blokuje, `unity-slot.ps1`).
11. Czysty git w worktree (`reimport-all.ps1` wymaga czystego snapshotu), Unity zamknięty
   (`Assert-UnityClosed`; jeden proces Unity na katalog — `env.ps1` `Invoke-UnityBatch`).
12. Testy budżetowe zielone, **w 1 procesie** (bez `-n`, trwa pomiar wydajności), cwd = worktree:
   `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
13. Zakres i wejścia reimportu (read-only, bez Unity):
   `uv run --no-project python -B scripts/build12-scope.py --stage 2 --mode reimport` → exit 0, JSON z
   `regionIds` (81), `regionsFile=Data/build_regions.d67-etap2.json`, `regionsArgument=<tokeny etap1>`;
   tryb `reimport` sprawdza też `Data/Regions/<id>/route_start.json` i chunki GLB w `Data/raw/derived/<id>/world`.

## 1. Kolejność (każdy krok na pierwszym planie, dłuższy timeout; sloty heavy per krok)

```powershell
Set-Location E:/kamion-wt/<nazwa>
# (0) zakres — patrz wyżej, exit 0

# (1) Prefaby pojazdów (TRAKT + naczepa) pod slotem heavy — jak w BUILD-12.md §2:
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa>-truck
pwsh artifacts/build11-s25/measure.ps1 -Steps Preflight,TruckBuild -SlotOwner <nazwa>-truck
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner <nazwa>-truck
# po wyjściu z Unity: git status --porcelain -- game/ProjectSettings/ -> ewentualnie
# git checkout -- game/ProjectSettings/QualitySettings.asset
# potwierdź game/Assets/_Generated/Truck/Tractor4x2_TRAKT.prefab(.meta) i Trailer/Trailer_Curtainsider_Art.prefab(.meta)

# (1b) EditMode TreeImpostorImportTests PRZED importem (bramka z punktu 0.5, test w main od 45cde7b477):
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter TreeImpostorImportTests   # -> exit 0

# (2) Reimport 81 regionów Win64 Low+High — NAJPIERW dry-run obu wariantów, potem jeden na pierwszym planie:
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -Build12Stage 2 -Lanes 1 -WhatIf
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -Build12Stage 2 -Lanes 2 -WhatIf
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -Build12Stage 2 -Lanes 2   # lub 1, wg bramki miejsca
# stan: <worktree>/artifacts/build12-s25/run/etap2/reimport/<HEAD>/ (done/<tile>, reimport.complete)
# logi: main artifacts/build12-s25/etap2/logs/reimport-*.log + .../reimport/<Lane>/logs/import-region-*.log
# każdy kafel: scripts/import-region.ps1 -Region <tile> -BuildTarget Win64 -Tiers Low,High -MaterialTier High
# (CityBudget B domyślnie), każdy import pod własnym slotem heavy (common.ps1 Invoke-WaveUnity -> Invoke-WithHeavySlot)

# (3) Kontrole po reimporcie (bez Unity):
Test-Path artifacts/build12-s25/run/etap2/reimport/$(git rev-parse HEAD)/reimport.complete
uv run --no-project python -B scripts/build12-scope.py --stage 2 --mode scenes     # 81 regionów, komplet scen
uv run --no-project python scripts/check-build-scenes.py --regions '<spec z kroku 0>' --require-tiles --require-high
git status --porcelain -- game/ProjectSettings game/Packages ':(glob)**/*.asmdef'   # ma być pusto

# (4) Build Windows x64 (bez -WorldLow, -Development, -RegionsAllowMissing):
# UWAGA: bez -Build build-12.ps1 robi TYLKO preflight scen i wychodzi (build-12.ps1:19-21) — -Build jest wymagane:
pwsh scripts/build-12.ps1 -Stage 2 -Build
# równoważnie ręcznie (to samo robi build-12.ps1):
#   pwsh scripts/build-windows.ps1 -Slot -SlotOwner <nazwa>-player -RegionsFile Data/build_regions.d67-etap2.json -Regions '<regionsArgument z kroku 0>'
# wynik: artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe + build.json + build-id.json (contentHash, ADR 0276)
# log: artifacts/logs/build-win-<ts>.log; sukces = 'BUILD_RESULT: Succeeded'

# (5) Kontrole po buildzie:
uv run --no-project python -B scripts/build12-scope.py --stage 2 --mode scenes --log artifacts/logs/build-win-<ts>.log
uv run --no-project python scripts/package-windows.py artifacts/win/kamion-<ver>-<sha>-regions --dry-run
# rozmiar data.unity3d vs limit D74 25 GB (odczyt z build.json / BuildReport; z _Shared spodziewane ~23,18 GB
# WORKING_VALUE wg codex-tekstury-wspolne-s25/WYNIKI.md:28 — stary szacunek 14,89 GB odrzucony jako UNVERIFIED)

# (6) Testy EditMode w checkoucie Win64 (bez powrotnego reimportu, ADR 0261):
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64     # -> artifacts/tests/*.xml

# (7) Smoke run playera (exit 4 = wyjątek/brak zrzutu -> nie pakować):
pwsh scripts/build-windows.ps1 -SkipBuild -Run -Exe artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe -Scene knyszyn-w -Tier High -Fps 60 -RunSeconds 90 -ShotSeconds 45

# (8) Pomiar PC (ADR 0266; klasy w tools/pcperf/budgets/pc-budgets.json, WORKING_VALUE):
pwsh scripts/pc-metrics.ps1 -Exe <exe> -Scene knyszyn-w -Tier High -Fps 60 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany
# pełna matryca 34 przebiegów jak w #11 (BUILD-12.md „Pomiary w playerze"):
pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe <exe> -SlotOwner <nazwa>-metrics -OutDir artifacts/<nazwa>/pc

# (9) Visual QA przed|po (slot heavy, GPU, nie -nographics), High, clear i overcast, PNG do obejrzenia:
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa>-vqa
pwsh scripts/visual-qa.ps1 -Scene World_<id>_High -BuildTarget Win64 -Pc -Tier High -Width 1920 -Height 1080 -Lighting clear -OutputDir <dir>
pwsh scripts/visual-qa.ps1 -Scene World_<id>_High -BuildTarget Win64 -Pc -Tier High -Width 1920 -Height 1080 -Lighting overcast -OutputDir <dir>
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner <nazwa>-vqa

# (10) Paczka dla testerów (ADR 0271; --release = exit 3 przy otwartym blokerze licencyjnym R-P0-2):
pwsh scripts/build-windows.ps1 -SkipBuild -Exe <exe> -Package -PackageArgs '--allow-dirty'   # lub:
uv run --no-project python scripts/package-windows.py artifacts/win/kamion-<ver>-<sha>-regions
```

Per-kafel w kroku (2) importer sam jeszcze robi (bez Unity): `cc0_fetch.py` (sha256 skanów CC0, gdy manifest
obecny), `build_all.py --check --tier High` (exit 3 → pełny rebuild PBR ~4–8 min, ADR 0022) — `import-region.ps1`.
`build_world.py` NIE jest wywoływany w reimporcie: worker wymaga gotowych `chunk_0_0.glb` + `route_start.json`
i rzuca, gdy ich brak (`common.ps1` `Invoke-WaveImport`). Generacja `build_world.py --region <id>` tylko dla
kafli, których derived jeszcze nie ma (poza zakresem 81 — wszystkie 81 mają dane w main).

## 2. Wznowienie po przerwaniu

- Reimport jest idempotentny: stamp `done/<tile>` = hash wejścia (seed + biblioteka + `Data/Regions/<id>` +
  `derived/<id>/{world,signs,textures,props}`) i wyjścia (`reimport-worker.ps1:38-44`). **Ponów tę samą komendę**
  (ta sama rewizja HEAD, `-Build12Stage 2`, ta sama `-Lanes`): kafle ze zgodnym stampem są pomijane
  („gotowy”), reszta importowana od nowa; publikacja i `reimport.complete` dopiero po komplecie.
  Zachować katalog `artifacts/build12-s25/run/etap2/reimport/<HEAD>` i checkouty workerów `E:/kamion-wt/w18-<sha>-<lane>-<seed>`;
  `-KeepWorkers` zostawia je po sukcesie (`reimport-all.ps1:112`).
- Jeśli wejście zmieniło się w trakcie (library/textures/fingerprint) → skrypt rzuca „Ponów reimport” — to
  bezpiecznik, nie błąd: ponów od zera po ustabilizowaniu wejść.
- `measure.ps1 -Resume` pomija przebiegi pomiarowe z użytecznym werdyktem (zgodność EXE sha / rewizji /
  contentHash z `build-id.json`); `INVALID` jest ponawiany (`build11-s25/README.md` §3).
- Build i testy: po prostu ponów komendę — `build-12.ps1` wymaga `reimport.complete` dla bieżącego HEAD.

## 3. Miejsce na dysku

- Skrypt sam pilnuje: `Assert-ReimportSpace` przed startem, przed każdym workerem, przed każdym importem i przed
  publikacją każdego kafla; rezerwa `$reimportDiskReserve = 40GB` (`reimport-worktrees.ps1:1,66-72`).
- Plan liczy `workerBytes = max(3× derived/world, 2× _Generated/World/<tile>) + textures + props` na kafel
  (`Get-ReimportTileBytes`), stage biblioteki +2 GB (`reimport-all.ps1`); wypisuje wymagane GiB przed startem.
- Skala: `_Generated/World` 81 regionów builda #12 ≈ 95 GiB na dysku (tekstury 47,06 + Meshes/High 27,8 +
  Low 8,9 + WorldGI 4,2 + Instances 3,9 + Collision 1,6 + Sceny 1,1 GiB — `helium-rozmiar-buildu-s25`,
  `disk_stat_all81.json`); `Data/raw/derived` (junction, main) ≈ 55 GB (pomiar `du` 2026-12-22); zimna Library
  przy `-NoLibrary` doliczana osobno (`WORKING_VALUE`). Sprawdzać `Get-PSDrive` na dysku worktree (E:).
- Sprzątanie przed startem: `pwsh scripts/cleanup-disk.ps1 -WhatIf` → przejrzeć plan → `pwsh scripts/cleanup-disk.ps1`
  (`-IdleHours 2 -KeepApks 6` domyślnie).

## 4. Kontrole po drodze (wbudowane w skrypty — patrzeć na nie w logach)

- Per kafel: `IMPORT_RESULT: OK region=<tile> ... tiers=Low+High` w świeżym logu; zakaz wzorców
  `instances skipped|no href_m in trees_meta|no multi-view bake`; komplet 4 scen + `Instances.asset` + `.meta`
  (`Assert-TileScenes`); dla `bialystok-industrial-c` scena `WorldC_High_Tile.unity` musi zawierać
  `m_Name: col_yard_asphalt`; `groundBaseDepth` w `Instances.asset` gdy `plant-bases.json` > 0 (`reimport-worker.ps1`).
- Po reimporcie: `reimport.complete`; `build12-scope.py --stage 2 --mode scenes`; czysty `game/ProjectSettings`,
  `game/Packages`, asmdef; cofnij `QualitySettings.asset` / `M_Sky.mat` jeśli Unity ruszył (`common.ps1:94-113`).
  **Kontrola `_Shared`:** `Test-Path game/Assets/_Generated/World/_Shared` musi być zielone przed i po reimporcie
  (i po każdym ręcznym czyszczeniu `World/`) — `_Shared` nie jest częścią żadnego regionu i nie może zniknąć
  razem z kaflem (punkt 0.4).
- Po buildzie: `BUILD_RESULT: Succeeded`; postbuild (ADR 0276) exit 5 = brak `build-id.json`; launcher per region;
  `check-build-scenes.py --require-tiles --require-high`; rozmiar `data.unity3d` ≤ 25 GB (D74) — szacunek dla 81 kafli
  z `_Shared` to 23,18 GB `WORKING_VALUE` (`codex-tekstury-wspolne-s25/WYNIKI.md:28`), blisko limitu, więc pomiar
  z buildu jest decydujący.
- Player: run exit 0, brak `Exception|Crash!!!|NullReference`, zrzut PNG; pomiar exit 0 = w budżecie.

## 5. Kryteria przerwania (abort)

1. Import kafla: exit ≠ 0 lub brak `IMPORT_RESULT: OK` → worker rzuca, cały reimport się zatrzymuje
   („Import przerwany … Po naprawie ponów to polecenie”) — napraw przyczynę, ponów tę samą komendę.
2. W logu importu `instances skipped|no href_m|no multi-view bake` lub brak kompletu scen → przerwij (j.w.).
3. Zmiana wejść w trakcie (hash biblioteki/tekstur/wejścia kafla) → „Ponów reimport” — zatrzymaj, ustabilizuj wejścia.
4. `Assert-ReimportSpace` (za mało miejsca + rezerwa 40 GiB) → zwolnij dysk (`cleanup-disk.ps1`), ponów.
5. Planowany stop: utwórz pusty plik `STOP` w `artifacts/regen-wave-18-s25/` worktree — worker rzuca
   „STOP przed kolejnym importem” przed kolejnym kaflem (`reimport-worker.ps1:37`).
6. Kafel gorszy niż przed (budżet / VQA przed-po) → wstrzymaj i opisz (reguła z `codex-kafle-przebudowa12-s25/task.md`).
7. Build: exit ≠ 0 lub brak `BUILD_RESULT: Succeeded` → nie publikować; run playera exit 4 → nie pakować;
   `data.unity3d` > 25 GB → bloker wydania D74.
8. Brak/werdykt `codex-siatki-pomiar-s25` (brak `artifacts/codex-siatki-pomiar-s25/WYNIKI.md` lub werdykt ≠ PASS)
   → NIE startować pełnego importu 81 regionów (punkt 0.3). To samo przy nieudanym
   `test.ps1 -Filter TreeImpostorImportTests` (punkt 0.5).
9. `_Shared` zniknęło z `game/Assets/_Generated/World/` (np. po ręcznym czyszczeniu globu `World/*`) → przerwij,
   przywróć `_Shared` (pełny reimport lub kopia z main) zanim kolejny kafel się opublikuje (punkt 0.4).

## 6. Czasy (WORKING_VALUE, z raportów — nie zmierzone dla #13)

- Reimport 81 kafli w jednym projekcie: 8,40–10,24 h (`codex-tekstury-wspolne-s25/WYNIKI.md`, ekstrapolacja ×81
  z 2 regionów); runner z VQA i publikacją: plan 40–55 h, mediana 884,6 s/kafel (`BUILD-12.md` „Czas dogrywki”).
- Build kafla ~2 min generator + import; pierwszy build w checkoucie z Library pod Androidem =
  pełny reimport Win64 (ADR 0261) — dlatego import z `-BuildTarget Win64`.
- `cab-lod0.ps1 -Build` ~9 min; rebuild PBR `build_all.py` ~4–8 min gdy check exit 3.

## 7. Niesprawdzone / do decyzji lidera (UNVERIFIED)

- ~~Scalenie `_Shared` (`a754e4f067`) do main~~ — ZROBIONE: merge `45cde7b477` w main `bc76fda498` (sprawdzone
  `git branch --contains a754e4f067`).
- Werdykt `codex-siatki-pomiar-s25` — brak `artifacts/codex-siatki-pomiar-s25/WYNIKI.md`, gałąź
  `codex-siatki-wspolne-s25` poza main; pełny import 81 czeka na PASS (punkt 0.3).
- Nazwa gałęzi worktree vs hardkodowane `build12-s25` w `reimport-all.ps1`/`common.ps1` (punkt 0.6; ten sam check
  w `build-12.ps1:29`).
- Szacunek `data.unity3d` z `_Shared`: **23,18 GB dla 81 kafli** (`codex-tekstury-wspolne-s25/WYNIKI.md:28`,
  przelicznik reszty 0,8738 `UNVERIFIED`) i **30,55–34,66 GB dla 136 kafli** (`helium-rozmiar-dalej-s25/WYNIKI.md:16,63-64`;
  `codex-siatki-wspolne-s25/WYNIKI.md`: 22,28–23,18 / 33,14–34,66 GB) — stary 14,89 GB (LZ4HC 0,5612) odrzucony.
  Prawdziwy współczynnik kompresji zmierzymy dopiero w pełnym buildzie Win64 81 kafli. Mieszany build
  starych/nowych regionów i przejazd przez granicę po migracji (`codex-tekstury-wspolne-s25/WYNIKI.md`).
- Konflikt nazwy `E-2_27981.png` (różne SHA w `dw669-starosielce`) — `_Shared` izoluje po SHA-256, import w Unity
  `UNVERIFIED` (`helium-rozmiar-buildu-s25/WYNIKI.md` §2b).

Źródła: `docs/owner/BUILD-12.md`; `artifacts/regen-wave-18-s25/{common,reimport-all,reimport-worker,reimport-files,reimport-worktrees}.ps1`;
`scripts/{build12-scope.py,build-12.ps1,import-region.ps1,build-windows.ps1,unity-slot.ps1,env.ps1,test.ps1,visual-qa.ps1,cab-lod0.ps1,check-build-scenes.py,package-windows.py,cleanup-disk.ps1,doctor.ps1}`;
`artifacts/build11-s25/{README.md,measure.ps1}`; `artifacts/{codex-tekstury-wspolne-s25,codex-kafle-przebudowa12-s25,helium-rozmiar-buildu-s25,helium-katalog-build13-s25,helium-rozmiar-dalej-s25,codex-siatki-wspolne-s25}/WYNIKI.md` + `artifacts/codex-siatki-pomiar-s25/task.md`;
ADR 0011, 0012, 0022, 0229, 0260, 0261, 0266, 0271, 0276.
