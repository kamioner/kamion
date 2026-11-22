# STATUS full-build-5-s24 (build #5 Windows po falach 0323-0326, fala 7)
- 10:50 krok 5: merge main (0a9407cd4) -> build/win 1fd7931e5 (STATUS.md = build/win, merge-base --is-ancestor OK). run-chain.ps1 (import potokowy za falą 7, najpierw 3 świeże kafle C/Maczka/Tykocin) uruchomiony.
- NASTĘPNY KROK: `cat artifacts/full-build-5-s24/chain.status`

# STATUS full-build-4-s24 (build #4 Windows po falach 0320/0321/0322 + route-start + gps-dk8; fala 6 regen-wave-6-s24)
- 19:48 krok 1: merge origin/main (37eaab4f7) do build/win, konflikt STATUS.md -> wersja build/win. Fala 6 (54 kafle) uruchomiona w .claude/worktrees/regen-wave-6-s24 (3 łańcuchy heavy).
- 01:42 krok 2 w toku: import potokowy za falą 6 (run-chain.ps1, kolejność ukończenia), 19/54 OK; maczka czeka na redo po poprawce furniture.py (gałąź fali).
- 04:24 krok 2 OK: 54/54 importów Win64 exit 0 (potokowo za falą, kolejność ukończenia; dk65-02 dokończony po restarcie pętli, IMPORT_RESULT OK). Merge origin/regen-wave-6-s24 (261cba69a): konflikt tylko STATUS.md (skrypt nie przerwał - $LASTEXITCODE nadpisany przez git log; rozwiązane ręcznie -> 2c0bfae31), dane = gałąź fali, 0 niezgodnych manifestów po scaleniu (bez ponownych importów). InstallBatch 0, check-build-scenes 0.
- 04:36 krok 3: EditMode Win64 1525 / 1524 pass / 0 fail / 1 skip (artifacts/tests/editmode-20261122-042533.xml).
- 05:19 krok 4 OK: build exit 0, 2615 s, BUILD_RESULT errors=0 warnings=7, artifacts/win/kamion-0.1.0-2c0bfae312-regions (13 328,7 MB, 246 plików, content 12bc3d0e2049), check-build-scenes --log: 218 scen, 54+54, missing 0. Bez ADR 0323-0325 (decyzja lidera).
- 05:23 krok 6 (pc-metrics, PC bez Unity/python, sloty puste): zalecany High/60 1920x1080 PASS (p50/p95/p99 16,67/16,67/16,67, max 17,02 ms, GPU p95 8,14 ms, CPU gł. p95 4,35 ms, prywatna 1613 MB, VRAM 900 MB, draw p95 1548, tris p95 3,31 M, GC 0); min Low/30 PASS (33,33/33,34/33,34, max 33,52, GPU p95 10,85, prywatna 965 MB, VRAM 380 MB, draw p95 777). informational (maszyna nie referencyjna). artifacts/pc/DOM/20261122-052014, -052215.
- 06:29 krok 5 OK: przejazd C -> Tykocin (runs/20261122-052420, -nav_log 5): 28 nóg, 43 837 m, 27 przejść kafli, 0 zjazdów z trasy/reroute (onRoute=True od t=9 s do celu), na DK8 przy starcie w C brak "zawróć" (t=180-240: rondo 2. zjazd gen. Maczka); "Cel osiągnięty" Pl. Czarnieckiego ~t=3440; WM_CLOSE ręcznie 600 s po wjeździe na kafel tykocin (watcher szukał runs/<ts>/player.log - kopiowany dopiero po wyjściu), exit 0, 0 wyjątków. Klatki t>10 s: 231 398, 59,97 FPS, p50/p95/p99/p99,9 16,67/16,67/16,67/16,99 ms, max 93,9 ms (t=251,7), >33 ms 36 (0,016 %), >50 ms 13, >100 ms 0; 1 luka streamingu 1067 ms przy starcie (t=5,7 s). 385 klatek co 10 s, 0 miniatur z magentą.
- Klatki: P1 zielona brama prętowa w poprzek prawej jezdni gen. Maczka (kafel bialystok-maczka, lok. ~(365,-2), t=250; ciężarówka przejeżdża przez nią). Most kratownicowy w Tykocinie widoczny (t=3341-3361), B-16 3,7 m / B-18 12 t przy wjeździe na most + HUD; Narew pod mostem słabo czytelna z kabiny. Brak jasnych łat na DW671 (t=2541-3441). Trasa nadal przez most 12 t (legs over a truck limit 1) - P2 jak w #3.
- Wideo: artifacts/full-build-4-s24/video/bialystok-knyszyn-tykocin-build4-timelapse.mp4 (38,4 s, 10 kl/s, 33 MB), -720p.mp4 12 MB. Arkusze: sheets/ (25).
- KONIEC build #4. Dowody: C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-4-s24\

# STATUS full-build-3-s24 (D95: build #3 Windows, przejazd C -> Tykocin, pc-metrics na pustym PC, próbna paczka)
- 09:56 krok 1 OK: cofnięte 4 pliki po imporcie/VQA, merge origin/main (0ba241787) -> de1108f8a (konflikt STATUS.md -> wersja build/win). d67-full = 54 regiony. Data/raw/derived = junction do main.
- 09:57 krok 2-4 uruchomione odłączone: artifacts/full-build-3-s24/run-chain.ps1 (54 x import-region Win64 -> InstallBatch -> check-build-scenes -> EditMode Win64 -> build-windows -Regions d67-full). Bez TruckAssetBuilder/build-lab (brak zmian builderów od edeb58232).
- 12:58 krok 2 OK: 54/54 importów exit=0 (166-310 s/region, łącznie 3 h 01 min). WORLD_MEMORY: High suma 10 484 MB / śr. 194 MB / max 626 MB (bialystok-bojary); Low suma 4 430 MB / śr. 82 MB / max 257 MB (bojary). Tabela: artifacts/full-build-3-s24/world_memory.txt, wm_sorted.txt.
- 13:08 krok 3: EditMode Win64 1519 / 1517 pass / 1 FAIL / 1 skip (editmode-20261121-125855.xml). Jedyna porażka znana: RegionSelectTests.ShippedCatalog_D67Full_IsD67PlusTheD71Regions (oczekuje 39, katalog ma 54 - test nieaktualny). EditorBuildSettings.asset po imporcie C (+WorldC) cofnięty przed buildem.
- 13:52 krok 4 OK: build exit=0 2646 s, artifacts/win/kamion-0.1.0-260557197f-regions (13 362 MB, 246 plików, 158 plików treści, content 215b00493ad3), BUILD_RESULT errors=0 warnings=7, check-build-scenes --log: 218 scen, 54 regiony + 54 kafle, missing 0. Nazwa bez -dirty.
- 13:57 krok 6 (pc-metrics, PC bez Unity/python/pytest, CPU tła 27-31 %): zalecany High/60 1920x1080 PASS (60,0 FPS, p50/p95/p99 16,67/16,67/16,67, max 17,0 ms, GPU p95 7,1 ms, prywatna 1585 MB, VRAM 902 MB, draw p95 1473, GC 0); min Low/30 PASS (30,0 FPS, p99 33,34, max 35,1, prywatna 1004 MB, VRAM 380 MB, draw p95 736). informational (maszyna nie referencyjna).
- 14:00 krok 5: przejazd C -> Tykocin 4800 s (run-corridor.ps1, corridor.status), watcher zamyka player 600 s po wjeździe na kafel tykocin.
- 15:07 krok 5 OK: przejazd C -> Tykocin jednym przebiegiem (runs/20261121-140003): 28 nóg, 43 837 m, przejścia kafli C -> DK8 -> Maczka -> Kleeberga -> Knyszyńska -> dk65-01..11 -> knyszyn-s -> knyszyn -> knyszyn-w -> dw671-tykocin-01..09 -> tykocin; "Cel osiągnięty" na Pl. Czarnieckiego ~t=3550 s; player zamknięty WM_CLOSE 600 s po wjeździe na kafel tykocin, exit 0, 0 wyjątków. Klatki (t>10 s, 239 523): 59,97 FPS, p50/p95/p99/p99,9 16,67/16,67/16,67/16,95 ms, max 77,9 ms, >33 ms 37 (0,015 %), >50 ms 15, >100 ms 0; jedna luka streamingu 1087 ms przy starcie. 398 klatek -shot_every 10: 0 px magenty (skan), bez szlabanów kafli i ścian zieleni.
- Błędy z klatek: P2 GPS "zawróć" na al. Tysiąclecia (DK8) t=180-240 mimo nav-uturn-alt (3 reroute w C, ostatni +1,5 km); P2 trasa prowadzi 40 t przez most na Narwi z ograniczeniem 12 t / 3,7 m (log: legs over a truck limit 1), przed mostem nie widać tarcz B-16/B-18 w świecie (tylko HUD); P2 jasne prostokątne łaty asfaltu z ostrymi krawędziami na DW671 (t=2541, 2581, 2881, 3221, 3441); P3 ciemne smugi na wjeździe na rondo DK65 (t=1530); Dom Klattów (ul. Kościelna) poza trasą - niezweryfikowany.
- Wideo: video/bialystok-knyszyn-tykocin-build3-timelapse.mp4 (39,8 s, 10 kl/s = 100x, 36,2 MB), -720p.mp4 10,1 MB.
- 15:05 krok 7: package-windows --dry-run exit 0: 241 plików buildu, 13 362,4 MB, add README/THIRD_PARTY_NOTICES/Zbierz-logi.cmd/collect-logs.ps1; bloker R-P0-2 (tylko testerzy).
- KONIEC. Dowody: C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-3-s24\ (runs, pc, video, sheets, logs, build3.json, editmode xml, world_memory). origin/main ma 5 nowych commitów po buildzie (niescalone).

# STATUS tier-budget-cli — s24
- Wdrożona drabinka PC 850/850/2000/2000 MB (WORKING_VALUE); źródła: D89, ADR 0273/0290, uzasadnienie ADR 0309. Medium +50 MB; konfiguracje URP nie zawierają limitu streamingu.
- Testy: `uv run --no-project --with pytest python -m pytest tools/pcperf -q` — 55/55 PASS; `git diff --check` czysty. Zaktualizowane EditMode (monotoniczność i wczytanie 825 MB bez wyjątku) nieuruchomione: Unity/buildy zabronione; ProjectSettings bez zmian. Raport: docs/reports/tier-budget-cli-s24.md.
- NASTĘPNY KROK (lider po review, osobna sesja z Unity): `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`; potem pomiar przejazdu Medium. Bez push; commit implementacji `15b2981e7`.

# STATUS gps-roundabout-cli — s24
- Przyczyna: tracker kończył rondo na wjeździe, mimo poprawnego manewru „2. zjazd” w grafie DK65-06. Dodano punkt końca manewru i zachowanie go przy CopyFrom/Compose.
- Testy: nav-runner 98/98 PASS, 36 golden routes bez różnic, 0 B GC. Dodano regresję EditMode; Unity i buildów gry nie uruchamiano. Raport: docs/reports/gps-roundabout-cli-s24.md; dowody: artifacts/gps-roundabout/.
- NASTĘPNY KROK (kontrola bez Unity): `dotnet test tools/nav-runner/Tests/Tests.csproj`; test obrazu HUD wymaga osobnej sesji z autoryzacją playera. Bez push.
# STATUS edge-barriers-cli — s24
- Naprawa źródłowa: indywidualne szlabany renderer+collider, rzeczywista strona wyjazdu, wysokość z nawierzchni własnego kafla, WorldEdge ukryty do Ready. Walidacja brakujących materiałów/błędów shaderów; build odrzuca stare ClosureGroup_*.
- Raport: `docs/reports/edge-barriers-cli-s24.md`, kod `e6184e7b2`; review niezależnego agenta bez blokujących uwag.
- Testy: `dotnet test tools/spawn-runner/Tests/Tests.csproj` 30/30 PASS; dodano także testy integracyjne EditMode (bez uruchamiania Unity). Magenta t=510: dokładny materiał/wariant nadal UNVERIFIED; brak artefaktów zaimportowanych scen i logu kompilacji w tym worktree.
- NASTĘPNY KROK (osobna sesja z Unity): `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, pełny import `pwsh scripts/import-region.ps1 -Region <id> -Tiers Low,High -BuildTarget Win64` dla wszystkich używanych kafli (także _Tile), sprawdzić materiały Maczka/Kleeberga, następnie powtórzyć przejazd Windows. Bez push.

# STATUS nav-uturn-alt — DK8 / wybór jezdni startowej
- Odtworzono błędny snap 526 zamiast 530 na al. Tysiąclecia; kierunek był sprawdzany dopiero po ustaleniu krawędzi. Poprawka wybiera bliską jezdnię zgodną z kursem przed A*.
- Dwa nowe testy EditMode + odpowiedniki .NET; regresja czerwona przed poprawką, całość nav-runner 96/96 PASS. Raport: `docs/reports/nav-uturn-alt.md`; dowody lokalne: `artifacts/nav-uturn/`.
- Unity i player nieuruchamiane; brak potwierdzenia dokładnej klatki „300 m”. Bez zmian w Pythonie i bez pushowania.
- NASTĘPNY KROK (w osobnej autoryzowanej sesji Unity): `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, następnie przejazd DK8 z logiem `-nav_log 1`.

# STATUS cabin-polish-s23 (D84: wnętrze kabiny PC — polish po recenzji REVIEW-2026-11-17-s23-cabin-pc)
- Worktree z origin/main 14925a7cc. Skrypty odłączone: `artifacts/cabin-polish-s23/{run,chain,assets-win64,bl,a6}.ps1` (status `*.status`, `exit=`).
- Plastik (P1-2): `plastic_grain.py` + `cab_material_scans.json` — ziarno 2–5 mm (waga 0,7) + plamy połysku 2,5–10 cm; normalne mediana 10,3°, p95 20,7° (było 6,9°/14,1°). Z fotela 1 px ≈ 0,9 mm (wyliczone).
- Zmierzch (P1-3): `CabInteriorLighting` `nightViewEv` 0,45, `panelGlow` 0,07, wygaszanie +3°…−5°. Pomiar sRGB cab-dash dusk: piasta 20,21,28 → 12,12,13; droga 10,12,20; niebo 41,59,94.
- Geometria (`build_interior.py`, eksport a6): uszczelki + zaślepki słupka A, żebra tacek 22 mm, daszek zegarów fade 50 mm, roleta kierowcy 0,20 m, przeszycie ×3,2, wytarcie wieńca niesymetryczne. LOD0 105 121 / LOD1 43 984 / LOD2 21 551 tris; `check_export.py` PASS.
- Końcowy przebieg (`final.ps1`): eksport LOD0 105 163 / LOD1 44 003 / LOD2 21 557, `check_export.py` PASS, BuildBatch + InstallBatch `TRUCK_RESULT: OK`, EditMode Win64 1249/22/37 (20× `StartClearanceTests.ImportedScene_*` + 2× `CarPaintMaterialTests.DepositionChannel` — jak na main; nowy `CabTwilightTests` 2/2).
- Rendery High -Pc 1920×1080 DrivingLab: `artifacts/cabin-polish-s23/{base,f}-{clear,dusk}`, `f-lowsun`, `f-night`, tier mobilny `f-mob-{clear,dusk}`, WorldC `f-world-clear` (cab-apillar, cab-driver-ab10); przed/po `view/ab-*.jpg`. Kopia w main `artifacts/cabin-polish-s23/`.
- Pomiary cab-dash (sRGB): dusk piasta 20,21,28 → 10,10,11 przy drodze 10,12,20; lowsun 89 % pikseli dolnej deski > 3 % luma; szczyt legend dusk 112 → 113 (podniesienie `cab_backlight.json` 8→12 cd/m², cap 0,09 bez mierzalnego efektu — do sprawdzenia).
- Roleta wróciła do autorskiego 0,10 m. ADR: `docs/adr/DRAFT-d84-kabina-polish-zmierzch-i-ziarno.md`.
- Otwarte: lusterka/daszek poza kadrem 62° (decyzja pitch/FOV — A/B `cab-driver-ab10`), ciepła poświata niemierzalna na piaście, brak zdjęć referencyjnych (docs/06 §5 pkt 3), kurz bez zmian, pojedyncze jaśniejsze odcinki żeber tacek (atlas AO), kamery QA nie w scenie DrivingLab (`pwsh scripts/build-lab.ps1 -SkipAudio`).
- NASTĘPNY KROK (lider): visual-critic na `view/ab-*.jpg`, `f-*`; po scaleniu w main: `-executeMethod Game.Editor.Setup.TruckAssetBuilder.BuildBatch`, potem `Game.World.Import.WorldTruckInstaller.InstallBatch`.
