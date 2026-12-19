## codex-b916-s25 · profil jakości Gate 3

- Krok 1. Przeczytano reguły, rundę 259 i ADR 0246. Kod, historia, HANDOVER i raporty potwierdzają otwarte B-916. Parser wybiera pierwszy BEGIN z logu, a weryfikator pomija tier manifestu.
- Następny krok po przygotowaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b916-s25/proba.py przed`.

- Krok 2. Sonda bazowa na dwóch PNG dla każdej pogody potwierdziła 22 błędne kody 0. Wszystkie 32 próby zwróciły JSON z dwoma PNG.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py`.

- Krok 3. Porównano tier bieżącej sesji, dodano ostrzeżenie archiwalne i regresję CLI. Gate 3 i GIS: 257 zaliczonych, 6 pominiętych. Parser PowerShell zgłosił 0 błędów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b916-s25/proba.py po`. Potem perf i audio.

- Krok 4. Po poprawce 22 wadliwe próby dały kod 6, 6 poprawnych dało 0, a 4 próby archiwalne dały 0 z UNVERIFIED. Obejrzano cztery plansze High clear/overcast.
- Następny krok: `Push-Location tools/perf; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q; Pop-Location`.

- Krok 5. Perf 288/288, audio 722/722 z jednym ostrzeżeniem Welch z istniejącego testu. SHA-256 potwierdził identyczne wejścia we wszystkich 32 parach prób.
- Następny krok po zapisie raportu: `Copy-Item -LiteralPath 'artifacts/codex-b916-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force`.

- Krok 6. WYNIKI.md, reproduktor, logi i obrazy skopiowano do centralnych artefaktów. Sprawdzono SHA-256 kopii i wszystkie odsyłacze w raporcie. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b916-s25`, potem próba Win64 według `artifacts/codex-b916-s25/WYNIKI.md`.

## codex-b800-s25 · zgodność obrazu w planie A/B

- Krok 1. Przeczytano zasady, raport rundy 195 i ADR 0291/0266. HANDOVER, raporty i historia kodu potwierdzają otwarte B-800. Warunek obu API maskuje cztery konflikty metadanych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r195-s25/proba.py' 'C:/Users/matma/Documents/Claude/kamion/artifacts/d3d-ab' 'artifacts/codex-b800-s25/dowody/przed'`.

- Krok 2. Próba bazowa z archiwum ADR 0291 potwierdziła 8/8 błędnych kodów 0 przy komplecie 2/2 na API. Osiem nowych przypadków pytest odtworzyło problem.
- Następny krok po poprawce: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_d3d_summary.py`.

- Krok 3. Konflikt znanych wartości wszystkich pól obrazu daje kod 2 także między próbami jednego API. Zaktualizowano ADR 0291. Testy D3D 259/259.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. GIS 77/77, perf 288/288, audio 640/640 z jednym ostrzeżeniem istniejącego testu voice_qa. Sonda po poprawce daje 2 we wszystkich ośmiu wariantach B-800.
- Następny krok: `Get-Content artifacts/codex-b800-s25/dowody/przed/pomiary.json, artifacts/codex-b800-s25/dowody/po/pomiary.json` dla obu etapów, porównać diagnostykę i zapisać planszę PNG.

- Krok 5. Porównano 21 prób, w tym 8/8 kodów 0 → 2 i 13/13 identycznych stdout w kontroli. Archiwum bez planu daje 0. Obejrzano trzy PNG. WYNIKI.md i dowody skopiowano do centralnych artefaktów i sprawdzono SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b800-s25`, następnie planowy odbiór Win64 i High clear/overcast według `artifacts/codex-b800-s25/WYNIKI.md`.

## codex-b790-s25 · walidacja śladu wycieraczek

- Krok 1. Przeczytano zasady, raport rundy 189 i ADR 0355. Raporty, HANDOVER i historia potwierdzają otwarte B-790. `zip` kończy walidację faz i nawrotu na ostatnim pełnym cyklu.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_wiper_timing.py')`.

- Krok 2. Próba bazowa: 48 zaliczonych, 6 oczekiwanych porażek. Wszystkie trzy uszkodzenia końcówki przepuszczono zarówno przy nowym, jak i istniejącym katalogu. Log: `artifacts/codex-b790-s25/pytest-przed.log`.
- Następny krok po wdrożeniu wspólnej walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_wiper_timing.py')`.

- Krok 3. Wprowadzono wspólną walidację dostępnych startów i nawrotów. Dopisano regułę do ADR 0355. Testy celowane 54/54.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`. Wykonać bramki GIS i perf przez `wgpy.cmd`, potem powtórzyć próby z rundy 189.

- Krok 4. Audio 624/624, GIS 77/77, perf 285/285. Audio zgłasza jedno ostrzeżenie istniejącego testu `voice_qa`. Logi w `artifacts/codex-b790-s25`.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b790-s25/proba.ps1`.

- Krok 5. Na śladzie .NET trzy wadliwe końcówki Fast 7 dają 1 zamiast 0 i nie tworzą raportu. Przy istniejącym raporcie każda zachowuje 4/4 SHA-256. Poprawne kopie dają 52 wiersze, 4 pliki i identyczne SHA-256. Obejrzano wykresy i archiwum DrivingLab High clear/overcast. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b790-s25`. Potem `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Lighting $pogoda -Cameras cab-driver -WiperPhase 0.5 -OutputDir "artifacts/b790-odbior-12/$etap/$pogoda"` zgodnie z raportem `artifacts/codex-b790-s25/WYNIKI.md`.

## codex-b764-s25 · korektor GPS

- Krok 1. Przeczytano zasady, raport rundy 179 i ADR 0328. HANDOVER, raporty i historia kodu potwierdzają otwartą pozycję. Korektor publikuje WAV przed bezpośrednim zapisem manifestu. Generator GPS ma blokadę publikacji i przywraca podmienione pliki po błędzie.
- Następny krok po dodaniu regresji: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1 -PythonArgs -B,-m,pytest,-q,tools/audio/tests/test_limit_clip_peaks.py`.
- Krok 2. Próby bazowe przez test-audio.ps1: 11 dotychczasowych testów przeszło, 5 nowych zakończyło się oczekiwaną porażką. Zapisano pytest-przed.log.
- Następny krok po wdrożeniu zapisu etapowego: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_limit_clip_peaks.py')`.

- Krok 3. Korektor przygotowuje WAV, manifest i kopie wejść pod wspólną blokadą z generatorem, umieszcza manifest na końcu i przywraca podmienione WAV po błędzie. Dopisano regułę do ADR 0328. Testy celowane 17/17.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`. Wykonać cztery budżety GIS i testy z katalogu `tools/perf` przez wgpy.cmd.

- Krok 4. Audio 501/501, GIS 77/77, perf 263/263. Zwolniono slot heavy. Logi w artifacts/codex-b764-s25.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','artifacts/codex-b764-s25/pomiar.py','artifacts/codex-b764-s25')`.

- Krok 5. Sonda CLI porównała dwa WAV GPS i manifest. Pięć wymuszonych awarii po poprawce daje kod 1, zachowuje 3/3 wejścia i pozwala ponowić CSV z kodem 0. Obejrzano PNG pomiarów i archiwum High w obu pogodach. WYNIKI.md wraz z dowodami skopiowano do centralnych artefaktów. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b764-s25`. Przy planowym odbiorze porównać `Get-FileHash -Algorithm SHA256` z manifestem, potem wykonać import `Game.Editor.Audio.GpsVoiceImporter.ImportBatch` i odsłuch Win64 zgodnie z WYNIKI.md.

## codex-b755-s25 · odbiór offline

- Krok 4. Audio 466/466, GIS 77/77, perf 263/263. Slot heavy zwolniony. Obejrzano PNG przed/po i archiwum High w obu pogodach. WYNIKI.md i dowody skopiowane do centralnych artefaktów. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b755-s25`. Po sprawdzeniu PHONE_RUN i zajęciu slotu wykonać `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.IdleAudioCaptureTests.FoldDrive_Capture_Synth`.

## codex-b755-s25 · poprawka

- Krok 3. Wspólny pomiar am() daje [0.0, null] dla cyfrowej ciszy. Cztery testy celowane przeszły. Porównanie trzech prób potwierdziło identyczne WAV, widma i RMS.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`, potem bramki GIS w slocie heavy i pytest z tools/perf.

## codex-b755-s25 · regresja

- Krok 2. Baza odtwarza 1,953125 Hz w niemym turbo, miksie i referencji. Nowe próby: 3 oczekiwane porażki, B-567 zielone.
- Następny krok: po poprawce am() uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_idle_mix_report.py')`.

## codex-b755-s25

- Krok 1. Sprawdzono rundę 174, HANDOVER, raport B-567 i historię kodu. B-755 pozostaje otwarte: am() wybiera pierwszy prążek także w cyfrowej ciszy.
- Następny krok: po dodaniu regresji uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_idle_mix_report.py')`.

## codex-b743-s25

- Krok 1. Sprawdzono rundę 168, wcześniejsze raporty, HANDOVER, ADR 0328/0286 i kod. Audyt czyta ustawienia domyślne i Standalone. B-743 pozostaje otwarte.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1` po zapisaniu regresji w `tools/audio/tests/test_clip_audit.py`.
- Krok 2. Regresja CSV z `--strict` odtwarza brak kontroli dla GPS oraz obu banków pojazdu (3 przypadki czerwone na wersji bazowej).
- Następny krok: uzupełnić `import_info`, następnie `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.
- Krok 3. Audyt wybiera jawny Android lub ustawienia domyślne. Dla banków pojazdu zgłasza samą obecność override zgodnie z ADR 0286.
- Następny krok: po regresji audio uruchomić `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Testy audio 437/437, testy budżetowe 77/77.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','artifacts/codex-b743-s25/pomiar.py')`.
- Krok 5. Porównano 7 prób na kopiach oraz 398 wierszy pełnego audytu. Zapisano i obejrzano PNG diagnostyki przed/po. WYNIKI.md zawiera instrukcję kontroli `AudioImportera` i propozycje wpisów.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b743-s25`.

# STATUS neon-avenue-s24 (szpalery drzew przy drodze — koniec „klonów bliźniaków”, dopisek ADR 0352)

- Worktree `neon-avenue-s24`, gałąź `neon-avenue-s24`. Nie scalane ani nie pushowane.
- Środowisko: prywatne kopie `Data/raw/derived/{knyszyn-w,dk65-07}` (pozostałe kafle junction do main, bez zapisu do main), Win64 `game/Library` lokalnie.
- [krok 1] Import bazowy Win64 (`knyszyn-w`, `dk65-07`) + rendery PRZED (`before`, High PC 1920×1080, `clear` + `overcast`, 10 kamer `knyszyn-w` + 6 kamer `dk65-07` = 32 PNG) w `artifacts/neon-avenue-s24/before/`.
- [krok 2] Implementacja w `tools/worldgen/streetscape/tree_rows.py` i `tools/worldgen/streetscape/vegetation.py` (commit `fb6c4e06e`):
  - Zmienność wieku/skali `0.70–1.15 × href_m`, brak powtarzania wariantu modelu (`v0/v1/v2`) na sąsiednich drzewach tego samego gatunku, separacja obrotu `yaw >= 1.05 rad` (~60°), pochylenie `0.005–0.065 rad`.
  - Przesunięcia wzdłuż (`10–16 m` BDOT / `12–18 m` `tree_rows`) i w poprzek (`σ = 1.0–1.05 m`, clamp `±2.5 m`), przerwy (`missing_share` 0.16–0.18), pojedyncze młode nasadzenia/samosiejki w ~35% luk (`birchyoung`/`linden`/`maple`/`shrub` 2–8,2 m), domieszka gatunków z dębem (`linden`/`maple`/`oak`/`birch`/`alder`). Zero nowych prototypów.
- [krok 3] Przebudowa `knyszyn-w` i `dk65-07` w prywatnej kopii `Data/raw/derived/`, import Win64, rendery PO (`after`, High PC 1920×1080, `clear` + `overcast`, 32 PNG) oraz porównania SBS ≤ 960 px (`artifacts/neon-avenue-s24/sbs/`), skopiowane do `C:\Users\matma\Documents\Claude\kamion\artifacts\neon-avenue-s24\`.
  - `knyszyn-w`: `treerow` 85 → 88 (16 luk, 4 `replants`, 26 dębów, h `11.2–18.9` → `2.4–19.5 m`), `total_trees` 11 360 → 11 327 (−33), `violations_after: 0`; visual-QA High: `scene_draws` −1..+0, `scene_tris` −25 954..−5 216, `inst_draws` −1..+7 (dąb ADR 0352 względem derived main z 17.11), `inst_tris` −104..+2 986.
  - `dk65-07`: `treerow` 18 → 17 (4 luki, 2 `replants`, 11 dębów, h `11.2–18.8` → `3.7–17.8 m`), `total_trees` 166 578 → 166 534 (−44), `violations_after: 0`; visual-QA High: `scene_draws` −1..+0, `scene_tris` −13 876..−10 860, `inst_draws` +0..+2, `inst_tris` −84..+728.
- [krok 4] Testy:
  - `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`: **62 passed**.
  - `test_treerows_0222.py`, `test_trees_0308.py`, `test_trees_0352.py`, `test_trees_0347.py`: **73 passed, 1 failed** (`test_profile_table_matches_the_glb` — pre-existing różnica CRLF vs LF w hashu `trees_meta.json`, 29/29 prototypów identycznych; wszystkie 28 kafli korytarza ADR 0347 przeszły).
- [krok 5] Dopisek do `docs/adr/0352-drzewa-gatunki-tint-per-drzewo-dab.md`, cofnięty efekt uboczny Unity (`game/Assets/Resources.meta`), commit końcowy na `neon-avenue-s24`.
- GOTOWE DO SCALENIA PRZEZ LIDERA.
- NASTĘPNY KROK (lider): przejrzeć diff na `neon-avenue-s24` i dowody w `artifacts/neon-avenue-s24/sbs/`, scalić gałąź, a następnie w kolejnej fali regeneracji przebudować kafle z szpalerami (`knyszyn-w`, `dk65-01..11`, `dw671-tykocin-*`, `dk65-monki-*`):
  `git merge --no-ff neon-avenue-s24`

## codex-mirror-right-s24
- Krok 1. Przeczytano zasady, ADR 0340 i zidentyfikowano trzy gotowe kamery HUD DrivingLab. Gałąź startuje z czystego drzewa.
- Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Width 1920 -Height 1080 -Lighting clear -Cameras 'cab-view-0-fov55-hud,cab-view-b-fov70-hud,cab-view-c-fov75-hud' -OutputDir artifacts/codex-mirror-right-s24/before/clear
- Krok 2. Zapisano bazowe DrivingLab Win64 PC High, 1920 × 1080: 6 PNG (FOV 55/70/75 × clear/overcast) w `artifacts/codex-mirror-right-s24/before/`. Cofnięto zapis QualitySettings z Unity.
- Następny krok: git diff -- game/Assets/_Project/Camera/MirrorWindowLayout.cs game/Assets/_Project/UI/Driving/DrivingHud.cs
- Krok 3. Dodano rezerwę przy fizycznej krawędzi i symetryczne przedłużenie istniejących dwóch członów. Dodano przypadki 55/70/75°, przejścia przez krawędź i asymetrii safe area.
- Następny krok: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
- Krok 4. Pierwsze kadry odrzucone po obejrzeniu PNG: brakujący prefab TRAKT (GUID 4cd4c98f4f348194ea87e419fbf570d6). Eksport FBX jest w worktree. Test PlayMode GC objął ruch rzutu prawego słupka.
- Następny krok: Invoke-UnityBatch -BuildTarget Win64 -LogFile artifacts/logs/truck-codex-mirror-right-s24.log -Arguments @('-executeMethod','Game.Editor.Setup.TruckAssetBuilder.BuildBatch')
- Krok 5. EditMode Win64 przed dobudowaniem prefabu: 1496 zielonych, 0 niepowodzeń, 150 pominiętych. Generator utworzył prefab TRAKT w Assets/_Generated tego worktree.
- Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Width 1920 -Height 1080 -Lighting clear -Cameras 'cab-view-0-fov55-hud,cab-view-b-fov70-hud,cab-view-c-fov75-hud' -OutputDir artifacts/codex-mirror-right-s24/before/clear
- Krok 6. Odtworzono 12 pełnych kadrów TRAKT na tej samej scenie (przed/po × FOV 55/70/75 × clear/overcast). Statystyki geometrii 3D identyczne. Zestawienia PNG w katalogu dowodów.
- Następny krok: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.PcHudGc0244Tests
- Krok 7. Obejrzano zestawienia clear/overcast (960 × 870) i zbliżenia. Visual-critic PASS 6/6. Dowody skopiowane do katalogu nadrzędnego, decyzja i liczby sceny 3D zapisane w dopisku 3 ADR 0340.
- Następny krok: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
- Krok 8. Cztery bramki budżetowe GIS na wskazanym interpreterze: 62/62 w 90,64 s. Log `gis-tests.txt` w lokalnym i nadrzędnym katalogu dowodów.
- Następny krok: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.PcHudGc0244Tests
- Krok 9. PlayMode Win64 2/2. Test odświeżania HUD potwierdził aktywną rurę i zastrzał, wygaszoną stopę oraz 0 próbek GC.Alloc przy 500 odświeżeniach z ruchem prawego mocowania na 1920 × 1080 i 2560 × 1080.
- Następny krok to `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` z wygenerowanym ciągnikiem.
- Krok 10. Końcowy EditMode Win64 z prefabem TRAKT: 1524 zielone, 0 niepowodzeń, 122 pominięte. MirrorMount0340Tests 13/13. Zapisano XML, log i wyniki w dopisku 3. Slot zwolniony.
- Następny krok dla lidera to `git diff c8ca07835..codex-mirror-right-s24` i przegląd zestawień `artifacts/codex-mirror-right-s24/comparison-*.png`.

## codex-review-day27-s24
- Krok 1. Ustalono migawkę bfaccaf1a i zakres 34 scaleń (33 na pierwszym rodzicu), przeczytano zasady oraz kontekst ADR.
- Następny krok: `git diff 2d5744863^1 bfaccaf1a -- '*.cs' '*.hlsl' '*.shader' '*.py'`.

- Krok 2. Porównano 34 scalenia z pierwszym rodzicem i sprawdzono połączone ścieżki renderingu, streamingu, HUD i danych. Cztery bramki GIS: 62/62 w 60,29 s.
- Następny krok: `git diff 2d5744863^1 bfaccaf1a -- tests/gis` oraz izolowane reprodukcje rozbieżności.

- Krok 3. Zweryfikowano 8 znalezisk: 6 ważnych i 2 drobne. Rozszerzone GIS: 289 pass, 9 fail. Obejrzano istniejące pary PNG High clear/overcast. Raport w `artifacts/codex-review-day27-s24/REVIEW.md`.
- Następny krok dla lidera: `git show codex-review-day27-s24:artifacts/codex-review-day27-s24/REVIEW.md`.

- Krok 4. Sprawdzono istniejącą poprawkę GIS z `c92a9912e`: 9/9 zmienionych przypadków wykonanych w pamięci na kodzie migawki. Uzupełniono raport i opublikowano kopię w katalogu dowodów.
- Następny krok dla lidera: `git show c92a9912e`, potem ponowny przebieg wskazanych testów po integracji.

### codex-gen-fix-s25 — pomiary bazowe
- Przeczytano reguły, recenzję i ADR 0023/0334/0351/0352. Gałąź zawiera scalenie GIS s24. Wrapper działa. Odczytano 54 cache: 23/41 samotnych wież, 4/6 różnic po odwróceniu listy przęseł (Low/High). Maski 1/3/5 m: 13/1/1 kart z końcem w masce.
- Następny krok po poprawce WN: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_hv_wires_0351.py`.

### codex-gen-fix-s25 — LOD i determinizm WN
- Eksport przepuszcza wyłącznie podpory WN z przęseł LOD. QA zapisuje liczniki Low/High. Kanoniczny klucz rozstrzyga remisy. Testy WN 14 PASS, na 54 cache sieroty i różnice po permutacji: 0/0.
- Następny krok po poprawce masek: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_fields_r3_0334.py tests/gis/test_fields_r4_0334.py`.

### codex-gen-fix-s25 — podstawy kart kukurydzy
- Sprawdzanie komórek maski po transformacji obejmuje też krótkie karty i strays. Dla pasów 1/3/5 m zniknęło odpowiednio 13/1/1 kart; na podstawie trójkątów 0 przecięć. Testy pól: 21 PASS.
- Następny krok po zmianie kolejności gatunków: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_treerows_0222.py tests/gis/test_trees_0352.py`.

### codex-gen-fix-s25 — kanoniczne mieszanki szpalerów
- Klucze `species` i `young_species` sortowane przed losowaniem. Oba warianty nowego testu odtwarzają błąd na bazie i przechodzą po zmianie. Zestaw szpalerów: 26 PASS.
- Następny krok po oględzinach i aktualizacji bramek atlasów: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_world_v34.py tests/gis/test_vegetation_r2.py`.

### codex-gen-fix-s25 — bramki impostorów
- ADR 0023: atlas 4096 × 1024, wyjątek pineyoung 2048 × 512, granice widoków z zaokrągleniem. Na 18 widokach sosny przy 2048 × 512: odłączone maks. 1,89%, największy element 1,03%. Obejrzano PNG i archiwalne High clear/overcast. Testy atlasów i roślinności: 31 PASS.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_far_field.py tests/gis/test_hv_wires_0351.py tests/gis/test_embankment_pylons_s24.py tests/gis/test_fields_r3_0334.py tests/gis/test_fields_r4_0334.py tests/gis/test_treerows_0222.py tests/gis/test_trees_0352.py tests/gis/test_world_v34.py tests/gis/test_vegetation_r2.py`.

### codex-gen-fix-s25 — zweryfikowane i przekazane
- 224/224 celowanych GIS, w tym 62/62 budżetowych. Low −476 i High −1968 tri WN łącznie. Zero nowych sektorów z WN. Raport i dowody w `artifacts/codex-gen-fix-s25/`.
- Następny krok lidera: `git diff --stat e8b5d5e8f..codex-gen-fix-s25`, następnie kolejka fali 14 wg `artifacts/regen-wave-14-s24/README.md`.

### codex-seams-dk65-s25 — odtworzenie audytu
- Na dk65-04 / dk65-05 odtworzono 0 FAIL, 4 UWAGA i 1 PRZEJŚCIE. Ostrzeżenia dotyczą dwóch dróg bocznych. Pliki audytu zapisane przed błędem kodowania konsoli; kolejne uruchomienia z PYTHONIOENCODING=utf-8.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/codex-seams-dk65-s25/probe.py.

### codex-seams-dk65-s25 — dopasowanie i diagnoza
- Dopasowanie rezerwuje najpierw zgodne OSM way. Szkolna po zmianie zgodna; 4 stare UWAGI znikają. Zostaje 1 FAIL braku końca Sadowej: graf dk65-05 ma 0,048 m przy progu loadera 0,05 m. Testy syntetyczne audytu: 25 PASS.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_seams_0224.py`.

### codex-seams-dk65-s25 — weryfikacja i przekazanie
- Audyt na danych main: 0 FAIL / 4 UWAGA / 1 PRZEJŚCIE → 1 FAIL / 0 UWAGA / 1 PRZEJŚCIE. Kolizja na osi Sadowej: ΔZ 0,0068 m, dwustronne pokrycie 37/51 w próbie przekroju. Obejrzano ortofoto i archiwum High; testy audytu 30/30, budżety i regresje 86/86. Raport w artifacts/codex-seams-dk65-s25/WYNIKI.md.
- Następny krok lidera po imporcie w fali 15 i zajęciu slotu heavy: `foreach ($pogoda in 'clear','overcast') { pwsh scripts/visual-qa.ps1 -Scene World_dk65-04_High -Tier High -Pc -BuildTarget Win64 -Neighbours dk65-05 -Cameras top_szkolna -Lighting $pogoda -OutputDir "artifacts/codex-seams-dk65-s25/vqa/fala15/$pogoda" }`.

### agy-farfield-budget-s25 — audyt wzrostu dalekiego planu High w fali 13
- Porównano wszystkie 54 kafle między falą 12 (`b116028eb`), stanem pre-w13 (`e5e39f1dd^1`), falą 13 (`e5e39f1dd`) i `HEAD` przez `tools/worldgen/qa/far_field_budget_audit.py`. 100 % wzrostu fali 13 vs 12 (+3,48 %..+20,91 %, mediana +12,51 %, Low Δ=0, DC +0) pochodzi z commitu `ba787b447` (`fields4-s24`, ADR 0334 r4) w kategorii lasu (`forest_edge_mixed_far_atlas`: ~78–79 % `end step-down` + ~21–22 % `overstorey`); pozorne +50,70 % `knyszyn-w` i +34,03 % `dk65-07` w HANDOVER wynikły z tymczasowego nadpisania prototypu `neon-hvfar-s24` (`bb575a59b`) przy scaleniu fali 13 (`--theirs`), co fala 14 odzyskuje (`knyszyn-w` 53 289, `dk65-07` 102 802).
- Testy budżetowe i far_field: `test_budget_0221.py` + `test_hero_bridge.py` (14 pass), `test_world_v31.py` (21 pass), `test_typology_0238.py` (27 pass) = 62/62, `test_far_field.py` = 19/19. Raport zapisany w `artifacts/agy-farfield-budget-s25/WYNIKI.md` (worktree i `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-farfield-budget-s25\WYNIKI.md`).
- NASTĘPNY KROK (lider): przeczytać `artifacts/agy-farfield-budget-s25/WYNIKI.md` i podjąć decyzję co do wariantu (rekomendowany **C**: zostawić `HEAD` w fali 14 i zmierzyć `pc-metrics` na buildzie #11, lub **B2** `end` 1 drzewo dla `total_s >= 24 m` + `FAR_EMERGENT_STEP_M=(80,130)`): `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/far_field_budget_audit.py --mode git`.

### codex-monument-head-s25 — baza i kamery
- Obejrzano referencje s24. Widoczna zwarta broda przy brodzie i kołnierzu, zawinięte wąsy, lamówka delii i zapięcia żupana. Bazowy asset zachowany do porównań (26 670 / 1 914 tris).
- Następny krok: `& 'C:/Program Files/Blender Foundation/Blender 4.2/blender.exe' -b --factory-startup -t 3 --python-exit-code 1 -P tools/blender/world/landmarks/make_czarniecki.py -- --render-existing --render artifacts/codex-monument-head-s25/lookdev-before/clear --cams head,figure_front,figure_right,eye_34_6m,eye_34_15m --samples 24`.

### codex-monument-head-s25 — rzeźba i eksport r3
- Wypiek Blender 4.2.16. Powieki i gałki w płytkim reliefie, zwarte pasma wąsów i jedna bryła brody. Wygładzono połączenia ramion i delii, dodano stojący kołnierz żupana i wymodelowano guzy. NPZ ma 26 672 tris LOD0 i 1 964 tris LOD1.
- Następny krok po renderach: `pwsh -File artifacts/codex-monument-head-s25/compare.ps1`, następnie oględziny wszystkich par.

### codex-monument-head-s25 — korekta po pierwszym renderze
- Spłycono dolne powieki i wtopiono je w policzki. Usunięto boczne bryłki przy brodzie, pogłębiono nacięcia brody i dodano relief cofniętej linii włosów. Zwężono końce kołnierza i powtórzono wypiek LOD0 i LOD1.
- Następny krok po renderach: `pwsh -File artifacts/codex-monument-head-s25/compare.ps1` i pomiar Rynku przez `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/codex-monument-head-s25/measure.py`.

### codex-monument-head-s25 — końcowy wypiek i ADR
- Złagodzono relief linii włosów na obrysie. Po próbie ważenia zostawiono lokalne wygładzanie high poly i zwykłą decymację. Aktualny NPZ 26 672 / 1 964 tris. Zapisano decyzję r3 w ADR 0320.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q -ra -p no:cacheprovider tests/gis/test_truss_bridge_0320.py tests/gis/test_props_grounding_0337.py::test_tykocin_rynek_authored_benches_qa tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-monument-head-s25 — weryfikacja i przekazanie
- Obejrzano 10 par LOD0 clear/overcast, 2 pary LOD1 i zestawienie ze zdjęciem. Rynek 35 832 → 35 834 / 3 284 → 3 334 tris, pomnik 26 670 → 26 672 / 1 914 → 1 964 tris. GIS 74 PASS. Raport i PNG w artifacts/codex-monument-head-s25/.
- Następny krok lidera po akceptacji: `git merge --no-ff codex-monument-head-s25`. W fali 15 po zajęciu slotu heavy: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region tykocin`, następnie import Win64 High i visual QA clear/overcast.

### agy-monument-cloak-s25 — ramiona, delia i żupan (r4)
- Przebudowano w `tools/blender/world/landmarks/make_czarniecki.py` barki, główne fałdy delii spływające z ramion, okrągły stojący kołnierz żupana, ciągły wyłóg futrzany na szyi oraz rękawy (`sculpted_sleeve`) z załamaniami w łokciach. Zachowano głowę r3 (`3 800` / `180` tris), buławę, dolne fałdy, patynę i kolory wierzchołków. Przeniesiono trójkąty z tylnych/płaskich partii cokołu (`10 200 → 8 808`) i kartuszy (`1 300 → 1 250`) na figurę (`10 500 → 12 200`), z kierowaną decymacją (pas barków `791 → 1 087` tris, med. krawędzi `0,0423 → 0,0309` m).
- Pomiary (`measure.py`): Rynek LOD0 `35 834 → 35 872` tris (zapas 128 do 36 000), LOD1 `3 334` tris; Pomnik LOD0 `26 672 → 26 710` tris, LOD1 `1 964` tris. Obejrzano wszystkie 10 par `sbs/` LOD0 (clear/overcast), 2 pary LOD1 oraz `reference-head.png`; testy GIS: `91/91 PASS` przez `wgpy.cmd`. Dowody i raport w `artifacts/agy-monument-cloak-s25/WYNIKI.md`.
- Następny krok lidera po akceptacji: `git merge --no-ff agy-monument-cloak-s25`, a w fali 15 po zajęciu slotu heavy: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region tykocin`, następnie import Win64 High i visual QA clear/overcast.

- 2026-11-28 codex-wave15-prep-s25 — odczyt 54 źródeł i lokalnego PBF: 27 kafli dostaje 100 części linii OSM, wszystkie 54 zmieniają schemat. Szew ograniczony do dk65-04/05, test fidelity czyta raport C. Następny krok: `git show main:artifacts/regen-wave-14-s24/common.ps1`.

- 2026-11-28 codex-wave15-prep-s25 — skrypty i kolejki 5/54 gotowe. Dry-run dk65-04, parser PowerShell i podstawiony blok Unity OK. Budżety 62/62 PASS. Następny krok: `git diff --check HEAD^`.

- 2026-11-28 codex-wave15-prep-s25 — README i WYNIKI gotowe, z kolejnością integracji i zakresem 5/54. Unity i generatory odłożone do końca fali 14. Następny krok lidera: `git log --oneline main..codex-wave15-prep-s25`.

- 2026-11-28 codex-wave15-prep-s25 — potwierdzono stronę szwu z bbox, zgodność kopii dowodów i czyste drzewo. Następny krok lidera po fali 14: `git log --oneline main..codex-wave15-prep-s25`.

### codex-review-s25 — zakres recenzji
- Przeczytano zasady i wzór raportu. Ustalono 9 scaleń oraz migawki gałęzi oczekujących: 7a255eb45, 28a5288c0 i 46c5fd32a.
- Następny krok: git diff main...agy-poles-wires-s25 -- tools/worldgen oraz odtworzenie przypadków przez wgpy.cmd.

### codex-review-s25 — reprodukcje i przegląd statyczny
- Odtworzono dublowanie 3 przewodów na wspólnym przęśle OSM/BDOT, rozjazd audytu WN i eksportu oraz przyjęcie linii z niepełnego PBF. Na grafie Sadowej gałąź przywraca odcinek 0,04884 m. Obejrzano archiwalne PNG clear/overcast.
- Następny krok: Get-Content artifacts/codex-review-s25/probe.txt i zakończenie przebiegu pytest przed zapisem REVIEW.md.

### codex-review-s25 — zakończone
- Raport zawiera 4 ważne i 5 drobnych znalezisk z 9 scaleń i 3 gałęzi oczekujących. GIS 231/231, w tym budżety 62/62. Przypadki gałęzi 7/7 w pamięci. Dowody i archiwalne PNG w artifacts/codex-review-s25. Bez Unity i zmian kodu.
- Następny krok lidera: `git show codex-review-s25:artifacts/codex-review-s25/REVIEW.md`.
- 2026-11-28 codex-review-s25 — potwierdzono bazę testów `ec66c2df9` i brak różnic kodu względem recenzowanego `main` `590851327`.
- Następny krok lidera: `git show codex-review-s25:artifacts/codex-review-s25/REVIEW.md`.

### agy-seams-9fail-s25 — analiza 9 FAIL w audycie szwów (tylko odczyt)
- Ustalono dokładny powód rozbieżności między `seams_wave13.md` (0 FAIL / 4 UWAGA na 20 szwach z 21 domyślnych `seams.TILES`) a pełnym audytem `r2` (9 FAIL / 9 UWAGA / 96 PRZEJŚCIE na 57 szwach z 54 kafli): to nie kwestia 2. przebiegu `assign_sides` ani `Data/raw/derived`, lecz zakresu `--tiles` — wszystkie 9 FAIL i 9 UWAGA leżą na 37 szwach spoza `seams.TILES` (po zawężeniu `r2-after.json` do 21 `TILES`: 0 FAIL / 0 UWAGA / 31 PRZEJŚCIE).
- Wszystkie 9 FAIL są realnymi problemami na 3 szwach: (1) `bialystok-bojary / bialystok-mickiewicza` `w1329465432` (3 FAIL, trasa: `14.5` vs `14.717 m`, D94 +0.5/+1.0 m rozlane przez `smooth_1d` na `1.35 m` odcinku + `seam_taper` pominięty przez `width_profile`), (2) `dk65-monki-01 / dk65-monki-02` `w98070954` (1 FAIL, trasa: `7.3` vs `7.6 m`, brak `dk65-edge-line-spacing-0304` w `dk65-monki-02`), (3) `s8-04 / s8-05` `w251431118` (5 FAIL: `9.95` vs `10.45 m`, w `s8-04` D94 zablokowane przez `w623772956` o `gap=11.927 < 12.0 m` vs pełne `+0.5 m` w `s8-05`, `seam_taper` pominięty przez `lane_edges` z ADR 0288; ten sam błąd widnieje jako UWAGA na `dk65-01 / dk8-s8-jeroniki` `w305447699`). Raport zapisany w `artifacts/agy-seams-9fail-s25/WYNIKI.md`.
- Następny krok lidera: przeczytać `artifacts/agy-seams-9fail-s25/WYNIKI.md` i zaplanować poprawki do fali 15 (`dk65-monki-02/overrides.yaml`, `w1329465432`, `seam_taper` dla `lane_edges`/S8).

### codex-wave15-scope-s25 — lokalna integracja
- Nałożono seam-steps i poles-wires bez commitów scalających. Jedyny konflikt STATUS.md rozstrzygnięto ours.
- Następny krok: `git show regen-wave-14-s25:Data/Regions/dk65-04/generated/roads_qa.json` oraz porównanie profili i oznakowania 54 kafli.

### codex-wave15-scope-s25 — pomiary i kamery
- Porównano 54 grafy i siatki przewodów. Geometria przewodów zmienia się w dwóch kaflach. Dodano istniejące kamery na czterech szwach do planu High clear i overcast.
- Następny krok: `Get-Content artifacts/codex-wave15-scope-s25/sides-after.log -Tail 10` i weryfikacja kolejki.

### codex-wave15-scope-s25 — kolejki i plan uruchomienia
- Zapisano czasy historyczne i pochodzenie raportów. Kolejka podstawowa obejmuje 19 kafli, pełna wszystkie 54. Sprawdzono składnię dziewięciu skryptów PowerShell, kamery i plan WhatIf.
- Następny krok: `Get-Content artifacts/codex-wave15-scope-s25/pytest.log -Tail 12` oraz kontrola różnic drugiego przebiegu poboczy.

### codex-wave15-scope-s25 — bramki GIS
- Testy GIS 164/164 oraz osobny przebieg budżetów 62/62. Potwierdzono zmianę wypieku Tykocina i zmierzono historyczne czasy VQA.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/codex-wave15-scope-s25/plan.py` po drugim przebiegu poboczy.

### codex-wave15-scope-s25 — sprawdzenie bazy fali 14
- 8 811/8 811 nominalnych przekrojów zgodnych z roads QA po trymach. Stary generator przewodów i nowy na źródłach BDOT-only dają zgodne siatki we wszystkich 54 kaflach. Z OSM zmieniają się dwa kafle.
- Następny krok: `Get-Content artifacts/codex-wave15-scope-s25/sides-after.log -Tail 10`, potem ponownie plan.py.

### codex-wave15-scope-s25 — gotowe
- Potwierdzono 17 kafli ze zmianą i 2 kafle kontrolne w kolejce minimum. Pełna kolejka zawiera 54. Zachowano wyłącznie pliki planu i raport; GIS 164/164, budżety 62/62.
- Następny krok lidera po fali 14: `git show codex-wave15-scope-s25:artifacts/regen-wave-15-s25/README.md`.

### agy-wave14-logs-s25 — przegląd logów i QA fali 14 (tylko odczyt)
- Przeanalizowano 242 logi fali 14 (`artifacts/regen-wave-14-s24/logs/`, `chain-*.log`) oraz porównano `Data/Regions/*/generated/*_qa.json` na `regen-wave-14-s25` (`9cc09a9a0`, 50/54 kafli ukończonych; łańcuch C na `dk65-monki-06`, bez `final.ps1`) z `main` (`489fe5fce`) i `queue.csv`.
- Czasy: 50 ukończonych kafli `build_world` = 65 554 s (−25,9% vs 88 430 s w `queue.csv`; 29 kafli szybszych o > 30 %, do −48,6 %, brak wolniejszych > 30 %), `Σ Python` = 78 647 s (−27,5% vs 108 435 s), `import Win64 High` = 15 100 s (mediana 308,5 s). Błędy krytyczne (`fidelity relative_to` 5×, `knyszyn` `np.min` 1×, `index.lock` 1×) naprawione; w Unity 0 `Shader error` / `error CS` / `NaN`.
- QA i budżety: `bialystok-industrial-c` `stretch_04` = 1 972 103 tris High (`<= 2 000 000`), `dk8_dk19_exit` = 1 471 083 High / 309 128 Low (`<= 600 000`); 8 innych kafli > 2 M High (jak na `main`), 14 > 600 k Low. `far_field High` −29,16% (−1 512 224 tris, wyłącznie `far_field_buildings`), `mv_poles` 5 814 → 3 445, `rd_seal_tris` −15,71%, `fidelity` 0 zmian geometrycznych. Raport zapisano w `artifacts/agy-wave14-logs-s25/WYNIKI.md`.
- Następny krok lidera po końcu łańcucha C i `final.ps1`: przejrzeć `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-wave14-logs-s25\WYNIKI.md` oraz sprawdzić końcowe raporty fali 14 (`Get-Content artifacts/regen-wave-14-s24/seams_after.md -Head 40`).

### codex-city-budget-s25 — źródła
- Ustalono migawkę fali 14 `9cc09a9a0`, bazę `489fe5fce` oraz cztery pomiary buildu #10. Przeczytano reguły i ADR 0221, 0266, 0282, 0327.
- Następny krok: `git ls-tree -r --name-only 9cc09a9a0 Data/Regions | Select-String 'streetscape_qa|control_cameras|far_field_qa|chunk'`

### codex-city-budget-s25 — rozbicie tris fali 14 (54/54 kafli)
- Dodano `tools/worldgen/qa/city_budget_analysis.py` i policzono dokładne rozbicie `frame_estimate` + `far_field` + model runtime (`QualityProfile` i `PcTierTable`) na `regen-wave-14-s25` (`bb3e5eccc`, wszystkie 54 kafle fali 14 przebudowane vs `main`).
- Wynik: 8 kafli > 2,0 M High (`bialystok-wygoda` 3,45 M, `bialystok-bojary` 3,28 M, `bialystok-maczka` 3,25 M, `bialystok-mickiewicza` 3,19 M, `bialystok-kleeberga` 2,64 M, `knyszyn` 2,30 M, `bialystok-krywlany` 2,30 M, `monki` 2,11 M) i 14 kafli > 600 k Low (max `bialystok-bojary` 1,46 M); zapis w `artifacts/codex-city-budget-s25/city_budget_w14.json`.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/qa/city_budget_analysis.py --ref regen-wave-14-s25` i kalibracja z `stats.txt` oraz `artifacts/full-build-10-s24/`.

### codex-city-budget-s25 — porównanie z runtime, buildem #10 i warianty A/B/C (gotowe)
- Skalibrowano `frame_estimate` względem `runtime` (`QualityProfile` vs `PcTierTable`), `vqa/before/bialystok-industrial-c/High-clear/stats.txt`, `pc-metrics` buildu #10 (`knyszyn-w`, `dk65-07`) oraz sweepu D83; zweryfikowano `WorldPropTierPolicy` odczytem `Data/raw/derived`.
- Opracowano warianty A, B, C z pełnymi tabelami w `artifacts/codex-city-budget-s25/WYNIKI.md` (skopiowano do `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-city-budget-s25\WYNIKI.md`). Testy budżetowe `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`, `test_dense_lod_0282.py`: **81 passed**.
- Następny krok lidera: `Get-Content artifacts/codex-city-budget-s25/WYNIKI.md` i wybór wariantu (zalecany: Wariant C na 54 kafle + pomiar `pc-metrics` na `bialystok-wygoda` i `bialystok-bojary`).

### agy-wave15-props-s25 — rozszerzenie zakresu fali 15 o poprawki propsów na jezdni (gotowe)
- Skan w pamięci wszystkich 54 kafli z `Data/raw/derived` (`road_carriage.wkt` + `instances_*.json`) oraz `clear_carriageway` z `agy-props-carriageway-s25` wykazał **11 kafli** ze zmianą generatora Pythona: 4 już w `queue.csv` (`bialystok-mickiewicza`, `bialystok-bojary`, `bialystok-industrial-c` + kolizja wysepki bramowej, `dk65-04` z `signal_rail`) i **7 brakujących** (`bialystok-wygoda`, `bialystok-kleeberga`, `bialystok-maczka`, `bialystok-knyszynska`, `bialystok-krywlany`, `dk65-02`, `s8-03`).
- Dopisano 7 kafli do `artifacts/regen-wave-15-s25/queue.csv` (19 → **26 kafli**, zbalansowane wg `build_s`: A `11 183 s`, B `10 327 s`, C `10 309 s`, D `10 139 s`, E `10 288 s`; najdłuższy `total_s` `3 h 41 min`) oraz do `scope.csv`; zaktualizowano `artifacts/regen-wave-15-s25/README.md` (zakres, czasy, uwaga o `agy-prop-colliders-s25` i osobny wariant `reimport-only` dla 28/54 kafli `~54 × 5 min`).
- Weryfikacja: `chain.ps1 -Chain A..E -WhatIf` i `-Tile dk65-04 -WhatIf` (`exit 0`), testy budżetowe przez `wgpy.cmd` (`test_budget_0221`, `test_world_v31`, `test_hero_bridge`, `test_typology_0238`: **62 passed**). Raport: `artifacts/agy-wave15-props-s25/WYNIKI.md`.
- Następny krok lidera: `Get-Content artifacts/agy-wave15-props-s25/WYNIKI.md`, po fali 14 scalić `agy-props-carriageway-s25` + `agy-prop-colliders-s25` oraz pobrać `artifacts/regen-wave-15-s25` z `agy-wave15-props-s25` wg `artifacts/regen-wave-15-s25/README.md`.

### agy-build11-plan-s25 — plan i skrypt pomiaru buildu #11 (gotowe)
- Zweryfikowano `SM_CabInterior_LOD0.fbx` (`16,8 MB`, `scripts/cab-lod0.ps1 -Require` `exit 0`), obecność wszystkich 10 najgorszych kamer `frame_estimate` w `control_cameras.json` (uwaga: `bialystok-wygoda` ma `route_start=91 m`, więc `roundabout_01_above` wymaga `qacam`, podobnie Low `bialystok-mickiewicza` `roundabout_03_above`) oraz flagi `-qacam`, `-route_s`, `rq_mirror_main=0`, `rq_cardedge=0`, `-farRing off` + `-stream 1` i warunki audio.
- Utworzono `artifacts/build11-s25/README.md` (kolejność lidera, checklista odsłuchu, tabela do wypełnienia z bazą #10/`frame_estimate`/`rt_pc`, progi decyzji dla wariantów miast A/B/C i dalekiego planu A/B1/B2/C) oraz `artifacts/build11-s25/measure.ps1` (`34` przebiegi standardowe / `40` z `-IncludeUncappedAB`, agregacja `summary.csv`+`summary.md`).
- Weryfikacja bez Unity/buildu: `measure.ps1 -WhatIf` (`exit 0`), `measure.ps1 -DryRun -Steps Measure,Summary -Exe "C:\fake\Kamion.exe" -IncludeUncappedAB` (`exit 0`), parser `pc-report.json` sprawdzony na raporcie #10. Raport: `artifacts/agy-build11-plan-s25/WYNIKI.md`.
- Następny krok lidera po fali 14: `pwsh artifacts/build11-s25/measure.ps1 -WhatIf` a następnie `pwsh artifacts/build11-s25/measure.ps1 -Steps Preflight,TruckBuild,Build,Measure,Summary`.

### agy-sign-codes-s25 — nieznane kody znaków drogowych z OSM (gotowe)
- Przeanalizowano 54 unikalne logi fali 14 (`artifacts/regen-wave-14-s24/logs/build-*.out.log`): znaleziono **13 kafli**, **16 unikalnych kodów**, **72 wystąpienia** w `osm_signs.unknown`.
- Dodano 14 wektorowych/proceduralnych twarzy w `tools/worldgen/streetscape/signs.py` (`A-3`, `A-4`, `A-5`, `A-11`, `A-11a`, `A-12a`, `A-17`, `B-21`, `B-31`, `B-35`, `D-4a`, `D-5`, `D-51` `0,60×0,75 m`, `D-52` `0,90×0,42 m WORKING_VALUE`) — zredukowano `unknown` o 64/72 wystąpienia bez regeneracji kafli; dodano `maxheight` do `sources.KEEP_TAGS` oraz `"B-16": "maxheight"` i jednostkę `m` do `signs_route.py` (`B-18` i `B-16` dla 7/8 pozostałych węzłów wejdą po odświeżeniu `streetscape_sources.json`; węzeł `4486665678` w `bialystok-bojary` ma tylko `maxgcweight=26`, bez `maxweight`).
- Weryfikacja: rendery kontrolne i SBS obejrzane (`artifacts/agy-sign-codes-s25/{sheet_new_16.jpg,sbs_existing_vs_new.jpg,signs/*.png}`, skopiowane do repo głównego); `test_signs_wave14_codes.py` **17 passed**, 9 zestawów znaków **113 passed, 1 skipped**, `test_streetscape.py` **59 passed**, testy budżetowe **62 passed**. Raport: `artifacts/agy-sign-codes-s25/WYNIKI.md`.
- Następny krok lidera: przejrzeć `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-sign-codes-s25\WYNIKI.md`, scalić `agy-sign-codes-s25` przed falą 15 oraz przy fali 15 odświeżyć `streetscape_sources.json` (`build_region.py`) dla `knyszyn`, `monki`, `monki-e`, `tykocin` (dla `B-18`/`B-16`).

### agy-sign-d51-s25 — weryfikacja wzorów D-51, D-52, B-21, A-11, A-11a (gotowe)
- Zweryfikowano oficjalne wzory z Dz.U. 2019 poz. 2310 (str. 41, 42, 45) i rysunki konstrukcyjne z Dz.U. 2019 poz. 2311 (rys. 9.1.11, 9.1.12, 9.2.29, 9.4.77, 9.4.78) oraz poprawiono `b21`, `a11`, `a11a`, `d51`, `d52` w `tools/worldgen/streetscape/signs.py`: `D-51` zachowuje urzędowe napisy „Kontrola prędkości” / „Fotoradar” (wyrównane `6/5 a`, prostokątny korpus z przyciskiem po lewej, obiektyw z pierścieniem, 6 fal w zakresie `4a`); `D-52` ma zwymiarowaną tablicę `0,90 × 0,42 m` (SOURCED), zwarty piktogram auta z okrągłymi reflektorami i napis wys. `102 mm`; `B-21` ma odwrócony właściwy pas `/` (z prawej góry do lewego dołu, szer. `3/4 a`) i łukową strzałkę (`R = 0.5a/1.5a`); `A-11` (`R = 3/4 a`, 2 garby) i `A-11a` (`R1 = a, R2 = 5/2 a`, 1 szeroki próg) oddzielone geometrycznie.
- Dodano `test_verified_sign_face_geometry_dz_u_2019_2310` w `tests/gis/test_signs_wave14_codes.py`. Testy: `test_signs_wave14_codes.py` **18 passed**, wszystkie 10 zestawów znaków łącznie **140 passed, 1 skipped**, `test_streetscape.py -k sign` **3 passed**, budżetowe `test_budget_0221` (**7 passed**), `test_hero_bridge` (**7 passed**), `test_world_v31` (**21 passed**), `test_typology_0238 -k "not bialystok"` (**17 passed**, 10 ciężkich testów kafli pominięto ze względu na zakaz zadań w tle). Dowody w `artifacts/agy-sign-d51-s25/WYNIKI.md` i `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-sign-d51-s25\`.
- Następny krok lidera: obejrzeć `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-sign-d51-s25\before_vs_after_960.jpg`, uruchomić pełne `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py tests/gis/test_streetscape.py` i scalić `agy-sign-d51-s25` przed falą 15.

### codex-gis-3fail-s25 — Rynek w Tykocinie
- ADR 0320 (`3d7806f6c`) klasyfikuje cztery z dziesięciu punktów jako skrzynie z kwiatami. Test ADR 0337 sprawdza teraz sześć ławek, cztery udokumentowane skrzynie i komplet dziesięciu kotwic.
- Następny krok: `rg -n -A14 'tykocin-pavement-rules-s24' Data/Regions/tykocin/overrides.yaml`.

- Uzupełniono `confidence`, `sources` i `verify` we wpisie `tykocin-pavement-rules-s24` zgodnie z ADR 0237 i 0231. `medium` dotyczy reguły, a wariant zastępczy pozostaje `WORKING_VALUE`.
- Następny krok: `rg -n 'trees_removed|avenue_row_candidates' tools/worldgen/streetscape/vegetation.py`.

- Dojlidy: lokalne odtworzenie rzeczywistego wiersza BDOT i nasadzeń daje `trees_removed` 1 → 0 po ADR 0352, przy pustym pasie w obu wariantach. Test sprawdza wpis w raporcie i brak drzew regułowych w wyeksportowanym poligonie.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_dojgreen_0186.py tests/gis/test_props_grounding_0337.py tests/gis/test_ring_0231.py tests/gis/test_budget_0221.py`.

- Kontrola pierścienia po uzupełnieniu reguły kafla objęła też dwa sąsiednie wpisy `sidewalk_surface`. Test uwzględnia rzeczywisty schemat ADR 0237, a prototyp Bernardyńskiej dostał `verify`.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_ring_0231.py tests/gis/test_pavements_0237.py`.

- Kontrola instancji pasa w Dojlidach jest osobnym testem i pomija tylko środowiska bez eksportu `instances_*.json`. Walidacja YAML i raportu działa także w samym checkoucie.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_dojgreen_0186.py`.

- Weryfikacja: 167 testów rozszerzonych z czterema zestawami budżetowymi, potem 65 na końcowej wersji dotkniętych plików i `test_budget_0221.py`. Obejrzano archiwalne PNG Tykocina High clear i overcast. Raport `artifacts/codex-gis-3fail-s25/WYNIKI.md` skopiowano do głównego katalogu dowodów.
- Następny krok lidera z jego worktree: `git merge --no-ff codex-gis-3fail-s25`. Następnie fala 15 dla `tykocin` już wpisanego do kolejki. Dojlidy nie wymagają dodatkowej regeneracji.

### agy-critic-wave14-s25 — krytyk wizualny fali 14 (`docs/06`, tylko raport)
- Obejrzano 26 kamer (35 miniatur 960×540 JPEG i par SBS `before | after` w `High-clear` i `High-overcast`) z `artifacts/regen-wave-14-s24/vqa/` na 5 kaflach: `bialystok-industrial-c` (**FAIL**), `dk65-07` (**FAIL**), `dw671-tykocin-03` (**PASS warunkowy**), `knyszyn-w` (**FAIL**), `tykocin` (**FAIL**).
- Główne znaleziska P1: wiszący w powietrzu krzew w `dk65-07/drive-kozince` (zastany z `before`), wiszące płyty chodników mostu na Narwi w `tykocin/look-narew-portal-s` (z `before`), 5-piętrowy płaski blok obok historycznego Rynku + Z-fighting na chodniku w `tykocin/water-oblique-bridge`, kartonowe ściany i 5 samotnych kępek kukurydzy w `knyszyn-w/dk65-polna`, brak cieni kontaktowych/AO w `overcast` (`bialystok-industrial-c/cab-view-0-fov55-hud`) oraz kanciaste bloki żywopłotów `hedge_berberis` (`stretch-04`, `g3a-rondo-bie-approach`). P2: szeregowość `verge_flora`, mora kostki i współczesne latarnie na Rynku Tykocina, ząbkowany szew chodnika w `dw671-tykocin-03/route-s1722`.
- Raporty i dowody zapisano w `artifacts/agy-critic-wave14-s25/{CRITIC.md,WYNIKI.md,thumbs/,sbs/}` oraz skopiowano do `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-critic-wave14-s25\`. Bez Unity i bez zmian w kodzie.
- Następny krok lidera: przejrzeć `Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\agy-critic-wave14-s25\CRITIC.md` oraz plansze `sbs\p1_highlight_world.jpg` i `sbs\p1_highlight_tykocin_dw671.jpg` i zlecić poprawki P1 przed kolejną falą regeneracji.

### codex-tykocin-p1-s25 — diagnoza dwóch P1

- Przeczytano reguły projektu, ADR 0320 i raport krytyka. Obejrzano planszę oraz obie kamery z fali 14 w High clear i overcast.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-tykocin-p1-s25/probe_bridge.py` oraz sprawdzenie obrysów i wysokości budynków w surowych danych.

- Wdrożono cztery styki chodnika i betonowe belki przyczółkowe dwustronnie. Dawny „blok” zidentyfikowano jako kościół OSM w274446048 (BDOT …B55E). Pochodna LoD2 ma 82 trójkąty/LOD, 2 nowe regresje zielone.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_truss_bridge_0320.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_unit_meshing_chunks.py`.

- Weryfikacja końcowa: 113 testów zielonych. Most 26 170/5 318 → 26 302/5 434 tris w porównaniu na tym samym profilu. Cztery łączniki z podparciem, 95 próbek W-beam na nawierzchni. Korpus kościoła 5 304/206 → 82/82 tris. Obejrzano rzut geometrii przed i po.
- Raport i dowody: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tykocin-p1-s25\WYNIKI.md`. Unity pozostaje do odbioru po fali 15 (High clear i overcast).
- Następny krok lidera w jego worktree: `git merge --no-ff codex-tykocin-p1-s25`, potem zaplanowana regeneracja `tykocin` i odbiór z obu kamer.

### codex-maize-p1-s25 — kukurydza w knyszyn-w

- Obejrzano cztery archiwalne klatki High. `codex-gen-fix-s25` sprawdza maskę przeszkód, ale kod pojedynczych roślin nadal dopuszcza pas sąsiedniej uprawy lub margines przy `B >= 0.5`.
- Następny krok: `rg -n 'MAIZE_ZIGZAG|MAIZE_STRAY|_maize_edge|_paint_maize' tools/worldgen/streetscape` i wdrożenie urozmaicenia kart z kontrolą przynależności do pasa.

- Zmieniono rozkład i nachylenie kart, wysokość po obu stronach, wiechy i zanik brzegu. Po transformacji podstawy kart brzegu przechodzą kontrolę maski i pasa. Pierwszy przebieg r3, r4 i 0221 dał 28/28.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_fields_r4_0334.py` i pomiar w perspektywie `dk65-polna`.

- Rzut GLB fali 14 nakłada pięć brył na komórkę wrotyczu w atlasie. Po zmianie komórki pozostają luźne łodygi. W pomiarze kukurydzy `knyszyn-w` środki kart poza uprawą 195 → 0, trójkąty pól 83 978 → 59 834, chunki `banks/verge_tufts` 16 → 14 bez nowych.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_fields_r3_0334.py tests/gis/test_fields_r4_0334.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Końcowa weryfikacja: 95/95 testów (pola 0334, r3, r4 i wszystkie cztery zestawy budżetowe). Obejrzano rzuty przed/po obu kamer oraz wycinek GLB wrotyczu. Dowody i raport: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-maize-p1-s25\WYNIKI.md`.
- Następny krok lidera w jego worktree: `git merge --no-ff codex-maize-p1-s25`, potem dodać `knyszyn-w` do fali 15 i potwierdzić obie kamery High clear oraz overcast.

### codex-floating-plant-s25 — kontakt roślin z terenem

- Obejrzano obie miniatury High fali 14. Kod używa wysokości węzła dla części roślin i interpolacji biliniowej dla innych, a siatka ma jawnie wybraną przekątną. Przesunięcie przy kontroli skrajni kopiuje stare Z.
- Następny krok: `rg -n 'drive_kozince|conifers' Data/Regions/dk65-07/generated` i projekcja podstaw instancji oraz drzew ogrodowych w kadrze.

- Rzut kamery wskazał `tree_pineyoung` z `instances_7_1.json` (E 771,17 / N 695,74). Z zapisane 146,620 m, teren 1 m 146,604 m, odległość po osi kamery 32,61 m. LOD1 ma wyłącznie karty koron, brak pnia.
- Dodano wspólny próbnik trójkątów oraz ponowne osadzanie po skrajni i korekcie tunelu. Rekwizyty bez jawnego Z próbkują siatkę chodników/pobocza albo trójkąty terenu.
- Następny krok: `blender -b --factory-startup -P artifacts/codex-floating-plant-s25/export-pine-stem.py`, porównanie biblioteki i pomiar 54 kafli.

- Wygenerowano 16 trójkątów pnia LOD1 i dołączono je do istniejącego GLB. Korona zachowuje swoje 74 trójkąty. Audyt 54 kafli: 4 480 807 roślin, ponad progi 19 089 / 15 788 → 0 / 0 w pamięci. Testy z czterema pakietami budżetowymi: 136/136.
- Następny krok: `Get-Content artifacts/codex-floating-plant-s25/grounding.json -TotalCount 20` i weryfikacja geometrii pnia w rzucie kamery.

- Podpięto próbnik terenu także w geometrii ogrodowej kitu działek. Zweryfikowano 161 testów, w tym wszystkie cztery bramki budżetowe. Obejrzano cztery klatki High z fali 14 i rzut geometrii przed i po.
- Dowody, pełny pomiar i kolejka: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-floating-plant-s25\WYNIKI.md`.
- Następny krok lidera: `git merge --no-ff codex-floating-plant-s25` w jego worktree, potem przebudowa i import wg `REBUILD.csv` z priorytetem `dk65-07` oraz odbiór `drive-kozince` High clear i overcast.

### agy-berberis-p1-s25 — P1 żywopłoty berberysu + diagnoza AO
- Naprawiono `hedge_berberis` (`tools/worldgen/streetscape/plantings.py`, `hedge_textures.py`, `materials.py`, `art-source/world/textures/hedge_{shell,sprig}_berberis.png`, `tests/gis/test_streetscape_r6.py`): usunięto mikro-krawędzie w `_ccw_ring` (aktywując wypełnienie korony i `top_sprigs`), wprowadzono profil `bushy_hedge`, nieregularne kępy i przerwy per segment, większe karty pędów z alfą, `arc_uv`, barwę bordowo-czerwonobrązową z miedzianymi przyrostami oraz AO podstawy w `COLOR_0` (`Kamion/World PlotKit`).
- Liczby (5 zagonów kafel C): `21 940 → 14 066` tris (`−35,9%`), 3 materiały / 0 nowych draw calli. Testy GIS: 93/93 zielone (w tym `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`). Rendery Blender przed/po + diagnoza AO/SSAO: `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-berberis-p1-s25\WYNIKI.md`.
- Następny krok lidera: `git merge --no-ff agy-berberis-p1-s25`, przebudowa + import `bialystok-industrial-c` po zakończeniu fali 14/15, visual-qa `stretch-04` / `g3a-rondo-bie-approach` oraz decyzja dla diagnozy AO (rekomendacja: Opcja A `contact_spec` dla kontenerów/palet/aut).

### agy-contact-shadow-s25 — cienie kontaktowe pod propsami (opcja A)
- Krok 1–2: Zweryfikowano `InstanceImporter.cs:298-323` i `WorldInstances.cs` — importer już obsługuje dowolne nie-pojazdy z węzłem `<name>.contact` jako `propcontact_<hash>` (GPU instanced `RenderMeshInstanced`, bez zmian C#). Zaktualizowano `contact_spec()` w `tools/worldgen/streetscape/life_props.py` (`container_*`: `slab1` `h=0.80 m`, `s1=0.60`, `margin=1.60`; `car_*`/`van_*`: `slab0` `L/2-0.14`, `hw-0.03+0.1*h`, `slab1` `hw-0.12`, `s1=0.80`; dodano `pallets_empty_*`, `pallet_load`, `bin_1100_*`, `lamp_*` z wyłączeniem `lamp_double_mast_10m`) oraz testy `test_vehicle_contact.py` i `test_yard_wear.py` (14/14 passed).
- Krok 3: Pomiar quadów/tris/DC przed→po (pełny eksport testowy GLB: `.contact` 55→75, `propcontact` 4→11 speców): `bialystok-industrial-c` 1 514→2 467 quadów (+953, +1 906 tris, DC 11→18; `stretch_04` High +187 quadów / +374 tris / +6 DC), `bialystok-bojary` 2 560→4 479 (+1 919, +3 838 tris, DC 9→16), `bialystok-mickiewicza` 1 353→3 047 (+1 694, +3 388 tris, DC 8→14).
- Krok 4: Wyrenderowano rzuty kontrolne z góry przed/po (CIE overcast + mapa izolinii + przekroje 1D) do `artifacts/agy-contact-shadow-s25/` (lokalnie i w głównym repo) i obejrzano wszystkie 3 PNG (`≤ 960 px`). Dotknięte + szybkie testy budżetowe (`test_budget_0221`, `test_world_v31`, `test_hero_bridge`, `test_vehicle_contact`, `test_yard_wear`, `test_cars_v4`): 53/53 passed.
- Krok 5: Pełna weryfikacja testów GIS po finalnej edycji: 149/149 passed (`test_budget_0221`, `test_world_v31`, `test_hero_bridge`, `test_vehicle_contact`, `test_yard_wear`, `test_cars_v4`: 53; `test_streetscape_r6`, `test_streetscape`: 69; `test_typology_0238`: 27). Zapisano raport końcowy `artifacts/agy-contact-shadow-s25/WYNIKI.md` (w worktree i w `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-contact-shadow-s25\WYNIKI.md`).
- GOTOWE DO SCALENIA. Następny krok lidera: `git merge --no-ff agy-contact-shadow-s25`, przebudowa `street_props.glb` i import kafli w fali 15/16 oraz `visual-qa.ps1` High `clear`/`overcast`.

## codex-wave16-prep-s25
- Krok 1. Zestawiono 54 kafle z kolejki pełnej i 27 kafli fali 15. Rozłożono 27 pozostałych na A–E według zmierzonych czasów Python z logów fali 14.
- Następny krok po dołożeniu skryptów: `pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Tile dk65-07 -WhatIf`.
- Krok 2. Przeniesiono skrypty s25, ograniczono prepare do audytu WN i 5 kafli visual-QA oraz rozszerzono wszystkie audyty finału na 54 kafle. PowerShell i próba `-WhatIf` dla dk65-07 przeszły.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Dodano instrukcję od integracji fali 15 do buildu #11, w tym wznawianie i przekazanie aktualnych scen Low/High. Testy budżetowe czekają na slot heavy.
- Następny krok po testach: `Get-Content artifacts/codex-wave16-prep-s25/gis-budgets.log`.
- Krok 4. Cztery zestawy budżetowe przez wgpy.cmd: 62 passed w 66,73 s. Raport i dowody skopiowano do nadrzędnego artifacts/codex-wave16-prep-s25.
- Następny krok lidera: `git log --oneline --reverse 3045c6565^..codex-wave16-prep-s25`. Po integracji i zakończeniu fali 15: `pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-16-s25 -Base main`.

### agy-verge-garden-p2-s25 — verge_flora (klastrowanie Poissona i kontekst drogi)
- Zastąpiono jednostajne sloty 0,15 m w `tools/worldgen/streetscape/verge_flora.py` procesem klastrowym Poissona (`_clusters`, `CL_CELL_M=2.0 m`, grupy po 3–7 roślin z przerwami makroskalowymi), dodano modulację gęstości od głębokości rowu, wzmożone kępy przy słupkach `posts` (`build_world.py` przekazuje `guide_*`/`sign_*`) oraz wygaszanie przy zjazdach (`keepout`, `DRIVEWAY_FADE_M=6.0 m`), szeroki rozrzut poprzeczny `lat`, ograniczenie dominacji `dock` na przedniej skarpie i rozjaśnienie podstawy `OCC=(0.86, 1.00)`.
- Budżet na 3 kaflach (w pamięci): `dk65-07` 4 751 → 4 622 kart (9 502 → 9 244 tris), `dw671-tykocin-03` 899 → 785 kart (1 798 → 1 570 tris), `knyszyn-w` 13 333 → 13 217 kart (26 666 → 26 434 tris). Szybkie testy `test_banks_verges_0324.py`: 8/8 passed. Render kontrolny Blender przed/po obejrzany.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/streetscape/preview_small_trees.py artifacts/agy-verge-garden-p2-s25/before_trees young fruit` i poprawa drzewek ogrodowych (`small_trees.py`, `plot_kit.py`, `plantings.py`).

### agy-verge-garden-p2-s25 — drzewka ogrodowe (rozbicie balonowych koron, +0 DC, 0 nowych tris)
- W `tools/worldgen/streetscape/plot_kit.py`: zmniejszono zbicie w `crown_ovoid` / `crown_round` (`fill` 0,66 → 0,46, `lobes` 0,13/0,15 → 0,22/0,24, 12 nieregularnych okien prześwitu między konarami i wyraźniejszy kontrast kęp liści; pokrycie `0,730 → 0,650` i `0,735 → 0,627`, bezpiecznie > 0,60), w `shrub_a` dodano gałązki i zmniejszono zbicie. Zaktualizowano `art-source/world/textures/plot_kit.png`.
- W `tools/worldgen/streetscape/small_trees.py`: w `_clump` zmieszano normalną kępy z globalną (`0,60 / 0,40`, `up` 0,58 → 0,42) i zwiększono różnicowanie `occ` per kępa (`0,62..1,00`) oraz `_tree_uv1` (`bright_amp=0,14`, `hue_amp=0,07`); w `young_tree` i `orchard_tree` usunięto obcinanie boków trapezem (`foot_w=0,96` dla kart koron, `0,86` dla kęp) i wystające końce gołych konarów, zrównoważono proporcje kęp (`30/36` tris `young_tree`, `40/50` tris `orchard_tree`, DC +0).
- Wyrenderowano kontrolne obrazy Blender EEVEE przed/po (`clear` + `overcast`) i SBS ≤ 960 px w `artifacts/agy-verge-garden-p2-s25/`; szybkie testy `test_small_trees_0352.py` (4/4) i `test_house_greenery_0163.py` (24/24) zielone.
- Następny krok: dopisanie testów regresyjnych i pełne uruchomienie testów dotkniętych oraz budżetowych (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`).

### agy-verge-garden-p2-s25 — testy regresyjne, budżety i raport końcowy
- Dopisano testy regresyjne w `tests/gis/test_banks_verges_0324.py` (`test_verge_flora_clusters_with_gaps_and_context`) i `tests/gis/test_small_trees_0352.py` (`test_young_tree_and_crowns_have_open_gaps_and_varied_normals`).
- Zweryfikowano wszystkie dotknięte i budżetowe zestawy GIS przez `wgpy.cmd`: `test_banks_verges_0324.py` (10/10), `test_trees_0352.py` + `test_small_trees_0352.py` (13/13), `test_house_greenery_0163.py` (25/25), `test_horizon_0170.py` + `test_budget_0221.py` + `test_hero_bridge.py` (23/23), `test_world_v31.py` (21/21), `test_typology_0238.py` (27/27), `test_buildings_r7.py` wybrane testy atlasu (2/2).
- Raport `WYNIKI.md` i dowody SBS/renderów skopiowano do `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-verge-garden-p2-s25\`.
- GOTOWE DO SCALENIA. Następny krok dla lidera: `git merge --no-ff agy-verge-garden-p2-s25`, następnie w kolejnej przebudowie kafli `dk65-07`, `dw671-tykocin-03`, `knyszyn-w` weryfikacja `visual-qa.ps1` High `clear`/`overcast`.

### agy-rynek-p2-s25 — P2 Rynek w Tykocinie: mora kostki i audyt latarni
- **Mora kostki (naprawione po stronie danych, 0 zmian C#/ProjectSettings):** w `art-source/world/materials/_src/sets_plaza.py` powiększono kafel `sett_rows_tint` (`1,92 → 3,84 m`, `40` rzędów, `1024²` — bez wzrostu VRAM/ASTC), usunięto falę sinusoidalną `_warp`, dodano zmienność kamieni (`33..35` w rzędzie, `stone_var=0,34`, chmura `0,8–3,8 m`), złagodzono spoiny do piaszczysto-szarych (`p05` `0,1481 → 0,3193`, normalne `-11 → -4,2 mm`, `ao_k=0,28`, `aa_tiers=True`); złagodzono też `sett_lattice_tykocin` (`hf_ratio_albedo` `0,0333 → 0,0263`, `aa_tiers=True`). W `tools/worldgen/streetscape/materials.py` przygaszono `plaza_sett_grey` (`0,285 → 0,235`) i dodano `"macro": [24.0, 0.22]` (`plaza_sett_red` `[24.0, 0.16]`, `plaza_sett_lattice` `[28.0, 0.16]`).
- **Latarnie (audyt źródeł + zidentyfikowana luka):** 10 węzłów OSM `highway=street_lamp` (`3051976115..3051976124`) na Rynku nie ma tagów `lamp_mount`/`support`, a `furniture.py:611` stawia dla nich `lamp_10m`. Zdjęcia Commons w `Data/raw/refs/tykocin-rynek-commons/` (`cs202183366`, `cs202183436`, `cs152250554`, `cs153250600`) potwierdzają stylizowane ~4,5–5 m dwuramienne latarnie historyczne, ale w `props.py`/`props_meta.json` brak takiego prototypu (wszystkie 12 `lamp_*` to słupy drogowe 8–11 m, w tym `lamp_old_steel_8m` to 8 m PRL słup uliczny) — nie zmieniano.
- **Weryfikacja:** rendery Blender EEVEE_NEXT przed/po + SBS w `artifacts/agy-rynek-p2-s25/` (skopiowane do `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-rynek-p2-s25\`); testy GIS (8 pakietów, w tym budżety, `test_props_grounding_0337`, `test_ring_0231`, `test_truss_bridge_0320`, `test_materials_freshness`): **132/132 PASS**; raport `WYNIKI.md` i dopisek w `docs/adr/0320-obiekty-charakterystyczne-tykocin-knyszyn.md`.
- GOTOWE DO SCALENIA. Następny krok dla lidera: `git merge --no-ff agy-rynek-p2-s25`, przebudowa tekstur przed falą 15 (`cmd /c scripts/cli-jobs/wgpy.cmd art-source/world/materials/_src/build_all.py --only sett_rows_tint,sett_lattice_tykocin --tier High,Medium,Low`) + regeneracja `tykocin` i `visual-qa.ps1` na `look-tykocin-plaza-se`; osobno decyzja o dodaniu prototypu `lamp_historic_double_5m` i nadpisaniu węzłów `3051976115..3051976124`.

### agy-heritage-lamp-s25 — krok 1: prototyp `lamp_heritage_4m` i `contact_spec`
- Dodano prototyp `lamp_heritage_4m` w `tools/worldgen/streetscape/props.py` (`lamp_heritage`: 4,50 m `WORKING_VALUE`, dwuramienny wysięgnik „pastorał” ±0,68 m, sześciokątne klosze z ramką i dwustopniowym daszkiem, żeliwna baza -0,08..1,12 m; materiały `fence_anthracite` i `lamp_glass`; LOD0 688 tris, LOD1 177 tris, `.col` 18 tris) oraz wpis stopy `"lamp_heritage_": 0.18` w `tools/worldgen/streetscape/life_props.py`.
- Następny krok: dodać obsługę `kind: lamp_nodes` w `tools/worldgen/streetscape/furniture.py` i override węzłów `3051976115..3051976124` w `Data/Regions/tykocin/overrides.yaml`.

### agy-heritage-lamp-s25 — krok 2: override węzłów OSM dla Rynku w Tykocinie
- Dodano `osm_lamp_overrides()` i `_nearest_road_yaw()` w `tools/worldgen/streetscape/furniture.py` oraz `"lamp_heritage_": 0.18` do `FOOT_R`; `lamps()` obsługuje `kind: lamp_nodes` z `proto` i `face_nearest_road`/`yaw_deg`.
- Dodano wpis `tykocin-rynek-heritage-lamps-s25` w `Data/Regions/tykocin/overrides.yaml` dla 10 węzłów OSM `3051976115..3051976124` (provenance: Commons `cs153250600`, `cs202183436`, `cs202183366`, `cs152250554` + OSM). `test_ring_0231.py`: 33/33 passed.
- Następny krok: wyrenderować podgląd Blender (EEVEE_NEXT) i porównać z referencją `cs153250600.jpg` oraz zaktualizować `art-source/world/props/{street_props.glb,props_meta.json}`.

### agy-heritage-lamp-s25 — krok 3–4: dopracowanie łuków, rendery kontrolne Blender i aktualizacja `street_props.glb`
- Zastąpiono odcinkowe rury w `lamp_heritage` ciągłym wyciąganiem pierścieni (`_sweep`), ułożono płynny dolny łuk i wewnętrzną spiralę z medalionem; finalne liczby: `lamp_heritage_4m` LOD0 `744` tris, LOD1 `193` tris (`25,9 %` LOD0), `.col` `18` tris, `2` materiały (`fence_anthracite`, `lamp_glass`).
- Wyrenderowano kadry Blender EEVEE_NEXT (`heritage_broadside.png`, `heritage_lod0_lod1.png`, `before_vs_after_scale.png`, `heritage_dusk.png`) oraz zestawienie porównawcze `sbs_photo_vs_render.jpg` ze zdjęciem Commons `cs153250600.jpg`; obejrzano wszystkie PNG/JPG.
- Zaktualizowano `art-source/world/props/street_props.glb` (`650 → 654` węzły: `.contact`, `lamp_heritage_4m`, `.lod1`, `.col`) i `art-source/world/props/props_meta.json`.
- Następny krok: dopisać testy regresyjne dla `lamp_heritage_4m` i `tykocin-rynek-heritage-lamps-s25`, zweryfikować budżet Rynku (`<= 36 000`) i uruchomić wszystkie wymagane zestawy testów GIS.

### agy-heritage-lamp-s25 — krok 5: testy regresyjne, budżety i raport końcowy (gotowe)
- Dopisano `test_lamp_heritage_prototype_lods_optics_and_tykocin_override` w `tests/gis/test_furniture_r1.py`, dodano `lamp_heritage_4m` do `tests/gis/test_vehicle_contact.py` i wpis referencji w `docs/LICENSES.md`.
- Zweryfikowano budżet Rynku (`tykocin_rynek_0320.build()` = `35 872` LOD0 / `3 334` LOD1 tris, bez zmian) oraz uruchomiono testy GIS przez `wgpy.cmd`: `108 passed` (pierścień 0231, grounding 0337, meble, kontakt, lampy), `48 passed` (`0320`, `0221`, `hero_bridge`, `world_v31`), `27 passed` (`typology_0238`), `59 passed` (`streetscape`), `3 passed` (`route_corridor`), `27 passed, 1 skipped` (`cc0_scans`, `direction_signs`, `tykocin_facades`).
- Zapisano `WYNIKI.md` i skopiowano dowody do `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-heritage-lamp-s25\`.
- GOTOWE DO SCALENIA. Następny krok dla lidera: `git merge --no-ff agy-heritage-lamp-s25`, następnie przy przebudowie `tykocin` (fala 15/16) import Win64 i `visual-qa.ps1` High `clear`/`overcast`/`night`.

### agy-facades-p2-s25 — krok 1: z-fighting przy kościele w Tykocinie (`paved.py`) i rendery kontrolne przed zmianami
- Zdiagnozowano źródło z-fightingu na chodniku obok kościoła św. Trójcy w `tykocin` (`water-oblique-bridge`): w `tools/worldgen/streetscape/paved.py` (`_edges`) wyrażenie `ring is not poly.exterior` porównywało wywołanie `@property` `poly.exterior` tworzące nowy wrapper `LinearRing`, przez co dla pierścieni zewnętrznych o orientacji CW (w tym pętli chodnika `OT_SKRP_L bdot:2C9A9AB9-82B4-0F0D-E053-CA2BA8C04DCD:0`) skarpa (`battered skirt`) zawijała się DO WNĘTRZA chodnika zamiast na zewnątrz (310 przecięć 2D z powierzchnią chodnika; w `chunk_6_4.glb` 63 nakładania same-facing `yard_concrete` i 155 z `terrain_lod0`). Po stronie budynków LoD2 kościoła (`codex-tykocin-p1-s25`) i sąsiednich obiektów nakładań coplanarnych same-facing jest 0.
- Naprawiono orientację pierścieni w `tools/worldgen/streetscape/paved.py` jawnym indeksem pierścienia (`is_ext = ri == 0; if ring.is_ccw != is_ext`) oraz dopisano test regresyjny `test_paved_edges_skirt_never_folds_inward_on_cw_exterior` w `tests/gis/test_pavements_0237.py` (`test_pavements_0237.py`, `test_truss_bridge_0320.py`, `test_terrain_walls.py`: 39 passed w 5,70 s).
- Wyrenderowano kadry kontrolne Blender `EEVEE_NEXT` przed zmianami dla `bialystok-industrial-c` (`stretch-02`, `edge-east`, zbliżenie hali) oraz `tykocin` (`water-oblique-bridge` i zbliżenie chodnika).
- Następny krok: ulepszyć realizm elewacji miejskich (zacieki spod parapetów i attyki, brud przy cokołach 0–0,6 m, wariacja tonu per budynek/kondygnacja, głębia ościeży, fugi i plamy paneli hal + `roof_weathering` dla C i miast; DC +0, budżety zielone) oraz uruchomić testy (`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py tests/gis/test_budget_0221.py tests/gis/test_weathering_s24.py`).

### agy-facades-p2-s25 — krok 2: weathering-s24 w Białymstoku
- Włączono warstwę zużycia dachów na C i 10 sąsiednich kaflach miejskich. Nowe flagi nie uruchamiają podziałów siatki ADR 0196.
- Następny krok: dopracować elewacje i uruchomić `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_urban_facades_p2_s25.py tests/gis/test_weathering_s24.py`.

### agy-facades-p2-s25 — krok 3: elewacje, ościeża i panele
- Generator przekazuje do istniejących materiałów ton budynku i krótkich pasów kondygnacji, cień ościeży oraz zacieki od attyki i parapetów. Cokoły hal używają UV0 względem gruntu także na LOD1.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/agy-facades-p2-s25/kontrola-elewacji.py` i zebranie wyników pytest.

### codex-seam-driveway-p2-s25 — diagnoza
- Krypno: `_verge_overlay` klasyfikuje całe trójkąty na styku chodnika z podjazdem. DK65: beton w kadrze `drive-wood` pochodzi z narożnika `j:n4090471697:corner0`, łączącego ulicę z przekrojem wiejskim.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_driveway_crossing_s24.py`.

### codex-seam-driveway-p2-s25 — poprawki generatorów
- Apron dochodzi do wektorowego obrysu chodnika bez nakładki. Krawężnik narożnika schodzi do poziomu pobocza w siatce renderu i kolizji. Dwie regresje geometryczne dodane, pakiet zjazdów 10/10.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-seam-driveway-p2-s25/probe.py`.

### codex-seam-driveway-p2-s25 — rzędna styku
- Po pierwszym pomiarze obniżono lub podniesiono wierzchołki apronu na szwie do wysokości siatki chodnika. Test obejmuje obrys kwantyzowany do siatki, wysokość i kolizję. Pakiet zjazdów 10/10.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-seam-driveway-p2-s25/probe.py` i ponowienie testów budżetowych.

### codex-seam-driveway-p2-s25 — weryfikacja
- Na trzech kaflach pomiar przed/po i obejrzane PNG. Trójkąty wchodzące ponad 1 cm na chodnik 202 → 0. Lico krawężnika na końcu 50 → 0 cm. Pytest 118/118, w tym cztery obowiązkowe pakiety.
- Następny krok dla lidera: `git log --oneline bbf198230^..codex-seam-driveway-p2-s25`, potem regeneracja i kontrola High clear/overcast po zwolnieniu slotu.

### codex-barn-yard-p2-s25 — rozpoznanie
- Krytyka i kadr `dk65-goniadzka` sprawdzone. Plan: pozycje rzeczywistych wrót z generatora elewacji, klepisko w istniejącej masce gruntu i karty w istniejącym materiale chunku.
- Następny krok: `git diff -- tools/worldgen/streetscape tools/worldgen/roads/build_world.py` po podłączeniu generatora.

### codex-barn-yard-p2-s25 — generator
- Elewacje przekazują położenie wrót. Klepisko i dwie koleiny zapisują się w masce terenu, a karty wykorzystują istniejące prymitywy atlasu. Przeszkody obejmują pola, drogi, utwardzenia, ściany i płoty.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_barn_yards.py`.

### codex-barn-yard-p2-s25 — regresje
- Dwa testy sprawdzają styk klepiska z wrotami, wykluczenie pola/drogi/płotu, różnicowanie ziarna i identyczny zestaw prymitywów po dodaniu kart. Wynik 2/2.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-barn-yard-p2-s25/probe.py`.

### codex-barn-yard-p2-s25 — pomiar i rzuty
- `knyszyn-w`: 127 klepisk, 14 dojazdów, 798 kart (+1596 tris), prymitywy atlasu 13 → 13. `dk65-07`: 174 klepiska, 21 dojazdów, 226 kart (+452 tris), prymitywy 8 → 8. Obejrzano cztery rzuty przed/po.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_barn_yards.py tests/gis/test_rural_outbuildings_props_fix_s24.py tests/gis/test_typology_0238.py tests/gis/test_budget_0221.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-barn-yard-p2-s25 — domknięcie
- 98/98 w zestawie obowiązkowym i powiązanych regresjach. Szerszy zestaw 106/107. Asercja o skupiskach wrotyczu odtworzona z kodu bazowego `f2f1447c6` (wariancja 3,43265 przy progu 3,69718).
- Następny krok dla lidera po regeneracji i zajęciu slotu: `pwsh scripts/visual-qa.ps1 -Scene knyszyn-w -Tier High -Lighting clear`, potem powtórzyć z `-Lighting overcast` i sprawdzić `dk65-goniadzka`.

## codex-verge-clump-test-s25
- Krok 1. Odtworzono FAIL (wrotycz: wariancja 3,433, średnia 1,479). Commit `e8221eb49` zmienił parametry kolonii i zastąpił `_slots` przez `_clusters`; zmiana atlasu `bb8b955f1` dotyczy grafiki.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-verge-clump-test-s25/pomiar.py`.
- Krok 2. Zmniejszono udział ziół poza kolonią 0,35 → 0,30. Wrotycz 2,321 → 2,634. Kępy na dk65-07 i knyszyn-w utrzymują 4,115 i 3,354 (okna 2 m), 27 i 31 luk 6–20 m oraz 4 622 i 13 217 kart. Test korzysta z aktualnego generatora.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_fields_r3_0334.py tests/gis/test_banks_verges_0324.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Wszystkie sześć plików testowych zaliczone: 81 passed. Log w `artifacts/codex-verge-clump-test-s25/pytest.log`.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-verge-clump-test-s25/podglad_dane.py`.
- Krok 4. Obejrzano cztery PNG przed/po z Blendera (clear i overcast). Pomiar, logi i WYNIKI.md skopiowano do wspólnych artefaktów. Odbiór High w Unity odłożony do regeneracji.
- Następny krok (lider): `git diff 222b3475c..codex-verge-clump-test-s25`.

## codex-review-s25b — zakres
- Przeczytano zasady i poprzednią recenzję. Przypięto main do f968ed908, z zakresem od 97c36fae0.
- Następny krok: `git diff 97c36fae0 f968ed908 -- tools/worldgen game/Assets/_Project tests`.

### codex-review-s25b — weryfikacja
- 152 testy GIS/nawigacji PASS. Odtworzono w pamięci przypadki zakazu zawracania, osadzenia przy zmianie LOD, remisu dojazdów i krótkiego mostu. Obejrzano archiwalne PNG.
- Następny krok: `git diff 97c36fae0 f968ed908 -- tools/worldgen/streetscape/furniture.py tools/worldgen/qa/seams.py`, potem zapis REVIEW.md i WYNIKI.md.

### codex-review-s25b — zakończone
- 33 scalenia, 2 ważne i 2 drobne. Zestawy celowane 152/152, integracyjne 164/164, obowiązkowe budżety 62/62. Raport i dowody w artifacts/codex-review-s25b. Odbiór aktualnej grafiki i C#/HLSL pozostaje UNVERIFIED.
- Następny krok dla lidera: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-s25b/probe.py`.

## agy-uturn-krtg-s25 (2026-11-28)
- Poprawka no_u_turn (ten sam way podzielony w via -> tylko zawracanie na tej samej krawedzi) + 2 testy; 11 passed.
- build_route_graph --all: 181 -> 181 zakazow, 0/54 *_route.bytes zmienionych. Raport: artifacts/agy-uturn-krtg-s25/WYNIKI.md
- Nastepny krok: review + merge galezi agy-uturn-krtg-s25.

## codex-grounding-lod-s25
- Krok 1. Potwierdzono, że importer terenu i roślin przełącza LOD niezależnie. Dane instancji pozostają przy Z z siatki 1 m, a grubsze siatki przy drodze celowo są obniżone.
- Następny krok: `git diff -- tools/worldgen/streetscape/grounding.py tools/worldgen/terrain_mesh/chunks.py tools/worldgen/roads/build_world.py`.

### codex-grounding-lod-s25 — implementacja
- Krok 2. Generator używa wspólnych siatek terenu, wydłuża podstawy kart klepisk i przekazuje importerowi wymaganą długość podstawy rośliny. Dodano próby przypadku 100,60/100,00/100,00 m i krawędzi TerrainBand.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_plant_grounding.py tests/gis/test_barn_yards.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-grounding-lod-s25 — regresje
- Krok 3. Zestaw dotkniętych regresji i czterech obowiązkowych budżetów: 94/94 PASS. Zapisano decyzję o rozszerzaniu wyłącznie podstaw w ADR 0352.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-grounding-lod-s25/pomiar.py`.

### codex-grounding-lod-s25 — pomiar i przekazanie
- Krok 4. Pomiar z GLB i instancji w pamięci. Knyszyn: 5/41/213 → 0 dla 2/4/8 m. DK65-07: 10/475/3360 → 0. Obejrzano przekrój i archiwalne High clear/overcast. Regresje końcowe 9/9, składnia C# 4/4. Bufory wydłużonych wariantów mają pojemność zależną od liczby instancji.
- Następny krok (lider, po scaleniu fali 15 i przygotowaniu fali 16): `git log 929750152..codex-grounding-lod-s25 --oneline`. Po regeneracji i imporcie wykonać High clear/overcast oraz sprawdzić koszt wariantów w raporcie importu.

## codex-review-minor-s25

- Krok 1. Dodano regresje permutacji celów oraz pomostów 6, 8 i 12 m. Na bazie odtworzono zależność kolein od kolejności, ValueError dla 6 m i IndexError dla 8 m. Przypadek 12 m przeszedł.
- Następny krok po poprawce: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_barn_yards.py tests/gis/test_truss_bridge_0320.py -k "equidistant_access or short_footway"`.

### codex-review-minor-s25 — poprawki

- Krok 2. Remisy rozstrzyga ID źródła i geometria. Zwężenie ograniczono do połowy pomostu, a pas bez dwóch stacji jest pomijany. Regresje celowane 6/6.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_barn_yards.py tests/gis/test_truss_bridge_0320.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-review-minor-s25 — weryfikacja i przekazanie

- Krok 3. 84/84 testy PASS, w tym cztery pliki budżetowe. Pomiar w pamięci potwierdził identyczne siatki dla 12 m i testowego układu Tykocina. WYNIKI.md i logi skopiowano do wspólnych artefaktów. Odbiór High clear/overcast odłożony do regeneracji.
- Następny krok lidera: `git diff 16b8fa952..codex-review-minor-s25`.

## codex-critic-wave15-s25 — inwentarz i przygotowanie
- Krok 1. Przeczytano reguły i wzór fali 14. Sparowano 158/158 kadrów High z fali 15, przygotowano miniatury PIL 960 × 540 i plansze przed/po, odczytano statystyki wszystkich kamer.
- Następny krok: `Get-ChildItem artifacts/codex-critic-wave15-s25/sbs -Recurse -Filter *.jpg`.

### codex-critic-wave15-s25 — ocena obrazu
- Krok 2. Obejrzano 40 par SBS z 20 kamer w clear i overcast, w tym cały zestaw siedmiu punktów poza C, oraz detale i cztery lokalne zdjęcia Tykocina. Powtarzalna regresja koloru berberysu w C. Pokrycie kościoła, mostu, kukurydzy i LOD terenowych pozostaje otwarte.
- Następny krok: `Get-ChildItem artifacts/codex-critic-wave15-s25 -Filter *.md`.

### codex-critic-wave15-s25 — raport i przekazanie
- Krok 3. 6 PASS i 2 FAIL. P1 koloru berberysu w C, Tykocin otwarty z powodu brakujących kadrów. Archiwalne budżety 62/62 PASS. Skopiowano i zweryfikowano 380 plików dowodowych, w tym 316 miniatur VQA i 58 plansz SBS.
- Następny krok lidera: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-critic-wave15-s25/CRITIC.md`. Otworzyć wskazany SBS berberysu i uzupełnić kamery Tykocina, Knyszyna i Koziniec w fali 16.

## codex-berberis-glow-s25
- Krok 1. Sprawdzono kontrakt PlotKit: COLOR_0 koduje kierunek i długość (AO), a glTF/Unity zachowują składowe jako dane liniowe. Do porównania pozostają oświetlenie PlotKit i paleta tekstur.
- Następny krok: `pwsh artifacts/codex-berberis-glow-s25/render-probe.ps1`.

- Krok 2. Visual QA, PC High: stan fali 15 odtwarza jasny pas w clear i overcast. Sama zmiana palety go nie usuwa. Przełączenie skorupy na URP Lit usuwa pas przy tej samej geometrii i starej palecie.
- Następny krok: `pwsh artifacts/codex-berberis-glow-s25/render-probe.ps1 -Phase neutral-uv1`.

- Krok 3. Ablacja potwierdziła, że jawne UV1=(0,0) wygasza pas przy niezmienionym COLOR_0 i teksturach. Skorupa i pędy wracają do URP Lit, generator pomija zbędne COLOR_0, zregenerowano dwie tekstury i dodano test kontraktu materiału.
- Następny krok: `pwsh artifacts/codex-berberis-glow-s25/render-probe.ps1 -Phase after`.

- Krok 4. Odtworzono pomiar na płaskim gruncie dla pięciu zagonów C. 14 066 trójkątów i 15 287 wierzchołków przed i po, alfa obu tekstur identyczna piksel w piksel. Zapisano decyzję w aneksie do ADR 0049.
- Następny krok po Visual QA: `pwsh artifacts/codex-berberis-glow-s25/test-probe.ps1`.

- Krok 5. Obejrzano cztery pary finalnych PNG PC High. Pomarańczowy pas znika w clear i overcast, a R ≥ 220 w masce kontrolnej spada z 31–39% do 0%. Wzorcowy mesh ma nadal 2 228 trójkątów.
- Następny krok: `Get-Content artifacts/codex-berberis-glow-s25/pytest-budgets.log,artifacts/codex-berberis-glow-s25/pytest-hedges.log`.

- Krok 6. Testy budżetowe 62/62, testy żywopłotów i zieleni 25/25 przez wgpy.cmd. Niezależna ocena potwierdziła PASS dla P1 w scenie kontrolnej. Dowody i raport zapisano w katalogu zadania.
- Następny krok lidera po integracji i fali 16: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-industrial-c`, następnie import i High clear/overcast według WYNIKI.md.

### codex-hud-review-s25 — zakres i baza
- Odczytano reguły, ADR 0355 i przekazanie sesji. Migawka audytu: 6f8b10024, praca wyłącznie dokumentacyjna.
- Następny krok: `git log --since=2026-11-26 -- game/Assets/_Project` i prześledzenie wejść runtime.

- Prześledzono 67 commitów C# z okna od 26.11, wejścia HUD/PC, miks audio i zapisy ustawień. Obejrzano archiwalne pary lusterek High clear/overcast. Cztery bramki GIS: 62/62 w 106,92 s.
- Następny krok: `git diff --check` po zapisaniu i zacommitowaniu listy odbioru i decyzji w artifacts/codex-hud-review-s25/WYNIKI.md.

- Zapisano raport odbioru Win64 #11: 8 ustaleń, 8 prób klików/jazdy, 5 prób odsłuchu, 4 decyzje. Kopia w nadrzędnym katalogu dowodów zgodna wg SHA256.
- Następny krok lidera: `pwsh artifacts/build11-s25/measure.ps1 -WhatIf` i odbiór wg WYNIKI.md na gotowym playerze.

## codex-settings-ui-s25 — decyzje z przeglądu #11

- Krok 1. Przeczytano zasady, raport #11 i ADR-y lusterek, przypisań oraz ustawień PC. Punkt odniesienia: `03db9575a`.
- Następny krok: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Tier High -Lighting clear -Pc -BuildTarget Win64 -Width 1920 -Height 1080 -Cameras cab-view-b-fov70-hud -OutputDir artifacts/codex-settings-ui-s25/before/clear` pod slotem heavy, następnie to samo z overcast.

- Krok 2. Lokalnie odtworzono prefab TRAKT z generatora. Powtórzone rendery z kabiną i HUD: High PC clear i overcast, 1920×1080.
- Następny krok: po zmianach uruchomić `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter 'HudRedesign0283Tests;PadKeyboardInputTests'`.

- Krok 3. Opcja dolnych szkieł na karcie Lusterka, domyślna wartość, zapis i podgląd. Po wyłączeniu dwie kamery klasy IV są pomijane, a ich tekstury zwalniane.
- Następny krok: dokończyć dostęp do przypisań w Boot, potem `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter DrivingLab_Reversing_ClassIVFollowsPreference`.

- Krok 4. Boot otwiera panel klawiatury i pada w Ustawienia → Sterowanie. Magazyn i katalog akcji wspólne z jazdą. Test Boot sprawdza otwarcie obu stron.
- Następny krok: `pwsh scripts/test.ps1 -Platform All -BuildTarget Win64 -Filter 'HudRedesign0283Tests;PadKeyboardInputTests;Boot_OpensKeyboardAndGamepadBindings;DrivingLab_Reversing_ClassIVFollowsPreference'` pod slotem heavy.

- Krok 5. Dopiski do ADR 0264 i 0340 oraz zielony EditMode (44/44). PlayMode w toku.
- Następny krok: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Tier High -Lighting clear -WideGlass off -Pc -BuildTarget Win64 -Width 1920 -Height 1080 -Cameras cab-view-b-fov70-hud -OutputDir artifacts/codex-settings-ui-s25/after/High-clear-off`, następnie wariant ON i overcast.

- Krok 6. Pierwszy PlayMode: 3/4. Boot i Low przeszły. W High asercja liczyła od zapisu w korutynie, przed następnym Update. Sprawdzanie zaczyna się teraz po zastosowaniu ustawienia przez bootstrap. Dodano kadry cofania i powrót z przypisań w Boot.
- Następny krok: `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter 'BootSceneTests;DrivingLab_Reversing_ClassIVFollowsPreference'` z `KAMION_SETTINGS_QA` wskazującym prywatny katalog dowodów.

- Krok 7. Win64 PlayMode 4/4. Low i High podczas cofania: 2 aktywne kamery klasy IV przy ON, zero renderów przez 24 klatki przy OFF. Obejrzano porównania High clear/overcast oraz kadry Boot i cofania.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 8. Budżety GIS 62/62 (67,48 s). Niezależny visual-critic: PASS. Raport i dowody w `artifacts/codex-settings-ui-s25/WYNIKI.md` oraz w katalogu artefaktów repo głównego.
- Następny krok lidera: `git diff 03db9575a..codex-settings-ui-s25`, potem próba Boot → przypisanie klawisza i pada → cofanie Low/High w playerze #11.

## codex-build11-preflight-s25
- Krok 1. Przeczytano reguły i sprawdzono stan `main` (`3d49d2bdd`) bez przełączania gałęzi. Bazowy parser PowerShell daje 0 błędów w 3 skryptach, a `-WhatIf` układa 34 przebiegi. Znaleziono ryzyko pomiaru starego EXE i błędny opis wariantu lusterek.
- Następny krok: `git diff -- artifacts/build11-s25 scripts/build-windows.ps1` po poprawkach procedury.
- Krok 2. Poprawiono wybór EXE, obsługę błędów slotu i pakowania, wznowienie oraz interpretację A/B lusterek. README opisuje fale 16–17 i 12 kroków odbioru. Parser 3/3, podgląd 34/40 przebiegów, 62 testy GIS zielone. W worktree brak zaimportowanych scen dla 54 regionów.
- Następny krok: `Get-Content artifacts/codex-build11-preflight-s25/WYNIKI.md` po zapisaniu raportu.
- Krok 3. Zapisano WYNIKI.md z listą 12 kroków odbioru i przeniesiono raport oraz cztery logi do głównego katalogu artefaktów. Potwierdzono zgodność kopii. Testy GIS: 62/62 w 73,88 s.
- Następny krok dla lidera po reimporcie: uv run --no-project python scripts/check-build-scenes.py --regions d67-full --require-tiles --require-high

## codex-review-day28-s25
- Krok 1. Przejrzano instrukcje i ADR-y zmienione w zakresie. Punkt przeglądu c028de959, main e4b886f7 różni się tylko HANDOVER.md.
- Następny krok: git diff '2df09cefd^1' c028de959 -- game/Assets/_Project scripts tools/worldgen
- Krok 2. Cztery bramki GIS: 62/62 PASS, 62,00 s, exit 0.
- Następny krok: git diff '2df09cefd^1' c028de959 -- scripts/build-windows.ps1 game/Assets/_Project tools/worldgen
- Krok 3. Przejrzano C#, generatory i skrypty fal. Odtworzono utratę B-16 z przecinkiem, błędne normalne dekoracji latarni i pominięcie starego raportu przez -Resume. Obejrzano archiwalne Tykocin High przed/po w obu pogodach.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_plant_grounding.py tests/gis/test_signs_wave14_codes.py
- Krok 4. Zestaw celowany GIS i nawigacji: 92/92 PASS, 66,26 s. Zapisano listę 49 scaleń i przypięto lokalizacje zgłoszeń do c028de959.
- Następny krok: git diff --check HEAD -- STATUS.md artifacts/codex-review-day28-s25
- Krok 5. Zapisano REVIEW.md i WYNIKI.md: 4 P2 oraz 2 P3. Dowody również w głównym katalogu artefaktów. Zakres zmian pozostaje raportowy.
- Następny krok (lider): git show codex-review-day28-s25:artifacts/codex-review-day28-s25/REVIEW.md

## codex-review-fix-scripts-s25

- Krok 1. Przeczytano zasady, ADR-y pomiaru, importu i luster oraz reprodukcje #1, #2 i #4. Baza `39b97b2be` ma kod i zasoby identyczne z `main@bdd841b51`. Różnica w porównaniu drzew dotyczy `HANDOVER.md`.
- Następny krok: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Tier High -Pc -Lighting clear -WideGlass off` pod slotem heavy, następnie poprawki i regresje.
- Krok 2. Wznowienie #11 i Summary weryfikują werdykt, tożsamość i argumenty. Fixture potwierdził 3 powtórki i 1 pominięcie poprawnie zapisanego FAIL. Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-17-s25/reimport-all.ps1 -WhatIf`.
- Krok 3. Reimport zapisuje hashe biblioteki, wejścia kafla i plików scen. Testy na fixture wykryły zmienione bajty przy tej samej dacie oraz odtworzyły publikację Instances.asset. WhatIf rozdzielił 54 kafle. Następny krok: `Game.Editor.Setup.TruckAssetBuilder.BuildBatch` w Win64 pod slotem heavy, potem bazowy visual QA i testy.
- Krok 4. Sprawdzono też świeżość biblioteki w workerze i dodano dane regionu do hasha wejścia. Bazowy EditMode Win64 przed wygenerowaniem TRAKT: 1608/1758, 0 błędów, 150 pominiętych. Następny krok: `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase baseline`.
- Krok 5. Summary odświeża raport także po usunięciu katalogu runs. Fixture: 34/34 pozycji MISSING_REPORT. Następny krok: `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase baseline` po zwolnieniu Unity.
- Krok 6. Próba bez prefabu TRAKT: EditMode 1608 PASS / 150 pominiętych, PlayMode 185 PASS / 29 błędów / 18 pominiętych. Próba potwierdziła brak pojazdu w scenie i potrzebę wygenerowania prefabu. Następny krok: `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase baseline`.
- Krok 7. TRAKT wygenerowany przez TruckAssetBuilder. Visual QA przed zmianą: 16 PNG, w trybie off dwa dolne szkła fizyczne pokazują obraz w kadrach bez HUD. Bazowy pełny EditMode: 1636 PASS / 122 pominięte / 0 niepowodzeń. Następny krok: po PlayMode zmienić VisualQaRunner i uruchomić `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase fixed`.
- Krok 8. Pełny bazowy PlayMode Win64: 215 PASS / 17 pominiętych / 0 niepowodzeń. VisualQaRunner stosuje preferencję klasy IV do kamer z HUD i bez HUD, a log pokazuje aktywne rendery i tekstury. Następny krok: `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase fixed`.
- Krok 9. Obejrzano zestawienia High PC dla clear i overcast. W 8 kadrach off: 0 renderów i 0 tekstur klasy IV. W 8 kadrach on: po 2 rendery i 2 tekstury. Następny krok: odebrać XML EditMode i PlayMode oraz log z czterech testów GIS po zakończeniu `pwsh artifacts/codex-review-fix-scripts-s25/validate.ps1 -Phase fixed`.
- Krok 10. Walidacja przed i po: EditMode 1636/1758 PASS, PlayMode 215/232 PASS, 0 niepowodzeń i 0 błędów kompilacji C# lub shaderów gry. Bramy GIS 62/62 PASS. Dowody i raport w `artifacts/codex-review-fix-scripts-s25/`. Następny krok lidera: `git merge --no-ff codex-review-fix-scripts-s25`.

## codex-odbl-offer-s25

- Krok 1. Prześledzono B1, strażnika `--release` oraz źródła KNAV i KRTG. W katalogu Nav jest 108 plików `.bytes`. Zakazy skrętu wchodzą do KRTG, a dane przejazdów między kaflami są w osobnych zasobach JSON. KNAV zawiera również dane BDOT10k (R-P1-1).
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_export_odbl_derivative.py` po dodaniu eksportera i testu.

- Krok 2. Dodano deterministyczny ZIP z oryginalnymi bajtami zasobów, manifestem SHA-256, opisem formatów i oficjalnym tekstem ODbL. Testy eksportera: 5/5 PASS, w tym powtórzenie po zmianie mtime i zachowanie starego ZIP po błędzie.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts/export-odbl-derivative.py --output artifacts/codex-odbl-offer-s25/kamion-nav-local.zip` i cztery bramki GIS.

- Krok 3. Pakiet z bieżącego Assets: 54 KNAV, 54 KRTG i 4 JSON, ZIP 5 607 056 B. Dwa eksporty dały ten sam SHA-256. Testy dystrybucji i cztery bramki GIS: 116/116 PASS. Dwa kafle odtworzyły KRTG i zakazy skrętu, oba KNAV różnią się od zasobów wejściowych.
- Następny krok: `Get-Content artifacts/codex-odbl-offer-s25/WYNIKI.md` po opracowaniu wariantów i zapisaniu wyników.

- Krok 4. WYNIKI.md: trzy warianty oferty (A osobny ZIP do pobrania, B ZIP w paczce, C metoda odtworzenia) z prostym podsumowaniem; dowody skopiowane do `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbl-offer-s25\`. Nic nie opublikowano, `attributions.txt` bez zmian (czeka na wybór wariantu).
- Następny krok (lider): `Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbl-offer-s25\WYNIKI.md` i decyzja właściciela A/B/C.


## codex-bdot-split-s25

- Krok 1. Prześledzono pochodzenie KNAV, podstawę udostępniania BDOT10k i ODbL §4.4(d)/§4.6. Szerokość BDOT10k w rekordzie drogi oraz zależna od układu pasów trasa startowa wymagają zachowania w ofercie tej samej bazy. Samodzielne obrysy BDOT10k można wydzielić.
- Następny krok po zmianie formatu: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_export_odbl_derivative.py tests/gis/test_effective_graph_readers.py`.

- Krok 2. KNAV v2 zapisuje źródło dróg, obrysów i sekcji trasy. Czytnik obsługuje v1 i v2. Eksport usuwa obrysy BDOT10k i zapisuje atrybucje, statystyki oraz SHA-256. Testy Pythona 29/29 PASS. Testy EditMode zapisane jako UNVERIFIED.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist tests/gis/test_effective_graph_readers.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Python 140/140 PASS, w tym cztery bramki GIS. Dwie próbki zachowały bajty danych gry po usunięciu znaczników v2. Z eksportu wydzielono 1 433 samodzielne obrysy BDOT10k. Dodano ADR i raport w artifacts/codex-bdot-split-s25.
- Następny krok lidera po integracji i zajęciu slotu heavy: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.NavMapSourceTests`, potem visual QA i eksport z Assets wydania.

## codex-critic-w16-s25
- Krok 1. Przeczytano zasady i kontekst ADR. Zidentyfikowano 12 par High, 6 kamer, 5 kafli i 2 pogody. Zapisano po 1 planszy SBS PNG na parę (960 × 270).
- Następny krok: `Get-ChildItem artifacts/codex-critic-w16-s25/sbs -Recurse -Filter *.png` i przegląd wszystkich plansz.
- Krok 2. Obejrzano 12 z 12 plansz oraz 18 wycinków. W obu pogodach potwierdzono regresję przy płocie w Mońkach i zmianę styku ścieżki z gruntem na S8. Zweryfikowano rozmiary PNG i log czterech bramek budżetowych fali (62/62).
- Następny krok: `Get-ChildItem artifacts/codex-critic-w16-s25/detale -Filter *.png` i zapis werdyktów oraz linków w CRITIC.md.
- Krok 3. Zapisano CRITIC.md i WYNIKI.md. Werdykt FAIL (10 PASS, 2 FAIL), P1 Mońki, P2 S8, P3 DW671. Raport odnotowuje 7 niepowodzeń z pełnego przebiegu GIS fali.
- Następny krok: `Get-ChildItem artifacts/codex-critic-w16-s25 -File -Recurse` i publikacja zweryfikowanych raportów oraz PNG w nadrzędnym katalogu dowodów.
- Krok 4. Opublikowano 32 pliki w C:/Users/matma/Documents/Claude/kamion/artifacts/codex-critic-w16-s25/ i potwierdzono zgodność SHA-256 kopii oraz dostępność wszystkich odnośników w raportach.
- Następny krok dla lidera: `Invoke-Item 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-critic-w16-s25/detale/monki-ogrodzenie-overcast.png'` przed diagnozą P1 i ponownym odbiorem.

## codex-w16-p1-monki-s25
- Krok 1. Przeczytano zasady, ADR 0005, 0353 i 0110 oraz raport fali 16. Zabezpieczono osiem kadrów High PC fali 16. Sprawdzono prywatne ścieżki wyjścia dla monki-e.
- Następny krok: `git diff 78c04571d bcf0856a1 -- tools/worldgen/streetscape tools/worldgen/roads` i pomiar geometrii w miejscu próbki RGB.
- Krok 2. Próbka trafiła w skarpę jasnego `plot_lawn`, którą naprawa orientacji 4fcd971b9 zwróciła na zewnątrz. Pionowa ścianka trawnika domyka szew bez zajmowania pobocza. Test w obu orientacjach wykazał 0,45 m wysięgu przed poprawką i 0 po niej.
- Następny krok po zajęciu slotu heavy: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u tools/worldgen/roads/build_world.py --region monki-e --no-route-graph`.
- Krok 3. Audyt GLB wykrył odsłoniętą skarpę poza wielokątem trawnika wzdłuż ogrodzeń na 27/27 kafli fali 16 oraz 20/27 fali 15. Na S8 próbki obrzeża wskazują 0,20–0,41 m nad siatką gruntu i lokalny prześwit do 0,084 m w modelu 1 m. P2 opisane bez przebudowy.
- Następny krok po prywatnym buildzie: `pwsh scripts/import-region.ps1 -Region monki-e -BuildTarget Win64 -Tiers High -MaterialTier High` pod slotem heavy z shimem wgpy z fali 16.
- Krok 4. Prywatny generator ukończył monki-e w 1663,5 s. Powstały 64 chunki, 703 MiB High i 309 MiB Low. Hash kontrolny GLB jest zgodny z manifestem, a kamera route-s0146 ma te same parametry.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 5. Cztery bramki GIS po prywatnej przebudowie przeszły 62/62 w 86,40 s.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-w16-p1-monki-s25/import-i-visual-qa.ps1`.
- Krok 6. Import Win64 High i dwa rendery 1920×1080 PASS. Obejrzano kadry i zbliżenia. Klin zniknął. RGB clear (153,162,105) → (82,91,59), overcast (106,116,64) → (50,58,33). Przywrócono uboczne zmiany plików śledzonych.
- Następny krok: `Invoke-Item 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-w16-p1-monki-s25/WYNIKI.md'`. Po odbiorze lidera lista kafli do regeneracji jest w `kafle-do-przebudowy.csv`.

## codex-wave18-prep-s25

- Krok 1. Przeczytano reguły, ADR 0005, 0010–0012, 0049, 0110, 0174, 0261, 0292–0293, 0320, 0353 i 0356 oraz P2 z `main:REVIEW.md`. Poprawka generatora 88672fa4f jest w bazie gałęzi. Kolejka ma 47 kafli, w tym 18 priorytetowych, i inwentarz 54 kafli do reimportu.
- Następny krok po adaptacji skryptów: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/prepare.ps1 -WhatIf`.
- Krok 2. Dodano prepare, pięć łańcuchów w dwóch turach, KNAV v2 po eksporcie trasy, wznowienia, final i reimport 54 kafli. Publikacja przenosi zbędne pliki wraz z .meta poza Assets i sprawdza pełny zestaw ścieżek i bajtów. Wszystkie osiem wywołań -WhatIf wróciło z kodem 0.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Bramki GIS 62/62. Próba publikacji 13 → 11 plików zachowała stare .meta, wykryła zmienione bajty przy tym samym mtime i potwierdziła zgodność po powtórce. Próbka Tykocina ma 1271 → 1280 punktów, wszystkie współrzędne wyjścia KNAV v2 odpowiadają bieżącej trasie. Dry-run tur pokazał 18 + 29 kafli.
- Następny krok po zapisaniu instrukcji i raportu: `Get-Content artifacts/codex-wave18-prep-s25/WYNIKI.md`.
- Krok 4. Zapisano README z dwiema turami i kryteriami odbioru oraz WYNIKI.md. Skopiowano 5 plików dowodowych do wspólnego katalogu zadania i potwierdzono zgodność SHA-256. Unity i renderowanie po regeneracji pozostają UNVERIFIED.
- Następny krok lidera po integracji: `pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-18-s25 -Base main`.

## codex-monument-notice-s25
- Krok 1. Przeczytano zasady i ADR 0010–0012, 0022, 0261, 0320. Importer tworzy materiały z manifestu; wśród 338 definicji streetscape tylko monument_notice brakuje w manifeście Tykocina. Skan 128 GLB wykrył użycie tego ID w jednym wariancie oraz 63 rozbieżności SHA względem manifestu.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/streetscape/export_unity_materials.py` po dodaniu eksportera i obsługi brakujących definicji.
- Krok 2. Eksporter zapisał 338 definicji. RegionImporter tworzy materiał z katalogu tylko przy odwołaniu do ID spoza manifestu. Test zgodności GIS 1/1 PASS. Zachowano cztery archiwalne kadry High oraz wpis o awarii fali 18.
- Następny krok pod slotem heavy i z shimem wgpy: `pwsh scripts/import-region.ps1 -Region tykocin -BuildTarget Win64 -Tiers Low,High -MaterialTier High`.
- Krok 3. GIS 63/63 w 56,08 s. Import Win64 Low+High zakończył się IMPORT_RESULT: OK (64 chunki, 390 materiałów). Log potwierdza uzupełnienie monument_notice. Dane wejściowe zgłosiły 63 rozbieżności SHA; przywrócono uboczne zmiany generatora i Unity.
- Następny krok pod slotem heavy: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter 'EdgeClosureImportTests|TreeImpostorImportTests|WorldPbrTintTests|FurnitureSignTests|FurniturePlinthTests'`, potem visual-qa High clear i overcast dla World_tykocin_High.
- Krok 4. EditMode Win64 47/47. Visual QA High 4/4 PNG 1920×1080, clear i overcast, przegląd własny i visual-critic PASS w zakresie importu. Tablice renderują się w obu pogodach. Kadry przed pochodzą z archiwum fali 17.
- Następny krok dla lidera po integracji: `pwsh scripts/import-region.ps1 -Region tykocin -BuildTarget Win64 -Tiers Low,High -MaterialTier High` z manifestem odpowiadającym GLB i po uzyskaniu slotu heavy.
- 2026-11-29T19:53:45 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:03:19 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:10:33 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:21:17 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:25:58 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:33:55 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:41:57 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:49:06 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T20:56:09 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:01:56 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:07:01 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:11:59 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:14:41 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:17:25 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:22:53 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:28:23 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:33:32 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-29T21:38:42 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T01:16:15 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T01:25:40 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T01:57:36 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T02:03:30 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T02:31:15 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T02:37:47 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T02:53:22 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:00:48 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:09:13 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:15:12 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:23:12 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:30:29 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:36:14 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:41:33 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:47:06 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:53:23 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T03:59:23 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:05:17 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:11:31 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:17:30 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:23:44 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:29:45 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:35:51 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:42:03 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:50:45 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T04:57:02 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T05:03:14 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T05:09:21 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- 2026-11-30T05:15:23 regen-wave-18-s25 — kafle gotowe (1). Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1`
- codex-w18-gis2-s25 — przeczytano reguły i ADR 0033, 0089, 0188, 0221. Odczyt logu fali 18 potwierdził obie awarie oraz wspólny junction GLB.
  Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_car_map_fields.py tests/gis/test_terrain_walls.py --tb=short`
- codex-w18-gis2-s25 — mapy aut: 230 z 524288 pikseli osiąga sufit chropowatości. Test z odtworzeniem i obcięciem filmu przechodzi (1/1, błąd maks. 1,19e-7). Pliki źródłowe fali 18 i jej pierwszego rodzica są identyczne w tym zakresie.
  Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-w18-gis2-s25/glb-probe.py`
- codex-w18-gis2-s25 — obejrzano przekroje High GLB dla czterech odcinków DDR w C i archiwalne High clear/overcast fali 18. Przekroje mają 0,713–2,161 m rozpiętości pionowej trójkątów oraz 39,4–59,7° nachylenia. Zmiana wymaga ograniczenia trawiastej skarpy i jawnej podpory przy braku miejsca.
  Następny krok: `code tools/worldgen/streetscape/paved.py tests/gis/test_pavements_0237.py`
- codex-w18-gis2-s25 — ograniczono skarpy DDR do progu ADR (36,87°) i 1,0 m rozpiętości pionowej trójkąta, z licem oporowym przy przekroczeniu. Dołożono odrębny licznik QA i regresję. Testy nawierzchni 42/42.
  Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- codex-w18-gis2-s25 — pierwsza próba bramek 61/62. Specyfikacja wiaduktu z fali 18 ma nowy SHA, z którego generator fali zbudował GLB, ale commit fali nie zawierał aktualnego zasobu w art-source. Odtworzenie zasobu w tym worktree umożliwi pełną weryfikację bramek.
  Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_viaduct.py -- --spec Data/Regions/bialystok-industrial-c/generated/landmarks/viaduct_biezenstwa.spec.json`
- codex-w18-gis2-s25 — Blender odtworzył wiadukt z podpisaną specyfikacją fali 18. GLB jest bajtowo identyczny z istniejącym, LOD 11952 / 5100 / 1568, oba SHA zgodne z QA. Zmieniono wyłącznie wygenerowane metadane wiaduktu w art-source.
  Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- codex-w18-gis2-s25 — bramki 62/62, testy celowane 44 PASS i 1 FAIL dla nieprzebudowanego raportu C. Zapisano raport, PNG, pomiary i listę 21 kafli w katalogu zadania.
  Następny krok lidera po integracji i zajęciu slotu heavy: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-industrial-c`
- codex-critic-w18-s25 — odczytano reguły i ADR 0005. Przygotowano 18 plansz SBS dla 6 kafli i 9 kamer.
  Następny krok: `Get-ChildItem artifacts/codex-critic-w18-s25/sbs -Recurse -Filter *.png`
- codex-critic-w18-s25 — obejrzano 18 par i 20 wycinków. Potwierdzono zgodność definicji kamer w 6/6 kafli. Klin Mońki i jaskrawość berberysu znikły. Przy S8 pozostała trawiasta krawędź, w C wysokie lico widoczne w obu fazach.
  Następny krok: `Get-Content artifacts/codex-critic-w18-s25/budgets.log`
- codex-critic-w18-s25 — PASS wizualny 18/18. S8 częściowo zamknięte (P2), klin i jaskrawość berberysu zamknięte. Budżety archiwalne 62/62, powtórka 61 PASS / 1 FAIL od starych metadanych wiaduktu. Raport, 18 SBS i 22 pary wycinków opublikowano w katalogu dowodowym.
  Następny krok lidera po integracji metadanych wiaduktu: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- codex-review-morning-fix-s25 — odtworzono rozjazd z 7dcba2cd9: zmiana niwelety o 1 mm trafiła do spec, commit fali pominął meta. Włączono parę GLB/meta do commitu, ustalono LF, testy wiaduktu 8/8. Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/test-reimport-worktrees.ps1`
- codex-review-morning-fix-s25 — stopa lica DDR uwzględnia siatkę i przekątne terenu Fine, bez dodatkowych trójkątów. Testy nawierzchni 45/45. Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/test-reimport-worktrees.ps1`
- codex-review-morning-fix-s25 — obie bramki startu reimportu rozpoznają pasujące checkouty przed naliczeniem miejsca; fixture 66 → 46 GiB przy wznowieniu i osobny staging. Następny krok: `pwsh -NoProfile -File artifacts/regen-wave-18-s25/test-reimport-worktrees.ps1`
- codex-review-morning-fix-s25 — bramka publikacji wymaga miejsca dla pełnego zestawu, kontrola jest powtarzana przed każdym zapisem; fixture odrzuca 41 GiB przy koszcie 2 GiB i progu 42 GiB. Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_pavements_0237.py tests/gis/test_terrain_walls.py tests/gis/test_car_map_fields.py`
- codex-review-morning-fix-s25 — utrwalono repro starej bramki, obejrzano 4 archiwalne PNG High i przekrój DDR. Dodano sprawdzenie obu przekątnych siatki, testy nawierzchni 47/47. Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_pavements_0237.py tests/gis/test_terrain_walls.py tests/gis/test_car_map_fields.py`
- codex-review-morning-fix-s25 — preflight świeżego reimportu odkłada hashowanie wspólnych wejść seed do chwili przygotowania stagingu. Parser PowerShell i 27 sprawdzeń fixture przeszły. Następny krok: `Get-Content artifacts/codex-review-morning-fix-s25/pytest-gis.txt`
- codex-review-morning-fix-s25 — bramki 63/63, szeroki GIS 112 PASS i 1 FAIL ze starego QA terenu C, PowerShell 27/27. Raport i 14 dowodów w centralnym katalogu artefaktów. Następny krok lidera po zakończeniu builda #11: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-review-morning-fix-s25/WYNIKI.md`

- codex-etap1-plan-s25 — przegląd źródeł potwierdził 4 nowe komórki DW669 i zgodność 10 komórek S8/DW671 z ADR 0288. Bieżące okno OSM zaczyna się na 22,60°E. W rejestrze S8 istnieją już definicje i punkty tras.
  Następny krok: `Compare-Object (Get-Content Data/Regions/s8-05/route_endpoints.json) (Get-Content Data/Regions/s8-06/route_endpoints.json)`

- codex-etap1-plan-s25 — dodano 14 planowanych region.yaml, 4 trasy DW669 i osobną listę d67-etap1. Eksporter grafu pomija definicje przed pomiarem kotwicy i wygenerowaniem produktów.
  Następny krok: `Get-ChildItem Data/raw/gugik -Recurse -File -Filter *.asc`

- codex-etap1-plan-s25 — dopasowano trasy DW669 do kierunkowości PBF. Spisano 18 przełączeń między kaflami i kolejkę 14 pozycji. W lokalnym cache brakuje 21 godeł NMT, 23 ortofoto i paczek 2013 dla far_field siedmiu kafli.
  Następny krok: `Import-Csv Data/Plans/d67-etap1/arkusze.csv | Where-Object status -eq DO_POZYSKANIA`

- codex-etap1-plan-s25 — zapisano plan VQA i specyfikację zlecenia kończącego się przed mostem. Szybka walidacja i cztery bramki GIS 87/87. Graf streamingu i katalog przeszły kontrolę zgodności.
  Następny krok: `Get-Content Data/Plans/d67-etap1/PLAN.md`

- codex-etap1-plan-s25 — opublikowano WYNIKI.md i 13 plików dowodowych w centralnych artifacts; kopie sprawdzono skrótami SHA-256. Obejrzano PNG mapy planu. Odbiór High clear/overcast czeka na sceny po zakończeniu pomiarów #11.
  Następny krok lidera: `Import-Csv Data/Plans/d67-etap1/arkusze.csv | Where-Object status -eq DO_POZYSKANIA`

## codex-audio-regen-s25 — diagnoza
Log build-win-20261130-112514 potwierdza ImportIfNeeded i kopię 209 WAV w kroku Build. Diff HEAD pokazuje 33 WAV i zmianę licznika 69 → 87.
Następny krok: git diff -- game/Assets/_Project/Editor/Audio/VehicleAudioImporter.cs.

Build Windows i Android pobierają śledzoną bibliotekę z AssetDatabase. Brak biblioteki przerywa build. Jawny import autorski pozostaje dostępny.
Następny krok: & ../../../scripts/cli-jobs/wgpy.cmd -m pytest -q tests/dist/test_vehicle_audio_build.py

Regresja sprawdza obie metody wykonujące build; 65 testów przeszło, w tym cztery pliki budżetowe. 15 cofnięć masteringu i 18 różnic zapisu PCM potwierdzono SHA-256.
Następny krok: Get-Content artifacts/codex-audio-regen-s25/WYNIKI.md

Utrwalono serializację Unity dla 8 .wav.meta zaimportowanych w TruckBuild. git diff --ignore-space-at-eol potwierdza brak zmian ustawień i GUID.
Następny krok: git diff HEAD^ HEAD --ignore-space-at-eol -- '*.wav.meta'

Raport, patch i dowody są w artifacts/codex-audio-regen-s25 (kopia w głównym katalogu dowodów). Budżety i regresja: 65 passed.
Następny krok lidera: Get-Content ../../../artifacts/codex-audio-regen-s25/WYNIKI.md

DW678 etap 2: sprawdzono pomiary syntezy i definicje etapu 1. Wariant kończy się w komórce (-10,-7); początek współdzieli dw669-wiadukt.
Następny krok: Get-Content artifacts/codex-road-synthesis-s25/pomiary.py
DW678: zapisano 13 definicji, punkty osi, 14 szwów, kolejkę i zestaw scen. Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap2.py
DW678: sprawdzono tagi HGV w lokalnym PBF, 11 wpisów dla 9 obiektów; zapisano plan i test definicji. Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap2.py tests/gis/test_d67_etap1.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
DW678: odtworzenie generatora sprawdzone; testy etapu 1 i 2 oraz cztery moduły budżetowe: 93 passed. Raport i log w artifacts/codex-etap2-plan-s25/. Następny krok lidera: git diff 7f70d7e72...codex-etap2-plan-s25 --stat

GUGiK etap 1: C: 231,78 GiB wolne, potwierdzono junction gugik i zakres 21 NMT, 23 ORTO oraz 3 paczki 2013. Następny krok: `Get-Content Data/Plans/d67-etap1/queue.csv`.

Skorowidz WFS potwierdził 44 arkusze. HEAD 47 plików: 1 807 413 014 B; C: 248 796 581 888 B wolnych przed transferem. Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-gugik-etap1-s25/pokrycie.py`.

Pozyskano i zweryfikowano SHA-256 47 plików i CRC trzech ZIP. Wszystkie 14 bboxów osiąga 100% pokrycia NMT i ORTO. Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap1.py`.

Test etapu 1: 17/17; cztery zestawy budżetowe: 63/63. Dowody: artifacts/codex-gugik-etap1-s25/WYNIKI.md. Następny krok lidera: `git diff --stat codex-gugik-etap1-s25~3 codex-gugik-etap1-s25` i kontrola NoData oraz szwów NMT.
P1: 58 kafli, uzupełniono 44 opisy na podstawie tytułów regionów. Dodano asercje etapów 2–4. Następny krok: Get-Content game/Assets/_Project/Editor/Audio/VehicleAudioImporter.cs
P2: jawny import zgłasza wyjątek przy braku manifestu i porównuje SHA-256 WAV. Skrypt placu wymaga wyniku OK. Następny krok: Get-Content tools/worldgen/regions.py -Tail 50
P3: --derive liczy granice z punktów autorskich; sprawdzono 58 regionów. Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py
P3: dodano test diagnostyki --derive dla DK65. Następny krok: Get-Content artifacts/codex-route-points-s25/pytest.txt -Tail 5
Weryfikacja: 109 testów + 1 dodatkowy test --derive zaliczone; dowody i WYNIKI.md w artifacts/codex-route-points-s25. Następny krok lidera: git show 559773193

GUGiK etap 4: przed pobraniem brakuje 14 godeł NMT i 14 ORTO. Wszystkie paczki powiatowe oznaczone lokalnie. Następny krok: wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/codex-gugik-etap4-s25/pozyskaj.py

GUGiK etap 4: HEAD potwierdził 28 plików, 1 102 825 295 B. Dodano asercje odbioru danych do testu etapu. Cztery zestawy budżetowe: 63 passed. Po pobraniu: wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/codex-gugik-etap4-s25/weryfikuj.py

Pobrano 28 arkuszy, potwierdzono sumy SHA-256 i CRC sześciu dotychczasowych ZIP. Następny krok: wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/codex-gugik-etap4-s25/pokrycie.py

GUGiK etap 4 zakończony: 64/64 wiersze arkuszy lokalne, 8/8 bbox z pełnym pokryciem obu produktów, 39/39 wpisów paczek ze sprawdzonym CRC. Test etapu: 11 passed. Dla lidera: git diff ea063910b^..codex-gugik-etap4-s25 --stat

Fala 19/20: odczytano przegląd i kontrakty danych. Potwierdzono wybór ostatniego manifestu ORTO oraz pominięcie braków R16.
Następny krok: Get-Content Data/Plans/d67-etap1/arkusze.csv

Dodano przypięty wykaz arkuszy, walidację SHA i indeksów dla obu fal, kontrolę próbek z marginesem 32 m oraz bramkę szwów.
Następny krok: Get-Content scripts/import-region.ps1

Derive korzysta z eksportowanej polilinii. Import przekazuje CityBudget i mierzy kamery całej sceny po ich utworzeniu. Cztery zestawy budżetowe: 63 passed.
Następny krok: pwsh artifacts/regen-wave-19-s25/chain.ps1 -WhatIf

Fixture pełnego planu: 0→14 indeksów, uszkodzony SHA i indeks odrzucone. Krywlanom derive zwrócił szerokość 438,2 m. Wszystkie 8 podglądów -WhatIf zakończonych kodem 0.
Następny krok: pwsh artifacts/regen-wave-20-s25/final.ps1 -WhatIf

Odbiór fixture i obu planów: 36 passed. Zapisano WYNIKI.md, dowody i instrukcję redo C.
Następny krok lidera po integracji: pwsh artifacts/regen-wave-19-s25/chain.ps1 -WhatIf

Etap 5 DK8: zdefiniowano 17 kafli do rozjazdu DW671. Dalej: wgpy.cmd -B artifacts/codex-etap5-plan-s25/arkusze.py

Etap 5 DK8: sprawdzono 33 godła na produkt, sumy sześciu plików i granice DK65. Dalej: wgpy.cmd -m pytest -q tests/gis/test_d67_etap5.py

Etap 5 zakończony: 43 wpisy HGV, 84 testy zielone, raport artifacts/codex-etap5-plan-s25/WYNIKI.md. Dalej (lider): Import-Csv Data/Plans/d67-etap5/arkusze.csv | Where-Object status -eq DO_POZYSKANIA
Fala 21: przypięto 88 arkuszy NMT/ORTO według planu i manifestów. Następnie: pwsh artifacts/regen-wave-21-s25/prepare.ps1 -WhatIf.
Fala 21: pakiet prepare/chain/reimport/final, kontrola kolejki i szwów oraz instrukcja lidera. Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/wave_inputs.py Data/Plans/d67-etap3 --write.
Fala 21: zapisano i sprawdzono 69 indeksów regionalnych, Assert-Inputs i cztery podglądy przeszły. Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap3.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
Fala 21: 67 testów zaliczonych, final kontroluje również korytarze obu poprzednich etapów. Dowody i WYNIKI.md w artifacts/codex-wave21-prep-s25. Lider: git diff 46079b1b8^..codex-wave21-prep-s25.

NMT S25: w cache i manifestach dla N-34-107-C-a-2-3 jest wyłącznie ASC 2022 (76753_1291790). Derived w tym worktree jest katalogiem prywatnym.
Następny krok: git diff -- tools/worldgen/terrain.py tests/gis/test_wave_offline.py

Pojedynczy brak w jezdni dostaje IDW z 8 oryginalnych sąsiadów. Test obejmuje również pary stykające się bokiem i narożnikiem.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave_offline.py

Prywatny build_region Bacieczek z ortofoto: exit 0, 732 węzły, 833 krawędzie, 1112 budynków. Dowód w artifacts/codex-nmt-gaps2-s25/build.log.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave_offline.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Testy syntetyczne i cztery zestawy budżetowe: 74/74. Audyt stosuje repair_nmt do maski pokrycia z oryginalnego audit.py i sprawdza obrys dróg.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-nmt-gaps2-s25/audit.py

Audyt bramki NMT 55/58 → 57/58. Pozostaje dk65-grajewo-01 (składowa na krawędzi). Dowody i WYNIKI.md skopiowane do artifacts/codex-nmt-gaps2-s25 w repo głównym.
Następny krok lidera po przeglądzie: git cherry-pick 3ea95a864

Grajewo NMT: bazowy audyt 368 luk, 68 składowych, maks. 9. Plan łączy roczniki 2022 i 2025. NASTĘPNY KROK: `rg 'N-34-94-D' Data/Plans/d67-etap3/cache.csv`.

Grajewo: oba rastry 2022 mają NoData w punkcie kontrolnym. Pobrano dwa ASC 2025 z WFS GUGiK i zapisano SHA w manifeście. NASTĘPNY KROK: wgpy.cmd tools/worldgen/wave_inputs.py Data/Plans/d67-etap3 --write

Grajewo: weryfikacja wave_inputs SHA/rozmiaru i regeneracja indeksów etapu zakończone. Maska kafla z marginesem ma 0 luk. NASTĘPNY KROK: wgpy.cmd artifacts/codex-grajewo-nmt-s25/audit.py

Grajewo: prywatny build_region --offline-index exit 0 (78 węzłów, 75 krawędzi, 236 budynków); testy budżetowe 63 PASS. NASTĘPNY KROK: Import-Csv artifacts/codex-grajewo-nmt-s25/audit.csv | Where-Object stage -eq 3 | Group-Object after

Grajewo: pełny audyt etap 3 = 23/23 PASS, dowody i oba ASC w artifacts/codex-grajewo-nmt-s25 repozytorium głównego. NASTĘPNY KROK lidera: Get-Content artifacts/codex-grajewo-nmt-s25/WYNIKI.md

Zakazy etapów 1–6: 0 → 96 plików z bbox region.yaml i lokalnego PBF. Następny krok: Get-Content artifacts/regen-wave-19-s25/final.ps1

Fale 19–22 sprawdzają wejście przed buildem i odbudowują KRTG w final również dla kafli .done. Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_stage_turn_restrictions.py

Zakazy etapów: 174 wpisy, 170 unikalnych ID; 165 testów PASS. Następny krok lidera po integracji w ukończonej fali 19: pwsh artifacts/regen-wave-19-s25/final.ps1

Etap 5 GUGiK: stan wejściowy to 2/33 godła lokalne na produkt i brak trzech paczek dla 2011. Przeniesiono procedurę etapu 3 i zakres audytu na etap 5.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-gugik-etap5-s25/pozyskaj.py

GUGiK etap 5: skorowidz i HEAD potwierdzają 65 plików (2 561 624 614 B), w tym 31 brakujących NMT z 2025. Cztery zestawy budżetowe: 63 PASS.
Następny krok po transferze: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-gugik-etap5-s25/rejestry.py

GUGiK etap 5: pobrano 65/65 plików i zapisano sześć manifestów. Przy wznowieniu skrypt uwzględnia częściowe pliki i sprawdza zapas przed kolejnym pobraniem.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-gugik-etap5-s25/rejestry.py

GUGiK etap 5: rejestry po weryfikacji SHA-256 i CRC. Cache wiąże 33 NMT i 33 ORTO z plikami, lokalne 140/140 wpisów arkuszy i 120/120 wpisów paczek.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-gugik-etap5-s25/audit.py

GUGiK etap 5: audyt 17/17 bez luk przed naprawą; 21 testów etapu i 63 budżetowe PASS. Raport i dowody w artifacts/codex-gugik-etap5-s25.
Następny krok lidera: git diff --stat d15187556^..codex-gugik-etap5-s25

Poranny przegląd S25: dodano reprodukcje oferty ODbL, via między jezdniami i wejścia PBF. Dowód w przed.txt.
Następnie: rg -n 'OpenStreetMap section' scripts/package-windows.py

P1: oferta wymaga widocznej nazwy ZIP w sekcji OSM i w notices. Regresja komentarza przeszła.
Następnie: Get-Content tools/worldgen/navgraph/build_stage_restrictions.py

P2 PBF: SHA i obecność relacji sprawdzane przed przetwarzaniem kafli. Utrata wszystkich zakazów kafla zatrzymuje zapis całej kolejki.
Następnie: rg -n 'def control_route_path' tools/worldgen/roads/build_world.py

P2 trasa: via przypisywane do geometrii skierowanej krawędzi. Test obejmuje również odwróconą kolejność via na jednokierunkowej drodze.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist tests/gis/test_route_connectivity.py tests/gis/test_route_corridor.py tests/gis/test_route_links_s23.py tests/gis/test_stage_turn_restrictions.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Porównanie 53 grafów ujawniło objazdy po zaokrągleniu via o milimetry. Zachowano przypisanie do węzła w granicach 1 cm. Porównanie sekwencji w trasy.txt.
Następnie: Get-Content artifacts/codex-review-dawn-fix-s25/po.txt -Tail 10

Wynik końcowy: 261 + 19 testów zaliczonych, 4/4 reprodukcje po poprawkach, 53/53 tras z identyczną sekwencją węzłów. Raport i dowody w artifacts/codex-review-dawn-fix-s25.
Następny krok lidera: git diff main...codex-review-dawn-fix-s25

Rozpoznano plany etapów 2–6 i wzorzec odbioru z etapu 1. Brak wygenerowanych scen świata w tym worktree.
Następny krok: Get-Content Data/Plans/d67-etap*/szwy.csv

Dodano 10 propozycji z punktami OSM, szwami planistycznymi i niezależną bramką scen każdego etapu. Budżety GIS: 63 passed.
Następny krok: pwsh scripts/test.ps1 -BuildTarget Win64

Dodano testy bramek pięciu etapów i limitów nacisku na oś 10 i 11,5 t.
Następny krok: pwsh scripts/test.ps1 -BuildTarget Win64 -Filter StrictCargoChecksAxleLoadOnPickupEdge -Platform EditMode

Win64: EditMode 14/14, PlayMode 15/15, GIS 63/63. Raport i dowody skopiowane do artifacts/codex-jobs-etap26-s25. Brak scen dla wizualnego odbioru korytarzy.
Następny krok lidera: Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-jobs-etap26-s25/WYNIKI.md

### codex-hillramp-s25
Rozpoznano źródło ostrzeżenia BuildPlayer: generator używa jednej siatki HillRamp do renderowania i fizyki. Istniejący test podjazdu 6% dotyczy innej rampy.
Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras lab-hill -Tier High -Pc -Lighting clear -BuildTarget Win64 -OutputDir artifacts/codex-hillramp-s25/przed/clear

Dodano osobną siatkę kolizji z przekrojami co 25 m i test 40 t obejmujący przejazd obu pojazdów przez środkowy szew. Pierwsze visual-QA zatrzymało się na danych pojazdu, drugi przebieg zbiegł się ze zmianą kodu.
Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras lab-hill -Tier High -Pc -Lighting clear -BuildTarget Win64

Poprawiono nazwy pól współrzędnych Vec3 użytych przez nowy test po diagnostyce kompilatora Unity.
Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras lab-hill -Tier High -Pc -Lighting clear -BuildTarget Win64

Unity wygenerował HillRampCollider.asset i przypisał go do Ramp_7pct. Pomiar siatek: 8 → 192 trójkąty oraz 601,588 → 48,877 m. Render High przed zmianą zapisany dla clear i overcast.
Następny krok: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter HillRamp_40t_KeepsWheelContactAcrossColliderStrips

Visual-QA zapisano przed i po dla obu warunków. W teście sprawdzany jest rzeczywisty prześwit prostokątnych koliderów podwozia i kontakt wszystkich kół.
Następny krok: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter "HillRamp_40t_KeepsWheelContactAcrossColliderStrips|HillStart_6pct_40t_NoRollback"

PlayMode Win64 2/2. Zestaw 40 t przejechał przez połączenie pasów przy 300 m, zachowując obciążenie wszystkich kół. Minimalny prześwit koliderów podwozia: 0,239 m. Obejrzano cztery PNG PC High, bez widocznej zmiany rampy.
Następny krok: Select-String -Path artifacts/codex-hillramp-s25/build-win.log -Pattern 'BUILD_RESULT:|500 units'

Build Win64 -noWorld dla Boot i DrivingLab utworzył Kamion.exe. Ostrzeżenie 500 units: 0 wystąpień. Raport Unity: Succeeded, errors=2, warnings=10.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Budżety GIS 63/63. Dwa błędy pierwszego buildu wskazują brak wygenerowanego TRAKT; źródłowy FBX jest w worktree, więc zostanie odtworzony prefab do powtórki walidacji.
Następny krok: . ./scripts/env.ps1; Invoke-UnityBatch -LogFile artifacts/codex-hillramp-s25/truck-build.log -Arguments @('-executeMethod','Game.Editor.Setup.TruckAssetBuilder.BuildBatch') -BuildTarget Win64

Generator TRAKT zapisał lokalny prefab z identyfikatorem wymaganym przez DrivingLab. Generator zwrócił TRUCK_RESULT: OK.
Następny krok: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras lab-hill -Tier High -Pc -Lighting clear -BuildTarget Win64

Końcowy build Boot + DrivingLab Win64: Succeeded, errors=0, warnings=6, 0 ostrzeżeń HillRamp. Powtórzono i obejrzano rendery High clear/overcast z TRAKT. Raport i dowody skopiowano do głównego artifacts/codex-hillramp-s25.
Następny krok lidera: git diff cf4fa04a5...codex-hillramp-s25

### codex-waves-fix-s25
Przeczytano przegląd i reguły. Odtworzono cache.csv etapu 2 z manifestów etapu 2 i przypięć etapu 1 dla wspólnych arkuszy.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.wave_preflight --help

Dodano wspólną kolejkę fal 20–24, bramki offline, odciski, kontrolę korytarzy, rozdzielenie pilota i publikacji. PRG z lokalnej warstwy BDOT10k uzupełnia 36 z 38 brakujących pierścieni; dwa w Grajewie wymagają danych.
Następny krok: pwsh -NoProfile -File artifacts/regen-wave-21-s25/chain.ps1 -PilotAccepted -WhatIf

Dodano testy regresji dla przerwanego korytarza, masek ORTO, PRG i audytu zakazów. Zapisano zależności w README fal. Audyt wejść wykrył dwa brakujące arkusze NMT etapu 3 i 10 brakujących plików CC0.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave_preflight.py tests/gis/test_effective_graph_readers.py

Weryfikacja końcowa: 30 wywołań -WhatIf, 26 skryptów bez błędu składni, 63 testy budżetowe i 77 testów celowanych. Próba na atrapach potwierdziła kolejność grafy → audyt → siatki → import. Raport i dowody skopiowano do głównego artifacts/codex-waves-fix-s25. Pełny przebieg czeka na wejścia wymienione w WYNIKI.md.
Następny krok lidera po integracji fali 19 i przywróceniu lokalnych źródeł: pwsh -NoProfile -File artifacts/regen-wave-20-s25/prepare.ps1 -Wave19Accepted

## codex-prg-wave21-s25 · rozpoznanie
- PRG WFS GUGiK potwierdza w obwiedni luki powiat ełcki (2805) obok grajewskiego (2004). Audyt offline CC0 wykazał 10 braków z 80 plików.
- Następny krok: pobranie nagłówków i paczek 2805 przez curl.exe z opendata.geoportal.gov.pl, potem wgpy.cmd -m tools.worldgen.extend_prg_bdot.

## codex-prg-wave21-s25 · paczki 2805
- Pobrano lokalnie BDOT10k GPKG, LoD1 2024 i LoD2 2017 z oficjalnych adresów GUGiK. Łącznie 70 136 918 B. Zapisano SHA-256 i sprawdzono CRC wszystkich wpisów.
- Następny krok: `wgpy.cmd -m tools.worldgen.extend_prg_bdot`, następnie weryfikacja `wgpy.cmd -m tools.worldgen.wave_preflight counties Data/Plans/d67-etap3`.

## codex-prg-wave21-s25 · pokrycie
- Wspólny wycinek PRG WFS rozwiązał rozbieżności granic BDOT10k 2004 i 2805. Bramka counties dla 23 kafli przechodzi, rejestr paczek wzrósł z 78 do 96 wierszy.
- Następny krok: `wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_d67_etap3.py`.

## codex-prg-wave21-s25 · odbiór wejść
- PRG i paczki 23/23. Budżety 63/63, testy PRG i etapu 3 296/296. Audyt offline nadal zgłasza 10 map CC0 i dwa brakujące arkusze NMT. Raport i dowody w artifacts/codex-prg-wave21-s25.
- Następny krok lidera po przeniesieniu Data/raw/gugik-wave21, uzupełnieniu wejść i odbiorze fali 20: `pwsh -NoProfile -File artifacts/regen-wave-21-s25/prepare.ps1 -Wave20Accepted`.

## codex-hero-grajewo-s25 · rozpoznanie
- Kafel docelowy dk65-grajewo-23. Ustalono dwa obrysy BDOT, pomnik po drugiej stronie DK65 oraz przebieg ogrodzenia z bramami. Kafel pozostaje definition_only.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/survey_grajewo.py`.

## codex-hero-grajewo-s25 · pomiary
- Wycięto obrysy BDOT 651,8 i 41,7 m² oraz ortofoto z siatką EPSG:2180. Domyślne 6 m wariantu regułowego wynika z braku połączenia identyfikatorów BDOT z LoD; wysokości LoD są pomiarami obiektów dopasowanych przestrzennie.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_grajewo_church.py`.

## codex-hero-grajewo-s25 · modele i rejestracja
- Wyeksportowano trzy GLB. Trójkąty LOD0/1/2 kościoła 2894/856/226, dzwonnicy 745/156, placu 1455/651. Zarejestrowano je z ogrodzeniem próbkowanym z NMT i poligonem nawierzchni w dk65-grajewo-23.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_grajewo.py`.

## codex-hero-grajewo-s25 · próba GIS i kontrola Blender
- Próba na dwóch arkuszach NMT osadziła 3 prototypy z zachowaniem kolizji. Wariant regułowy ma 3418/514 tris budynków, ogrodzenie hero 1580/368, nawierzchnia 308,94 m² i 80 tris. Po obejrzeniu 16 PNG pogłębiono wnętrze dzwonnicy i dodano arkady na elewacji frontowej.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_grajewo.py`, potem `pwsh tools/blender/world/landmarks/preview-grajewo-unity.ps1`.

## codex-hero-grajewo-s25 · korekta po Unity
- Unity High PC wyrenderowało 16 PNG. Na pełnym kadrze zauważono odwrócone nakrycia łuków, zbyt refleksyjną blachę iglicy i mało czytelne tarcze zegara. Skorygowano geometrię, materiał i klosze. Podgląd korzysta z jednego WorldInstanceSet, aby licznik obejmował wszystkie modele.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_grajewo.py`, potem `pwsh tools/blender/world/landmarks/preview-grajewo-unity.ps1`.

## codex-hero-grajewo-s25 · odbiór izolowany
- Obejrzano po 16 PNG z Blendera i Unity High PC (clear i overcast). Ostatecznie 7053/2151 tris razem z płotem i płytą, 226 tris dalekiej sylwetki. 98 testów GIS zielonych, w tym 4 wymagane zestawy. Zwolniono slot i przywrócono QualitySettings.
- Następny krok lidera po integracji fali 21 pod slotem heavy: `cmd /c scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dk65-grajewo-23`, potem visual-qa High obu dojazdów.

## codex-review-fixes3-s25 · generator, fale 20–24 i katalog
- Zmieniono odciski wejść szwu i źródeł bazy kotwicy, kolejność zapisu VQA i kontrolę pustych scen. Testy celowane 15/15.
- Następny krok: `git diff HEAD -- game/Assets/_Project` po poprawkach planera i GPS.

## codex-review-fixes3-s25 · nawigacja przewozów
- Wprowadzono walidację dostępu i kierunku na szwie, ponowne planowanie po zmianie limitów zestawu, komunikat o przerwaniu z zachowaniem preferencji oraz przyrostową weryfikację ofert.
- Następny krok: `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter NavTripTests` pod slotem heavy oraz cztery zestawy budżetowe GIS.

## codex-review-fixes3-s25 · pierwsza walidacja PlayMode
- PlayMode 38/39. Nowe regresje zielone. Jawny test zrzutów Capture_Devices zatrzymał DrivingLab przy VehicleBody.Initialize. Uściślono kontrolę końców polilinii na szwie i odświeżanie statusu kadrów kotwicy.
- Następny krok: `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter 'NavTripTests;NavStreamFollowTests;NavRestrictionWarning0307Tests'` pod slotem heavy oraz odtworzenie Capture_Devices na wersji bazowej.

## codex-review-fixes3-s25 · odbiór logiki Unity
- PlayMode celowane 36/36, EditMode 56/56. Capture_Devices odtworzył ten sam błąd inicjalizacji DrivingLab na bazie 94e21db84. Dodano wykaz statusu bazy do odbioru fal i opis decyzji GPS w ADR roboczym.
- Następny krok: `Get-Content artifacts/codex-review-fixes3-s25/pytest.txt` po zakończeniu bramki budżetowej i zapis raportu.

## codex-review-fixes3-s25 · odbiór końcowy
- GIS 78/78, w tym budżety 63/63. PlayMode 36/36 i EditMode 56/56. Raport dziewięciu ustaleń w artifacts/codex-review-fixes3-s25/WYNIKI.md. VQA rzeczywistych kafli UNVERIFIED w dozwolonym zakresie.
- Następny krok lidera po audycie fali 19: `git log --oneline 94e21db84..codex-review-fixes3-s25`, potem `pwsh -NoProfile -File artifacts/regen-wave-20-s25/prepare.ps1 -Wave19Accepted` na gałęzi wykonawczej.

## codex-hero-korycin-s25 · rozpoznanie
- Przeczytano przekazanie etapu 5 i zweryfikowano zdjęcia fasady, iglic oraz dzwonnicy. W worktree są dostępne lokalne paczki BDOT, LoD i NMT. Kafel ma status definition_only.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/survey_korycin.py`.

## codex-hero-korycin-s25 · pomiary
- Wyodrębniono dwa obrysy BDOT z zachowaniem identyfikatorów produkcyjnych. Połączenie LoD1 potwierdziło 17,03 m i 10,53 m w wariancie regułowym. Zapisano lokalny ślad DK8 i przebieg ogrodzenia OSM z przypiętego PBF.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_korycin.py`.

## codex-hero-korycin-s25 · modele i rejestracja
- Zarejestrowano kościół (6507/1508/165 tris) i dzwonnicę (550/293/16) w dk8-korycin-17. Mur od DK8 osadza się niezależnie po próbkach NMT. Boczne zdjęcie i historyczna informacja o wieżach 55 m wskazują na korektę względem researchu. Przyjęto 53 m do krzyży jako WORKING_VALUE.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_korycin.py`.

## codex-hero-korycin-s25 · próba GIS
- Izolowana próba produkcyjnego planowania zastosowała oba wpisy hero bez stale. Wariant regułowy ma 5706/548 tris budynków i 690 tris ogrodzenia. Zespół hero z murem ma 7385/2001/181 tris. Kolizje obrysów BDOT zachowano.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/render_korycin.py`, następnie `pwsh tools/blender/world/landmarks/preview-korycin-unity.ps1`.

## codex-hero-korycin-s25 · korekta po renderze
- Wydłużono kadry dojazdów o zapas nad krzyżami. Dzwonnica otrzymała szersze obramienia, podział drzwi i niszę nad gzymsem. LOD0 zespołu wzrósł do 7443 tris. Pierwszą próbę Unity zatrzymał brak katalogu tekstur w scenie testowej, naprawiono generator podglądu.
- Następny krok: `pwsh -NoProfile -File tools/blender/world/landmarks/preview-korycin-unity.ps1`.

## codex-hero-korycin-s25 · materiały i pochodzenie
- Unity ukończyło pierwszą serię 16 PNG. Katalog PBR wygenerowano z definicji worldgen, a rendery bez lokalnych map zachowano jako próbę techniczną. Zapisano źródła i uzasadnienie wysokości wież.
- Następny krok po zakończeniu wypieku: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_korycin.py`, potem `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/render_korycin.py` i `pwsh tools/blender/world/landmarks/preview-korycin-unity.ps1`.

## codex-hero-korycin-s25 · odbiór izolowany
- Obejrzano po 16 PNG z Unity 6000.3.28f1 High PC i Blendera 4.2.16 z mapami PBR. GIS zastosował 2 wpisy hero i zachował 242 tris kolizji obrysów. Zespół ma 7443/2001/181 tris. 80 testów GIS zielonych, odtworzono identyczne GLB, zwolniono slot heavy. Raport i dowody w artifacts/codex-hero-korycin-s25.
- Następny krok lidera po przyjęciu pilota fali 23: `pwsh -NoProfile -File artifacts/regen-wave-23-s25/chain.ps1 -PilotAccepted`. Odbiór kamer Korycina na docelowej niwelecie po imporcie kafla.

## codex-hero-fix-raduly-s25
- Obejrzano krytykę, planszę SBS i zdjęcia Commons. Z logu R1 odczytano cel kamery 14 m i FOV 40°. `s8-09` ma status `definition_only`.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_radule_church.py`
- Pierwszy eksport poprawionego wieńca i elewacji: 1303 / 1000 tris. Lokalne materiały korzystają z istniejących zestawów PBR.
- Następny krok: `Get-Content artifacts/codex-hero-fix-raduly-s25/unity.log -Tail 40`
- Obejrzano 16 klatek iteracji 1. Skorygowano prześwit dzwonnicy, podparcie ażurowej korony i uskok 0,56 m w źródłowym narożniku. Eksport iteracji 2: 1473 / 979 tris.
- Następny krok: `Get-Content artifacts/codex-hero-fix-raduly-s25/unity-final.log -Tail 30`
- Obejrzano 28 klatek iteracji 2, w tym obie jezdnie S8 z osi OSM i niwelety NMT. Dopracowano końce żeber i odcień tynku. Eksport iteracji 3: 1489 / 995 tris.
- Następny krok: `Get-Content artifacts/codex-hero-fix-raduly-s25/unity-runda3.log -Tail 30`
- Obejrzano 28 końcowych PNG Unity PC High clear/overcast. Wynik GIS: 78 zaliczonych. Jakość w pełnym `s8-09` pozostaje do odbioru z ekranami i zielenią. Dowody i raport: `artifacts/codex-hero-fix-raduly-s25/WYNIKI.md`.
- Następny krok lidera po przygotowaniu danych i zajęciu slotu heavy: `cmd /c scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region s8-09`

## codex-hero-suprasl-s25 · rozpoznanie
- Zweryfikowano ADR 0067, 0070 i 0320, wzorce Grajewa i Bokin oraz referencje Commons, LoD i ortofoto. Kafel 08 ma `definition_only`; odbiór A/B w izolowanej scenie Unity.
- Następny krok: `rg -n 'def _rings|def _building_record' tools/worldgen` i ekstrakt obrysów, powierzchni LoD2 oraz osi OSM do generatora.

## codex-hero-suprasl-s25 · dane źródłowe
- Wyodrębniono siedem obrysów BDOT10k z odpowiadającymi powierzchniami LoD2 oraz sześć osi i barier OSM. Cerkiew 51 m, brama 33,43 m w LoD2. Potwierdzono z ortofoto układ krat X.
- Następny krok: `rg -n 'def _truss|def _footway' tools/worldgen/streetscape/truss_bridge.py` i wariant łukowy dla w61216958.

## codex-hero-suprasl-s25 · most
- Dodano wariant łukowy do ścieżki `truss_bridge` po OSM w61216958. Cięciwy i wspornikowy chodnik korzystają z krawędzi pomostu. Stężenia są warunkowane prześwitem nad profilem drogi.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_suprasl.py` po dodaniu modelera cerkwi i zabudowań.

## codex-hero-suprasl-s25 · zespół klasztorny
- Siedem wymienianych obrysów BDOT, siedem prototypów z trzema LOD-ami, profil pięciu hełmów cerkwi i dzwonnicy, otwarta brama i dwa mury terenowe. Suma modeli przed murem 8 668 / 2 254 / 298 tris.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_suprasl.py` po dodaniu kamer i izolowanego podglądu.

## codex-hero-suprasl-s25 · próba GIS
- Izolowany profil DW676 dał bieg 72,48 m, łuk 54,79 m, 8 par wieszaków, 7 pól X i konserwatywną skrajnię 5,52 m. Siedem wpisów hero, bez stale.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suprasl-unity.ps1` pod slotem heavy i przegląd 16 kadrów.

## codex-hero-suprasl-s25 · materiały podglądu
- Podgląd używa katalogu materiałów z manifestu generatora. Uzupełniono katalog tekstur sceny kontrolnej i dodano regresje budżetu, osadzenia oraz skrajni.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suprasl-unity.ps1` i oględziny kadrów.

## codex-hero-suprasl-s25 · korekta po renderze
- Obejrzano pierwszy przebieg Unity (16 PNG). Zamknięto otwartą górną elewację bramy, odtworzono profil jej hełmu, poprawiono kamery i dopasowano podłoże podglądu do jezdni. Monaster z murami ma 9 300 / 2 526 / 310 tris.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suprasl-unity.ps1` i ponowne porównanie High clear/overcast.

## codex-hero-suprasl-s25 · styk hełmu
- Drugi przebieg potwierdził zamknięcie elewacji i ciągłość podejścia drogowego. Dosunięto hełm do czterech pomierzonych okapów, dodano kadr cerkwi z dziedzińca i poprawiono kanały materiału wody.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suprasl-unity.ps1` po odtworzeniu GLB podglądu przez `preview_suprasl.py`.

## codex-hero-suprasl-s25 · szczyty i latarnie cerkwi
- Kadr z dziedzińca wyszczególnił styki narożnych hełmów. Wprowadzono dokładne obrysy ich nasad z LoD2 i podział cegła/tynk na szczytach. Monaster z murami ma 10 313 / 3 300 / 314 tris.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suprasl-unity.ps1` po odtworzeniu GLB podglądu przez `preview_suprasl.py`.

## codex-hero-suprasl-s25 · odbiór obrazu
- Unity High PC wyrenderowało 20 PNG, pięć kamer przed i po dla clear i overcast. Sprawdzono zamknięte nasady hełmów, prześwit osi mostu i ciągłość jezdni. Cofnięto efekt uboczny w QualitySettings.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_suprasl_hero.py tests/gis/test_truss_bridge_0320.py` pod slotem heavy.

## codex-hero-suprasl-s25 · bramka GIS
- Pierwsza próba 81/82. Asercja nowej regresji miała sztywną granicę 127,000 m, a krawędź kolizji cięciwy wyszła 127,005 m przez wysokość kapy. Granicę odniesiono do niwelety. Geometria z odbioru Unity jest aktualna.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_suprasl_hero.py tests/gis/test_truss_bridge_0320.py` pod slotem heavy.

## codex-hero-suprasl-s25 · zakończone
- GIS 82/82 w 63,72 s. Monaster 10 313 / 3 300 / 314 tris, most 4 538 / 2 122 tris. Obejrzano 20 PNG z Unity High PC. Raport i dowody w artifacts/codex-hero-suprasl-s25. Slot zwolniony, kafel pozostaje definition_only.
- Następny krok lidera po przygotowaniu kafla w fali 22: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dw676-suprasl-08` pod slotem heavy.

## codex-hero-suprasl-s25 · scalenie main
- Połączono pięć konfliktów, w tym STATUS i licencje. Zachowano oba profile muru, skrzydła bramy Grajewa, ustawienia LOD i cieni oraz cztery wejścia podglądu.
- Następny krok pod slotem heavy: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_grajewo_hero.py tests/gis/test_radule_church.py tests/gis/test_suprasl_hero.py tests/gis/test_beam_bridge_dw678.py`.

## codex-hero-suprasl-s25 · bramki po scaleniu
- GIS 112/112 w 66,04 s, w tym cztery bramki budżetowe. Obejrzano zachowane plansze A/B Supraśla High clear i overcast z wcześniejszego odbioru.
- Następny krok pod slotem heavy: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_korycin_hero.py` i `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests`.

## codex-hero-suprasl-s25 · asercja muru Korycina
- Pierwszy przebieg Korycina potwierdził dwa wpisy hero i kolizję muru. Zbiór materiałów obejmował także kolizję, bo używa tego samego identyfikatora co geometria widoczna. Asercja sprawdza teraz oddzielnie materiały obu warstw renderowania.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_korycin_hero.py` pod slotem heavy.

## codex-hero-suprasl-s25 · odbiór scalenia
- GIS 113/113 w 64,93 s, w tym wszystkie cztery bramki budżetowe. EditMode Win64 1/1, rzeczywisty import 13 prototypów z kontrolą LOD i cieni. Kod podglądu skompilowany w przebiegu EditMode. Slot zwolniony. Raport i dowody w artifacts/codex-hero-suprasl-s25.
- Następny krok lidera: `git log --oneline 3c27f2c00..codex-hero-suprasl-s25`, a po integracji i przygotowaniu kafli uruchomić ich odbiór Visual QA High clear i overcast.

## codex-hero-fix-suprasl-s25 · diagnoza rundy 2
- Punkt powrotu `f1b30b290`. Przeczytano ADR Supraśla i Bokin oraz obejrzano plansze krytyka i fotografie Commons. Zapisano kadry High clear i overcast z rundy 2 jako stan przed poprawkami.
- Następny krok: `git diff -- tools/blender/world/landmarks tools/worldgen/streetscape Data/Regions` po korekcie geometrii i podglądów.

## codex-hero-fix-suprasl-s25 · pierwsza korekta
- Wyeksportowano 7 GLB Supraśla i 2 GLB Korycina, każde w budżecie LOD. Poprawiono łuki, hełmy, okapy, łączenie W-beam w Z i styk ścieżki z NMT. Przygotowano wycinek Radul z ograniczoną korektą niwelety przy fundamencie.
- Następny krok: `pwsh -File artifacts/codex-hero-fix-suprasl-s25/run-visual-qa.ps1`.

## codex-hero-fix-suprasl-s25 · kolizja i przypadki regresji
- Portal Supraśla ma cztery jawne bryły kolizji z przejazdem w osi. Rozszerzono regresje przejazdu, wysokości złącza W-beam i zaniku korekty NMT w Radulach. Uzupełniono ADR-y i proweniencję.
- Następny krok po zwolnieniu slotu: `pwsh -File artifacts/codex-hero-fix-suprasl-s25/run-visual-qa.ps1 -TestsOnly` oraz bramki GIS.

## codex-hero-fix-suprasl-s25 · korekta po renderach
- Unity zapisało 56 klatek w pierwszym przebiegu. Obejrzano kadry P1/P2 i przebudowano narożne daszki Korycina, wyrównano koronę cegły na basztach i wzmocniono blendy cerkwi.
- Następny krok: `pwsh -File artifacts/codex-hero-fix-suprasl-s25/run-visual-qa.ps1` z dodatkową próbą cieni. Następnie EditMode i GIS pod slotem heavy.

## codex-hero-fix-suprasl-s25 · próg portalu i odbiór
- Próg portalu dopasowano do trzech stopni na podstawie pięciu próbek podejścia NMT. Poprzedni pełny przebieg dał GIS 129/129 i EditMode 1/1. Diagnostyka bez cieni odróżniła cienie mostu i kościoła od geometrii terenu.
- Następny krok: `pwsh -File artifacts/codex-hero-fix-suprasl-s25/run-visual-qa.ps1 -Retake`, a potem ponownie EditMode i `run-gis.ps1`.

## codex-hero-fix-suprasl-s25 · ościeże cerkwi
- Powiększenie PNG ujawniło prześwit przy ościeżu. Odwrócono ściany wnęki do środka i połączono je z obramowaniem oraz wrotami. Runda 3 dała GIS 129/129 i EditMode 1/1.
- Następny krok: `pwsh -File artifacts/codex-hero-fix-suprasl-s25/run-visual-qa.ps1 -SupraslOnly` i końcowy odbiór testów.

## codex-hero-fix-suprasl-s25 · wynik końcowy
- Obejrzano 42 pary PNG w Unity High clear i overcast. GIS 129/129 w 75,43 s, w tym cztery wymagane bramki budżetowe. EditMode Win64 1/1. Slot heavy zwolniony. Raport i dowody w `artifacts/codex-hero-fix-suprasl-s25`.
- Następny krok lidera: `git log --oneline f1b30b290..codex-hero-fix-suprasl-s25`, a po integracji odebrać pełne kafle w `pwsh scripts/visual-qa.ps1 -Scene WorldC_High -Tier High -Lighting clear` oraz `-Lighting overcast`.

## codex-hero-goniadz-s25 · rozpoznanie
- Przeczytano reguły, ADR 0070/0203/0221/0238/0320 i research obiektu 6. Obejrzano cztery referencje Commons oraz ortofoto. Punkt wyjścia to obrys BDOT i wysokości GUGiK.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/survey_goniadz.py`.

## codex-hero-goniadz-s25 · pomiary
- Zapisano obrys 874,3 m² i bazę LoD1 14,9 m. Zmierzono rozpiętość płaszczyzn LoD2 i położenie osi DW670: 453,64 m od kotwicy, bliżej od krawędzi obrysu.
- Następny krok: `& 'C:/Users/matma/AppData/Local/Programs/Blender4.2/blender-4.2.9-windows-x64/blender.exe' -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_goniadz.py`.

## codex-hero-goniadz-s25 · model
- Blender 4.2.16 zbudował trzy siatki: 1565 / 1006 / 244 tris. Każda zachowuje oba hełmy, kalenicę, sygnaturkę oraz boczną kaplicę.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_goniadz.py`.

## codex-hero-goniadz-s25 · rejestracja i próba GIS
- Override na dw670-02 wskazuje dokładny BDOT. Produkcyjny mesher usunął regułową bryłę i zachował kolizję. Punkt osadzenia to 138,761 m EVRF2007 w próbie NMT.
- Następny krok: `pwsh -File tools/blender/world/landmarks/preview-goniadz-unity.ps1`.

## codex-hero-goniadz-s25 · pierwsza runda Unity
- High clear/overcast r1: 16 PNG, test importera 1/1. Ustawiono punkt 300 m poza zasłaniającą bryłą, przesunięto kadr frontu i dodano ciągłość dachu przy sygnaturce.
- Następny krok: `pwsh -File tools/blender/world/landmarks/preview-goniadz-unity.ps1` (druga runda).

## codex-hero-goniadz-s25 · druga runda Unity
- Obejrzano komplet 16 PNG przed i po, High clear/overcast. LOD2 z DW670 238 tris, LOD1 z 300 m 1020 tris, LOD0 z bliska 1579 tris. Importer EditMode 1/1, slot zwolniony.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` pod slotem heavy.

## codex-hero-goniadz-s25 · przekazanie
- Cztery bramki GIS 65/65, EditMode Win64 1/1, GLB odtworzony bez różnic. Raport i dowody skopiowane do artifacts/codex-hero-goniadz-s25 w repo głównym. Slot heavy zwolniony.
- Następny krok lidera po fali 24: `pwsh scripts/visual-qa.ps1 -Scene World_dw670-02_High -Tier High -Lighting clear -Cameras goniadz_dw670` oraz `-Lighting overcast`.

## codex-hero-suchowola-s25 · pomiar
- Wyodrębniono obrys BDOT10k i powierzchnie LoD2 kościoła. LoD1 ma 15,58 m, kalenica nawy 19,14 m, wierzchołki LoD2 30,43 i 30,57 m. Zdjęcia pokazują wyższe murowane trzony wież niż powierzchnie surowego LoD2.
- Następny krok po opracowaniu bryły: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/make_suchowola.py`.

## codex-hero-suchowola-s25 · assety i rejestracja
- Zarejestrowano kościół (449/214/95 trójkątów) i Łuk Papieski (2352/1008/176) na dw670-20. Podgląd GIS zachował 416 trójkątów kolizji kościoła. W 389 próbkach NMPT głaz nigdy nie miał prześwitu.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suchowola-unity.ps1`.

## codex-hero-suchowola-s25 · pierwsze rendery i korekta podglądu
- Unity High Win64 zapisało 16 PNG clear/overcast. Powiększenia DK8 pokazują obie wieże i niemal krawędziowy szczyt łuku. Kadr zachodni pokazał przesłonę z zastępczej bryły NMPT, więc kadry detali wydzielono na NMT.
- Pomiary rozszerzono na obie wizyty dw670-20. Głaz zasłonięty w 618/618 stacjach. Następny krok: `pwsh tools/blender/world/landmarks/preview-suchowola-unity.ps1`.

## codex-hero-suchowola-s25 · zgodność narzędzia QA
- Kompilator Unity odrzucił użyte przeciążenie File.Move. Zapis statystyk obu etapów używa teraz obsługiwanego File.Copy.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suchowola-unity.ps1`.

## codex-hero-suchowola-s25 · korekta detali i źródła
- Po zbliżeniu poprawiono gzyms, cztery nisze i naczółki zachodniej fasady. Kościół ma 621/286/95 trójkątów. Wersja daleka zachowała 95 trójkątów. Dodano rejestr źródeł i ADR roboczy.
- Następny krok: `pwsh tools/blender/world/landmarks/preview-suchowola-unity.ps1`, następnie cztery bramki budżetowe przez wgpy.cmd.

## codex-hero-suchowola-s25 · odbiór
- Obejrzano końcowe 16 PNG Unity Win64 High clear/overcast oraz porównania z Commons. Dwa hełmy czytelne z około 1,07 km w powiększeniach DK8. Szczyt łuku widoczny niemal od końca. LOD2 to 271 trójkątów łącznie.
- Przeszło 78 testów GIS (60,55 s), w tym cztery wymagane pliki. Slot heavy zwolniony. Raport i dowody w artifacts/codex-hero-suchowola-s25. Pełny przejazd na wygenerowanym kaflu jest UNVERIFIED.
- Następny krok lidera: `git log --oneline 264f10923..codex-hero-suchowola-s25`. Po integracji fali 24: `pwsh scripts/visual-qa.ps1 -Scene World_dw670-20_High -BuildTarget Win64 -Pc -Tier High -Lighting clear -Cameras suchowola_dk8_forward,suchowola_dk8_right`. Powtórzyć dla overcast pod slotem heavy.

## codex-hero-suchowola-s25 · scalenie main
- Rozwiązano pięć konfliktów, w tym STATUS.md. Zachowano reguły LOD i oba podglądy Goniądza i Suchowoli, licencje oraz dotychczasowe ścieżki pozostałych hero i mostów. Rozszerzono test importu o oba prototypy Suchowoli.
- Następny krok pod slotem heavy: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_hero_building.py tests/gis/test_hero_depot.py tests/gis/test_gate3_landmarks.py tests/gis/test_grajewo_hero.py tests/gis/test_korycin_hero.py tests/gis/test_radule_church.py tests/gis/test_suprasl_hero.py tests/gis/test_truss_bridge_0320.py tests/gis/test_beam_bridge_dw678.py tests/gis/test_bridge_clearance.py`.

## codex-hero-suchowola-s25 · bramki GIS po scaleniu
- GIS 150/150 w 96,20 s, w tym 65/65 w czterech bramkach. Obejrzano archiwalne ujęcia przed i po dla Goniądza i Suchowoli w High clear i overcast.
- Następny krok pod slotem heavy: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests`.

## codex-hero-suchowola-s25 · odbiór scalenia
- EditMode Win64 1/1, importer wczytał 16 prototypów z właściwymi LOD i maskami cieni. Skompilowano uzgodniony podgląd, potwierdzono sumy SHA GLB i zwolniono slot heavy. Raport i dowody w artifacts/codex-hero-suchowola-s25.
- Następny krok lidera: `git log --oneline main..codex-hero-suchowola-s25`. Po integracji i wygenerowaniu kafli: `pwsh scripts/visual-qa.ps1 -Scene World_dw670-20_High -BuildTarget Win64 -Pc -Tier High -Lighting clear -Cameras suchowola_dk8_forward,suchowola_dk8_right`. Powtórzyć w overcast oraz dla World_dw670-02_High z kamerą goniadz_dw670 pod slotem heavy.

## codex-heroes-fix-s25 · pomiar bazowy
- Przeczytano zasady, raport i ADR. Zapisano bazowy pomiar 6 regionów bez zapisu kafli, z obrysami referencyjnymi i płaskim gruntem 130 m.
- Następny krok: wdrożyć preflight biblioteki i uruchomić `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests` pod slotem heavy.

## codex-heroes-fix-s25 · preflight P1
- Importer sprawdza wymagane prototypy przed zapisem zasobów regionu, wykrywa duplikaty i wczytuje geometrię wyłącznie referencjonowanych bibliotek.
- Następny krok: rozszerzyć kontrakt eksportu i testy, następnie `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests` pod slotem heavy.

## codex-heroes-fix-s25 · generator, kolizja i testy regresji
- Wspólny eksport i kontrakt LOD, rejestr profili ogrodzeń i wyłączność zastępstw. Odtworzono 16/16 SHA GLB i 16/16 instancji. W Grajewie emiter dodaje 46 pudełek kolizji.
- Następny krok: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests` oraz GIS pod slotem heavy.

## codex-heroes-fix-s25 · manifest i ADR
- Manifest wiąże plik, SHA i LOD także dla segmentów wiaduktu i hali. W ADR 0070 zapisano walidację, pierwszeństwo oraz zachowanie otworu bramy.
- Następny krok: odczytać wyniki `Get-Content artifacts/logs/test-editmode-20261201-145616.log -Tail 30` i zapisać raport WYNIKI.md.

## codex-heroes-fix-s25 · korekta po pierwszym EditMode
- Pierwszy test wykrył brak obsługi InvalidDataException dla pomijanej biblioteki oraz zależność fixture od lokalnego pakietu PBR. Obsłużono wyjątek i dodano wejściowe PNG do izolowanego testu.
- Następny krok po zwolnieniu slotu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.HeroLandmarkImportTests`.

## codex-heroes-fix-s25 · odbiór techniczny
- GIS 165/165 z czterema bramkami, ponowienie Grajewa 16/16, EditMode Win64 2/2. Slot heavy zwolniony. Raport i dowody w artifacts/codex-heroes-fix-s25.
- GLB i położenia 16 instancji zgodne przed/po. Obejrzano archiwum High clear/overcast. Bieżący visual-qa pełnych kafli UNVERIFIED w limicie Unity do testów.
- Następny krok lidera po integracji: `pwsh scripts/visual-qa.ps1 -Scene World_dk65-grajewo-23_High -BuildTarget Win64 -Pc -Tier High -Lighting clear` oraz analogicznie dla overcast pod slotem heavy.

## codex-w22-23-seams-s25 · preflight
- Przeczytano reguły, ADR szwów i raport lidera. Lokalny PBF dostępny, nowe kafle są na etapie definicji.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-w22-23-seams-s25/pomiar.py` (po zapisaniu skryptu pomiarowego).

## codex-w22-23-seams-s25 · korekta planów
- Lokalny PBF potwierdził cztery osobne jezdnie powrotne. Dodano ich osie do CSV oraz znaczniki krótkich kafli DW676 01 i 06. DK8 11→12 ma jedną oś i zachowuje punkt planu.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap4.py tests/gis/test_d67_etap5.py tests/gis/test_start_clear_0262.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-w22-23-seams-s25 · walidacja offline
- Model osi z PBF: etap 4 z 3 błędów do 16/16 przejść, etap 5 z 1 błędu do 34/34. Testy planów i markerów 33/33. Szerszy zestaw 239 PASS, 1 zastany FAIL limitu katalogu (68 > 57). Cztery pliki testów budżetowych przeszły.
- Następny krok lidera po eksporcie grafów i linków: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.wave_corridors --stages 4 5`, potem odbiór High clear/overcast.

## codex-catalog-budget-s25 · pochodzenie limitu
- Historia testu pokazuje 21 → 39 → 54 lub 42 → 57 po połączeniu dwóch gałęzi rozbudowy. ADR 0229 definiuje kompletność katalogu przez dane tras. ADR 0266 i 0309 opisują osobne budżety playera i streamingu.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_start_clear_0262.py::test_catalog_has_all_regions`, potem pomiar zbiorów katalogu i konfiguracji etapów.

## codex-catalog-budget-s25 · kontrakt kompletności
- Odtworzono FAIL 68 > 57. Katalog ma 68 unikalnych ID i 68 odpowiadających tras. Etapy 2–6 dodają 82 ID netto, do 150 z 151 definicji. Eksporter w trybie --check zwrócił 0.
- Test ADR 0262 sprawdza teraz unikalność i zgodność ID z trasami. Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_start_clear_0262.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-catalog-budget-s25 · odbiór
- 208 testów GIS PASS w 75,58 s, w tym cztery wymagane bramki budżetowe. Eksporter --check exit 0. Obejrzano cztery archiwalne PNG High clear/overcast przed i po fali 19. Brak kafli do redo z tego zadania.
- Raport i dowody skopiowano do artifacts/codex-catalog-budget-s25. Następny krok lidera po fali 20: `git log --oneline main..codex-catalog-budget-s25`, potem pomiar rozmiaru wybranego playera #12 przez `build.json.totalBytes`.

## codex-roads-etap7-s25 · rozpoznanie
- Przeczytano zasady, ADR 0203 i preflight 21–24. Punktem odniesienia jest siatka 2048 m i przypięty PBF 261108. Do sprawdzenia cztery kierunki i miejski zakaz >3,5 t na starym przebiegu DK19.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd Data/Plans/d67-etap7-propozycje/pomiar.py`.

## codex-roads-etap7-s25 · pomiar czterech tras
- OSM 261108 i siatka ADR 0203 dały 2 / 23 / 21 / 32 nowych komórek w kolejności S19, S8, DK19 N i DK19 S/S19. Potwierdzono publikację WFS GUGiK i odczytano arkusze dla obu kierunków.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd Data/Plans/d67-etap7-propozycje/mapa.py`, potem porównanie szwów S19 z grafami kotwic.

## codex-roads-etap7-s25 · preflight i dokumenty
- W Dobrzyniewie brak obu jezdni na szwach dk65-05/06 z powodu nadpisań D65. Opisano cztery korytarze, przygotowano kolejkę 2 nowych kafli i sekcję dla właściciela. WFS pokrywa wszystkie komórki z 2025 r., a WMS potwierdził paczki sześciu powiatów. Bramki GIS: 69 PASS.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd Data/Plans/d67-etap7-propozycje/pomiar.py`, potem ponowny zapis mapy, kontrola wyników i kopia dowodów.

## codex-roads-etap7-s25 · odbiór researchu
- Pomiar i mapa powtórzone z przypiętego PBF. Potwierdzono 88 komórek w obu indeksach GUGiK i 18 odpowiedzi WMS dla paczek. Etapy 7–9 proponują 46 nowych kafli, z 150 do 196. W rezerwie 32. Obejrzano mapę i archiwalny High clear/overcast przed i po fali 19 dla kotwicy s8-12.
- Następny krok lidera po decyzji o aktualizacji Dobrzyniewa: `git diff 2f005c081..codex-roads-etap7-s25 -- Data/Plans/d67-etap7-propozycje docs/owner`.

## codex-wt-ext-drive-s25 · rozpoznanie
- D: i E: są dostępne jako NTFS. Launcher otwiera ścieżkę `.claude/worktrees/<nazwa>`, a dotychczasowe `rmwt` czyści katalog przez lustro robocopy. Projekt rozwiązania wykorzystuje fizyczną ścieżkę z rejestru Git i odpinanie linków przed usunięciem.
- Następny krok po wdrożeniu: `pwsh -NoProfile -File tests/scripts/test-agent-worktree.ps1 -Drive E`.

## codex-wt-ext-drive-s25 · implementacja i próby NTFS
- `-Drive D` oraz `KAMION_WT_DRIVE=E` przeszły próby na osobnych sztucznych repozytoriach. Na każdy dysk trafiło 6 kopii i 8 junctionów do danych fixture na C:. Launcher wszedł przez alias, a `rmwt` odrzucił błędny alias, potwierdził plan odpięcia 10 linków i pozostawił 14 plików kontrolnych.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-wt-ext-drive-s25 · odbiór
- Próby C:/D:/E: PASS. Cztery bramki GIS dały 69 PASS w 108,78 s. Obejrzano cztery archiwalne kadry High clear/overcast przed i po fali 19. Świeży WorldC ma status UNVERIFIED, ponieważ scena nie jest dostępna w tym worktree.
- Następny krok lidera po integracji: `$env:KAMION_WT_DRIVE = 'E'` przed `pwsh scripts/cli-jobs/start-job.ps1 -Name <nazwa> -Tool codex`. Dowody w `artifacts/codex-wt-ext-drive-s25/WYNIKI.md`.

## codex-redo-runner-s25 · rozpoznanie
- Wzorzec fali 19 i ADR 0273/0353 sprawdzone. Far field czyta CHM i trasy sąsiadów, a import wymaga adaptera wgpy.
- Następny krok: `pwsh -NoProfile -File artifacts/lead-s25/redo-runner/redo-runner.ps1 -WhatIf -Tiles monki,dk65-monki-07`.

## codex-redo-runner-s25 · implementacja i próba planu
- Runner planuje 58 kafli. `Prepare -WhatIf` przypisał monki i dk65-monki-07 do dwóch torów, a drugi kafel czeka na pierwszy. Nie utworzono worktree ani stanu.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` pod slotem heavy.

## codex-redo-runner-s25 · bramki i baza fali 20
- GIS 69 PASS w 73,97 s. Plany 2–4 torów zweryfikowane dla 58 kafli. Preflight stanu 4bb201693 wykrył brak manifestu dw678-01 przed utworzeniem worktree.
- Następny krok: `pwsh -NoProfile -File artifacts/lead-s25/redo-runner/redo-runner.ps1 -Action Prepare -RunId w21-redo-proba -WhatIf -Tiles monki,dk65-monki-07`.

## codex-redo-runner-s25 · przekazanie
- Dodano audyt i przygotowanie kotwicy NMT Moniek, KRTG i instrukcję lidera. Dry-run obu kafli, parser PowerShell i porównanie pełnych planów 2–4 torów przeszły. Dowody w `artifacts/codex-redo-runner-s25/WYNIKI.md`.
- Następny krok lidera po odebraniu fali 20: `pwsh -NoProfile -File artifacts/lead-s25/redo-runner/redo-runner.ps1 -Action Prepare -Base <pełny-SHA> -RunId w21-redo -Lanes 3`.

## codex-licenses-etap-s25 · rozpoznanie
- Ustalono, że notices powstają z zasobu gry, a wariant B wiąże archiwum z kopią Assets danego buildu. Wskazanie ZIP w zasobie rozjechało się z filtrem paczki testowej.
- Następny krok: `Import-Csv Data/Plans/d67-etap1/cache.csv | Group-Object manifest` i porównanie cache, paczek powiatowych oraz wejść worldgen z manifestami.

## codex-licenses-etap-s25 · rejestr i pakowanie
- Indeks etapów obejmuje 248 manifestów, w tym przypięte źródła offline, dane powiatowe, PRG i NMPT. Zaktualizowano ekran, źródła Radul i instrukcję ODbL. Sprawdzono SHA-256 lokalnego PBF oraz bbox i czas replikacji z nagłówka.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/licenses/tests tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` oraz `package-windows.py --dry-run` na fiksturze z migawką.

## codex-licenses-etap-s25 · szerszy audyt
- Pełny przebieg wykrył sześć ilustracji właściciela bez wpisu. Dodano ich udokumentowane pochodzenie i podpis źródeł pod kadrami fali 19. Ponowne zliczenie skryptem daje 249 manifestów, w tym 166 offline, oraz 630 wierszy cache.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/licenses/tests tests/dist` oraz dry-run pakowania z migawką.

## codex-licenses-etap-s25 · przekazanie
- Audyt pokrywa 4502/4502 zasobów, 114 testów licencji i dystrybucji oraz 69 GIS przeszło. Dry-run wariantu B dodał ZIP i notices na fiksturze z aktualnym ekranem, a szkic odbioru zablokował wydanie kodem 3. Dowody i WYNIKI.md skopiowane do artifacts zadania.
- Następny krok lidera z gotowym #12: `& $py scripts/package-windows.py $b --dry-run`, następnie `& $py scripts/prepare-odbl-review.py $b $d` według docs/owner/ODBL-PRZEGLAD.md.

## codex-preflight-25-27-s25 · rozpoznanie
- Przeczytano zasady, plany, powiązane ADR-y i preflight 21–24. Na bazie 5c95cd8e4 brakuje overrides.yaml w 46 nowych kaflach; wszystkie mają turn_restrictions.json.
- Następny krok: `rg -n 'overrides.yaml|turn_restrictions' tools/worldgen tests/gis` i kontrola danych wejściowych oraz zależności fal.

## codex-preflight-25-27-s25 · komplet danych authored
- Dodano 46 minimalnych overrides.yaml wymaganych przez fidelity (0/46 → 46/46). Zakazy skrętu pozostają 46/46. Kontrola wejść i schematu: 188 pozytywnych przypadków.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap7.py tests/gis/test_d67_etap8.py tests/gis/test_d67_etap9.py` oraz odczyt cache, kotwic i PBF.

## codex-preflight-25-27-s25 · bramki statyczne
- 88 testów planu i budżetów oraz 2 testy definicji i noStart przeszły. Uzupełniono listę trzech krótkich kafli etapu 9 w regresji ADR 0231. Wszystkie bramki inputs w trybie odczytu i 11 wywołań WhatIf przeszły.
- Skan OSM wykrył lokalne ryzyka strict KRTG w falach 25–27. Następny krok: `Get-Content artifacts/codex-preflight-25-27-s25/audyt.log -Tail 40` i sporządzenie raportu lidera.

## codex-preflight-25-27-s25 · przekazanie
- Preflight zamknięty. Raport w artifacts/lead-s25/w25-27-preflight.md, podsumowanie, logi i obejrzane PNG w artifacts/codex-preflight-25-27-s25; kopie w głównym katalogu artifacts zweryfikowane.
- Następny krok lidera po rozwiązaniu strict KRTG i przeniesieniu uzupełnień do worktree fali 25: `pwsh -File artifacts/regen-wave-25-s25/prepare.ps1`. Odbiór etapu 7 odblokowuje falę 26.

- Dowód WhatIf zapisany z wyjścia procesu PowerShell. Kontrola logu: 11/11 faz. Następny krok lidera po poprawce strict KRTG: `pwsh -File artifacts/regen-wave-25-s25/prepare.ps1`.

## codex-b003-barriers-s25 · rozpoznanie
- ADR 0159 i 0169 wdrożone. Importer rozwiązuje konflikty zapór, oba testy GIS mają zwykłe asercje, a niezależny przegląd s17 potwierdza usunięcie nakładek edge-west.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_barrier_ends.py tests/gis/test_barriers_0159.py`.

## codex-b003-barriers-s25 · przekazanie
- 89 testów zielonych. Audyt aktualnego `streetscape_qa.json` potwierdza 0 wolnych końców i 0 nakładek prowadnic. Obejrzano zachowane kadry High clear i overcast fali 15. B-003 już wdrożone, lista redo pusta.
- Następny krok lidera: `Get-Content artifacts/codex-b003-barriers-s25/WYNIKI.md` i zamknięcie B-003 po sprawdzeniu dowodów. Komenda kontrolnego renderu jest w raporcie.

## codex-b005-greenery-s25 · rozpoznanie
- ADR 0163 włączył zieleń posesji na Low i zastąpił korony parasolowe pokrojami lipy i klonu. ADR 0170, 0308 i 0352 rozwijają tę ścieżkę. Recenzja s17 0163 potwierdza zmianę w kadrach G7.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_house_greenery_0163.py tests/gis/test_horizon_0170.py tests/gis/test_small_trees_0352.py`.

## codex-b005-greenery-s25 · przekazanie
- 109/109 testów. Raport C zawiera 586 drzew liściastych w Low, 34/90 frontów z żywopłotem oraz 7,07 / 11,67 drzewa na 100 m w pasach 8 / 12 m. Obejrzano PNG offline i archiwalne clear oraz overcast.
- Implementacja B-005 obecna od ADR 0163 i rozwinięta w 0170, 0308 i 0352. Lista redo pusta. Odbiór A16 UNVERIFIED.
- Następny krok lidera: `Get-Content artifacts/codex-b005-greenery-s25/WYNIKI.md` i render kontrolny G7 z podanej komendy.

## codex-b023-sidewalk-s25 · rozpoznanie
- B-023 odpowiada P1-1 zamkniętemu w recenzji s23. Merge 68d55c46a jest przodkiem gałęzi, a build_world nadal wywołuje back_flange_batter. Raport terrain-fit obejmuje inne miejsca.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_c_p1_s23_edges.py` oraz kontrola archiwalnych PNG.

## codex-b023-sidewalk-s25 · przekazanie
- 77 testów zielonych. W obejrzanych kadrach High clear i overcast fali 19 obrzeże kostki styka się ze skarpą. Przekrój offline z regresji pokazuje zmianę geometrii lica 0,50 → 0,06 m, przy wysięgu skarpy 0,88 m.
- B-023 gotowe od s23. Lista redo jest pusta. Następny krok lidera: `Get-Content artifacts/codex-b023-sidewalk-s25/WYNIKI.md` i zamknięcie B-023.

## codex-b020-island-s25 · rozpoznanie
- ADR 0172 przywrócił wypełnienie generowanego azylu, ale w kodzie i danych nadal obowiązuje szare `fill: paving`. ADR 0237 dostarcza czerwoną kostkę cegiełkową na istniejącym skanie CC0.
- Następny krok: `Get-ChildItem Data/raw/derived/bialystok-industrial-c/world` i pomiar obrysu względem ortofoto GUGiK 2024.

## codex-b020-island-s25 · poprawka WIP
- Zastąpiłem szare wypełnienie azylu parą autorskich wpisów `ec-refuge-roadbed` i `ec-refuge`. Nowy obrys odsuwa wschodni krawężnik o około 1,5 m. Kostka i fizyka korzystają z materiałów projektu. Ustawienie istniejącej latarni uwzględnia wyniesioną wyspę.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_ec_refuge_b020.py tests/gis/test_p1b_0172.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b020-island-s25 · walidacja
- Przebieg dróg w pamięci zbudował asfalt pod azylem i nową wyspę. Przekrój 6,06 → 4,52 m, obrys 129,9 → 94,6 m². Obejrzano cztery kadry Blender clear/overcast i dwa archiwalne Unity High. Próbki nie wykazały wystającego starego krawężnika na odzyskanym pasie.
- 83 testy zielone, w tym cztery zestawy budżetowe. Następny krok: `Get-Content artifacts/codex-b020-island-s25/WYNIKI.md` i redo C po fali 20 z kontrolą High kadru cm92458760.

## codex-b022-signs-s25 · rozpoznanie
- ADR 0172 i recenzja s20 potwierdzają zakres wyspy EC. Aktualne overrides i prototypy nadal zawierają A-7 0,90 m, domniemane C-12, D-6, osobny słupek tablicy ulicy i cokół latarni. Na zdjęciu Rakoon widać niebieski panel przy dolnej krawędzi D-6b.
- Następny krok po wdrożeniu: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_p1b_0172.py tests/gis/test_b022_signs.py`.

## codex-b022-signs-s25 · implementacja
- Ustawiono wymiary wyspy EC i zapisano niepewność C-12 oraz dolnego panelu D-6b w QA. Dodano uchwyty tarcz, wariant latarni bez cokołu i mocowanie tablicy do rzeczywistej pozycji latarni. Testy ukierunkowane 26/26.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -rs tests/gis/test_p1b_0172.py tests/gis/test_b022_signs.py tests/gis/test_gate3_landmarks.py tests/gis/test_direction_signs_0236.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b022-signs-s25 · weryfikacja i przekazanie
- Po korekcie azymutu D-6b ma 47 px w kadrze 960 px wobec 36 px bazy i ok. 48 px na zdjęciu. Blender LOD0 clear i overcast obejrzane, niezależna ocena PASS offline. Cztery bramki budżetowe wśród 118 zaliczonych testów. Jedno warunkowe pominięcie dotyczy historycznego porównania ADR 0236.
- Redo po fali 20: `bialystok-industrial-c`, instancje chunku `6_6` i biblioteka wyposażenia C. Unity High oraz teren po imporcie do odbioru. Następny krok lidera: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b022-signs-s25/WYNIKI.md'`.

## codex-b022-merge-s25 · integracja
- Połączono main z B-022 w gałęzi zadaniowej. Lampa jest osadzana raz na powierzchni azylu, tablica korzysta z jej końcowej pozycji, a test azylu uwzględnia wspólną kotwicę. ADR 0172 opisuje B-020, B-021 i B-022.
- Następny krok `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -rs tests/gis/test_putry_b021.py tests/gis/test_ec_refuge_b020.py tests/gis/test_p1b_0172.py tests/gis/test_b022_signs.py tests/gis/test_gate3_landmarks.py tests/gis/test_direction_signs_0236.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b022-merge-s25 · walidacja GIS
- 121 testów zaliczonych, w tym cztery bramki budżetowe. Pominięto historyczne porównanie ADR 0236 po przebudowie świata. Sceny `WorldC_High` brak w tym worktree.
- Następny krok `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b022-merge-s25/putry/audit.py`, potem eksport wyspy EC i porównania Blender clear oraz overcast.

## codex-b022-merge-s25 · przekazanie
- Obejrzano porównania przed i po dla Putry i wyspy EC w Blenderze. Wszystkie 10 wygenerowanych PNG ma identyczną zawartość pikseli jak w raportach źródłowych. Przyrost szklenia wynosi 41,6 m, a wyposażenie wyspy ma 254 → 366 trójkątów LOD0.
- Odbiór Unity High wymaga projektu z zaimportowaną sceną i redo regionu. Następny krok lidera `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b022-merge-s25/WYNIKI.md'`.

## codex-b010-greenery-s25 · audyt
- B-010 częściowo wdrożone. ADR 0170 opisuje osobny zagajnik przy torach, a 0187 dostarcza mechanizm dla skarpy. C ma 26 słupów według QA i grupy lip oraz klonów przy Andersa, ale nie ma palikowanych nasadzeń alei ani autorskiego drzewostanu skarpy.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b010-greenery-s25/audit.py` — zestawić ortofoto i rozkład bazowy.

## codex-b010-greenery-s25 · nasadzenia
- Na ortofoto i odczycie bazy potwierdzono istniejący drzewostan skarpy BDOT 6B88 i odwzorowanie słupów WN. Rozpisano punkty B-010 na pasach trawy, z przerwami przy skrzyżowaniach. Istniejący atlas plot_kit obsługuje młode korony, trzy paliki i wiązanie.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -rs tests/gis/test_greenery_b010.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b010-greenery-s25 · kontrola danych
- Cztery zestawy budżetowe przeszły. Nowy test układu złapał błąd separatora dziesiętnego przy eksporcie punktów do YAML. Poprawiono zapis wszystkich 42 współrzędnych i wymiarów.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u artifacts/codex-b010-greenery-s25/stage_audit.py` — drogi i streetscape w pamięci, eksport wyłącznie dowodów.

## codex-b010-greenery-s25 · decyzja i odbiór
- ADR 0187 uzupełniono o dane B-010, istniejącą skarpę i użycie wspólnego atlasu. Przygotowano odbiór na kamerach przy pasie zieleni i przed skarpą.
- Następny krok: `blender -b --factory-startup -P artifacts/codex-b010-greenery-s25/render.py` po ukończeniu pomiaru geometrii w pamięci.

## codex-b010-greenery-s25 · korekta trasowania
- W archiwalnym High jedna lokalizacja była przy utwardzeniu, a druga wymagała mniejszej korony, by uzyskać odstęp od jezdni. W YAML zostało 41 punktów.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u artifacts/codex-b010-greenery-s25/archive_audit.py`, potem porównania Blender.

## codex-b010-greenery-s25 · odbiór offline
- Archiwalny High zaakceptował 41/41 punktów. Zmierzono 4,42 drzewa/100 m na 928 m, +4130/+3526 trójkątów High/Low i 0 nowych grup plot_kit w pięciu chunkach. Obejrzano osiem PNG clear/overcast przed i po.
- Następny krok: `Get-Content artifacts/codex-b010-greenery-s25/pytest.log`, następnie przekazać WYNIKI.md i kamery liderowi po zakończeniu testów.

## codex-b010-greenery-s25 · przekazanie
- 93 testy zaliczone, w tym cztery wymagane zestawy budżetowe. Gotowe kadry, pomiar z archiwalnego High, kamery kontroli oraz raport. Redo po fali 20: bialystok-industrial-c, chunki 1_3, 1_4, 1_5, 2_6, 2_7.
- Następny krok lidera: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b010-greenery-s25/WYNIKI.md'` i odbiór High clear/overcast po odtworzeniu C.

## codex-b016-towerlod-s25
- Krok 1. Audyt HEAD `740699dde`, ADR 0180/0184/0190/0200 i raportów. Oba LOD-y już korzystają z jednego planu pasm NW i kolumn szczytowych. Raport rundy 2 pokazał tylko obrazy LOD0.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b016-towerlod-s25/export_tower.py aktualny` i render obu poziomów.
- Krok 2. Porównano oba LOD-y w Blenderze (clear/overcast, trzy kamery) i zweryfikowano ich UV. NW: 6 grup × 11 pięter. Szczyty: SW 10 i NE 11 okien z wariantem 2 w obu LOD-ach. Testy GIS: 107 passed.
- Następny krok: `git diff --check 740699dde` i zapisać WYNIKI.md z instrukcją kontroli po imporcie.
- Krok 3. PASS offline po audycie B-016. Zapisano WYNIKI.md oraz 12 obejrzanych zestawień w `C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b016-towerlod-s25/`. Kod i generowane kafle pozostawiono na stanie bazowym.
- Następny krok dla lidera po redo rundy 2 (region `bialystok-industrial-c`, chunk `6_6`): `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b016-towerlod-s25/UNITY-QA.md`.

## codex-black-building-s25 · audyt źródła
- B-017 zmieniał las 6BC0. Jego render offline importuje chunki i instancje, a pomija GLB pierścienia far-field. W High clear po B-017 sylwetka nadal jest widoczna.
- Następny krok: `blender -b --factory-startup -P artifacts/codex-black-building-s25/identify.py` — przypisać piksele do prymitywu.

## codex-black-building-s25 · identyfikacja
- Odtworzono High clear B-017 piksel w piksel (AE 0). Siedem promieni z czarnej bryły trafia w karty `trees_tree_linden_0.lod2`, a żaden w siatkę budynków. Atlas lipy ma poprawne RGB i przezroczystość. W archiwalnym far-field minimum liniowego Y to 0,054372 Low i 0,055079 High.
- Dodano kontrolę albedo obu GLB. Pytest z czterema zestawami budżetowymi: 97 passed.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P artifacts/codex-black-building-s25/layers_render.py` — porównać granicę przejść przezroczystych Cycles w obu pogodach.

## codex-black-building-s25 · poprawka Cycles
- Kontrolne A/B clear potwierdziło, że podniesienie transparent_max_bounces z 8 do 128 usuwa sylwetkę. Wspólny preset Cycles używa teraz limitu zgodnego z wypiekiem drzew.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P artifacts/codex-black-building-s25/layers_render.py` — odbiór finalnego presetu w obu pogodach.

## codex-black-building-s25 · odbiór i przekazanie
- Cycles High clear i overcast, oględziny 4 PNG: w oknie sylwetki prawie czarne piksele 485 → 0 i 482 → 0. Oba obrazy przed są identyczne pikselowo z B-017 „po”. Archiwalne ujęcia Unity tej kamery nie pokazują bryły. Redo: brak.
- Następny krok lidera po fali 20: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-black-building-s25/UNITY-QA.md'` — kontrola High clear/overcast w aktualnym imporcie.

## codex-b029-piers-s25 · audyt kodu
- Commity 45a9fe467 i 0da85f293 zawierają rzędy podpór Putry dla obu pomostów. Istniejące testy ADR 0198 ograniczają maksymalne przęsło obu pomostów do poniżej 35 m.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_piers_vs_roads_0198.py tests/gis/test_putry_ring_0226.py tests/gis/test_viaduct_underdeck.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## codex-b029-piers-s25 · spec kafla i porównanie offline
- Spec sprzed ADR (ea4ba1281) i po fali 18 (483f63428): SW 5 → 8 rzędów, 94,78 → 32,47 m. NE 7 → 8 rzędów, 48,78 → 33,74 m. Obejrzano cztery kadry Blender Cycles w pogodzie clear i overcast.
- Pełny raport kafla flaguje trzy kolumny SW w masce wykluczenia. Wszystkie są obecne w specu. Do weryfikacji w scenie są stacje 39,938 / 108,881 / 135,366 m.
- Następny krok: `Get-Content artifacts/codex-b029-piers-s25/pytest.txt` — odczytać wynik testów regresji i budżetów po zakończeniu pytest.

## codex-b029-piers-s25 · przekazanie
- Pytest przez wgpy.cmd: 115 passed (305,90 s), w tym regresja rozpiętości i cztery wymagane zestawy budżetowe. B-029 jest już w eksporcie; redo niepotrzebne. Bez zmian generatora i bez Unity.
- Następny krok lidera po fali 20: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b029-piers-s25/UNITY-QA.md'` — porównać High clear i overcast oraz zweryfikować trzy flagi maski SW.

## codex-backlog-audit-s25 · zakres
- Baza audytu `d9f184715`. Przeczytano zasady, standard grafiki oraz zakres backlogu: 133 wiersze historyczne, z czego 99 objęto zleceniem.
- Następny krok: `git log --first-parent --merges --oneline -150` i porównanie z `HANDOVER.md`, ADR oraz `artifacts/codex-b*/WYNIKI.md`.

## codex-backlog-audit-s25 · klasyfikacja
- Uzupełniono 99 statusów i TOP-15. Potwierdzono późniejsze scalenia B-024/B-046/B-088 z lokalnej migawki `58ce9d38a` przez odczyt Git w tym worktree.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, kontrola tabeli i raport.

## codex-backlog-audit-s25 · weryfikacja
- Wszystkie 133 historyczne wiersze zachowane. Sprawdzono 99 statusów i 15 zleceń w TOP-15. Cztery bramki budżetowe GIS: 76 passed w 58,98 s. Obejrzano cztery archiwalne PNG B-024 w High clear/overcast przed i po (Blender).
- Następny krok dla lidera: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-audit-s25/WYNIKI.md'` i wybór kolejnego zlecenia z TOP-15 oraz uzgodnienie redo z kolejką wydania.

## codex-b064-lamp-s25
- Krok 1. Audyt B-064 i pomiar siatki generatora potwierdziły obudowę 520 × 170 × 75 mm. Zapisano bazowe PNG Blender z FBX High/Low, clear/overcast i pomiary komór UV.
- Następny krok po korekcie geometrii: blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/trailer/trailer_export.py -- --no-renders --out artifacts/codex-b064-lamp-s25/export
- Krok 2. Generator ustawia obudowę 450 × 145 × 75 mm przy tej samej zewnętrznej krawędzi i zachowuje szerokość cofania 106,48 mm oraz równe wymiary komór stopu i pozycyjnej.
- Następny krok: blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/trailer/trailer_export.py -- --no-renders
- Krok 3. Wyeksportowano komplet naczepy i zweryfikowano FBX-y (check_export PASS). Obejrzano cztery porównania High/Low × clear/overcast. Minimalny odstęp stop–przeciwmgłowe po eksporcie 105,85 mm.
- Następny krok: dotnet test tools/lamp-check
- Krok 4. Fotometria CPU: 187/187 w dotnet test tools/lamp-check.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- Krok 5. Cztery wskazane zestawy pytest GIS: 76/76. Raport i dowody offline przekazano w artifacts/codex-b064-lamp-s25/WYNIKI.md. Kafle do redo: brak.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b064-lamp-s25. Pod slotem heavy odtworzyć prefab przez Game.Editor.Setup.TrailerAssetBuilder.BuildBatch i wykonać kontrolę DrivingLab według WYNIKI.md.

## codex-b035b-floors-s25
- Krok 1. Audyt main e02057b09, ADR 0185/0196 i pomiaru rundy 1. Posadzka nadal ma bazę w medianie NMT; istniejący conform pod obrysem ogranicza teren do wygładzonego NMT, które nie wyznacza poziomu posadzki.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b035b-floors-s25/measure.py

- Krok 2. Pomiar rundy 1 odtworzył 15/161 parterów i 64 budynki z zasłoniętym otworem na NMT. Zapisany conform daje 11/161 i 49 budynków, bez nowych przypadków budynkowych. Pierwsza wersja korekty uwzględnia posadzkę i rzeczywiste progi po podziale ścian.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b035b-floors-s25/measure.py

- Krok 3. Próba na zapisanym conform z ochroną nawierzchni z GLB daje 0/161 parterów i 13 budynków z zasłoniętym otworem. Dodano testy granic cięcia i zgodności z siatką. Pierwszy pytest wykrył brak przekazania danych przez proxy ścian drewnianych; przywrócono obsługę i uruchomiono komplet ponownie.
- Następny krok: blender -b --factory-startup --python-exit-code 1 --python artifacts/codex-b035b-floors-s25/render.py

- Krok 4. Weryfikacja końcowa przez wgpy.cmd: 78/78. Pomiar A/B: partery 11/161 → 0/161, budynki z zasłoniętym otworem 49 → 13, identyczny SHA-256 siatek, LOD0 952 518 i LOD1 99 267 trójkątów po obu stronach. Obejrzano PNG Blender clear/overcast przed i po. Raport i kamera kontrolna w artifacts/codex-b035b-floors-s25.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b035b-floors-s25. Pod slotem heavy odtworzyć tylko bialystok-industrial-c i wykonać High clear/overcast według WYNIKI.md.

## B-056 · audyt źródeł
ADR 0242 zamyka wysokości NMPT. Okna `frontage`, linia, daszek i kalibracja kadru nadal wymagają pracy. P11-005 dostępne lokalnie.
Następny krok: `Get-Content tools/worldgen/streetscape/frontage.py -TotalCount 299`.

- Krok 2. Osadzono ramy i szyby we wnękach. Dodano linię i daszek w istniejącym materiale oraz dopasowano kamerę do pięciu punktów zdjęcia.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 --python artifacts/codex-b056-kuronia2-s25/render.py`.

- Krok 3. Poszerzono daszek, dodano balustrady, uproszczono rury hali i drobne podziały LOD1. Harness ADR 0238 mieści wszystkie kamery w dotychczasowych limitach. Zaktualizowano sześć sygnatur Kuronia 2 i jawnie wskazano użyte materiały.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_dojlidy_0242.py tests/gis/test_dojind_0196.py`.

- Krok 4. Wgpy.cmd pod slotem heavy: 97 passed, 1 skipped (opcjonalna wygenerowana tekstura ADR 0196). Obejrzano Blender LOD0 i porównania PNG clear/overcast przed i po. Raport WYNIKI.md w katalogu dowodów zadania.
- Następny krok dla lidera po fali 20: `git merge --no-ff codex-b056-kuronia2-s25`, potem redo bialystok-dojlidy z chunkami 4_2 i kontrola WorldC_High wg raportu.

## B-056 · paleta elewacji, runda 2

- Audyt d2b05441c i PNG rundy 1. Geometria i kamera są scalone. Hala ma nadal ciemny materiał, a attyka narożnika zasłania jasny bok od SW. Na P11-005 tylny pas hali jest ciemniejszy od elewacji biur, lecz odczytuje się jako szary. Przygotowano powtarzalny podgląd offline.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b056b-colors-s25/prepare.py przed

- Dodano lokalne materiały blachy i tynku Kuronia 2 oraz jasny bok SW narożnika. Wygenerowano bazową siatkę przed zmianą z NMT (5 457 trójkątów LOD0, 1 645 LOD1).
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b056b-colors-s25/prepare.py po

- Obejrzano obrazy High LOD0 offline przed i po dla clear i overcast. Sprawdzono zgodność siatek szyb i ram oraz pokrycia czerwonych powierzchni. W harnessie Dojlid ubyły 24 trójkąty na każdy LOD w 4_2. Zaktualizowano sześć sygnatur oraz listę dwóch materiałów w istniejącym teście.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_dojlidy_0242.py tests/gis/test_dojind_0196.py

- Pierwszy pytest dał 96 passed, 1 skipped i 1 failed. Test ADR 0242 wykazał zbyt mały kontrast ramy i hali (1,22). Skorygowano albedo blachy do kontrastu 1,56 i zachowano próg testu.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b056b-colors-s25/prepare.py po

- Końcowy pytest przez wgpy.cmd: 97 passed, 1 skipped (lokalny brak wygenerowanej tekstury z testu ADR 0196). Obejrzano końcowe pary Blender clear i overcast. Udział jasnego tynku w widocznej okładzinie w tym kadrze wzrósł z 32,4% do 37,8%. Raport i dowody zapisano w artifacts/codex-b056b-colors-s25.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b056b-colors-s25. Pod slotem heavy odtworzyć bialystok-dojlidy (chunk 4_2) i sprawdzić WorldC_High według WYNIKI.md.

## Dojlidy · integracja B-044 i B-043

- Stan wyjściowy main d5e99ad4a. Zapisano eksporty obu budynków do porównania w Blenderze oraz pomiar wejściowy typologii Dojlid.
- Następny krok: git merge --no-ff codex-b044-rosti-s25

## codex-b044-rosti-s25
- Krok 1. Audyt ADR 0179/0185/0196/0242 i kodu Dojlid. Okładzina i wyłączenie okienek są wdrożone. Recenzja 0185 opisuje czarną obróbkę jako wadę renderu. Południowy uskok wymaga pomiaru NMPT.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/dsm_roof_levels.py --region bialystok-dojlidy --bbox-en 600 205 755 395 --cache artifacts/codex-b044-rosti-s25/nmpt.asc
- Krok 2. Zestawiono zdjęcie P11-094 (Rakoon, CC0) z raportem i siatką NMPT 0,5 m. Południowy łącznik ma medianę NMPT 165,08 m. Zapisano bazową siatkę samych brył z generatora na NMT, 9232 / 1714 trójkątów LOD0 / LOD1.
- Następny krok: wdrożyć opt-in w generatorze i uruchomić cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b044-rosti-s25/export.py after
- Krok 3. Wdrożono podział bryły, cokół, wspólną obróbkę obu LOD-ów i wyrównanie 16 pasów. Pomiar siatek A/B na NMT: 9232 → 7732 oraz 1714 → 1468 trójkątów, 12/6 materiałów po obu stronach. Harness poniżej starych limitów we wszystkich kamerach. Uaktualniono wyłącznie trzy sygnatury hali w testach.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_dojbld_0185.py tests/gis/test_dojlidy_0242.py tests/gis/test_dojind_0196.py
- Krok 4. Pierwsze rendery pokazały zbędne kratki przy narożniku. Wyłączono je dla głównej hali, ograniczono maskę przyciemnienia do obróbki. Siatki 9232 → 7582 / 1714 → 1468 trójkątów. W teście budżetowym kamera P11-094 pozostaje 1746 / 392 trójkąty poniżej limitów dla budynków.
- Następny krok: blender -b --factory-startup --threads 12 --python-exit-code 1 --python artifacts/codex-b044-rosti-s25/render.py
- Krok 5. Końcowy pytest GIS przez wgpy.cmd: 104 zaliczone, 1 pominięty z powodu lokalnego braku gotowej mapy parapet_runoff. Obejrzano osiem PNG Blender High clear/overcast przed i po. Raport i dowody w artifacts/codex-b044-rosti-s25.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b044-rosti-s25. Pod slotem heavy przebudować bialystok-dojlidy (hala w 5_3, 6_2, 6_3), zaimportować i odtworzyć visual-qa High clear/overcast zgodnie z WYNIKI.md.

- Scalono B-044, zachowując regułę main dla profilowanych rur spustowych. Baseline Dojlid do przeliczenia po drugim scaleniu.
- Następny krok: git merge --no-ff codex-b043-k3-s25

## codex-b043-k3-s25
- Krok 1. Audyt 0179/0185/0242 i kodu na fb624f4bb potwierdza istniejące kasety oraz ślepy szczyt. CC0 P11-001 pokazuje zachodnie krótkie pasma i pion klatki.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/typology_budget.py --region bialystok-dojlidy --out artifacts/codex-b043-k3-s25/budget-before.json

- Krok 2. Zapisano zachodni szczyt jako regułę per elewacja z dwiema wstęgami, trzema polami szybu i płaskimi podziałami w LOD1. Pomiar izolowanej bryły: 1123 → 963 oraz 163 → 153 trójkątów. Kadr kontrolny kuronia3_west w danych autorskich.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/typology_budget.py --region bialystok-dojlidy --baseline artifacts/codex-b043-k3-s25/budget-before.json --out artifacts/codex-b043-k3-s25/budget-after.json

- Krok 3. Zbliżenie P11-001 pozwoliło skorygować pasma do czterech pól i odtworzyć podział w górze klatki. Ostateczna izolowana siatka: LOD0 1123 → 999, LOD1 163 → 157. Podpis K3 uaktualniono bez zmiany limitów ADR 0238.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_dojlidy_0242.py tests/gis/test_dojbld_0185.py

- Krok 4. Pytest 92/92 i 46/46. Obejrzano PNG Blender clear/overcast przed i po dla P11-001 i kuronia3_west, w tym LOD1 szczytu. Dojlidy do redo: tylko chunki 5_1 i 5_2. WYNIKI.md i dowody skopiowane do artifacts/codex-b043-k3-s25 w repo głównym.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b043-k3-s25. Pod slotem heavy odtworzyć bialystok-dojlidy i odebrać High clear/overcast zgodnie z WYNIKI.md.

- Połączono B-043 z B-044 oraz z zachowaniem wnęk, balustrad i kamery B-056. Zachodni szczyt otrzymuje osobne przeszklenie, a pozostałe reguły mogą dalej korzystać z frontu budynku.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/typology_budget.py --region bialystok-dojlidy --baseline artifacts/codex-dojlidy-merge-s25/budget-before.json --out artifacts/codex-dojlidy-merge-s25/budget-after.json

- Harness typologii na scalonym kodzie zmierzył Dojlidy 494 832 → 493 108 (LOD0) i 67 073 → 66 821 (LOD1). Zmieniono tylko cztery zmierzone sygnatury hali i K3. Wszystkie kamery mieszczą się w dotychczasowych limitach.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_dojbld_0185.py tests/gis/test_dojlidy_0242.py tests/gis/test_dojind_0196.py

- Pytest obu gałęzi, dodatkowe regresje elewacji/kamer, B-035, B-047 i cztery bramki budżetowe: 155 zaliczonych, 1 pominięty (brak lokalnej wygenerowanej mapy parapet_runoff).
- Następny krok: blender -b --factory-startup --threads 12 --python-exit-code 1 --python artifacts/codex-dojlidy-merge-s25/rosti/render.py

- Obejrzano 7 plansz Blender High/LOD0 clear i overcast, detale oraz LOD1 K3. Niezależny przegląd: PASS offline; P2 w URP do odbioru to ciemniejsza szyba LOD1 i subtelne fugi hali pod chmurami.
- Następny krok dla lidera: git merge --no-ff codex-dojlidy-merge-s25. Potem na swoim checkoutcie odtworzyć Dojlidy i odebrać kamery w Unity High zgodnie z raportem WYNIKI.md.

## B-094 — audyt źródeł
- ADR 0199 zamyka kalibrację zmierzchu. ADR 0123/0133/0146 opisują osobne odcinki Andersa. Próbki C60-047/048 dają mediany 41,6 i 40,4 m. W kaflu Maczka brak `lamp_rows.json`.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b094-lamps-s25/audit.py` — porównać próbki z osią i gotowymi instancjami.

- Dodano dwa jawne rzędy na C i na Maczka. Pozycje bazują na lokalnych ortofotomapach 0,25 m, a wyłączenia reguły dotyczą wskazanych jezdni głównych.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b094-lamps-s25/qa.py` — przepuścić dane przez etap lamp_rows na kopii instancji w pamięci, sprawdzić obrys jezdni i przygotować offline QA.

- Pytest zakończył się wynikiem 82/82. Odtworzenie etapu lamp na powierzchniach z GLB wykryło przesunięcie zachodniej stopy Maczka na jezdnię. Punkt autorski przesunięto w głąb pasa dzielącego na podstawie pomiaru podparcia.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b094-lamps-s25/qa.py`, potem `blender -b --factory-startup --threads 12 --python-exit-code 1 --python artifacts/codex-b094-lamps-s25/render.py`.

- Obejrzano po 2 kadry Blender High przed/po dla każdego odcinka w clear, overcast i night. Przygotowano pomiary rozstawu i przekroju jezdni; 17/17 podstaw ma jezdnię z obu stron. Ponowne pytest po korekcie: 82/82.
- Następny krok dla lidera po fali 20: `git merge --no-ff codex-b094-lamps-s25`. Do odtworzenia `bialystok-industrial-c` i `bialystok-maczka`. Komendy oraz pozy kontrolne są w WYNIKI.md.

## B-073 — tara naczepy i sztywność radialna

- Krok 1. Audyt potwierdził promień toczny 0,524 m, naciski solo 73/27 % bez paliwa oraz 7000 kg z pięciu elementów aktualnego JSON. ADR 0280 zmienia położenie tridemu na 7,63 m. W VRD brakuje porównania tary z wyposażeniem i sztywności 1,0e6 N/m z R3-125.
- Następny krok: `dotnet run -c Release --project tools/physics-runner/Runner -- --only park_flat_5min_comb --out artifacts/codex-b073-tyre-s25/runner` oraz weryfikacja kart źródłowych R3 i ADR 0280.

- Krok 2. Karta z ADR 0280 §7 podaje ok. 6160 kg standardowej firanki z rozstawem 7,63 m. R3-125 potwierdza 880,3 kN/m przy 850 kPa, a S7 daje warunkową sieczną ok. 1006 kN/m. Uzupełniono VRD i zakończono cztery bramki budżetowe (76/76).
- Następny krok: `dotnet run -c Release --project artifacts/codex-b073-tyre-s25/harness "-p:KamionRoot=$((Get-Location).Path)" -- artifacts/codex-b073-tyre-s25 (git rev-parse --short HEAD)` — porównać obecną konfigurację z wariantami 6500 kg i 880300 N/m.

- Krok 3. Runner .NET: bieżące dane, 6500 kg, 880300 N/m i oba parametry łącznie po 13/13 scenariuszy i 90/90 kontroli. xUnit 338/338. Dane gry pozostają wartościami roboczymi. Obejrzano oba wykresy PNG offline. Raport i dowody skopiowano do głównego katalogu artifacts. Brak kafli do redo.
- Następny krok dla lidera po fali 20: `git merge --no-ff codex-b073-tyre-s25`. Kontrolę PC High clear/overcast w DrivingLab wykonać pod slotem heavy poleceniami z WYNIKI.md.

## codex-b061-wallgates-s25
- Audyt zakresu: ADR 0196 i 0242 oraz kod potwierdzają przerwanie przy utracie ściany. ADR 0174 podaje pięć historycznych punktów. Bieżące QA ma trzy zgłoszenia w pasie trasy.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_dojind_0196.py -k wall_gate`.
- Implementacja: dwa przypadki utraty mocowania kończą się ostrzeżeniem z ID i lokalizacją. Testy bram 4/4. Przed zmianą oba przypadki przerwały generację modelu w pamięci.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/codex-b061-wallgates-s25/offline_qa.py after`.
- Odbiór offline: obejrzano elewacje testowe i halę przed/po, `ortho_tile` oraz pięć zbliżeń dróg. W czterech bramkach budżetowych 76/76, razem 100 zaliczonych i 1 pominięty. Raport i PNG w `artifacts/codex-b061-wallgates-s25/` w worktree i w katalogu nadrzędnym.
- Następny krok dla lidera: `git show 6280cade2`, następnie wspólne redo `bialystok-dojlidy` i High clear/overcast na `photo-P11-094` według `WYNIKI.md`.

## B-089 — horyzont i widzialność

- Audyt: ADR 0199 zamyka koralowy pas zmierzchu, a 0332 usuwa szary pas chmur Clear. W bieżących presetach nadal jest 20 km Clear oraz 8 km i przyziemny welon Overcast.
- Następny krok: `uv run --no-project python artifacts/codex-b089-sky-s25/qa.py` — porównać presety w tych samych kadrach offline oraz zmierzyć kontrast wzorców.

- Wdrożenie: Clear 40 km, Overcast 41 km bez aktywnego welonu przyziemnego. Zachowano skalibrowaną głębokość optyczną welonu chmur Clear oraz test działania warstwy z 0080.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Odbiór offline: cztery bramki budżetowe 76/76. Stałe EV100 15 i dwa kierunki. Na 2 km zachowany kontrast 67,62 → 82,23% Clear, 7,78 → 82,63% Overcast. Próbki kopuły Overcast w paśmie ±0,1° zachowują przewagę B nad R.
- Następny krok dla lidera: `git merge --no-ff codex-b089-sky-s25` po fali 20, po kontroli PC High clear/overcast przed i po według WYNIKI.md. Kafle do redo: brak.

- Przegląd `visual-critic`: PASS offline. Obejrzano cztery arkusze A/B i dwa archiwalne kadry 0332. Pozostaje odbiór rzeczywistej krawędzi terenu i pokładu chmur w URP.
- Następny krok dla lidera: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-b089-sky-s25`, potem próby PC High z WYNIKI.md.

## B-027 — wymiary D-19/D-20 i wysokość znaków

- Audyt: katalog R1 podaje 620 × 300 mm, ale generator nie rejestruje D-19/D-20. Montaż zwykłych zestawów używa przekroju drogi i wysokości stopy, a F-10 z override używa rzędnej rastra. Brakuje pomiaru nad gotowym chodnikiem.
- Następny krok: `rg -n 'sign_assembly|SurfaceTop|lower_edge_m' tools/worldgen/streetscape` — prześledzić montaż i wybrać kotwice do porównania offline.

- Wdrożenie: generator ma oba lica taxi na jednej płycie 620 × 300 mm. Zestawy reguł sprawdzają projekcję tarcz po przesunięciach, a F-10 używa rzędnej siatki pod tablicą. Przegląd 81 dostępnych migawek OSM bez D-19/D-20 i F. Dwa F-10 zapisano ręcznie w kaflu C.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_signs_pl_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — dodać regresję z siatką i pomiary z archiwum.

- Regresja odtwarza 3 przypadki montażu z trójkątów istniejącego eksportu i 2 kombinacje lic taxi. Wynik 5/5. Przejrzano plansze porównawcze oraz zakres korekty przy nachyleniu tarczy.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_signs_b027.py tests/gis/test_signs_pl_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — powtórzyć bramkę po poprawkach i zapisać raport.

- Odbiór offline B-027: 255 testów zaliczonych, 1 pominięty, cztery bramki budżetowe zielone. Izolowany eksport D-19 potwierdził oba materiały i 64/32 tris; raport, CSV i obejrzane PNG przekazano w artifacts/codex-b027-signs-s25.
- Następny krok dla lidera po fali 20: `git merge --no-ff codex-b027-signs-s25`, potem redo bialystok-industrial-c i kontrola PC High clear/overcast według WYNIKI.md.

## B-022 · rabata i spód wiaduktu

- Audyt: rabaty Bieżeństwa (w tym EC1) mają już profil krzewów z `agy-berberis-p1-s25` i skorygowany materiał z `877103cb3`. Putry nadal używa `bridge_soffit` bez `ground_bounce`. ADR 0144 stosuje odbicie od gruntu na wiadukcie Bieżeństwa.
- Następny krok: `rg -n 'bridge_soffit|ground_bounce' tools/worldgen game/Assets/_Project/World/Import/RegionImporter.cs` i wdrożyć odbicie tylko na spodzie przy Putry.

- Wdrożenie: autorski wybór `bridge_soffit_putry` w danych Putry. Istniejący beton dostaje odbicie od gruntu z ADR 0144. Regresja porównuje każdą siatkę przed i po oraz sprawdza odziedziczone parametry materiału.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_viaduct_underdeck.py tests/gis/test_b022_signs.py tests/gis/test_putry_b021.py tests/gis/test_streetscape_r6.py`.

- Kontrola użyć materiału: dodano wariant Putry do dwóch istniejących list pomijania spodu w audycie obwiedni i generatorze ścian terenu. Próba z dwoma specyfikacjami pomostów potwierdziła 4104/1448 trójkątów widoku/kolizji w obu wariantach.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P artifacts/codex-b022b-viaduct-s25/render_offline.py`.

- Odbiór offline: 109 testów GIS, w tym cztery bramki budżetowe, farba B-021, uchwyty B-022 i berberys. Ponowna próba klasyfikacji: 18/18. Obejrzano Blender clear/overcast przed i po oraz archiwalne plansze rabaty. Niezależny visual-critic: PASS offline. Mediana luminancji spodu w próbce sRGB 8 bit: clear 9,43 → 29,36, overcast 10,43 → 34,57.
- Następny krok dla lidera: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b022b-viaduct-s25/kontrola-lidera.ps1 -Stage Before`, potem po fali 20 `git merge --no-ff codex-b022b-viaduct-s25` i ten sam skrypt z `-Stage After`. Redo: `bialystok-industrial-c` (części Putry w `1_3`, `1_4`, `2_3`, `2_4`). WYNIKI.md w katalogu dowodów zadania.

## 03.12.2026 · B-066 i B-070

- Audyt: ADR 0016, 0059, 0061, 0072, 0083, 0087 i propozycja P5/P10. N-17 dotyczy korony kabiny. Bieżące clear ma globalny klip 1,8, overcast 0,7. Brak lokalnej korekty N-17; skrzynia nadal 4 / 4000 Nm.
- Następny krok: `dotnet run -c Release --project tools/physics-runner/Runner -- --no-multi --out artifacts/codex-owner-dec-truck-s25/physics-before` po dodaniu mocy poślizgu do CSV.

- B-066: generator prefabu oznacza powłokę kabiny we wszystkich LOD. Shader kompresuje najjaśniejsze partie lakieru na koronie przed LUT. Próg wejściowy pochodzi z bieżącej krzywej D23 po uwzględnieniu toe.
- Następny krok: `blender -b --factory-startup --python-exit-code 1 -P artifacts/codex-owner-dec-truck-s25/render_roof.py`.

- B-066: po iteracji ograniczono korektę do jasnego lakieru w ostrym słońcu. Blender na 65 345 pikselach korony: clear p99–p50 2,99 → 6,54 p.p., luma ≥97% 33,84% → 0%. Overcast 5,56 p.p. w obu wariantach.
- Następny krok: `pwsh -File artifacts/codex-owner-dec-truck-s25/downhill.ps1` i porównać energię poślizgu na trzech profilach drogi.

- B-070: limit 4 → 2 w definicji i wartości domyślnej, moment zostaje 4000 Nm (WORKING_VALUE). Porównano 4/4000, 2/4000 i 2/3400 na 0%, +6%, −6%. Przykład 40 t, +6%: 308,03 → 193,28 kJ przy zmianie biegu, a 3400 Nm daje 188,04 kJ. Runner zachował cztery zgłoszenia regresji przy 2/4000.
- Następny krok: `dotnet run -c Release --project tools/physics-runner/Runner -- --only launch_0_80_flat --update-golden --no-multi --out artifacts/codex-owner-dec-truck-s25/golden-flat` i analogicznie dla `launch_6pct_uphill_comb@laden40`; następnie pełne `dotnet test` oraz cztery bramki GIS.

- Dokumentacja: aneksy właściciela z 03.12 w ADR 0072 i 0004, odnotowane B w BACKLOG-S21 i OD-016. Runner odświeżył dwa golden CSV ruszania. Bramki GIS 76/76.
- Następny krok: `Get-Content artifacts/codex-owner-dec-truck-s25/dotnet-test.log -Tail 30`, sprawdzić różnice i skopiować dowody do wspólnego katalogu.

- Odbiór offline: xUnit 340/340 przed, 336/340 po, cztery bramki ruszania pozostawione z dotychczasowymi progami. W siedmiu goldenach odnotowano nową sekwencję startu lub samą preselekcję 4 → 2 przy hamowaniu. GIS 76/76.
- Następny krok dla lidera po fali 20: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-owner-dec-truck-s25/kontrola-lidera.ps1 -Stage Before`, następnie wariant After z nowym prefabem i próby jazdy z WYNIKI.md. Kafle do redo: brak.

## B-077 r2 — audyt wejściowy
- fb624f4bb mierzy 0,629 m/s w Unity i 0,209 m/s w runnerze. Kod Unity nadal używa sztywnego kontaktu PhysX. ADR 0158/0165/0228 oraz kryteria backlogu przeczytane. Kafle do redo: brak.
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Phase before -Visual -Platform PlayMode

- Własny przebieg bazowy Win64 PlayMode: 22/22. Odtworzono Δv 0,62909 m/s, wypadkową impulsu / krok 257,71 kN i szczyt pionowego nacisku siodła 72,11 kN w oknie 2,81–2,87 s.
- Następny krok: dotnet test -c Release tools/physics-runner/Tests

- Wspólny solver ADR 0165 i adapter Unity przekazują siłę oraz moment z poprzedniego kroku do siodła. Filtr PhysX działa tylko na próbkowanych punktach podparcia dla danej pary pudełko–jezdnia.
- Następny krok: dotnet test -c Release tools/physics-runner/Tests

- Próby obejmują 27 cm/42 km/h/40 t, pionowe obciążenie siodła, siłę i moment obu brył, teleportację oraz zrzut ADR 0228 i pionową ścianę.
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Platform EditMode

- Dopasowano pola geometrii do BodyBoxDefinition po pierwszej kompilacji .NET. CSV runnera zawiera moment kontaktowy obu brył i Δv z kroku 10 ms.
- Następny krok: dotnet test -c Release tools/physics-runner/Tests

- Odniesienie próby 27 cm używa aktywnego kontaktu nadwozia. Runner zmierzył 0,32 s najdłuższego odciążenia koła ciągnika zamiast 0,33 s z poprzedniego wariantu bez kontaktu.
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Platform PlayMode

- Pierwsze PlayMode po zmianie: krawężnik Δv 0,210 m/s, pionowy nacisk siodła 47,44–58,19 kN, wnikanie 14,57 mm. Zrzut 0,5 m oddał 38,7% energii i nie wznowił lotu. Rejestrator pomija listę punktów po wygaszeniu kontaktu, nadal mierzy impuls PhysX.
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Platform EditMode

- Win64 EditMode 5/5 i PlayMode 25/25, w tym brak alokacji, złożenie i lądowanie. High clear i overcast wyrenderowane przed i po (12 PNG).
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Platform Player

- Pierwsza kompilacja StandaloneWindows64 skompilowała skrypty playera, po czym etap scen zatrzymał brak prefabrykatu TRAKT. FBX kabiny jest lokalnie. Usunięto też ostrzeżenie API o przestarzałym RaycastHit.colliderInstanceID.
- Następny krok: pwsh artifacts/codex-b077b-contact-s25/qa.ps1 -Platform Player

- Wygenerowano lokalny prefab TRAKT. Build StandaloneWindows64 i przebieg WindowsPlayer: 24/24 PASS, w tym 27 cm (Δv 0,210 m/s), złożenie i lądowanie. Próba rampy jest dostępna w Edytorze (PlayMode 25/25).
- Następny krok: dotnet run -c Release --project tools/physics-runner/Runner -- --no-multi --out artifacts/codex-b077b-contact-s25/runner

- Odbiór B-077 r2 zakończony. WindowsPlayer Δv 0,20970 m/s przy bramce 0,35 m/s. W oknie uderzenia pionowe obciążenie siodła 47,44–58,19 kN, runner 48,93–58,23 kN.
- Testy: xUnit fizyki 338/338, runner 159 scenariuszy i 991 kontroli, nav-runner 119/119, cztery bramki budżetowe GIS 76/76. Obejrzano PNG High clear/overcast przed i po oraz wykres offline.
- Następny krok dla lidera po fali 20: git merge --no-ff codex-b077b-contact-s25. Kafle do redo: brak. Dowody w artifacts/codex-b077b-contact-s25/WYNIKI.md.

## B-077 r2 — integracja z main

- Rozwiązano konflikty Telemetry.cs i STATUS.md po scaleniu lokalnego main 3e87f0c55. Kolejność kolumn main zachowana, momenty kontaktu i Δv dopisane na końcu. Obie historie STATUS zachowane.
- Następny krok: `dotnet build -c Release tools/physics-runner/PhysicsRunner.sln`, potem `dotnet test -c Release --no-build tools/physics-runner/PhysicsRunner.sln`.

- Build Release całego PhysicsRunner.sln zakończył się bez błędów. Kompilator zgłosił jedno istniejące ostrzeżenie xUnit1031 w RobustnessTests.cs.
- Następny krok: `dotnet test -c Release --no-build tools/physics-runner/PhysicsRunner.sln`.

- xUnit Release 340/340, bez pominiętych. Cztery wskazane bramki budżetowe GIS 76/76 przez wgpy.cmd.
- Następny krok: `dotnet run -c Release --no-build --project tools/physics-runner/Runner -- --no-multi --out artifacts/codex-b077c-merge-s25/runner`.

- Pełny przebieg scenariuszy physics-runner: 161/161, 999 kontroli, w tym B-077, B-071, B-074 i B-080.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b077c-merge-s25/sprawdz-csv.py` i zapis WYNIKI.md.

- CSV porównano z pomiarami źródłowymi B-077/B-071/B-074/B-080. Wspólne porównywane wartości są identyczne. Krawężnik 27 cm przy 42 km/h i 40 t ponownie dał Δv 0,20917 m/s. Dowody i WYNIKI.md w artifacts/codex-b077c-merge-s25.
- Obejrzano archiwalne plansze B-077 r2 High clear i overcast. Bieżące sprawdzenie objęło .NET i GIS. Odbiór integracji w Unity pozostaje po stronie lidera. Kafle do redo z B-077: brak.
- Następny krok dla lidera: `git merge --no-ff codex-b077c-merge-s25`, potem pod slotem heavy `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter KerbStrikeParityTests`.

## codex-b097-cabin-s25

- ADR 0156, 0176 i 0232 oraz backlog runda 3 sprawdzone. Import lokalny ma oba banki kabiny. Domyślne nagrania wskazują próbki ADR 0156. Wybór B dotyczy syntezy.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b097-cabin-s25/audyt.py`.

- Audyt rozwiązał GUID-y obu banków i porównał próbki z ADR 0156. Nagrania 1800/2100: linia 10,7/10,6 dB, YIN 0,51/0,97. Synteza z lokalnego importu: 37,1/41,4 dB. Próbki przejścia i obejrzane wykresy w artifacts/codex-b097-cabin-s25.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tools/audio/tests`.

- Odbiór offline B-097 gotowy. Cztery bramki GIS 76/76 i testy audio 111/111 w osobnych przebiegach. Porównanie Git potwierdziło identyczne nagrania przed i po ADR 0232. Kafle do redo: brak.
- Następny krok dla lidera po przebudowie #12, pod slotem heavy: `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter ElevenLabsEngineAudioTests`. Następnie odsłuch Win64 zgodnie z WYNIKI.md.

## codex-truck-merge-s25
- Scalono lokalny main 31ed416e7. Zachowano oba wpisy STATUS i wszystkie kolumny telemetrii w uzgodnionej kolejności.
- Następny krok: `dotnet test -c Release tools/physics-runner/PhysicsRunner.sln`.

- Po scaleniu: xUnit 336/340, odtworzono cztery bramki znane z B-078. CSV i logi w artifacts/codex-truck-merge-s25/before.
- Następny krok: `dotnet build -c Release tools/physics-runner/Runner`, następnie trzy scenariusze launch dla obu mas.

- Rozdzielono cel obrotów ruszania od ograniczenia momentu ASR. Prognoza niskiego skip-shiftu na podjeździe używa prędkości drogowej i odcinka z otwartym sprzęgłem. TRAKT ma osobne tłumienie pochylenia kabiny.
- Następny krok: `dotnet run -c Release --project tools/physics-runner/Runner -- --no-multi --only launch_6pct_uphill_comb@laden40 --update-golden --out artifacts/codex-truck-merge-s25/golden`.

- Po poprawce wszystkie bramki scenariuszy przeszły. Jedyna porażka xUnit dotyczyła referencji ruszania 40 t na +6%. Wygenerowano ją runnerem po zaliczeniu 11/11 bramek. Zmiany zaczynają się po zwolnieniu hamulca.
- Następny krok: `dotnet test -c Release tools/physics-runner/PhysicsRunner.sln`.

- Odbiór offline: xUnit 340/340, sześć scenariuszy ruszania 65/65 kontroli, budżety GIS 76/76. Zweryfikowano kolejność i liczbę kolumn CSV we wszystkich próbkach oraz obejrzano trzy wykresy A/B.
- Próba 3400 Nm na prywatnych definicjach 65/65. Pozostawiono 4000 Nm WORKING_VALUE. Na +6% energia poślizgu po poprawce wynosi 52,03 kJ dla pustego i 219,74 kJ dla 40 t.
- Następny krok dla lidera: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-truck-merge-s25/WYNIKI.md`. Odbiór Unity Win64 pod slotem heavy.

## codex-b033-lod-s25

- Audyt odbioru B-033 na f34f666c8. B-035 r2 i reguły dojść ADR 0124 są w kodzie. Zacieki tynku nadal mają UV1 wyłącznie w LOD0, a miejsce na rząd kubłów jest sprawdzane punktowo.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Włączono w C wspólne współrzędne zacieków spod attyki w LOD0 i LOD1 oraz kontrolę pełnego rzutu rzędu kubłów. Bez nowych tekstur i przebudowy kafli. Bramki GIS wraz z ADR 0124 i 0171: 88/88, regresje B-033: 2/2.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u artifacts/codex-b033-lod-s25/audit.py` i oględziny obrazów offline.

- Dopisek ADR 0081 dokumentuje kodowanie UV1 i pełny rzut kubłów. Shader ogranicza próbkowanie LOD1 do głębokości maski. Obejrzano archiwalne pary B-035 i B-016 dla clear i overcast. Audyt C odtwarza pierwszy przebieg dróg w pamięci, z planem zjazdów przed eksportem.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u artifacts/codex-b033-lod-s25/render.py` po zapisaniu tabel z audytu.

- Audyt C daje 148 elewacji z maską LOD1 i 0 dodatkowych trójkątów zabudowy. Próbna reguła pełnego rzutu dopuszczała sześć wcześniej pustych posesji, więc zachowano dotychczasową kwalifikację rzędów. Odtworzenie na zapisanych kandydatach: 13 → 12 rzędów, 31 → 29 kubłów, 2 → 0 nałożenia na dojście lub utwardzenie.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_buildings_b033.py tests/gis/test_buildings_r8.py tests/gis/test_buildings_0171.py`.

- Odbiór offline gotowy. Pytest 90/90, obejrzane PNG clear/overcast i rzut AD8A. CSV obejmuje 209 stref wejść, w tym B2D9 bez dopasowania w siatce, oraz 98 stref z utwardzeniem blisko stóp stopni. Artefakty WYNIKI.md i UNITY-QA.md zawierają punkty do odbioru.
- Następny krok dla lidera po fali 20: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b033-lod-s25/UNITY-QA.md`. Redo dotyczy `bialystok-industrial-c`.

## codex-b042-dojlidy-s25

- Audyt wejściowy na ffb2fd3e6 potwierdził rząd latarni Y Kuronii z ADR 0179 w istniejącym eksporcie Dojlid. Warianty wiat losuje reguła 0162, a generator nie emituje progu. P12-072 wymaga sprawdzenia liczby i położenia fizycznych progów osobno od znaków.
- Następny krok: `Get-Content Data/Regions/bialystok-dojlidy/control_cameras_photo.authored.json` i porównanie pięciu kamer z instancjami oraz źródłami P11/P12.

- Inwentarz potwierdził 23 latarnie Y, 24 wiaty i brak A-11a w 64 zgodnych z manifestem chunkach. Wszystkie 8 pozycji P12-072 leży na północ od granicy regionu. Reguła Dojlid zastępuje jedną wiatę z `shelter=no` przez słupek D-15. Testy wyposażenia wraz z kontrolą płotu: 20/20.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -u artifacts/codex-b042-dojlidy-s25/replay-stop.py` i render przed/po.

- Odtworzono pozycję Żurawia/Borsucza NŻ na sieci dróg bez eksportu regionu. Słupek stoi 3,199 m od jezdni. Dodano kamerę `b042_zurawia_borsucza` i zachowano kolejność kotwic detali ulicznych przy zastąpieniu wiaty przez słupek.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_furniture_0162.py tests/gis/test_fab_details.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_pavements_0237.py`.

- Odbiór offline B-042 zakończony. Bramki GIS, wyposażenie, Fab i nawierzchnie: 164/164. Obejrzano pięć par P11 oraz przystanek przed/po w Blenderze clear i overcast. Review niezależny potwierdził czytelność D-15. Osiem pozycji P12-072 jest poza kaflem, sześć punktów OSM w Dojlidach wymaga pomiaru profilu i oznakowania.
- Następny krok lidera po fali 20: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b042-dojlidy-s25/UNITY-QA.md`. Redo regionu `bialystok-dojlidy`, bezpośrednia zmiana `5_1`.

## codex-b032-sbs-s25

- Audyt na 4bcdeaf8d: ADR 0140/0143/0161/0172 i eksport ADR 0246 dostarczają pozy wejściowe. Ocena D51 pochodzi z s16 i wymaga odświeżenia. Sprawdzę kalibrację na istniejących eksportach C i zdjęciach z cache.
- Następny krok: `blender -b --python artifacts/codex-b032-sbs-s25/render.py -- przed`.

- Odtworzono 6/6 zdjęć po rektyfikacji z sumami zgodnymi z rejestrem. Obejrzano rendery bazowe obu pogód z istniejących meshy High w Blenderze. Pomiar roboczy odróżnia problem dwóch tablic od dopasowania kadru.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-b032-sbs-s25/calibrate.py`.

- Skorygowano azymut i pochylenie czterech kamer na kotwicach zdjęcie/Blender, z zachowaniem intrinsics i pozycji ENU. Eksport ADR 0246 potwierdza 42 aktualne pozy w obu kopiach.
- Następny krok: `blender -b --python artifacts/codex-b032-sbs-s25/render.py -- po`.

- Obejrzano 12 zestawień obu pogód. Zapisano adnotacje związane z SHA oraz 6 ocen offline w rejestrze SBS. Tablica 149248 nadal zbyt szeroka w kadrze. D-1 obrócony według ADR 0161 i widoczny, z mniejszym rzutem lica niż na zdjęciu.
- Następny krok: `Get-Content artifacts/codex-b032-sbs-s25/pytest.log -Tail 30`, następnie przekazać WYNIKI.md i kontrolę High liderowi.

- Odbiór offline zakończony. Pytest 180 zaliczonych, 6 pominiętych przez warunek POSIX. Wszystkie cztery zestawy budżetowe zielone. Odtworzenie póz z overrides ma maks. odchylenie poniżej 0,05 mm i 8/8 poprawnych powiązań SHA.
- Następny krok lidera po fali 20: `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b032-sbs-s25/UNITY-QA.md`. B-032 nie wymaga redo kafli.

## codex-ecchimney-gen-s25
- Krok 1. Przeczytano reguły, ADR 0116 r3 i audyt. Trzy przypadki regresji wykazały nadmiarowy wpis `tris` dla obu kominów i brak walidacji manifestu. Raport `hero_buildings.applied` nie przekazywał `lod_nodes`.
- Następny krok po poprawce. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_ec_chimneys.py -k manifest`.
- Krok 2. Eksport zapisuje po jednym liczniku trójkątów na węzeł. `hero_buildings.applied` przekazuje `lod_nodes`, a manifest sprawdza jego zgodność z `tris`. Starsze raporty bez pola korzystają z długości `tris`.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_ec_chimneys.py tests/gis/test_landmark_prototypes.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Zestaw GIS zakończył się wynikiem 141/141. Świeże GLB porównane na tej samej specyfikacji są bajtowo identyczne. Obejrzano PNG offline `clear` i `overcast`. Wyniki i dowody są w `artifacts/codex-ecchimney-gen-s25/`.
- Następny krok dla lidera po przebudowie #12. `git merge --no-ff codex-ecchimney-gen-s25`, następnie ponowna generacja kafla `bialystok-industrial-c` i kontrola manifestu przed importem.

## codex-backlog-r5-s25 · rozpoznanie

- Przejrzano backlog, listy właściciela, wymagania #12 i raporty s25. Baza `49ca2f38c`. W kodzie potwierdzono wdrożone liczenie zjazdów i odświeżanie ETA z ADR 0168. Do kolejki trafią wyłącznie pozostałe zakresy z odbiorem offline.
- Następny krok: `rg -n 'hgv|GoalOffReach|--check' game/Assets/_Project/Core/Navigation game/Assets/_Project/UI/Navigation tools/docs` i dopisanie dziesięciu zleceń do BACKLOG-S21.

## codex-backlog-r5-s25 · kolejka WIP

- Dodano dziesięć pozycji z plikami, zakresem i kryteriami offline. B-101 i B-100 mają wspólny plik planera, więc kolejka ustala ich kolejność.
- Następny krok: `git diff --check 49ca2f38c HEAD` i zapis wyniku czterech bramek GIS do raportu.

## codex-backlog-r5-s25 · odbiór i przekazanie

- Sekcja zawiera 10 pozycji (wcześniej 0). Kontrola wykazała identyczną pozostałą treść backlogu i brak zmian poza `BACKLOG-S21.md` i `STATUS.md`. Cztery zestawy GIS zaliczone, 77/77. Raport i dowód w `artifacts/codex-backlog-r5-s25/`.
- Następny krok dla lidera: `git diff 49ca2f38c codex-backlog-r5-s25 -- docs/owner/BACKLOG-S21.md` i zlecenie próby spójności paczki #12.

## codex-pack12-s25
- Krok 1. Audyt backlogu, planu #12, ADR i testów dystrybucji. Obecne testy pokrywają osobno identyfikację danych, launchery i migawkę ODbL. Brak wspólnej próby rozpakowania obu wariantów i odrzucenia oferty z drugiego buildu.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist
- Krok 2. Baza dystrybucji 76/76. Dodana próba obu wariantów przeszła, ale cztery rozbieżności metadanych zostały błędnie przyjęte (4 FAIL / 1 PASS).
- Następny krok: poprawić walidację, następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist
- Krok 3. Paker sprawdza oba hashe deklarowane w build.json, krótki hash build-id.json i zgodność rewizji z paczką. Dodano przebieg kompatybilności z dopiskiem -dirty.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- Krok 4. Próba zakresu #12 potwierdziła 68 i 81 kafli. Pytest 159/159 (82 dist, 77 GIS). Odbiór offline zapisany w docs/owner/ODBIOR-12.md, PNG przed i po obejrzane, ZIP-y syntetyczne i WYNIKI.md w katalogu dowodów. Lista redo pusta.
- Następny krok (lider po integracji, w projekcie buildu): uv run --no-project python -B scripts/build12-scope.py --stage 2 --mode scenes --log <log-buildu> (dla wariantu 68 wybierz --stage 1), następnie uv run --no-project python -B scripts/package-windows.py <katalog-buildu> --dry-run

## codex-b100-cost-s25 · rozpoznanie WIP
- B-100 nadal otwarte w kodzie bazowym f44664ced. Planer waży pełne i częściowe odcinki geometrią, a parser już udostępnia długość KRTG. Odczytano ADR 0164 i 0358 oraz źródłową recenzję M28.
- Następny krok. `dotnet test -c Release tools/nav-runner/NavRunner.sln` i pomiar rzeczywistych plików KRTG.

- Audyt 81 zasobów KRTG v2 objął 17 439 krawędzi. Różnica przekracza 1 m dla 1 439 krawędzi, maksimum 9,25 m w dw669-starosielce. Stan bazowy xUnit 119/119 i zapis 36 tras wzorcowych.
- Następny krok. `dotnet test -c Release tools/nav-runner/NavRunner.sln --filter FullyQualifiedName~GraphLength` po dodaniu przypadków regresji.

- Planer waży odcinki długością KRTG i proporcją geometryczną. Heurystyka uwzględnia węzły i koszt końcówki. Porównanie 36 tras wykazało zgodne krawędzie i długości. Dodano regresje wyboru trasy, błędnych długości i obu kierunków.
- Następny krok. `dotnet test -c Release tools/nav-runner/NavRunner.sln` oraz cztery bramki GIS przez `wgpy.cmd`.

- Odbiór offline B-100. xUnit 129/129, GIS 77/77. A* i wyszukiwanie bez heurystyki dały identyczne koszty 36/36 tras. Obejrzano PNG G22. Maksymalna różnica czasu 1,072 s przy identycznej polilinii.
- Następny krok lidera po fali 20 i integracji B-101. `git merge --no-ff codex-b100-cost-s25`, potem `dotnet test -c Release tools/nav-runner/NavRunner.sln` i kontrola High według `artifacts/codex-b100-cost-s25/WYNIKI.md`. B-100 nie wymaga redo kafli.

## codex-b100b-merge-s25 · rozpoznanie

- B-100 jest na gałęzi zadania (`6783d6aac`). Lokalny `main` (`ecde02435`) zawiera B-101 i B-104, lecz kod planera nadal waży krawędzie długością geometrii. Przejrzano ADR 0164 i 0358 oraz oba raporty offline.
- Następny krok. `git merge --no-ff main` na `codex-b100b-merge-s25`, potem rozwiązać konflikt planera z zachowaniem obu zachowań.

## codex-b100b-merge-s25 · scalenie WIP

- Zachowano obie sekcje STATUS oraz wyjątek B-101 i kierunek startu w `RoutePlanner.cs`. Koszt startu pozostał proporcjonalny do długości KRTG. Próba wyjazdu z 200-metrowej polilinii o długości KRTG 80 m sprawdza teraz także koszt jej połowy.
- Następny krok. `dotnet test -c Release tools/nav-runner/NavRunner.sln` i `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/worldgen/navgraph/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b100b-merge-s25 · odbiór .NET i porównanie tras

- NavRunner Release 142/142. Runner zaplanował 36 tras bez rozbieżności wzorców i zmierzył 0 B GC. Audyt main i gałęzi na tych samych plikach potwierdził 36/36 zgodnych list krawędzi i polilinii oraz zgodne koszty A* i wyszukiwania bez heurystyki. Obejrzano schematy G22 clear i overcast. Pytest jest w toku.
- Następny krok. `Get-Content artifacts/codex-b100b-merge-s25/pytest.log -Tail 30`, następnie zapisać osobne wyniki navgraph i GIS w WYNIKI.md.

## codex-b100b-merge-s25 · przekazanie

- GIS 77/77. Navgraph 74/75. Jedyny błąd `test_region_file_is_reproducible` powtarza się osobno. Wejścia testu są zgodne z main. Lokalny KRTG v2 i eksport obliczony w pamięci różnią się punktami krawędzi 136 i 139 przy ul. Bitwy Białostockiej. Redo kafli dla zmiany kodu jest puste. Dowody zapisano w `artifacts/codex-b100b-merge-s25/`.
- Następny krok lidera po fali 20. `git merge --no-ff codex-b100b-merge-s25`. Po publikacji KRTG #12 uruchomić `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/worldgen/navgraph/tests` i odebrać ujęcia High zgodnie z WYNIKI.md.

## codex-b114-s25 · audyt zakresu

- D49 rozstrzyga B-114: A16 Low dla bramki 3. Kod wykrywa Mali-G57 jako Low. ADR 0113 zidentyfikował i usunął historyczny pakiet klatek CPU przy Bieżeństwa, a późniejszy APK `af2570fccd` przeszedł G3-A i G3-B. D73 odracza próby mobilne.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` i zapis dowodów historycznych do WYNIKI.md.

## codex-b114-s25 · status backlogu i archiwum

- Oznaczono B-114 jako zrobione w kolumnie s25. Obejrzano po jednej parze archiwalnych PNG z ADR 0113 dla Low clear i overcast. Skrypt A/B w `-DryRun` zaplanował dwa przebiegi G3-A (baseline i `glassfast-off`) na podstawie katalogu ADR 0241.
- Następny krok. `Get-Content artifacts/codex-b114-s25/WYNIKI.md` po zapisaniu wyniku GIS i skopiowaniu raportu z dowodami do wspólnego katalogu artefaktów.

## codex-b114-s25 · przekazanie

- GIS 77/77 w 114,83 s. WYNIKI.md i sześć dowodów zweryfikowano po skopiowaniu do `artifacts/codex-b114-s25/` w głównym katalogu. Świat #12 nie był mierzony; brak kafli do odświeżenia.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b114-s25`. Przy wznowieniu pomiarów telefonu wykonać oba przebiegi Low/30 zgodnie z WYNIKI.md i D73.

## codex-b148-s25 · reprodukcja offline

- Audyt `load_run`, `HANDOVER.md` i `artifacts/*/WYNIKI.md` nie wykazał wdrożenia B-148. Fixture dała 59 zaliczonych i 10 niezaliczonych testów. W 9 przypadkach wadliwy czas kończył się `PASS`, w 1 puste pole odrzucono bez wskazania kolumny i wiersza.
- Następny krok po wdrożeniu walidacji. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/pcperf/tests`.

## codex-b148-s25 · walidacja parsera

- `load_run` odrzuca wadliwy `frame_ms` oraz niepoprawne lub cofające się `t_s` przed rozgrzewką i statystykami. CLI zwraca 2 z numerem wiersza i kolumną. Równe `t_s` pozostają dopuszczalne z uwagi na zapis F4.
- Jeden przebieg offline zaliczył 146 testów (69 pcperf i 77 GIS). Następny krok po przygotowaniu dowodów. `Get-Content artifacts/codex-b148-s25/WYNIKI.md`.

## codex-b148-s25 · przekazanie

- Obejrzano PNG przed i po. Poprawna próbka z niedostępnymi licznikami nadal ma 666 klatek po rozgrzewce, p50/p95/p99 po 15 ms oraz `INCOMPLETE` z kodem 0. Dowody i raport są w `artifacts/codex-b148-s25/`. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b148-s25`. Kontrolny pomiar High/60 na playerze Windows opisano w WYNIKI.md.

## codex-b143-s25 · audyt modelu i historii

- `HANDOVER.md` i dotychczasowe `WYNIKI.md` nie dokumentują odbioru B-143. EditMode ma ogólne próby nagrzewania, obciążenia i stygnięcia, a runner .NET nie kompiluje jeszcze `CabInstrumentModels.cs`. Weryfikuję kontrakt istniejącego modelu bez zmiany kalibracji.
- Następny krok. `dotnet test tools/controls-runner/Tests/ControlsTests.csproj` jako pomiar bazowy, potem dopisać próby równowagi i granicy kontrolki.

## codex-b143-s25 · próby .NET

- 6/6 prób B-143 w runnerze fizyki. Równowagi 86/94°C, wejście na próg termostatu po 999/333 s od 7°C, stygnięcie z 94°C do 7,216°C po 6 h. Zadane 105°C daje ostrzeżenie, a po 1 s pełnego obciążenia daje 104,758°C. Błąd CS0246 w zastanym runnerze sterowania dotyczy typu UnityEngine.Color w podglądzie lusterka.
- Następny krok. `Get-Content artifacts/codex-b143-s25/dotnet-po.txt` do przygotowania wykresów z logu i raportu; następnie sprawdzić wynik pytest GIS.

## codex-b143-s25 · przekazanie

- GIS 77/77 w 146,09 s. Obejrzano oba PNG z próby offline; raport z logami i obrazami skopiowano do wspólnego katalogu artefaktów i sprawdzono SHA-256. Kod gry ma identyczne obiekty Git przed i po. Brak kafli do odświeżenia.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b143-s25`. Odbiór High clear i overcast na desce przy zadanym progu jest opisany w `artifacts/codex-b143-s25/WYNIKI.md`.

## codex-backlog-r7-s25 · rozpoznanie

- Baza `dd68625e4`, 153 identyfikatory. Przeczytano reguły, backlog rundy 6, HANDOVER, ADR oraz raporty startu, zleceń i pakowania. Zapis gry pozostaje w zakresie decyzji dla #11 z HANDOVER, więc temat obejmie wyłącznie dokumentację kontraktu.
- Następny krok. `rg -n 'PlanJob|EndTrip|DeliveryAvailable|WritePackage|write_package' game/Assets/_Project scripts tests/dist` i weryfikacja kandydatów w bieżącym kodzie oraz testach.

## codex-backlog-r7-s25 · kolejka i źródła

- Dodano B-154–B-173 i kolejkę TOP-20 do odbioru offline. Wskazano istniejące poprawki tras i pakowania jako zakres już pokryty. Nowe punkty odwołują się do konkretnych ścieżek wejścia i testów.
- Następny krok. `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist/test_package_windows.py`.

## codex-backlog-r7-s25 · weryfikacja offline

- Pytest przez `wgpy.cmd` 113/113, runner nawigacji .NET 144/144. Cztery problemy pakera odtworzone na syntetycznej paczce (B-170–B-173). Sprawdzono numerację 153 → 173 i obejrzano archiwalne kadry High clear i overcast. B-168 zawężono do granicy 1/2 min i ETA po potwierdzeniu istniejących testów zegara.
- Następny krok. `Get-Content artifacts/codex-backlog-r7-s25/kontrola-backlogu.txt` i publikacja zweryfikowanego raportu oraz dowodów w katalogu artefaktów zadania.

## codex-backlog-r7-s25 · przekazanie

- Opublikowano `artifacts/codex-backlog-r7-s25/WYNIKI.md` oraz 7 plików dowodowych we wspólnym katalogu zadania, z potwierdzeniem SHA-256 wszystkich kopii. GIS 77/77, paker 36/36, .NET 144/144. Kafle do odświeżenia po rundzie 7: brak.
- Następny krok lidera po publikacji #12. `git diff dd68625e4..codex-backlog-r7-s25 -- docs/owner/BACKLOG-S21.md STATUS.md`. Odbiór Windows i VQA High clear/overcast opisano w WYNIKI.md.

## codex-backlog-r8-s25 · rozpoznanie

- Baza `0d7d0e871`, 173 pozycje po rundzie 7. Sprawdzono reguły, ADR streamingu, grafiki i sterowania, HANDOVER oraz raporty m.in. polskich nazw klawiszy, lusterek i nocnego B-087. D101 odracza ruch AI do czasu odbioru ciężarówki.
- Następny krok. `rg -n 'Rebase|HiddenFor|LateUpdate|FixedUpdate|OnDeviceChange' game/Assets/_Project` i sprawdzenie nowych luk w ścieżkach wykonania oraz istniejących testach.

## codex-backlog-r8-s25 · kolejka i bramki

- Dodano B-174–B-193 i TOP-20 z kryteriami offline. GIS 77/77, .NET nawigacji 144/144, próba harmonogramu 6/6. Blender 4.2.16 sprawdził trzy eksporty kabiny. Obejrzano archiwalne pary High clear, overcast i noc z odbioru `codex-mirror-night-s25`.
- Następny krok. `git diff --check 0d7d0e871` oraz kontrola kolejki, wierszy i raportu w `artifacts/codex-backlog-r8-s25/`.

## codex-backlog-r8-s25 · przekazanie

- Backlog 173 → 193, wcześniejsze wiersze identyczne 173/173. Próba źródłowego `WiperDrive` potwierdza zależność fazy Fast od kroków. Po 12 s fazy 0,78125 i 0,859375 przy 13 parkowaniach w obu próbach. Raport i dowody w `artifacts/codex-backlog-r8-s25/`. Kafle do odświeżenia po audycie: brak.
- Następny krok lidera po publikacji #12. `git diff 0d7d0e871..codex-backlog-r8-s25 -- docs/owner/BACKLOG-S21.md STATUS.md`. Plan odbioru Win64 i VQA High clear/overcast w `WYNIKI.md`.

## codex-b178-s25 · rozpoznanie

- ADR 0003/0235, kod i historia wskazują próbę jednego szwu oraz PlayMode DK65-03 → DK65-04. W HANDOVER i raportach nie znaleziono dowodu powtarzanych pętli na nierównych kotwicach.
- Następny krok. `dotnet test tools/spawn-runner/Tests/Tests.csproj -c Release --filter FullyQualifiedName~FloatingOriginLoopTests` po dodaniu próby źródłowej.

## codex-b178-s25 · próba .NET

- Dodano dwa przypadki po 10 000 pętli na kodzie źródłowym gry. Spawn-runner 53/53. Dane syntetyczne ujawniły dryf cache trasy i pozy 1220,718 mm przy kotwicach ułamkowych, a kafel dołączony przy B osiągnął najwyżej 0,047363 mm błędu.
- Następny krok. `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b178-s25 · przekazanie

- GIS 77/77. Uzupełniono oba wiersze B-178. WYNIKI.md i obejrzane wykresy PNG przed/po są w `artifacts/codex-b178-s25/`. Graf ma 81 całkowitych kotwic poziomych. Kafle do odświeżenia z powodu B-178: brak.
- Następny krok lidera po publikacji #12. `git diff d47519bc8..codex-b178-s25` i kontrola istniejącego szwu. `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.WorldStreamingPlayModeTests.Dk65_03_To_04_RouteAutopilot_LoadsTheNeighbourAdditively`.

## codex-backlog-r9-s25 · rozpoznanie

- Baza `bcf9690c5`, 193 pozycje. Sprawdzono instrukcje, HANDOVER, ADR 0173/0281 i raporty fal 21–27, licencji, wydajności GIS oraz B-039. Przygotowanie fal, indeks licencji i wcześniejsze próby determinizmu mają już dowody.
- Następny krok. `rg -n 'manifest|cache|sha256|sorted' tools/worldgen/wave_preflight.py tools/worldgen/wave_inputs.py tools/worldgen/build_region.py` i weryfikacja nowych kandydatów w kodzie oraz testach.

## codex-backlog-r9-s25 · kolejka i próby

- Dodano B-194–B-213 oraz TOP-20. GIS 77/77. Próby źródłowe pokazały odrzucony CRLF, stary wynik ekstrakcji ZIP i ciche pominięcie nieznanego kafla. Obejrzano archiwalne pary High clear i overcast ze Starosielc.
- Następny krok. `git diff --check bcf9690c5` i kontrola numeracji, kolejki oraz plików dowodowych.

## codex-backlog-r9-s25 · przekazanie

- Liczba wpisów 193 → 213, wszystkie wcześniejsze wiersze zachowane. Budżety GIS 77/77. Dodatkowe testy 33 PASS, 1 FAIL w historycznym wzorcu tekstur ADR 0281 (brakuje field_bale_atlas). Zawężono B-207/B-209/B-211 po sprawdzeniu dowodów i potwierdzono stary bbox mozaiki ORTO. Raport i dowody w artifacts/codex-backlog-r9-s25, brak kafli do odświeżenia po audycie.
- Następny krok lidera po publikacji #12. `git diff bcf9690c5..codex-backlog-r9-s25 -- docs/owner/BACKLOG-S21.md STATUS.md`. Odbiór Unity opisano w WYNIKI.md.

## codex-b202-s25 · rozpoznanie

- Baza e02541328. Oba kroki GIS w CI nadal nakładają się. HANDOVER i raport codex-gis-speed-s25 potwierdzają optymalizację fixture, bez zmiany selekcji i odbioru B-202.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest tests/gis --collect-only -q` i porównanie selekcji unit, pełnej oraz not unit.

## codex-b202-s25 · podział CI

- Workflow wybiera unit i not unit w dwóch krokach, a oba wypisują 10 najwolniejszych operacji. Drugi krok nadal egzekwuje KAMION_LFS_REQUIRED i zależy od sukcesu pierwszego.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-b202-s25/proba.ps1` po przygotowaniu fixture i porównaniu list node ID.

## codex-b202-s25 · kolekcja pytest

- Kolekcja rzeczywistego zestawu GIS przez wgpy.cmd: unit 313, pełna 4263, not unit 3950. Porównanie list rozróżnia wielkość liter i potwierdza pełne pokrycie po podziale i 313 powtórzeń przed.
- Następny krok. `Get-Content artifacts/codex-b202-s25/porownanie.txt` po próbie skipów, LFS i błędów oraz ukończeniu czterech bramek budżetowych.

## codex-b202-s25 · odbiór selekcji i przypadków CI

- Porównanie XML JUnit przeszło dla sukcesu, błędu unit, błędu drugiego kroku oraz wymaganego LFS pozostawionego jako wskaźnik. W obu wersjach skipy raw i opcjonalnego LFS są zgodne. Obejrzano oba diagramy PNG. Zaktualizowano oba wiersze backlogu.
- Następny krok. `Get-Content artifacts/codex-b202-s25/pytest-budzety.txt -Tail 18` po zakończeniu biegu, a następnie publikacja WYNIKI.md.

## codex-b202-s25 · przekazanie

- Cztery bramki budżetowe GIS 77/77 w 73,89 s. WYNIKI.md zawiera listy node ID, JUnit, logi, obejrzane PNG i wyniki pomiaru syntetycznego. Brak kafli do odświeżenia.
- Następny krok lidera po publikacji #12. `git diff e02541328..codex-b202-s25 -- .github/workflows/ci.yml docs/owner/BACKLOG-S21.md STATUS.md` i weryfikacja dwóch kroków zadania GIS na pierwszym przebiegu CI po integracji.

## codex-backlog-r10-s25 · rozpoznanie

- Baza `d58acb6d8`. Przejrzano zasady, plan i odbiór #12, HANDOVER, backlog 1–9 oraz raporty paczki, HUD, audio i przewozów. Próba syntetyczna pakowania oraz wcześniejsza poprawka minimapy mają własne dowody. Pomiar #11 ma osobną klasyfikację informacyjną.
- Następny krok. `rg -n 'Active|Muted|Clear|Complete|Arriv|Warmup|Player-prev' game/Assets/_Project/UI/Navigation game/Assets/_Project/Core/Navigation scripts/collect-logs.ps1 tools/pcperf/pc_metrics.py` i sprawdzenie nowych przypadków przed wpisaniem kolejki.

## codex-backlog-r10-s25 · kolejka

- Dodano B-214–B-233 i TOP-20 z warunkami offline. Rozdzielono pierwszą jazdę, dostępność przewozu i sygnały diagnostyczne. Działanie playera #12 pozostaje `UNVERIFIED`.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, a po nim kontrola numeracji i PNG HUD.

## codex-backlog-r10-s25 · odbiór i przekazanie

- Budżety GIS 77/77. Zachowano 213 wierszy, dodano 20 unikalnych ID i odpowiadających zleceń. Katalog ma 13 deklaracji i 0 zatwierdzonych pomiarów. Próba walidatora PC przepuszcza wstępną kontrolę ważności przy uciętej próbie i luce 74,917 s. Obejrzano archiwalne PNG High clear i overcast, opisano kontrolę playera i Unity w WYNIKI.md.
- Następny krok lidera po publikacji #12. `git diff d58acb6d8..codex-backlog-r10-s25 -- docs/owner/BACKLOG-S21.md STATUS.md`. Kafle do odświeżenia po tym audycie: brak.

## codex-docs-merge-s25 · rozpoznanie

- Baza `e59425015`. Raporty potwierdzają wykonanie czterech zadań źródłowych. Żaden z czterech wierzchołków gałęzi nie jest przodkiem `HEAD`, a główna tabela zawiera stare wpisy dla tych zadań. Przed scaleniem tabela ma 233 wiersze z 233 unikalnymi ID.
- Następny krok. `git merge --no-ff --no-commit codex-b161-s25`, zachować `STATUS.md` z bieżącej gałęzi i przenieść wynik B-161 do tabeli głównej.

## codex-docs-merge-s25 · B-161

- Scalenie codex-b161-s25 w b760f1e09. Zachowano historię STATUS.md z bieżącej gałęzi i sekcje TOP-20 rund 6–10. W tabeli głównej przyjęto bieżący wynik źródłowy dla B-161.
- Następny krok. git merge --no-ff --no-commit codex-b183-s25

## codex-docs-merge-s25 · B-183

- Scalenie codex-b183-s25 w a409e0084. Zachowano historię STATUS.md z bieżącej gałęzi i sekcje TOP-20 rund 6–10. W tabeli głównej przyjęto bieżący wynik źródłowy dla B-183.
- Następny krok. git merge --no-ff --no-commit codex-b203-s25

## codex-docs-merge-s25 · B-203

- Scalenie codex-b203-s25 w 6e2812094. Zachowano historię STATUS.md z bieżącej gałęzi i sekcje TOP-20 rund 6–10. W tabeli głównej przyjęto bieżący wynik źródłowy dla B-203.
- Następny krok. git merge --no-ff --no-commit codex-b205-s25

## codex-docs-merge-s25 · B-205

- Scalenie codex-b205-s25 w 3bc0fd6ac. Zachowano historię STATUS.md z bieżącej gałęzi i sekcje TOP-20 rund 6–10. W tabeli głównej przyjęto bieżący wynik źródłowy dla B-205.
- Następny krok. cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/weather tests/scripts/test_doctor_offline.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## codex-docs-merge-s25 · odbiór i przekazanie

- Pytest przez współdzielony wgpy.cmd: 94/94 w 62,44 s (pogoda 11, doctor 6, budżety GIS 77). Rzeczywisty doctor -Offline zwrócił 0. Tabela 233 → 233 unikalne ID, TOP-20 rund 6–10 zgodne z bazą. Obejrzano PNG przed i po. Unity i generowanie kafli pozostawiono poza przebiegiem; lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12. W katalogu integracyjnym: git log --first-parent --oneline e59425015..codex-docs-merge-s25 i git diff --stat e59425015..codex-docs-merge-s25, następnie własna integracja i pwsh -NoProfile -File scripts/doctor.ps1 -Offline. Dowody i zakres przyszłego odbioru Unity w artifacts/codex-docs-merge-s25/WYNIKI.md.

## codex-b233-s25 · rozpoznanie

- Baza `2da74e3eb`. HANDOVER i ODBIOR-11 dokumentują odsłuch, a test EditMode liczy 100 pozycji, w tym dwa historyczne klucze B14. W raportach i nav-runnerze brak odtwarzalnej próby offline z usunięciem lub powieleniem klucza.
- Następny krok po dodaniu próby offline. `dotnet test tools/nav-runner/Tests/Tests.csproj --filter FullyQualifiedName~NavVoicePackTests`.

## codex-b233-s25 · próba offline

- NavVoicePackTests 3/3. PlanBand zwrócił 98 unikalnych kluczy. Manifest ma 100 wpisów, 100 sygnatur RIFF/WAVE i 100 zgodnych SHA-256. Kopie 99 i 101 wpisów wykryły odpowiednio brak i duplikat GPS_B02_01.
- Następny krok. `dotnet test tools/nav-runner/Tests/Tests.csproj`, potem `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b233-s25 · odbiór i przekazanie

- .NET 147/147, GIS 77/77. Obejrzano PNG przed mutacją i po dwóch mutacjach kopii. Raport i dowody w artifacts/codex-b233-s25. Import i odsłuch #12 pozostają UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12. `git show f3318ddf3 -- tools/nav-runner/Tests/NavVoicePackTests.cs`. Po integracji i zajęciu slotu heavy: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.NavVoicePlayer0328Tests`.

## codex-docs-merge3-s25 · partia 2

- Potwierdzono brak czterech gałęzi w historii i brak B-234–B-253 w tabeli głównej. Scalono codex-docs-merge2-s25. Dla B-227 zachowano odbiór kolektora, a dla B-228 odbiór procedury własnego logu. ODBIOR-12 i instrukcja zostały połączone przez Git.
- Następny krok. git merge --no-ff --no-commit codex-b219-s25

## codex-docs-merge3-s25 · B-219

- Zachowano oba aktualne wpisy B-219 i §2.5 z diagnostyką sterowania po remapie.
- Następny krok. git merge --no-ff --no-commit codex-b222-s25

## codex-docs-merge3-s25 · B-222

- Zachowano oba aktualne wpisy B-222 i §5.1 z czterema przypadkami anulowania GPS.
- Następny krok. git merge --no-ff --no-commit codex-b226-s25

## codex-docs-merge3-s25 · B-226

- Zachowano oba aktualne wpisy B-226 oraz procedurę i narzędzie do pomiaru pamięci po powrotach do Boot.
- Następny krok. git diff e542311bc..HEAD -- docs/owner/BACKLOG-S21.md; następnie przenieś tabele rundy 11 z WYNIKI.md.

## codex-docs-merge3-s25 · runda 11

- Przeniesiono dwa zestawy po 20 wierszy z raportu rundy 11. Główna część backlogu ma 253 ID, po jednym od B-001 do B-253. Zachowano priorytety robocze i warunki odbioru z raportu.
- Następny krok. cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/dist tools/pcperf/tests tests/blender tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## codex-docs-merge3-s25 · odbiór i przekazanie

- Pytest przez wgpy.cmd: 270/270 (dystrybucja 92, PC perf 92, Blender 9, budżety GIS 77). HUD .NET 16/16, walidacja eksportu kabiny CHECK PASS, składnia pc-metrics.ps1 poprawna.
- Zweryfikowano 233 → 253 unikalne ID oraz 40 wierszy rundy 11 względem raportu źródłowego. Obejrzano archiwalne PNG dla High clear i overcast oraz prób B-180. Kafle do odświeżenia: brak. Odbiór Unity i playera #12: UNVERIFIED.
- Następny krok lidera po publikacji #12. git log --first-parent --oneline e542311bc..codex-docs-merge3-s25. Procedury odbioru i dowody są w artifacts/codex-docs-merge3-s25/WYNIKI.md.

## codex-sbs-merge-s25 · rozpoznanie

- B-235 i B-237 są w historii gałęzi startowej `c6d5e5f1e`. B-236 i B-238 mają osobne odbiory offline, ale ich gałęzie nie są przodkami HEAD. Nie odnaleziono wspólnego odbioru.
- Następny krok. `git merge --no-ff --no-commit codex-b236-s25`

## codex-sbs-merge-s25 · B-236

- Połączono kompletność rundy B-235, kwalifikację po SHA B-236 i liczebności median B-237. W raporcie pozostaje historia D51.
- Następny krok. `git merge --no-ff --no-commit codex-b238-s25`

## codex-sbs-merge-s25 · B-238

- Dołączono blokady publikacji według atrybucji zdjęć oraz opis źródeł. Testy obu gałęzi Git połączył automatycznie.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_sbs_report.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## codex-sbs-merge-s25 · testy offline

- Pytest przez `wgpy.cmd` zaliczył 126 testów, w tym 49 raportu SBS i 77 budżetowych GIS.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B artifacts/codex-sbs-merge-s25/make-evidence.py`

## codex-sbs-merge-s25 · komunikat o rewizji

- Przegląd HTML pokazał, że komunikat o konflikcie deklarował dostępność arkuszy także przy blokadach atrybucji. Komunikat wskazuje teraz wstrzymanie trendu i dostępność zapisanych ocen D51.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_sbs_report.py` i ponowna kontrola HTML przed/po.

## codex-sbs-merge-s25 · przekazanie

- Obejrzano PNG raportu przed i po dla High-clear i High-overcast oraz wykaz rewizji i trendy. W próbce z konfliktem liczba porównanych par spadła z 14 do 8, a w obu stanach High opublikowano 1 z 3 plansz. Powtórny pytest SBS po korekcie HTML: 49/49.
- Dla lidera po publikacji #12. `git log --first-parent --oneline c6d5e5f1e..codex-sbs-merge-s25`. Dowody i komendy odbioru są w `artifacts/codex-sbs-merge-s25/WYNIKI.md`. Kafle do odświeżenia: brak.

## codex-b265-s25 · rozpoznanie

- B-265 otwarte. Poprawki Bokin i Osowca zmieniły wygląd podstaw, a generator nadal pobiera trzy próbki z jednej stacji i eksportuje jeden uproszczony obrys kolizji na podporę.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_beam_bridge_dw678.py` po wdrożeniu osadzenia i regresji.

## codex-b265-s25 · generator i regresje

- Osadzono korpusy, skrzydła, stopy i grodzice według ich obrysu. Podstawy High, Low i kolizji mają wspólne rzędne. Pięć zestawów pytest: 83/83.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B artifacts/codex-b265-s25/audyt.py C:/Users/matma/Documents/Claude/kamion/artifacts`.

## codex-b265-s25 · przekroje offline

- Obejrzano cztery PNG. W syntetycznej próbie prześwit pod stopą 1,25 m przeszedł w zagłębienie 0,57 m, a pod skrzydłem 1,60 m w zagłębienie 0,27 m. Bokiny: High 10 059 i Low 3 271, kolizja 80 → 240 trójkątów.
- Następny krok. `git diff --check 18edbd96a` i skopiowanie dowodów do katalogu zadania w głównym artifacts.

## codex-b265-s25 · przekazanie

- Odbiór offline zaliczony. Raport i dowody w artifacts/codex-b265-s25. Kontrola Unity oraz odświeżenie dw678-09 i dk65-grajewo-09 po #12 należą do lidera.
- Następny krok dla lidera. `git log --first-parent --oneline 18edbd96a..codex-b265-s25` i odbiór zgodnie z WYNIKI.md.

## codex-backlog-r13-s25 · rozpoznanie

- Przeczytano zasady, raporty rund 6–12, BACKLOG i wpis HANDOVER o rundzie 13. Ostatnie zgłoszone ID to B-273. Baza audytu 7cd23052c.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` oraz próby narzędzi offline.

## codex-backlog-r13-s25 · próby offline

- Cztery bramki GIS dały 77/77. Skompilowano oba runnery .NET. Próby potwierdziły sukces przy pustych selekcjach, utratę CSV przy zduplikowanym ID i pominięcie zmiany kąta przez CLI nawigacji. Parser PC dał PASS również dla syntetycznych kodów wyjścia 3 i −1.
- Obejrzano źródłowe pary B-066/B-067 na planszach High clear i overcast. Następny krok. Sprawdzić tabelę i liczbę pozycji w raporcie przez `rg -n '^\| B-2[0-9][0-9] \|' artifacts/codex-backlog-r13-s25/WYNIKI.md`.

## codex-backlog-r13-s25 · przekazanie

- WYNIKI.md zawiera B-274–B-293 i TOP-20. Testy ukończone: GIS 77/77, PC 92/92, nawigacja 147/147, fizyka 360/360. Blender potwierdził luki B-290–B-292. Zweryfikowano kopię 17 plików dowodowych; SHA-256 WYNIKI.md: 5b6427d92a58f2949ffabf37798c1607eb529aa2fccadc77b0856fe71d33709b.
- Następny krok dla lidera po #12. git log --first-parent --oneline 7cd23052c..codex-backlog-r13-s25 i przegląd tabel w artifacts/codex-backlog-r13-s25/WYNIKI.md. Kafle do odświeżenia: brak.

## codex-b274-s25 · rozpoznanie

- B-274 z rundy 13 nadal otwarte na bazie `f6acd79f1`. Raporty i HANDOVER odnotowują zgłoszenie. Runner pomija niedopasowane scenariusze w pętli, po czym zapisuje `ALL 0 SCENARIOS PASSED`.
- Następny krok. `dotnet build tools/physics-runner/Runner -c Release` i `pwsh -NoProfile -File artifacts/codex-b274-s25/proba.ps1 -Stan przed`.

## codex-b274-s25 · pomiar przed zmianą

- Selektor bazowy wykonał 2 próby i 16 kontroli, wariant 1 próbę i 8 kontroli. Nieznane ID, nieznany wariant i pusty katalog zgłosiły `exit 0`, 0 prób i zapisały `summary.md`. Dowód: `artifacts/codex-b274-s25/przed.log`.
- Następny krok po umieszczeniu walidacji przed zapisem. `dotnet build tools/physics-runner/Runner -c Release`.

## codex-b274-s25 · walidacja selekcji

- Runner wybiera scenariusze przed zapisem. Pusty wybór zwraca kod 2 i diagnostykę na stderr. Udokumentowano kontrakt CLI w `docs/PHYSICS_VALIDATION.md`.
- Następny krok. `dotnet build tools/physics-runner/Runner -c Release`, `pwsh -NoProfile -File artifacts/codex-b274-s25/proba.ps1 -Stan po`, `dotnet test tools/physics-runner -c Release` oraz cztery bramki budżetowe GIS przez wgpy.cmd.

## codex-b274-s25 · próby CLI po zmianie

- 5/5 prób odbiorowych CLI. Poprawne selektory: 2 próby / 16 kontroli oraz 1 próba / 8 kontroli. Każda z trzech pustych selekcji zwraca `exit 2` i nie tworzy katalogu wyników. Obejrzano PNG przed i po.
- Następny krok po zakończeniu uruchomionych bramek. `Get-Content artifacts/codex-b274-s25/test-dotnet.log,artifacts/codex-b274-s25/test-gis.log -Tail 8`, następnie raport i kopia dowodów.

## codex-b274-s25 · przekazanie

- Odbiór offline zaliczony: CLI 5/5, PhysicsRunner 360/360, cztery bramki GIS 77/77. Raport, logi i obejrzane PNG są w `artifacts/codex-b274-s25`. Zmiana dotyczy wyłącznie CLI. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12. `git show 961ec1b5e`, a po integracji `dotnet build tools/physics-runner/Runner -c Release` i `pwsh -NoProfile -File artifacts/codex-b274-s25/proba.ps1 -Stan po`.

## codex-tools-merge-s25 · codex-b244-s25

- Połączono dwa materiały B-244 z nachyleniem poprzecznym B-245 i warunkiem płaskiego terenu dla przeszkód.
- Następny krok: git merge --no-ff --no-commit codex-b251-s25.

## codex-tools-merge-s25 · codex-b251-s25

- Zachowano kontrolę sceny B-251, pokrycia B-224 i kodu wyjścia B-284. Dodano próbę prawidłowej sceny z uciętym oknem.
- Następny krok: git merge --no-ff --no-commit codex-b275-s25.

## codex-tools-merge-s25 · codex-b275-s25

- Jeden parser CLI, z zachowaną odmową wykonania pustej selekcji B-274 i walidacją nadpisań diagnostycznych.
- Następny krok: git merge --no-ff --no-commit codex-b276-s25.

## codex-tools-merge-s25 · codex-b276-s25

- Walidacja tożsamości CSV i duplikatów zwraca kod 2 przed utworzeniem wyjścia, z zachowaniem obsługi CLI.
- Następny krok: git merge --no-ff --no-commit codex-b277-s25.

## codex-tools-merge-s25 · codex-b277-s25

- Pokrycie wariantów i tryb diagnosticOnly z zachowaną walidacją selekcji i ID oraz tabelą czasów B-280.
- Następny krok: git merge --no-ff --no-commit codex-b279-s25.

## codex-tools-merge-s25 · codex-b279-s25

- Walidacja i kolejność zdarzeń działa razem z kontrolą wariantów, ID i selekcji.
- Następny krok: git merge --no-ff --no-commit codex-b282-s25.

## codex-tools-merge-s25 · codex-b282-s25

- Kontrola pustych i wadliwych wzorców tras zachowuje kontrolę kąta i obie grupy testów raportu.
- Następny krok: git merge --no-ff --no-commit codex-b283-s25.

## codex-tools-merge-s25 · codex-b283-s25

- Atomowy zapis po zaplanowaniu wszystkich tras i wspólna odmowa obsługi pustej listy tras.
- Następny krok: git merge --no-ff --no-commit codex-b285-s25.

## codex-tools-merge-s25 · codex-b285-s25

- Rezerwacja świeżego katalogu zachowuje metadane sceny i warunki błędu procesu w trybie NoParse.
- Następny krok: git merge --no-ff --no-commit codex-b286-s25.

## codex-tools-merge-s25 · codex-b286-s25

- Dodano klasyfikację zakłóceń w analizie serii PC oraz opis formatu i zachowanych kontroli pomiaru.
- Następny krok: git merge --no-ff --no-commit codex-b287-s25.

## codex-tools-merge-s25 · codex-b287-s25

- Analiza zachowuje okna zakłóceń z pliku i nowy dobór próbek, diagnostykę rangi oraz bootstrap modelu.
- Następny krok: git merge --no-ff --no-commit codex-b290-s25.

## codex-tools-merge-s25 · codex-b290-s25

- Inwentaryzacja siatek FBX w ciągniku i naczepie zachowuje dokładną kontrolę przecięć UV z B-291.
- Następny krok: dotnet test tools/physics-runner -c Release.

## codex-tools-merge-s25 · próby połączeń

- Pierwsza seria: fizyka 394, nawigacja 157, PC 124, wszystkie PASS. Dodano dwie próby wspólnej płaszczyzny B-244/B-245 oraz uwzględniono diagnostykę B-277 w tabeli czasu B-280.
- Następny krok: dotnet test tools/physics-runner -c Release.

## codex-tools-merge-s25 · kontrakt flag CLI

- Pierwsza próba PowerShell ujawniła sprzeczność: B-275 łączył poprawne nadpisania diagnostyczne z zapisem wzorców, który B-278 zabrania. Rozdzielono próbę poprawną, a odmowę sprawdzamy dla wszystkich nadpisań. GIS 77/77, dystrybucja 101/101, Blender 10/10 i pytest skryptów 6/6.
- Następny krok: pwsh -NoProfile -File tests/scripts/test-physics-runner-cli.ps1.

## codex-tools-merge-s25 · przekazanie

- 12/12 gałęzi w wymaganej kolejności, potwierdzono drugich rodziców. .NET fizyka 396/396 i nawigacja 157/157. Katalog runnera fizyki 170 przebiegów / 1057 kontroli, w tym B-244 i B-245. Pytest PC 124, dist 101, Blender 10, skrypty 6, bramki GIS 77, wszystko PASS.
- PowerShell: 81 oczekiwanych odmów CLI i jedno poprawne wywołanie, Gate 3 i syntetyczny worktree PASS. Blender: 2 poprawne FBX PASS i 4 oczekiwane odmowy. Obejrzano PNG offline przed i po oraz archiwalne High clear/overcast. Kafle do odświeżenia: 0. Unity i player do odbioru po #12.
- Następny krok dla lidera po publikacji #12: git log --first-parent --reverse --oneline 04048f6ac..codex-tools-merge-s25. Procedura Unity i dowody w artifacts/codex-tools-merge-s25/WYNIKI.md.

## codex-b302-s25 · rozpoznanie

- ADR 0328/0329 i raport rundy 14 przeczytane. Kod nadal zapisuje WAV i manifest przed zwróceniem błędu. W HANDOVER i raportach brak dowodu zamknięcia B-302.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/audio/test_gps_process_pack.py

- Próba przed zmianą: 4/4 przypadki naruszyły SHA banku po odmowie. Pokrycie obejmuje liczbę segmentów i tempo dla pełnego przebiegu oraz --only.
- Następny krok: git diff -- tools/audio/gps/process_pack.py

- Generator zapisuje w katalogu roboczym, zamyka odmowę przed publikacją, podmienia manifest na końcu i przywraca WAV przy błędzie podmiany. Regresje GPS 6/6 PASS.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

- Odbiór offline: GPS 6/6, GIS 77/77. Cztery odmowy zachowują SHA banku, cztery poprawione ponowienia publikują 4/4 wpisów. Obejrzano oba spektrogramy. Bank wydania 100/100 zgodnych SHA w odczycie.
- Następny krok dla lidera po #12: git log --first-parent --reverse --oneline 027bf9722..codex-b302-s25
- Dowody i procedura importu Unity: artifacts/codex-b302-s25/WYNIKI.md. Kafle do odświeżenia: 0.

### codex-review-main-s25 — zakres
- Brak raportu tej recenzji. Stan a2d29d219, baza 5df6d5e6745, 119 merge’ów (89 po pierwszym rodzicu). Bez Unity i regeneracji.
- Następny krok: `cmd /c C:UsersmatmaDocumentsClaudekamionscriptscli-jobswgpy.cmd -m pytest -q tools/pcperf/tests tests/dist`.

### codex-review-main-s25 — spójność ZIP
- P1: dwaj publikujący pod tą samą nazwą zwracali 0, ale manifest miał UnityPlayer.dll 9 B, a ZIP 20 B. Reprodukcja 1 FAIL przed zmianą, po zmianie cały pakowacz 60 PASS.
- Następny krok: `dotnet test tools/nav-runner/NavRunner.sln -c Release` oraz niezależne wyniki PC, audio, Blender i GIS.

### codex-review-main-s25 — przerwana publikacja i testy
- Przy błędzie podmiany manifestu poprzedni komplet mógł zostać częściowo nadpisany. ZIP jest publikowany po plikach towarzyszących. Testy blokady i odtworzenia poprzedniego kompletu przechodzą.
- Offline: GIS 77/77, fizyka 405/405 z osobnym TEMP, audio 138/138, trzy eksporty Blender PASS. Następny krok: `git diff --check a2d29d219..HEAD` i raport WYNIKI.md.

### codex-review-main-s25 — raport końcowy
- P1 ZIP poprawiony w dwóch commitach. Końcowy pytest 384/384 w UTF-8, raport obejmuje otwarte P2/P3, logi i PNG przed/po. Unity, świeże kadry i próba na buildzie #12 do odbioru lidera.
- Następny krok lidera po publikacji: `uv run --no-project python scripts/package-windows.py '<katalog buildu #12>' --dry-run`. Raport: `artifacts/codex-review-main-s25/WYNIKI.md`.

### codex-mainp2-fix-s25 — rozpoznanie
- Otwartych pięć wierszy P2. B-285 udostępnia wspólne argumenty PC, B-286 opisuje historyczne obciążenie, B-287 waliduje dopasowanie, B-150 dostarcza dwie sprawdzone migawki i wynik −0,45 m.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/pcperf/tests/test_sweep_contention.py


- Wznowienie serii sprawdza raport, wynik playera, tożsamość buildu, klasę i pełne argumenty. Próba PowerShell na 11 katalogach: 2 wznowienia, 9 archiwizacji przed próbą, 1/1 PASS. Bazowe testy kodowania 3/5, nav 187/187 w pojedynczej próbie.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/pcperf/tests/test_sweep_contention.py tools/pcperf/tests/test_sweep_analyze.py


- Analiza przecina okno po rozgrzewce z przedziałami obciążenia, zachowuje konserwatywny przedział wrappera dla starszych playerów i porównuje modele z filtrem i bez filtra. Kodowanie wyjścia podprocesu UTF-8. Próby analizy i wrappera 20/20.
- Następny krok: dotnet test tools/nav-runner/NavRunner.sln -c Release


- xUnit nav-runnera ma lokalną konfigurację JIT bez tieringu. Trzy pełne próby po zmianie po 187/187 bez ustawiania zmiennej środowiskowej. Wygenerowany Tests.runtimeconfig.json potwierdza ustawienie.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/physics/test_swept_path_gate3.py tests/physics/test_swept_snapshot.py


- Próg G3-A odnosi się do tolerancji 0,15 m i toru szerokiego. Dwie zweryfikowane migawki B-150: 13/14 → 14/14 każda przy −0,45 m środkiem pasa i +0,50 m szeroko. Historyczny limit −1,60 m zachowany.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/pcperf/tests tests/dist tests/blender tools/perf/tests tests/refs tests/scripts/test_doctor_offline.py


- Regresja wznowienia wykonuje faktyczne archiwizacje z atrapą wrappera (9 katalogów, 2 zachowane pomiary). Wrapper potwierdza uporządkowane znaczniki UTC. Próby ukierunkowane 21/21, GIS 77/77.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/physics/test_swept_path_gate3.py


- Strażnik uruchamia skrypt obok siebie. Wznowiono także zgodność z historycznym układem kopii w katalogu serii. Ścieżka repozytorium i archiwizacja nadal przechodzą regresję PowerShell.
- Następny krok: git diff --check ac4bb7c1b..HEAD i zapis WYNIKI.md z wynikiem trwającej próby G3.


- Porównanie bez filtra zachowuje kolejność losowania bootstrapu poprzedniego analizatora. Pełne narzędzia 400/400, aktualna migawka G3 14/14, końcowa regresja PC zaliczona.
- Następny krok: git diff --check ac4bb7c1b..HEAD, publikacja lokalnego raportu i weryfikacja gałęzi.

- Odbiór offline zakończony. G3 14/14 na zweryfikowanym eksporcie, −0,45 m środkiem pasa i +0,50 m szerokim torem. Narzędzia 400/400, końcowe PC 127/127, GIS 77/77. Raport i obejrzane PNG skopiowano do wspólnego katalogu dowodów.
- Następny krok dla lidera po publikacji #12: git log --first-parent --reverse --oneline ac4bb7c1b..codex-mainp2-fix-s25

### codex-dist-merge-s25 — rozpoznanie
- Stan przed integracją `8c49522bb`. Żadna z pięciu gałęzi nie jest przodkiem HEAD. Raporty źródłowe potwierdzają oddzielne odbiory offline.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/dist tests/scripts tools/pcperf/tests

- B-314: odbiór #12 wymaga Boot i DrivingLab obok ścisłej listy regionów. Baza przed scaleniem: 421/421.
- Następny krok: git merge --no-ff --no-commit codex-b316-s25

- B-316: licznik ścieżek i diagnostyka duplikatów działają wspólnie z kontrolą brakujących i nadmiarowych scen.
- Następny krok: git merge --no-ff --no-commit codex-b318-s25

- B-318: postbuild odrzuca zły log przed haszowaniem i zapisem. Zachowane testy liczników `--check`. Dodano przypadek listy uciętej przed kolejnym wierszem.
- Następny krok: git merge --no-ff --no-commit codex-b320-s25

- B-320: walidator i postbuild współdzielą parser scen i kanoniczne ścieżki Low. Zachowane funkcje zasilające pakowacz.
- Następny krok: git merge --no-ff --no-commit codex-b323-s25

- B-323: walidacja grafu i powiązań tras działa obok kontroli zgodności rosteru KNAV/KRTG. Zintegrowano pięć gałęzi z zachowaniem własnego STATUS.md.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/dist tests/scripts tools/pcperf/tests

- Odbiór offline PASS. Przed 421/421, po 454/454, w tym 377/377 narzędzi i 77/77 GIS. Próba postbuild zachowała 8/8 SHA w każdej odmowie, poprawny ZIP ODbL zachował SHA-256. Kafle do odświeżenia: 0. Dowody i WYNIKI.md w katalogu zadania.
- Następny krok dla lidera po publikacji #12: git merge --no-ff codex-dist-merge-s25

- r16 B-338: włączono codex-b338-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b336-s25`

- r16 B-336: włączono codex-b336-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b337-s25`

- r16 B-337: włączono codex-b337-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b343-s25`

- r16 B-343: włączono codex-b343-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b348-s25`

- r16 B-348: włączono codex-b348-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b350-s25`

- r16 B-350: włączono codex-b350-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b340-s25`

- r16 B-340: włączono codex-b340-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b339-s25`

- r16 B-339: włączono codex-b339-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b349-s25`

- r16 B-349: włączono codex-b349-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b346-s25`

- r16 B-346: włączono codex-b346-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b342-s25`

- r16 B-342: włączono codex-b342-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b341-s25`

- r16 B-341: włączono codex-b341-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b351-s25`

- r16 B-351: włączono codex-b351-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b344-s25`

- r16 B-344: włączono codex-b344-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b345-s25`

- r16 B-345: włączono codex-b345-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b352-s25`

- r16 B-352: włączono codex-b352-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b354-s25`

- r16 B-354: włączono codex-b354-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b353-s25`

- r16 B-353: włączono codex-b353-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `git merge --no-ff --no-commit codex-b347-s25`

- r16 B-347: włączono codex-b347-s25. Baza integracji: 334/334 w zestawie offline z bramkami GIS.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_region_catalog_0267.py tests/scripts tests/dist`

- r16: potwierdzono kolejność 19 merge commitów i 131/131 testów konfliktowych. Bazowy wgpy nie importuje soundfile; próba audio użyje pakietów z istniejącej pamięci podręcznej uv.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_region_catalog_0267.py tests/scripts tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- r16: pełny odbiór skryptów i bramek GIS 334/334 przed, 458/458 po. Kod wyjścia 0 w obu przebiegach.
- Następny krok: `& "C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1" -PythonArgs @("-B", "-m", "pytest", "-q", "tools/audio/tests", "tests/audio")`

- r16: oba katalogi audio 227/227 przez wgpy z pakietami z cache uv. Audyt potwierdził 48 funkcji testowych i 0 zmian w katalogach chronionych. Wygenerowano PNG z logów pytest przed i po.
- Następny krok: `git diff --check 1586800e2..HEAD` i odbiór PNG oraz WYNIKI.md.

- r16: odbiór offline zakończony. Obejrzano oba PNG. Raport WYNIKI.md i dowody w artifacts/codex-r16-merge-s25. Unity i player odłożone do odbioru lidera; 0 kafli do odświeżenia.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-r16-merge-s25`.

## codex-b355-s25

- Krok 1. Sprawdzono HANDOVER, raporty rund 16–17 i B-226, ADR 0266 oraz kod. B-355 jest otwarte. Pusty ślad, brak VRAM, pełne plateau i pełny wzrost zwracają bazowo 0. Tabela rozróżnia przypadki. Dowód w `artifacts/codex-b355-s25/przed.txt`.
- Następny krok po wdrożeniu. `pwsh -NoProfile -File artifacts/codex-b355-s25/proba.ps1 -Etap po`
- Krok 2. CLI zwraca 2 dla niepełnych danych. Cztery próby przed i po dały kody 0/0/0/0 → 2/2/0/0. Procedura B-226 opisuje kody, a test regresyjny sprawdza również oba wiersze tabeli Boot 0–3.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 3. Zaliczone 208/208 testów, w tym 77/77 GIS. Porównano logi CLI i obejrzano oba PNG. Raport i dowody skopiowano do głównego katalogu artefaktów i sprawdzono ich hashe. B-355 odebrane offline, pomiar playera #12 otwarty.
- Następny krok dla lidera po publikacji #12. `git diff 67afc2883..codex-b355-s25`, potem pomiar B-226 z procedury `docs/owner/B-226.md`.

## 2026-12-04 · codex-backlog-r18-s25
- Krok 1. Potwierdzono czystą gałąź na bazie 9294618e4. Przeczytano zasady, raport rundy 17 i wyznaczono zbiór porównawczy rund 10–17 oraz BACKLOG. Zakres obejmuje propozycje i próby offline.
- Następny krok: rg -n '^def |^class ' scripts tools/refs tools/audio tools/perf tools/telemetry tools/ui -g '*.py'
- Krok 2. Porównano kandydatów z raportami zadań, HANDOVER i ADR 0060, 0066, 0080, 0103, 0142, 0177, 0195, 0196, 0266, 0274, 0302, 0303, 0341. Przygotowano listę plików do prób na osobnych wejściach.
- Następny krok: & 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','artifacts/codex-backlog-r18-s25/proby.py')
- Krok 3. Odtworzono 20 zachowań B-376–B-395. Cztery bramki budżetowe GIS: 77 zaliczonych (70,76 s). Logi i sondy zapisane w artifacts/codex-backlog-r18-s25/.
- Następny krok: Get-ChildItem 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-hud-p3-s25','C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b033-lod-s25' -Filter WYNIKI.md
- Krok 4. Obejrzano cztery archiwalne plansze przed/po oraz wykres B-376. Raport z TOP-20, proponowanym wierszem ODBIOR-12, logami i obrazami przekazano do wspólnego artifacts/codex-backlog-r18-s25/. Zweryfikowano 20 unikalnych plików i zgodność kopii. Uruchomienia Unity i redo: 0.
- Następny krok dla lidera po publikacji #12: git log --first-parent --reverse --oneline 9294618e4..codex-backlog-r18-s25

## 2026-12-04 · codex-b384-s25
- Krok 1. Sprawdzono HANDOVER, raporty i kod oraz ADR 0002/0065/0066. B-384 otwarte. Próba bazowa w artifacts/codex-b384-s25/przed.txt potwierdziła m.in. CC BY pending review → texture_ok.
- Następny krok. Sprawdzić nową bramkę poleceniem `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q -p no:cacheprovider tests/refs`.
- Krok 2. Rozpoznawanie pełnych nazw, jawny status license_review_required w obu ścieżkach i kontrola odczytu starych manifestów. Macierz offline po zmianie zachowuje siedem znanych przypadków i blokuje sześć niejasnych lub niepełnych etykiet.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q -p no:cacheprovider tests/refs tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Zaliczone 139/139 testów, w tym 77/77 GIS. Obejrzano plansze PNG przed i po. Raport i sześć plików dowodowych sprawdzono po skopiowaniu do głównego katalogu artifacts/codex-b384-s25. Odbiór offline zaliczony, 0 kafli do odświeżenia.
- Następny krok dla lidera po publikacji #12. `git diff a12030427..codex-b384-s25`.

## 2026-12-04 · codex-navflaky-s25
- Krok 1. Baza a6a73784d zawiera 106d2a1bc (JIT bez tieringu w hoście xUnit). Wcześniejszy raport potwierdza 3 × 187/187, a późniejszy log lidera 08:20 pokazuje 186/187 bez nazwy niezaliczonego testu. Przeczytano ADR 0157 i 0168.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-navflaky-s25/serie.ps1 -Phase przed`.

- Krok 2. Baza z wyłączonym tieringiem dała 28/30 pełnych przebiegów. Próba 05: Tykocin_ComposeAndTileSwitchKeepCurrentRoundaboutUntilExit, 2552 B. Próba 21: Reroute_AtJunctionNode_StartsOnTheEdgeAlongTheHeading, 1304 B. Obie porażki na asercji 0 B.
- Następny krok. `dotnet run -c Release --project artifacts/codex-navflaky-s25/proba-licznika/Probe.csproj -p:ConcurrentGarbageCollection=true`, potem próba z `-p:ConcurrentGarbageCollection=false`.

- Krok 3. Wyłączono współbieżny GC w konfiguracji hosta xUnit. CoreCLR #134724 opisuje zawyżanie licznika alokacji podczas GC w tle. Pierwsze samodzielne próby po 512 okien na .NET 8.0.34 dały wyłącznie 0 B przy obu ustawieniach, więc lokalna atrybucja wymaga dalszej próby.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-navflaky-s25/serie.ps1 -Phase po`.

- Krok 4. Po zmianie 30/30 pełnych przebiegów po 187 testów. TRX potwierdza współbieżność z physics-runnerem we wszystkich przebiegach przed i po. Physics-runner 422/422 w obu fazach.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-navflaky-s25/proba-licznika.ps1` i cztery bramki budżetowe GIS przez wgpy.cmd.

- Krok 5. Na .NET 8.0.34 współbieżny GC dał 14/1024 wskazań 8112 B w pustym oknie, po wyłączeniu 0/1024. Kontrola 88 B: 1024/1024 w obu fazach. GIS 77/77. Obejrzano PNG przed i po, skopiowano i zweryfikowano raport oraz dowody w artifacts/codex-navflaky-s25. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git show d165c3ca3 -- tools/nav-runner`, następnie kontrola Unity opisana w WYNIKI.md po zajęciu slotu heavy.

## 2026-12-04 · codex-b396-s25
- Krok 1. Baza cbada7ece. Runda 19 i HANDOVER potwierdzają otwarte B-396. Kod 0 ufa deklaracji runnera, a ścieżki ADR 0051 i 0083 odfiltrowują tylko maski. Odczytano ADR 0010, 0051, 0083, 0261 i 0269.
- Następny krok. `pwsh -NoProfile -File tests/scripts/test-visual-qa.ps1 -Observe` na bazowym wrapperze.

- Krok 2. Próba bazowa zwróciła kod 0 dla starego obrazu, maski, kostki odbić, zrzutu lustra i pustego pliku. Zaliczyła też macierz bez jednej kombinacji. Oba znane wyjątki zamknięcia zaliczyły pełne zestawy.
- Następny krok. Wspólna kontrola w `scripts/visual-qa.ps1`, następnie `pwsh -NoProfile -File tests/scripts/test-visual-qa.ps1`.

- Krok 3. Wspólna kontrola porównuje dodatnią deklarację runnera z liczbą świeżych, niepustych głównych PNG. Tryb macierzy sprawdza każdą parę rozdzielczość–pogoda. Opis w aneksie ADR 0051.
- Następny krok. `pwsh -NoProfile -File tests/scripts/test-visual-qa.ps1`, następnie cztery bramki budżetowe GIS przez wgpy.cmd.

- Krok 4. 20/20 prób PowerShell i 77/77 bramek GIS. Przed zmianą oba wyjątki kończyły się kodem 0 także z kostką odbić zamiast drugiej kamery. Po zmianie oba zwracają kod 1 i wskazują 1/2.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-b396-s25/proba-png.ps1` i oględziny plansz High clear/overcast przed publikacją WYNIKI.md.

- Krok 5. Obejrzano dwie plansze 960×342. Na archiwalnych kadrach High clear i overcast kod 0 zmienił się na 1 przy 1/2 świeżych PNG. Raport i osiem plików dowodowych skopiowano ze sprawdzeniem SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git diff cbada7ece..codex-b396-s25`, potem przebieg Unity High clear/overcast z WYNIKI.md po zajęciu slotu heavy.

## codex-backlog-r20-s25

- Krok 1. Sprawdzono gałąź i bazę f610b78bc, zasady repozytorium, HANDOVER, backlog i indeks zgłoszeń rund 10–19. Baza zawiera scalenia B-396–B-402.
- Następny krok. `rg --files scripts tools | rg 'build|release|qa|audit|valid'` i próby offline na wybranych narzędziach.

- Krok 2. Próby Python odtworzyły skróconą tablicę ograniczeń, fałszywy PASS macierzy obrazów G3 i nadpisanie kolumny RAM w odczycie CSV. Zapisano log i dwie plansze z archiwalnych PNG.
- Następny krok. `pwsh -NoProfile -File artifacts/codex-backlog-r20-s25/proba-mux.ps1`, potem cztery bramki budżetowe GIS przez wgpy.cmd.

- Krok 3. `-MuxOnly` na syntetycznych MKV/WAV zwrócił 0 z poprawnym znacznikiem i po jego usunięciu. Po usunięciu średni poziom spadł z −21,1 do −91,0 dB. Obejrzano obie plansze próby listy kamer.
- Następny krok. Sprawdzić śledzone pliki tras i uzupełnić `artifacts/codex-backlog-r20-s25/WYNIKI.md` po zakończeniu pytest.

- Krok 4. Inwentaryzacja 81/81 tras wykazała zgodność list. Cztery bramki GIS przeszły 77/77 w 62,31 s. Opublikowano WYNIKI.md z B-403–B-406 oraz dowody, ze sprawdzeniem 12 sum SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git log --first-parent --reverse --oneline f610b78bc..codex-backlog-r20-s25` i wprowadzenie propozycji według WYNIKI.md.

## codex-b403-s25

- Krok 1. Audyt bazy 6a8ea3ecd, HANDOVER, raportów B-317/r20 i ADR 0011/0012 potwierdził otwarte B-403. Walidator sprawdza typ wartości, a importer przy różnicy długości zeruje tablicę limitów.
- Następny krok. Dodać regresję krótszej i dłuższej listy oraz uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py` na dotychczasowym walidatorze.

- Krok 2. Próby krótszej i dłuższej niepustej listy ujawniły błędny kod 0 w obu przypadkach. Wynik przed poprawką 24/26, w tym zaliczone zgodne wartości z null oraz pusta lista.
- Następny krok. Sprawdzić długość listy w `scripts/build12-scope.py`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Preflight porównuje punkty i ograniczenia, gdy lista ograniczeń jest niepusta. W diagnozie podaje ścieżkę i oba liczniki. Regresja 26/26.
- Następny krok. Inwentaryzacja `& $wg -B "$a/trasy.py"` oraz `& $wg -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, gdzie `$wg` wskazuje wgpy.cmd, a `$a` to `artifacts/codex-b403-s25`.

- Krok 4. Inwentaryzacja wykazała 81/81 zgodnych tras, a etap 1 i 2 preflightu przeszły z kodem 0 dla 68 i 81 regionów. Na kopii trasy C przy 1199 i 1201 limitach na 1200 punktów kod zmienił się z 0 na 1. Obejrzano cztery PNG.
- Następny krok. Sprawdzić `Get-Content artifacts/codex-b403-s25/pytest-dist-gis.log -Tail 12` po zakończeniu biegu, zapisać WYNIKI.md i skopiować dowody.

- Krok 5. Pełny przebieg 330/330 w 186,40 s, w tym dystrybucja 253/253 i cztery bramki GIS 77/77. Raport i dowody skopiowano ze sprawdzeniem SHA-256 do wspólnego katalogu zadania. Kafle do odświeżenia: 0. Odbiór Unity pozostaje do planowego importu po #12.
- Następny krok lidera po publikacji #12. `git log --first-parent --reverse --oneline 6a8ea3ecd..codex-b403-s25`, następnie preflight i kontrola WorldRoute oraz High clear/overcast według WYNIKI.md.

## codex-backlog-r21-s25

- Krok 1. Sprawdzono gałąź i bazę e7314689c, zasady repozytorium i poprzednie rundy 10–20. Baza zawiera scalenia B-403–B-406.
- Następny krok. `rg -n 'cab-lod0|cleanup-artifacts|crash-repro|regs_check' scripts tools/blender/truck tests docs/owner/BACKLOG-S21.md HANDOVER.md` i próby na kopiach wejść w katalogu dowodów.

- Krok 2. Odtworzono cztery luki. Preflight kabiny przyjął pusty plik i katalog, pomiar pary lamp ukrył przesunięcie o 200 mm, plan sprzątania zakwalifikował śledzony PNG, a test atrapą wykazał próbę startu playera po odmowie slotu.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/physics/test_truck_regs.py`.

- Krok 3. Pytest 84/84 w 57,97 s. Obejrzano archiwalne plansze High clear i overcast. Opublikowano WYNIKI.md z B-407–B-410, sprawdzono 11 sum SHA-256 i 22 odsyłacze. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git log --first-parent --reverse --oneline e7314689c..codex-backlog-r21-s25`, potem wprowadzenie propozycji i odbiór według WYNIKI.md.

## codex-b407-s25

- Krok 1. Audyt bazy 3b88f46d9, HANDOVER, raportów i ADR 0296 potwierdził otwarte B-407. Lokalny eksport binarny ma 17 644 652 B i wersję 7400. Skrypt sprawdza jedynie istnienie ścieżki.
- Następny krok. Odtworzyć przypadki na kopii za pomocą `pwsh -NoProfile -File tests/scripts/test-cab-lod0.ps1 -Observe`.

- Krok 2. Próby na kopiach wejść przed zmianą: 5/15. Kontrola akceptowała katalog, puste, obcięte i zablokowane wejście, a tryb Build skopiował FBX obcięty o 1 B.
- Następny krok. Wspólna kontrola binarnego FBX w `scripts/cab-lod0.ps1`, potem `pwsh -NoProfile -File tests/scripts/test-cab-lod0.ps1`.

- Krok 3. Wspólna kontrola nagłówka, granic sekcji i stopki FBX zwraca kod 2 dla wadliwego wejścia i eksportu tymczasowego. Regresja 15/15 po zmianie. Blender 4.2.16 odczytał rzeczywisty FBX 7400: 22 siatki, 107 641 wielokątów.
- Następny krok. Sprawdzić `Get-Content artifacts/codex-b407-s25/pytest-gis.log`, obejrzeć plansze PNG i opublikować `artifacts/codex-b407-s25/WYNIKI.md`.

- Krok 4. GIS 77/77 w 65,73 s. Obejrzano cztery PNG: wyniki prób przed i po oraz archiwalne ujęcia High clear/overcast. Raport i dowody skopiowano ze zgodnością SHA-256 10/10. Unity i pełny bake pozostają do odbioru. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git log --reverse --oneline 3b88f46d9..codex-b407-s25`, potem `pwsh -NoProfile -File scripts/cab-lod0.ps1 -Require` i DrivingLab High clear/overcast według WYNIKI.md.

## codex-backlog-r22-s25

- Krok 1. Sprawdzono gałąź i bazę 556fcc411, zasady repozytorium, HANDOVER, backlog i indeks zgłoszeń rund 10–21. Baza zawiera scalenia B-407–B-410.
- Następny krok. `rg -n 'exit|PASS|return|LASTEXITCODE' scripts/gate3-segment.py scripts/visual-qa-materials.ps1 tools/perf/src/perfgate/metrics.py` i próby offline na kopiach wejść.

- Krok 2. Próby offline potwierdziły 3 luki. Robocopy zwróciło 9, a paczka z 1/2 plików dostała wpis i SHA-256. Ślad kamery przed granicą 25 s przerywa obliczenie. Audyt pętli odczytał 0,000 wobec dwustronnego 1,500.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem obejrzeć PNG i zapisać raport.

- Krok 3. GIS 77/77 w 59,97 s i perfgate 11/11 w 2,47 s. Obejrzano trzy PNG, w tym archiwalne ujęcia przed i po w High clear/overcast. Opublikowano WYNIKI.md z B-411–B-413. Sprawdzono 10 sum SHA-256 i 17 odsyłaczy. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git log --first-parent --reverse --oneline 556fcc411..codex-backlog-r22-s25`, potem zlecenie trzech zadań i odbiór według WYNIKI.md.

## codex-b411-s25

- Krok 1. Audyt bazy 5298c8eb3, HANDOVER, instrukcji migracji i raportów potwierdził otwarte B-411. `Pack` usuwa poprzedni ZIP i pomija kod Robocopy. Runda 22 zarejestrowała kod 9, ZIP 1/2 i wpis SHA-256.
- Następny krok. Odtworzyć sukces i blokadę na syntetycznej kopii przez `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1 -Observe`.

- Krok 2. Próba na pełnym wejściu skryptu potwierdziła sukces 2/2 i obie błędne publikacje pod blokadą (1/2, SHA-256, kod 0). Nieudane powtórzenie nadpisało wcześniejszy ZIP.
- Następny krok. Sprawdzić kod każdego Robocopy przed kompresją, opublikować ZIP po zapisie i haszowaniu pliku tymczasowego, a potem uruchomić `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1`.

- Krok 3. Sprawdzanie kodów Robocopy działa dla zwykłej sesji i przy włączonych błędach poleceń natywnych. Kod 8 pod blokadą kończy skrypt kodem 1 przed publikacją. Poprzedni ZIP 2/2 zachowuje SHA-256, a po zwolnieniu blokady można go zastąpić.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem obejrzeć plansze dowodowe i opublikować raport.

- Krok 4. GIS 77/77 w 71,36 s. Obejrzano cztery PNG, w tym archiwalne plansze High clear i overcast. Raport i dowody opublikowano, 8/8 plików zweryfikowano przez SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git log --first-parent --reverse --oneline 5298c8eb3..codex-b411-s25`, po integracji `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1`.

## codex-backlog-r23-s25

- Krok 1. Baza b937f7cf2 zawiera B-411–B-413. Sprawdzono CLAUDE, zasady agentów, anti-slop, HANDOVER, backlog i raporty rund 10–22. Do prób wybrano walidację dopasowania wnętrza FBX, filtrowane pary SBS oraz odczyt niepełnej serii D83.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r23-s25/proby.py` oraz `blender -b --factory-startup --python-exit-code 1 --python artifacts/codex-backlog-r23-s25/proba-fbx.py` po przygotowaniu prób.

- Krok 2. Blender 4.2.16 potwierdził PASS przy 0 badanych wierzchołków wobec 24 600 w kontrolnym LOD1. SBS z filtrem i wymaganiem kompletu zwraca 0 przy 1/2 par, bez filtra zwraca 1. Brak lub urwany JSON metadanych jednej próby D83 blokuje oba podsumowania mimo 3 poprawnych prób.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem obejrzeć trzy PNG i zapisać WYNIKI.md.

- Krok 3. GIS 77/77 w 60,62 s i testy SBS/D83 14/14 w 3,53 s. Obejrzano trzy PNG, w tym archiwalne High clear i overcast. WYNIKI.md z B-414–B-416 oraz dowody w obu katalogach artifacts. Sprawdzono 13 zgodności SHA-256 i 23 odsyłacze. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git log --first-parent --reverse --oneline b937f7cf2..codex-backlog-r23-s25`, potem zlecenie trzech zadań i odbiór według WYNIKI.md.

## codex-b414-s25

- Krok 1. Audyt bazy 9d694f010, HANDOVER, raportów i ADR 0047/0343 potwierdził otwarte B-414. Przy 0 badanych wierzchołków `check_fit.py` nadal zwraca sukces, jeśli rama szyby jest poprawna.
- Następny krok. Po dodaniu prób FBX uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/blender/test_check_fit.py` na kodzie bazowym.

- Krok 2. Próby na Blenderze 4.2.16 odtworzyły dwa błędne sukcesy (sama kotwica i siatki pomijane przez filtr). Poprawne LOD1 dało 24 600/0, a próbka z penetracją została odrzucona przy 3/1503 i ułamku 0,002.
- Następny krok. Dodać warunek dla pustej próbki w `check_fit.py` i ponowić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/blender/test_check_fit.py`.

- Krok 3. Walidator zwraca kod 1, `pass: false` i pole `error` przy 0 badanych wierzchołków. Blender 4.2.16 potwierdził 4/4 prób po zmianie.
- Następny krok. Sprawdzić wynik `Get-Content artifacts/codex-b414-s25/pytest-gis.log`, obejrzeć plansze dowodowe i opublikować WYNIKI.md.

- Krok 4. GIS 77/77 w 59,75 s. Obejrzano trzy PNG. WYNIKI.md i dowody opublikowano, 16/16 kopii sprawdzono przez SHA-256. Świeże kadry Unity UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12. `git log --first-parent --reverse --oneline 9d694f010..codex-b414-s25`, a po integracji wykonać komendy odbioru z `artifacts/codex-b414-s25/WYNIKI.md`.

### codex-backlog-r24-s25 — przegląd zakresu
- Baza `07a0b01c6` zawiera scalenia B-414–B-416. Przejrzano reguły, backlog, HANDOVER i raporty rund 10–23. Do prób wybrano publikację i pomiary SBS oraz zakres czasu atrybucji PC.
- Następny krok po zapisaniu prób: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r24-s25/proby.py`.

### codex-backlog-r24-s25 — próby rozstrzygające
- Odtworzono trzy przypadki w trzech plikach. Odrzucony SBS nadpisał 1/3 plików publikacji, gradient zmienił się po edycji wykluczonych pikseli, a atrybucja z pustego okna zwróciła kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-backlog-r24-s25 — weryfikacja offline
- Cztery bramki GIS 77/77, testy SBS i atrybucji PC 138/138. Obejrzano dwie plansze z prób oraz archiwalne ujęcia Visual QA High clear i overcast. Świeże ujęcia #12 pozostają UNVERIFIED.
- Następny krok po zapisie raportu: `Get-Content artifacts/codex-backlog-r24-s25/WYNIKI.md -Encoding utf8`.

### codex-backlog-r24-s25 — raport gotowy
- `WYNIKI.md` zawiera B-417–B-419, kolejność i kryteria odbioru, propozycję do ODBIOR-12 oraz kontrolę po publikacji #12. Raport i dowody skopiowano do głównego katalogu artifacts, sprawdzono SHA-256 i odnośniki. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r24-s25/WYNIKI.md' -Encoding utf8`.

### codex-b417-s25 — audyt
- Baza `77389938e`. Raport rundy 24, HANDOVER i ADR 0111 potwierdzają otwarte B-417. `build_report` sprawdza duplikaty po kopiowaniu lub usuwaniu plansz przez `collect_run`.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py -k 'collision or distinct_runs'`.

- Regresja na kodzie bazowym: 6/6 wariantów kolizji nie spełnia odbioru, a kontrola dwóch różnych ID przechodzi. Próby obejmują kopiowanie i usunięcie planszy w High clear i overcast, również przy kolizji wielkości liter na Windows.
- Następny krok: przenieść kontrolę ID przed publikację i powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.

- Walidacja ID działa przed pierwszą operacją na wyjściu i wskazuje obie ścieżki. Zapisano regułę w ADR 0111. Testy SBS 148/148, w tym 6/6 regresji i kontrola dwóch poprawnych publikacji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Cztery bramki budżetowe GIS: 77/77 w 62,59 s. Testy SBS: 148/148 w 4,60 s. Próby wykonano offline.
- Następny krok po zapisie skryptu dowodowego: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b417-s25/proba.py`.

- Dowód na syntetycznych PNG High clear i High overcast: po odrzuceniu kolizji zmienia się 2/4 plików na bazie i 0/4 po poprawce. Obejrzano obie plansze, sprawdzono 10 kopii i 9 odsyłaczy. Odbiór Unity #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b417-s25/WYNIKI.md' -Encoding utf8`.

### codex-backlog-r25-s25 — zakres audytu
- Baza `52bbdafe8` zawiera scalenia B-417–B-419. Przeczytano reguły, anti-slop, raport rundy 24 i sekcję s25 w HANDOVER. Audyt obejmuje propozycje dla narzędzi offline.
- Następny krok: `rg -n '^def |^function ' scripts/check-build-scenes.py scripts/build12-scope.py scripts/gate3_evidence.py tools/licenses/stage_sources.py`.

- Odtworzono cztery luki na danych syntetycznych. Zapisano skrypt, pomiary i dwie plansze przed/po w katalogu dowodów worktree. Przeszukano 703 dostępne raporty WYNIKI według nazw narzędzi i objawów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Obejrzano cztery PNG: dwie próby syntetyczne i archiwalne pary High clear oraz High overcast. Testy: 77 GIS zaliczonych, 201 narzędziowych zaliczonych, 6 warunkowo pominiętych na Windows.
- Następny krok: `Get-Content 'artifacts/codex-backlog-r25-s25/proby.json' -Raw -Encoding utf8 | ConvertFrom-Json`, następnie dopisać kryteria odbioru i zweryfikować kopię dowodów.

- Opublikowano WYNIKI.md z B-420–B-423, czterema kryteriami odbioru offline i proponowanym wierszem do ODBIOR-12. W obu katalogach potwierdzono zgodność 11 plików dowodowych. Świeże kadry #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r25-s25/WYNIKI.md' -Encoding utf8`.

### codex-b420-s25 — rozpoznanie
- Przeczytano reguły, ADR 0261 i 0271, HANDOVER oraz raporty rundy 25 i B-312. B-420 w bazie `9a04ec2fd` pozostaje otwarty. B-312 zabezpiecza dane świata i `build-id.json`, a pakowacz pomija obie deklaracje SHA EXE.
- Następny krok po dodaniu odtworzenia: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_package_windows.py -k b420`.

- Dodano 13 regresji B-420. Przed poprawką 3 poprawne przypadki przeszły, a 10 testów nie przeszło, w tym obie podmiany po planowaniu i brak ostrzeżenia dla starszego buildu.
- Następny krok: `rg -n 'plan_package|expected_files|_write_zip' scripts/package-windows.py`, następnie włączyć sprawdzenie EXE w istniejący mechanizm planowania i zapisu.

- Pakowacz sprawdza format i zgodność zapisanych sum EXE, a przy tworzeniu tymczasowego ZIP-a weryfikuje bajty względem planu. Starsze buildy otrzymują ostrzeżenie w konsoli i manifeście. Odbiór B-420: 13/13 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist` oraz cztery bramki GIS.

- Odbiór offline: 266/266 testów dystrybucji i 77/77 bramek GIS. Obejrzano obie plansze PNG. Podmiana EXE 15 → 15 B po planie zmienia kod 0 → 2 i zachowanie produktów 0/3 → 3/3. Zweryfikowano 9 kopii i 10 odsyłaczy raportu. Odbiór #12 i Unity UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b420-s25/WYNIKI.md' -Encoding utf8`.

### codex-backlog-r26-s25 — zakres audytu
- Baza `aa2e1b42b` zawiera scalenia B-420–B-423. Przeczytano reguły, anti-slop, ADR 0261 i 0271, raport rundy 25 i wpisy s25 w HANDOVER. Zakres: wyłącznie propozycje potwierdzalne offline.
- Następny krok: `rg -n '^def |^function ' scripts/road-sky-metrics.py scripts/gate3-segment.py tools/pcperf/startup_trace.py scripts/check-build-scenes.py`.

- Odtworzono cztery luki: sprzeczne oświetlenie w manifeście G3, stary kadr na planszy audytu, `VALID` bez klatek po rozgrzewce i `NaN` w JSON ciemnych tonów. Przeszukano 708 dostępnych raportów WYNIKI według nazw narzędzi i objawów. Wyniki w `artifacts/codex-backlog-r26-s25/proby.json`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Obejrzano cztery PNG: dwie próby syntetyczne i archiwalne pary High clear oraz High overcast. Testy: 77 GIS zaliczonych, 175 narzędziowych zaliczonych i 6 warunkowo pominiętych na Windows.
- Następny krok: `Get-Content 'artifacts/codex-backlog-r26-s25/WYNIKI.md' -Encoding utf8`, zweryfikować odsyłacze i skopiować dowody do centralnych artifacts.

- Opublikowano WYNIKI.md z B-424–B-427, kolejką TOP-20 rundy 26 i propozycją wiersza do ODBIOR-12. Potwierdzono sumy 11 kopii i istnienie celów 25 odsyłaczy. Świeże kadry #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r26-s25/WYNIKI.md' -Encoding utf8`.

### codex-b424-s25 — B-424
- Przeczytano zasady, ADR 0246, HANDOVER i raport rundy 26. Kontrola kodu i wcześniejszych raportów potwierdziła otwartą lukę. Próba CLI w bazie przyjęła wszystkie 7 przypadków, w tym sprzeczne, brakujące i nierozpoznane `lighting`.
- Następny krok: `rg -n 'CAPTURE_SCHEMA|manifest.get|def verify_capture' scripts/g3_poses.py`.

- Dodano walidację `lighting` dla manifestu bieżącego schematu oraz regresje CLI. Po zmianie 3 zgodne próby dały kod 0, a 4 wadliwe kod 6. Szczegóły w `artifacts/codex-b424-s25/przed.json` i `po.json`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Odbiór offline zakończony: 158 testów zielonych, 6 warunkowo pominiętych. Obejrzano 3 PNG i zweryfikowano identyczne SHA PNG oraz logu między próbami. Skopiowano raport z dowodami do centralnych artifacts. Świeży odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b424-s25/WYNIKI.md' -Encoding utf8`.

### codex-backlog-r27-s25 — nowe luki offline
- Przeczytano zasady, raport rundy 26, HANDOVER i BACKLOG. Baza `c90d1c725` zawiera scalenia B-424–B-427. Sprawdzono indeks rund 10–26 i dopasowania w 713 raportach. Wytypowano trzy przypadki w pomiarze farby, porównaniu zacieków i parserze klatek mobilnych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r27-s25/proby.py`.

- Odtworzono trzy luki przy użyciu CLI. Kontrast: 1 → 0 kamer. Zacieki: 1 → 0 par. Czasy klatek: 16 → 80 ms przez drugi nagłówek `frame_ms`. Wszystkie wadliwe warianty prób zwracają kod 0. Zapisano JSON i dwie syntetyczne plansze.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Obejrzano cztery PNG: dwie próby syntetyczne i archiwalne pary High clear oraz overcast. Testy offline przez `wgpy.cmd`: 77 GIS i 104 narzędziowe zaliczone.
- Następny krok: `Get-Content 'artifacts/codex-backlog-r27-s25/WYNIKI.md' -Encoding utf8`, sprawdzić linki i opublikować dowody w centralnych artifacts.

- Opublikowano WYNIKI.md z B-428–B-430, TOP-20 rundy 27 i propozycją wiersza do ODBIOR-12. Potwierdzono sumy 11 kopii i istnienie celów 18 odsyłaczy. Świeże kadry #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r27-s25/WYNIKI.md' -Encoding utf8`.

### codex-b428-s25 — alias maski oznakowania
- Sprawdzono zasady, ADR 0049, HANDOVER i raporty. W bazie `e1a425aa6` klucz jest zajmowany przed `measure`, a B-357 obsługuje czarny asfalt. B-428 pozostaje otwarte.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py` po dodaniu prób aliasów.

- Dodano regresje CLI dla maski 99×100 i dwóch poprawnych aliasów. Na bazie test wadliwej maski odtworzył pusty wynik, 3 pozostałe testy przeszły.
- Następny krok: przenieść `seen.add(key)` po udanym pomiarze i powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py`.

- Klucz aliasu jest zajmowany dopiero po uzyskaniu wyniku. Na identycznych wejściach z wadliwą maską odzyskano 1 kamerę, 650/1520 pikseli i kontrast 2,0. Dwie poprawne pary oraz odczyty czarnego asfaltu dały identyczne raporty jak baza. Obejrzano 2 plansze i 2 archiwalne kadry High.
- Następny krok: sprawdzić wynik `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` i opublikować WYNIKI.md.

- Odbiór offline zakończony: 81 testów zaliczonych (4 narzędziowe, 77 GIS). Opublikowano WYNIKI.md z PNG, JSON i logami. Zweryfikowano sumy 10 kopii i cele 12 odsyłaczy. Odbiór High clear/overcast po publikacji #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b428-s25/WYNIKI.md' -Encoding utf8`.

### codex-backlog-r28-s25 — nowe luki offline
- Przeczytano reguły, ADR 0080/0266/0291/0355, raport rundy 27 oraz wpisy BACKLOG i HANDOVER. Baza `2827ab14d` zawiera B-428–B-430. Porównano rundy 10–27 i przeszukano 717 dostępnych WYNIKI.md pod kątem kandydatów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r28-s25/proby.py` po przygotowaniu wejść.

- Odtworzono trzy luki bez Unity. Zestawienie D3D uznaje `INVALID` z 0 klatek za kompletną stronę A/B. Brak `route-b` zmienia medianę RGB asfaltu ze 110/110/110 na 80/80/80 bez nazwania braku. Cichy WAV daje pozorny klik 0 ms zamiast 2,75 ms. Każdy wariant zwraca kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Obejrzano 5 PNG, w tym archiwum High clear i overcast z B-395 oraz wykresy po podmianie stuku. Foreground pytest przez wgpy.cmd: 77 GIS i 41 narzędziowych zaliczonych.
- Następny krok: `Get-Content 'artifacts/codex-backlog-r28-s25/WYNIKI.md' -Encoding utf8`, zweryfikować odsyłacze i skopiować dowody do centralnych artifacts.

- Opublikowano WYNIKI.md z B-431–B-433, TOP-20 oraz proponowanym wierszem ODBIOR-12. Sprawdzono sumy 15 kopii i cele odsyłaczy w raporcie. Odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r28-s25/WYNIKI.md' -Encoding utf8`.

### codex-b431-s25 — ważność pomiaru w zestawieniu D3D
- Reguły, ADR 0266/0291, HANDOVER i raporty rundy 28 oraz B-381 przeczytane. Kod nadal liczy INVALID do pokrycia. B-381 opiera rozpoznanie API na metadanych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py` po dopisaniu regresji B-431.

- Regresja na bazie: 6 zaliczonych, 2 nieudane. Jedyny D3D12 z INVALID i 0 klatek daje pokrycie D3D12=1 oraz exit 0.
- Następny krok: wdrożyć filtr w scripts/d3d-summary.py, powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

- Wdrożono filtr INVALID w pokryciu A/B i doprecyzowano ADR 0291. Pytest: 263 zaliczonych (w tym 8 D3D i 77 GIS). CLI: INVALID pozostaje w tabeli, exit 0 → 2. Ważny FAIL lub NO_BUDGET przywraca exit 0. Archiwum: D3D11=4, D3D12=4.
- Następny krok: obejrzeć PNG z wynikami i archiwum pogody, potem sprawdzić `Get-Content 'artifacts/codex-b431-s25/WYNIKI.md' -Encoding utf8`.

- Obejrzano 4 PNG: porównanie CLI przed/po i archiwum High clear/overcast. Opublikowano WYNIKI.md z logami oraz wejściami. Player i świeże VQA #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b431-s25/WYNIKI.md' -Encoding utf8`.

### codex-backlog-r29-s25 — nowe luki offline
- Baza `d54fcafa1` zawiera B-431–B-433. Przeczytano reguły, BACKLOG, HANDOVER, raport rundy 28 i porównano rundy 10–28. Wybrano do prób trzy różne narzędzia: dowody G3, pomiar klipów GPS i kalibrację kabiny.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r29-s25/proby.py` po przygotowaniu wejść.

- Odtworzono trzy luki. Dwa różne SHA-256 APK pod jedną nazwą dają 1 rekord i 0 ostrzeżeń. Cisza GPS daje 40 zn./s i dwie stałe NaN w JSON przy kodzie 0. Kalibracja akceptuje gain +99 dB przy wyliczonym -17,90 LUFS i -14,89 dBTP.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Pełny CLI G3 zwraca PASS także przy konflikcie SHA, przy 2/2 renderach i 2 unikalnych kadrach. Obejrzano 6 PNG. Pytest przez wgpy.cmd: 77 GIS i 43 narzędziowe zaliczone.
- Następny krok: `Get-Content 'artifacts/codex-backlog-r29-s25/WYNIKI.md' -Encoding utf8` i publikacja zweryfikowanej kopii dowodów.

- Opublikowano WYNIKI.md z B-434–B-436, TOP-20 oraz wierszem ODBIOR-12. Zweryfikowano SHA-256 40 kopii dowodów i cele 19 odsyłaczy. Odbiór świeżych kadrów i playera #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r29-s25/WYNIKI.md' -Encoding utf8`.

### codex-b434-s25 — tożsamość APK w dowodach G3
- Sprawdzono zasady, ADR 0245/0246/0260, HANDOVER, raporty i kod. B-434 otwarte. Sonda B-434 z rundy 29 na bazie 264275c1e daje PASS, kod 0, jeden rekord APK i 2/2 renderów mimo dwóch SHA-256.
- Następny krok: `rg -n 'discover_apk_info|write_md' scripts/gate3_evidence.py` i grupowanie przebiegów według nazwy oraz SHA-256.

- Zmieniono raport G3. Znane SHA-256 grupują wyniki pod nazwą APK, względne ścieżki rozróżniają przebiegi, a brak hasha pozostaje jawny. Konflikt daje FAIL/1, zgodne i historyczne wejścia PASS/0. Testy G3: 86 zaliczonych, 6 pominiętych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -rs -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Odbiór offline zakończony. Cztery bramki GIS: 77 zaliczonych. G3: 86 zaliczonych, 6 pominiętych przez warunek POSIX. Obejrzano PNG przed/po i archiwalne High clear/overcast. Arkusze CLI przed/po mają identyczny SHA-256.
- Opublikowano WYNIKI.md z wierszem ODBIOR-12. Wystąpienie konfliktu w archiwum #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b434-s25/WYNIKI.md'`.

### codex-backlog-r30-s25 — przegląd zakresu
- Baza 52223e38d zawiera już scalenia B-434–B-436. Przejrzano reguły, HANDOVER, BACKLOG i raporty rund 10–29. Wytypowano trzy przypadki do odtworzenia w różnych narzędziach offline.
- Następny krok: `New-Item -ItemType Directory -Force artifacts/codex-backlog-r30-s25` i przygotowanie sond na odczyt PNG, relację bufora GLB z BIN i stałą skalę GPU A/B.

- Sondy zakończone. Visual QA zaliczył ucięty PNG (2/2, kod 0), preflight zaakceptował bufor 40 B w BIN 36 B, a raport GPU zachował istotność dla trzech par z różną skalą. Dowody w `artifacts/codex-backlog-r30-s25/`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` i obejrzenie PNG.

- Weryfikacja offline: 77 testów GIS, 71 testów preflightu i GPU A/B, 20 prób wrappera Visual QA. Obejrzano cztery PNG, w tym obie archiwalne plansze High. Unity nie uruchamiano.
- Następny krok: `Get-Content -Encoding utf8 artifacts/codex-backlog-r30-s25/WYNIKI.md` po zapisaniu raportu, następnie publikacja i sprawdzenie hashy.

- Opublikowano WYNIKI.md z B-437–B-439, TOP-20, wierszem ODBIOR-12 i dowodami. Kopie i odsyłacze zweryfikowano. Odbiór artefaktów #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r30-s25/WYNIKI.md'`.

### codex-b437-s25 — integralność PNG Visual QA
- Przeczytano zasady, ADR 0051 i 0083, HANDOVER i raporty. B-437 jest otwarte. Wrapper z B-396 liczy świeże i niepuste pliki, a sonda rundy 30 wykazała akceptację obrazu uciętego do 33 B.
- Następny krok: `pwsh -NoProfile -File tests/scripts/test-visual-qa.ps1 -Observe` po dodaniu prób dla uszkodzonego kadru.

- Rozszerzono atrapę Unity o trzy warianty uszkodzenia PNG, oba wyjątki zamknięcia, macierz oraz uszkodzone pliki pomocnicze. Na kodzie bazowym wszystkie sześć przypadków uszkodzonych głównych kadrów błędnie daje kod 0.
- Następny krok: wdrożyć kontrolę IEND i odczyt pikseli, następnie `pwsh -NoProfile -File tests/scripts/test-visual-qa.ps1`.

- Wrapper sprawdza końcową sekcję IEND i odczyt pikseli przez systemowy dekoder Windows. Sześć wadliwych prób zmieniło kod z 0 na 1. Wynik wrappera po zmianie: 27/27. Uzupełniono ADR 0051.
- Następny krok: sprawdzić `Get-Content artifacts/codex-b437-s25/pytest-gis.log`, obejrzeć plansze przed/po i archiwalne PNG oraz opublikować WYNIKI.md.

- Odbiór offline: 27/27 Visual QA i 77/77 GIS. Obejrzano pięć PNG, w tym archiwalne High clear i overcast. Opublikowano WYNIKI.md i sprawdzono odsyłacze oraz SHA-256 dowodów. Świeże kadry #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b437-s25/WYNIKI.md'` i wykonać opisaną kontrolę High clear/overcast przed i po integracji.

### codex-backlog-r31-s25 — nowe luki offline
- Baza da452775f zawiera B-437–B-439. Przejrzano reguły, ADR 0051/0080/0260/0271/0276/0333, HANDOVER, BACKLOG i raporty rund 10–30. Wytypowano trzy przypadki w osobnych narzędziach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r31-s25/proby.py` po przygotowaniu sond CLI.

- Odtworzono trzy luki. Poza oknem obciążenie zmienia 0/2 na 2/4, duplikat kamery zmienia medianę asfaltu 110→80, a anonimizacja liczbowego loginu psuje JSON i skrót treści przy kodzie 0 w obu PowerShellach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_static_audit_cli.py tools/pcperf/tests/test_pacing_attribution.py tests/dist/test_collect_logs.py` i obejrzenie PNG.

- Weryfikacja offline: 147/147 w 103,45 s, w tym wszystkie cztery testy budżetowe GIS. Obejrzano cztery PNG: dwie plansze sond i archiwalne High clear/overcast z B-395. WYNIKI.md zawiera propozycje B-440–B-442, TOP-20 i kryteria odbioru.
- Następny krok: `Copy-Item -Path 'artifacts/codex-backlog-r31-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r31-s25' -Recurse -Force` i weryfikacja SHA-256 oraz odsyłaczy raportu.

- Opublikowano WYNIKI.md z B-440–B-442 i wierszem ODBIOR-12. W kopii dowodów potwierdzono zgodność 44/44 plików po SHA-256, 25/25 odsyłaczy i 4/4 ZIP-y kolektora. Artefakty #12 pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r31-s25/WYNIKI.md'` i zlecić B-440 → B-441 → B-442 według kryteriów.

### codex-b440-s25 — integralność logów po anonimizacji
- Sprawdzono HANDOVER, raporty i kolektor oraz ADR 0271 i 0276. B-440 pozostaje otwarte: kolektor zastępuje dowolny podciąg loginu, także w metrykach i identyfikatorach buildu.
- Następny krok: dodać próbę z izolowanym LocalLow, następnie `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_collect_logs.py -k anonymization`.

- Dodano sześć prób ZIP na izolowanym LocalLow. Baza zaliczyła 2, a 4 próby z kolizją loginu i skrótu zakończyły się błędem asercji na obu silnikach przy kodzie 0 kolektora.
- Następny krok: poprawić anonimizację i powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_collect_logs.py`.

- Kolektor maskuje całe nazwy, zachowuje tożsamość w [BOOT] i system.txt, ogranicza anonimizację JSON do wartości tekstowych i kopiuje liczbowy CSV bez przetwarzania. Pierwsze próby poprawki: 6/6.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Pierwszy pełny przebieg: 358/361. Trzy próby Windows PowerShell 5.1 wykryły, że jego ConvertFrom-Json zwraca jednoelementową tablicę inaczej niż PowerShell 7. Odczyt wartości tekstowej przez właściwość obiektu działa bez zależności od wypłaszczania tablic.
- Następny krok: powtórzyć pełny odbiór poleceniem z poprzedniego wpisu.

- Odbiór offline: 361/361 w 161,99 s, w tym 22/22 kolektora i 77/77 GIS. Z ZIP-ów wyprowadzono pomiar oraz plansze przed i po. Obejrzano cztery PNG, w tym archiwalne High clear i overcast. Kafle do odświeżenia: 0.
- Następny krok: `Get-Content -Encoding utf8 artifacts/codex-b440-s25/WYNIKI.md` po zapisaniu raportu, następnie skopiować dowody i porównać SHA-256.

- Opublikowano WYNIKI.md i dowody w artifacts/codex-b440-s25. Zweryfikowano 9/9 sum SHA-256 i 9/9 odsyłaczy. Odbiór paczki #12 i świeże kadry pozostają UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b440-s25/WYNIKI.md'` i wykonać kontrolę na paczce builda.

### codex-backlog-r32-s25 — nowe luki offline
- Baza 1d1da46d8 zawiera poprawki B-440–B-442. Przeczytano reguły, HANDOVER i BACKLOG oraz zestawiono rundy 10–31. Do prób wybrano licznik GC, komplet par masek i krótki klip głosu.
- Następny krok po zapisaniu sond: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r32-s25/proby.py`.

- Odtworzono trzy luki przez CLI. Cofnięcie licznika GC zmienia FAIL na PASS, zgubiona maska podnosi medianę kontrastu 2,5→3,0 przy kodzie 0, a 10 ms tonu zrywa raport GPS bez JSON.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tools/pcperf/tests/test_pc_metrics.py tests/scripts/test_paint_contrast.py tools/audio/tests/test_voice_qa.py` i obejrzenie czterech PNG.

- Odbiór offline: 183/183 GIS, PC i oznakowanie oraz 5/5 audyt głosu w osobnym procesie. Obejrzano cztery PNG. WYNIKI.md zawiera B-443–B-445, TOP-20, wiersz ODBIOR-12 i procedurę Unity dla lidera.
- Następny krok: `Copy-Item -Path 'artifacts/codex-backlog-r32-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r32-s25' -Recurse -Force` i porównać SHA-256 oraz odsyłacze.

- Opublikowano WYNIKI.md z B-443–B-445 oraz dowody. Zgodność 43/43 plików po SHA-256 i 25/25 odsyłaczy. Świeże kadry #12 UNVERIFIED. Unity, import i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r32-s25/WYNIKI.md'` i zlecić B-443, B-444, B-445 według kryteriów.

### codex-b443-s25 — ciągłość licznika GC
- W parserze brakuje walidacji `gc_count` przed odjęciem skrajnych próbek. HANDOVER i raport rundy 32 potwierdzają otwarte B-443. Sprawdzono kontrakt rejestratora i ADR 0266.
- Następny krok po dodaniu prób: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pc_metrics.py -k gc_`.

- Próby GC przed zmianą: 9 niepowodzeń i 2 zaliczone. Potwierdzono możliwość ukrycia kolekcji przez cofnięcie ostatniej próbki oraz akceptację cofnięcia w środku śladu i podczas rozgrzewki.
- Następny krok: wdrożyć walidację w `load_run`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pc_metrics.py -k gc_`.

- Walidacja wszystkich wierszy przy wczytywaniu `frames.csv` daje 11/11 prób GC. Odczyt dziesiętny wykrywa także ułamki zaokrąglane przez `float`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Pełny odbiór parsera PC i czterech bramek GIS: 279/279 w 122,21 s, kod 0.
- Następny krok po przygotowaniu skryptu dowodowego: `pwsh -NoProfile -File artifacts/codex-b443-s25/porownaj.ps1`.

- Porównano 6 wywołań CLI na tych samych trzech śladach. Kontrola 3 kolekcje i kod 1 w obu wersjach. Cofnięcie na końcu daje 0 → 2, a cofnięcie w środku 1 → 2. Obejrzano obie plansze CLI oraz archiwalne High clear i overcast.
- Następny krok po zapisie raportu: `Copy-Item -Path 'artifacts/codex-b443-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b443-s25' -Recurse -Force`.

- Opublikowano WYNIKI.md z wierszem do ODBIOR-12 i kopiami dowodów. Zweryfikowano 47/47 sum SHA-256 i 11/11 odsyłaczy. Odbiór playera #12 oraz świeże kadry pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b443-s25/WYNIKI.md'` i przeliczyć pełny zapis oraz dwie kopie z cofniętym licznikiem.

### codex-backlog-r33-s25 — nowe luki offline
- Baza 1c319090a zawiera scalenia B-443–B-445. Sprawdzono instrukcje, BACKLOG, HANDOVER i wykaz raportów rund 10–32. Do reprodukcji wybrano parametr bramki pamięci, skok prędkości z błędną próbką i obliczanie górnej połowy rozłącznych zacieków.
- Następny krok po zapisaniu sond: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r33-s25/proby.py`.

- Odtworzono trzy zmiany wyniku na tej samej wersji kodu. Limit NaN zamienia FAIL na PASS przy 6500 MB. Próbka NaN psuje medianę skoku prędkości. Wyrównanie dwóch rozłącznych smug w pionie zmienia top_share 0,50 → 0,25.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_stream_report_0273.py tests/scripts/test_route_jolt.py tests/scripts/test_runoff_ab.py`. Obejrzeć plansze prób oraz archiwalne High clear i overcast.

- Pytest przez wgpy.cmd: 129/129 w 63,58 s, w tym cztery bramki GIS i trzy zestawy tematyczne. Obejrzano cztery PNG. Sprawdzono nazwy narzędzi i objawy w 737 raportach, w tym w 23 rundach 10–32.
- Następny krok po zapisie raportu: `Copy-Item -Path 'artifacts/codex-backlog-r33-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r33-s25' -Recurse -Force` i zweryfikować kopie.

- Opublikowano WYNIKI.md z B-446–B-448, kolejką i kryteriami, wierszem ODBIOR-12 oraz kontrolą po publikacji #12. Zweryfikowano 24/24 sum SHA-256 i 20/20 odsyłaczy. Unity i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r33-s25/WYNIKI.md'` i zlecić trzy wiersze z kolejki.

### codex-b446-s25 — ważność limitu pamięci streamingu
- HANDOVER, raport rundy 33 i historia `scripts/stream-report.py` wskazują otwarte B-446. Przeczytano ADR 0273 i odbiór B-340. CLI przyjmuje limit przez `type=float` bez sprawdzania skończoności.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py -k memory_limit`.

- Regresja przed poprawką: 4 FAIL, 4 PASS. `nan`, `inf`, `-inf` po znaku `=` i `1e999` przechodzą parser. Osobny token `-inf` już daje kod 2 w argparse z nazwą flagi.
- Następny krok po walidacji argumentu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py -k memory_limit`.

- Walidacja `math.isfinite` odrzuca wadliwy limit przed odczytem wejść. Raport streamingu i cztery bramki budżetowe GIS: 128/128 PASS w 62,05 s.
- Następny krok po przygotowaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b446-s25/porownaj.py ab9cb2c05`.

- Porównano 16 wywołań obu wersji CLI na tym samym logu i obu CSV z rundy 33. Obejrzano dwie plansze z wynikami i oba archiwalne PNG High clear/overcast.
- Następny krok po zapisie raportu: `Copy-Item -Path 'artifacts/codex-b446-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b446-s25' -Recurse -Force` i porównać SHA-256.

- Opublikowano WYNIKI.md z wierszem B-446 dla lidera i porównaniem przed/po. Zweryfikowano 13/13 sum SHA-256 i 13/13 odsyłaczy. Unity i generowanie świata: 0 uruchomień. Kafle do odświeżenia: 0. Przejazd #12 i świeże kadry High pozostają UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b446-s25/WYNIKI.md'` i przeliczyć log i CSV jednego przejazdu zgodnie z raportem.

### codex-backlog-r34-s25 — przegląd zakresu
- Baza `8905e6df8` zawiera B-446–B-448. Przejrzano reguły, BACKLOG-S21, HANDOVER i indeks 741 raportów, w tym 24 rundy 10–33. Wybrano trzy osobne pliki do prób kontrolowanych.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r34-s25/proby.py`.

- Trzy pary syntetyczne potwierdziły luki. Plan scen 4 → 2 przy kodzie 0. Ucięty raport PC i ucięta maska przerywają swoje serie przed publikacją wyników. Zapisano wejścia, logi i PNG w katalogu dowodów worktree.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist/test_build_hygiene.py tests/dist/test_build12_region_scenes.py tools/pcperf/tests/test_sweep_analyze.py tests/scripts/test_hedge_metrics.py`.

- Pytest przez `wgpy.cmd`: 145/145 w 65,62 s, w tym cztery wymagane bramki budżetowe GIS. Obejrzano dwie plansze z prób i dwa archiwalne kadry High z ronda Bieżeństwa.
- Następny krok po redakcji raportu: `Get-Content -Encoding utf8 artifacts/codex-backlog-r34-s25/WYNIKI.md`.

- Opublikowano WYNIKI.md z B-449–B-451, kolejką, kryteriami offline i wierszem ODBIOR-12. Sprawdzono 50/50 sum SHA-256 i 23/23 odsyłacze w kopii raportu. Unity, player, import i build_world: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r34-s25/WYNIKI.md'` i zlecić B-449 jako pierwsze.

### codex-b449-s25 — odtworzenie
- Przeczytano D86, ADR 0235 i 0261. Raporty rundy 34, HANDOVER i kod nie wykazały wcześniejszej poprawki. Na atrapach DK65-03 komplet daje 4 sceny, a brak pełnej sceny High daje 2. W obu przypadkach kod 0 i 0 błędów.
- Następny krok: zmienić bramkę D86 i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/dist/test_build_hygiene.py tests/dist/test_build12_region_scenes.py`.

- Zmieniono preflight D86: porównuje sceny Tile z gotowym planem. Brak pełnego High przy istniejącym High Tile daje kod 1, 2 sceny w planie i 1 błąd. Komplet daje kod 0 i 4 sceny. Pytest: 135/135, w tym sceny #12 i cztery bramki GIS.
- Następny krok: udokumentować wyniki i obejrzeć plansze przed/po. Log testów: `Get-Content -Encoding utf8 artifacts/codex-b449-s25/pytest.log`.

- Opublikowano WYNIKI.md z wierszem B-449 dla lidera. Obejrzano 2 plansze z tych samych atrap przed i po poprawce. Sprawdzono 8/8 sum SHA-256 i 8/8 odsyłaczy. Unity i generowanie świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b449-s25/WYNIKI.md'` i wykonać ścisły odbiór logu, przejazd ze streamingiem High i kontrolę kadrów.

### codex-backlog-r35-s25 — przegląd
- Sprawdzono instrukcje, raport rundy 34, wcześniejsze kolejki i aktualne pliki. B-449–B-451 są już scalone w bazie tej gałęzi. Do odtworzenia wybrano trzy osobne pliki narzędzi odbiorowych.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-backlog-r35-s25/proby.py`.

- Odtworzono trzy luki. Streaming zmienia kod 1 na 0 po pominięciu CSV, oba eksporty Gate 3 zawierają 153 tokeny NaN przy braku R16, a kadr przewodów 96 × 1 daje pozorne 100% pokrycia.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_stream_report_0273.py tests/scripts/test_wire_gaps.py tests/gis/test_effective_graph_readers.py`.

- Pytest przez wgpy.cmd: 162/162 w 71,39 s, w tym cztery wymagane bramki budżetowe GIS. Obejrzano dwie plansze prób i dwa archiwalne kadry High kamery G3-B.
- Następny krok po zapisie raportu: `Get-Content -Encoding utf8 artifacts/codex-backlog-r35-s25/WYNIKI.md` oraz porównanie kopii dowodów.

- Opublikowano WYNIKI.md z B-452–B-454, kryteriami offline i wierszem dla ODBIOR-12. W kopii dowodów sprawdzono 25/25 sum SHA-256 i 21/21 odsyłaczy. Unity, player, import i build_world: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r35-s25/WYNIKI.md'` i zlecić B-452 jako pierwsze.

- Zweryfikowano eksport nazwy kamery w kodzie i użyto g3b_eye_s1482 dla nowych PNG. Polecenia PowerShell w WYNIKI.md przechodzą parsowanie, a kopia raportu ponownie przeszła kontrolę sum i odsyłaczy.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r35-s25/WYNIKI.md'`.

### codex-b452-s25
- Sprawdzono instrukcje, ADR 0273, HANDOVER i raporty. Na d5545df92 odtworzono lukę B-452. Z tym samym logiem i pamięcią pominięcie CSV dało 0, przy 12 przekroczeniach również 0, przy 13 przekroczeniach 1.
- Następny krok po wdrożeniu pełnego trybu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py`.

- Dodano --full-gate z wymaganymi CSV i limitem pamięci. Raport tekstowy i JSON podają tryb oraz dostępność oceny klatek. Zaktualizowano ADR i opis architektury. Testy parsera i bramki: 59/59.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Testy offline przez wgpy.cmd: 136/136 w 67,18 s. Zapisano próby CLI: brak argumentu (1 w pełnej bramce, 0 w diagnostyce i bramce częściowej), 12 → 0, 13 → 1, brak ścieżki → 1, CSV bez ważnych klatek → 1.
- Następny krok po zapisie dowodów: `Get-Content -Encoding utf8 artifacts/codex-b452-s25/WYNIKI.md`.

- Opublikowano WYNIKI.md z dwiema obejrzanymi planszami CLI, propozycjami statusów i procedurą odbioru #12. Sprawdzono 20/20 sum SHA-256, 18/18 odsyłaczy i składnię obu bloków PowerShell. Unity i generowanie świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b452-s25/WYNIKI.md'` i wykonać odbiór High z trzech plików jednego przejazdu oraz próbę bez --frames.

## codex-backlog-r36-s25
- Przeczytano reguły repozytorium i porównano rundę 35 z bazą `df270910a`. B-452–B-454 są już scalone. Zindeksowano 26 rund 10–35 i 749 dostępnych raportów.
- Następny krok: `rg -n 'audit_raw|reimport.complete|gpuQuery' scripts/gate3_evidence.py scripts/build-12.ps1 scripts/sysload-sampler.ps1` i próby różnicowe na odizolowanych wejściach.

- Odtworzono dwie luki. Preflight przekazuje build do atrapy zarówno dla poprawnego znacznika, jak i dla innej rewizji lub 0 B. Usunięcie audytu Gate 3 zmienia wynik FAIL/1 na PASS/0 przy tych samych dwóch kadrach.
- Cztery wymagane bramki GIS i testy powiązanych narzędzi: 201/201 w 69,66 s. Następny krok: `Get-ChildItem artifacts/codex-backlog-r36-s25 -Filter '*.png'`, obejrzeć plansze i kadry archiwalne, zapisać kolejkę i skopiować dowody.

- Opublikowano WYNIKI.md z B-455–B-456, kolejką, kryteriami offline i krokami odbioru po #12. Obejrzano 4 PNG. Sprawdzono 19 odsyłaczy, składnię 2 bloków PowerShell i zgodność SHA-256 27 plików dowodów. Unity, import i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r36-s25/WYNIKI.md'` i zlecić B-455, potem B-456.

## codex-b456-s25
- Przeczytano zasady, standard grafiki oraz raport rundy 36. Historia skryptu, HANDOVER i raporty nie potwierdzają wdrożenia B-456. Kod pomija pięć kontroli przy braku audytu i przerywa raport przy błędzie odczytu JSON.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b456-s25/proba-gate3.py przed` po przygotowaniu sondy.

- Sonda na tych samych dwóch archiwalnych kadrach daje przed poprawką PASS/0 bez audytu, FAIL/1 dla braku normalnych oraz wyjątki bez raportu dla uszkodzonego i nieczytelnego pliku.
- Następny krok: wdrożyć kontrolę wejścia i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gate3`.

- Raport zapisuje FAIL kontroli audit_input ze stanem i ścieżką pliku dla brakującego, nieczytelnego lub nieprawidłowego wejścia. Dodano regresje CLI, a testy renderów i APK otrzymały poprawny syntetyczny audyt.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Porównanie przed/po potwierdziło FAIL/1 z raportami dla trzech niedostępnych wejść audytu i identyczne SHA-256 dwóch kadrów oraz planszy dla przypadku braku audytu. Pierwszy pełny przebieg wykazał jedną próbę telefoniczną bez wymaganego audytu. Uzupełniono jej fixture.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q -rs tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- B-456 zaliczone offline: 170 passed, 6 skipped (testy g3_poses na POSIX), 0 failed. Obejrzano PNG przed/po w High clear i overcast. Sprawdzono składnię komend odbioru, odsyłacze i sumy kopii dowodów. Unity i generatory świata: 0 uruchomień, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b456-s25/WYNIKI.md' -Encoding utf8`, scalić gałąź i wykonać opisany odbiór Gate 3.

## codex-backlog-r37-s25
- Na bazie `aa0363103` sprawdzono 27 raportów rund 10–36, BACKLOG, HANDOVER i indeks 752 raportów. B-456 jest już scalone. Dwa nowe kandydaty dotyczą jednoznaczności telemetrii streamingu i ważności oceny budżetu przy wznowieniu D83.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r37-s25/proba.py` po przygotowaniu wejść.

- Odtworzono dwie odmiany błędnego PASS w pełnej bramce streamingu oraz zachowanie starego PASS przy wznowieniu D83, gdy ponowna ocena zmienia wynik na FAIL.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_stream_report_0273.py tools/pcperf/tests/test_pc_metrics.py tools/pcperf/tests/test_sweep_resume.py`.

- Opublikowano WYNIKI.md z B-457–B-458 i kryteriami odbioru po #12. Testy: 252/252 w 86,31 s. Obejrzano cztery PNG, sprawdzono 37 kopii SHA-256, 23 odsyłacze i składnię dwóch bloków PowerShell. Unity, player, import i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r37-s25/WYNIKI.md'` i zlecić B-457 przed B-458.

## codex-b457-s25
- Przeczytano reguły, standard grafiki, ADR 0273 i raport rundy 37. HANDOVER, raporty i historia kodu nie wskazują wdrożenia B-457. Oba czytniki CSV nadal przekazują zduplikowany nagłówek do DictReader.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b457-s25/proba.ps1 przed` po przygotowaniu sondy na kopiach wejść z rundy 37.

- Sonda na kopiach wejść potwierdziła przed zmianą kod 0 dla obu dokładnych duplikatów, zmienione wyniki 0 przekroczeń i 5000 MB oraz ciche nadpisanie prywatnego RAM z 4500 na 4100 MB.
- Następny krok: zmienić czytniki i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_stream_report_0273.py`.

- Walidacja odrzuca zduplikowane nagłówki używanych metryk, w tym warianty ze spacjami i BOM. 68 testów raportu streamingu zaliczonych. Sonda potwierdziła 6 odrzuconych wejść i zachowanie wszystkich 3 prób kontrolnych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- B-457 zaliczone offline: 145/145 w 66,86 s, w tym 77 testów z czterech wymaganych plików GIS. Zweryfikowano 9 prób pełnej bramki i obejrzano plansze przed/po oraz archiwalne kadry High clear i overcast. Unity i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b457-s25/WYNIKI.md'`, następnie ocenić kopię telemetrii z jednego przejazdu #12.

## codex-backlog-r38-s25

- Baza `0e1a1f38a`. Przeczytano reguły i raport r37. W bazie są już wdrożenia B-457 i B-458. Zindeksowano 28 raportów rund 10–37 i 755 raportów WYNIKI w udostępnionych artefaktach.
- Następny krok: `rg -n 'rejected_frames|rejected_working_set_samples|packs_errors' scripts/stream-report.py tests/gis/test_stream_report_0273.py` i próby różnicowe na danych syntetycznych.

- Próby różnicowe potwierdziły dwie luki. Pełna bramka streamingu daje 1 → 0 po utracie jednej próbki ponad progiem. Eksport ODbL przyjmuje powtórzony klucz tiles i zapisuje jego oryginalne bajty.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_stream_report_0273.py tests/dist/test_export_odbl_derivative.py tests/dist/test_package_windows.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Odbiór offline zakończony. 276/276 testów, 4 obejrzane PNG. WYNIKI.md z B-459 i B-460 oraz dowodami zapisany w worktree i skopiowany do katalogu centralnego. Unity, import i generatory świata: 0 uruchomień.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r38-s25/WYNIKI.md'` i zlecenie obu pozycji z TOP-20.

## codex-b459-s25
- Przeczytano reguły, ADR 0273 i raport rundy 38. HANDOVER, raporty i kod wskazują lukę otwartą. Na bazie a9ca0a11b obie mieszane próby i oba ucięte wiersze dały kod 0 w pełnej bramce.
- Następny krok po zmianie warunku pełnej bramki: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_stream_report_0273.py`.

- Pełna bramka odrzuca utratę próbek frame_ms lub working_set_mb i podaje wejście, pole oraz licznik. Testy raportu streamingu: 73/73.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Sonda CLI przed i po potwierdziła 4 zmiany kodu 0 → 1 oraz zachowanie statystyk we wszystkich 7 próbach. Cały zestaw pytest: 150/150 w 64,85 s.
- Następny krok po obejrzeniu PNG i zapisaniu raportu: `Get-Content -Encoding utf8 artifacts/codex-b459-s25/WYNIKI.md`.

- Obejrzano plansze przed/po oraz archiwalne kadry High clear i overcast. Raport WYNIKI.md i dowody zapisano w dwóch lokalizacjach. Unity i generatory świata: 0 uruchomień, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b459-s25/WYNIKI.md'` i odbiór kopii telemetrii zgodnie z raportem.

## codex-backlog-r39-s25 · rozpoznanie
- Baza 1a953a5e2. Przeczytane reguły, anti-slop, raport r38, HANDOVER i kontrakty PC, streamingu oraz dystrybucji. B-459 jest w bazie, B-460 figuruje jako osobne zlecenie.
- Następny krok: `rg --files scripts -g '*.py'` i porównanie narzędzi z wcześniejszymi rundami.

## codex-backlog-r39-s25 · odtworzenie
- Przeszukano 757 raportów, w tym 29 rund 10–38, BACKLOG i HANDOVER. B-461: process.csv 90 → 89 próbek przy liczniku 90, szczyt 7600 → 1200 MB i FAIL → PASS. B-462: usunięcie jednego pliku albedo daje 1 → 0 zbadanych materiałów i FAIL → PASS przy tych samych kadrach.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tools/pcperf/tests/test_pc_metrics.py tests/gate3`.

## codex-backlog-r39-s25 · odbiór i publikacja
- Obejrzano obie plansze z archiwalnym High clear i overcast. Testy: 189 GIS/PC i 93 Gate 3 zaliczone, 6 pominiętych. Opublikowano WYNIKI.md i dowody w obu katalogach. Unity, import i generatory: 0. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r39-s25/WYNIKI.md'` i zlecenie B-461 oraz B-462 zgodnie z kolejką.

## codex-b461-s25 · rozpoznanie
- Przeczytano reguły, ADR 0266 i raport r39. HANDOVER, raporty i kod wskazują lukę otwartą. Zapisano sześć prób bazowych CLI na gałęzi 235aafe8d. Ucięty ślad 89/90 zalicza bramkę mimo usunięcia szczytu 7600 MB.
- Następny krok po wdrożeniu kontroli licznika: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py`.

- Parser porównuje próbki z licznikiem wrappera. Przy rozbieżności zapisuje INVALID i obie liczby w JSON i MD. Wadliwy typ daje błąd formatu. Testy parsera: 124/124.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tools/pcperf/tests`.

- Powtórzono sześć prób CLI. Ucięty, nadmiarowy i wadliwy ślad: kod 0 → 2. Pełne ślady i starszy format zachowały werdykty. Testy: GIS i PC 308/308, tools/perf 111/111, audio 280/280 z jednym ostrzeżeniem SciPy.
- Następny krok: `Get-Content -Encoding utf8 artifacts/codex-b461-s25/WYNIKI.md` po przygotowaniu i obejrzeniu plansz PNG.

- Obejrzano obie plansze PNG z wynikami i archiwalną parą High clear/overcast. Raport WYNIKI.md i dowody są w worktree oraz w centralnym katalogu. Unity, player, import i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b461-s25/WYNIKI.md'` i odbiór kopii telemetrii według raportu.

## codex-b463-s25 · rozpoznanie
- Baza fa5b0d93d. Sprawdzono zasady, ADR 0235 i 0261, raport r40 oraz HANDOVER. B-463 jest otwarte. Preflight i tryb scenes używają kontroli opartej na is_file().
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b463-s25/proba.py przed` na czterech osobnych atrapach 0 B i komplecie kontrolnym.

- Próba CLI przed poprawką: każda z czterech scen obcięta osobno do 0 B dała kod 0 i 4/4 scen w planie. Komplet 10 B dał kod 0, brak High Tile wyłącznie w logu dał kod 1.
- Następny krok po wdrożeniu kontroli rozmiaru: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build_hygiene.py tests/dist/test_build12_region_scenes.py`.

- Preflight uwzględnia wyłącznie niepuste pliki scen. Próby po poprawce dały kody 1 dla czterech scen 0 B, z pełną ścieżką. Komplet i błąd samego logu zachowały kody. Testy preflight oraz plansz etapów 1 i 2: 64/64.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist`.

- Obejrzano obie plansze PNG z archiwalną parą High clear i overcast. Testy: GIS i dist 377/377, perf 111/111, audio 280/280 z 1 ostrzeżeniem SciPy. Raport i dowody skopiowano do centralnego katalogu z kontrolą SHA-256. Unity, import i generatory: 0. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b463-s25/WYNIKI.md'` i odbiór etapu w trybie scenes oraz wizualnym według raportu.

## codex-b465-s25 · rozpoznanie
- Baza 963971f10. Zasady, ADR 0271 i 0276, HANDOVER oraz raporty potwierdzają otwarte B-465. Na jednej atrapie pusta UnityPlayer.dll dała kod 0 w planie, przy pierwszej publikacji i przy ponowieniu. Zdrowa 9 B: kod 0. Brak pliku: kod 2.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b465-s25/proba.py po`.

- Plan odrzuca bibliotekę silnika 0 B. Kontrola podczas zapisu ZIP-a obejmuje również obcięcie biblioteki po zaakceptowaniu planu. Próby po poprawce dały kod 2 dla wszystkich trzech wejść z pustą biblioteką. Przy ponowieniu odzyskano zgodność 3/3 zamiast 0/3 sum SHA-256. Testy pakowacza: 103/103.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist`.

- Obejrzano plansze przed i po z archiwalnym High clear/overcast. Testy: GIS i dist 382/382, perf 111/111, audio 280/280 z jednym ostrzeżeniem SciPy. WYNIKI.md i dowody są w obu katalogach. Potwierdzono SHA-256 12/12 plików. Unity, player, import i generatory: 0. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b465-s25/WYNIKI.md'` i odbiór kopii paczki oraz DrivingLab według raportu.

## codex-b467-s25 · rozpoznanie
- Baza 35fcc9d92. Odczytano zasady, ADR 0012, kryterium rundy 42, HANDOVER i raporty. Kod zawiera B-399/B-421/B-438, lecz nie sprawdza zakresów bufferViews.
- Próby przed zmianą: pięć wejść dało kod 0, w tym [4, 44)/36 B i [4, 40)/37 B wchodzący w padding BIN. Preflight istniejących danych etapów 1 i 2: kody 0.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b467-s25/proba.py po`.

- Preflight sprawdza widoki bufora osadzonego na podstawie byteLength z JSON-u. Próby wadliwe 0 → 1, trzy poprawne 0 → 0. Metadane jedynym odczytem. Zestaw regresji 49/49.
- Dostępne dane: etap 1 68/68 i etap 2 81/81, oba z kodem 0 przed i po oraz identycznymi SHA-256 planów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist`.

- Obejrzano obie plansze z archiwalnym High clear/overcast. Testy: GIS i dist 393/393, audio 280/280 z 1 ostrzeżeniem SciPy, perf 111/111. Kafle do odświeżenia: brak wskazań. Preflight nie uruchamiał Unity, importu ani przebudowy kafli.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b467-s25/WYNIKI.md'`; preflight obu etapów i kontrola Unity przy planowym imporcie według raportu.

## codex-b469-s25

- Krok 1. Przeczytano reguły, ADR 0229 i raporty rundy 43 oraz B-349. W `HANDOVER.md`, raportach i eksporterze nie znaleziono wdrożenia B-469. B-349 dotyczy dwóch wpisów aliasu. `ResolveId` i pakowacz wybierają istniejące ID przed aliasem.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b469-s25/proba.py przed`

- Krok 2. Sonda przed poprawką zwróciła kod 0 w 4/4 prób kolizji, w tym dla ID dopisanego w rejestracji etapu. SHA-256 zmieniło się w 3/3 prób zapisu tej kolizji. B-349 dało kod 1 w 3/3 prób.
- Następny krok: zmienić walidację po rejestracji etapu w `scripts/export-region-catalog.py`, następnie `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b469-s25/proba.py po`

- Krok 3. Eksporter sprawdza kanoniczne ID po rejestracji etapu. Sonda po poprawce daje 4/4 odmowy B-469 z zachowaniem SHA-256, 6/6 poprawnych kontroli oraz 3/3 odmowy B-349. Dodano regresje pytest i uzupełniono ADR 0229.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_region_catalog_0267.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 4. PASS offline. Pytest 129/129 w 65,37 s z czterema bramkami GIS. Rzeczywisty katalog 81 regionów i 1 alias, `--check` 0 i zgodne SHA-256. Obejrzano oba PNG i sprawdzono kopię raportu oraz dowodów w katalogu centralnym. Unity i player #12 UNVERIFIED, kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12 z worktree integracyjnego: `git merge --no-ff codex-b469-s25`. Kontrole Unity i playera opisano w `artifacts/codex-b469-s25/WYNIKI.md`.

## codex-b471-s25
- Krok 1. Sprawdzono ADR 0261, kod, HANDOVER i centralne WYNIKI. B-471 pozostaje otwarte na bcf99a200. Test regresji potwierdził błędny kod 0 w obu etapach (2 porażki, 10 kontroli zaliczonych).
- Następny krok `rg -n 'required_log_scenes|STARTUP_SCENES' scripts/check-build-scenes.py scripts/build12-scope.py`
- Krok 2. Kontrola logu #12 wymaga Boot na pozycji 0. Diagnostyka zamiany zawiera obie pełne ścieżki i zachowuje komunikaty o braku oraz duplikatach.
- Następny krok `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 3. Sonda CLI przed i po potwierdziła 274 i 326 unikalnych scen, kod 0 → 1 po zamianie w obu etapach. Obejrzano obie plansze PNG. Tests/dist i cztery bramki GIS: 398 zaliczonych, 0 porażek (189,57 s). Raport i dowody skopiowano do centralnego artifacts/codex-b471-s25.
- Następny krok lidera po publikacji #12 `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log` na zintegrowanej gałęzi w projekcie użytym do buildu. Brak kafli do odświeżenia.

## codex-b474-s25

- Krok 1. Sprawdzono zasady, ADR 0012, kod, HANDOVER i centralne WYNIKI. B-474 pozostawało otwarte. Sonda przed zmianą dała 4 porażki i 52 zaliczenia, a preflight obu dostępnych etapów zwrócił 0.
- Następny krok po wdrożeniu kontroli zakresu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 2. Preflight oblicza zakres akcesora względem jego widoku w osadzonym buforze. Regresje 56/56, z zachowaniem B-467 i odczytu metadanych. Etapy 68/68 i 81/81 zwróciły 0 przed i po oraz zachowały SHA-256 planów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. PASS offline. Dystrybucja i cztery bramki GIS 407/407, audio 280/280 z ostrzeżeniem SciPy, perf 111/111. Obejrzano cztery PNG. Sprawdzono centralną kopię dowodów. Brak wskazań do odświeżenia kafli. Unity i player #12 UNVERIFIED.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b474-s25` w worktree integracyjnym, następnie preflight obu etapów i kontrola Unity według `artifacts/codex-b474-s25/WYNIKI.md`.

## codex-build12-integ-s25

- Krok 1. Przeczytano reguły i ADR 0150, 0234, 0358. Plan build12-redo2 przypina e46d3f5cf; bazę integracji przesunięto do 8c6445751, potomka HEAD z main.
- Następny krok: `git --no-optional-locks -C E:/kamion-wt/redo-build12-redo2-1 diff --name-status e46d3f5cf -- Data/Regions game/Assets/_Project/UI/Resources/CabDisplay/Nav`, następnie analogicznie dla torów 2–4.

- Krok 2. Przejęto 596 plików z właściwych torów zgodnie z mapą 81 kafli. Historia main między bazą runnera i bazą integracji nie zawiera zmian w tych ścieżkach.
- Następny krok: `Import-Csv artifacts/codex-build12-integ-s25/shared-assets.csv | Group-Object decision`.

- Krok 3. Przejęto wspólną wygenerowaną bibliotekę C, lica znaków, teksturę plot_kit, wygenerowane zasoby punktów orientacyjnych i manifest PBR. Zweryfikowano, że merge 5bb84eff9 nie zmienia tych ścieżek względem pierwszego rodzica.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/export-region-catalog.py --check`.

- Krok 4. Eksporter wskazał dziewięć różnic długości tras w katalogu. Zaktualizowano katalog z przejętych route_start.json. Największa różnica dotyczy dw669-starosielce (3254,08 → 2509,15 m). Kontrola katalogu i zakresy etapów 68/81 przeszły.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-build12-integ-s25/check-krtg.py`.

- Krok 5. Manifesty 15 714/15 714 SHA-256, KNAV i odtworzony KRTG po 81/81, 162 zgodne .meta. Obejrzano cztery plansze High przed/po w clear i overcast. Skopiowano do worktree 731 generowanych PNG PBR (ignorowanych przez Git).
- Szybkie GIS: 312 zaliczonych, 1 pominięty. Cztery bramki budżetu: 73 zaliczone, 4 porażki w C, stretch_04 High 2 007 182 przy limicie 2 000 000. WYNIKI i dowody w centralnym artifacts/codex-build12-integ-s25.
- Następny krok lidera po poprawieniu i odtworzeniu C: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b478-s25

- Krok 1. Sprawdzono rundę 47, HANDOVER i historię walidatora. Próba bazowa wykazała 2 błędne PASS przy dodatnim liczniku i pustej liście przykładów (uniesienie i zagłębienie), 12 testów zaliczono.
- Następny krok po poprawce werdyktu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`.

- Krok 2. Werdykt `objects_vs_terrain` oparto na pełnych licznikach rendererów z audytu. Raport zachowuje dostępne przykłady, zwolnienia prototypów i kontrolę trafień sond.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`.

- Krok 3. Pełne CLI przed i po: 10 przebiegów, oba przypadki poza listą PASS/0 → FAIL/1, same zwolnione instancje PASS/0 w obu wersjach. Obejrzano obie plansze z archiwalnym High clear/overcast. Gate 3: 118 zaliczonych, 6 pominiętych. GIS: 73 zaliczone, 4 znane porażki `stretch_04` w C (2 007 182 przy limicie 2 000 000).
- Raport i dowody: `artifacts/codex-b478-s25/WYNIKI.md` oraz kopia w centralnym `artifacts/codex-b478-s25`. Kafle do odświeżenia dla B-478: 0.
- Następny krok lidera po publikacji #12 i przy wolnym `PHONE_RUN`: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b478-odbior`, następnie odbiór według WYNIKI.md.

## codex-backlog-r48-s25

- Krok 1. Przeczytano reguły, rundę 47, HANDOVER i plan #12. B-478 i B-479 są już w bazie `a83cd2394`. Wytypowano trzy przypadki do odtworzenia w preflighcie GLB, pakowaniu i analizie D83.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r48-s25/proba.py`.

- Krok 2. Trzy sondy odtworzyły duplikat README w ZIP, PASS przy nakładaniu elementów GLB oraz zmianę dopasowania D83 od obcego raportu. Wyjścia i wejścia zapisano w katalogu dowodów.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy narzędzi 196/196. Budżety GIS 73 zaliczone i 4 odziedziczone porażki dla C i kamery stretch_04 (2 007 182 trójkąty wobec limitu 2 000 000). Przejrzano plansze dowodowe i archiwalną parę High clear/overcast.
- Następny krok: `git diff --check a83cd2394` i publikacja kopii WYNIKI.md z dowodami w centralnym katalogu zadania.

- Krok 4. Opublikowano WYNIKI.md z TOP-20 rundy 48, trzema wierszami B-480–B-482 i dowodami. Odczyt preflight etapu 2 objął 81 kafli i zwrócił kod 0. Zgodność kopii centralnej potwierdzono sumami SHA-256.
- Następny krok lidera po publikacji #12: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r48-s25/proba.py`, następnie osobne zlecenia według WYNIKI.md.

## codex-b480-s25

- Krok 1. Sprawdzono zasady, ADR 0271 i 0276, HANDOVER, raport rundy 48 i kod pakowacza. B-480 jest otwarte. Plan przepuszcza stare README, sumy i oba pliki kolektora, a zapis ZIP dodaje własne wersje.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_package_windows.py -k b480`.

- Krok 2. Próba regresji B-480 na kodzie bazowym dała 4/4 porażki. Obejmuje nazwy dokładne i zmienioną pisownię, build z ID i bez zapisanego ID.
- Następny krok po wdrożeniu rezerwacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist`.

- Krok 3. Zarezerwowano 6 ścieżek głównych dla plików pakowacza bez rozróżniania wielkości liter. Zapisany identyfikator przechodzi weryfikację i trafia pod kanoniczną nazwę ZIP. Sonda przed/po wykazała 4→0 i 5→0 kolizji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Dystrybucja 334/334. GIS 73 zaliczone, 4 porażki jak na bazie (stretch_04, 2 007 182 trójkąty High przy limicie 2 000 000). Przejrzano plansze przed/po i archiwalną parę High clear/overcast. Kafle do odświeżenia: 0.
- Raport i dowody skopiowane do centralnego `artifacts/codex-b480-s25` i sprawdzone sumami SHA-256.
- Następny krok lidera po publikacji #12: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/package-windows.py '<kopia-buildu>' --out-dir '<osobny-katalog>' --dry-run`, następnie pakowanie i odbiór zgodnie z WYNIKI.md.
## codex-build12-delta2-s25

- Krok 1. Przeczytano zasady, ADR-y mostu, skarp i far-field oraz oba raporty. `Plan` kończy się przed `Initialize-RedoRun`, a importowane skrypty zawierają definicje funkcji. B-265 obejmuje Bokiny i Osowiec, przy czym Osowiec leży poza 81 kaflami #12. Migawka DW669 `019163f42` wskazuje dwa aktywne kafle.
- Następny krok: `git diff --name-status e46d3f5cf..main -- tools/worldgen Data/Regions art-source/world`; porównać trasy z odciskami QA i wyznaczyć zależności na podstawie `plan.ps1`.

- Krok 2. Dopasowano 81/81 historycznych manifestów do sum torów bez eksportu. Porównanie buforów tras wykazało trzy identyczne maski globalne i cztery różnice przecinające pierścień. Wyznaczono sąsiadów i zapisano kolejkę pełnego eksportu z czterema wierszami, w tym obowiązkowe Monki.
- Następny krok: `pwsh -NoProfile -File artifacts/lead-s25/redo-runner/redo-runner.ps1 -Action Plan -Base cf3f7948273c8fe1b9c6708abffb904c77c5062d -Queue artifacts/codex-build12-delta2-s25/queue.csv -RunId build12-delta2 -Lanes 1`.

- Krok 3. Uruchomiono wyłącznie `-Action Plan` dla `build12-delta2`, w jednym torze. Wynik 4 wiersze i 20 913 s. Katalog przebiegu pozostał nieobecny, rejestr worktree bez zmian. Każdy skrypt sprawdzony z oryginałem SHA-256.
- Następny krok: `Get-Content artifacts/codex-build12-delta2-s25/plan.csv,artifacts/codex-build12-delta2-s25/far-field-queue.csv`; zapisać plan integracji i wymagania miejsca w WYNIKI.md.

- Krok 4. Opublikowano i sprawdzono SHA-256 13 plików planu i dowodów. Obejrzano trzy archiwalne plansze High clear/overcast przed i po. Brakuje około 23,6 GiB na E: według historycznego rozmiaru kopii jednego toru.
- Następny krok dla lidera po scaleniu DW669 i sprawdzeniu miejsca: `pwsh -NoProfile -File artifacts/lead-s25/redo-runner/redo-runner.ps1 -Action Plan -Base (git rev-parse main) -Queue artifacts/codex-build12-delta2-s25/queue.csv -RunId build12-delta2 -Lanes 1`.

## codex-b483-s25

- Krok 1. Sprawdzono zasady, ADR 0266, HANDOVER i raporty. Na bazie `f154e5218` CLI odtworzył B-483: 7600 MB daje kod 1, zamiana na −1 MB daje 0, pełne 1200 MB daje 0, a 89/90 wierszy daje 2. Kopie wejść i wyniki zapisano w `artifacts/codex-b483-s25`.
- Następny krok: `rg -n 'process =|_num|test_cli_checks_process_sample_count' tools/pcperf` i walidacja `private_mb` z testem CLI.

- Krok 2. Dodano walidację każdej wpisanej wartości `private_mb`; błąd formatu podaje wiersz i wartość przed zapisem raportów. Dodano regresje CLI dla −1, NaN, −Inf i pola tekstowego. Puste liczniki zachowują dotychczasową interpretację.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf`, powtórzyć próby CLI i bramki budżetowe.

- Krok 3. Powtórzono pięć prób CLI. Wartość −1 MB teraz daje 2 z diagnostyką wiersza 91. Cztery pozostałe raporty JSON są identyczne bajtowo. GIS 77/77 przed i po, PC 244/244, perf 111/111. Obejrzano obie plansze z archiwalnymi kadrami High clear i overcast.
- Następny krok: `Get-Content artifacts/codex-b483-s25/pytest-audio.log -Tail 12`; po zakończeniu testów audio opublikować WYNIKI.md i dowody.

- Krok 4. Audio 280/280 z jednym ostrzeżeniem SciPy. Raport i dowody skopiowano do centralnego katalogu (pliki: 76) i sprawdzono SHA-256 oraz odnośniki. Kafle do odświeżenia: 0. Pomiar playera #12 i świeże kadry pozostają do odbioru lidera.
- Następny krok lidera po publikacji #12: Get-Content artifacts/codex-b483-s25/WYNIKI.md, następnie integracja gałęzi i próba dwóch kopii telemetrii według raportu.

## codex-backlog-r50-s25

- Krok 1. Sprawdzono gałąź i zasady, raport rundy 49 oraz wpisy HANDOVER o B-480–B-485. Bazą audytu jest `80c1fbc53`. Utworzono lokalny inwentarz raportów do deduplikacji.
- Następny krok: `rg -n 'def |class ' tools/pcperf/boot_memory.py tools/pcperf/pacing_attribution.py scripts/build12-scope.py scripts/postbuild-windows.py` i sprawdzenie kontraktów offline na kopiach wejść.

- Krok 2. Po deduplikacji odtworzono trzy luki na trzech plikach. Preflight akceptuje indeks 1 przy jednym widoku GLB. Atrybucja z progiem inf zmienia 13 przekroczeń na 0. Zestawienie D3D liczy INVALD do pokrycia. Dowody i sonda są w katalogu zadania.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py tools/pcperf/tests/test_pacing_attribution.py tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy narzędzi 131/131, bramki budżetowe GIS 77/77. Obejrzano cztery PNG: próby przed i po oraz archiwalną parę High clear i overcast. W centralnym katalogu zweryfikowano SHA-256 36 plików i istnienie 34 celów odnośników. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r50-s25/WYNIKI.md' -Encoding UTF8`, potwierdzić B-486–B-488 i zlecić trzy wiersze osobno.

## codex-b488-s25

- Krok 1. Sprawdzono HANDOVER, raporty i historię skryptu. Na bazie 7bcc87d2d odtworzono fałszywy komplet D3D11/D3D12 1/1 i kod 0 dla INVALD przy 0 klatek D3D12.
- Następny krok: `rg -n 'verdict|report_errors' scripts/d3d-summary.py tests/scripts/test_d3d_summary.py`; walidacja listy werdyktów w odczycie raportu.

- Krok 2. Walidacja pola verdict korzysta z pięciu dokładnych wartości parsera PC. Regresja sprawdza wpływ INVALD na wynik z ważnym D3D12 i bez niego. Uzupełniono ADR 0291.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py tools/pcperf tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. CLI na tej samej parze zmieniło wynik z 1/1 i kodu 0 na 1/0 i kod 2. Dodatkowy poprawny D3D12 przywrócił 1/1 i kod 0 z ostrzeżeniem. Obejrzano PNG przed i po oraz archiwalne High clear i overcast.
- Następny krok: `Get-Content artifacts/codex-b488-s25/pytest-*.log -Tail 10`; po zakończeniu pakietów zweryfikować wyniki i opublikować raport.

- Krok 4. D3D i PC 277/277, GIS 77/77, perf 111/111, audio 280/280 z jednym ostrzeżeniem SciPy. Zweryfikowano SHA-256 skopiowanych dowodów i wszystkie odnośniki raportu. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b488-s25/WYNIKI.md' -Encoding UTF8`, zintegrować gałąź i sprawdzić kopię raportów playera zgodnie z opisem.

## codex-backlog-r51-s25

- Krok 1. Na bazie 887a6d9a4 sprawdzono reguły i raporty. B-486–B-488 są w historii tej gałęzi. Wytypowano trzy przypadki w narzędziach reimportu, D83 i dystrybucji Win64.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r51-s25/proba.py`.

- Krok 2. Sonda potwierdziła 3 przypadki: brak/puste Low daje kod 0, jeden katalog D83 bez separatora daje kod 1 i 0/2 raportów, a podmiana DLL 9 B po planie zmienia 3/3 produktów ZIP mimo kodu 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py tests/dist/test_package_windows.py tools/pcperf/tests/test_sweep_analyze.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy narzędzi 216/216, bramki budżetowe GIS 77/77. Obejrzano cztery PNG: próby przed i po oraz archiwalną parę High clear i overcast. W katalogu centralnym zweryfikowano SHA-256 59 plików, 37 celów odnośników i trzy odrębne pliki zleceń. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r51-s25/WYNIKI.md' -Encoding UTF8`, potwierdzić B-489–B-491 i zlecić trzy wiersze osobno.

## codex-b489-s25

- Krok 1. Sprawdzono HANDOVER, raporty i kod na bazie 548385004. B-489 jest zgłoszone w rundzie 51. Preflight sprawdza trasę i chunk_0_0.glb, a importer ładuje Low każdego chunka z world_manifest.json przed wypiekiem kolizji.
- Następny krok: `rg -n 'reimport_errors|check_glb_header' scripts/build12-scope.py`; dodać sprawdzanie GLB Low z manifestu i regresje offline.

- Krok 2. Preflight odczytuje manifest kafla i sprawdza metadane GLB Low dla wszystkich chunków. Nazwa pliku pochodzi z manifestu zgodnie z konwencją importera Windows. Dodano regresje dla uszkodzonych wejść i zachowano komunikaty trasy oraz High.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda przed/po na pięciu identycznych zestawach wykazała 0 → 0 dla kompletnego wejścia i 0 → 1 dla czterech usterek. Obejrzano plansze próby i archiwalną parę High. Poprawiono fixture pytest, który tworzył ten sam katalog dla kilku plików.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Preflight i kontrole scen 144/144, cztery bramki budżetowe GIS 77/77, perf 111/111, audio 280/280 z jednym ostrzeżeniem SciPy. Zweryfikowano SHA-256 54 opublikowanych plików i istnienie 15 celów odnośników w raporcie. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b489-s25/WYNIKI.md' -Encoding UTF8`; zintegrować gałąź i uruchomić preflight na opublikowanym etapie przed planowym importem.

## codex-backlog-r52-s25
- Krok 1. Przeczytano reguły, anti-slop, raport rundy 51 i ADR 0266/0271. Baza 12586c303 zawiera poprawki B-489–491. Zinwentaryzowano 806 raportów, w tym 42 rund 10–51.
- Następny krok: rg --files scripts tools/pcperf tests/scripts
- Krok 2. Odtworzono trzy różne luki: drugi GLB High pomijany w preflight, utrata obu skrótów korytarza bez logu, sukces plansz przy 0 pasujących obrazów. Sonda i wyniki w artifacts/codex-backlog-r52-s25/.
- Następny krok: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/dist tests/scripts tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- Krok 3. Pytest 870/870 (209,72 s), wszystkie cztery testy budżetowe GIS zielone. Obejrzano PNG prób i archiwalną parę High clear/overcast. Raport i dowody opublikowano do centralnego artifacts/codex-backlog-r52-s25. Kafle do odświeżenia: 0. Świeży odbiór #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r52-s25/WYNIKI.md'

## codex-b492-s25

- Krok 1. Przeczytano reguły, anti-slop, ADR 0012 i raport rundy 52. HANDOVER i raporty potwierdzają B-489 dla Low. Na bazie `3ca84423b` preflight nadal sprawdza tylko `chunk_0_0.glb` dla High, podczas gdy importer czyta `chunks[].file`.
- Następny krok: `Get-Content tests/dist/test_build12_reimport_b317.py -TotalCount 140`; rozszerzyć walidację manifestu na High i sprawdzić regresje offline.

- Krok 2. Preflight bierze High i Low każdego chunka z jednego odczytu manifestu, stosuje ten sam walidator GLB do obu wariantów i nadal sprawdza trasę. Dodano pięć przypadków regresji. Testy celowane: 81/81.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`; wykonać też sondę porównawczą na tych samych atrapach.

- Krok 3. Testy po poprawieniu konfiguracji katalogu tymczasowego: dystrybucja 360/360, GIS 77/77, perf 111/111, audio 280/280 z jednym ostrzeżeniem SciPy. Logi w `artifacts/codex-b492-s25/`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b492-s25/proba.py`; porównać przebiegi przed i po, obejrzeć PNG i opublikować raport.

- Krok 4. Sonda przed i po: 8 przypadków i 16 przebiegów, poprawny GLB 400 B. Cztery usterki High dają 0 → 1, poprawna alternatywna nazwa High daje 1 → 0. Obejrzano cztery PNG, sprawdzono SHA-256 43 opublikowanych plików i 20 odnośników. Kafle do odświeżenia: 0. Unity i świeży High clear/overcast: UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b492-s25/WYNIKI.md' -Encoding UTF8`; zintegrować gałąź i wykonać opisany preflight oraz kontrolę planowego importu.

## codex-backlog-r53-s25

- Krok 1. Przeczytano zasady, standard anti-slop, raport rundy 52 i przywołane ADR 0012, 0235, 0276. Baza `8d1c4b024` zawiera scalenia B-492–B-494.
- Następny krok: `rg --files scripts tools tests` i porównanie dostępnych ścieżek z wcześniejszymi raportami przed próbami offline.

- Krok 2. Przeszukano 811 centralnych raportów, w tym 43 rundy 10–52. Trzy osobne wejścia odtworzyły luki w preflighcie, bramce streamingu i eksporcie startów. Próba i logi są w katalogu artefaktów worktree.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_stream_report_0273.py tests/gis/test_region_catalog_0267.py tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Pytest przez wgpy.cmd: 290/290 w 65,09 s, w tym cztery wymagane bramki budżetowe GIS. Porównano dowody z prób i archiwalną parę High clear/overcast.
- Następny krok: `Get-Content artifacts/codex-backlog-r53-s25/WYNIKI.md -Encoding utf8` po zapisaniu raportu, następnie skopiować dowody do centralnych artefaktów i porównać SHA-256.

- Krok 4. Opublikowano WYNIKI.md, sondę i dowody rundy 53. Potwierdzono sumy SHA-256 83 plików i istnienie 36 celów odnośników. Żadna z trzech propozycji nie wymaga odświeżenia kafla w ramach audytu.
- Następny krok lidera po publikacji #12: Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r53-s25/WYNIKI.md' -Encoding utf8

## codex-b495-s25

- Krok 1. Przeczytano reguły, ADR 0012 i raport rundy 53. `HANDOVER.md`, raporty i kod potwierdzają, że preflight sprawdza trasę oraz High/Low, a `RegionImporter` dodatkowo odczytuje plik wskazany przez `chunks[].instances.file`. Baza porównania `432645c06`.
- Następny krok: rozszerzyć walidację, potwierdzić regresję przez `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 2. Preflight sprawdza JSON instancji każdego chunka obok obu GLB. Korzysta z tej samej reguły nazwy co importer Windows. 90/90 testów celowanych, w tym 9 nowych przypadków regresji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider --basetemp artifacts/codex-b495-s25/tmp-dist-gis tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Dystrybucja i cztery wymagane bramki GIS 448/448, perf 111/111, audio 280/280 z ostrzeżeniem SciPy o długości segmentu. Niezależny przegląd `caf77dd3c` bez istotnych uwag.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b495-s25/proba.py`, następnie obejrzeć PNG i opublikować raport z dowodami.

- Krok 4. Sonda przed i po dała 18 przebiegów, 5 przypadków poprawionych z 0/0 na 1/1 i zachowane 4 przypadki kontrolne. Obejrzano cztery PNG. Opublikowano WYNIKI.md i dowody, potwierdzono SHA-256 12 plików i istnienie 13 celów odnośników. Kafle do odświeżenia z powodu poprawki: 0. Unity i przypięte produkty #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b495-s25/WYNIKI.md' -Encoding utf8`, potem preflight właściwego etapu i kontrola planowego importu.

## codex-backlog-r54-s25

- Krok 1. Przeczytano zasady, standard anti-slop, raport rundy 53, plan #12 i ADR 0012, 0262, 0273. Baza 6c77a6b13 zawiera scalenia B-495–B-497.
- Następny krok: `rg --files scripts tools tests` i porównanie kandydatów z raportami rund 10–53 oraz BACKLOG-S21 i HANDOVER.


- Krok 2. Przeszukano 815 raportów, w tym 44 rundy 10–53. Sonda offline odtworzyła trzy luki w osobnych plikach. Zachowano wejścia, wyniki i sumy kontrolne.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/dist/test_build12_reimport_b317.py tests/dist/test_build12_region_scenes.py tests/gate3`.

- Krok 3. Pytest przez wgpy.cmd: GIS i dystrybucja 189 passed, Gate 3 osobno 118 passed i 6 skipped. Zbiorczą kolizję importów conftest rozwiązano przez dwa uruchomienia. Sprawdzono cztery PNG i zakresy etapów 68/68 oraz 81/81.
- Następny krok: `Get-Content artifacts/codex-backlog-r54-s25/WYNIKI.md -Encoding utf8`, potem opublikować raport i porównać sumy SHA-256 kopii.

- Krok 4. Opublikowano WYNIKI.md, sondę i dowody. Potwierdzono sumy SHA-256 77 plików i istnienie 42 celów odnośników. Odtworzono trzy luki. Kafle do odświeżenia po audycie: 0. Świeże kadry High i zachowanie produktów #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r54-s25/WYNIKI.md' -Encoding utf8` i zlecić B-498–B-500 według kryteriów w raporcie.

## codex-b498-s25

- Krok 1. Sprawdzono HANDOVER, raport rundy 54, plan #12 i ADR 0012. W bazie `3d47a2124` preflight sprawdza obecność ID, a importer używa go w ścieżkach High, Low i kolizji. Poprzednie raporty opisują lukę jako otwartą.
- Następny krok: dopisać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py -k chunk_id` na bazowej walidacji.

- Krok 2. Próby na bazowym kodzie: 3 oczekiwane niepowodzenia regresji (duplikat, różnica liter, duplikat obok brakujących wejść), 1 zaliczona kontrola odrębnych kafli.
- Następny krok: dodać kontrolę ID per kafel i powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Preflight zapisuje pierwszy indeks i oryginalną pisownię ID w obrębie manifestu. Kolizja zwraca diagnostykę obu wpisów oraz zachowuje sprawdzanie High, Low i instancji. Testy celowane: 94 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, a także zestawy perf i audio.

- Krok 4. Testy offline przez `wgpy.cmd`: dystrybucja z czterema bramkami GIS 452, perf 111, audio 280 zaliczonych (jedno ostrzeżenie SciPy o długości segmentu).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b498-s25/proba.py`, następnie obejrzeć PNG i opublikować WYNIKI.md.

- Krok 5. Sonda przed/po: duplikat i różnica liter 0/0 → 1/1, obie poprawne kontrole 0/0. Obejrzano dwa PNG. Lokalny odczyt 81 manifestów (5184 ID) wykazał 0 kolizji. Opublikowano WYNIKI.md i dowody, zgodne SHA-256 11 plików. Unity i przypięte produkty #12 pozostają UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b498-s25/WYNIKI.md' -Encoding utf8`, potem `& $wg -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport` na przypiętych produktach.

## codex-b502-s25

- Krok 1. Przeczytano zasady, standard anti-slop, ADR 0273 i raport rundy 55. Na bazie `3de3b93af` oba strumienie używają `DictReader` bez kontroli szerokości. HANDOVER i raporty nie wykazują wdrożenia B-502.
- Następny krok: dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py -k csv_record_width`.

- Krok 2. Cztery regresje na starej wersji kończą się oczekiwanym niepowodzeniem. Pełna bramka zwracała 0 dla nadmiarowych i brakujących pól w obu wejściach.
- Następny krok: wdrożyć sprawdzanie szerokości w `read_metric_rows`, potem uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_stream_report_0273.py`.

- Krok 3. Wspólny czytnik odrzuca złą szerokość przed przypisaniem wartości do nagłówków. Rozbieżność wskazuje fizyczną linię początku rekordu. Testy parsera i bramek: 88 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestawy perf i audio.

- Krok 4. Budżety GIS 77 zaliczonych, perf 111, audio 280 z jednym ostrzeżeniem SciPy. Sonda na tym samym zestawie danych zwróciła dla czterech wadliwych wejść 0 → 1. Obejrzano PNG przed/po i archiwalną parę High.
- Następny krok: `Copy-Item -Path 'artifacts/codex-b502-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b502-s25' -Recurse -Force`, następnie porównać kopie SHA-256.

- Krok 5. Opublikowano WYNIKI.md z propozycją wiersza B-502 i dowodami. Zweryfikowano SHA-256 47 plików oraz 16 odnośników. Kafle do odświeżenia: 0. Przejazd playera #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b502-s25/WYNIKI.md' -Encoding utf8` i wykonać kontrolę na playerze według komendy w raporcie.

## codex-b504-s25

- Krok 1. Przeczytano zasady, standard anti-slop, ADR 0286 i 0313 oraz rundę 56. Kod na `eb64718f0` przekazuje WAV bez walidacji próbek. HANDOVER i raporty nie wykazują wdrożenia B-504.
- Następny krok: dopisać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_pc_capture_segments.py')`.

- Krok 2. Próba bazowa przez wrapper audio: 6 oczekiwanych niepowodzeń dla NaN i obu znaków Inf w dwóch trybach publikacji. 2 dotychczasowe kontrole okien zaliczone.
- Następny krok: sprawdzić próbki przed pomiarem i ponowić `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_pc_capture_segments.py')`.

- Krok 3. Analizator odrzuca cały WAV przed DSP, tworzeniem katalogu i publikacją. Diagnostyka wskazuje pierwszą ramkę, kanał i czas. Pełny zestaw audio: 286 zaliczonych, 1 ostrzeżenie SciPy z `voice_qa.py`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestaw perf i sonda WAV przed/po.

- Krok 4. Budżety GIS 77/77, perf 111/111. Sonda przed/po: dla trzech wadliwych WAV kod 0 → 2 i nowe produkty 2 → 0. Po trzech ponowieniach zachowano oba SHA-256. Obejrzano dwa spektrogramy i archiwalną parę High.
- Następny krok: opublikować `Copy-Item -Path 'artifacts/codex-b504-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b504-s25' -Recurse -Force` i porównać kopie SHA-256.

- Krok 5. Opublikowano WYNIKI.md z wierszem B-504 i obrazami przed/po. Porównano SHA-256 83 plików i sprawdzono 14 odnośników. Kafle do odświeżenia: 0. Player #12 i świeże kadry High: UNVERIFIED.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b504-s25/WYNIKI.md' -Encoding utf8`, potem pod slotem heavy `pwsh tools/audio/lufs_runs.ps1 -Exe $exe12 -OutDir $out12 -Sets el -Scenarios straight -Tier High` i sprawdzić kopię WAV z wadliwą próbką.

## codex-b506-s25

- Krok 1. Przeczytano zasady, standard anti-slop, ADR 0012 i raport rundy 57. HANDOVER i raporty nie wykazują wdrożenia B-506. Preflight sprawdza listę, a importer rzutuje rekordy i przelicza współrzędne na float.
- Następny krok: dopisać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py -k instance_record`.

- Krok 2. Dopisano regresje na dwóch chunkach. Przed poprawką 14 wadliwych rekordów nie otrzymało własnej diagnostyki, 1 próba zgodności przeszła.
- Następny krok: wdrożyć sprawdzanie elementów listy i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Preflight sprawdza typ rekordu, prototyp i skończoność transformacji po konwersji importera. Zestaw dystrybucji i cztery wymagane pliki GIS: 504 zaliczone.
- Następny krok: uruchomić z `tools/perf` polecenie `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider`, uruchomić wrapper audio i przygotować sondę przed/po.

- Krok 4. Perf 111 zaliczonych, audio 286 z 1 ostrzeżeniem SciPy. Sonda przed/po: pięć wadliwych przypadków 0 → 1, dwa poprawne 0 → 0. Odczyt dostępnego eksportu knyszyn, 64 chunki i 0 błędów po obu stronach. Obejrzano cztery PNG.
- Następny krok: opublikować `Copy-Item -Path 'artifacts/codex-b506-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b506-s25' -Force` i porównać kopie SHA-256.

- Krok 5. Opublikowano WYNIKI.md z wierszem B-506, czterema PNG i logami. Porównano SHA-256 12 plików oraz sprawdzono 11 odnośników. Kafle do odświeżenia: 0. Import w Unity i świeże kadry High: UNVERIFIED.
- Następny krok lidera po publikacji #12: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport`, potem kontrola Unity według WYNIKI.md.

## codex-b508-s25

- Krok 1. Przeczytano zasady, standard anti-slop, ADR 0276 i 0291 oraz raport rundy 58. Raporty i HANDOVER nie wykazują wdrożenia B-508. Skrypt nie odczytuje metadanych skrótu danych playera.
- Następny krok: dopisać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

- Krok 2. Próba regresji przed zmianą dała 12 oczekiwanych niepowodzeń i 32 zaliczenia.
- Następny krok: wdrożyć odczyt skrótu i ponowić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

- Krok 3. Zestawienie czyta skróty ważnych przebiegów, zgłasza konflikty i błędne metadane oraz zachowuje zgodność z archiwami. ADR 0291 opisuje zachowanie. Testy D3D: 44 zaliczone.
- Następny krok: uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tools/pcperf/tests`.

- Krok 4. D3D, cztery wymagane pliki GIS i pcperf: 389 zaliczonych. Perf z tools/perf: 111. Wrapper audio: 286 z 1 ostrzeżeniem SciPy.
- Następny krok: uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b508-s25/proba.py` i obejrzeć plansze przed i po.

- Krok 5. Siedem prób na kopii pomiarów archiwalnych. Różne skróty, ucięty JSON i wadliwe wartości: 0 → 2. Zgodna para i braki historyczne: 0 → 0. We wszystkich wariantach 2 wiersze pomiarów i pokrycie 1/1 przy 60 FPS. Obejrzano cztery PNG.
- Następny krok: zapisać WYNIKI.md i opublikować `Copy-Item -Path 'artifacts/codex-b508-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b508-s25' -Recurse -Force`.

- Krok 6. Opublikowano WYNIKI.md z propozycją wpisu B-508, czterema PNG, sondą i logami. Zweryfikowano SHA-256 54 plików i cele 16 odnośników. Odbiór offline zaliczony. Unity i świeże kadry #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b508-s25/WYNIKI.md' -Encoding utf8`, potem `& $wg -X utf8 -B scripts/d3d-summary.py $paraAB` dla pary pomiarów z tego samego playera.

## codex-b509-s25

- Krok 1. Sprawdzono zasady, ADR 0012, raport rundy 59, HANDOVER i kod. B-509 pozostaje otwarte: preflight sprawdza widoki akcesorów, a importer odczytuje POSITION we wszystkich siatkach wskazanych przez węzły.
- Następny krok: dopisać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py -k position`.

- Krok 2. Regresje High i Low odtwarzają 12 oczekiwanych niepowodzeń przed poprawką. Trzy kontrole zaliczone, w tym odczyt zgodnych danych obu tierów i istniejąca próba zakresów.
- Następny krok: wdrożyć sprawdzanie POSITION i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Wdrożono sprawdzanie indeksu POSITION w siatkach wskazanych przez węzły GLB. Dystrybucja i cztery bramki GIS: 518 zaliczonych. Perf: 111. Audio: 286 z 1 ostrzeżeniem SciPy.
- Następny krok: uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b509-s25/proba.py` i obejrzeć PNG z wynikami.

- Krok 4. Powtórzono próbę rundy 59 na identycznych GLB. High i Low: poprawny indeks 0 → 0, pięć wadliwych wejść 0 → 1. Odczyt eksportu knyszyn: 64 chunki i 0 błędów przed i po. Obejrzano dwie plansze i archiwalną parę High.
- Następny krok: opublikować `Copy-Item -Path 'artifacts/codex-b509-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b509-s25' -Force` po zapisaniu WYNIKI.md.

- Krok 5. Opublikowano WYNIKI.md z propozycją wiersza B-509, planszami i logami. Potwierdzono zgodność SHA-256 14 plików i cele 16 odnośników. Odbiór offline zaliczony, świeże kadry i import Unity #12: UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport`, następnie planowa kontrola Unity według WYNIKI.md.

## codex-b512-s25

- Krok 1. Przeczytano zasady, ADR 0229 i 0267 oraz raport rundy 60. W kodzie i HANDOVER nie ma poprawki B-512. Eksporter sprawdza aliasy, lecz nie wykrywa zduplikowanych nazw zestawów wybieranych przez `FindSet`.
- Następny krok: dopisać macierz regresji i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py -k duplicate_set`.

- Krok 2. Dopisano 24 warianty powtórzeń i próbę pojedynczej nazwy pochodnej o innej pisowni. Przed poprawką wszystkie 25 regresji wykazało problem.
- Następny krok: wdrożyć walidację przed odświeżaniem oraz uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py`.

- Krok 3. Eksporter odrzuca zduplikowane nazwy przed rejestracją i odświeżaniem oraz przywraca kanoniczną pisownię pojedynczego zestawu pochodnego w miejscu. Testy katalogu i cztery bramki GIS: 162 zaliczone.
- Następny krok: uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b512-s25/proba.py`, następnie testy perf i audio.

- Krok 4. Próba na katalogu z repo: kod 1 przed zmianą w 2/24, po zmianie w 24/24 wariantach. Zachowane bajty 14/24 → 24/24. Kontrole mają kod 0 i 54 regiony w każdym trybie. Perf: 111, audio: 286 z 1 ostrzeżeniem SciPy. Obejrzano obie plansze i archiwalną parę High.
- Następny krok: zapisać WYNIKI.md i opublikować `Copy-Item -Path 'artifacts/codex-b512-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b512-s25' -Force`.

- Krok 5. Opublikowano WYNIKI.md z propozycją wiersza B-512, planszami i logami. Potwierdzono SHA-256 12 plików oraz cele 13 odnośników. Odbiór offline zaliczony, świeże kadry High i testy w Unity: UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: po integracji wykonać `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/export-region-catalog.py --check`, następnie planową kontrolę Unity opisaną w WYNIKI.md.

## codex-b515-s25

- Krok 1. Przeczytano zasady, ADR 0229 i 0261 oraz raport rundy 61. W raportach i HANDOVER brak wcześniejszej poprawki. Preflight pobiera `regions` bez sprawdzania `schema`, podczas gdy `RegionBuildList.ParseFile` wymaga `truck-sim-pl/build-regions/1`.
- Następny krok: dopisać regresję i wykonać `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_scope_schema.py`.

- Krok 2. Macierz offline obejmuje brak pola, inną wersję i wielkość liter wartości lub klucza. Przed poprawką 36 prób odrzucenia zawiodło, a 2 kontrole poprawnych plików przeszły (68 i 81 regionów).
- Następny krok: po dodaniu walidacji wykonać `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist/test_build12_scope_schema.py tests/dist/test_build12_region_scenes.py tests/dist/test_build12_reimport_b317.py tests/dist/test_build_hygiene.py`.

- Krok 3. Dodano sprawdzenie `schema` przed odczytem kolejek. Zaktualizowano atrapę pliku z testu logu, która nie miała wymaganego pola. Sonda przed/po wykazała 0/36 → 36/36 odrzuceń i identyczną kolejność 274/326 scen w planach testowych. Perf 111, audio 286 z 1 ostrzeżeniem SciPy. Obejrzano cztery PNG.
- Następny krok: ponowić rozszerzoną regresję przez `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/dist tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Rozszerzony pytest: 556 zaliczonych, w tym cztery wymagane bramki budżetowe GIS. Opublikowano WYNIKI.md z planszami przed/po, archiwalną parą High, logami i propozycją wiersza B-515. Zweryfikowano kopię 13 plików SHA-256 i 14 odnośników. Odbiór offline zaliczony, świeża kontrola Win64 i High: UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: po integracji wykonać `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/build12-scope.py --stage $stage --mode scenes --log $win64Log` dla dostępnych logów, następnie planowy odbiór High opisany w WYNIKI.md.

## codex-b517-s25

- Krok 1. Przeczytano reguły i ADR 0261/0333. Raporty i HANDOVER nie zawierają wcześniejszej poprawki. Powtórzono sondę rundy 62: 16/91/57 ms, kody 0/0/0.
- Następny krok: wdrożyć prywatny katalog diagnostyki i sprawdzić `pwsh -NoProfile -File tests/scripts/test-build-windows-run.ps1`.

- Krok 2. Wrapper przekazuje ścieżkę prywatną dla procesu. Sampler Win64 potwierdza PID i katalog w logu. Publikacja i atrybucja wymagają kompletnej pary. ADR 0261 opisuje zachowanie starszego playera.
- Następny krok: uruchomić `pwsh -NoProfile -File tests/scripts/test-build-windows-run.ps1 -Out artifacts/codex-b517-s25/regresja`.

- Krok 3. Regresja PowerShell zaliczyła 28/28 prób przy stałym znaczniku czasu, w tym 16 ms w obu kontrolach, 16/16 pominięć w wariantach niepotwierdzonych i 8/8 oczekiwanych kodów 4. Atrybucję policzył właściwy parser z syntetycznym CSV sondy.
- Następny krok: wykonać cztery budżety GIS przez `wgpy.cmd -m pytest -q`, testy w `tools/perf` i skrypt `test-audio.ps1`.

- Krok 4. Powtórzono 28/28 prób po dodaniu świeżego zapisu starszego playera do LocalLow. Obejrzano plansze przed i po oraz archiwalne PNG High clear i overcast.
- Następny krok: zapisać `artifacts/codex-b517-s25/WYNIKI.md` po zakończeniu pytest i skopiować wskazane dowody do centralnych artefaktów.

- Krok 5. Zaliczone: GIS 77, perf 111, audio 286 z 1 ostrzeżeniem SciPy. Opublikowano WYNIKI.md z propozycją wiersza B-517 oraz sprawdzono SHA-256 14 plików i cele 14 odnośników. Odbiór rzeczywistego playera i nowe kadry High: UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: po integracji wykonać `pwsh -NoProfile -File tests/scripts/test-build-windows-run.ps1 -Out artifacts/b517-odbior-offline`, następnie próby Win64 z sondą i `-NoSysload` oraz kontrolę High opisaną w WYNIKI.md.

## codex-b519-s25

- Krok 1. Przeczytano reguły i ADR 0261. Raporty rundy 63, B-169 i HANDOVER potwierdzają, że ścieżka audytu scen #12 nadal akceptuje samą listę.
- Następny krok: odtworzyć usterkę na obu planach przez `wgpy.cmd -B -m pytest -q tests/dist/test_build12_region_scenes.py`.

- Krok 2. Dodano regresje na listach 274 i 326 scen. Przed poprawką audyt zwrócił 0 dla wszystkich 20 wadliwych logów. Pozostałe 98 prób przeszło.
- Następny krok: wdrożyć sprawdzanie nagłówka i końcowego wyniku dla tego samego EXE w `scripts/check-build-scenes.py`.

- Krok 3. Ścisły audyt wiąże ostatni nagłówek Win64 z późniejszym wynikiem Succeeded dla tego samego EXE. ADR 0261 opisuje kontrakt. Ogólny audyt zachowuje obsługę samych list.
- Następny krok: uruchomić `wgpy.cmd -B -m pytest -q tests/dist` oraz wskazane testy GIS, perf i audio.

- Krok 4. Pełne przebiegi offline zaliczone: dystrybucja 501/501, GIS 77/77, perf 111/111 i audio 286/286. Audio zgłosiło jedno ostrzeżenie SciPy.
- Następny krok: wykonać `wgpy.cmd -X utf8 -B artifacts/codex-b519-s25/proba.py`, obejrzeć plansze i opublikować WYNIKI.md.

- Krok 5. Sonda potwierdziła 12 porównań na listach 274 i 326 scen. Obejrzano obie plansze i parę archiwalną High clear/overcast. Skopiowano i zweryfikowano SHA-256 12 artefaktów w katalogu centralnym. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: `& $wg -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log`, następnie próby na kopiach logu i odbiór z WYNIKI.md.

## codex-b521-s25

- Krok 1. Audyt kodu, HANDOVER i raportów B-411 / rundy 64 potwierdził otwarte B-521. Reguła opcjonalnych źródeł pomija również brakujący katalog zdjęć.
- Następny krok: rozszerzyć i uruchomić `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1 -Observe` na kodzie bazowym.

- Krok 2. Próba PowerShell potwierdziła komplet 6/6. Brak refs daje kod 0 i ZIP 5/6 oraz podmienia poprzedni ZIP. Plik zamiast katalogu daje Robocopy 16 i nadpisuje manifest przy ponowieniu.
- Następny krok: zabezpieczyć katalog refs w `scripts/pack-migration.ps1` i uruchomić `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1`.

- Krok 3. Dodano sprawdzenie katalogu przed tworzeniem katalogu wyjściowego i manifestu; źródło wymagane trafia do Robocopy także po zniknięciu między walidacją a kopiowaniem. Próba PowerShell 10/10, w tym oba ponowienia z identycznym ZIP-em i manifestem.
- Następny krok: uruchomić GIS, perf i audio offline przez `wgpy.cmd` oraz `test-audio.ps1`.

- Krok 4. Przeszły testy GIS 77/77, perf 111/111 oraz audio 286/286. Audio zgłosiło jedno ostrzeżenie SciPy o długości próbki.
- Następny krok: wygenerować i obejrzeć plansze `przed.png` i `po.png`, dołączyć archiwalne High clear/overcast do WYNIKI.md.

- Krok 5. Obejrzano dwie plansze z prób oraz archiwalne ujęcia High clear/overcast. Opublikowano WYNIKI.md i potwierdzono zgodny SHA-256 11 plików w centralnym katalogu dowodów. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: po integracji wykonać `pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1`, następnie planowy odbiór odtworzenia gry z kopii według WYNIKI.md.

## codex-b523-s25

- Krok 1. Audyt kodu, HANDOVER i raportu rundy 65 potwierdził otwarte B-523. Sonda bazowa odtworzyła dwa zapisy pod tą samą nazwą, 1 → 1 plik i zmianę SHA-256.
- Następny krok: rozszerzyć obsługę montażu w scripts/map-audit-sheets.py, następnie uruchomić `wgpy.cmd -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.

- Krok 2. Montaż przyjmuje --output-dir. Wyłączny zapis JPEG zachowuje istniejący cel i zwraca 1 przy kolizji. Testy celowane 19/19, w tym zapis i kolizja z tagiem i bez.
- Następny krok: uruchomić `wgpy.cmd -B -m pytest -q tests/scripts/test_map_audit_sheets.py tests/scripts/test_map_audit_cameras.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie perf i audio.

- Krok 3. Zaliczone testy audytu i GIS 104/104, perf 111/111 oraz audio 286/286 z jednym ostrzeżeniem SciPy. Próba CLI zachowała SHA-256 clear i potwierdziła atrybucję, sheets oraz ortho. Obejrzano 7 PNG i zweryfikowano SHA-256 20 plików po publikacji WYNIKI.md w katalogu centralnym.
- Następny krok lidera po publikacji #12: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b523-odbior, następnie odbiór High clear/overcast według WYNIKI.md. Kafle do odświeżenia: 0.

### codex-b524-s25 — rozpoznanie
- Runda 66 i HANDOVER potwierdzają otwarte B-524. Plansza dekoduje wymagane PNG przed kontrolą ekspozycji. Próba bazowa R66: 45 B, kod 1, 0/3 świeżych plików, 3/3 starych sum bez zmian.
- Następny krok poleceniem `Get-Content scripts/gate3_evidence.py | Select-Object -Skip 385 -First 165` i dodanie regresji CLI dla obu pozycji panelu.

- Regresja CLI odtworzyła traceback na bazie w 4/4 wariantach (pusty katalog lub po PASS, overcast w panelu głównym lub miniaturze). Log: artifacts/codex-b524-s25/pytest-before.log.
- Następny krok: zabezpieczyć panele edytora, a potem uruchomić `wgpy.cmd -X utf8 -B -m pytest -q tests/gate3/test_editor_renders.py -k truncated`.

- Panele przechwytują błędy dekodera PNG, a ekspozycja rozlicza je jako FAIL. Raport Markdown podaje przyczynę i ścieżkę. Regresja CLI 4/4 zaliczona.
- Następny krok: `wgpy.cmd -X utf8 -B -m pytest -q tests/gate3` oraz osobny przebieg czterech plików budżetowych GIS.

- Odbiór offline zakończony. Gate 3: 130 zaliczonych, 6 pominiętych. Budżety GIS: 77 zaliczonych. Obejrzano 3 PNG, w tym plansze z archiwalnych High clear i overcast. Raport: artifacts/codex-b524-s25/WYNIKI.md. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: zapoznać się z `git log -4 --oneline codex-b524-s25` i wykonać kontrolę Unity opisaną w WYNIKI.md, zaczynając od `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b524-odbior`.

## codex-b526-s25 — B-526

- Krok 1. Przeczytano zasady, plan BUILD-12 i ADR 0261, 0234 §9 oraz kontekst ADR 0235. HANDOVER i raporty wskazują zgłoszenie rundy 67. Kod B-519 wiąże ostatni nagłówek z wynikiem i EXE, ale przyjmuje obie wartości `development`.
- Następny krok po dopisaniu prób regresji. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/dist/test_build12_region_scenes.py tests/dist/test_build_hygiene.py -k development`
- Krok 2. Próby na śledzonych planach odtworzyły kod 0 dla Development samodzielnie i po wydaniu na obu etapach (274/326 scen). Pytest przed poprawką wykazał cztery oczekiwane porażki regresji i pięć zaliczonych kontroli.
- Następny krok po wdrożeniu kontroli flagi. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b526-s25/proba.py po`
- Krok 3. Ścisły audyt wymaga `development=False` z ostatniego nagłówka Win64 po potwierdzeniu wyniku i EXE. Sonda po poprawce daje kod 2 w czterech próbach Development, a sześć prób kontrolnych nadal daje kod 0.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/dist/test_build12_region_scenes.py tests/dist/test_build_hygiene.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 4. Pytest przez wgpy.cmd zaliczył 585/585, w tym 77/77 GIS. Obejrzano cztery PNG i zapisano WYNIKI.md z kryteriami integracji. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12, z ustawionymi `$stage` i `$meta.log`. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log`

## codex-b528-s25 — B-528

- Krok 1. Przeczytano zasady, raport rundy 68 i ADR 0012. W HANDOVER i raportach znaleziono zgłoszenie B-528, a w kodzie brak kontroli czterech pól transformacji obecnej w GlbReader przed filtrowaniem węzłów bez siatki.
- Następny krok po dopisaniu regresji High/Low. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py -k node_transform`

- Krok 2. Próba z manifestem testowym zwróciła błędny kod 0 w 10/10 przypadkach transformacji. Cztery kontrole bez wartości transformacji zaliczone. Log `artifacts/codex-b528-s25/pytest-przed.log`.
- Następny krok po wdrożeniu kontroli. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py`

- Krok 3. Preflight odrzuca każde pole transformacji z wartością różną od null i podaje indeks węzła obok kontekstu manifestu. Cały zestaw reimportu zaliczony 137/137, w tym 14/14 nowych prób i kontrola odczytu bez BIN.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py tests/dist/test_build12_scope_schema.py tests/dist/test_build12_region_scenes.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 4. Zaliczone 328/328 dla zakresu #12 i GIS (77/77 budżetów), 111/111 perf i 286/286 audio z jednym ostrzeżeniem SciPy. Obejrzano cztery PNG. Raport i dowody przygotowano w `artifacts/codex-b528-s25/`. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 i integracji, z zatwierdzonym `$stage`. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport`. Kontrola Unity i High clear/overcast według WYNIKI.md.

## codex-b530-s25 — B-530

- Krok 1. Przeczytano reguły, ADR 0012, raport r69 i HANDOVER. B-528 jest już scalone. Preflight wciąż sprawdza jedynie pozycje prymitywów.
- Następny krok po dodaniu próby: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py -k primitive_mode`.
- Krok 2. Próby reimportu High/Low na bazie: 6/6 poprawnych wejść z kodem 0 i 18/18 wadliwych wejść przepuszczonych z kodem 0. Zapisano log i JUnit.
- Następny krok: `git diff -- scripts/build12-scope.py` po dodaniu kontroli `mode` w istniejącym przebiegu siatek.
- Krok 3. Dodano kontrolę `mode` w przebiegu prymitywów z kontrolą `POSITION`. Wąska regresja po poprawce: 24/24.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py tests/dist/test_build12_region_scenes.py tests/dist/test_build12_scope_schema.py tests/dist/test_build_hygiene.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Przebiegi końcowe: 401/401 preflight, dystrybucja i GIS (77/77 bramek GIS), 111/111 perf, 286/286 audio z ostrzeżeniem SciPy. Próbki r69: 0 → 4 odrzucone GLB. Obejrzano cztery PNG. Kafle do odświeżenia: 0. Dowody i raport w artifacts/codex-b530-s25/.
- Następny krok lidera po publikacji #12 i integracji, z zatwierdzonym `$stage`: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport`. Kontrola Unity i High clear/overcast według WYNIKI.md.

## codex-b532-s25 — B-532

- Krok 1. Sprawdzono reguły, ADR 0150, 0358, 0271, HANDOVER i raporty. Na bazie eksport v1–v3 działa, ale FORMAT.txt opisuje v1–v2. Próbki i zrzut dokumentu są w artifacts/codex-b532-s25/.
- Następny krok po uzupełnieniu FORMAT.txt: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b532-s25/proba.py after`.

- Krok 2. Próba regresji na bazie: 2/2 dla v1–v2, 0/1 dla v3 z powodu brakującej wersji w FORMAT.txt.
- Następny krok po zmianie eksportera: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_export_odbl_derivative.py`.

- Krok 3. Opis rozszerzono o sekcję via-way v3. Sonda potwierdziła 3/3 zgodności manifestu i bajtów oraz zmianę wyłącznie FORMAT.txt w 3 ZIP-ach. W próbie odbioru poprzednia suma ZIP dała kod 3, aktualna 0.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_export_odbl_derivative.py tests/dist/test_package_windows.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Zaliczone 241/241 dystrybucja i GIS (77/77 wymaganych), 111/111 perf i 286/286 audio. Obejrzano PNG dokumentu przed i po. Raport i dowody skopiowano do centralnego artifacts/codex-b532-s25/. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 i integracji, z zatwierdzonym `$build` i nowym katalogiem `$dowody`: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B scripts/prepare-odbl-review.py $build $dowody`.

## codex-build12-krtg-s25 — ścisły audyt KRTG

- Krok 1. Sprawdzono zasady, ADR 0150 i 0358, §5 BUILD-12 i dowody delta2. Baza to 74/81. W trzech relacjach przypięty PBF nie zawiera całej roli from/to, więc brakuje także ID członu.
- Następny krok po wdrożeniu reguł: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/worldgen/navgraph/tests/test_turn_restrictions.py`.

- Krok 2. Dodano weryfikację SHA i relacji w przypiętym PBF, klasyfikację braków i ADR 0360. Testy ścisłego trybu i preflight 40/40.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B tools/worldgen/navgraph/build_route_graph.py --all --strict-restrictions --pbf Data/raw/osm/podlaskie-261108.osm.pbf --out-dir artifacts/codex-build12-krtg-s25/krtg`.

- Krok 3. Odtworzono KRTG 81/81 w strict z przypiętym PBF do dowodów. Wersje 73 v2 i 8 v3, 26 identycznych sekwencji oraz ID via-way. Lokalne FAIL 17 → 0.
- Krok 4. SHA wszystkich 81 binariów i ich 81 plików .meta zgadzają się z Resources i bazą delta2. Do publikacji 0 zasobów. Obejrzano 28 historycznych kadrów High na 7 planszach.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/worldgen/navgraph/tests tests/gis/test_wave_preflight.py tests/gis/test_stage_turn_restrictions.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Zaliczone 365/365 testów łączonych i 77/77 w osobnym przebiegu bramek budżetowych. WYNIKI.md zawiera listę plików i SHA.
- Następny krok lidera po odbiorze ADR 0360: `git merge --no-ff codex-build12-krtg-s25`, a potem ścisły audyt z przypiętym PBF według WYNIKI.md.

## codex-b536-s25 — parowanie w audycie rzędnych

- Krok 1. Sprawdzono zasady, ADR 0292 i 0275, HANDOVER oraz raporty rundy 72 i audytu niwelety. Commit `475506c57` już dobiera końce tego samego OSM way; pozostał brak komunikatu CLI przy pustej parze i zależny od kolejności remis kandydatów tego samego way.
- Następny krok po uzupełnieniu kodu: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_seam_z.py`.

- Krok 2. CLI jawnie zgłasza parę bez dopasowania, w tym w poleceniu wieloparowym. Dodano stabilne rozstrzygnięcie remisu i regresje graf → CLI. Zaliczone 21/21 testów szwów.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b536-s25/pomiar.py` i domknięcie bramek offline.

- Krok 3. Skan 93 par delta2 w obu kierunkach: 638/638 skojarzeń, 0 zmian, cztery pary bez wspólnej krawędzi bbox. Budżety 77/77, perf 111/111. Obejrzano trzy plansze regresji i cztery archiwalne kadry High, zweryfikowano SHA-256 źródeł kadrów.
- Następny krok: `Get-Content artifacts/codex-b536-s25/audio.log -Tail 6` i zapis raportu z kompletem dowodów.

- Krok 4. Audio 286/286 z jednym ostrzeżeniem o długości okna Welch. Raport i 16 plików dowodowych skopiowano do centralnego artifacts/codex-b536-s25; porównano SHA-256 kopii. Kafle do odświeżenia: 0. Świeże VQA #12 UNVERIFIED.
- Następny krok lidera po publikacji #12 i przejęciu gałęzi: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B tools/worldgen/qa/seam_z.py s8-02:s8-03 s8-03:s8-02 --ways 183625711 --json "$dowody/b536-s8.json"`.

## codex-b539-s25 — indeks siatki w preflight reimportu

- Krok 1. Sprawdzono instrukcje, ADR 0012, raport rundy 73 i HANDOVER. B-539 pozostaje otwarte: preflight pomija wadliwe odwołania. Baza zawiera rejestrację modułu KRTG z `5f5faff9f`, więc adapter B-538 jest zbędny.
- Następny krok po dodaniu próby regresji: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py -k node_mesh_index`.

- Krok 2. Syntetyczny kafel potwierdził 16/16 fałszywych akceptacji wadliwego indeksu. Wszystkie 12 wariantów kontrolnych przeszło. Próby objęły High i Low oraz węzły aktywne i poza sceną.
- Następny krok po poprawce: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py`.

- Krok 3. Preflight odrzuca każde niepuste odwołanie poza zakresem `meshes` lub o typie innym niż liczba całkowita. Zaliczone 28/28 przypadków B-539 oraz kontrola odczytu bez BIN.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/dist/test_build12_reimport_b317.py tests/dist/test_build12_scope_schema.py tests/dist/test_build12_region_scenes.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Dystrybucja i GIS 690/690 (wymagane GIS 77/77), perf 111/111, audio 286/286. Zakresy CLI 68 i 81. Obejrzano dwie plansze przed/po i cztery archiwalne PNG High. Raport i dowody skopiowano do centralnego `artifacts/codex-b539-s25/`. Kafle do odświeżenia: 0. Świeże VQA i reimport #12: UNVERIFIED.
- Następny krok lidera po publikacji #12 i przejęciu gałęzi, dla zatwierdzonego `$stage`: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport`.

## codex-b541-s25 — koniec śladu klatek

- Krok 1. Przeczytano reguły, ADR 0273 i rundę 74. W kodzie i raportach brak wdrożenia B-541. Własny pomiar bazowy: pełny CSV daje 1, ucięty 0, pełny mieszczący się w budżecie 0.
- Następny krok po wdrożeniu: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_stream_report_0273.py`.

- Krok 2. Pełna bramka przyjmuje `--expect-last-frame` i raportuje `frame_end` w JSON oraz tekście. Testy streamingu 103/103, w tym ucięcie, nadmiarowa klatka, oba wyniki budżetu i ślad historyczny.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Bramki GIS 77/77, perf 111/111, audio 286/286. W dowodzie CLI z rundy 74 kody po poprawce to 1 (budżet), 1 (ucięcie), 0 (pełny w budżecie) i 0 z UNVERIFIED (historyczny).
- Następny krok: `Get-Content artifacts/codex-b541-s25/stream/wyniki.json`, obejrzenie PNG i zapis WYNIKI.md.

- Krok 4. Obejrzano dwie plansze bramki przed/po i cztery archiwalne PNG High. Zapisano WYNIKI.md i zweryfikowano kopię dowodów w centralnym artifacts. Kafle do odświeżenia: 0. Przejazd i świeże PNG #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B scripts/stream-report.py --log $playerLog --frames $framesCsv --memory $memoryCsv --memory-limit-mb $limitMb --full-gate --expect-ready-scene $scene --expect-last-frame $lastFrame --json`.

## codex-b543-s25 — pokrycie liczników renderingu PC

- Krok 1. Przeczytano reguły, ADR 0266 i rundę 75. HANDOVER i raporty nie wykazują wdrożenia B-543. Parser na bazie 59fc9a909 ponownie zalicza 4666/5666 i 1/5666 w klasie zalecany, z gate_eligible=true.
- Następny krok po wdrożeniu: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py -k render_counter_coverage`.

- Krok 2. JSON i Markdown raportują pokrycie obu liczników. Wymagane p95 z niepełnej serii daje NO_DATA, przy zachowaniu statystyk diagnostycznych. Testy regresji CLI zaliczone 10/10.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. PC 303/303, wymagane GIS 77/77, perf 111/111, audio 286/286. Pięć prób A/B na tych samych wejściach potwierdziło korektę werdyktu dla 4666/5666 i 1/5666. Obejrzano PNG raportów i cztery archiwalne kadry High clear/overcast.
- WYNIKI.md i dowody skopiowano do centralnego artifacts/codex-b543-s25 i sprawdzono SHA-256. Build, import i Unity pominięto, świeże pomiary #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 i przejęciu gałęzi: `pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene knyszyn-w -Tier High -Fps 60 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany`.

## codex-b545-s25
- Krok 1. Audyt ADR 0195, HANDOVER i raportów potwierdził otwartą lukę B-545. Oba analizatory używają `np.nanmax` dla `abs(dv)` i pomijają kontrolę przy braku osi. Runda 76 mierzy 0,0600 m/s oraz PASS 3/3 po podstawieniu NaN zamiast skoku 1,0001 m/s.
- Następny krok po wdrożeniu wspólnej walidacji osi: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/scripts/test_gate12_telemetry.py`.
- Krok 2. Straight080 i okrąg sprawdzają trzy skończone osie przed obliczeniem `abs(dv)`. JSON i Markdown pokazują brak kolumny albo pierwszą wadliwą próbkę danej osi. Regresje obejmują stały ślad, skok, NaN, oba znaki Inf i stare CSV. Pytest: 128/128, w tym 77/77 GIS.
- Następny krok dla dowodu przed/po: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b545-s25/porownaj.py`.
- Krok 3. Porównano 6 wariantów CSV na prostym odcinku i 6 na okręgu przed i po. Obejrzano 2 PNG telemetrii oraz 2 plansze archiwalne DrivingLab High clear/overcast. Testy końcowe: 128/128. WYNIKI.md i dowody skopiowane do artifacts/codex-b545-s25 w repo głównym. Świeży odbiór Unity i playera #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 444162e71..codex-b545-s25 -- scripts/gate12_telemetry.py tests/scripts/test_gate12_telemetry.py` i odbiór integracyjny według WYNIKI.md.

## codex-b547-s25
- Krok 1. HANDOVER, ADR 0291, raporty i kod potwierdzają otwartą lukę. W rundzie 77 kopia D3D12 High60 r2 w miejscu r1 zmienia pokrycie z 1/2 na 2/2 i kod z 2 na 0.
- Następny krok: `Get-Content scripts/d3d-summary.py` i dodać deduplikację pełnego raportu w trybie `--expect` z zachowaniem kontroli metadanych każdej ścieżki.
- Krok 2. Tryb `--expect` liczy pełny identyczny JSON raz w pokryciu A/B i FPS. Raport wypisuje wszystkie katalogi w grupie, a każdy nadal przechodzi kontrolę skrótów. Dopisano kontrakt do ADR 0291. Testy D3D: 67/67.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Sonda ADR 0291: podstawiona kopia D3D12 High60 zmienia wynik 2/2 i kod 0 na 1/2 i kod 2. Pełny zestaw oraz pełny z kopią zachowują 2/2 i kod 0; pełny wykazuje oryginalny FAIL (p99 26,08 ms i 4 klatki >100 ms). GIS 77/77, perf 111/111, audio 286/286, D3D 67/67.
- Obejrzano PNG wyników i cztery archiwalne kadry High clear/overcast. Raport i dowody skopiowano do centralnego artifacts/codex-b547-s25 i sprawdzono SHA-256. Świeży odbiór #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B scripts/d3d-summary.py $paraAB --expect 60=2 --expect 1000=2` i próba podmiany na roboczej kopii dowodów.

## codex-b550-s25
- Krok 1. Kod, historia, HANDOVER i raporty potwierdzają otwarte B-550. Runda 78 wykazała, że plan usuwa 3/3 aktualne obrazy i 1 niepowiązany JPEG przy progu 3 dni.
- Następny krok po dodaniu regresji: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_cleanup_artifacts.py -k latest`.

- Krok 2. Próby na bazie dały 2 FAIL i 5 PASS. Plan zgłasza 9 zamiast 3 JPEG dla dwóch pogód i traci poprawny obraz z mieszanego rejestru.
- Następny krok po wdrożeniu ochrony: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_cleanup_artifacts.py tests/scripts/test_map_audit_sheets.py`.

- Krok 3. Sprzątanie chroni obrazy wskazane przez bieżące rejestry obu pogód. Testy retencji i publikacji: 38 PASS, 1 SKIP z powodu uprawnień dowiązań w Windows.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. GIS 77/77. Sonda rzeczywistego CLI na kopiach archiwum: 4 → 1 usunięcie dla jednej planszy i 8 → 2 dla osobnych pogód. Plany i usunięte ścieżki są zgodne, SHA-256 zachowanych dowodów potwierdzone.
- Następny krok: `Push-Location tools/perf; & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider; Pop-Location`.

- Krok 5. Perf 111/111, audio 286/286 (jedno ostrzeżenie SciPy). Obejrzano cztery PNG High clear/overcast na kopiach archiwum. Raport i dowody skopiowano do centralnego artifacts/codex-b550-s25 i potwierdzono SHA-256. Świeży odbiór #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff c9d04fafa..codex-b550-s25 -- scripts/cleanup-artifacts.py tests/scripts/test_cleanup_artifacts.py` i próba na kopii archiwum zgodnie z WYNIKI.md.

## codex-b552-s25
- Krok 1. B-552 jest otwarte. Historia analizatora, HANDOVER i raporty potwierdzają brak deduplikacji. Runda 79: kopia zwiększa n z 3 do 4, tworzy ci90 i daje kod 0.
- Następny krok po dodaniu regresji: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_sweep_analyze.py -k duplicate`.

- Krok 2. Próby regresyjne ujawniły pięć kopii z błędnym kodem 0; pozostałe pięć prób wykazało brak kolumny `duplicate_of`.
- Następny krok po wdrożeniu deduplikacji: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Analizator wskazuje reprezentanta i wyłącza kopie z obu dopasowań. Powtórka D83 na identycznych skrótach śladów dała 4 wiersze CSV, n=3, rangę 3, ci90=null i kod 2. Kontrola niezależna zachowała n=4 i kod 0.
- Następny krok po testach pcperf i GIS: `Push-Location tools/perf; & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider; Pop-Location`.

- Krok 4. Pierwszy pełny przebieg wykazał błąd danych testu obciążenia: brak deklaracji rozgrzewki. Po uzupełnieniu danych 10/10 prób B-552 przechodzi. Perf 111/111.
- Następny krok: `Get-Content artifacts/codex-b552-s25/pytest-pcperf-gis.log, artifacts/codex-b552-s25/pytest-audio.log -Tail 10` po ukończeniu testów.

- Krok 5. Zaliczone PC/GIS 390/390, w tym GIS 77/77, perf 111/111 i audio 286/286 z ostrzeżeniem SciPy. Obejrzano cztery kadry archiwalne High clear/overcast przed i po delcie 2 oraz porównanie D83. Raport i dowody skopiowano do centralnego `artifacts/codex-b552-s25` i zweryfikowano SHA-256. Kafle do odświeżenia: 0. Świeże kadry #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `git diff 0dc451a93..codex-b552-s25 -- tools/pcperf` i `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b552-s25/proba-d83.py`.

## codex-b554-s25
- Krok 1. B-554 jest otwarte. Runda 80, HANDOVER i kod potwierdzają, że dodatnie liczniki normalnych i NaN nie wpływają na werdykt bez wierszy usterek. Eksporter liczy liczbę siatek osobno dla obu usterek.
- Następny krok po dodaniu regresji: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_editor_renders.py -k audit_input`.

- Krok 2. Baza: 3 FAIL, 12 PASS w próbach CLI. Brak wiersza normalnych lub NaN daje kod 0, a częściowa lista daje kod 1 bez diagnostyki brakujących wpisów.
- Następny krok po wdrożeniu kontroli: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`.

- Krok 3. Werdykt uwzględnia dodatnie liczniki normalnych i NaN. JSON i Markdown wskazują różnicę między licznikami a liczbą odpowiednich wierszy. Pakiet Gate 3: 145 PASS, 6 SKIP.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Na sześciu parach wejść z rundy 80 oba przypadki z brakującym wierszem dały PASS/0 → FAIL/1. W każdej próbie 2/2 renderów i 8 kontroli. GIS 77/77, perf 111/111, audio 286/286 z ostrzeżeniem SciPy.
- Obejrzano planszę wyników i cztery archiwalne kadry High clear/overcast przed i po delcie 2. Raport WYNIKI.md i dowody skopiowano do centralnego `artifacts/codex-b554-s25`, SHA-256 zgodne dla 115/115 plików. Świeży odbiór #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 23435e22e..codex-b554-s25 -- scripts/gate3_evidence.py tests/gate3/test_editor_renders.py`, następnie przeliczyć Gate 3 na kopii zachowanego eksportu zgodnie z WYNIKI.md.

## codex-b555-s25 · B-555
- Audyt: tylko runda 81 opisuje B-555. W bieżącym kodzie brak walidacji szerokości rekordów. Obie kopie wadliwych wejść r81 dały 0. Nadmiarowe pole VRAM zamieniło 300/380/460/540 MiB na 300/380/380/380 MiB.
- Następny krok: wdrożyć sprawdzanie szerokości w obu CSV, następnie uruchomić `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tools/pcperf/tests/test_boot_memory.py`.
- Walidacja wdrożona w parserze obu CSV. Test celowany: 24/24. Wejścia r81: kontrola 0 i PERSISTENT_GROWTH, process.csv 2 (wiersz 128, 7/8), events.csv 2 (wiersz 5, 5/6).
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Odbiór offline: pcperf 319/319, GIS 77/77, tools/perf 111/111, audio 286/286 z ostrzeżeniem SciPy. Obejrzano dwie plansze CLI oraz porównanie czterech archiwalnych kadrów Bokiny High clear/overcast. Unity i player #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git cherry-pick b37cfda8e^..codex-b555-s25`, potem pomiar B-226 High/60 i Low/30 zgodnie z `docs/owner/B-226.md`.

## codex-backlog-r83-s25
- Krok 1. Przeczytano reguły projektu, standard grafiki, plan #12 i raport rundy 82. Baza audytu `e08934d4c`.
- Następny krok: `rg -n '^def |^class ' scripts/package-windows.py scripts/stream-report.py scripts/gate12_telemetry.py` i porównanie kandydatów z archiwum.
- Krok 2. Przeszukano 903 raporty centralne, w tym 73/73 rund 10–82. Wybrano do sondy brak zarządzanej biblioteki gry. B-501 obejmuje bibliotekę runtime Mono. Dla krańców śladu pamięci ADR 0273 już wymaga ręcznej kontroli w odbiorze B-546.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-backlog-r83-s25/proba.py`.
- Krok 3. Sonda B-557: komplet, brak DLL i pusta DLL dały 0 dla postbuildu, kontroli manifestu, suchej próby i ZIP. Usunięcie po postbuildzie dało 1/2/2 w kontroli i obu trybach pakowacza. GIS i dystrybucja 697/697.
- Następny krok: `Get-Content -Encoding utf8 artifacts/codex-backlog-r83-s25/wyniki.json` i przygotowanie plansz z raportu oraz archiwalnych kadrów VQA.
- Krok 4. Raport WYNIKI.md zawiera jeden wiersz B-557, TOP-20 oraz kryteria odbioru. Obejrzano planszę sondy i cztery archiwalne kadry High Bokiny clear/overcast przed i po delcie 2. Świeże kadry #12 UNVERIFIED. Kafle do odświeżenia: 0. Kopia centralna zweryfikowana SHA-256 dla 51 plików.
- Następny krok lidera po publikacji #12: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-backlog-r83-s25/proba.py`, następnie zlecić B-557 według WYNIKI.md.

## codex-backlog-r84-s25
- Krok 1. Baza audytu `405f0439c`. Przeczytano zasady, standard grafiki, raport rundy 83, HANDOVER oraz ADR 0266 i 0273. Wyłączono skrypty ścieżki budowy #12.
- Następny krok: `rg -n '^def |^class ' scripts/stream-report.py scripts/gate12_telemetry.py tools/pcperf/pacing_attribution.py` i deduplikacja względem archiwum.
- Krok 2. Porównano kandydatów z raportami i historią. Do odtworzenia wybrano niepełny poślizg koła w `scripts/gate12_telemetry.py` oraz brak odczytu fokusu w `tools/pcperf/pacing_attribution.py`. Przeczytano ADR 0195 i 0333.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-backlog-r84-s25/proba.py`.
- Krok 3. Odtworzono B-558: 0,08 s blokady, FAIL i 2/3 przejazdów zmieniają się w 0,00 s, PASS i 3/3 po utracie ośmiu próbek albo całej kolumny. B-559: brak fokusu w CSV zmienia 13 czystych przycięć na 13 przypisanych do `not_foreground`.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/scripts/test_gate12_telemetry.py tools/pcperf/tests/test_pacing_attribution.py`.
- Krok 4. GIS i dwa zestawy analizatorów: 191/191. Obejrzano planszę prób i cztery archiwalne kadry High clear/overcast przed i po delcie 2. Kafle do odświeżenia: 0. Świeży odbiór #12: UNVERIFIED.
- WYNIKI.md zawiera B-558 i B-559 na osobnych plikach. Raport i dowody skopiowano do centralnego artifacts/codex-backlog-r84-s25, SHA-256 zgodne dla 75/75 plików.
- Następny krok lidera po publikacji #12: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-backlog-r84-s25/proba.py, następnie zlecić B-558 i B-559 według WYNIKI.md.
## codex-b558-s25
- Krok 1. Raport rundy 84, HANDOVER i kod potwierdzają otwarte B-558. ADR 0195 i rejestrator potwierdzają, że Unity DrivingLab zapisuje również koła zaparkowanej naczepy w trybie solo. Runner solo zapisuje tylko koła ciągnika.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py` po dodaniu walidacji konfiguracji i pokrycia poślizgu.
- Krok 2. Analizator wymaga rozpoznanej konfiguracji, pełnego zestawu kół i skończonych próbek w oknie ruchu podczas hamowania. Niepełny ślad ma osobną metrykę obserwowaną i odpada z obu serii powtarzalności. Pierwsze uruchomienie testów analizatora i budżetów GIS: 141/141.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b558-s25/proba.py C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r84-s25/b558` i końcowa weryfikacja pytest oraz dowodów.
- Krok 3. Końcowy pytest 141/141. Sonda przed/po na 21 identycznych parach CSV, obejrzane dwie plansze PNG. WYNIKI.md i dowody skopiowane centralnie, 105/105 plików zgodnych według SHA-256. Kafle do odświeżenia: 0. Zapis i kadry #12: UNVERIFIED.
- Następny krok lidera po publikacji #12: `pwsh scripts/build-windows.ps1 -SkipBuild -Run -Exe <Kamion.exe> -Scene DrivingLab -Tier High -Autopilot straight080 -Speed 80 -RunSeconds 70 -ExtraPlayerArgs '-telemetry','1','-trailer','solo'`. Pełna procedura odbioru w WYNIKI.md.

## codex-b560-s25
- Krok 1. Raport rundy 85, archiwum raportów, HANDOVER, ADR 0266 i parser potwierdzają otwarte B-560. Recorder zapisuje oba liczniki, a parser uzupełnia ich brak zerem.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b560-s25/proba.py przed` na syntetycznej próbce rundy 85.
- Krok 2. Próba bazowa na 20 ocenach klasy. W 14 z 19 prób kontrolnie wadliwych parser wystawił PASS, a trzy zakończyły się wyjątkiem. Cztery odczyty diagnostyczne pominęły informację o braku liczników.
- Następny krok: `git diff -- tools/pcperf/pc_metrics.py tools/pcperf/tests/test_pc_metrics.py` po wdrożeniu ścisłego sprawdzania liczników.
- Krok 3. Ocena klasy waliduje obecność, typ i wartość liczników. Sonda po zmianie zwróciła PASS dla jawnych zer i INVALID dla pozostałych 19 ocen. Diagnostyka wskazuje brak licznika.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Testy PC/GIS 428/428, perf 111/111 i audio 286/286. Obejrzano planszę sondy oraz archiwalne High clear i overcast. Kafle do odświeżenia: 0. Kontrola playera i świeżych kadrów #12: UNVERIFIED.
- WYNIKI.md i dowody skopiowano do centralnego artifacts/codex-b560-s25. Zgodność SHA-256 407/407 skopiowanych plików.
- Następny krok lidera po publikacji #12: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B tools/pcperf/pc_metrics.py <katalog-pomiaru> --class zalecany --out <nowy-prefiks> i porównanie liczników z [PCMET] done.

## codex-b562-s25
- Krok 1. Sprawdzono zasady, ADR 0273, HANDOVER i raporty. Parser nie obsługuje odrzucenia sceny bez `WorldRegionRoot`. Sonda bazowa zapisana w `artifacts/codex-b562-s25/before/`, kody 0/0/1/0.
- Następny krok: `git diff -- scripts/stream-report.py tests/gis/test_stream_report_0273.py docs/adr/0273-swiat-streaming-kafli-paczki-jako-dystrybucja.md` po dodaniu obsługi parsera i testów.
- Krok 2. Parser raportuje odrzuconą scenę wraz z przyczyną i numerem linii pełnego logu. Obie bramki stosują filtr trasy. Dodano regresje CLI i dopisek w ADR 0273.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Sonda przed/po 0/0/1/0 → 0/1/1/1, statystyki i SHA-256 obu CSV zgodne. Pytest 205/205. Obejrzano planszę i archiwalne kadry High clear/overcast. Raport i dowody skopiowane do centralnych artifacts. 0 kafli do odświeżenia, player #12 UNVERIFIED.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b562-s25`, następnie pełna bramka i kontrola Unity według `artifacts/codex-b562-s25/WYNIKI.md`.

## codex-b563-s25
- Krok 1. Raport rundy 87, HANDOVER, historia Gate 3 i eksporter potwierdzają otwarte B-563. `base_map` i inwentarz używają tych samych ścieżek `AssetDatabase.GetAssetPath`. Przeczytano zasady, standard grafiki oraz powiązane ADR 0046 i 0103.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b563-s25/proba.py przed`.
- Krok 2. Próba bazowa CLI. Pełny wpis 4096 px daje FAIL/1 przy 22,4 MB, pusty inwentarz PASS/0 przy 0,0 MB, obcy wpis PASS/0 przy 1,4 MB. Trzy poprawne konfiguracje przechodzą. Brak jednej mapy użytej przez dwa materiały też daje PASS/0.
- Następny krok `git diff -- scripts/gate3_evidence.py tests/gate3` po dodaniu walidacji i testów regresji.
- Krok 3. Kontrola budżetu wymaga jawnego wpisu dla każdej niepustej mapy bazowej. JSON `missing_base_maps` i Markdown wskazują każdy materiał wraz ze ścieżką. Dodano pięć przypadków regresji CLI i uzupełniono inwentarz prób albedo.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Gate 3 i GIS 227 zaliczonych, 6 pominiętych; audio 286 zaliczonych; perf 111 zaliczonych. Siedem par sondy ma zgodne hasze wejść. Trzy niespójne przypadki zmieniły PASS/0 na FAIL/1. Obejrzano planszę i archiwalne kadry High clear oraz overcast.
- Raport i dowody skopiowano do centralnego `artifacts/codex-b563-s25`, zgodność SHA-256 151/151 plików. Świeży odbiór #12 `UNVERIFIED`. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 `& ./scripts/gate3-evidence.ps1 -Region bialystok-industrial-c -Tiers High -Lightings clear,overcast -Width 1920 -Height 1080 -OutDir <katalog-fazy>` zgodnie z procedurą slotu w WYNIKI.md.

## codex-b566-s25
- Krok 1. Raport rundy 88, HANDOVER i historia skryptu potwierdzają otwarte B-566. Oba warianty ortofoto czytają RGB poza granicą rastra bez maski. Przeczytano zasady, standard grafiki oraz ADR 0010 i 0066.
- Następny krok `git diff -- scripts/map-audit-sheets.py tests/scripts/test_map_audit_sheets.py` po dodaniu odczytu maski, oznaczania luk i regresji.
- Krok 2. Montaż i ortho liczą pokrycie po wykadrowaniu, kreskują luki i pomijają kadry z zerowym pokryciem. Dodano regresje na syntetycznych GeoTIFF, także dla poprawnych czarnych pikseli i kadru obróconego.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` oraz sonda przed/po.
- Krok 3. Sonda przed/po: przy pokryciu 0% obydwa kadry zmieniły kod 0 → 1 i publikację 2 → 0 JPEG. Obejrzano PNG pięciu przypadków oraz archiwalne High clear i overcast. Podpis źródła dopasowano do szerokości wąskiego panelu. Odczyt r9 dla dwóch kamer dał 100%.
- Następny krok `Get-Content artifacts/codex-b566-s25/pytest.log, artifacts/codex-b566-s25/audio.log, artifacts/codex-b566-s25/perf.log` po zakończeniu testów, następnie skopiowanie dowodów i raportu do centralnych artifacts.
- Krok 4. Montaż/GIS 109/109, perf 111/111, audio 288/288 z jednym ostrzeżeniem Welcha. WYNIKI.md i dowody skopiowane centralnie, zgodność SHA-256 83/83. Kafle 0, świeże kadry i montaże #12 UNVERIFIED.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b566-s25` i odbiór High clear/overcast według WYNIKI.md.

## codex-b569-s25
- Krok 1. Przeczytano zasady, standard grafiki, ADR 0312, HANDOVER i raporty. B-569 otwarte: B-565 porównuje skrajne wartości czasu i nie sprawdza kolejności próbek.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b569-s25/proba.py przed` po przygotowaniu sondy.
- Krok 2. Próba bazowa CLI. Cztery wadliwe wywołania dały kod 0 i łącznie 5 PNG, w tym 2 w mieszanej partii. Cztery kontrole dały kod 0 i po 1 PNG.
- Następny krok `git diff -- tools/telemetry/plot_input_feel.py tests/scripts/test_plot_input_feel.py docs/adr/0312-sterowanie-pc-limit-boczny-onset-klawisza-lusterko-za-naczepa.md` po wdrożeniu walidacji.
- Krok 3. Wczytywanie sprawdza pierwszą sąsiednią parę z nierosnącym czasem, raportuje numery linii CSV i zachowuje kontrolę granic A/B. Regresje obejmują mieszane partie, oba tryby CLI, puste linie oraz ślady jednopróbkowe. Doprecyzowano ADR 0312.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_plot_input_feel.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` oraz sonda po.
- Krok 4. Sonda przed/po: cztery wadliwe wywołania 0 → 2, łącznie 5 → 0 PNG, w mieszanej partii 2 → 0. Cztery poprawne PNG mają identyczne SHA-256. Wykresy i GIS 90/90, w tym budżety 77/77. Audio 297/297 z jednym ostrzeżeniem Welcha, perf 111/111.
- Obejrzano planszę sterowania i archiwalne High clear/overcast. WYNIKI.md oraz dowody skopiowano centralnie, zgodność SHA-256 73/73 plików. Świeże kadry i ślady #12 mają status UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 `git merge --no-ff codex-b569-s25`, potem próba CLI na parze odbiorowej i kontrola Unity według `artifacts/codex-b569-s25/WYNIKI.md`.
## codex-b572-s25
- Krok 1. Przeczytano zasady, standard grafiki oraz ADR 0195. Raport rundy 90, wcześniejsze raporty, HANDOVER i historia kodu potwierdzają otwarte B-572. CLI zapisuje każdy PNG od razu pod nazwą opartą na `stem`.
- Następny krok `git diff -- tools/telemetry/plot.py tests/scripts/test_telemetry_plot.py docs/adr/0195-autopilot-prosta-0-80-0.md` po dodaniu kontroli całej partii i regresji.
- Krok 2. CLI planuje ścieżki całej partii i sprawdza kolizje przed rysowaniem. Dodano regresje dla plików, katalogów i wielkości liter na Windows oraz uzupełniono ADR 0195.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_telemetry_plot.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Sonda przed/po na archiwalnych śladach 40 t potwierdziła cztery kolizje 0 → 2. W każdym przypadku powstało 0 nowych PNG, a trzy istniejące PNG zachowały SHA-256. Trzy poprawne przypadki zachowały wszystkie PNG bajt w bajt. Obejrzano wykresy i archiwum High clear oraz overcast.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_telemetry_plot.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem audio i perf.
- Krok 4. Eksporter i GIS 83/83, w tym budżety 77/77. Audio 303/303 z jednym ostrzeżeniem Welcha, perf 111/111. WYNIKI.md i dowody skopiowano centralnie, zgodność SHA-256 61/61. Odbiór bieżących śladów i kadrów #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12: git merge --no-ff codex-b572-s25 oraz kontrola DrivingLab według artifacts/codex-b572-s25/WYNIKI.md.

## codex-b574-s25
- Krok 1. Przeczytano zasady, standard grafiki, ADR 0022, raport rundy 91 i HANDOVER. B-574 otwarte. Automatyczny wybór korzysta z katalogu on, a niepełne trójki są pomijane bez diagnostyki.
- Następny krok `pwsh -NoProfile -File artifacts/codex-b574-s25/proba.ps1 przed` na wejściach rundy 91.
- Krok 2. Próba bazowa ośmiu zestawów dała wyłącznie kod 0. Trzy mieszane zestawy dały po jednym pomiarze, trzy próby bez kompletnej trójki nie opublikowały żadnego. Zapisano stdout, stderr i SHA-256 wejść.
- Następny krok `git diff -- scripts/wire_gaps.py tests/scripts/test_wire_gaps.py` po walidacji wejść i dodaniu regresji.
- Krok 3. CLI sprawdza każdą wskazaną kamerę lub sumę ID z trzech katalogów. Raportuje brakujące ścieżki i zachowuje metryki kompletnych kamer. Dodano regresje dla obu trybów, pustego wejścia i kamery obecnej tylko w off albo solid.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` i sonda po.
- Krok 4. PASS offline. Pytest 102/102 (budżety 77/77), audio 303/303 z jednym ostrzeżeniem Welcha, perf 111/111. Sonda 8/8 zachowała SHA-256 dostępnych wejść i stdout. Z sześciu wadliwych prób wszystkie zmieniły kod 0 na 1.
- Obejrzano planszę sondy i archiwum High clear/overcast. WYNIKI.md i dowody skopiowano centralnie, zgodność SHA-256 58/58. Kafle do odświeżenia 0. Świeże kadry #12 UNVERIFIED.
- Następny krok lidera po publikacji #12 `git merge --no-ff codex-b574-s25`, potem uruchomienie kontroli pełnych i niepełnych trójek High clear/overcast według `artifacts/codex-b574-s25/WYNIKI.md`.

## codex-b576-s25
- Krok 1. Przeczytano zasady, standard grafiki, ADR 0010, raport rundy 92 i wpisy HANDOVER. B-576 otwarte: suma nadal używa niewalidowanych est_android_bytes, B-500 i B-563 są obecne.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b576-s25/proba.py przed`.
- Krok 2. Próba bazowa z klatkami rundy 92 odtworzyła 63,0 MB i PASS/0 po wpisie −2 000 000 B. Brak pola i tekst przerwały raport tracebackiem. Poprawna kontrola 66,0 MB dała FAIL/1, komplet 64,0 MB i wariant z 0 B dały PASS/0.
- Następny krok `git diff -- scripts/gate3_evidence.py tests/gate3/test_texture_budget.py` po dodaniu walidacji i regresji.
- Krok 3. Gate 3 waliduje est_android_bytes jako nieujemny Int64 z eksportera. Wadliwe wartości wykluczono z sumy i rankingu. Zachowano kontrole wymiarów, kompresji, map bazowych i tierów. Dodano regresje CLI.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3` oraz sonda `proba.py po`, budżety GIS, audio i perf.
- Krok 4. Gate 3 160 PASS i 6 pominiętych, budżety GIS 77/77, audio 303/303 (ostrzeżenie Welcha), perf 111/111. Próba po daje FAIL/1 i 65,0 MB dla sześciu wadliwych wejść. Poprawne kontrole zachowały kody i sumy.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b576-s25/porownaj.py`, następnie obejrzenie PNG i publikacja WYNIKI.md.
- Krok 5. Porównano fazy i obejrzano planszę High clear/overcast. Dziewięć wejść przed/po i 18 PNG w fazie po zweryfikowano przez SHA-256. Opublikowano WYNIKI.md i dowody centralnie (172/172 zgodne pliki). Świeży eksport i PNG #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12 `git merge --no-ff codex-b576-s25`, potem kontrola Unity i raportu Gate 3 według `artifacts/codex-b576-s25/WYNIKI.md`.

## codex-b578-s25
- Krok 1. Audyt kodu, HANDOVER, raportów i ADR 0195 potwierdził otwarte B-578. Prosta uzależnia obie kontrole od pojedynczego potwierdzenia sprzęgu, a okrąg B-354 i poślizg B-558 mają własne ścieżki.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b578-s25/proba.py przed`.
- Krok 2. Sonda przed zmianą: 5/7 PASS, w tym odczepienie całego przejazdu, brak kolumny, pojedyncze odczepienie przy hamowaniu i pusta próbka siodła. Nieskończony kąt dał FAIL bez wskazania wiersza.
- Następny krok: wdrożyć walidację pełnego okna i uruchomić `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py`.
- Krok 3. Dodano wymagane próbki sprzęgu i geometrii z okna od pierwszego gazu do pierwszej próbki zatrzymania włącznie, wraz z diagnostyką JSON/Markdown. Pierwszą próbę testów zakłócił zapis flag jako True/False zamiast 1/0 w syntetycznych CSV. Po skorygowaniu zapisu: 88/88 PASS.
- Następny krok `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b578-s25/proba.py po`, następnie budżety GIS, audio i perf.
- Krok 4. PASS offline: telemetria 88/88, GIS 77/77, audio 303/303 (ostrzeżenie Welcha), perf 111/111. Sonda: cztery PASS → FAIL, w tym wiersz 5401 przy hamowaniu. Wszystkie 7 par CSV ma zgodny SHA-256 i identyczne metryki hamowania.
- Następny krok `Get-Content artifacts/codex-b578-s25/WYNIKI.md`, potem skopiować raport i dowody do centralnych artifacts i sprawdzić SHA-256.
- Krok 5. Obejrzano PNG przed/po i archiwum High clear/overcast z delty 2. Opublikowano WYNIKI.md i dowody centralnie. SHA-256 zgodny dla 87/87 plików. Świeże kadry i przejazdy #12 UNVERIFIED. Kafle 0.
- Następny krok lidera po publikacji #12: git merge --no-ff codex-b578-s25, potem analiza nagrań #12 i kontrola Unity według artifacts/codex-b578-s25/WYNIKI.md.

## codex-b580-s25
- Krok 1. Audyt CLAUDE, zasad agentów, anti-slop, ADR 0177 i 0010, HANDOVER, raportów i kodu potwierdził otwarte B-580. Odtworzono błąd na CSV rundy 94. Po zamianie kolumn CPU/GPU mediana GPU wyniosła 9,00 zamiast 36,00 ms, a skoki GPU 0/2 zamiast 2/2. Oba wadliwe nagłówki przeszły z kodem 0.
- Następny krok: wdrożyć odczyt po nazwach i uruchomić `pwsh -NoProfile -File artifacts/codex-b580-s25/proba.ps1 po`.
- Krok 2. CLI przypisuje cztery pola czasów po nazwach i odrzuca brak lub duplikat pola z kodem 1. Sonda po daje w obu poprawnych wariantach GPU 36,00 ms, CPU 9,0 ms i 2/2 skoków. Testy p99_gpu obejmują nową regresję i B-380.
- Następny krok: uruchomić `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, pełne perf z tools/perf i testy audio.
- Krok 3. Perf 114/114, GIS 77/77, audio 305/305 z jednym ostrzeżeniem Welcha. Na zapisanym Gate 3 Low B oba warianty dają po poprawce GPU 29,00 ms, CPU 21,8 ms oraz pokrycie 2139/2270 i skoki 1/5. Przed poprawką wariant z przestawionymi kolumnami miał pokrycie 2270/2270 i skoki 0/5.
- Następny krok: obejrzeć `artifacts/codex-b580-s25/przed.png`, `po.png` i planszę High clear/overcast, zapisać `artifacts/codex-b580-s25/WYNIKI.md` oraz zweryfikować kopię centralną.
- Krok 4. Obejrzano plansze przed/po i archiwalne High clear/overcast. WYNIKI.md i dowody skopiowano centralnie. SHA-256 zgodny dla 23/23 plików. Świeże kadry i telemetria #12 UNVERIFIED. Kafle 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b580-s25`, potem pomiar na CSV z #12 i kontrola Unity według `artifacts/codex-b580-s25/WYNIKI.md`.

## codex-b582-s25
- Krok 1. Przeczytano reguły, ADR 0010/0328, HANDOVER i raporty. B-582 otwarte. Pełny audyt dwóch WAV rundy 95 potwierdził, że obecna selekcja pozostawia przekroczenie 16× bez korekty.
- Następny krok po wdrożeniu wspólnego pomiaru: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b582-s25/proba.py','po')`.
- Krok 2. Korektor sprawdza SHA-256 i maksimum 4×/16× przed kwalifikacją oraz weryfikuje to samo maksimum po korekcie. Z pełnego CSV wybiera jednorazowe WAV PCM16. Regresje korektora 6/6 PASS. Sonda 24 000 próbek: −0,928 → −1,100 dBTP w 16×, kontrolny SHA-256 zachowany.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','-p','no:cacheprovider','tools/audio/tests')` oraz zebranie wyników GIS, perf i audytu kopii banku.
- Krok 3. PASS offline: audio 313/313 (ostrzeżenie Welcha), GIS 77/77, perf 114/114. Kopia banku: 398 plików, 175 kwalifikujących się WAV, 0 korekt. Obejrzano wykres próbek oraz archiwalne High clear/overcast przed i po delcie 2. Raport i dowody skopiowano centralnie, 39/39 zgodnych SHA-256. Świeże kadry i bank #12 UNVERIFIED. Kafle 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b582-s25`, potem audyt kopii banku z odbioru i kontrola zgodnie z `artifacts/codex-b582-s25/WYNIKI.md`.

## codex-b584-s25
- Krok 1. Przeczytano reguły i ADR 0333, sprawdzono HANDOVER, raporty i historię kodu. B-584 otwarte. CLI przekazuje dowolny float jako próg CPU tła bez walidacji.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b584-s25/proba.py przed`.
- Krok 2. Sonda przed zmianą odtworzyła 18 sukcesów CLI dla 20 wadliwych wejść. Pozostałe 2 próby (osobny token -inf) dały kod 2 bez JSON. W 10 raportach wystąpił literał spoza standardu JSON. W pierwszej próbie sondy użyto domyślnego offsetu 0,5 s zamiast 0,25 s z rundy 96. Powtórzenie z offsetem źródłowym objęło wszystkie 13 wolnych klatek.
- Następny krok: wdrożyć sprawdzenie zakresu i wykonać `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pacing_attribution.py`.
- Krok 3. Dodano walidację progu CPU przed odczytem wejść. Sonda po poprawce daje 20/20 diagnoz JSON z kodem 2 i 16/16 zgodnych wyników dla prawidłowych progów. Regresje sprawdzają też równość z progami 0, 35 i 100, dopasowanie zegara, próg klatek i fokus.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests`, potem budżety GIS, perf z tools/perf i testy audio.
- Krok 4. PASS offline: PC perf 369/369, GIS 77/77, perf 114/114, audio 313/313 z jednym ostrzeżeniem Welcha. Zweryfikowano zgodność SHA-256 wejść i 16 prawidłowych wyników przed/po. Wygenerowano PNG z pomiaru i planszę archiwalną High clear/overcast.
- Następny krok: obejrzeć PNG, opublikować `Get-Content artifacts/codex-b584-s25/WYNIKI.md` oraz porównać SHA-256 kopii centralnej.
- Krok 5. Obejrzano PNG przed/po i archiwalną planszę High clear/overcast. Opublikowano WYNIKI.md z propozycjami wierszy i kontrolą dla lidera. Zweryfikowano SHA-256 dla 236/236 kopii centralnych i zgodność 4 archiwalnych podglądów z metadanymi. Pomiar i kadry #12 UNVERIFIED, kafle 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b584-s25`, potem przeliczyć zapisany przebieg Win64 #12 według `artifacts/codex-b584-s25/WYNIKI.md`.

### 2026-12-06 — codex-b586-s25, baza B-586
- Kod i raporty potwierdzają brak bramki pomiaru asfaltu. Sonda rundy 97 daje kod 0 w obu próbach: 2 → 1 próbek i RGB 110/110/110 → 80/80/80 w drugim katalogu.
- Następny krok: wdrożyć bramkę, następnie uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_static_audit_cli.py`.

### 2026-12-06 — codex-b586-s25, bramka asfaltu
- Dodano `frames --only ... --require-road` i testy regresji dla udziału 0% i 50%, pustego ROI oraz zachowania wcześniejszych reguł wyboru.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_static_audit_cli.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### 2026-12-06 — codex-b586-s25, weryfikacja CLI
- Sonda potwierdziła 0 dla kompletu i 2 dla utraty `route-b` (0%, wymagane >50%). Oba pomiary High na planszy archiwalnej dały po próbce dla każdej fazy. Dodano do obrazu testowego linię horyzontu rozdzielającą neutralne pola, aby asercja nieba sprawdzała tę samą populację. Testy CLI: 47/47.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, o ile trwający przebieg nie daje wyniku tych czterech modułów.

### 2026-12-06 — codex-b586-s25, odbiór offline PASS
- Pełny przebieg: 124/124 (47 testów CLI i 77 w czterech modułach budżetowych). Porównano PNG i logi obu trybów. Unity #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b586-s25/WYNIKI.md'`; wykonać sekcję „Kontrola lidera po publikacji #12”.

## codex-b588-s25 — odtworzenie luki

- Raport rundy 98, ADR 0291/0266/0010, HANDOVER i kod potwierdzają otwarte B-588. Na kopii High/60 kontrola (26,08 ms) i obie mutacje (`null`, −1) dają kod 0 i pokrycie 1/1 + 1/1. Logi w `artifacts/codex-b588-s25/przed-*.txt`.
- Następny krok: po dodaniu walidacji uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

## codex-b588-s25 — walidacja p99

- `--expect` wyklucza z pokrycia D3D raporty z brakującym lub wadliwym p99. Wiersz pozostaje w tabeli, ostrzeżenie wskazuje plik oraz wartość. ADR 0291 opisuje regułę. Testy skryptu: 78 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b588-s25 — odbiór offline zakończony

- 155 testów zaliczonych (78 D3D + 77 GIS). Kontrola High/60: 1/1 + 1/1, kod 0. `null` i −1: 1/1 + 0/1, kod 2. Obejrzano kadry archiwalne i planszę pomiarów. Kafle do odświeżenia: 0. Raport i dowody skopiowane do centralnych artefaktów.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b588-s25/WYNIKI.md' -Encoding utf8`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/d3d-summary.py $paraAB --expect 60=1`.

## codex-b590-s25
- Krok 1. Przeczytano zasady, raport rundy 99, B-383 i ADR 0285/0302/0303. Historia i raporty potwierdzają, że B-590 jest otwarte. Sonda przed zmianą odtworzyła wybór zależny od kolejności (29,98 m).
- Następny krok: `git diff -- tools/ui/build_nav_trips.py tests/scripts/test_build_nav_trips.py` po walidacji punktów końcowych i dodaniu regresji.
- Krok 2. Generator odrzuca rozbieżne końce przed zapisem i podaje ID obydwu linków z punktami EPSG:2180. Dodano regresje dla obu kolejności, trybu --check, ról, precyzji i fallbacku.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tests/scripts/test_build_nav_trips.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 3. Sonda potwierdziła dwa kody procesu 1 i identyczny SHA-256 pliku wyjściowego w obu kolejnościach. Kontrola i fallback są identyczne bajtowo przed/po. Obejrzano PNG sondy i archiwum obu pogod. Testy pytest nadal w toku.
- Następny krok: `Get-Content artifacts/codex-b590-s25/pytest.log -Tail 30`, następnie dopisać wynik i skopiować dowody do centralnych artifacts.
- Krok 4. Odbiór offline zaliczony: 89/89 (77 budżetowych GIS i 12 testów generatora GPS). Dodatkowy przebieg: 105/107, dwa błędy na danych DW678 poza generatorem GPS. Świeże kadry i przejazd w playerze UNVERIFIED. Lista kafli do odświeżenia w B-590 jest pusta. Szczegóły w `artifacts/codex-b590-s25/WYNIKI.md`.
- Następny krok dla lidera po publikacji #12 i integracji: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/ui/build_nav_trips.py --check`. Potem odbiór Win64 w Tykocinie z raportu.

## codex-b592-s25 — odtworzenie luki

- Kod, HANDOVER i raporty potwierdzają otwarte B-592. Sonda rundy 100 zwróciła kod 0 dla obu par mimo spadku pokrycia z 2/2 do 1/2 i wzrostu sky_top z 74,51% do 86,27%.
- Następny krok po wdrożeniu bramki: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_light_metrics_b592.py`.

## codex-b592-s25 — bramka pokrycia

- Dodano `frames --require-sky`, pokrycie w konsoli i JSON, dokumentację ADR 0080 oraz regresje. Przeszło 25 testów metryk światła, w tym B-423 i B-525.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b592-s25 — odbiór offline PASS

- Przeszły 102 testy (25 metryk światła, 77 budżetowych GIS). Pełna para: 2/2 i kod 0. Ubytek route-b: 1/2, maska 0%, kod 1 i identyczny SHA-256 poprzedniego JSON. Obejrzano planszę sondy oraz archiwum High clear i overcast (1/1 przed i po dla każdej pogody).
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b592-s25/WYNIKI.md'`; wykonać kontrolę na finalnych parach High. Kafle do odświeżenia: 0.

## codex-b594-s25 — odtworzenie luki

- Przeczytano zasady, raport rundy 101 i ADR 0266. Kod, historia, HANDOVER i centralne raporty potwierdzają otwarte B-594. Sonda przed zmianą: 8,5 s przy znacznikach 3,0 i 28,0 s daje PASS/0 i `gate_eligible=true`, również jako ostatni wpis w zestawie czterech ładowań.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests`.

## codex-b594-s25 — walidacja parsera

- Parser sprawdza każdą parę znaczników w `loads[]`, podaje obie wartości przy sprzeczności i kończy kodem 2. Próby precyzji, zgodności wstecznej, sentinela oraz błędnych wartości przeszły w zestawie 18/18 testów celowanych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Pełny pakiet PCPerf i cztery wymagane pliki GIS: 501 zaliczonych, kod 0. Ponowna sonda potwierdziła zgodne SHA-256 obu poprawnych raportów i dokładne diagnozy dla 10 wadliwych wejść.
- Następny krok: `Get-Content -Encoding utf8 artifacts/codex-b618-s25/WYNIKI.md`, następnie publikacja i porównanie kopii artefaktów przez `Get-FileHash`.

- Krok 4. PASS offline. Obejrzano PNG porównania prób i cztery archiwalne kadry High clear/overcast przed deltą 2 i po niej. WYNIKI.md zawiera dowody, propozycje statusów oraz kontrolę Win64 i Unity dla lidera. Świeży odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 2a87254d0..codex-b618-s25`, potem `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b618-s25/WYNIKI.md'` i porównanie śladu Win64 #12 z kopiami z powielonym nagłówkiem.

## codex-b594-s25 — odbiór offline zaliczony

- Zaliczone 893 testy (384 PC, 77 GIS, 114 perf, 318 audio). Sonda przed/po: zgodne 8,5 s PASS/0, zgodne 25,0 s FAIL/1, sprzeczne 8,5/25,0 s przechodzi z PASS/0 na kod 2. Obejrzano PNG sondy oraz archiwalne High clear/overcast. Skopiowano i zweryfikowano 89 plików dowodowych. Świeży odbiór #12 pozostaje `UNVERIFIED`, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b594-s25/WYNIKI.md'`, następnie kontrola oryginału i zmodyfikowanej kopii finalnego przebiegu High/60 według raportu.

## codex-b596-s25 — odtworzenie

- Zasady, ADR 0333, HANDOVER i centralne WYNIKI sprawdzone. B-596 pozostaje otwarte. Sonda rundy 102 w obu formatach potwierdziła 14 klatek i 13 czystych przekroczeń w kontroli oraz 13 klatek i 12 przekroczeń po zmianie `frame_ms` na NaN lub puste pole. Wszystkie próby zwróciły 0.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pacing_attribution.py`.

## codex-b596-s25 — walidacja atrybucji

- Po korekcie zegara czytnik odrzuca zły `frame_ms` w oknie i CLI zastępuje wcześniejszy JSON diagnozą `invalid_frame_ms`, kod 2. ADR 0333 uzupełniony. Testy celowane 109/109 sprawdzają oba formaty, stare raporty, przebieg kontrolny, wadliwe próbki poza oknem i puste okno.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b596-s25 — odbiór offline

- 909 testów zaliczonych (400 PC, 77 GIS, 114 perf, 318 audio), 20 prób CLI zaliczonych. Obejrzano PNG przed/po i archiwum High clear/overcast. Skopiowano 166 plików dowodowych i potwierdzono SHA-256. Świeży odbiór #12 `UNVERIFIED`, 0 kafli do odświeżenia.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b596-s25/WYNIKI.md'` i kontrola przejazdu oraz kadrów według raportu.

## codex-b598-s25 — odtworzenie

- Przeczytano zasady, ADR 0260, HANDOVER i centralne WYNIKI. B-598 nadal otwarte. Sonda przed zmianą dała PASS/0 dla kontroli 326/326, przerwy 316/326, stałego zwolnienia 0/326 i CSV bez `parking_state`.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py`.

## codex-b598-s25 — walidacja postoju

- Analizator wymaga `parking_in=1` oraz `0.05 < parking_state <= 1` w każdej próbce od `t0+5 s`. Markdown i JSON pokazują pokrycie oraz pierwszą wadliwą próbkę z plikiem, polem i czasem. Testy celowane: 106/106.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## codex-b598-s25 — odbiór offline

- Zaliczone 615 testów (106 analizatora, 77 GIS, 114 perf, 318 audio). W 10 porównaniach CLI kontrola pozostała PASS 326/326, a zwolnienie 120–129 s zmieniło PASS na FAIL 316/326 przy kodzie 0. Obejrzano PNG porównania i archiwalne High clear/overcast. Skopiowano i zweryfikowano SHA-256 dla 114 plików dowodowych. Świeży odbiór #12 pozostaje `UNVERIFIED`, 0 kafli do odświeżenia.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b598-s25/WYNIKI.md'` i kontrola telemetrii z DrivingLab według raportu.

## codex-b600-s25
- Krok 1. Brak wdrożenia B-600 w kodzie, historii i raportach. Sonda rundy 104 odtworzyła `PASS/0`, `FAIL/1`, `PASS/0` dla 512, 50 i braku pomiaru. Dowody w `artifacts/codex-b600-s25/przed/`.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gate3`
- Krok 2. Kontrola uwzględnia brak powierzchni jako `no_measurement_area`, z osobnymi licznikami pokrycia i zakresu. JSON i Markdown pokazują materiał i mapę. Testy: Gate 3 168 zaliczonych, 6 pominiętych; GIS 77/77.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b600-s25/porownaj.py`
- Krok 3. Siedem par prób CLI i plansze przed/po sprawdzone. Odbiór offline zaliczony, świeży eksport i kadry #12 `UNVERIFIED`. Raport `artifacts/codex-b600-s25/WYNIKI.md` oraz dowody skopiowano do centralnych artefaktów. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 6afe25dcf..2b85c1d28 -- scripts/gate3_evidence.py tests/gate3/test_texel_density.py`, potem odbiór Unity opisany w WYNIKI.md.

## codex-b602-s25
- Krok 1. Przeczytano zasady, raport rundy 105 i ADR 0240/0260/0137/0142. HANDOVER, raporty i kod potwierdzają otwarte B-602. Własna próba przed zmianą odtworzyła 0 i raport dla `--check --texel=nan` oraz `--texel=inf`.
- Następny krok po wdrożeniu walidacji: `pwsh -NoProfile -File artifacts/codex-b602-s25/proba.ps1 -Faza po`.
- Krok 2. Dodano walidację zakresów przed odczytem wejścia i testy regresji dla obu trybów, zapisu `-inf` ze spacją oraz zerowego biasu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/rendering/test_thin_shadow_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Testy: 112/112. Na 28 parach wywołań potwierdzono 22 odrzucenia przed pomiarem, identyczne raporty poprawnych prób oraz `no_measurement` dla pustej selekcji. Obejrzano planszę porównawczą i archiwum obu pogód, zweryfikowano SHA-256 źródeł PNG.
- Następny krok: `Get-Content artifacts/codex-b602-s25/WYNIKI.md` po zapisaniu raportu i skopiowaniu dowodów do katalogu centralnego.
- Krok 4. Opublikowano WYNIKI.md i dowody w `C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b602-s25/`. Zweryfikowano SHA-256 wszystkich 155 skopiowanych plików. Kafle do odświeżenia: 0. Świeży visual QA pozostaje do odbioru lidera.
- Następny krok lidera po publikacji #12: `git diff 5a44938e6..codex-b602-s25` i kontrola High clear/overcast z komendą z WYNIKI.md.

## codex-b604-s25

- Krok 1. Kod, historia, HANDOVER i raporty potwierdzają otwarte B-604. Sonda przed zmianą odtworzyła pozorny iloraz pełnego HD ×3,41 na jednolitym obrazie. Zapisano również pełną macierz archiwalną High clear i overcast.
- Następny krok po poprawce filtra: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b604-s25/proba.py po`.
- Krok 2. Sumy okna 7 × 7 liczone w float64 po odjęciu poziomu pierwszego piksela. Raport jawnie oznacza iloraz przy zerowej bazie. Dodano asercje dla jednolitych klatek i bezpośredniego uśredniania szachownicy z replikacją brzegu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. PASS offline, 544 testy zaliczone. W trzech rozdzielczościach płaskie pary dają 0,00 → 0,00 i nieokreślony iloraz. Szachownica zgadza się z referencją, a pełna macierz archiwalna High zachowuje identyczny raport i 8 JPG. Obejrzano trzy plansze PNG. Zweryfikowano SHA-256 83 plików skopiowanych do centralnych artefaktów. Świeży odbiór #12 `UNVERIFIED`, 0 kafli do odświeżenia.
- Następny krok lidera po publikacji #12: `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b604-s25/WYNIKI.md'` i planowy visual QA według raportu.

## codex-b606-s25
- Krok 1. Sprawdzono HANDOVER, raporty i historię skryptu. B-606 jest otwarte. Odtworzono bazę na pięciu trójkach rundy 107. Dla trzech równych kadrów i solid=off audyt zwraca 0 px, 0 przerw oraz kod 0.
- Następny krok: `git diff -- scripts/wire_gaps.py tests/scripts/test_wire_gaps.py` po wdrożeniu statusu próbki i trybu --require-wire.
- Krok 2. Audyt zapisuje status próbki, metryki null dla 0 px i osobny mianownik jasnego tła. Dodano --require-wire i próby regresyjne.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/scripts/test_wire_gaps.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 3. Audyt przewodów i cztery bramki budżetowe GIS: 106 zaliczonych (83,75 s). Log: artifacts/codex-b606-s25/pytest.log.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b606-s25/dowody.py`
- Krok 4. Obejrzano porównanie sześciu prób PNG przed/po i archiwum High clear/overcast. Tryb zwykły: 0. --require-wire: 1, trzy ID w stderr, sześć wyników w stdout. Raport i dowody skopiowano do centralnego artifacts/codex-b606-s25/.
- Następny krok dla lidera po publikacji #12: `git log --oneline 5d32ee49a..codex-b606-s25` i kontrola Gate 3 według WYNIKI.md. Świeże Unity UNVERIFIED, kafle do odświeżenia: 0.

## codex-b608-s25

- Krok 1. B-608 jest otwarte według kodu, historii, HANDOVER i raportu rundy 108. Odtworzono pięć prób offline. W środku śladu 12/11 daje kod 0 i maksimum 0,010 m/s, a 8/11 kończy się wyjątkiem KeyError.
- Następny krok po wdrożeniu: `pwsh -NoProfile -File artifacts/codex-b608-s25/proba.ps1 po`.
- Krok 2. Kontrola liczby pól przed przypisaniem kolumn oddziela wadliwe próbki od rankingu i kontekstu kół. Dodano regresje dla obu szerokości, krańców śladu i metadanych z wielowierszowym polem. Obie środkowe próby zwracają kod 1, po 2 ważne kroki i ranking.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_route_jolt.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. PASS offline, 144 testy zaliczone (64,79 s). Obejrzano planszę pięciu prób CLI i archiwum High clear/overcast przed deltą 2 i po niej. Skopiowano i zweryfikowano SHA-256 51 plików w centralnych artefaktach. Świeży odbiór #12 pozostaje UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 9c6657de1..codex-b608-s25`, a następnie `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b608-s25/WYNIKI.md'` i kontrola przejazdu oraz obu pogód według raportu.

## codex-b610-s25

- Krok 1. Kod, historia, HANDOVER i raporty potwierdzają otwarte B-610. Sonda przed zmianą odtworzyła kod 1 dla 1,14 → 2,14 s przy limicie 1,00 s i kod 0 dla odstępu 1,00 s przy dokładnym limicie poniżej 1 s. Oba formaty raportu są zgodne.
- Następny krok po wdrożeniu porównania dziesiętnego: `pwsh -NoProfile -File artifacts/codex-b610-s25/proba.ps1 po`.
- Krok 2. Bramka porównuje dokładne odstępy dziesiętne zapisane w CSV z dziesiętnym limitem CLI. Sonda po zmianie daje kod 0 na przesuniętej granicy i kod 1 powyżej granicy w tekście oraz JSON. Dopisano regresje i kontrakt do ADR 0273.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_stream_report_0273.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Raport streamingu i cztery testy budżetowe GIS: 212 zaliczonych (71,75 s). Log: artifacts/codex-b610-s25/pytest.log.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b610-s25/plansza.py`, potem obejrzenie PNG i publikacja WYNIKI.md.
- Krok 4. Obejrzano planszę porównawczą i archiwum High clear/overcast przed deltą 2 i po niej. Zweryfikowano SHA-256 110 plików skopiowanych do centralnych artefaktów. Świeży odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: git diff e40361004..codex-b610-s25, potem pełna bramka przejazdu Win64 według WYNIKI.md w centralnych artefaktach.

## codex-b612-s25

- Krok 1. Kod, HANDOVER i raporty potwierdzają otwarte B-612. Sonda przed zmianą odtworzyła kod 0 i 1/2 zgodnych klipów dla braku i podmiany WAV. Z opcją demo brak daje kod 1 z tracebackiem już po zapisaniu banku.
- Następny krok po wdrożeniu kontroli pod blokadą: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b612-s25/proba.py','artifacts/codex-b612-s25/po')`.
- Krok 2. Walidacja pliku i SHA-256 zachowanych wpisów odbywa się pod blokadą przed zapisem. Dodano regresje dla braku i podmiany z demo i .meta. ADR 0328 opisuje odmowę i ponowienie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests','tests/audio/test_gps_process_pack.py')` oraz sonda i cztery testy GIS.
- Krok 3. Sonda po zmianie potwierdziła odmowę w czterech uszkodzonych próbach i 2/2 zgodnych SHA po każdym ponowieniu. W pierwszym przebiegu audio instrumentacja testu obejmowała również odczyty dowodowe poza blokadą. Ograniczono ją do sprawdzanego wywołania generatora.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests','tests/audio/test_gps_process_pack.py')`.
- Krok 4. PASS offline, 340 testów audio i 77 GIS. Porównano obie plansze z pomiarów i 4 archiwalne kadry High. Dodatkowe 3 próby na kopii z .meta i demem potwierdziły odmowę i naprawę. Opublikowano i zweryfikowano SHA 201 plików dowodowych. Świeży odbiór #12 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b612-s25/WYNIKI.md' i kontrola SHA, importu, odsłuchu oraz kadrów według raportu.

## codex-b614-s25

- Krok 1. Kod, historia, HANDOVER i centralne raporty potwierdzają otwarte B-614. Sonda przed zmianą odtworzyła fałszywy kod 0 dla `--tol=inf` i `--ceiling=inf`. Wszystkie 10 wadliwych ustawień utworzyło raport i nadpisało go w powtórce z istniejącym plikiem.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b614-s25/proba.py','po')`.

- Krok 2. CLI odrzuca nieskończone progi i ujemną tolerancję przed odczytem WAV. Dodano regresje dla komunikatów, zachowania raportu i tolerancji zero. Kontrakt zapisano w ADR 0313.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests')` oraz sonda po zmianie i cztery testy GIS.

- Krok 3. Pakiet audio: 343 zaliczone, jedno ostrzeżenie Welch w teście voice_qa. Cztery bramki budżetowe GIS: 77 zaliczonych. Pierwsze wywołanie sondy po zmianie przekazało katalog zamiast ścieżki do skryptu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b614-s25/proba.py','po')`, następnie `pwsh -NoProfile -File artifacts/codex-b614-s25/plansza.ps1`.

- Krok 4. PASS offline. Sonda potwierdziła 10 odmów bez katalogu wyjścia, 10 zachowanych SHA raportów i 5 zgodnych poprawnych pomiarów. Obejrzano PNG przed/po i archiwum High clear/overcast. Skopiowano i zweryfikowano 164 pliki oraz manifest SHA-256. Świeży odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 9dbec1c09..codex-b614-s25`, potem `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b614-s25/WYNIKI.md'` i pomiar Win64 według ADR 0313.

## codex-b616-s25

- Krok 1. Kod, historia, HANDOVER i centralne raporty potwierdzają otwarte B-616. Trzy kopie prób rundy 112 dały przed zmianą kod 0, po 4 wiersze CSV bez pola machine i po dwa dopasowania z rangą 3. Zmiana hosta i p50 zmienia współczynniki z (2, 3, 4) na (−13, 9, 10).
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests/test_sweep_analyze.py`.

- Krok 2. Kontrola całej serii rozpoznaje hosty po przycięciu spacji i ujednoliceniu wielkości liter. CSV zachowuje nazwy i wszystkie 4 wiersze. Obie próby mieszane dają kod 2 i 0 użytych punktów w obu modelach. Kontrola zachowuje kod 0, n=4 i rangę 3. Regresje D83: 74 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Pełny pakiet PCPerf: 408 zaliczonych (52,46 s). Cztery bramki budżetowe GIS: 77 zaliczonych (65,52 s). Oba kody 0. Logi w artifacts/codex-b616-s25.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b616-s25/plansza.py`, następnie obejrzenie PNG i publikacja WYNIKI.md.

- Krok 4. PASS offline. Potwierdzono 3 pary prób i 12 modeli, obejrzano planszę D83 oraz 4 archiwalne kadry High clear/overcast przed deltą 2 i po niej. Skopiowano i zweryfikowano 97 plików oraz manifest SHA-256. Świeży odbiór #12 UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff a492454e6..codex-b616-s25`, potem `Get-Content -Encoding utf8 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b616-s25/WYNIKI.md'` i analiza serii Win64 oraz kontrola High według raportu.

## codex-b618-s25

- Krok 1. Kod, historia, HANDOVER i centralne WYNIKI potwierdzają otwarte B-618. Odczytano ADR 0333 i 0266. Sonda przed zmianą: obie kontrole 14 klatek i 13 czystych przekroczeń. Powtórzony `frame_ms` obniża licznik do 12, a `cpu_other_pct` do 0, przy kodzie 0.
- Następny krok po wdrożeniu: `pwsh -NoProfile -File artifacts/codex-b618-s25/proba.ps1 po`.

- Krok 2. Kontrola nagłówków, diagnoza JSON i regresje wdrożone. Sonda po zmianie: 10 odmów z kodem 2 i 2 zgodne kontrole z kodem 0. Testy atrybucji: 125 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b621-s25 · B-621
- Kwerenda kodu i raportów potwierdziła lukę po B-598. Przeczytano reguły i ADR wskazane w rundzie 114.
- Sonda bazowa: poprawny postój 326/326 PASS, zwolnienie przy 120 s 325/326 FAIL, cofnięcie i NaN 325/325 PASS. Brak kolumny t kończy CLI kodem 1.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py`.
- Walidacja t działa przed wyznaczeniem okna; oba raporty wskazują pierwszą wadę i źródłowy CSV. Dla braku kolumny wskazują nagłówek.
- Sonda po zmianie: 7/7 wadliwych osi bez zaliczenia, każda z kodem CLI 0; trzy poprawne osie zachowują werdykt i pokrycie. Dodano regresje CLI.
- Następny krok: `Get-Content artifacts/codex-b621-s25/pytest.log,artifacts/codex-b621-s25/audio.log,artifacts/codex-b621-s25/perf.log`, porównać i obejrzeć PNG.
- Odbiór offline zakończony: 194 telemetria/GIS, 343 audio (1 ostrzeżenie Welch), 137 tools/perf. Obejrzano PNG sondy i cztery ujęcia archiwalne High clear/overcast.
- WYNIKI.md i dowody skopiowane do centralnych artifacts/codex-b621-s25. Świeży pomiar #12 UNVERIFIED, 0 kafli do odświeżenia.
- Następny krok lidera po publikacji #12: `git diff 3faa34124..codex-b621-s25 -- scripts/gate12_telemetry.py tests/scripts/test_gate12_telemetry.py` i kontrola postoju według WYNIKI.md.

## codex-b624-s25
- Krok 1. Przeczytano zasady, raport rundy 115, HANDOVER i ADR 0286, 0328 oraz 0271. Kod nadal wybiera tryb GPS z pola `family` i odczytuje rekord po surowym zapisie ścieżki. Raporty potwierdzają zgłoszenie B-624.
- Następny krok: `git diff -- tools/audio/limit_clip_peaks.py tools/audio/tests/test_limit_clip_peaks.py`
- Krok 2. Sonda przed zmianą: sprzeczne `family` kończy się kodem 0, zapisuje 2 WAV i daje 0/1 zgodnych SHA. Poprawnie opisany alias kończy się `KeyError`.
- Następny krok: `git diff -- tools/audio/limit_clip_peaks.py tools/audio/tests/test_limit_clip_peaks.py`
- Krok 3. Dopasowanie GPS po rozwiązanej ścieżce manifestu, odrzucanie konfliktów przed zapisem i regresje aliasów, sprzeczności oraz efektu spoza banku.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')`
- Krok 4. 425 testów offline OK, kod 0. Sonda potwierdziła odmowę konfliktu (kod 2, 0 zapisów), zgodne SHA kontroli/aliasu oraz oba szczyty ≤ −1 dBTP. Obejrzano PNG. Bank źródłowy w worktree ma 100/100 zgodnych SHA.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b624-s25`, potem kontrola banku i odsłuch Win64 zgodnie z `artifacts/codex-b624-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b627-s25 · B-627

- Krok 1. Raport rundy 116, HANDOVER i historia perfgate potwierdzają otwarte B-627. `cmd_compare` odrzuca wykryty cel wejścia B. Sprawdzono kontekst ADR 0152, 0266 i 0332.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b627-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą odtworzyła 0% (30/60) i 100% (60/30) klatek powyżej 1,5× celu. Obie pary podały kod 0 i zapisały raport. Pierwszą próbę sondy uzupełniono o wymagane metadane fixture.
- Następny krok: `git diff -- tools/perf/src/perfgate/cli.py tools/perf/tests/test_report.py`.

- Krok 3. CLI porównuje oba cele przed bootstrapem. Sonda po zmianie potwierdziła 2 odmowy bez tabeli i zapisu oraz 4 zgodne raporty z identycznymi wierszami metryk. Dodano regresje CLI.
- Następny krok: z `tools/perf` uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`, potem z katalogu worktree bramki GIS i audio.

- Krok 4. 143 perfgate, 77 GIS, 348 audio (jedno ostrzeżenie Welch). Przejrzano plansze PNG przed/po i archiwum High clear/overcast. Moduł CLI potwierdził zachowanie istniejącego `--out` przy odmowie.
- Raport i dowody skopiowano do centralnych artefaktów. Odświeżenie kafli: 0. Świeże kadry i próbki builda #12: UNVERIFIED.
- Odtworzenie sondy z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b627-s25/proba.py' po`.
- Następny krok lidera po publikacji #12: `git diff bb5d68792..codex-b627-s25`, następnie integracja i kontrola według WYNIKI.md.

## codex-b630-s25 · B-630

- Krok 1. Raport rundy 117, HANDOVER, historia kodu i ADR 0241 potwierdzają otwarte B-630. `analyse_frames` przekazuje dalej percentyle z pojedynczego dodatniego odczytu.
- Następny krok z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B ../../artifacts/codex-b630-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą potwierdziła 3 pary, −12 ms i dwa TAK przy 1/120 oraz 99/120 odczytów wariantu. Rozrzedzona baza 1/120 też dawała 3 pary.
- Następny krok: `git diff -- tools/perf/src/perfgate/gpuab.py tools/perf/tests/test_gpuab.py docs/adr/0241*`.

- Krok 3. Dodano próg 100 odczytów GPU, pokrycie w Markdown, opis ADR i siedem wariantów regresji CLI.
- Następny krok z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.

- Krok 4. Przeszło 154 testów perfgate. Sonda przed/po potwierdziła granicę 99/100, rozrzedzoną bazę i serię mieszaną. Porównano 84 hashe wejść, obejrzano planszę i archiwum High.
- Następny krok: `Get-Content artifacts/codex-b630-s25/pytest-gis.log,artifacts/codex-b630-s25/pytest-audio.log` po zakończeniu obu testów, następnie spisać odbiór.

- Krok 5. Zakończono odbiór offline: 154 perfgate, 77 GIS, 348 audio (jedno ostrzeżenie Welcha). Raport i dowody skopiowano do centralnych artefaktów i sprawdzono hashe.
- Następny krok lidera po publikacji #12: `git diff 2c2ab4f04..codex-b630-s25`, integracja oraz kontrola według `artifacts/codex-b630-s25/WYNIKI.md`. Świeże kadry #12 i A16 UNVERIFIED, 0 kafli.

## codex-b633-s25 · B-633

- Krok 1. Raport rundy 118, HANDOVER, historia kodu i ADR 0140 potwierdzają otwarte B-633. Preflight porównuje rozmiary chunków. Wytwórca manifestu już zapisuje SHA-256.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b633-s25/proba.py przed`.

- Krok 2. Sonda CLI przed zmianą: zgodny i podmieniony GLB po 72 B dają OK (kod 0) przy identycznym mtime. Brak i wadliwy SHA również przechodzą. GLB o długości 73 B daje FAIL (kod 1).
- Następny krok: `git diff -- tools/refs/sbs_pairs.py tests/gis/test_sbs_pairs.py docs/adr/0140-sbs-poses-r2.md`.

- Krok 3. Preflight porównuje SHA-256 strumieniowo. Brak lub zły format skrótu daje FAIL. Dodano regresje CLI, przypadki wadliwego manifestu i kontrolę braku chunka. Uzupełniono ADR 0140.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b633-s25/proba.py po`, następnie testy GIS.

- Krok 4. Sonda po zmianie zwróciła kody 0/1/1/1/1 wobec 0/0/0/0/1 przed. 234 GIS/SBS (w tym 77 bramek), 154 perf i 353 audio (jedno ostrzeżenie Welcha). Manifest z Git zawiera 64/64 skrótów. Obejrzano plansze przed i po oraz archiwum High.
- Następny krok: `Get-Content artifacts/codex-b633-s25/WYNIKI.md` i skopiowanie dowodów do centralnych artefaktów.

- Krok 5. Raport i 10 plików dowodowych zapisano lokalnie i skopiowano do centralnych artefaktów. Sprawdzono skróty kopii. W raporcie są proponowane statusy oraz instrukcja kontroli #12.
- Następny krok lidera po publikacji #12: `git diff 4ddd169a8..codex-b633-s25`, następnie integracja i odbiór według WYNIKI.md. Kafle do odświeżenia: 0.

## codex-b636-s25 · B-636

- Krok 1. Raporty rundy 119, HANDOVER, ADR 0195 i historia kodu potwierdzają otwarte B-636. Analizator nadal mnoży liczbę próbek blokady przez globalną medianę. B-558 już sprawdza kanały, a B-621 waliduje czas postoju.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r119-s25/proba.py' artifacts/codex-b636-s25/przed-r119`.

- Krok 2. Sonda rundy 119 odtworzyła bazę na tym worktree. Trzeci ślad 10 ms daje 0,080 s i FAIL, a 5/20 ms daje 0,040 s i PASS. Droga hamowania jest w obu seriach taka sama.
- Następny krok: `git diff -- scripts/gate12_telemetry.py tests/scripts/test_gate12_telemetry.py docs/adr/0195*` po poprawce.

- Krok 3. Zsumowano odstępy kończące się w próbkach blokady. Dodano walidację osi straight080, diagnostykę w JSON i Markdown, regresje CLI oraz opis konwencji w ADR 0195.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Sonda przed/po potwierdziła 0,040 → 0,085 s i PASS → FAIL dla nieregularnego śladu oraz kompletność 2/3 w obu zakresach. Zgodne są hashe 15 par wejść. Obejrzano obie plansze i archiwum High. Pierwszy test duplikatu używał zaokrąglonego znacznika, który oznaczał cofnięcie. Poprawiono wejście, kopiując dokładny znacznik poprzedniego wiersza.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie perf i audio.

- Krok 5. Odbiór offline zakończony. Przeszło 130 testów telemetrii, 77 GIS, 154 perf i 354 audio (jedno istniejące ostrzeżenie Welcha). Raport WYNIKI.md i dowody skopiowano do centralnych artefaktów i sprawdzono SHA-256 wszystkich 114 kopii.
- Następny krok lidera po publikacji #12: `git diff 11e0b5ce6..codex-b636-s25`, integracja i seria straight080 zgodnie z centralnym `artifacts/codex-b636-s25/WYNIKI.md`. Świeże kadry i wynik playera #12 UNVERIFIED. Kafle do odświeżenia: 0.

## codex-b638-s25
- Krok 1. Raport rundy 120 i HANDOVER potwierdzają zgłoszenie, a kod na gałęzi wciąż oceniał całą serię. Sonda przed zmianą dała kody `1, 0, 0, 0, 0`, w tym fałszywy `VALID` po powrocie do 30 FPS i przy odcinku pośrodku logu.
- Następny krok po wdrożeniu (z `tools/perf`): `$env:PYTHONPATH = Join-Path (Get-Location) 'src'; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/test_compare_quality.py`.
- Krok 2. Analizator wykrywa pierwszy odcinek poniżej 1 FPS trwający co najmniej 30 s. Sonda po zmianie dała `1, 1, 0, 1, 0`; dodano dziewięć regresji CLI. W pierwszym przebiegu suite jeden przypadek zatrzymał się w fabryce danych, która konwertowała czas nieskończony na int; przypadek korzysta teraz z surowej linii DIAG.
- Następny krok (z `tools/perf`): `$env:PYTHONPATH = Join-Path (Get-Location) 'src'; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider`.
- Krok 3. Odbiór offline zakończony. Perfgate 163/163, cztery bramki GIS 77/77. Obejrzano wykresy przed i po oraz archiwalne ujęcia High clear/overcast z delty 2. Raport i 30 plików dowodowych skopiowano do centralnego `artifacts/codex-b638-s25` z weryfikacją SHA-256. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff e2bb58a83..codex-b638-s25 -- tools/perf`, potem `perfgate check <katalog-pomiaru>` przy planowym odbiorze mobilnym.

## codex-b640-s25 · B-640

- Krok 1. Raport rundy 121, HANDOVER, ADR 0177 i historia pliku potwierdzają otwarte B-640. B-379 sprawdza sąsiedztwo skoków, B-615 waliduje frame_ms. Obecny parser t_s nadal podaje NaN do maski i przerywa partię przy tekście.
- Następny krok (z tools/perf): `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B p99_spikes.py --summary ../../artifacts/codex-b640-s25/wejscia/nan-skok.csv ../../artifacts/codex-b640-s25/wejscia/kontrola.csv`.

- Krok 2. Sonda przed zmianą odtworzyła ciche odrzucenie skoku w pełnym raporcie i skrócie (5 → 4 klatki, 3 → 2 skoki, p99 54,80 → 49,85 ms). Inf daje kod 0, tekst i fizycznie brakujące pole kończą się tracebackiem. Poprawiono przekazywanie --summary w sondzie i powtórzono bazę.
- Następny krok po wdrożeniu (z tools/perf): `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/test_p99_spikes.py`.

- Krok 3. Dodano walidację t_s przed wyznaczeniem okna, diagnostykę CSV i testy obu trybów CLI. ADR 0177 opisuje zachowanie partii.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b640-s25/proba.ps1 po`, następnie pełne perf, cztery bramki GIS i audio przez test-audio.ps1.

- Krok 4. Sonda potwierdziła 10 odrzuceń i 2 kontynuacje partii w obu trybach. Cztery pary plików stdout poprawnych śladów są identyczne. Obejrzano PNG przed/po i archiwum High. Zweryfikowano skróty czterech źródłowych kadrów i ich metadanych. Perf 179/179, GIS 77/77.
- Następny krok: `Get-Content artifacts/codex-b640-s25/pytest-audio.log -Tail 10` po zakończeniu test-audio.ps1, potem publikacja i sprawdzenie kopii dowodów.

- Krok 5. Audio 354/354 (jedno istniejące ostrzeżenie Welcha). Raport i dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 wszystkich 112 kopii.
- Następny krok lidera po publikacji #12: `git diff 9ffa362e4..codex-b640-s25`, integracja oraz kontrola A16 Low i High clear/overcast według WYNIKI.md. Kafle do odświeżenia: 0.

## codex-b642-s25 · B-642

- Krok 1. Raport rundy 122, HANDOVER i historia skryptu potwierdzają otwarte B-642. Sonda przed zmianą odtworzyła RGB 180/180/180 z nieba oraz fałszywą medianę partii 130/130/130.
- Następny krok: zastosować maskę nieba w selektorze asfaltu, po zmianie uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b642-s25/proba.py artifacts/codex-b642-s25/po`.
- Krok 2. Selektor korzysta z istniejącej maski. Odbiór CLI 51/51. Sonda po zmianie wykazała po 36% kandydatów w oknach horyzontu i zachowała RGB 80/80/80 w partii oraz w obu dolnych oknach. Regresje obejmują też selekcję i pomiar nieba w `photos`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie perf z katalogu `tools/perf` i audio przez `test-audio.ps1`.
- Krok 3. GIS 77/77, perf 179/179, audio 354/354 (ostrzeżenie Welcha). Obejrzano syntetyczne PNG przed/po i archiwum High clear/overcast z oboma oknami. Raport i dowody skopiowano do centralnych artefaktów, SHA-256 zgodne dla 54/54 plików. Świeże kadry #12 UNVERIFIED, kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12: `git diff 0abb6ac4b..codex-b642-s25`, integracja oraz kontrola High według `artifacts/codex-b642-s25/WYNIKI.md`.

### codex-b644-s25 — B-644, odtworzenie offline
- HANDOVER i kod potwierdzają zakres B-617. W archiwum High clear/overcast kontrola, kopia innej kamery i ponowny zapis dały kod 0, po 4 wiersze i 9 produktów.
- Następny krok po zmianie walidacji: `pwsh -NoProfile -File artifacts/codex-b644-s25/proba-archiwum.ps1 -Etap po`.

### codex-b644-s25 — B-644, zmiana walidacji
- Odbiór porównuje wymiary i odcisk RGB wszystkich wymaganych kombinacji osobno w before i after. Zaktualizowano ADR 0341 i dodano 5 prób regresji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b644-s25 — B-644, odbiór offline
- Po zmianie kontrola zachowuje kod 0, 4 wiersze i 9 plików o tych samych SHA-256. Kopia i ponowny zapis wracają z kodem 2, wskazują obie kamery i ścieżki, tworzą 0 produktów. Pytest 102/102, w tym cztery zestawy budżetowe. Obejrzano PNG High clear i overcast.
- Unity i kafle: 0 uruchomień, 0 do odświeżenia. Raport: `artifacts/codex-b644-s25/WYNIKI.md`. Następny krok lidera po publikacji #12: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b644-odbior` po sprawdzeniu PHONE_RUN.

### codex-b646-s25 — B-646, odtworzenie offline
- HANDOVER, raporty i kod potwierdzają brak kontroli brzegów. Sonda rundy 124 odtworzona z niezależnym ostatnim numerem klatki 720. Oba ucięcia 13 → 10 próbek zmieniają 6500 → 5000 MB i kod 1 → 0. Luka w środku daje kod 1.
- Następny krok po wdrożeniu kontroli: `pwsh -NoProfile -File artifacts/codex-b646-s25/proba.ps1 -Etap po`.

### codex-b646-s25 — B-646, wdrożenie i regresje
- Pełna bramka ocenia osobno oba brzegi i odstępy wewnętrzne. 231 testów raportu i czterech zestawów budżetowych zaliczonych. Sondy CLI obu ucięć zwracają 1 po podaniu granic i zachowują 0 w trybie archiwalnym.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`; następnie perf z katalogu `tools/perf` i plansza wyników offline.

### codex-b646-s25 — B-646, dowody i przekazanie
- Odbiór offline PASS. Raport i cztery zestawy GIS 231/231, audio 363/363 (jedno ostrzeżenie Welcha), perf 179/179. Obejrzano PNG sondy przed/po i archiwum High clear/overcast. Unity 0 uruchomień, kafle do odświeżenia 0.
- Raport `artifacts/codex-b646-s25/WYNIKI.md`. Następny krok lidera po publikacji #12: `git diff d9074a410..codex-b646-s25`, integracja oraz przejazd i kontrola VQA według raportu.

### codex-b648-s25 — B-648, odtworzenie offline
- W kodzie, HANDOVER i raportach brak wdrożenia B-648. Sonda rundy 125 potwierdziła 14 klatek / 13 czystych >40 ms w obu kontrolach i 13 / 12 z kodem 0 we wszystkich 10 próbach wadliwego `t_s`.
- Następny krok po wdrożeniu walidacji źródłowej: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pacing_attribution.py`.

### codex-b648-s25 — B-648, walidacja i regresje
- Oba formaty odrzucają wadliwy `t_s` przed wyborem okna z kodem 2 i diagnozą zastępującą JSON. Sprawdzono m.in. linię po pustym wierszu, brak pola, zero na granicy i ujemny czas maskowany przez przesunięcie. Testy atrybucji 152/152.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r125-s25/proba.py' artifacts/codex-b648-s25/po 'C:/Users/matma/Documents/Claude/kamion/artifacts' --check-fix pacing`, następnie pełne regresje offline i oględziny PNG.

### codex-b648-s25 — B-648, odbiór i przekazanie
- PASS offline. Sonda przed/po i kontrola treści JSON: 10/10 wadliwych prób kończy się kodem 2, obie kontrole zachowują 14 klatek i 13 czystych przekroczeń. Testy PCPerf i budżetów GIS 540/540, perf 179/179, audio 363/363 z jednym ostrzeżeniem Welcha.
- Obejrzano PNG sondy oraz archiwum High clear i overcast. Unity 0 uruchomień, kafle do odświeżenia 0. Dowody i `WYNIKI.md` skopiowano do centralnego `artifacts/codex-b648-s25` i porównano SHA-256.
- Następny krok lidera po publikacji #12: `git diff 28cfad285..codex-b648-s25`, integracja oraz przyjęcie lub odrzucenie dwóch kopii śladu przejazdu High według komendy w WYNIKI.md.

## codex-b650-s25
- Krok 1. Sprawdzono reguły, rundę 126, archiwum raportów, HANDOVER i historię Gate 3. B-650 pozostaje otwarte. Audyt wciąż zmniejsza mapę do 512 × 512 przed maską alfa i pomiarem.
- Następny krok: `git diff -- scripts/gate3_evidence.py tests/gate3/test_albedo.py` po usunięciu filtrowania i dodaniu sond regresyjnych.
- Krok 2. Dopisano cztery sondy CLI. Na kodzie bazowym rozproszone RGB oraz RGBA z alfa 128 dały błędny kod 0. Pozostałe 9 przypadków przeszło.
- Następny krok: `git diff -- scripts/gate3_evidence.py` po przeniesieniu pomiaru na pełną mapę źródłową.
- Krok 3. Gate 3 mierzy źródłową mapę RGBA, z maską alfa 128 stosowaną przed pomiarem. Pełny zestaw Gate 3: 172 zaliczone, 6 pominiętych.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Cztery wymagane zestawy budżetowe GIS: 77 zaliczonych.
- Następny krok: `Get-Content artifacts/codex-b650-s25/pomiary.json` po uruchomieniu obu wersji CLI na tych samych wejściach z rundy 126.
- Krok 5. Porównano oba CLI na tych samych wejściach z rundy 126. Rozproszone RGB i alfa 128 przeszły z PASS/0 na FAIL/1 przy 65 536 / 1 048 576 wadliwych tekseli. Obejrzano PNG i opublikowano dowody z WYNIKI.md.
- Następny krok dla lidera po publikacji #12: sprawdzić PHONE_RUN i wykonać `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b650-odbior`, następnie odbiór opisany w WYNIKI.md.

## codex-b653-s25

- Krok 1. Przeczytano zasady, raport rundy 127 i ADR 0060. Kod, HANDOVER i raporty potwierdzają, że B-653 jest otwarte. Odtworzono kod 0 na podmienionej parze High clear i overcast.
- Następny krok: wdrożyć `--compare`, następnie uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py`.
- Krok 2. Dodano tryb `--compare`, opisano format raportu w ADR 0060 i sprawdzono 6 przypadków porównania. Testy narzędzia: 11 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie pomiar archiwalnych par z `--compare`.
- Krok 3. Budżety GIS: 77 zaliczonych. Na archiwalnym High clear/overcast obie kontrole zwracają 0, obie podmiany 2. Pełne wyniki metryk przed i po są identyczne dla tych samych wejść. Obejrzano planszę PNG.
- Następny krok: `Get-Content artifacts/codex-b653-s25/pomiary.json`, sporządzić i opublikować WYNIKI.md z dowodami.
- Krok 4. Opublikowano WYNIKI.md, planszę, JSON i logi w centralnych artefaktach. Kopie zweryfikowano przez SHA-256. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: po sprawdzeniu PHONE_RUN wykonać `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b653-odbior`, następnie odbiór opisany w WYNIKI.md.

## codex-b655-s25

- Krok 1. Przeczytano zasady, raport rundy 128 i ADR 0341. Kod, HANDOVER i centralne raporty potwierdzają, że B-655 jest otwarte. Walidacja wymiarów obejmuje obecnie pojedyncze pary A/B.
- Następny krok: `git diff -- tests/scripts/test_windscreen_measure.py` po dodaniu sond mieszanej rozdzielczości między pogodami i kamerami.
- Krok 2. Dwie sondy regresyjne odtworzyły błąd na kodzie bazowym. Macierz z mniejszym overcast i jedna mniejsza kamera w clear zapisały pomiary zamiast zakończyć się kodem 2.
- Następny krok: `git diff -- tools/rendering/windscreen_measure.py docs/adr/0341-szyba-kabiny-odbicie-deski-brud-wycieraczki.md` po dodaniu walidacji serii.
- Krok 3. Tryb odbioru odrzuca rozbieżny wymiar po sprawdzeniu zgodności danej pary A/B. Zaktualizowano ADR 0341. Testy narzędzia i cztery zestawy budżetowe GIS: 104 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b655-s25/proba.py` po przygotowaniu porównania na kadrach z rundy 128.
- Krok 4. Sześć prób CLI na kadrach archiwalnych potwierdziło kryteria. Kontrole 2340×1080 i 1920×1080 dają po 4 wiersze i 9 plików o identycznych SHA-256 przed i po. Obie mieszane serie kończą się kodem 2 i bez plików. Obejrzano obie plansze PNG.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','-p','no:cacheprovider','tools/audio/tests')`, potem testy z `tools/perf` i publikacja WYNIKI.md.
- Krok 5. Perf: 179 zaliczonych. Audio: 367 zaliczonych, jedno ostrzeżenie Welcha. Opublikowano WYNIKI.md, plansze PNG i logi, a 91 plików dowodowych sprawdzono przez SHA-256. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 'd268fcbac^..codex-b655-s25'`, integracja oraz kontrola High clear i overcast zgodnie z WYNIKI.md.

## codex-b657-s25
- Krok 1. ADR 0312, HANDOVER i raporty potwierdzają otwarte B-657. Bazowe CLI zapisało po jednym PNG dla pełnej pary i pary z luką 10,02 s.
- Następny krok: git diff -- tools/telemetry/plot_input_feel.py tests/scripts/test_plot_input_feel.py
- Krok 2. Opcjonalny limit odstępu A/B i diagnostyka przed zapisem. Dodano regresje dla granicy 0,02 s, ubytku 0,04 s po obu stronach, różnych kadencji i błędnych limitów.
- Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_plot_input_feel.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- Krok 3. PASS offline, 112 testów. Pełne PNG ma identyczny SHA-256 z wersją bazową. Świeże luki 0,04 s po obu stronach i archiwalna 10,02 s dają kod 2 oraz 0 PNG. Obejrzano trzy podglądy, raport i dowody skopiowano do centralnych artefaktów. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b657-s25/proba.ps1 -Output artifacts/b657-odbior

## codex-b659-s25 · B-659

- Krok 1. Runda 130, HANDOVER, ADR 0177 i historia potwierdzają otwarte B-659. Parser odczytuje CPU/GPU ze wszystkich wierszy przed podsumowaniem. B-379, B-615 i B-640 są już w gałęzi.
- Następny krok (z tools/perf): `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B ../../artifacts/codex-b659-s25/proba.py przed`.
- Krok 2. Sonda archiwalnego Gate 3 Low B potwierdziła traceback, pusty stdout i kod 1 w obu trybach przy wadach CPU/GPU; kontrola dała 2270 klatek, p99 33,57 ms i 5 klatek >40 ms.
- Następny krok po zmianie parsera (z tools/perf): `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B ../../artifacts/codex-b659-s25/proba.py po`.
- Krok 3. CPU/GPU są walidowane dopiero przy drukowaniu skoków. Sonda po zmianie zaliczyła 16 uruchomień, w tym linię 781, krótki wiersz, GPU 0 i kolejny poprawny ślad.
- Następny krok (z tools/perf): `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Krok 4. Offline zaliczone: 186 testów perf, 77 GIS i 367 audio (jedno ostrzeżenie Welcha). Obejrzano PNG przed/po i skopiowano raport z dowodami do centralnych artefaktów. Kafle do odświeżenia: 0. Unity i visual-qa nieuruchamiane.
- Następny krok dla lidera po publikacji #12: `git cherry-pick b43a72dcf`, potem sonda z tools/perf według WYNIKI.md.

## codex-b661-s25 · B-661

- Krok 1. Runda 131, HANDOVER, historia skryptu i raport B-647 potwierdzają otwarte B-661. Tryb planu sprawdza rozdzielczość i tier, a archiwalne próby 0/0 i 0/1 zwracają kod 0.
- Następny krok: `git diff -- scripts/d3d-summary.py tests/scripts/test_d3d_summary.py docs/adr/0291-d3d11-domyslne-windows.md` po włączeniu VSync do porównania.

- Krok 2. Siedem prób bazowego CLI zwróciło 0. Kontrola 0/0, mutacja 0/1 i brak pola dały identyczne zestawienia.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b661-s25/proba.py po` po aktualizacji walidacji.

- Krok 3. Plan pokazuje i porównuje VSync w obrębie celu FPS. Sonda potwierdziła 0 → 2 dla obu rozbieżności, brak i błędny typ dają 0 oraz UNVERIFIED. Testy D3D i GIS: 178 zaliczonych. Obejrzano trzy plansze.
- Następny krok z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`, potem audio skryptem rundy 16.

- Krok 4. Perf: 186 zaliczonych, audio: 367 zaliczonych i jedno ostrzeżenie Welcha. WYNIKI.md, PNG, sonda i logi opublikowane w centralnych artefaktach i zweryfikowane SHA-256. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff a231e7050..codex-b661-s25`, potem próby A/B 0/0 i 0/1 oraz High clear i overcast według WYNIKI.md.

## codex-b664-s25 · B-664

- Krok 1. Przeczytano zasady, raport rundy 132, ADR 0273 i odbiór B-541. Kod, historia, HANDOVER i centralne raporty potwierdzają otwarte B-664. Pełna bramka sprawdza ciągłość i opcjonalnie koniec.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b664-s25/proba.py przed` po przygotowaniu sondy na kopii rundy 132.
- Krok 2. Siedem prób bazowego CLI potwierdziło lukę. Pełny ślad 0–119 daje kod 1 przy 13 skokach. Usunięcie klatki 0 daje kod 0 przy 12 skokach i zweryfikowanym końcu.
- Następny krok: `git diff -- scripts/stream-report.py tests/gis/test_stream_report_0273.py` po dopisaniu kontroli początku i regresji.
- Krok 3. Dodano --expect-first-frame, raport frame_start i regresje. Metadane scenariusza 0–119 ujawniają ubytek początku: kod 0 → 1, przy 12 przekroczeniach i zweryfikowanym końcu. Siedem prób tekstowych i JSON zaliczonych po zmianie. Obejrzano planszę bramki oraz archiwalne ujęcia High clear/overcast.
- Następny krok: `Get-Content artifacts/codex-b664-s25/pytest-*.log -Tail 10` po zakończeniu pytest i przed publikacją WYNIKI.md.
- Krok 4. Offline zaliczone: 240 testów streamingu i GIS, 186 perf, 367 audio (jedno ostrzeżenie Welcha). Opublikowano WYNIKI.md i dowody, zweryfikowano SHA-256 wszystkich 48 kopii. Świeże kadry i przejazd #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git cherry-pick 789933839` lub przejęcie gałęzi, potem odbiór obu brzegów i High clear/overcast według WYNIKI.md.

## codex-b666-s25 · B-666

- Krok 1. Raport rundy 133, HANDOVER, raporty centralne, historia parsera i ADR 0266 potwierdzają otwarte B-666. Na bazie istnieje kontrola kompletności poszczególnych prób.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b666-s25/proba.py przed` po przygotowaniu sondy na śladzie B-223.
- Krok 2. Sonda przed zmianą potwierdziła kod 0 dla obu rodzajów, dla każdego osobno i dla dwóch prób tego samego rodzaju. Próby urwane lub wadliwe zwracają 2.
- Następny krok: `git diff -- tools/pcperf/startup_trace.py tools/pcperf/tests/test_startup_trace.py docs/adr/0266-bramki-budzety-pc.md` po dodaniu trybu odbioru.
- Krok 3. Dodano --require-cold-and-restart, testy regresji CLI i opis w ADR 0266. Pokrycie liczy wyłącznie rekordy COMPLETE. Dodatkowy urwany przebieg pozostaje widoczny w JSON.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b666-s25/proba.py po`, potem pytest PC/GIS, perf i audio.
- Krok 4. Sonda zaliczyła 36 wywołań CLI. Obejrzano PNG przed/po i archiwalne kadry High clear oraz overcast. Testy: 549 PC/GIS (77 budżetowych), 186 perf i 367 audio (jedno ostrzeżenie Welcha). Opublikowano WYNIKI.md z dowodami i sprawdzono SHA-256 kopii. Próby Win64 buildu #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff c5de78220..codex-b666-s25`, potem próby High clear i overcast zgodnie z WYNIKI.md.

## codex-b668-s25 · B-668

- Krok 1. Raport rundy 134, HANDOVER, historia parsera i ADR 0266 potwierdzają otwarte B-668. Parser zachowuje tabelę przy pustej próbce, a wadliwy odczyt przerywa analizę.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b668-s25/proba.py przed` na syntetycznym śladzie B-226.
- Krok 2. Sonda przed zmianą potwierdziła 13 prób na 192 rekordach. Każda z ośmiu mutacji RAM/VRAM w oknie Boot daje 0 wierszy i kod 2. Pełny ślad i ślad z pustym polem dają po 2 wiersze.
- Następny krok: `git diff -- tools/pcperf/boot_memory.py tools/pcperf/tests/test_boot_memory.py docs/owner/B-226.md` po dodaniu diagnostyki per licznik i regresji.
- Krok 3. Wadliwy odczyt oznacza jedno okno licznika. CLI zachowuje oba wiersze i wypisuje lokalizację próbki na stderr. Dla RAM i VRAM zaliczono 8 mutacji z kontrolą fizycznego numeru linii CSV. Sonda przed/po i 44 testy Boot zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem perf i audio.
- Krok 4. Testy offline zaliczone: 557 PC/GIS, w tym 77 budżetowych, 186 perf z tools/perf i 374 audio. Audio zgłosiło ostrzeżenie Welcha w istniejącym teście.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b668-s25/plansze.py`, potem obejrzeć PNG i opublikować raport.
- Krok 5. Obejrzano plansze CLI przed/po i archiwalne ujęcia High clear/overcast. Opublikowano WYNIKI.md z dowodami. Odbiór playera #12 i świeże kadry: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git cherry-pick 07c1169cb` lub przejęcie gałęzi, potem odbiór B-226 na High/60 i Low/30 zgodnie z WYNIKI.md.

## codex-b670-s25 · B-670

- Krok 1. Raport rundy 135, HANDOVER, raporty centralne, historia parsera i ADR 0333 potwierdzają otwarte B-670. Parser pomija wiersz sondy, gdy `_f(t_game_s)` zwraca `None`.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b670-s25/proba.ps1 -Etap przed` po przygotowaniu sondy obu formatów CSV.
- Krok 2. Sonda przed zmianą odtworzyła 28 wywołań CLI. Wszystkie 20 mutacji miało kod 0. Z następną próbką wynik to 0/13/0, bez niej 0/0/13. Kontrole obu formatów dały po 14 klatek i 13/0/0.
- Następny krok: `git diff -- tools/pcperf/pacing_attribution.py tools/pcperf/tests/test_pacing_attribution.py docs/adr/0333-pomiar-plynnosci-sonda-obciazenia-systemu.md` po dodaniu diagnostyki.
- Krok 3. Parser zgłasza `invalid_sysload_timestamp` dla braku lub nieskończonego czasu sondy i przepełnienia po korekcie. Dodano regresje i opis w ADR 0333. Sonda po zmianie zaliczyła 28 prób, w tym 20 diagnoz bez klasyfikacji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem perf z `tools/perf` i skrypt audio.
- Krok 4. Offline zaliczono 582 PC/GIS, 186 perf i 374 audio. Audio zgłosiło jedno ostrzeżenie Welcha. Obejrzano PNG CLI przed i po oraz archiwalne ujęcia High clear/overcast.
- Następny krok lidera po publikacji #12: `git show f1cd48363`, następnie odbiór Win64 High/60 i świeże kadry według WYNIKI.md. Raport i dowody skopiowano do centralnych artefaktów i sprawdzono SHA-256. Kafle do odświeżenia: 0.

## codex-b672-s25 · B-672

- Krok 1. Raport rundy 136, raporty centralne, HANDOVER, ADR 0195 i historia parsera potwierdzają otwarte B-672. `load_csv` mapuje kolumny według nazwy, a późniejsza kolumna nadpisuje wcześniejszą.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b672-s25/proba.py przed` po przygotowaniu sondy na danych rundy 136.
- Krok 2. Siedem prób CLI odtworzyło błąd. Druga kolumna vel_y za oryginałem zmieniła Δv z 1,0001 do 0,0600 m/s i obie serie z INCOMPLETE 2/3 na PASS 3/3. Identyczne vel_y, t i powtórzone parking_state także dostały PASS.
- Następny krok: `git diff -- scripts/gate12_telemetry.py tests/scripts/test_gate12_telemetry.py docs/adr/0195-autopilot-prosta-0-80-0.md` po dodaniu walidacji nagłówka i regresji.
- Krok 3. Dodano walidację nazw przed mapowaniem CSV, diagnostykę w JSON i Markdown, pięć przypadków regresji oraz opis w ADR 0195. Sonda po zmianie zaliczyła 7 prób. Gate 1–2 i GIS: 212 testów zaliczonych.
- Następny krok: z `tools/perf` uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`, potem z katalogu głównego `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.
- Krok 4. Perf z tools/perf zaliczył 186 testów. Skrypt test-audio.ps1 zaliczył 374 testy i zgłosił jedno ostrzeżenie Welcha w istniejącym teście krótkiego sygnału.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b672-s25/plansze.ps1` po przygotowaniu plansz, potem obejrzeć PNG i opublikować WYNIKI.md.
- Krok 5. Obejrzano PNG przed/po i archiwalne ujęcia High clear oraz overcast. Skopiowano WYNIKI.md z dowodami i sprawdzono SHA-256 kopii. Świeże kadry i przejazdy Win64 #12 pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 6337e2580`, następnie odbiór Win64 i planowa kontrola Unity według `artifacts/codex-b672-s25/WYNIKI.md`.

## codex-b675-s25 · B-675

- Krok 1. Raport rundy 137, HANDOVER, ADR 0291/0266 i historia kodu potwierdzają otwarte B-675. Plan D3D sprawdza ekran, tier i VSync, a skrypt pomiarowy zapisuje scenę w arguments.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b675-s25/proba.py przed` po przygotowaniu sondy na parze ADR 0291.
- Krok 2. Sonda przed zmianą dała kod 0 w sześciu próbach, w tym przy innej scenie, braku flagi lub wartości oraz powtórzeniu flagi. Planowe próby zachowały pokrycie 1/1 + 1/1 i p99 16,67 / 26,08 ms.
- Następny krok: `git diff -- scripts/d3d-summary.py tests/scripts/test_d3d_summary.py docs/adr/0291-d3d11-domyslne-windows.md` po wprowadzeniu walidacji.
- Krok 3. Plan wymaga pojedynczej flagi -scene i porównuje scenę według deklarowanego FPS. Dodano regresje i opis w ADR 0291. Pierwsza sonda po zmianie ujawniła null po flagach Extra w archiwum. Walidacja wartości -scene obsługuje taki zapis innych flag. Powtórka dała kod 0 dla zgodnej pary i archiwum bez planu oraz kod 2 dla wszystkich czterech mutacji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem perf i audio.
- Krok 4. D3D/GIS 192, perf 193, audio 383. Audio zgłosiło jedno ostrzeżenie Welcha. Obejrzano trzy PNG z wynikami CLI i kadrami archiwalnymi. SHA-256 źródeł zgadza się dla czterech kadrów i plików raportów we wszystkich próbach.
- Następny krok: `Get-Content artifacts/codex-b675-s25/WYNIKI.md` po zapisaniu raportu, następnie skopiować artefakty i zweryfikować kopię.
- Krok 5. WYNIKI.md z obrazami, diagnostyką, propozycjami wierszy i kontrolą lidera znajduje się w artefaktach worktree oraz w centralnym katalogu. Kopię sprawdzono SHA-256. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show d9ff2daab`, następnie odbiór Win64 High/60 i świeże kadry według WYNIKI.md.

## codex-b677-s25 · B-677

- Krok 1. Raport rundy 138, HANDOVER, ADR 0232 i historia kodu potwierdzają otwarte B-677. Odczyt sprawdza końce okna i przepuszcza przerwy wewnątrz.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b677-s25/proba.py przed` po przygotowaniu sondy.
- Krok 2. Sonda przed zmianą przyjęła wszystkie pięć mutacji. Luka 1,01 s dała 2600 próbek i indeks 299 dla 4 s. Powtórzenia przywróciły 2700 próbek, zachowując przesunięcie.
- Następny krok: `git diff -- tools/audio/telemetry0232.py tools/audio/tests/test_synth0232.py docs/adr/0232-dzwiek-silnika-sterowany-fizyka-ab.md` po walidacji siatki.
- Krok 3. Loader zgłasza pierwszą rozbieżność siatki 100 Hz przed konwersją wejść. Sonda odrzuciła pięć mutacji. Dla czterech kontroli zgadzają się skróty SHA-256 wszystkich pól Frames. Dodano regresje i opis ADR.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie testy GIS i perf przez wgpy.cmd.
- Krok 4. Testy offline przeszły: audio 388 (jedno ostrzeżenie Welcha), budżety GIS 77, perf 200.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b677-s25/plansze.py` po przygotowaniu plansz. Obejrzeć PNG i zapisać raport.
- Krok 5. Obejrzano PNG telemetrii i archiwalne kadry High clear oraz overcast. Sprawdzono SHA-256 źródeł i centralnych kopii. Raport WYNIKI.md zawiera dowody oraz proponowane wpisy odbioru. Świeże kadry pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 56c56e63d`, potem planowy odsłuch i odbiór High według WYNIKI.md.

## codex-b679-s25 · B-679

- Krok 1. Raporty WYNIKI.md, HANDOVER, ADR 0312 i historia parsera potwierdzają otwarte B-679. DictReader toleruje nadmiar oraz ubytek pola w nieużywanej kolumnie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b679-s25/proba.py przed` po przygotowaniu sondy na kopiach keylc80.
- Krok 2. Próba przed zmianą potwierdza kody 0 dla obu nadmiarów i ubytku zadeklarowanego pola. Wstawienie pola przed kątem zmieniło maksimum z 1,770° na 1,542°. Ubytek wymaganego pola już dawał kod 2 jako błąd wartości.
- Następny krok: `git diff -- tools/telemetry/plot_input_feel.py tests/scripts/test_plot_input_feel.py docs/adr/0312-sterowanie-pc-limit-boczny-onset-klawisza-lusterko-za-naczepa.md` po wprowadzeniu walidacji.
- Krok 3. Parser porównuje szerokość rekordu z całym nagłówkiem przed przypisaniem pól. Dodano opis ADR 0312 i sześć regresji, także z polem cytowanym i wielowierszowym oraz pustą linią.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b679-s25/proba.py po`, następnie testy sterowania, GIS, perf i audio.
- Krok 4. Próba po zmianie potwierdziła 4 × kod 2 i 0 PNG w każdej niepoprawnej partii. Kontrola keylc80 zachowała 1500 próbek, 1,770° i identyczny SHA-256 PNG. Testy: sterowanie 41, budżety GIS 77, perf 200, audio 388 (jedno ostrzeżenie istniejącego testu Welcha).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b679-s25/plansze.py`, obejrzeć PNG i zapisać raport.
- Krok 5. Obejrzano PNG wykresów i archiwalne kadry High clear/overcast. WYNIKI.md z dowodami i propozycjami wpisów skopiowano do artefaktów centralnych i zweryfikowano SHA-256. Świeże kadry pozostają do odbioru. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 4e4e5cd69`, następnie planowa kontrola Unity według WYNIKI.md.

## codex-b681-s25 · B-681

- Krok 1. Raporty WYNIKI.md, HANDOVER, ADR 0145 i historia kodu potwierdzają otwarte B-681. Prędkość i kąt wchodzą bezpośrednio przez float, poza walidacją kół i sprzęgu.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b681-s25/proba.ps1 -Faza przed` po przygotowaniu sondy na wejściach rundy 140.
- Krok 2. Próba przed zmianą: sześć niepoprawnych przebiegów z NaN lub nieskończonością przeszło z kodem 0, sześć z wyjątkiem przerwało zapis całej tabeli. Cztery kontrole dały kod 0.
- Następny krok: `git diff -- tools/audio/tyre_slip_scan.py tools/audio/tests/test_tyre_slip_scan.py docs/adr/0145-tyre-scrub-squeal.md` po wdrożeniu walidacji.
- Krok 3. Skaner sprawdza oba nagłówki i waliduje wartości w tym samym oknie co koła i sprzęg. Dodano regresje CLI obu kolumn oraz opis kontraktu w ADR 0145.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b681-s25/proba.ps1 -Faza po`, potem audio, GIS i perf przez wgpy.cmd.
- Krok 4. Próba po zmianie spełnia 12/12 odrzuceń i zachowuje poprawny przebieg. Cztery kontrole i raport z archiwalnego śladu runnera (6000 rekordów) są zgodne bajtowo. Audio 392, GIS 77 i perf 200 zdanych. Audio zgłosiło jedno ostrzeżenie Welcha. Obejrzano PNG CLI oraz archiwum High w obu warunkach.
- Następny krok: `Get-Content artifacts/codex-b681-s25/WYNIKI.md` po uzupełnieniu wyników i zweryfikowaniu centralnej kopii.
- Krok 5. WYNIKI.md z obrazami, propozycją wiersza odbioru i wskazówkami dla lidera skopiowano do artefaktów centralnych. Zgodność SHA-256 potwierdzono dla 136 plików. Świeże kadry i player #12 pozostają UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12: `git diff ea81cc8d4..codex-b681-s25`, potem planowa kontrola TyreScrubTests według WYNIKI.md.

## codex-b684-s25 · B-684

- Krok 1. Raport rundy 141, HANDOVER, ADR 0103, historia i test `dimensions` potwierdzają otwarte B-684. Obecna sygnatura łączy rozmiar i skrót RGB, przez co różne wymiary wykluczają duplikat i dają PASS.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b684-s25/proba.py przed` po przygotowaniu sondy na wejściach rundy 141.
- Krok 2. Próba CLI na wejściach rundy 141 odtworzyła 4 fałszywe PASS (2 wejścia × 2 kolejności pogód). Kontrola i tryby pojedynczej pogody dały PASS/0, kopia 1:1 dała FAIL/1. Sonda uwzględnia komunikat o braku APK w archiwalnym wejściu.
- Następny krok: `git diff -- scripts/gate3_evidence.py tests/gate3/test_editor_renders.py docs/adr/0103-gate3-side-by-side.md` po zmianie walidatora i regresji.
- Krok 3. Gate 3 sprawdza natywne wymiary przed obliczaniem skrótów RGB. Wpis JSON i Markdown zawiera kamerę, tier, względne ścieżki i rozmiary. Regresje CLI obejmują kopię, różną treść oraz odwróconą kolejność.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b684-s25/proba.py po`, potem zestawy Gate 3, GIS, audio i perf.
- Krok 4. Próba po zmianie daje 4/4 odrzuceń niespójnych par z kodem 1, zachowuje 4 wyniki kontrolne i potwierdza zgodność SHA-256 24 kadrów i plansz raportu. Obejrzano PNG High clear/overcast. Gate 3: 174 zdane, 6 pominiętych.
- Następny krok: `Get-Content artifacts/codex-b684-s25/pytest-budzety.log,artifacts/codex-b684-s25/pytest-perf.log,artifacts/codex-b684-s25/pytest-audio.log -Tail 10` po zakończeniu bieżącego przebiegu, potem raport i kopia dowodów.
- Krok 5. Zakończono testy offline: 846 zdanych, 6 warunkowo pominiętych, jedno ostrzeżenie audio. WYNIKI.md i dowody skopiowano do artefaktów centralnych; SHA-256 zgodny dla 171 plików. Świeże kadry #12 pozostają UNVERIFIED, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: git show a4156e06b, następnie planowa kontrola High clear/overcast według WYNIKI.md.

## codex-b686-s25 · B-686

- Krok 1. Raport rundy 142, HANDOVER, ADR 0060 i historia kodu potwierdzają otwarte B-686. Biliniowe skalowanie kadru miesza kolory tła i wnętrza przed nałożeniem maski. Skopiowano trzy pary źródłowe rundy 142.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/hedge-metrics.py artifacts/codex-b686-s25/wejscia/tlo-jasne hedge --strict --json artifacts/codex-b686-s25/przed/tlo-jasne.json` oraz odpowiedniki dla czerni i czerwieni.
- Krok 2. Próba bazowa dała trzy kody 0 przy 77 928 pikselach i p50 18,4%. Sigma dla czerni, bieli i czerwieni to 1,82%, 8,03% i 0,27%. R−B odpowiednio −1,9%, −1,9% i +2,0%.
- Następny krok: `git diff -- scripts/hedge-metrics.py tests/scripts/test_hedge_metrics.py docs/adr/0060-dark-accents-berberis-band-grass-chroma.md` po wprowadzeniu skalowania z maską i regresji.
- Krok 3. RGB i pokrycie maski są skalowane tym samym filtrem biliniowym w float. Dodano regresje tła i wnętrza maski w dwóch rozmiarach oraz zasady porównywania archiwum w ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_hedge_metrics.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Po zmianie wszystkie trzy JSON-y sondy są identyczne: 77 928 px, p50 18,4%, sigma 0,00%, R−B −2,0%. Testy: 16 CLI i 77 GIS, 215 perf oraz 395 audio. Audio zgłosiło ostrzeżenie istniejącego testu Welcha.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b686-s25/plansze.py`, obejrzeć PNG i zapisać raport.
- Krok 5. Obejrzano plansze przed i po oraz archiwalne ujęcia High clear/overcast. WYNIKI.md z propozycjami wpisów i dowodami skopiowano do artefaktów centralnych. Potwierdzono SHA-256 dla 33 plików. Świeże kadry #12 pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 53451f914..codex-b686-s25`, potem pomiar High clear i overcast według WYNIKI.md.

## codex-b689-s25 · B-689

- Krok 1. HANDOVER, raport rundy 143 i kod potwierdzają otwarte B-689. W siedmiu próbach bazowych dwa duplikaty z ostatnią zgodną wartością dają kod 0 przy pokryciu 1/1 + 1/1.
- Następny krok: `git diff -- scripts/d3d-summary.py tests/scripts/test_d3d_summary.py docs/adr/0291-d3d11-domyslne-windows.md` po wprowadzeniu walidacji.
- Krok 2. Czytnik metadanych wykrywa powtórzone używane klucze w planie i zachowuje liczniki. Dodano regresje obu kolejności, równych wartości, ucieczek JSON i zakresu walidacji. Zapisano kontrakt w ADR 0291.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Zaliczone testy offline: 205 D3D/GIS, 395 audio, 233 perf. Audio zgłosiło jedno ostrzeżenie istniejącego testu Welcha.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b689-s25/proba.py` dla porównania raportów i kopii rzeczywistych metadanych.
- Krok 4. Sprawdzono 13 przypadków przed i po. Odrzucono 7/7 duplikatów zamiast 2/7 przy zachowaniu pokrycia. Obejrzano planszę wyników i archiwalne kadry High clear/overcast. Skopiowano WYNIKI.md i dowody, potwierdzając zgodność SHA-256 108 plików. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 3758404f8`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/d3d-summary.py $paraAB --expect 60=1` na zapisanej parze High/60 i jej kopii z duplikatem metadanych.

## codex-b692-s25 · B-692

- Krok 1. Przeczytano zasady, B-226, ADR 0266 i raporty rund 118 oraz 144. HANDOVER i kod potwierdzają otwarte B-692. Cztery CSV z rundy 144 dają kod 0. Po przesunięciu RAM o 0,1 MiB dokładne przyrosty 112 / 64 / 64 zmieniają wzorzec z PERSISTENT_GROWTH na INCONCLUSIVE.
- Następny krok: `git diff -- tools/pcperf/boot_memory.py tools/pcperf/tests/test_boot_memory.py docs/owner/B-226.md` po wprowadzeniu dokładnej arytmetyki pamięci.
- Krok 2. Wspólny parser liczb zachowuje dokładną wartość CSV dla czasu i pamięci. Dodano 18 przypadków CLI dla trzech granic pamięci i obu parzystości liczby próbek. Cały pcperf: 523 testy zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Bramki GIS 77/77, audio 395/395 z ostrzeżeniem Welcha, tools/perf 241/241 z katalogu narzędzia.
- Następny krok: `git diff 97908b6f6..HEAD --stat` oraz porównanie czterech wyjść CLI z bazą w `artifacts/codex-b692-s25/dowody/r144`.
- Krok 4. Powtórzono cztery próby rundy 144 przed i po. Zmienił się wyłącznie wzorzec RAM dla dwóch dokładnych przyrostów po 64 MiB w wariancie dziesiętnym. Obejrzano planszę CLI i archiwum High w clear/overcast. Raport i dowody przygotowano do przekazania. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 7f56d3f6e`, następnie pomiar B-226 i `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B tools/pcperf/boot_memory.py "$out/process.csv" "$out/events.csv"`.

### codex-b695-s25 — B-695, rozpoznanie
- Raport rundy 145, ADR 0341, HANDOVER i historia skryptu potwierdzają lukę: klucz odcisku RGB obejmuje stronę A/B. Ostatnie poprawki dotyczyły pojedynczej strony oraz wymiarów serii.
- Następny krok po rozszerzeniu testu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_windscreen_measure.py -k across_ab`.

### codex-b695-s25 — B-695, regresje przed poprawką
- Dwie sondy CLI w pytest odtworzyły akceptację obcych RGB. Obejmują kierunki before → after i after → before, zmianę pogody oraz zmianę kamery po ponownym zapisie PNG.
- Następny krok po zmianie walidatora: `git diff -- tools/rendering/windscreen_measure.py docs/adr/0341-szyba-kabiny-odbicie-deski-brud-wycieraczki.md`.

### codex-b695-s25 — B-695, walidacja macierzy A/B
- Odcisk z wymiarów i zdekodowanego RGB obowiązuje dla jednej kombinacji pogoda/kamera na obu stronach. Diagnostyka wskazuje obie ścieżki. Doprecyzowano ADR 0341.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b695-s25 — B-695, bramki offline
- Testy pomiaru szyby i wszystkie cztery wymagane pliki GIS: 106 zaliczonych, 0 nieudanych. Obie regresje przechodzą.
- Następny krok po przygotowaniu sondy archiwalnej: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b695-s25/proba.py`.

### codex-b695-s25 — B-695, odbiór archiwum i raport
- DrivingLab High clear/overcast: poprawna macierz 0/4/9 z identycznymi plikami, dwie podmiany 0/4/9 → 2/0/0, zerowa delta 0/4/9, para doraźna 0/1/3. Obejrzano obie plansze PNG. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git log --oneline 78911a96f^..codex-b695-s25` i kontrola świeżych kadrów według `artifacts/codex-b695-s25/WYNIKI.md`.

### codex-b698-s25 — B-698, audyt
- ADR 0080 opisuje 3 kontrole. Raport rundy 146 pokazuje akceptację dwóch kopii. Kod, historia, HANDOVER i raporty nie zawierają wdrożonej kontroli tożsamości kadrów dla tej samej kamery.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b698-s25/proba.py przed`.

### codex-b698-s25 — B-698, pomiar bazowy
- Archiwum High `dw671-tykocin-03`: oryginały, jedna kopia, dwie kopie i PNG po ponownym zapisie zwróciły 0. Ogólne A/B i `scan` również 0. Logi i JSON w `artifacts/codex-b698-s25/dowody/przed/`.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b698-s25/proba.py po`.

### codex-b698-s25 — B-698, kontrola RGB
- `--require-distinct-frames` sprawdza nieprzezroczystość, wymiary i SHA-256 natywnego RGB według ID kamery. ADR opisuje opcję. Dodano regresje dla ponownego zapisu, wymiarów, piksela traconego przy skalowaniu i alfa.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_light_metrics_b698.py`.

### codex-b698-s25 — B-698, testy GIS
- 177 testów zaliczonych, w tym 4 przypadki B-698 oraz cztery wymagane pliki budżetowe. Log `artifacts/codex-b698-s25/dowody/pytest-gis.txt`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b698-s25/proba.py po`.

### codex-b698-s25 — B-698, odbiór archiwum i dodatkowe testy
- Oryginały 0 → 0, pokrycie 2/2 w każdym zestawie i ten sam JSON. Jedna kopia, dwie kopie i RGB po ponownym zapisie PNG 0 → 1 z zachowaniem raportu. Ogólne A/B i `scan` 0 → 0. Obejrzano obie plansze High.
- Dodatkowo audio 395 zaliczonych (1 ostrzeżenie Welch), `tools/perf` 248 zaliczonych. Następny krok po zapisie raportu: `git diff --check 1bdec0c66^ HEAD`.

### codex-b698-s25 — B-698, raport końcowy
- Zaliczone offline. `artifacts/codex-b698-s25/WYNIKI.md` zawiera plansze High, logi, propozycje wpisów i instrukcję odbioru #12. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git show 31c40169c` i odbiór świeżej pary według WYNIKI.md.

### codex-b701-s25 — B-701, reprodukcja
- Sprawdzono HANDOVER, raporty i historię audytu. B-654 obsługuje nadpisania sparse, a typ i zakres indeksów wierzchołków nadal wymagają walidacji. Lokalnie typ ze znakiem z −1 lub z samymi nieujemnymi wartościami dał 0, indeks 4 dał 1 bez JSON. Płyta dała 98,4%, oba `signal_mast*` 99,0% i 98,7%.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/rendering/test_thin_shadow_audit.py`.

### codex-b701-s25 — B-701, walidacja i regresje
- Audyt sprawdza typ, normalizację i zakres indeksów po nałożeniu sparse. Cała wybrana geometria przechodzi walidację przed rasteryzacją. W razie błędu kod 2, JSON `no_measurement`, ścieżka GLB, prototyp i numer prymitywu w diagnostyce.
- Zaliczone 144 testy audytu i czterech wymaganych zestawów GIS. Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B tools/rendering/thin_shadow_audit.py --only signal_mast --check --out artifacts/codex-b701-s25/after/street-props/audit.json`.

### codex-b701-s25 — B-701, odbiór i raport
- Trzy błędne sondy CLI kończą się kodem 2. Partia mieszana zwraca pusty JSON pomiarów i pusty stdout. Kontrolna płyta 98,4% i sygnalizatory 99,0% / 98,7% bez zmian. Obejrzano maski przed/po i archiwum High. Audio 395 zaliczonych, perf 248 zaliczonych.
- Raport `artifacts/codex-b701-s25/WYNIKI.md`. Kafle do odświeżenia: brak. Następny krok lidera po publikacji #12: `git show 1d0c58967`, następnie audyt GLB wydania według komendy w WYNIKI.md.

### codex-b703-s25 — B-703, reprodukcja
- Raport rundy 148, HANDOVER i historia audytu potwierdzają otwarte B-703. W bazie `77f4335e6` cztery nowe próby przejrzystości błędnie zaliczyły asfalt, w tym pojedynczy piksel tracony podczas skalowania.
- Następny krok po podłączeniu kontroli alfa: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_static_audit_cli.py -k native_frame_opacity`.

### codex-b703-s25 — B-703, poprawka i pomiary
- `frames --require-road` sprawdza alfa przed skalowaniem i wyklucza wadliwą kamerę z pomiaru. Cztery sondy archiwalne dały 0 → 2 i 1 → 0 próbek. Partia mieszana zachowała poprawną kamerę. High clear i overcast zachowały mediany 124/122/117 i 86/84/81. Obejrzano obie plansze PNG.
- GIS wraz z czterema zestawami budżetowymi: 147 zaliczonych. Perf: 248 zaliczonych. Następny krok po raporcie: `git diff --check 77f4335e6 HEAD`.

### codex-b703-s25 — B-703, przekazanie
- Zaliczone offline. `artifacts/codex-b703-s25/WYNIKI.md` zawiera pomiary, obejrzane PNG, instrukcję odbioru #12 i propozycje wpisów. Kopię dowodów zweryfikowano w centralnym katalogu. Audio: 400 zaliczonych, jedno ostrzeżenie Welch. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 77f4335e6 codex-b703-s25 -- scripts/road-sky-metrics.py tests/gis/test_static_audit_cli.py`, następnie odbiór według WYNIKI.md.

### codex-b704-s25 — B-704, reprodukcja
- HANDOVER, raporty i historia skryptu potwierdzają otwarte B-704. W bazie d8fbb85ee obie kopie dają kod 0, próbkę 70 px, pokrycie 100% i 0 przerw; kontrola daje 80 px, 87,5% i 1 przerwę.
- Następny krok po wdrożeniu porównania RGB: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_wire_gaps.py`.

### codex-b704-s25 — B-704, poprawka i regresje
- W trybie --require-wire identyczne RGB ról on i solid przerywa pomiar danej kamery. Testy obejmują zmianę kompresji i trybu PNG, zachowanie zdrowej kamery, odrębną pełną linię, on=off i zachowanie kontroli B-606/B-691.
- Audyt i cztery zestawy budżetowe GIS: 151 zaliczonych. Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b704-s25/proba.py scripts/wire_gaps.py`.

### codex-b704-s25 — B-704, odbiór i raport
- Obie kopie on jako solid dają kod 1 i pusty stdout. Kontrola zachowuje 80 px, 87,5% i 1 przerwę. W partii mieszanej pozostaje pomiar pełnej linii. Obejrzano plansze przed/po i archiwalne High clear/overcast.
- Audio: 400 zaliczonych, 1 ostrzeżenie Welch. Perf: 248 zaliczonych. Raport i dowody skopiowane do centralnego artifacts/codex-b704-s25. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git show 8744cef29`, następnie odbiór trójek High clear/overcast według WYNIKI.md.

### codex-b706-s25 — B-706, reprodukcja
- HANDOVER, raport rundy 150 i historia skryptu potwierdzają otwarte B-706. Na a7252c8b9 oba przezroczyste pasy dają kod 0 w obu pogodach. W overcast ukryta magenta zmienia 67 373 px / 14,9% na 161 213 px / 76,2%.
- Następny krok po wdrożeniu kontroli maski: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_hedge_metrics.py`.

### codex-b706-s25 — B-706, poprawka i porównanie archiwum
- Tryb `--strict` sprawdza alfę maski przed konwersją do RGB. Dodano regresje dla dwóch ukrytych kolorów, alfy 254, PNG tRNS i zgodnych masek RGB/RGBA.
- Sonda potwierdziła kody 0 → 2 dla obu wadliwych masek w High clear i overcast, komplet metryk kontroli i zachowany pomiar `approach`. Obejrzano obie plansze PNG. Następny krok: `git diff --check a7252c8b9 HEAD`, a następnie zapis raportu po zakończeniu testów.

### codex-b706-s25 — B-706, raport i przekazanie
- Zaliczone offline: 101 testów metryki i GIS, 248 perf, 400 audio (1 ostrzeżenie Welch). WYNIKI.md, JSON, logi i obejrzane PNG są w artifacts/codex-b706-s25; kopię centralną zweryfikowano sumami plików.
- Kafle do odświeżenia: 0. Następny krok lidera po publikacji #12: `git show 16fcb7058`, potem odbiór High clear i overcast na istniejącym imporcie według WYNIKI.md.

### codex-b708-s25 — B-708, reprodukcja
- HANDOVER, raport rundy 151 i historia narzędzia potwierdzają otwarte B-708. Na cb13b53be odcinek asfaltu daje 161 px i 1 parę w każdej pogodzie High. Wadliwe niebo tylko na zdjęciu daje 79 px i też 1 parę.
- Następny krok po wdrożeniu kontroli pola: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_sbs_photometry.py`.

### codex-b708-s25 — B-708, walidacja maski
- Walidacja sprawdza pole znormalizowane przed rasterem. Parę z wadą oznacza INVALID_MASK_GEOMETRY i zapisuje panel, maskę oraz indeks. Testy kwalifikacji: 39 zaliczonych, w tym 31/32 px po wyłączeniach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b708-s25/proba.py C:/Users/matma/Documents/Claude/kamion/artifacts artifacts/codex-b708-s25 po`.

### codex-b708-s25 — B-708, odbiór i przekazanie
- Obejrzano PNG High clear/overcast przed i po. W obu pogodach poprawne próbki zachowały 161 i 14 651 px. Pięć wadliwych konfiguracji daje INVALID_MASK_GEOMETRY i 0 par. GIS 225, perf 259, audio 400 zaliczonych (1 ostrzeżenie Welch).
- WYNIKI.md i dowody skopiowano do centralnego artifacts/codex-b708-s25 i porównano SHA. Kafle do odświeżenia: 0. Następny krok lidera po publikacji #12: `git show 2697b18b0`, potem opcjonalna kontrola High według raportu.

### codex-b710-s25 — B-710, reprodukcja
- Raport rundy 152, HANDOVER i historia skryptu potwierdzają otwarte B-710. Na c0dcc46d7 alfa 0 na magencie daje kod 0 i 2/2 ilorazy w obu pogodach. Odczytano ADR 0049 oraz odbiory B-577 i B-665.
- Następny krok po wdrożeniu kontroli maski: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_paint_contrast.py`.

### codex-b710-s25 — B-710, walidacja maski
- `--require-ratios` odrzuca maskę z niepełną alfą przed pomiarem. Odrzucony alias daje kod 1, a poprawny alias może dostarczyć pomiar. Regresje obejmują RGB, RGBA 255/254/0, tRNS i zmianę tylko w jednej pogodzie.
- Skrypt kontrastu i cztery zestawy GIS: 133 zaliczone. Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b710-s25/proba.py`.

### codex-b710-s25 — B-710, odbiór offline i przekazanie
- Sonda CLI: 12 prób. Alfa 0, 254 i tRNS zmieniają kod z 0 na 1 oraz liczbę ilorazów z 2/2 na 1/2 w każdej zmienionej pogodzie. Obejrzano planszę przed/po i archiwum High. Audio 400 z jednym ostrzeżeniem, perf 259. Dowody i WYNIKI.md skopiowano do centralnego artifacts/codex-b710-s25 i zweryfikowano SHA.
- Kafle do odświeżenia: 0. Następny krok lidera po publikacji #12: `git diff c0dcc46d7..codex-b710-s25`, potem kontrola High clear/overcast na istniejącym imporcie według WYNIKI.md.

### codex-b712-s25 — B-712, rozpoznanie
- W bazie 1796c973b istnieją kontrole nazw i alfy. Kod oraz historia i raporty potwierdzają brak kontroli identycznego RGB między różnymi ID w katalogu. Runda 153 dostarcza kadry High i kryterium offline.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_static_audit_cli.py`.

### codex-b712-s25 — B-712, poprawka i regresje
- Odtworzono 9 prób na bazie. Kopia RGB i przepisanie do RGBA dawały kod 0 i po 2 próbki na pogodę. Dodano grupowanie po natywnych wymiarach i RGB w ramach katalogu. Z grupy powtórzeń usuwamy wynik asfaltu każdego ID i zachowujemy pozostałe metryki.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_static_audit_cli.py tests/gis/test_light_metrics_b592.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b712-s25 — B-712, odbiór offline i przekazanie
- 9 prób CLI przed i po. Kopia oraz RGBA: kod 0 → 2, 2/2 → 0/2 na pogodę. Kontrola: po 2/2, mediany 122/120/114 oraz 81/80/77. Trzecia kamera: 76/75/73. 153 testy GIS, 400 audio z jednym ostrzeżeniem, 259 perf.
- Obejrzano planszę High clear/overcast. Raport i dowody skopiowano do centralnego artifacts/codex-b712-s25, SHA-256 sprawdzone. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 1796c973b..codex-b712-s25`, następnie kontrola High na istniejącym imporcie według WYNIKI.md.

### codex-b714-s25 · rozpoznanie
- B-714 nadal otwarty w kodzie i raportach. Na archiwalnym High/60 zgodna para, podmienione CPU lub GPU i brak GPU dają kod 0. Kopie i logi w artifacts/codex-b714-s25.
- Następny krok: wdrożyć sprawdzanie sprzętu w scripts/d3d-summary.py, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

### codex-b714-s25 · kontrola sprzętu
- Plan porównuje system.cpu i system.gpu we wszystkich ważnych przebiegach. Rozbieżności i wadliwe pola dają kod 2. Braki dają UNVERIFIED. Tabela i liczniki są dostępne w każdym z tych przypadków.
- 177 testów d3d-summary przeszło. Archiwum High/60 zachowało p99 16,67 / 26,08 ms przy kodzie 0 dla zgodnej pary i kodzie 2 dla podmian po obu stronach oraz w powtórzeniu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b714-s25 · odbiór offline
- 254 testy D3D i GIS przeszły. Obejrzane plansze przed/po i archiwalna para zrzutów. Raport i dowody skopiowane do artifacts/codex-b714-s25 w katalogu głównym.
- Następny krok lidera po publikacji #12: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/d3d-summary.py $paraAB --expect 60=1` dla świeżej pary Win64 z jednego komputera. Kafle do odświeżenia: brak.

### codex-b716-s25 · rozpoznanie
- B-716 otwarty w bazie d16ec1971. Sprawdzono kod, historię, HANDOVER i raporty. Runda 155 dostarcza natywne kadry High 960 × 540 dla clear i overcast.
- Następny krok: wdrożyć sprawdzanie duplikatów RGB w scripts/runoff_ab.py i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_runoff_ab.py`.

### codex-b716-s25 · walidacja wejścia
- Dodano grupowanie poprawnych par po stronie A/B, wymiarach i SHA-256 zdekodowanego RGB. Raport pomija wszystkie ID w wykrytych grupach. Testy obejmują kopię on/off/pary, RGBA, obie metody wyboru kamer i zachowanie niezależnej pary.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b716-s25/proba.py`.

### codex-b716-s25 · próby przed i po
- Zaliczone 131 testów runoff i GIS. 24 porównania CLI potwierdziły wynik dla clear/overcast, auto/jawnie i niezależnej pary. Obejrzano obie plansze PNG. Kontrolne metryki zachowano, kopie dają kod 1.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie testy z tools/perf.

### codex-b716-s25 · przekazanie
- 131 testów Runoff/GIS, 400 audio (1 ostrzeżenie SciPy), 259 perf. Dowody i WYNIKI.md w artifacts/codex-b716-s25 w worktree oraz w centralnym katalogu. Świeże kadry #12 pozostają do odbioru. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff d16ec1971..codex-b716-s25`, potem próba High clear/overcast na istniejącym imporcie według WYNIKI.md.

### codex-b718-s25 · rozpoznanie
- B-718 otwarty w bazie 4d1265202. Kod i B-706 potwierdzają kontrolę tylko maski. HANDOVER i raporty wskazują rundę 156 jako źródło reprodukcji obu wariantów High.
- Następny krok: wdrożyć kontrolę kadru i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py tests/scripts/test_dark_accents.py`.

### codex-b718-s25 · walidacja wejścia
- `--strict` sprawdza kadr i maskę przed RGB. Statusy `non_opaque_frame` i `non_opaque_mask` wskazują plik. Współdzielony odczyt PNG zachowuje precyzję 16 bitów. Dodano regresje kadru i aneks ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b718-s25/proba.py` i porównać obie pogody.

### codex-b718-s25 · próby przed i po
- Obejrzano obie plansze z archiwum High. Cztery kopie z alfą 0 zmieniły kod 0 na 2. Kontrole zachowały w `side` 66 980 / 67 373 px i p50 29,3% / 14,9%. We wszystkich próbach zachowano `approach`. Tryb zwykły odtworzył wyniki sprzed poprawki.
- Następny krok: `Get-Content artifacts/codex-b718-s25/pytest-*.log -Tail 10`, uzupełnić WYNIKI.md po zakończeniu pytest i skopiować dowody do centralnych artefaktów.

### codex-b718-s25 · przekazanie
- 155 testów metryk i GIS, 400 audio (1 ostrzeżenie Welch), 259 perf. WYNIKI.md, PNG i dowody są w artefaktach worktree oraz katalogu centralnym. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 4d1265202..codex-b718-s25`, następnie Visual QA High clear/overcast na istniejącym imporcie C i próba kopii z alfą według WYNIKI.md.

### codex-b720-s25 · rozpoznanie
- B-720 otwarty w bazie 08371b2ca. Kod porównuje pary RGB w ramach jednego ID. HANDOVER i raporty potwierdzają zgłoszenie w rundzie 157 bez wdrożenia. Przeczytano ADR 0049.
- Następny krok: wdrożyć sprawdzanie par między wymaganymi ID i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py`.

### codex-b720-s25 · walidacja par
- Dodano grupowanie po sygnaturze zdekodowanego RGB kadru i maski w obrębie katalogu. Zduplikowane wymagane ID wypadają z raportu. Dodano regresje kopii RGB/RGBA, niezależnej kamery i zakresu trybu odbioru oraz aneks ADR 0049.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b720-s25 · testy offline
- Przeszło 139 testów kontrastu i GIS, 410 audio (1 ostrzeżenie Welch) oraz 259 perf. Procesy testowe zakończyły się kodem 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b720-s25/proba.py` i obejrzeć plansze dowodowe.

### codex-b720-s25 · przekazanie
- Obejrzano PNG przed/po dla syntetycznych par clear i overcast oraz archiwalne kadry High. Kontrola zachowuje 2/2 i mediany 2,50 / 1,75. Kopie zmieniają kod 0 na 1 i odpadają z raportu, a trzecia kamera zachowuje 2,50.
- Raport WYNIKI.md, logi i PNG są w artifacts/codex-b720-s25 w worktree oraz katalogu centralnym. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git diff 08371b2ca..codex-b720-s25`, następnie odbiór High clear / overcast na istniejącym imporcie C według WYNIKI.md.

### codex-b722-s25 · rozpoznanie
- B-722 otwarty na bazie 6a4480c2d. HANDOVER i raporty wskazują rundę 158. B-698 rozpoznaje duplikaty, a rozbieżne wymiary uważa za dowód odrębności.
- Następny krok: wdrożyć kontrolę wymiarów w `scripts/light-metrics.py` i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_light_metrics_b698.py`.

### codex-b722-s25 · walidacja natywnych wymiarów
- Przed skalowaniem czytamy wymiary obrazów i sprawdzamy pary po ID w trybie `--require-distinct-frames`. Dodano regresje rozbieżności obu osi i każdej osi osobno oraz zaktualizowano ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_light_metrics_b698.py` i próby CLI na archiwalnym High.

### codex-b722-s25 · odbiór offline i przekazanie
- 16 prób CLI na archiwalnym High. Cztery rozbieżności wymiarów zmieniły kod 0 na 1 i zachowały JSON. Oryginały zachowały 2/2 w każdej pogodzie i wszystkie metryki. Obejrzano PNG przed/po.
- Zaliczone 125 światła/GIS, 259 perf i 418 audio (1 ostrzeżenie Welch). WYNIKI.md i dowody skopiowano do centralnego katalogu artifacts/codex-b722-s25 i sprawdzono SHA-256. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: `git show c4c593f92`, a następnie kontrola High clear/overcast na istniejącym imporcie według WYNIKI.md.

### codex-b724-s25 · rozpoznanie
- B-724 otwarte na bazie 9dc50d124. Historia, HANDOVER i raporty potwierdzają tylko B-704. Lokalna próba z PNG rundy 159 dała kod 0 i trzy wyniki po podmianie.
- Następny krok po wdrożeniu grupowania: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py`.

### codex-b724-s25 · poprawka
- Tryb rygorystyczny grupuje trójki po wymiarach i RGB w kolejności ról, odrzuca całą grupę kopii i wypisuje wszystkie ID oraz ścieżki. Dopisano kontrakt do ADR 0022 i regresje RGB/RGBA, wykrywania i jawnej listy.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b724-s25 · odbiór i przekazanie
- 24 wywołania CLI. Obie kopie w clear i overcast dają kod 1 zamiast 0 i jeden wynik zamiast trzech. Kontrola zachowuje 87,5% i jedną przerwę. Obejrzano plansze przed i po oraz archiwum High.
- 830 zaliczonych (audyt i GIS 153, audio 418, perf 259). WYNIKI.md i dowody skopiowane do centralnych artifacts/codex-b724-s25. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: `git show edb7d8d14`, następnie odbiór High clear i overcast na istniejącym imporcie według WYNIKI.md.

### codex-b726-s25 · rozpoznanie
- B-726 jest otwarte. Runda 160 wykazała PASS/0 dla alfa 0 i 128 w High clear i overcast. Kod przed poprawką przekazuje PNG do RGB bez sprawdzenia alfa. ADR 0103 opisuje powiązaną kontrolę wymiarów pary.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_editor_renders.py`.

### codex-b726-s25 · poprawka
- Gate 3 sprawdza alfa przed konwersją RGB i oznacza wadliwy panel. Powód, ID, tier, pogoda, ścieżka i minimum alfa trafiają do JSON oraz Markdown. Dodano 24 regresje CLI i dopisano kontrakt do ADR 0103.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b726-s25 · korekta regresji
- Pierwszy przebieg ujawnił 10 asercji ze sztywną liczbą sekcji raportu. Test audytu wymaga teraz także sekcji nieprzezroczystości. Filtrowanie par zachowuje pierwotną mapę plików.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b726-s25 · odbiór offline i przekazanie
- 42 wywołania CLI na High clear i overcast. 12 wejść zmieniło PASS/0 na FAIL/1, dziewięć zachowało PASS/0. Obejrzano PNG przed i po. Gate 3 i GIS 275 zaliczonych, audio 418, perf 259. Kafle do odświeżenia: brak.
- WYNIKI.md i dowody skopiowano do centralnych artifacts/codex-b726-s25. Sprawdzono SHA-256 17 plików oraz obecność 42 raportów JSON.
- Następny krok lidera po publikacji #12: `git diff a5e1a58c8..codex-b726-s25 -- scripts/gate3_evidence.py tests/gate3/test_editor_renders.py docs/adr/0103-gate3-side-by-side.md`, potem odbiór Unity High clear i overcast według WYNIKI.md.

### codex-b728-s25 · rozpoznanie
- B-728 otwarte na f3e08e8c3. HANDOVER i centralne WYNIKI wskazują diagnozę w rundzie 161. Publikator liczy katalogi, a przed kopiowaniem nie porównuje `tier` ani `lighting`.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.

### codex-b728-s25 · poprawka
- Walidacja deklaracji pogody i tieru obejmuje pary, przechwycenia i diagnostykę C. Zapis plansz jest odroczony do końca walidacji wszystkich przebiegów. Starsze dane z brakami mają status `UNVERIFIED` w JSON i HTML.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.

### codex-b728-s25 · korekta danych testowych
- Cztery warianty testu rewizji kopiowały przechwycenie Low-clear do innych katalogów. Dane testowe teraz zachowują deklaracje właściwe dla każdego katalogu, a test nadal izoluje konflikt SHA.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.

### codex-b728-s25 · bramki SBS i GIS
- Po korekcie danych testowych 259 zaliczonych w 66,11 s. Przebieg objął cztery bramki budżetowe GIS i testy SBS.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b728-s25/proba.ps1 -Out artifacts/codex-b728-s25/dowody`.

### codex-b728-s25 · próby publikacji
- 25 wywołań SBS CLI. Trzy podmiany stanu i trzy izolowane konflikty przeszły z kodu 0 do 1. Konflikt tylko w capture C nadal daje 1 i ma dokładniejszy komunikat. Wszystkie siedem ponownych prób zachowało SHA-256 sześciu plików publikacji.
- Zgodne wejście ma 4/4 i cztery różne plansze. Archiwalne High-clear zachowuje planszę z ostrzeżeniem `UNVERIFIED`, także po uruchomieniu JS raportu. Obejrzano PNG High clear/overcast przed i po.
- Następny krok: `Get-Content artifacts/codex-b728-s25/pytest-audio.log, artifacts/codex-b728-s25/pytest-perf.log -Tail 10`.

### codex-b728-s25 · przekazanie
- Łącznie 936 testów zaliczonych (SBS/GIS 259, audio 418, perf 259). Audio zgłosiło jedno ostrzeżenie Welch. WYNIKI.md zawiera dowody, kroki odbioru i propozycje wpisów. Unity i generatory świata: 0 uruchomień. Kafle do odświeżenia: brak.
- Następny krok lidera po publikacji #12: `git diff f3e08e8c3..codex-b728-s25 -- tools/refs/sbs_report.py tools/refs/sbs_report_template.html tests/gis/test_sbs_report.py docs/adr/0111-sbs-evidence-confidence.md`, następnie odbiór na istniejącym imporcie C według WYNIKI.md.

### codex-b730-s25 · rozpoznanie
- Raport rundy 162 i HANDOVER potwierdzają otwarte B-730. Oba czytniki atrybucji używają `DictReader`, który uzupełnia krótkie rekordy i przyjmuje nadmiarowe pola.
- Następny krok: `git diff -- tools/pcperf/pacing_attribution.py tools/pcperf/tests/test_pacing_attribution.py docs/adr/0333-pomiar-plynnosci-sonda-obciazenia-systemu.md` po dodaniu wspólnej walidacji szerokości.

### codex-b730-s25 · walidacja rekordów
- Wspólny czytnik sprawdza długość przed mapowaniem kolumn i filtrowaniem czasu. Kod 2 zapisuje `invalid_csv_width` z początkiem rekordu oraz obiema szerokościami. ADR 0333 opisuje regułę.
- Pakiet atrybucji: 214 testów zaliczonych, w tym 12 kombinacji formatu, źródła i mutacji, kontrola cytowania oraz skrócony rekord poza oknem.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b730-s25 · odbiór offline
- 12/12 mutacji zmieniło kod 0 na 2. W obu formatach kontrolnych wynik to 14 klatek i 13 czystych przycięć. Raport archiwalnego E1 pozostaje identyczny dla 5099 klatek. Obejrzano plansze PNG przed i po.
- 1319 testów zaliczonych w PCPerf/GIS, perf i audio. Audio zgłosiło jedno ostrzeżenie Welch. Lista kafli do odświeżenia jest pusta, a odbiór na śladach #12 pozostaje do wykonania po publikacji.
- Następny krok lidera po publikacji #12 — `git show 9e90006e0 -- tools/pcperf/pacing_attribution.py tools/pcperf/tests/test_pacing_attribution.py docs/adr/0333-pomiar-plynnosci-sonda-obciazenia-systemu.md`, następnie próba Win64 według `artifacts/codex-b730-s25/WYNIKI.md`.

## codex-b732-s25
- Krok 1. Audyt ADR 0195, HANDOVER, historii i raportów wskazał reprodukcję w rundzie 163 oraz brak poprawki w analizatorze. Przed zmianą kopie podnoszą pokrycie z 2/3 do 3/3.
- Następny krok: `git diff -- scripts/gate12_telemetry.py tests/scripts/test_gate12_telemetry.py` po dodaniu deduplikacji rekordów CSV w obrębie serii.
- Krok 2. Analizator deduplikuje zdekodowane rekordy w obrębie serii i urządzenia. Dodano regresje kopii oraz kontroli z równymi czasami.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 3. Testy analizatora i cztery bramki budżetowe GIS zaliczone: 221 passed w 86,38 s. Ujednolicono nazwę helpera testowego we wszystkich wywołaniach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b732-s25/porownaj.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r163-s25/dowody'`
- Krok 4. Powtórzono 6 prób z rundy 163. Kopie dają 2/3 albo 1/3 i INCOMPLETE. Wszystkie uruchomienia zwróciły 0. Obejrzano planszę przed/po i archiwalne High clear/overcast. Raport i dowody skopiowano do centralnego katalogu artefaktów.
- Następny krok dla lidera po publikacji #12: `git show 5013de698 -- scripts/gate12_telemetry.py`, następnie odbiór z trzema przejazdami DrivingLab według WYNIKI.md. Kafle do odświeżenia: 0.

### codex-b734-s25 · rozpoznanie
- Runda 164 zawiera reprodukcję B-734. HANDOVER, historia analizatora i raporty artefaktów nie wskazują wdrożonej poprawki. Runner D83 deklaruje 1920 × 1080, a agregator czyta tier, FPS i VSync, pomijając wymiary wybranego raportu.
- Następny krok — `git diff -- tools/pcperf/sweep/analyze.py tools/pcperf/tests/test_sweep_analyze.py docs/adr/0266-bramki-budzety-pc.md` po dodaniu walidacji i regresji.

### codex-b734-s25 · walidacja w agregatorze
- D83 sprawdza wymiary wybranego raportu, zapisuje je w CSV i wyklucza konflikt z obu dopasowań. ADR 0266 opisuje kod 2 oraz ścieżkę `UNVERIFIED` dla archiwów.
- Dodano osiem przypadków CLI, w tym oba warianty 720p, konflikty pojedynczych osi i braki deklaracji.
- Następny krok — `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b734-s25 · bramki offline
- PCPerf i cztery bramki budżetowe GIS: 650 zaliczonych w 122,08 s. Do wyniku wchodzi osiem nowych przypadków regresji.
- Następny krok — `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie `wgpy.cmd -X utf8 -B -m pytest -q` z `tools/perf` z `PYTHONPATH` ustawionym na `tools/perf/src`.

### codex-b734-s25 · testy audio i perf
- Audio: 418 zaliczonych, jedno ostrzeżenie Welch dla krótkiej próbki. `tools/perf`: 259 zaliczonych. Obie komendy zakończyły się kodem 0.
- Następny krok — `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b734-s25/proba.py`.

### codex-b734-s25 · odbiór i przekazanie
- Siedem przypadków przed i po. Obie próby 720p oraz konflikty pojedynczych osi zachowują 4 wiersze CSV, dają 3/4, rangę 3, współczynniki (2, 3, 4) i kod 2 w agregacji. Archiwum pozostaje opisowe (`UNVERIFIED`), 4/4 i kod 0.
- Obejrzano PNG przed/po i archiwalne High clear/overcast. Raport i dowody skopiowano do centralnych artefaktów. Kafle do odświeżenia: brak. Unity, player i generatory świata: 0 uruchomień.
- Następny krok lidera po publikacji #12 — `git show b196b2a7a`, następnie porównanie kopii serii playera #12 według `artifacts/codex-b734-s25/WYNIKI.md`.

### codex-b736-s25 · rozpoznanie
- B-736 jest otwarte. Sprawdzono HANDOVER, raport rundy 165 i ADR 0266. Parser dopuszcza rozbieżność w werdykcie, a klasyfikacja sprzętu referencyjnego nadal kwalifikuje taki pomiar.
- Następny krok — `git diff -- tools/pcperf/pc_metrics.py tools/pcperf/tests/test_pc_metrics.py` po dodaniu regresji i powiązaniu kwalifikacji z rozbieżnością klasy.

### codex-b736-s25 · reprodukcja
- CLI odtworzyło błędne zaliczenie dla 720p, Low i 30 FPS. Macierz regresji przed zmianą dała 6 niepowodzeń i 6 zaliczeń dla obu rejestrów.
- Następny krok — `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py -k reference_class_context_controls_gate` po poprawce.

### codex-b736-s25 · poprawka parsera
- Dopuszczona rozbieżność klasy oznacza pomiar informacyjny. Raport zachowuje metryki, wynik porównania i wypisuje warunek niespełniony przez konfigurację.
- Macierz CLI: 12/12 zaliczonych. Sonda przed/po potwierdziła te same metryki i kody wyjścia w 10 próbach.
- Następny krok — `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

### codex-b736-s25 · odbiór i przekazanie
- PCPerf i cztery bramki budżetowe GIS: 662 zaliczone. Audio: 426 i jedno ostrzeżenie Welch. `tools/perf`: 259. Wszystkie trzy zestawy zwróciły kod 0.
- Obejrzano PNG przed/po i archiwalne High clear/overcast. WYNIKI.md, pomiary i logi skopiowano do centralnych artefaktów. Kafle do odświeżenia: brak. Unity, player i generatory świata: 0 uruchomień.
- Następny krok lidera po publikacji #12 — `git show ca5466975`, potem próba na kopii pomiaru playera według `artifacts/codex-b736-s25/WYNIKI.md`.

### codex-b738-s25 · rozpoznanie
- B-738 jest otwarte. HANDOVER, raport rundy 166, historia pliku i ADR 0177 potwierdzają obsługę skończonych wartości bez sprawdzania kolejności.
- Następny krok — z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/test_p99_gpu.py -k elapsed_order`.

### codex-b738-s25 · reprodukcja
- Przed poprawką trzy regresje kolejności nie przeszły. Równe znaczniki przeszły. Test cofnięcia używa również rekordu wieloliniowego przed wadliwą linią.
- Następny krok — po dodaniu walidacji z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/test_p99_gpu.py`.

### codex-b738-s25 · walidacja analizatora
- `p99_gpu.py` odrzuca malejący `t_s` na całej osi czasu i podaje oba surowe znaczniki. ADR 0177 opisuje warunek. Testy analizatora: 39 zaliczonych.
- Następny krok — z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`. Następnie audio, cztery bramki GIS i próba CLI na archiwalnym Low B.

### codex-b738-s25 · bramki offline
- `tools/perf`: 263 zaliczone. Audio: 426 zaliczonych, jedno ostrzeżenie Welch dla krótkiej próbki. Cztery bramki budżetowe GIS: 77 zaliczonych. Wszystkie kody 0.
- Następny krok — `pwsh -NoProfile -File artifacts/codex-b738-s25/proba.ps1` z katalogu worktree.

### codex-b738-s25 · odbiór i przekazanie
- Sześć prób CLI przed i po. Kontrola zachowuje 2139/2270 i 1/5. Oba cofnięcia dają kod 1, fizyczną linię 781 i oba znaczniki. Mieszana partia nadal raportuje poprawny ślad.
- Obejrzano planszę CLI i archiwalne High clear/overcast. Zweryfikowano 15 centralnych artefaktów. Kafle do odświeżenia: 0. Świeże Unity i player #12: UNVERIFIED.
- Następny krok lidera po publikacji #12 — `git show 6732532a2`, następnie próba na kopii CSV playera według `artifacts/codex-b738-s25/WYNIKI.md`.

### codex-b740-s25 · rozpoznanie
- B-740 jest otwarte. Runda 167 dokumentuje wadę, a `load_pcm` nadal przyjmuje krótki odczyt bez sprawdzenia liczby bajtów. HANDOVER i pozostałe raporty nie zawierają odbioru poprawki.
- Następny krok — po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/audio/tests/test_wiper_timing.py -k truncated`.

### codex-b740-s25 · reprodukcja
- Osiem regresji przed zmianą nie przeszło. Większe ucięcia publikują raport, pojedynczy brakujący bajt daje ogólny błąd NumPy dla suwu i traceback dla stuku.
- Następny krok — po dodaniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/audio/tests/test_wiper_timing.py`.

### codex-b740-s25 · walidacja PCM
- Wspólny odczyt suwu i stuku porównuje licznik bajtów przed konwersją próbek. Obie ścieżki kończą audyt kodem 1 przed zapisem. ADR 0355 opisuje warunek. Testy audytu: 45 zaliczonych.
- Następny krok — `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie bramki GIS i testy z `tools/perf`.

### codex-b740-s25 · bramki offline
- Audio przez test-audio.ps1: 434 zaliczone, jedno ostrzeżenie Welch. Cztery bramki GIS: 77 zaliczonych. tools/perf: 263 zaliczone. Wszystkie kody 0.
- Następny krok — `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b740-s25/proba.py artifacts/codex-b740-s25/dowody`.

### codex-b740-s25 · odbiór i przekazanie
- CLI odrzuca każdy z czterech wariantów ucięcia w obu stanach katalogu. Kontrola zachowuje 52 wiersze, cztery wcześniejsze sumy SHA-256, pitch 1,50 i stuk 2,75 ms.
- Obejrzano wykresy i archiwalne kadry DrivingLab High clear/overcast. WYNIKI.md, skrypt, logi i dowody skopiowano do centralnych artefaktów. Kafle do odświeżenia: 0. Świeże Unity i player #12: UNVERIFIED.
- Następny krok lidera po publikacji #12 — `git diff dcd302d99..codex-b740-s25`, potem odsłuch w DrivingLab i porównanie High clear/overcast według WYNIKI.md.

### codex-b742-s25 · rozpoznanie
- B-742 potwierdzony w gałęzi `79109c88e`, HANDOVER i raportach. Odbiór szyby przekazuje zdekodowane RGB bez sprawdzenia alfy. ADR 0341 i raport rundy 168 wyznaczają macierz High clear/overcast.
- Następny krok — dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_windscreen_measure.py`.

### codex-b742-s25 · regresje
- Przed zmianą 6 oczekiwanych odrzuceń zakończyło się pomiarem, 33 kontrole przeszły. Test duplikatów RGB używa pełnej alfy, żeby dalej mierzył odrębną bramkę.
- Następny krok — podłączyć `scripts/png_opacity.py` i ponowić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_windscreen_measure.py`.

### codex-b742-s25 · walidacja PNG
- Odbiór sprawdza każdą stronę A/B przed konwersją RGB i zapisem wyników. Używa wspólnego odczytu natywnych próbek. ADR 0341 opisuje nową bramkę. Testy szyby: 39 zaliczonych.
- Następny krok — uruchomić bramki GIS przez `wgpy.cmd`, `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1` i `wgpy.cmd -X utf8 -B -m pytest -q` z `tools/perf`.

### codex-b742-s25 · próba archiwalna
- Obejrzano planszę DrivingLab High clear/overcast. Poprawne RGB i RGBA 255 zachowują 0/4/9 i wszystkie skróty. Dwa kadry z alfą 0 zmieniają 0/4/9 na 2/0/0. Przy istniejących wynikach każdy z dziewięciu skrótów jest zachowany. Doraźna para: 0/1/3.
- Następny krok — zapisać `artifacts/codex-b742-s25/WYNIKI.md`, skopiować artefakty do katalogu centralnego i uruchomić `git diff --check 79109c88e..HEAD`.

### codex-b742-s25 · przekazanie
- Bramki zielone: szyba 39, pozostałe walidatory PNG 129, GIS 77, perf 263, audio 434 z jednym ostrzeżeniem Welch. Raport i 92 pozostałe pliki dowodowe zweryfikowane SHA-256 po skopiowaniu do centralnych artefaktów.
- Następny krok lidera po publikacji #12 — `git diff 79109c88e..codex-b742-s25`, potem kontrola DrivingLab High clear/overcast według WYNIKI.md. Kafle do odświeżenia: 0.

### codex-b744-s25 · rozpoznanie
- Historia audytu, HANDOVER i raporty potwierdzają otwarte B-744. Runda 169 odtworzyła pustą maskę zaliczaną jako PASS. Przejrzano ADR 0280 i przegląd felg s23.
- Następny krok — przygotować próbki FBX i odtworzyć wynik bazowy poleceniem `blender -b --factory-startup --python-exit-code 2 --python artifacts/codex-b744-s25/proba.py -- przed`.

### codex-b744-s25 · próby przed poprawką
- Blender 4.2.16 LTS: oryginał 22 933 / 14 490, brak kół 0 / 0, zerowy Trim 22 933 / 0. Wszystkie trzy dały kod 0. Kontrole nakładania i czerwieni dały kod 1.
- Następny krok — dodać bramkę pokrycia i uruchomić `blender -b --factory-startup --python-exit-code 2 --python artifacts/codex-b744-s25/proba.py -- po`.

### codex-b744-s25 · bramka pokrycia
- Audyt podaje ścieżkę FBX i każdy pusty slot. Blender: brak kół i zerowy Trim kod 1, oryginał kod 0 i 22 933 / 14 490. Kontrole czerwieni i nakładania zachowały kod 1.
- Następny krok — uruchomić `wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem audio przez `test-audio.ps1` i perf z `tools/perf`.

### codex-b744-s25 · dowody wizualne offline
- Obejrzano maski A/B Blender i archiwum DrivingLab PC High clear/overcast. Sześć masek i pięć raportów JSON ma identyczne SHA-256 przed i po. Zmiana dotyczy werdyktu audytu.
- Następny krok — po zakończeniu pytest uruchomić `blender -b --factory-startup --python-exit-code 2 --python tools/blender/truck/trailer/uv_wheel_audit.py -- --fbx artifacts/codex-b744-s25/dowody/naczepa-bez-kol.fbx` i sprawdzić kod procesu.

### codex-b744-s25 · bramki offline
- GIS 77, audio 437 (jedno ostrzeżenie Welch), perf 263. Wszystkie trzy polecenia zakończone kodem 0.
- Następny krok — sprawdzić kod bezpośredniego CLI `blender -b --factory-startup --python-exit-code 2 --python tools/blender/truck/trailer/uv_wheel_audit.py -- --fbx artifacts/codex-b744-s25/dowody/naczepa-bez-kol.fbx`, potem skopiować raport i dowody.

### codex-b744-s25 · przekazanie
- Bezpośrednie CLI bez atlasu potwierdziło kod procesu 1 dla obu wadliwych FBX. WYNIKI.md i pozostałe dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 54 kopii. Kafle do odświeżenia: 0. Świeże kadry Unity: UNVERIFIED.
- Następny krok lidera po publikacji #12 — `git diff 4000a627d..codex-b744-s25`, potem kontrola DrivingLab High clear/overcast według WYNIKI.md.

### codex-b746-s25 · rozpoznanie
- Runda 170, HANDOVER i historia front_leak.py potwierdzają otwarte B-746. ADR 0047 i 0061 opisują domyślną siatkę i zakres audytu.
- Następny krok — uruchomić macierz bazową: `pwsh -NoProfile -File artifacts/codex-b746-s25/proba.ps1 -Etap przed`.

### codex-b746-s25 · próby przed poprawką
- Blender odtworzył cztery fałszywe PASS. Raport odwróconych obu osi wpisał 72 357 zamiast 0 wykonanych promieni na oko. Poprawne wejścia dały po 73 437 i 1 promieniu na każde z sześciu oczu.
- Następny krok — dodać walidację, potem uruchomić `pwsh -NoProfile -File artifacts/codex-b746-s25/proba.ps1 -Etap po`.

### codex-b746-s25 · walidacja przed importem
- 11 niepoprawnych wejść zwraca kod 1 z diagnozą i bez importu ani raportu. Domyślna strefa i pojedynczy punkt mają identyczne JSON-y przed i po.
- Następny krok — `wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem test-audio.ps1 i pytest z tools/perf.

### codex-b746-s25 · bramki offline
- GIS 77, audio 437 (jedno ostrzeżenie Welch), perf 263. Wszystkie trzy zestawy zakończyły się kodem 0.
- Następny krok — zapisać obrazy siatki promieni i obejrzeć archiwalne kadry truck-34 High clear i overcast.

### codex-b746-s25 · przekazanie
- Obejrzano mapy trafień przed/po i archiwum DrivingLab High clear/overcast. Mapa porównawcza identyczna bajt w bajt. Licznik potwierdził 440 622 promienie domyślnie i 0 dla odwróconych obu osi, teraz z kodem 1.
- Raport i dowody skopiowane do centralnych artefaktów. SHA-256 zgodny dla 52 kopii. Świeże kadry Unity UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 — `git show 34b3ce428 -- tools/blender/truck/front_leak.py`, potem odbiór truck-34 High clear i overcast według WYNIKI.md.

### codex-b748-s25 · rozpoznanie
- Historia audytu, HANDOVER i raporty rund 17 i 171 oraz B-375 potwierdzają otwarte B-748. ADR 0042 i 0175 określają sześć ról oraz obie metody pomiaru.
- Następny krok — `pwsh -NoProfile -File artifacts/codex-b748-s25/proba.ps1 -Etap przed`.

### codex-b748-s25 · próby przed poprawką
- Blender 4.2.16 odtworzył trzy fałszywe sukcesy. Brak Kerb dał 5 ról i 9 pól, brak wszystkich dał 0 i 0, duplikat Kerb dał 6 i 10. Każda próba wykonała 3 importy i opublikowała JSON z kodem 0.
- Następny krok po wdrożeniu kontroli ról — `pwsh -NoProfile -File artifacts/codex-b748-s25/proba.ps1 -Etap po`.

### codex-b748-s25 · walidacja przed importem
- Trzy mutacje są odrzucane kodem 2 i z nazwą manifestu oraz rolami, bez importu i zapisu. Trzy powtórki bez FBX zachowały istniejący raport. Kontrolne JSON-y z 6 rolami i 10 polami są identyczne bajtowo.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem wrapper audio i pytest w tools/perf.

### codex-b748-s25 · bramki offline
- Cztery bramki GIS: 77 zaliczonych. Audio: 437 zaliczonych i jedno ostrzeżenie Welch. Perf: 263 zaliczone. Wszystkie zestawy zwróciły kod 0.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B artifacts/codex-b748-s25/plansze.py`, potem obejrzeć plansze i archiwum High.

### codex-b748-s25 · przekazanie
- Obejrzano plansze przed i po oraz archiwum DrivingLab High clear/overcast. Dwie siatki 41 × 41 w każdym z 10 pól. Dowody i WYNIKI.md w artefaktach. Kafle do odświeżenia: 0. Świeże kadry RT pozostają UNVERIFIED.
- Następny krok lidera po publikacji #12 — `git show f96acda26 -- tools/blender/truck/mirror_set_audit.py`, potem `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b748-s25/odbior-unity.ps1 -Etap przed` i analogicznie `-Etap po` na zintegrowanej rewizji.

### codex-b750-s25 · rozpoznanie
- ADR 0175, HANDOVER i raporty rundy 172 oraz B-747 wskazują otwarte B-750. W audycie trzy pomiary nadal wywołują min() na pustym zbiorze par.
- Następny krok — `pwsh -NoProfile -File artifacts/codex-b750-s25/proba.ps1 -Etap przed`.

### codex-b750-s25 · próby przed poprawką
- Powtórzono pięć prób z rundy 172. Kontrola 183/183 i jedna komora 182/183 dały po dwa raporty. Każda z trzech prób bez pary STOP dała ValueError i zero raportów.
- Następny krok po wdrożeniu obsługi pustych par — `pwsh -NoProfile -File artifacts/codex-b750-s25/proba.ps1 -Etap po`.

### codex-b750-s25 · poprawka i regresja
- CLI zapisuje obie postacie raportu przy braku wyposażenia i podaje „brak danych” dla pomiaru bez pary obiektów. Wyniki po zmianie: 176/178 dla ciągnika bez STOP, 177/180 dla naczepy bez STOP i 175/179 po usunięciu też FOG. Kontrola i jedna komora dały raporty identyczne bajtowo. Testy audytu 45/45.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem wrapper audio i pytest w tools/perf.

### codex-b750-s25 · bramki offline
- Cztery bramki GIS: 77 zaliczonych. Audio: 453 zaliczone i jedno ostrzeżenie Welch. Perf: 263 zaliczone. Wszystkie zestawy zwróciły kod 0.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B artifacts/codex-b750-s25/plansze.py`, potem obejrzeć plansze i archiwum High.

### codex-b750-s25 · przekazanie
- Obejrzano plansze audytu przed i po oraz archiwalne kadry High clear i overcast. Raport i dowody skopiowano do centralnych artefaktów i zweryfikowano SHA-256. Świeże kadry Unity pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 — `git show 31071ac18`, potem `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b750-s25/odbior-unity.ps1 -Etap przed` i analogicznie `-Etap po` na zintegrowanej rewizji.

### codex-b752-s25 · rozpoznanie
- ADR 0145, HANDOVER i raport rundy 173 wskazują otwarte B-752. Kod gry sprawdza sprzęg przed dodaniem kół naczepy, a skaner podaje wspólne maksimum obu wersjom pisku.
- Następny krok — `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1 -PythonArgs @('-B','tools/audio/tyre_slip_scan.py','artifacts/codex-b752-s25/csv','--out','artifacts/codex-b752-s25/przed.md')`.

### codex-b752-s25 · próba bazowa
- Sześć CSV dało kod 0. Odpięta naczepa pod obciążeniem oraz zmiana stanu w połowie okna dały po 1,00 w kolumnie squeal_v2.
- Następny krok po wdrożeniu bramki sprzęgu — `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

### codex-b752-s25 · poprawka i regresja
- squeal_v2 uwzględnia koła naczepy tylko w sprzęgniętych próbkach. Sześć śladów dało oczekiwane wyniki po poprawce. Osiem przypadków regresji obejmuje też obciążenie i kontakt, diagnostykę oraz historyczny pisk.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem wrapper audio i pytest w tools/perf.

### codex-b752-s25 · pełne bramki offline
- Cztery bramki GIS 77/77, audio 462/462 z jednym ostrzeżeniem Welch, perf 263/263. Wszystkie zestawy zwróciły kod 0.
- Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B artifacts/codex-b752-s25/plansza.py`, potem obejrzeć PNG i przekazać WYNIKI.md.

### codex-b752-s25 · przekazanie
- Obejrzano planszę PNG. Raport WYNIKI.md, sześć CSV, logi i PNG trafiły do centralnych artefaktów. Kopie zweryfikowano SHA-256. Unity i odsłuch Win64 pozostają UNVERIFIED, kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12 — `git show ea126f00b`, następnie procedura PlayMode, odsłuch i kadry High clear oraz overcast z WYNIKI.md.

## codex-b754-s25

- Krok 1. Runda 174, HANDOVER, raporty i kod potwierdzają otwarte B-754. ADR 0266 opisuje tę samą sesję Windows dla obu startów. Baza `ecdf4b898` porównuje tylko nierówność tożsamości.
- Następny krok po dodaniu regresji: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf/tests/test_startup_trace.py`.
- Krok 2. Nowe regresje odtworzyły cztery fałszywe zaliczenia na bazie (4 niezaliczone, 31 zaliczonych). Sprawdzają także analizę bez flagi, cząstkowy dowód i alternatywną parę.
- Następny krok po wdrożeniu kontroli: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf/tests/test_startup_trace.py`.
- Krok 3. Parser wymaga zgodności sesji i późniejszego FILETIME przy dwóch dowodach. Diagnoza podaje pierwszą odrzuconą parę oraz jej powód. Zaktualizowano ADR 0266. Testy startu: 35 zaliczonych.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Powtórzono CLI na bazie i aktualnym parserze. Kody siedmiu par po zmianie: 0/2/2/2/2/2/0. Alternatywna para zaliczona. Obejrzano oba PNG diagnostyczne.
- Następny krok po zakończeniu pełnego pytest: uzupełnić WYNIKI.md i skopiować dowody poleceniem `Copy-Item -Recurse artifacts/codex-b754-s25/dowody C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b754-s25`.
- Krok 5. Pełny pytest: 683 zaliczone, w tym 77 bramek GIS. Opublikowano WYNIKI.md i dowody w centralnych artefaktach. Kontrola B-223 w playerze Win64 pozostaje do odbioru.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b754-s25`. Kafle do odświeżenia: 0.

## codex-b756-s25 · B-756

- Krok 1. Sprawdzono HANDOVER, raport rundy 175, zasady repozytorium i ADR 0333. Na bazie fd109b5f1 oba punkty odczytu używają tolerancyjnego CSV. Zapisano lokalną kopię kodu do pomiaru bazowego.
- Następny krok: wdrożyć rygorystyczny odczyt i sprawdzić go poleceniem `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pacing_attribution.py`.

- Krok 2. Wspólny iterator CSV waliduje składnię nagłówka i rekordów oraz zapamiętuje fizyczną linię początku. Dodano 8 prób regresyjnych i zapisano kontrakt w ADR 0333.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pacing_attribution.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Powtórzono 24 wywołania CLI i obejrzano plansze przed i po. W próbie nagłówka parser trafia na następny cudzysłów i zgłasza brak przecinka w linii 1. Skorygowano oczekiwany tekst w czterech próbach nagłówka.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Odbiór offline B-756 zaliczony. Pełny zestaw PC i cztery bramki GIS: 691, perf: 263, audio: 466. Zapisano WYNIKI.md, PNG i dowody CLI. Unity i świat: 0 uruchomień, brak kafli do odświeżenia.
- Następny krok lidera po publikacji #12: `git log --oneline fd109b5f1..codex-b756-s25`, następnie przeliczyć komplet Win64 według WYNIKI.md.

## codex-b758-s25 · B-758

- Krok 1. Sprawdzono HANDOVER, raporty i ADR 0328. Baza 059e3b90e przyjęła trzy WAV i poprawny MP3. Samo `-xerror` zwróciło 0 na WAV uciętym po pełnym pakiecie.
- Następny krok po wdrożeniu kontroli długości danych: `& C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1 -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_voice_qa.py')`.

- Krok 2. Dodano wspólną walidację WAV dla mono, kanałów i spektrogramu oraz regresje zbiorczego audytu i cięcia na granicy pakietu.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1 -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_voice_qa.py')`.

- Krok 3. Audyt WAV 0 → 1, rekordy i PNG 3 → 2. Kontrola MP3 zwróciła 0, ucięcie po pełnym pakiecie 1. GIS 77/77, audio 483/483. Dodano do syntetycznej próbki testowej stały szum kwantyzacji, żeby wyeliminować ostrzeżenie log10(0) na spektrogramie.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie obejrzeć planszę i przekazać WYNIKI.md.

- Krok 4. Po korekcie próbki testowej voice_qa 48/48. Obejrzano planszę spektrogramów i archiwalne kadry High clear oraz overcast. Skopiowano WYNIKI.md i dowody do centralnych artefaktów i sprawdzono SHA-256. Unity/Win64 i świeże kadry #12 pozostają UNVERIFIED. Kafle 0.
- Następny krok lidera po publikacji #12: `git log --oneline 059e3b90e..codex-b758-s25`, następnie integracja i odsłuch Win64 według WYNIKI.md.

## codex-b760-s25 · B-760

- Krok 1. Sprawdzono zasady, HANDOVER, raport rundy 177 i ADR 0286. Baza be2c3c44a uśrednia kanały przed filtrem. Skopiowano kod bazowy i sześć wejść WAV rundy 177.
- Następny krok po wdrożeniu detekcji per kanał: `& C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1 -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_pc_capture_segments.py')`.

- Krok 2. Wdrożono detekcję z osobnym progiem względnym kanału i wspólnym scalaniem trafień. Dodano 9 przypadków regresyjnych oraz opis w ADR 0286.
- Następny krok: `& C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie porównanie CLI przed i po dla WAV rundy 177.

- Krok 3. Porównano 16 raportów pomiarowych i 2 odrzucenia CLI. Impulsy przeciwne i prawie przeciwne: [] → [1.0] s. GIS 77/77. Obejrzano przebiegi przed/po, spektrogram i archiwalne kadry High clear oraz overcast.
- Następny krok: odebrać kod zakończenia `test-audio.ps1`, zapisać WYNIKI.md i opublikować dowody w centralnych artefaktach.

- Krok 4. Pełny audio 492/492, GIS 77/77. Raport WYNIKI.md z porównaniem przed/po i planem odsłuchu Win64 jest gotowy. Unity i generator świata 0 uruchomień, kafle 0.
- Następny krok lidera po publikacji #12: `git log --oneline be2c3c44a..codex-b760-s25`, następnie integracja i odsłuch według WYNIKI.md.

## codex-b762-s25 · B-762

- Krok 1. Sprawdzono HANDOVER, raport rundy 178 i ADR 0195. Baza 981667cf9 nadal używa pierwszej wartości `config_id` i `commit` bez walidacji. Zapisano kopię skryptu do porównania.
- Następny krok po wdrożeniu walidacji: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tests/scripts/test_telemetry_plot.py`.

- Krok 2. Dodano porównanie dosłownych wartości metadanych i regresje dla zmian, pustych komórek, fizycznych linii CSV oraz ochrony PNG.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tests/scripts/test_telemetry_plot.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Siedem par CLI na śladzie 40 t po 12 000 rekordów. Pięć odrzuceń w linii 6002 i pięć zachowanych PNG przy ponowieniu. Kontrola i wariant bez obu pól są identyczne bajtowo przed i po. Obejrzano plansze, pełny wykres i archiwum High.
- Testy: telemetria 29/29, GIS 77/77, perf 263/263, audio 492/492 z jednym ostrzeżeniem Welch z testu voice_qa. Następny krok: `Get-Content artifacts/codex-b762-s25/WYNIKI.md` i skopiowanie dowodów do centralnego katalogu.

- Krok 4. Opublikowano WYNIKI.md i dowody w centralnych artefaktach. Zweryfikowano SHA-256 71 plików. Unity i generator świata 0 uruchomień, kafle do odświeżenia 0. Świeże kadry i przejazd Win64 mają status UNVERIFIED.
- Następny krok lidera po publikacji #12: `git log --oneline 981667cf9..codex-b762-s25`, następnie planowy przejazd DrivingLab straight080 według WYNIKI.md.

## codex-b765-s25 · B-765

- Krok 1. Raport rundy 179, B-334, HANDOVER i ADR 0230 sprawdzone. Baza 18146e673 wciąż pomija 2 przypięcia przy braku mapy w manifeście DW678.
- Następny krok po dodaniu walidacji: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tools/licenses/tests/test_stage_sources.py`.

- Krok 2. Generator sprawdza klucze produktów z danymi i rozwiązywalność wskazanych manifestów przed zapisem indeksu. Dodano regresje dla wywołania CLI z wcześniejszym indeksem i bez niego.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tools/licenses/tests`.

- Krok 3. Zapisano 20 prób CLI na kopiach metadanych. Wadliwe warianty dawały 0 i 273–274 wiersze, po poprawce dają 1 i zachowują poprzedni plik albo nie tworzą nowego. Pełne dane dają identyczne 275 wierszy. Obejrzano planszę i archiwum High w obu pogodach.
- Licencje 82/82, GIS 77/77, perf 263/263. Następny krok: `Get-Content artifacts/codex-b765-s25/dowody/pytest-audio.log -Tail 10`, potem publikacja WYNIKI.md.

- Krok 4. Audio 495/495, jedno ostrzeżenie Welch z testu voice_qa. Opublikowano WYNIKI.md i dowody z weryfikacją SHA-256. Kafle do odświeżenia: 0. Kontrola playera Win64 pozostaje UNVERIFIED.
- Następny krok lidera po publikacji #12: `git log --oneline 18146e673..codex-b765-s25`, potem kontrola „Informacji” według WYNIKI.md.

## codex-b767-s25 · B-767

- Krok 1. Sprawdzono CLAUDE, zasady agentów, anti-slop, ADR 0232, HANDOVER, raport rundy 180 i raporty B-331/B-677. Na bazie a318ec6cf walidacja okna nadal następuje po podmianie CSV.
- Następny krok po wdrożeniu wspólnej walidacji: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 2. `--refresh` i `load` korzystają z jednej walidacji końców i siatki 100 Hz. Dodano 14 regresji sprawdzających podmiany, SHA, puste katalogi i ponowienia.
- Następny krok: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie próby CLI przed i po oraz rzeczywisty runner .NET na kopiach CSV.

- Krok 3. Próby CLI 32/32 zgodne z asercjami. Każde wadliwe wejście po poprawce daje kod 1 i 0/4 zmian. Po odrzuceniu poprawne ponowienie publikuje 4/4. Runner .NET daje 4/4 identycznych SHA przed i po.
- Testy audio 515/515, GIS 77/77, perf 263/263. Obejrzano PNG telemetrii oraz archiwum High w obu pogodach. Następny krok: `Get-Content artifacts/codex-b767-s25/WYNIKI.md` i kopiowanie dowodów do centralnych artefaktów.

- Krok 4. Opublikowano WYNIKI.md, PNG i dowody w centralnych artefaktach. Zweryfikowano SHA-256 163 plików. Unity i generator świata 0 uruchomień, kafle do odświeżenia 0. Świeże kadry i odsłuch pozostają do odbioru.
- Następny krok lidera po publikacji #12: git log --oneline a318ec6cf..codex-b767-s25, następnie integracja i odsłuch według WYNIKI.md.

## codex-b769-s25 · B-769

- Krok 1. Przeczytano reguły, ADR 0145, HANDOVER i raporty rundy 181 oraz B-752. Na bazie `89aba89fe` `DictReader` nadal może nadpisać używaną kolumnę, a raporty opisują B-769 jako zadanie otwarte.
- Następny krok: `git show 89aba89fe:tools/audio/tyre_slip_scan.py` jako baza prób CLI przed dodaniem walidacji nagłówka.

- Krok 2. Dodano sprawdzanie powtórzeń używanych kolumn przed odczytem próbek, uzupełniono ADR 0145 i dodano regresje dla siedmiu pól, obu kolejności oraz partii mieszanej.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','tools/audio/tests/test_tyre_slip_scan.py')`.

- Krok 3. Zebrano wyniki 56 osobnych prób i dwóch skanów partii. Wadliwe wiersze 28 → 0, diagnostyka 0 → 28, kod 0 → 1. Kontrola i ślad historyczny zachowują 1,00. Obejrzano planszę offline oraz archiwalne kadry High clear i overcast.
- Skaner 57/57, GIS 77/77, perf 263/263. Następny krok: `Get-Content artifacts/codex-b769-s25/dowody/pytest-audio.log -Tail 10` i publikacja zweryfikowanego raportu.

- Krok 4. Audio 544/544, jedno ostrzeżenie Welch z testu `voice_qa`. Potwierdzono rzeczywiste kody procesu 0 → 1 i zgodność zapisanych tabel. Opublikowano i sprawdzono SHA-256 raportu oraz dowodów. Kafle do odświeżenia 0. Świeże kadry i odsłuch Win64 mają status UNVERIFIED.
- Następny krok lidera po publikacji #12: `git log --oneline 89aba89fe..codex-b769-s25`, następnie integracja oraz kontrola według WYNIKI.md.

## codex-b771-s25 · wybór telemetrii bramek 1–2

- Krok 1. Raport rundy 182, HANDOVER i ADR 0195 potwierdzają otwartą pozycję. Analizator wybiera ostatnią ścieżkę z rekurencyjnego wyszukiwania. B-732 obejmuje duplikaty rekordów pomiędzy próbami.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_gate12_telemetry.py -k ambiguous`.

- Krok 2. Próby bazowe przez wgpy.cmd: cztery warianty dwóch kandydatów zawiodły zgodnie z oczekiwaniem, oba testy pojedynczego śladu przeszły. Log `artifacts/codex-b771-s25/pytest-przed.log`.
- Następny krok po wdrożeniu odrzucenia wielu kandydatów: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_gate12_telemetry.py`.

- Krok 3. Analizator raportuje `FAIL ambiguous_telemetry` i wszystkie ścieżki w JSON/Markdown. Pozostałe przebiegi i pojedyncze CSV zachowują dotychczasową obsługę. Testy celowane 150/150. Zaktualizowano ADR 0195.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestawy perf i audio.

- Krok 4. Budżety GIS 77/77, perf 263/263, audio 547/547 (jedno ostrzeżenie Welch w teście krótkiej próbki). Wszystkie trzy zestawy zwróciły kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b771-s25/pomiar.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r182-s25/dowody/bramki'`.

- Krok 5. Sonda porównała sześć wejść na obu wersjach CLI. Wszystkie cztery wejścia niejednoznaczne po zmianie dają FAIL i powtarzalność INCOMPLETE. Kontrole pojedyncze i pozostałe próby mieszane zachowały wyniki. Obejrzano PNG przed/po i zweryfikowano kopię WYNIKI.md oraz dowodów w centralnych artifacts. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b771-s25`. Planową kontrolę 0–80–0 i Visual QA DrivingLab High clear/overcast opisano w `artifacts/codex-b771-s25/WYNIKI.md`.

## codex-b775-s25 · walidacja manifestu Gate 3

- Krok 1. Przeczytano zasady, ADR 0246, HANDOVER i raport rundy 183. Na bazie `fdd59e91c` pozycja jest otwarta. `null` omija sprawdzenie manifestu, a tablica i element `shots` równy `null` wywołują wyjątek.
- Następny krok: `git show fdd59e91c:scripts/g3_poses.py` jako baza prób CLI z wejściami rundy 183 i dodatkowymi wariantami struktury manifestu.

- Krok 2. Sonda CLI przed zmianą na 17 wejściach. `null` zwrócił kod 0 przy 1 PNG, 11 błędnych struktur zakończyło się tracebackiem, brak i urwany manifest zachowały kod 6. Wyniki w `artifacts/codex-b775-s25/dowody/przed/wyniki.json`.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gate3/test_g3_poses.py`.

- Krok 3. Wdrożono walidację obiektu manifestu, tablicy `shots` i obiektów ujęć. Testy `test_g3_poses.py` 61 zaliczonych, 6 pominiętych. Sonda potwierdziła 16 kodów 6 i kod 0 dla kontroli, wszystkie z 1 PNG i pustym stderr.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie testy perf i audio.

- Krok 4. Gate 3 215 zaliczonych, 6 pominiętych na Windows. GIS 77/77, perf 269/269, audio 555/555. Obejrzano obie plansze przed i po oraz archiwalne ujęcia High clear/overcast z tej samej pozy G3.
- Następny krok po zapisaniu raportu: `Copy-Item artifacts/codex-b775-s25 -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force` i porównanie SHA-256 plików.

- Krok 5. Opublikowano `artifacts/codex-b775-s25/WYNIKI.md` z obrazami, pomiarami, proponowanym wpisem i instrukcją odbioru po #12. Porównano SHA-256 wszystkich 181 plików z kopią centralną. Kafle do odświeżenia 0. Świeże renderowanie oraz odbiór playera mają status UNVERIFIED.
- Następny krok lidera po publikacji #12: `git log --oneline fdd59e91c..codex-b775-s25`, następnie integracja i kontrola High clear/overcast według WYNIKI.md.

## codex-b778-s25 · składnia CSV w wykresach sterowania

- Krok 1. Przeczytano zasady, raport rundy 184, ADR 0312 i HANDOVER. Na bazie `90e72b795` pozycja jest otwarta. Parser nie włącza trybu ścisłego.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/codex-b778-s25/proba.py przed` na wejściach rundy 184.

- Krok 2. Próba bazowa na kopiach `keylc80` z rundy 184. Wszystkie cztery warianty dały kod 0, pusty stderr i ten sam SHA-256 PNG.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_plot_input_feel.py`.

- Krok 3. Włączono `csv.reader(strict=True)`, błędy składni raportują początek rekordu także przy nagłówku i polu wieloliniowym. Uzupełniono ADR 0312. Testy telemetrii 49/49.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -X utf8 artifacts/codex-b778-s25/proba.py po`, następnie testy GIS, perf i audio.

- Krok 4. Próby na śladzie `keylc80` dały po poprawce 6 odrzuceń (kod 2, linia 1501, 0 PNG) i 2 poprawne przebiegi (kod 0, PNG z SHA-256 jak w bazie). Obejrzano oba wykresy. Perf 285/285.
- Następny krok: odbierz wyniki uruchomionych testów GIS i audio, następnie `Copy-Item artifacts/codex-b778-s25 -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force` po zapisaniu WYNIKI.md.

- Krok 5. GIS 77/77, audio 603/603 (1 ostrzeżenie w teście voice_qa). WYNIKI.md z PNG, porównaniem SHA-256, logami i proponowanym wpisem opublikowano w centralnym katalogu dowodów i sprawdzono zgodność plików. Unity High clear/overcast ma status UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: `git log --oneline 90e72b795..codex-b778-s25`, następnie integracja i planowa kontrola sterowania i lusterka według WYNIKI.md.

## codex-b781-s25 · minimalny program kalibracji kabiny

- Krok 1. Przeczytano zasady, raport rundy 185, HANDOVER i ADR 0313. Na bazie `f35393953` kalibrator przekazuje sklejone okna do pomiaru bez kontroli 400 ms.
- Następny krok: uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B', '-X', 'utf8', 'artifacts/codex-b781-s25/proba.py', 'przed')`.

- Krok 2. Próba bazowa na WAV float32 dała kod 0 we wszystkich 15 przebiegach, również poniżej 400 ms i bez FFmpeg.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B', '-X', 'utf8', 'artifacts/codex-b781-s25/proba.py', 'po')`.

- Krok 3. Dodano bramkę długości sklejonego programu przed alokacją, pomiarem i zapisem, z dokumentacją ADR 0313 i testami wybranych okien WAV.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B', '-m', 'pytest', '-q', 'tools/audio/tests')`.

- Krok 4. Pełny zestaw audio 615/615. Jedno ostrzeżenie z istniejącego testu voice_qa dotyczy rozmiaru okna Welch.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B', '-X', 'utf8', 'artifacts/codex-b781-s25/proba.py', 'po')`.

- Krok 5. Próba CLI po poprawce. 10/10 krótkich przebiegów daje kod 2, pięć świeżych katalogów bez JSON i pięć raportów o tym samym SHA-256. Pięć pełnych kontroli daje kod 0 i te same pomiary. Porównanie pomija zmienne logi FFmpeg z adresem i czasem procesu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 6. Cztery wskazane zestawy GIS zaliczone 77/77.
- Następny krok: `Push-Location tools/perf`, następnie `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q`.

- Krok 7. Perf 285/285. Obejrzano obie plansze wyników i dwa archiwalne kadry High clear/overcast. Przygotowano WYNIKI.md z planem odbioru D92 i proponowanymi wpisami.
- Następny krok: `Copy-Item 'artifacts/codex-b781-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b781-s25' -Recurse -Force`, następnie sprawdzić SHA-256 dowodów.

- Krok 8. Raport i dowody opublikowano w centralnym katalogu `artifacts/codex-b781-s25`. SHA-256 zgodny dla 106 plików. Świeży visual QA i nagrania Win64 czekają na odbiór lidera. Kafle 0.
- Następny krok lidera po publikacji #12: `git log --oneline f35393953..codex-b781-s25`, następnie integracja i kontrola z WYNIKI.md.

## codex-b783-s25

- Krok 1. Sprawdzono HANDOVER, raporty i parser D69. B-783 jest otwarty. Na wejściach E3 kontrola i warianty z 1 i 9 kopiami dały kody 0 oraz 5126/5127/5135 klatek i 4/5/13 czystych przekroczeń.
- Następny krok `rg -n 'FRAME_FIELDS|read_frames|report_error' tools/pcperf/pacing_attribution.py` i dodanie walidacji numeru przed filtrem czasu.

- Krok 2. W obu formatach klatek dodano kontrolę numerów przed filtrem czasu i JSON diagnostyczny. Testy obejmują kopie, zmienione dane, powtórzenie poza oknem, fizyczne linie CSV oraz zgodność uproszczonego wejścia. Pełny pcperf 664/664.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Próby CLI E3 po poprawce: jedna i dziewięć kopii dają kod 2 dla klatki 97, linie 96/97. Zmieniona kopia poza oknem daje kod 2 i linie 96/5153. JSON kontroli jest bajtowo identyczny, 5126 klatek i 4/1/0 przekroczeń.
- Następny krok `magick identify artifacts/codex-b783-s25/dowody/przed.png artifacts/codex-b783-s25/dowody/po.png`, przegląd plansz oraz zapis wyników testów i raportu.

- Krok 4. GIS 77/77, perf 285/285, audio 615/615 (jedno ostrzeżenie testu Welch), atrybucja 240/240 w ponownej próbie. Obejrzano PNG przed/po z archiwalnym High clear i overcast. Raport i dowody skopiowano do centralnego katalogu zadania, SHA-256 zgodny dla 44 plików oraz manifestu.
- Następny krok lidera po publikacji #12: git log --oneline 89454b458..codex-b783-s25 i odbiór zapisanego przejazdu oraz czterech PNG według WYNIKI.md. Kafle 0.

## codex-b786-s25

- Krok 1. Sprawdzono HANDOVER, raporty i historię Gate 3. B-786 jest otwarty. W 18 próbach CLI wymiar zerowy, ujemny, ułamkowy, zapisany jako float lub logiczny dawał PASS/0 dla obu pól. Brak lub tekst kończył się kodem 1 bez raportu.
- Następny krok: `rg -n 'eff_w|eff_h|texture_byte_errors' scripts/gate3_evidence.py` i walidacja przed sprawdzeniem progów.

- Krok 2. Dodano walidację dodatnich liczb całkowitych w eff_w i eff_h. Gate 3 230 zaliczonych, 6 pominiętych. Próby CLI po zmianie zachowują poprawne kontrole, a wszystkie 14 wadliwych pojedynczych pól daje FAIL/1 z diagnozą. Próba mieszana rozlicza 16,8 MB i oba przekroczenia innych tekstur.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -X utf8 artifacts/codex-b786-s25/plansze.py`, przegląd PNG i publikacja raportu po zamknięciu testów.

- Krok 3. GIS 77/77, perf 285/285. Porównano 54 pary SHA-256 wejść i obejrzano plansze przed/po z archiwalnym High clear i overcast. Świeże rendery czekają na lidera, kafle 0.
- Następny krok: `Get-Content artifacts/codex-b786-s25/dowody/audio.log -Tail 10`, po zakończeniu testów zweryfikować kopię raportu i dowodów w katalogu centralnym.

- Krok 4. Audio 615/615, jedno ostrzeżenie istniejącego testu Welch. WYNIKI.md i dowody skopiowane do centralnych artefaktów. SHA-256 zgodny dla 330 plików oraz manifestu.
- Następny krok lidera po publikacji #12: git log --oneline af5ae4ff7..codex-b786-s25, następnie świeży audyt Gate 3 i oględziny High clear/overcast według WYNIKI.md.

## codex-b787-s25

- Krok 1. Sprawdzono HANDOVER, raporty i historię Gate 1–2. B-787 jest otwarty. Lokalna sonda wykazała, że dopisanie pola zmienia wynik obu czasów z INCOMPLETE (2/3) na PASS (3/3).
- Następny krok: po dodaniu walidacji uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_gate12_telemetry.py`.

- Krok 2. Wspólna ścieżka odczytu sprawdza szerokość każdego rekordu przed analizą i haszowaniem. Dodano regresje dla obu kierunków odchylenia w prostej, łuku i postoju oraz zapis w ADR 0195.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda przed/po użyła 17 par identycznych CSV. W próbie 2001 warianty 16/15 i 14/15 kończą się FAIL csv_width i 2/3 INCOMPLETE. Poprawna kopia nadal daje 2/3, a odrębne ślady 3/3 PASS. Obejrzano obie plansze z archiwalnymi High clear i overcast.
- Następny krok: `Get-Content artifacts/codex-b787-s25/dowody/gate12-gis.log, artifacts/codex-b787-s25/dowody/perf.log, artifacts/codex-b787-s25/dowody/audio.log -Tail 10`, następnie publikacja raportu i dowodów.

- Krok 4. Gate 1–2 156/156, GIS 77/77, perf 285/285, audio 615/615 (jedno ostrzeżenie Welch). Dane fizyki 13 poprawnych przebiegów identyczne przed i po. Raport i dowody zapisano w obu katalogach artefaktów i zweryfikowano SHA-256.
- Następny krok lidera po publikacji #12: `git log --oneline 1eaeea197..codex-b787-s25`, potem sonda CLI i oględziny DrivingLab High clear/overcast według WYNIKI.md. Kafle 0.

## codex-b789-s25

- Krok 1. Sprawdzono HANDOVER, raporty i historię parsera. B-789 otwarty. Lokalna sonda potwierdziła kody 0 dla 3/0 i 0/0 oraz 1 dla 0/3.
- Następny krok po wdrożeniu parsera: `pwsh -NoProfile -File artifacts/codex-b789-s25/proba.ps1 po`.

- Krok 2. Parser DIAG odrzuca powtórzone pole thermal przed nadpisaniem i raportuje fizyczny wiersz. Dodano trzy regresje CLI.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b789-s25/proba.ps1 po`, następnie testy perf z tools/perf oraz GIS i audio z katalogu worktree.

- Krok 3. Sonda 8/8. Duplikaty 3/0, 0/3 i 0/0 dają kod 2, pięć kontroli zachowuje identyczny stdout i stderr. Perf 288/288. Obejrzano PNG CLI przed/po i archiwalne kadry High clear/overcast.
- Następny krok: `Get-Content artifacts/codex-b789-s25/dowody/pytest-gis.log, artifacts/codex-b789-s25/dowody/pytest-audio.log -Tail 10`, po zakończeniu opublikować WYNIKI.md z dowodami.

- Krok 4. GIS 77/77, audio 615/615 z jednym ostrzeżeniem Welch. Raport i dowody opublikowano w obu katalogach artefaktów. SHA-256 zgodny dla 61 plików. Unity i regeneracja kafli: 0.
- Następny krok lidera po publikacji #12: `git log --oneline 125ed79cf..codex-b789-s25`, a po integracji `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b789-s25/proba.ps1 po`. Odbiór logcat i planowe ujęcia High opisano w WYNIKI.md.

## codex-b791-s25

- Krok 1. HANDOVER, raporty i historia kodu potwierdzają otwarte B-791. Powtórzono sondę rundy 190 na tej samej próbce. Próg 100 ms daje FAIL/1, 125 ms daje PASS/0, a 1e309 błędnie daje PASS/0.
- Następny krok po wdrożeniu i dodaniu regresji: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py -k frame_threshold`.

- Krok 2. Dodano walidację progów obu metryk w wybranej klasie i 20 regresji CLI. Przebieg celowany 20/20.
- Następny krok: `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/pcperf/tests`, następnie testy GIS, perf i audio oraz ponowna sonda rundy 190.

- Krok 3. Sonda przed/po potwierdza PASS/0 → kod 2 dla 1e309. Raporty dla 100 i 125 ms są identyczne bajtowo. PCPerf 689/689, wymagane GIS 77/77, tools/perf 288/288. Obejrzano PNG CLI przed/po i archiwum High clear/overcast. Starsze oryginalne ślady playera odrzucono wcześniej w walidacji wejścia.
- Następny krok: `Get-Content artifacts/codex-b791-s25/dowody/pytest-audio.log -Tail 12`, potem opublikować WYNIKI.md w obu katalogach artefaktów.

- Krok 4. Audio 624/624 z jednym ostrzeżeniem Welch. Raport i dowody opublikowano w obu katalogach artefaktów. SHA-256 zweryfikowano dla 61 plików. Unity i regeneracja kafli: 0.
- Następny krok lidera po publikacji #12: git log --oneline 09c7933ba..codex-b791-s25, po integracji pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b791-s25/proba.ps1 -RunDir '<zapis Win64 High60 #12>' -OutDir artifacts/b791-odbior-12.

## codex-b793-s25

- Krok 1. HANDOVER, raporty i kod potwierdzają otwarte B-793. W sondzie wyjściowej oba błędne przypięcia dają kod 0. Podstawienie sąsiedniego NMT zmniejsza indeks z 275 do 274 wpisów.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b793-s25/proba.py artifacts/codex-b793-s25/dowody/po po`.

- Krok 2. Walidator porównuje produkt i region źródła z kluczem datasets i kaflem kolejki. Dodano regresje dla obu błędnych przypięć, przy braku indeksu i z wcześniejszym plikiem.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/licenses/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda D67 zaliczona w 6 wariantach. Oba uszkodzenia dają kod 1, przy poprawnych danych indeks zachowuje 275 wpisów i SHA-256. Obejrzano PNG przed/po i archiwalne kadry High clear oraz overcast.
- Następny krok: `Get-Content artifacts/codex-b793-s25/dowody/pytest-licenses-gis.log, artifacts/codex-b793-s25/dowody/pytest-perf.log, artifacts/codex-b793-s25/dowody/pytest-audio.log -Tail 10`, po zakończeniu opublikować WYNIKI.md.

- Krok 4. Licencje 96/96, GIS 77/77, perf 288/288, audio 624/624 z jednym ostrzeżeniem Welch. Raport i dowody są w obu katalogach artefaktów. Zweryfikowano SHA-256 62 plików. Unity i regeneracja kafli: 0.
- Następny krok lidera po publikacji #12: git log --oneline e28111930..codex-b793-s25, następnie sonda po i kontrola sekcji GUGiK w playerze Win64 według WYNIKI.md.

## codex-b795-s25

- Krok 1. Raport rundy 192, HANDOVER i kod potwierdzają otwarte B-795. Sonda przed zmianą potwierdza kod 0 przy restarcie 1000 ms przed `driving_ready`.
- Następny krok po wdrożeniu. `& artifacts/codex-b795-s25/proba.ps1 po`

- Krok 2. Analizator porównuje odstępy po stronie FILETIME i stosuje rozdzielczość CSV opisaną w ADR 0266. Sonda po zmianie potwierdza 8 wariantów i identyczny stdout w każdym.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests`

- Krok 3. Zaliczone pcperf 696, GIS 77, perf 288 i audio 624 (jedno ostrzeżenie Welch). Wygenerowano PNG obu wyników sondy oraz kopię planszy archiwalnej High clear/overcast.
- Następny krok. Obejrzeć PNG i zapisać raport, następnie `git diff --check HEAD~3`.

- Krok 4. Obejrzano PNG przed/po i archiwalną planszę High. WYNIKI.md i dowody są w obu katalogach artefaktów. Unity i regeneracja kafli: 0.
- Następny krok lidera po publikacji #12. `git show 0cd3266f7`, potem próba Win64 według WYNIKI.md i ADR 0266.

## codex-b797-s25

- Krok 1. Raporty, HANDOVER i kod potwierdzają otwarte B-797. Na kopii 100 WAV zamiana, wspólny indeks i obcy blok dały kod 0 oraz po 3 zmienione pliki. Błędny blok wskazujący selekcję dał kod 1 z brakiem klucza. Ponowienie po obcym bloku dało duplikat.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b797-s25/proba.py','artifacts/codex-b797-s25/dowody/po','po')`.

- Krok 2. Selekcja według kluczy i walidacja całkowitej pary z PACK odbywają się pod blokadą. Dodano 8 przypadków regresji oraz wpis ADR 0328.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests','tests/audio')`.

- Krok 3. Sonda przed/po potwierdza cztery odmowy z diagnostyką i 106/106 identycznych SHA. Cztery ponowienia oraz kontrola mają 100/100 adresów i SHA WAV. Obejrzano PNG. GIS 77/77, tools/perf 288/288.
- Następny krok: `Get-Content artifacts/codex-b797-s25/dowody/pytest-audio.log -Tail 10`, po zakończeniu pełnych testów audio.

- Krok 4. Pełne audio ujawniło, że naprawa powinna usuwać również nieoczekiwany indeks z wybranej partii. Selekcja czyta teraz blok z klucza. Dodano regresję dla obcego klucza ze sfałszowanym polem block.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests','tests/audio')`, następnie opublikować raport.

- Krok 5. Pełne audio 664/664 po korekcie, jedno ostrzeżenie Welch. Zweryfikowano SHA kopii 12 artefaktów w katalogu centralnym. Unity, import i odświeżanie kafli: 0.
- Następny krok lidera po publikacji #12: `git log --oneline 079ebc34f..codex-b797-s25`, po integracji użyć `pwsh scripts/record-drive.ps1 -Exe '<Kamion.exe po integracji>'` i sprawdzić B15#3 oraz B15#4 w logu i odsłuchu.

## codex-b799-s25

- Krok 1. Raporty rundy 194, HANDOVER i kod potwierdzają otwarte B-799. Próba przed zmianą dała kod 0 w sześciu przypadkach powtórzeń; wszystkie wydały liczniki D69, zależne od ostatniego wpisu.
- Następny krok po wdrożeniu. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tools/pcperf/tests/test_pacing_attribution.py`

- Krok 2. Parser zachowuje powtórzenia zdekodowanych nazw w każdym obiekcie. Sprawdza tylko `recording` i `recording.windowStartRealtime_s`. Dodano osiem przypadków regresji oraz dopisek w ADR 0333.
- Następny krok. `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r194-s25/proba.ps1 -OutputDir artifacts/codex-b799-s25/dowody/po`

- Krok 3. W próbie CLI wszystkie sześć powtórzeń dało kod 2 i samą diagnozę; dwie kontrole zachowały po 14 klatek i podziały 13/0 oraz 0/13. Sprawdzono zgodność SHA wejść CSV oraz obejrzano plansze wyników i archiwum High.
- Następny krok. `Get-Content artifacts/codex-b799-s25/dowody/pytest*.log -Tail 10`

- Krok 4. GIS i pcperf 781/781 przez wgpy.cmd, tools/perf 288/288 z katalogu narzędzia. Osobna próba frametimes.csv bez run.json dała kod 0, dwie klatki i jedno czyste przycięcie.
- Następny krok po zakończeniu testów audio. `Get-Content artifacts/codex-b799-s25/dowody/pytest-audio.log -Tail 10`

- Krok 5. Audio 664/664, jedno ostrzeżenie Welch. Zweryfikowano SHA kopii 112 plików dowodowych w katalogu centralnym. Świeże kadry High i przejazd Win64 mają status UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12. `git show 6ab94eae3`, następnie użyć istniejącego lub planowo nagranego przejazdu Win64 High zgodnie z WYNIKI.md.

## codex-backlog-r196-s25

- Krok 1. Przeczytano reguły, rundę 195, aktualny wpis HANDOVER i ADR 0240/0266. Wstępny przegląd poprzednich rund wskazuje nową hipotezę dotyczącą skali węzła w audycie cienkich cieni.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-backlog-r196-s25/proba.py artifacts/codex-backlog-r196-s25/dowody`.

- Krok 2. B-528 obejmuje transformacje w preflight, więc pominięto tę hipotezę. Na kopii biblioteki potwierdzono odrębny błąd audytu cieni. NaN i oba znaki nieskończoności w pozycji używanego wierzchołka dają kod 1 i traceback. Przy ponowieniu 3/3 stare raporty nadal mają status measured.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/rendering/test_thin_shadow_audit.py`.

- Krok 3. GIS i audyt cieni 162/162 przez wgpy.cmd. Obejrzano planszę sondy oraz archiwalne before/after High clear i overcast kamery route-putry-approach. Deduplikacja objęła 1263 raporty, w tym 186/186 rund 10–195.
- Następny krok. `Get-Content artifacts/codex-backlog-r196-s25/WYNIKI.md`, następnie opublikować raport i zweryfikować kopie dowodów.

- Krok 4. Opublikowano WYNIKI.md z B-801, kryteriami odbioru i TOP-20 rundy 196. Zweryfikowano SHA-256 kopii raportu i dowodów. Kafle do odświeżenia 0. Świeże kadry #12 mają status UNVERIFIED.
- Następny krok lidera po publikacji #12. `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r196-s25/WYNIKI.md'` i zlecić B-801 w osobnym worktree.

## codex-b801-s25

- Krok 1. Przeczytano zasady, raport rundy 196 i ADR 0240/0174. HANDOVER, raporty i kod wskazują otwarte B-801. Sonda przed zmianą potwierdziła 6/6 kodów 1 z tracebackiem i 3/3 zachowane stare raporty `measured`.
- Następny krok po wdrożeniu. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/rendering/test_thin_shadow_audit.py`.

- Krok 2. Walidacja sprawdza `POSITION` użyte przez trójkąty po rozwiązaniu indeksów i danych sparse. Dodano regresje dla obu trybów CLI, świeżego i starego JSON, z poprawnym prototypem na początku, oraz pozycję nieużywaną.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/rendering/test_thin_shadow_audit.py`.

- Krok 3. Sonda GLB po poprawce daje 6/6 kodów 2 i 6/6 aktualnych JSON `no_measurement`, bez tracebacków. Cztery wymagane pliki GIS i testy audytu zakończone wynikiem 175/175.
- Następny krok. `Get-Content artifacts/codex-b801-s25/dowody/przed.log,artifacts/codex-b801-s25/dowody/po.log` i porównać przebiegi na planszy PNG.

- Krok 4. Powtórzono sondę bez `--check` (6/6 kod 2), sprawdzono diagnostykę w 12 próbach i zgodność wyników kontroli oraz SHA-256 źródła. Obejrzano planszę B-801 i archiwum High clear/overcast. Testy tools/perf 288/288.
- Następny krok. `Get-Content artifacts/codex-b801-s25/dowody/pytest-audio.log -Tail 10` i opublikować WYNIKI.md w obu katalogach artefaktów.

- Krok 5. Audio przez skrypt rundy 16: 640/640, jedno ostrzeżenie Welch. WYNIKI.md i dowody skopiowano do katalogu centralnego. SHA-256 zgodny dla 75 plików. Świeże kadry High i wynik #12 pozostają UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12. `git log --oneline 1fd295a7e^..codex-b801-s25`; wykonać kontrolę z WYNIKI.md na istniejącej scenie WorldC.

## codex-b802-s25

- Krok 1. Przeczytano zasady, raport rundy 197 i ADR 0232. HANDOVER, raporty i kod wskazują otwarte B-802. Git wykazuje 16 nagrań, a lista rozszerzeń audytu pomija FLAC.
- Następny krok po wdrożeniu. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/licenses/tests`.

- Krok 2. Dopisano FLAC do kategorii audio i opisu audytu. Dodano regresję dla obu wielkości rozszerzenia, wpisu z samą nazwą, wykluczenia katalogu generowanego i statusu bez wpisu.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B -m pytest -q tools/licenses/tests`.

- Krok 3. Zaliczone testy licencji 98/98, GIS 77/77, tools/perf 288/288, audio 640/640 przez skrypt rundy 16. Audio zgłosiło jedno ostrzeżenie Welch.
- Następny krok. `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -X utf8 -B artifacts/codex-b802-s25/proba.py HEAD~2`.

- Krok 4. Porównano audyt z 7ca8dfda5 na tym samym inwentarzu. FLAC 0/16 → 16/16, audio 237 → 253, zasoby 4581 → 4597. Przy pełnym rejestrze 16 potwierdzonych, przy kopii bez wzorców 16 unverified. Obejrzano planszę i archiwum High w obu pogodach.
- Następny krok lidera po publikacji #12. `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b802-s25/WYNIKI.md'` i przejrzeć commit efbe9dfcf. Raport i dowody skopiowano oraz porównano SHA-256. Kafle do odświeżenia 0.

## codex-b803-s25

- Krok 1. Przeczytano zasady, raport rundy 198 i ADR 0230. Historia, HANDOVER i raporty wskazują otwarte B-803. Generator pomija brak pliku dostępności przed sprawdzeniem metadanych produktu.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r198-s25/proba.py' artifacts/codex-b803-s25/dowody/przed`.

- Krok 2. Sonda rundy 198 na kopii 36 tabel i 610 manifestów odtworzyła kod 0 oraz spadek 275 → 273. Generator offline nadaje identyfikatory `wave-offline-{product}-{tile}`, zapisywane jako `source_manifest` w metadanych produktów.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/licenses/tests/test_stage_sources.py`.

- Krok 3. Generator sprawdza metadane NMT i ORTO przy braku pliku dostępności. Regresje obejmują każde przypięcie osobno, zachowanie starego indeksu, świeże uruchomienie, kafel z cache i nieprzypięty manifest.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/licenses/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Porównano CLI na kopiach wejścia. Kod 0/273 → 1/275 przy starym indeksie i 0/273 → 1/bez pliku przy pierwszym uruchomieniu. Pełne wejście zachowało 275 wpisów i 46 pozycji bez dostępności. Licencje 102/102, perf 288/288, obejrzano planszę i archiwum High.
- Następny krok. `Get-Content artifacts/codex-b803-s25/dowody/pytest-gis.log,artifacts/codex-b803-s25/dowody/pytest-audio.log -Tail 10` po zakończeniu bieżących procesów i skopiować raport z dowodami.

- Krok 5. GIS 77/77, audio 640/640 z jednym ostrzeżeniem Welch. Raport i dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 28 plików i cele odsyłaczy raportu. Świeże kadry High i wynik w playerze #12 mają status UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12. `git show 9b7bf8451` oraz `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b803-s25/WYNIKI.md'`.

## codex-b804-s25

- Krok 1. Przeczytano zasady, raport rundy 199 i ADR 0066. Historia `tools/refs/open_sources.py`, HANDOVER i raporty potwierdzają otwarte B-804. Geosearch używa `pageid`, a kategorie nadal zapisują skrócony klucz z tytułu.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b804-s25/proba.py przed`.

- Krok 2. Sonda lokalna odtworzyła 2 rekordy w kontroli i 1 w każdej kolejności tytułów z kolizją. Zamiana kolejności zmienia zachowanego autora z 101 na 102.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/refs/test_open_sources.py`.

- Krok 3. Kategorie i geosearch używają klucza `cm<pageid>`, a brak identyfikatora obsługuje skrót pełnego tytułu. Przejście ze starszego klucza zachowuje zgodny plik i ujęcia. Testy `test_open_sources.py` przeszły 54/54.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/refs tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Sonda przed/po dała 1/2 → 2/2 w obu kolejnościach. Sprawdzono URL, autorów i SHA-256, obejrzano planszę. Testy: GIS i refs 145/145, perf 288/288, audio 640/640 z jednym ostrzeżeniem Welch. Odbiór Unity poza zakresem B-804, kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12. `git show 1f1f7fc34` oraz `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b804-s25/WYNIKI.md'`. Raport i dowody skopiowano do centralnych artefaktów i sprawdzono ich SHA-256.

## codex-b806-s25 · B-806
- Rozpoznanie: ADR 0111, HANDOVER, raport rundy 200 i historia `sbs_report.py` potwierdzają lukę. Raport sprawdza kompletność atrybucji bez porównania SHA migawki i zdjęć.
- Następny krok: `git diff -- tools/refs/sbs_report.py tools/refs/sbs_report_template.html tests/gis/test_sbs_report.py` po dodaniu walidacji publikacji.
- Implementacja: raport porównuje SHA migawki capture i obu zdjęć pary. Blokada usuwa wcześniejszy PNG i ukrywa błędny podpis. Dodano regresje macierzy czterech stanów oraz diagnostyki C.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -m pytest -q tests/gis/test_sbs_report.py tests/gis/test_sbs_gate3.py tests/gis/test_sbs_pairs.py tests/gis/test_sbs_photometry.py tests/refs tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Pierwszy pełny przebieg: 328 zaliczonych, 6 porażek w nowej asercji obejmującej rekord C bez planszy. Poprawiono zakres asercji. Powtórka SBS: 72 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b806-s25/proba.py C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r200-s25/dowody/sbs` równolegle z ponownym pełnym pytest.
- Odbiór offline PASS. Pytest: 334/334 w 89,52 s. CLI: kontrola 8/8, zamiana i zmiana autora 0/8, pojedyncza para 7/8, ponowny eksport po zamianie 0/8. Obejrzano PNG High clear i overcast. WYNIKI i dowody skopiowane centralnie oraz sprawdzone przez SHA-256.
- Następny krok dla lidera po publikacji #12: `git log --oneline d608164f6..codex-b806-s25` i odbiór SBS według `artifacts/codex-b806-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b808-s25 · B-808

- Krok 1. Przeczytano zasady, raport rundy 201 i ADR 0328. Kod, HANDOVER i centralne raporty potwierdzają otwarte B-808. Generator wciąż oblicza wzmocnienie przy wyniku zastępczym −99 LUFS.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','artifacts/codex-b808-s25/proba.py','przed')`.

- Krok 2. Sonda przed poprawką odtworzyła błąd w pełnej publikacji i `--only`. Dwa niemierzalne klipy zyskały +83 dB i osiągnęły −5,75 LUFS. Partia mieszana również zwróciła 0 i zmieniła bank. Cisza zwróciła 1 bez zmian.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tests/audio/test_gps_process_pack.py')`.

- Krok 3. Dodano pomiar po cięciu i przed normalizacją oraz diagnostykę z kluczem, ścieżką i progiem. Błąd korzysta z istniejącej blokady publikacji po błędzie etapu. Dodano testy regresji dla partii cichej i mieszanej w obu trybach.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-X','utf8','-B','-m','pytest','-q','tools/audio/tests','tests/audio','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')`.

- Krok 4. Sonda po poprawce potwierdziła kod 1 i 0 zmian SHA-256 dla partii poniżej bramki, mieszanej oraz ciszy w obu trybach. Kontrola i ponowienie zapisały dwa klipy po −16,00 LUFS w banku 100 wpisów. Obejrzano planszę PNG i archiwalne kadry High clear i overcast.
- Następny krok. `Get-Content artifacts/codex-b808-s25/dowody/pytest.log -Tail 12` po zakończeniu bieżącego procesu.

- Krok 5. Audio i cztery wymagane pliki GIS 749/749 z jednym ostrzeżeniem Welch, perf 288/288. WYNIKI i dowody skopiowano centralnie. Zweryfikowano SHA-256 kopii i wszystkie odsyłacze w raporcie. Unity i player #12 mają status UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12. `git log --oneline 29ac76e43..codex-b808-s25` i `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b808-s25/WYNIKI.md'`.

## codex-b811-s25 · B-811

- Krok 1. Raport rundy 202, HANDOVER i kod potwierdzają otwarte B-811: eksporter liczy usterki równolegle, a raport nie uzgadnia sum przed zwolnieniami.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b811-s25/proba.ps1 -Etap przed`.

- Krok 2. CLI przed zmianą: pięć niespójnych audytów dało PASS/0; pełne próbki uszkodzonego słupka i dodatni licznik renderera dały FAIL/1.
- Następny krok: po dodaniu bilansu uruchomić `pwsh -NoProfile -File artifacts/codex-b811-s25/proba.ps1 -Etap po`.

- Krok 3. Dodano niezależny bilans floating/sunk z całej listy oraz diagnostykę podpisanej różnicy w JSON i Markdown. Dodano regresje CLI i kontrolę limitu prezentacji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -m pytest -q tests/gate3/test_ground_coverage.py`.

- Krok 4. PASS offline: pięć fałszywych PASS/0 zmieniło się na FAIL/1, kontrole bez zmian. Test celowany 25/25; Gate 3 i budżety GIS 330 PASS, 6 SKIP. Obejrzano syntetyczne PNG High clear/overcast o identycznych SHA przed i po. Unity nieuruchomione; kafle: 0.
- Następny krok lidera po publikacji #12: `git show 26837218c; Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b811-s25/WYNIKI.md'` i odbiór na istniejącym imporcie według raportu.

## codex-b813-s25 · B-813

- Krok 1. Runda 203, HANDOVER i kod potwierdzają otwarte B-813. Ścisły pomiar sprawdza krycie maski, a kadr główny konwertuje bez kontroli krycia. ADR 0049 i wspólny walidator `scripts/png_opacity.py` wyznaczają zakres zmiany.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b813-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą odtworzyła błąd w High clear i overcast. Przy alfa 128 lub 0 kadr miał 0 kryjących pikseli, kod 0 i odpowiednio Y′ 1,001 lub 1,008. W obu katalogach raport przyjął również niezależną kontrolę.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b813-s25/proba.py po`.

- Krok 3. Wprowadzono walidację pełnego natywnego krycia kadru i maski przed konwersją każdego pliku do RGB. Dodano regresje obu pogód, trybu doraźnego, aliasów, pojedynczego piksela, 16-bit i klucza tRNS. Uzupełniono ADR 0049.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. PASS offline. Cztery niekryjące kadry High clear i overcast zmieniły kod 0 na 1, zachowując po jednej niezależnej parze w JSON i podsumowaniu. Obie kryjące kontrole zachowały wyniki. Pytest 150/150, w tym cztery pliki budżetowe GIS.
- Obejrzano obie plansze PNG. WYNIKI i dowody skopiowano centralnie, sprawdzono 92 kopie SHA-256 i 9 odsyłaczy. Świeże kadry #12 mają status UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git log --oneline 60cc78e10^..codex-b813-s25` i `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b813-s25/WYNIKI.md'`.

## codex-b815-s25 · B-815

- Krok 1. Raport rundy 204, HANDOVER, ADR 0341 i 0080 oraz historia kodu potwierdzają otwarte B-815. Pomiar i odcisk konwertują natywne I;16 bezpośrednio do RGB.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b815-s25/proba.py przed`.

- Krok 2. Próba na archiwalnych kadrach High wykazała po 2 527 200 białych pikseli po podmianie każdej pogody. Obie podmiany razem dały fałszywy duplikat, kod 2 i 0 plików. Obejrzano PNG odczytu przed poprawką.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b815-s25/proba.py po`.

- Krok 3. Odcisk RGB, metryki i podglądy korzystają ze wspólnej normalizacji do najbliższego poziomu 8-bit. Pytest pomiaru szyby: 60/60, w tym progi zaokrąglenia, obie strony A/B, powtórzenie między pogodami i natywny tRNS.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b815-s25/proba.py po`.

- Krok 4. Próba po zmianie: każde z czterech wejść dało kod 0, cztery wiersze i te same SHA-256 dziewięciu plików. High clear i overcast zachowały 0 i 38 białych pikseli. Obejrzano PNG obu pogód.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider --basetemp artifacts/codex-b815-s25/pytest-budget-tmp tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Pytest: 137/137, w tym cztery wymagane pliki GIS. Raport i oglądane PNG zapisano lokalnie i centralnie; sprawdzono 86 kopii SHA-256 i 6 odsyłaczy. Świeże kadry #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git show e1d55a153` i `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b815-s25/WYNIKI.md'`; odbiór High clear i overcast według raportu.

## codex-b817-s25 · audyt przewodów na jasnym tle

- Krok 1. Przeczytano zasady, raport rundy 205 i ADR 0022, 0351 oraz 0065. HANDOVER, raporty i historia kodu potwierdzają otwarte B-817. Maska jasnego tła jest dziś etykietowana i filtrowana niezależnie od pełnego śladu. Zapisano lokalną kopię skryptu bazowego z 1a0a50460.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py -k 'mixed_background or full_trace'`.

- Krok 2. Próba bazowa na 15 nowych przypadkach: 11 oczekiwanych porażek i 4 zaliczone kontrole. W gałęzi pionowej stare rzutowanie zwróciło 12 jasnych kroków wobec 4 kroków na osi pełnej składowej.
- Następny krok po wdrożeniu wspólnego rzutowania: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py`.

- Krok 3. Audyt etykietuje i rzutuje pełne składowe raz. Próg 100 dotyczy próbek w obrębie składowej. Zaktualizowano ADR 0022. Audyt i cztery bramki GIS: 178 zaliczonych (162,39 s).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`, następnie `Push-Location tools/perf` i pytest przez wgpy.cmd.

- Krok 4. Audio: 644 zaliczone, ostrzeżenie istniejącego testu voice_qa. Perf uruchomiony z tools/perf: 288 zaliczonych.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b817-s25/proba.py`.

- Krok 5. Na ośmiu identycznych parach wejść CLI w clear i overcast uzyskano 80/2 → 80/2, 20/0 → 36/2, 0/null → 16/2, 20/0 → 36/0. Metryki ogólne zgodne we wszystkich próbach. Obejrzano dwie plansze przed/po i archiwalną planszę High. WYNIKI.md i dowody skopiowano do centralnych artefaktów i sprawdzono SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b817-s25`, potem próba High clear i overcast na istniejącym imporcie C według `artifacts/codex-b817-s25/WYNIKI.md`.

## codex-b819-s25 · duplikaty kadrów w pomiarze żywopłotu

- Krok 1. Przeczytano zasady, raport rundy 206 i ADR 0060. HANDOVER, raporty i historia kodu potwierdzają otwarte B-819. Zachowano kopię skryptu bazowego do porównania offline.
- Następny krok po dodaniu regresji. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py`

- Krok 2. Próba bazowa pięciu regresji dała cztery oczekiwane porażki i zaliczoną kontrolę wymiarów. CLI zwraca kod 0 dla trzech rodzajów kopii i dla identycznych próbek RGB16 pod różnymi ID.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py`

- Krok 3. Wdrożono odciski pełnego kadru w natywnej rozdzielczości i z precyzją RGB16. Grupy duplikatów mają status dla każdego ID. Uzupełniono ADR 0060. Testy hedge, dark accents i wire gaps: 184 zaliczone w 131,88 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 4. Cztery bramki budżetowe GIS zaliczone, 77 testów w 79,41 s. Zapisano lokalny reproduktor używający archiwalnych wejść High z rundy 206.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`

- Krok 5. Zestaw audio przez test-audio.ps1 zaliczył 644 testy w 166,64 s, z ostrzeżeniem istniejącego przypadku voice_qa.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 6. Zestaw tools/perf zaliczył 288 testów w 22,25 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b819-s25/proba.py`

- Krok 7. Na archiwalnych PNG High clear i overcast kontrola zachowała pełne metryki. Obie kopie na każdą pogodę zmieniły kod 0 na 2 i dwa pomiary na dwa statusy duplicate_frame. Obejrzano obie plansze przed/po. Unity, import i przebudowy kafli pominięto zgodnie ze zleceniem.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b819-s25`, potem odbiór High clear i overcast według `artifacts/codex-b819-s25/WYNIKI.md`. Kafle do odświeżenia · 0.

## codex-b821-s25 · natywna alfa bramek światła i asfaltu

- Krok 1. Przeczytano zasady, raport rundy 207 i ADR 0080. Raporty, HANDOVER i historia potwierdzają otwarte B-821. `load_rgb()` nadal sprawdza alfę po konwersji Pillow, mimo że `png_opacity.py` obsługuje natywne próbki.
- Następny krok po dodaniu regresji. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_light_metrics_b658.py`

- Krok 2. Próba bazowa: 15 testów zaliczonych, 3 oczekiwane porażki. Alfa 65534 przechodzi obie bramki, a trafiony klucz RGB16 `tRNS` przechodzi kontrolę krycia.
- Następny krok po podłączeniu wspólnego dekodera. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_light_metrics_b658.py tests/gis/test_static_audit_cli.py`

- Krok 3. Podłączono `png_opacity.py` przed konwersją w `load_rgb()` i uzupełniono ADR 0080. Sześć zestawów testów światła i asfaltu zaliczyło 127 przypadków.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 4. Cztery bramki budżetowe GIS zaliczyły 77 przypadków w 67,73 s. Przygotowano sondę do odtworzenia macierzy odbioru z archiwalnych kadrów.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b821-s25/proba.py`

- Krok 5. Na dwóch archiwalnych zestawach High alfa 65534 daje teraz kody 1 i 2, zachowuje JSON światła i jedną poprawną próbkę asfaltu. Pozostałe poziomy przeszły zgodnie z kryterium. Obejrzano PNG obu pogód i sprawdzono identyczność RGB piksel po pikselu.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`

- Krok 6. `test-audio.ps1` zaliczył 644 testy w 165,55 s. Zgłoszono istniejące ostrzeżenie Welch w `test_voice_qa.py`.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 7. `tools/perf` zaliczył 288 testów w 22,17 s. WYNIKI.md zawiera macierz przed/po, dowody, propozycje wpisów i procedurę kontroli świeżych kadrów. Kafle do odświeżenia · 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b821-s25`, potem odbiór High clear i overcast na istniejącym imporcie według `artifacts/codex-b821-s25/WYNIKI.md`.

## codex-b822-s25 · B-822

- Krok 1. Runda 208, HANDOVER i ADR 0049 potwierdzają lukę. Na bazie `7d5c80f70` B-720 grupuje po parze kadr–maska, więc podmiana samego kadru przechodzi.
- Następny krok po dodaniu prób regresji. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py`

- Krok 2. Próby na dotychczasowym kodzie dały 76 zaliczonych testów i 5 oczekiwanych porażek. Cztery kopie samego kadru przechodzą mimo różnych masek. Dwie klatki różniące się dolnym bitem RGB16 zlewają się po konwersji Pillow.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py tests/gis/test_hedge_metrics.py`

- Krok 3. Bramkę oparto na sygnaturze natywnego RGB i wymiarach samej klatki w obrębie pogody. Zachowano komunikat B-720 dla identycznych par. Testy kontrastu i żywopłotu: 116 zaliczonych w 14,62 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 4. Powtórzono próbę CLI na archiwalnych renderach High i obejrzano plansze PNG. Kontrola i wspólna maska mają 2/2 w obu pogodach. Kopia RGBA z różnymi maskami zmieniła wynik z 2/2 i kodu 0 na 0/2 i kod 1 w obu pogodach.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 5. Cztery bramki budżetowe GIS zaliczyły 77 testów w 76,49 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`

- Krok 6. Wskazany `test-audio.ps1` zaliczył 644 testy w 176,42 s i zgłosił istniejące ostrzeżenie Welch w `test_voice_qa.py`.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 7. W `tools/perf` zaliczono 288 testów w 21,26 s. Kod, testy i ADR są gotowe do integracji po #12. Kafle do odświeżenia · 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b822-s25`, potem kontrola High clear i overcast zgodnie z `artifacts/codex-b822-s25/WYNIKI.md`.

## codex-b824-s25

- Krok 1. Sprawdzono HANDOVER, raporty i historię. B-824 występuje w raporcie rundy 209. Kod Gate 3 kontroluje kopie między pogodami, a poprawka B-822 dotyczy osobnego narzędzia.
- Następny krok po wdrożeniu. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_editor_renders.py`

- Krok 2. Dodano grupowanie kopii RGB w obrębie tieru i pogody, diagnostykę w JSON i Markdown, testy CLI i aktualizację ADR 0103.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`

- Krok 3. Cały zestaw Gate 3: 263 zaliczone, 6 pominiętych, 79,05 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b824-s25/porownaj.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r209-s25/dowody/gate3'`

- Krok 4. Powtórzono 5 przypadków CLI na archiwalnych renderach High i obejrzano PNG przed/po. Wynik zmienił się w 3 wariantach z kopią między kamerami. Wszystkie 10 plansz jest identycznych bajtowo z rundą 209.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

- Krok 5. Cztery bramki budżetowe GIS: 77 zaliczonych, 55,89 s.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`

- Krok 6. Wskazany skrypt audio: 644 zaliczone, 139,79 s, jedno istniejące ostrzeżenie Welch w `test_voice_qa.py`.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 7. Testy z katalogu `tools/perf`: 288 zaliczonych, 19,64 s. Zapisano WYNIKI.md, logi i PNG dla lidera. Kafle do odświeżenia · 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b824-s25`, potem odbiór High clear i overcast według `artifacts/codex-b824-s25/WYNIKI.md`.

## codex-b825-s25 · B-825

- Krok 1. Sprawdzono zasady, ADR 0273, kod, testy, HANDOVER i raporty. W bazie `844a6c74e` jest walidacja monotoniczności, brak kontroli zgodności zegara z czasem klatki. Zapisano punkt odniesienia rundy 210.
- Następny krok. Wdrożyć opcję w `scripts/stream-report.py`, potem `git diff -- scripts/stream-report.py`.

- Krok 2. Pełna bramka przyjmuje jawny limit rozbieżności, zachowuje statystyki i raportuje największą różnicę wraz z miejscem w CSV.
- Następny krok. Dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_stream_report_0273.py`.

- Krok 3. Regresje B-825 oraz dotychczasowe testy raportu streamingu: 202 zaliczone (2,92 s). Znaleziono archiwalny ślad Windows #10 z aktywnym streamingiem na High.
- Następny krok. Odtworzyć sondy z rundy 210, skalibrować limit na śladzie #10 i uruchomić cztery testy budżetowe GIS przez wgpy.cmd.

- Krok 4. GIS: 77 zaliczonych (71,72 s). Sondy rundy 210: kody 0/1/1/1. Archiwalny ślad #10 High: 14 038 par, maksimum 42,344 ms, limit próbny 50 ms (WORKING_VALUE).
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`.

- Krok 5. Skrypt audio: 644 zaliczone (168,77 s), jedno istniejące ostrzeżenie Welch. Zweryfikowano oba PNG i opisano opcję w ADR 0273.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 6. Perf: 288 zaliczonych (20,88 s). Raport, pomiar z playera #10, logi testów i obejrzane PNG przekazano w `artifacts/codex-b825-s25/`. Odbiór #12 pozostaje po publikacji, kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b825-s25`, potem przejazd C → Knyszyn na High i polecenie odbioru z `artifacts/codex-b825-s25/WYNIKI.md`.

## codex-b827-s25 · B-827

- Krok 1. Przeczytano zasady, ADR 0291, HANDOVER i raport rundy 211. Kod sprawdza p99 i liczność okna, ale nie porównuje statystyk. Obie sprzeczne próby z archiwum odtworzyły komplet i kod 0.
- Następny krok. Wdrożyć walidację dostępnych statystyk w trybie planu, potem `git diff -- scripts/d3d-summary.py`.

- Krok 2. Tryb planu sprawdza typ, skończoność, powielenie i kolejność statystyk czasu klatki przed zaliczeniem próby. Kontrakt zapisano w ADR 0291.
- Następny krok. Dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_d3d_summary.py`.

- Krok 3. Regresje sprawdzają oba przypadki z rundy 211, pola opcjonalne, równość, błędne wartości i klucze, zapasową próbę oraz tryb archiwalny. Testy D3D: 292 zaliczone (9,60 s).
- Następny krok. Uruchomić bramki GIS: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Archiwalne próby High/60: obie sprzeczności dają 1/1 + 0/1 i kod 2. Kontrola, obie równości, zapasowa próba i odczyt bez planu dają kod 0. GIS: 77 zaliczonych (58,45 s).
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1'`.

- Krok 5. Skrypt testowy audio: 644 zaliczone (156,35 s), ostrzeżenie Welch przy krótkim sygnale.
- Następny krok. `Push-Location tools/perf`, `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`, `Pop-Location`.

- Krok 6. Testy z katalogu `tools/perf`: 288 zaliczonych (21,45 s).
- Następny krok. Sporządzić i obejrzeć plansze z logów, zapisać `artifacts/codex-b827-s25/WYNIKI.md`, potem `git diff --check`.

- Krok 7. Obejrzano PNG przed/po i skopiowano raport z dowodami do centralnego katalogu `artifacts/codex-b827-s25/`. Unity i przebudowy kafli: 0. W raporcie są proponowane wpisy backlogu i odbioru #12.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b827-s25`, potem `pwsh scripts/d3d-ab.ps1 -Exe <player-12> -Repo <checkout-integracyjny> -Out <nowy-katalog> -Reps 1 -QuitCycles 0`.

## codex-b829-s25 · B-829

- Krok 1. Przeczytano zasady, ADR 0266, HANDOVER i raport rundy 212. B-829 nadal otwarte w kodzie. Na próbce 5666 klatek odtworzono `max=1e309` jako PASS/0 i `max=null` jako wyjątek z kodem 1.
- Następny krok. Współdzielić walidację pól liczbowych w `tools/pcperf/pc_metrics.py`, potem `git diff -- tools/pcperf/pc_metrics.py`.

- Krok 2. `checks[].max` dzieli walidację z `threshold_ms`. Powtórka sondy na tych samych danych dała FAIL/1 dla 0, PASS/0 dla 1 oraz kod 2 dla `1e309` i `null`.
- Następny krok. Dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests`.

- Krok 3. PCPerf: 724 zaliczone (82,52 s), w tym 20 regresji B-829. Sprawdzono także drugą metrykę, brak klasy, ochronę istniejących raportów, brak nowych plików, B-791 i tolerancję FPS.
- Następny krok. `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Cztery bramki budżetowe GIS: 77 zaliczonych (76,70 s).
- Następny krok. `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 5. Skrypt testowy audio: 644 zaliczone (209,45 s), jedno ostrzeżenie Welch przy krótkiej próbce.
- Następny krok. `Push-Location tools/perf`, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests` i `Pop-Location`.

- Krok 6. `tools/perf`: 288 zaliczonych (27,42 s), testy uruchomiono z katalogu narzędzia.
- Następny krok. Porównać SHA-256 poprawnych raportów poleceniem `Get-FileHash -Path artifacts/codex-b829-s25/dowody/*/maks-*/pc-report.*` i przygotować PNG oraz WYNIKI.md.

- Krok 7. Obejrzano PNG przed/po i archiwalne High clear/overcast. Poprawne raporty są identyczne bajtowo. WYNIKI.md i dowody przekazano w centralnym katalogu `artifacts/codex-b829-s25/`. Unity, player i kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b829-s25`, potem uruchomić `proba.ps1 -RunDir <zapis Win64 High/60 z #12> -OutDir artifacts/b829-odbior-12` według WYNIKI.md.

## codex-b831-s25 · B-831

- Krok 1. Przeczytano zasady, raport rundy 213, HANDOVER i ADR Gate 3. W kodzie jest B-600, ale nadal brak walidacji statystyk B-831. Eksporter używa formatu `0.###`.
- Następny krok. Zmienić `check_texel` i diagnostykę w `scripts/gate3_evidence.py`, potem `git diff --check`.

- Krok 2. Walidator odrzuca wadliwe statystyki przy materiale i podaje przyczynę w JSON oraz Markdown. Granica błędu średniej to jeden krok eksportu (0,001 teksela/m), a pasmo średniej ma osobny licznik.
- Następny krok. Dodać regresje CLI w `tests/gate3/test_texel_density.py` i uruchomić `wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`.

- Krok 3. Dodano regresje CLI. Powtórka pięciu wejść z rundy 213 potwierdziła 9/10 PASS i kod 1 dla obu sprzeczności oraz `1e309`. W obu wersjach wszystkie wejścia i plansze mają zgodne SHA-256.
- Następny krok. Obejrzeć `artifacts/codex-b831-s25/dowody/{przed,po,archiwum-high}.png` i zebrać logi pytest.

- Krok 4. Gate 3: 277 zaliczonych, 6 pominiętych. Cztery bramki GIS: 77 zaliczonych. `tools/perf`: 288 zaliczonych. Obejrzano trzy PNG, w tym archiwalną parę pogód DrivingLab.
- Następny krok. Sprawdzić `Get-Content -Tail 10 artifacts/codex-b831-s25/dowody/pytest-audio.log` po zakończeniu pytest i zapisać `WYNIKI.md`.

- Krok 5. Audio: 654 zaliczone i jedno ostrzeżenie Welch. WYNIKI.md oraz dowody skopiowano do centralnych artefaktów `codex-b831-s25`. Odbiór offline zaliczony. Unity i kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b831-s25`, potem kontrola `& ./scripts/gate3-evidence.ps1 -Region bialystok-industrial-c -Tiers High -Lightings clear,overcast -SkipReport -OutDir artifacts/b831-odbior-12` według WYNIKI.md.

## codex-b833-s25

- Krok 1. Przeczytano zasady, raport rundy 214 oraz ADR 0137 i 0142. Sprawdzono HANDOVER, raporty i historię audytu. B-603 i B-721 są w bazie, a B-833 nadal występuje w `clip_audit.py`.
- Następny krok. Zmienić `tools/audio/clip_audit.py`, uruchomić `git diff --check` i dodać regresje deklaracji manifestu.

- Krok 2. Audyt sprawdza typ i skończoność deklaracji, zachowuje pomiary WAV i zapisuje lokalizację błędu w stderr oraz CSV.
- Następny krok. Dodać regresje w `tools/audio/tests/test_clip_audit.py`, potem uruchomić `test-audio.ps1`.

- Krok 3. Dodano 26 wariantów regresji CLI. Pełny pakiet audio: 680 zaliczonych, jedno ostrzeżenie Welch w teście GPS.
- Następny krok. Uruchomić `wgpy.cmd -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, a potem testy z `tools/perf`.

- Krok 4. Cztery bramki budżetowe GIS: 77 zaliczonych. Uruchomione z `tools/perf`: 288 zaliczonych.
- Następny krok. Odtworzyć sondy przed i po przez `test-audio.ps1` i porównać CSV, stderr, kody oraz PNG.

- Krok 5. Sondy przed i po potwierdziły 2/2 wiersze po każdym błędzie deklaracji i zgodność pomiarów WAV. Bank repo: 398 wierszy, 89/89 wpisów, kod 0 i identyczny CSV. Obejrzano trzy PNG. Raport i dowody skopiowano do centralnych artefaktów.
- Następny krok lidera po publikacji #12. `git diff 1851f6518..codex-b833-s25 -- tools/audio`, potem audyt i odsłuch według `artifacts/codex-b833-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b836-s25

- Krok 1. Przeczytano zasady, raport rundy 215 i ADR 0262 oraz powiązane ADR-y. HANDOVER i wcześniejsze raporty nie zawierają wdrożenia B-836. Eksporter odczytuje graf przez json.loads, które zachowuje ostatnią wartość powtórzonego pola.
- Następny krok. Dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py -k duplicate_start_boundary`.

- Krok 2. Dziewięć regresji potwierdziło brak odrzucenia przed poprawką (dwa porządki sprzecznych wartości i powtórzenie true w trzech trybach).
- Następny krok. Poprawić odczyt wybranego węzła w scripts/export-region-catalog.py, powtórzyć regresje.

- Krok 3. Eksporter zachowuje informację o powtórzeniu pola do momentu wyboru węzła. 348 testów GIS (łącznie z czterema bramkami budżetowymi) zaliczonych, kontrola śledzonego katalogu zwróciła 0.
- Następny krok. Uruchomić skrypt artifacts/codex-backlog-r16-s25/test-audio.ps1 oraz pytest z tools/perf, potem zebrać pomiary CLI na kopii katalogu.

- Krok 4. Audio: 680 zaliczonych (jedno ostrzeżenie Welch w teście GPS). Tools/perf: 288 zaliczonych.
- Następny krok. Uruchomić `wgpy.cmd -X utf8 -B artifacts/codex-b836-s25/proba.py` na kopiach 81 wpisów i obejrzeć PNG z wynikami.

- Krok 5. Na kopii 81 wpisów wykonano 24 wywołania CLI. Wszystkie 9 odrzuconych prób po poprawce zachowało SHA-256. Poprawne wejście zachowało 90 m dla Knyszyna-W. Obejrzano PNG pomiarów i archiwalną parę High. Raport i dowody skopiowano do centralnych artefaktów.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b836-s25`, potem odbiór na istniejącym imporcie według artifacts/codex-b836-s25/WYNIKI.md. Kafle do odświeżenia: 0.

## codex-b839-s25

- Krok 1. Przeczytano zasady, raport rundy 216, ADR 0103 i raport B-453. HANDOVER i raporty nie wykazują wdrożenia B-839. `Height.z` ogranicza indeks komórki, a wagi poza siatką nadal ekstrapolują.
- Następny krok. Dodać regresje i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py`.

- Krok 2. Baseline pytest: 12 prób z punktem poza siatką wróciło z kodem 0; pozostałe 17 testów, w tym 4 krawędzie i 4 narożniki, zaliczone.
- Następny krok. Dodać kontrolę w `ground` i powtórzyć `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py`.

- Krok 3. Eksporter sprawdza każdą próbkę wysokości na domkniętej siatce odmierzanej od północno-zachodniej próbki. 106/106 testów, w tym cztery zestawy budżetowe, zaliczone. Kontrakt `Height` bez zmian.
- Następny krok. Porównać eksporty poleceniem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b839-s25/proba.py` i uruchomić testy audytu mapy.

- Krok 4. Próba na kopii regionu: 18 wywołań CLI, zgodne SHA-256 obu poprawnych eksportów i 30 kamer. Wszystkie 8 prób spoza siatki po poprawce daje kod 2 i zachowuje stan plików. Audyt kamer: 30/30.
- Następny krok. Uruchomić `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, pytest z `tools/perf` i obejrzeć plansze dowodowe.

- Krok 5. Audio 680/680 (ostrzeżenie Welch w teście GPS), tools/perf 288/288. Obejrzano obie plansze PNG przed/po i archiwalną parę High clear/overcast. Raport, pomiary, logi i PNG skopiowano do centralnych artefaktów i sprawdzono SHA-256 kopii. Unity i generowanie kafli: 0 uruchomień.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b839-s25`, potem sprawdzić eksporty na docelowym R16 i High clear/overcast zgodnie z `artifacts/codex-b839-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b841-s25

- Krok 1. Przeczytano zasady, raport rundy 217 oraz dowody B-422 i B-524. Raporty, HANDOVER i kod wskazują, że B-841 pozostaje otwarte. Plansza dekoduje pierwszy zrzut bez obsługi błędu, przed kontrolą ekspozycji.
- Następny krok. Dodać regresję CLI i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_frame_exposure.py`.

- Krok 2. Baseline: 15 testów zaliczonych, 8 nowych prób wykazało problem. Pierwszy uszkodzony zrzut daje traceback, drugi daje FAIL bez jawnego ID kamery.
- Następny krok. Poprawić ścieżkę podglądu telefonu i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider --basetemp artifacts/codex-b841-s25/po tests/gate3/test_frame_exposure.py`.

- Krok 3. Plansza oznacza nieczytelny użyty zrzut, a JSON i Markdown przypisują błędy odczytu do ID kamer oraz względnych ścieżek. Gate 3: 285 zaliczonych, 6 warunkowo pominiętych, w tym 8 nowych zaliczonych prób.
- Następny krok. Uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, a następnie audio, perf i zebranie plansz.

- Krok 4. Budżety GIS 77/77. Na archiwalnym komplecie High z syntetycznym audytem i zrzutami skrócenie 338 → 43 B przed poprawką zachowało stary PASS i 0/3 zmian SHA-256. Po poprawce uzyskano FAIL/1 bez tracebacku i 3/3 zmian. Obejrzano PNG, porównanie obu miniatur dało 0 różnych pikseli.
- Następny krok. Sprawdzić `Get-Content artifacts/codex-b841-s25/pytest-audio.log, artifacts/codex-b841-s25/pytest-perf.log -Tail 10` po zakończeniu testów, zapisać WYNIKI.md i skopiować dowody do centralnych artefaktów.

- Krok 5. Audio 680/680 (ostrzeżenie Welch w teście GPS), tools/perf 288/288. WYNIKI.md, PNG przed i po, pomiary oraz logi są w lokalnych i centralnych artefaktach. Unity, player, import i generatory świata: 0 uruchomień.
- Następny krok lidera po publikacji #12. `git merge --no-ff codex-b841-s25`, z kontrolą High clear/overcast przed i po według `artifacts/codex-b841-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b843-s25 · integralność PNG w audycie przewodów

- Krok 1. Przeczytano zasady, raport rundy 218 i ADR 0022. Raporty, HANDOVER i historia wskazują otwarte B-843. Audyt dekoduje piksele bez kontroli obramowania i CRC chunków. Walidator B-782 obejmuje te wymogi.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_wire_gaps.py -k complete_png_chunks`.

- Krok 2. Próba bazowa z 24 wariantami dała 24 oczekiwane porażki. Brak IEND i błędne CRC IEND/IDAT przepuszczały kamerę. Ucięty IDAT odrzucano z komunikatem dekodera. Log: `artifacts/codex-b843-s25/dowody/pytest-przed.log`.
- Następny krok po wydzieleniu walidatora: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_wire_gaps.py tests/scripts/test_windscreen_measure.py`.

- Krok 3. Wydzielono walidator B-782 do `scripts/png_structure.py`. Audyt przewodów sprawdza każdą rolę przed dekodowaniem i zachowuje obsługę błędu na poziomie kamery. Zaktualizowano ADR 0022.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_wire_gaps.py tests/scripts/test_windscreen_measure.py tests/scripts/test_runoff_ab.py`, następnie bramki GIS, audio i perf.

- Krok 4. Wszystkie bramki zakończyły się kodem 0: PNG 255, GIS 77, audio 683, perf 288. Audio zgłosiło jedno ostrzeżenie istniejącego testu `voice_qa`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b843-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r218-s25/dowody/cli/przewody' artifacts/codex-b843-s25/dowody`.

- Krok 5. Na dwóch trójkach z rundy 218 pełny zestaw daje kod 0 i dwa identyczne pomiary. Brak IEND i błędne CRC dają 1 zamiast 0. Ucięty IDAT nadal daje 1. Wszystkie cztery uszkodzenia zachowują wyłącznie wynik zdrowej kamery.
- Obejrzano plansze przed i po oraz archiwalną parę High clear/overcast. Raport i dowody skopiowano do centralnych artefaktów i sprawdzono SHA-256. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b843-s25`, potem WorldC High clear i overcast na istniejącym imporcie według `artifacts/codex-b843-s25/WYNIKI.md`.

## codex-b845-s25 · unikalność referencji Gate 3

- Krok 1. Przeczytano reguły projektu, raport rundy 219 i ADR 0246. W raportach, HANDOVER i historii skryptu nie ma wdrożenia B-845. Mapa w `build()` nadpisuje wcześniejszy wpis przy powtórzeniu `references[].camera`.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py -k 'duplicate_sbs_reference or colliding_p1b_reference'`.

- Krok 2. Próba bazowa ujawniła 8/8 oczekiwanych porażek w regresji duplikatów. `export` oddał 0 dla każdego, a kontrola kolizji P1B przeszła. Log w `artifacts/codex-b845-s25/dowody/pytest-przed.log`.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3`.

- Krok 3. `build()` odrzuca zduplikowane ID przed złożeniem mapy SBS. Diagnostyka podaje ścieżkę, ID i dwie pozycje liczone od 1. Uzupełniono ADR 0246.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3`, następnie bramki GIS, audio i perf.

- Krok 4. Sonda CLI przed i po potwierdziła 8/8 zmian kodów 0/0 → 1/1. W czterech próbach na pustych wynikach 2 → 0 plików. W czterech z istniejącymi wynikami 0/2 → 2/2 kopii z zachowanymi SHA-256 i mtime. Obejrzano obie plansze i archiwalną parę High clear/overcast.
- Następny krok: `Get-Content artifacts/codex-b845-s25/dowody/pytest-*.log -Tail 10` po zakończeniu bramek i uzupełnienie WYNIKI.md.

- Krok 5. Gate 3: 294 zaliczone, 6 warunkowo pominiętych. GIS: 77 zaliczonych. Audio: 683, ostrzeżenie Welcha w istniejącym teście `voice_qa`. Perf: 288 zaliczonych. `check` widzi 46 póz, `list` podaje 1280 × 960 px. Obejrzano też archiwalną parę High tej samej kamery.
- Raport, sonda i dowody skopiowane do `artifacts/codex-b845-s25/` w katalogu głównym i sprawdzone SHA-256. Unity, player, import i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b845-s25`, z kontrolą High clear/overcast przed i po według `artifacts/codex-b845-s25/WYNIKI.md`.

## codex-b847-s25 · publikacja pomiarów lamp

- Krok 1. Sprawdzono rundę 220, raporty i HANDOVER, historię skryptu, procedurę B-067 i ADR 0197/0297. B-847 jest otwarty. Skrypt otwiera docelowy CSV przed pomiarem.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/rendering/test_b067_measure.py` na kodzie bazowym.

- Krok 2. Regresja CLI na bazie: 1 próba poprawna, 6 porażek. Każdy z trzech błędów opublikował niepełny plik albo nadpisał pełny. Dowód w `artifacts/codex-b847-s25/dowody/pytest-przed.log`.
- Następny krok po wdrożeniu zapisu atomowego: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/rendering/test_b067_measure.py`.

- Krok 3. CSV publikowany atomowo z pliku tymczasowego w tym samym katalogu. Diagnostyka wskazuje numer próbki ROI, kamerę, komorę, prostokąt i ścieżkę lub wzorzec wejścia. Regresja CLI 7/7.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem audio, perf, fotometria i porównanie archiwum.

- Krok 4. Testy offline: GIS 77, audio 695 (jedno ostrzeżenie istniejącego testu Welcha), perf 288, fotometria .NET 187. Cztery bramki z kodem 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b847-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r220-s25/dowody/cli/lampy' artifacts/codex-b847-s25/dowody/cli`.

- Krok 5. Na dwóch kadrach High B-063 poprawne CSV przed i po jest identyczne bajtowo (4 wiersze). Trzy błędy: kod 1, brak nowego CSV, 3/3 powtórki zachowały SHA-256 i mtime. Obejrzano źródłowe PNG oraz plansze przed i po. Raport i dowody skopiowane do centralnych artefaktów i sprawdzone SHA-256. Unity i generatory świata: 0 uruchomień. Do odświeżenia: 0 kafli.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b847-s25` z kontrolą High clear i overcast według `artifacts/codex-b847-s25/WYNIKI.md`.

## codex-b849-s25 · nieznane ID kamery audytu

- Krok 1. Przeczytano reguły, rundę 221 i ADR 0074. Raporty, HANDOVER i kod potwierdzają otwarte B-849. `montage` i `ortho` pobierają `idx[cid]` bez obsługi nieznanego ID.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py -k unknown_camera`.

- Krok 2. Baza odtwarza `KeyError` w 6/6 regresjach `montage` i `ortho`; komplet dwóch poprawnych ID przechodzi przed każdą próbą. Log w `artifacts/codex-b849-s25/dowody/pytest-przed.log`.
- Następny krok po wdrożeniu diagnostyki: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.

- Krok 3. Wspólny odczyt wpisu kamery podaje polecenie, nieznane ID i ścieżkę indeksu, po czym partia idzie dalej z kodem końcowym 1. Testy mapy: 65 zaliczonych, w tym wadliwe PNG i ochrona istniejących montaży.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem audio, perf oraz porównanie archiwum High.

- Krok 4. GIS 77, audio 695 (jedno ostrzeżenie istniejącego testu Welcha), perf 288. Wszystkie trzy zestawy zwróciły kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b849-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r221-s25/dowody/proby' artifacts/codex-b849-s25/dowody/proba`.

- Krok 5. Na archiwalnym High clear/overcast po zmianie oba polecenia dają komplet 0/2 JPEG, obie partie mieszane 1/1 i dwa obce ID 1/0. Zdrowe JPEG mają SHA-256 zgodny z kontrolą, pełne montaże są bajtowo zgodne z bazą. Obejrzano PNG przed/po.
- Raport, sonda i dowody skopiowane do centralnych artefaktów; zgodność SHA-256 wszystkich 73 plików. Unity, import i przebudowy kafli: 0. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b849-s25` z kontrolą High clear i overcast według `artifacts/codex-b849-s25/WYNIKI.md`.

## codex-b851-s25 · duplikaty pikseli Gate 3

- Krok 1. Przeczytano zasady, ADR 0246, rundę 222 i raport B-372. Raporty, HANDOVER i kod wskazują otwarte B-851. Weryfikator oblicza MD5 pliku po walidacji PNG.
- Następny krok po dodaniu przypadków regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py -k identical_pixels`.

- Krok 2. Próba wykazała 6 fałszywych akceptacji dla zmiany kompresji, podziału IDAT i filtrów w clear oraz overcast. Kontrole kopii bajtowej i zmienionego piksela zaliczyły 4/4. Log w `artifacts/codex-b851-s25/dowody/pytest-przed.log`.
- Następny krok po wdrożeniu dekodowania filtrów: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py`.

- Krok 3. `verify` porównuje wymiary, układ kanałów i SHA-256 próbek po odwróceniu wszystkich pięciu filtrów, z zachowaniem walidacji strumienia. Testy celowane G3: 82 zaliczone i 6 pominiętych przez warunek POSIX. Zaktualizowano ADR 0246.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem audio, perf i próba High przed/po.

- Krok 4. Próba na wejściach rundy 222 ujawniła zmianę reprezentacji: obie rekompresje zapisano jako RGB, a 10 pozostałych PNG jako RGBA z alfą 255. Porównanie układu kanałów pomijałoby przypadek z rundy 222.
- Następny krok po ujednoliceniu do RGBA: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py`.

- Krok 5. Weryfikator sprowadza piksele do RGBA i uwzględnia alfę oraz klucze przezroczystości. Na wejściach rundy 222 próba izolowanego CLI daje clear i overcast: osobny kadr 0→0, kopia bajtowa 6→6, rekompresja 0→6. Obejrzano cztery plansze.
- Następny krok: `Get-Content artifacts/codex-b851-s25/dowody/pytest-*.log -Tail 10`, potem raport i kopia dowodów do centralnych artefaktów.

- Krok 6. Gate 3: 311 zaliczonych, 6 pominiętych przez warunek POSIX. GIS 77/77, audio 695/695 z ostrzeżeniem Welcha, perf 288/288. `git diff --check` czysty. Raport i dowody skopiowano do centralnych artefaktów, zgodność SHA-256 dla 13 plików.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b851-s25`, potem `pwsh scripts/g3-poses.ps1 -Exe <Kamion.exe> -Tier High -Only 1-2 -Lighting clear,overcast` według `artifacts/codex-b851-s25/WYNIKI.md`. Kafle do odświeżenia: lista pusta.

## codex-b853-s25 · wieloznaczne ID kamer audytu

- Krok 1. Sprawdzono zasady, ADR 0074, HANDOVER i raporty artefaktów. B-853 występuje jako otwarte zgłoszenie rundy 223. Kod nadal nadpisuje wcześniejsze rekordy CSV, a B-849 obsługuje brak rekordu.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py -k duplicate_camera`.

- Krok 2. Dodano regresję dla trzech odmian duplikatu, obu kolejności ID i obu poleceń. Przed poprawką 12/12 przypadków regresji nie przeszło.
- Następny krok po wdrożeniu walidacji indeksu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.

- Krok 3. Wspólny odczyt indeksu zachowuje wszystkie wiersze przypisane do ID. `montage` i `ortho` pomijają powtórzone żądanie z diagnostyką ścieżki i numerów wierszy. Pakiet testów audytu i cztery bramki GIS: 206 zaliczonych.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie testy `tools/perf` i sonda High clear/overcast.

- Krok 4. Audio przez skrypt rundy 16: 695 zaliczonych, jedno ostrzeżenie Welcha. Perf z `tools/perf`: 288 zaliczonych.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b853-s25/sonda.py artifacts/codex-b853-s25/dowody/proby`.

- Krok 5. Sonda High clear/overcast wykonała 86 prób. W 24 mieszanych próbach po poprawce powstał tylko poprawny JPEG z kontrolnym SHA-256, a w 24 próbach z istniejącym plikiem zachowano jego SHA-256. Obejrzano obie plansze. Raport i dowody skopiowano do centralnych artefaktów, zgodność 246 SHA-256.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b853-s25`, następnie kontrola WorldC High clear i overcast według `artifacts/codex-b853-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b855-s25 · B-855

- Krok 1. Sprawdzono zasady, raport rundy 224, ADR 0049, HANDOVER i historię skryptu. B-855 pozostaje otwarte: `_summary` agreguje wszystkie pomiary także w trybie wymagającym obu ilorazów.
- Następny krok: `git diff -- scripts/paint-contrast.py tests/scripts/test_paint_contrast.py` po ograniczeniu agregacji i dopisaniu regresji.

- Krok 2. W trybie odbiorowym `_summary` korzysta z wymaganych, poprawnie zmierzonych kamer po normalizacji aliasów i odrzuceniu konfliktów. Dodano regresje dla 0/1/3 par spoza listy i uszkodzonej pary dodatkowej. Sonda przed zmianą potwierdziła 5 par i mediany 1,913/2,779 dla 3 dodatkowych par.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_paint_contrast.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda High clear/overcast potwierdziła pełną zgodność podsumowań dla 0/1/3 dodatkowych par, po 2 kamery na pogodę. Kontrast i GIS: 162 zaliczone, perf: 288, audio: 695 (1 ostrzeżenie). Obejrzano cztery PNG i sprawdzono SHA-256 36 skopiowanych plików raportu i dowodów.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b855-s25` i odbiór WorldC High clear/overcast według `artifacts/codex-b855-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b857-s25 · B-857

- Krok 1. Przeczytano zasady, raport rundy 225 i ADR 0246. HANDOVER i raporty potwierdzają zgłoszenie bez odbioru poprawki. Weryfikator nadal konwertuje `manifest.timeout` bez porównania go ze statusem ujęć i licznikiem DONE.
- Następny krok: `git diff -- scripts/g3_poses.py tests/gate3/test_g3_poses.py docs/adr/0246-zrzuty-a16-poz-par-zdjeciowych-g3.md` po dodaniu kontroli i regresji.

- Krok 2. Dodano walidację limitu stabilizacji dla bieżącego schematu oraz diagnostykę obu rozbieżności. Regresje obejmują clear i overcast, kontrolę sesji DONE oraz niepoprawne typy. Zaktualizowano ADR 0246.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_g3_poses.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy Gate 3 i GIS: 192 zaliczone, 6 testów POSIX pominiętych na Windows. Audio: 695 zaliczonych, 1 ostrzeżenie Welcha. Perf: 288 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b857-s25/proba.py` i `pwsh -NoProfile -File artifacts/codex-b857-s25/proba-launchera.ps1`.

- Krok 4. Sonda przed/po na czterech archiwalnych PNG High potwierdziła 24 odrzucenia z pełnym JSON i 4 zgodne kontrole. Obejrzano planszę clear i overcast. Atrapa launchera Windows dała kody 0/6/6 dla spójnego zapisu, rozbieżności i limitu procesu. Raport i dowody skopiowano do centralnych artefaktów, zgodność 33 SHA-256.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b857-s25`, następnie odbiór playera Development i WorldC High clear/overcast według `artifacts/codex-b857-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b859-s25 · B-859

- Krok 1. Przeczytano zasady, raport rundy 226 i ADR 0080. Raporty, HANDOVER i kod potwierdzają otwarte B-859: obecny warunek pomija powtórzenia RGB w jednym katalogu.
- Następny krok: `git diff -- scripts/light-metrics.py tests/gis/test_light_metrics_b698.py docs/adr/0080-lighting-atmosphere-r10.md` po zmianie kontroli i dodaniu regresji.

- Krok 2. Kontrola odrzuca zbieżny rozmiar i RGB bez względu na katalog. Testy obejmują kopię bajtową i ponowny zapis po każdej stronie, odwróconą kolejność i pojedynczy katalog. Zaktualizowano ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_light_metrics_b698.py tests/gis/test_static_audit_cli.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy pomiaru oświetlenia i cztery bramki budżetowe GIS: 226 zaliczonych. Perf: 288 zaliczonych. Obejrzano planszę High clear i overcast. Sonda potwierdziła 12 odrzuceń z zachowaniem JSON oraz 6 kontroli zgodnych przed i po.
- Następny krok po zakończeniu audio: `Get-Content artifacts/codex-b859-s25/dowody/pytest-audio.log -Tail 10`, następnie publikacja raportu i weryfikacja SHA-256 skopiowanych dowodów.

- Krok 4. Audio: 695 zaliczonych, jedno ostrzeżenie Welcha dla krótkiej próbki. WYNIKI.md, planszę, logi i sondę skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 51 plików.
- Następny krok lidera po publikacji #12: git merge --no-ff codex-b859-s25 i kontrola istniejącego importu High clear i overcast według WYNIKI.md. Kafle do odświeżenia: 0.

## codex-b861-s25 · B-861

- Krok 1. Przeczytano reguły, ADR 0022 i 0196 oraz raport rundy 227. Kod, historia, HANDOVER i raporty potwierdzają otwarte B-861. `runoff_ab.py` ogranicza obecnie wejście według rozszerzenia, z ogólnym dekoderem Pillow.
- Następny krok: wdrożyć walidację struktury obu ról, następnie `git diff -- scripts/runoff_ab.py tests/scripts/test_runoff_ab.py docs/adr/0022-world-pbr-materials-wires-overlaps.md`.

- Krok 2. Dodano wspólną walidację struktury przed dekodowaniem PNG, diagnostykę z rolą oraz osiem przypadków regresji. ADR 0022 opisuje obsługę wadliwego wejścia.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_runoff_ab.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda przed/po na archiwalnych kadrach Dojlid High clear i overcast potwierdziła 16 odrzuceń i dwie identyczne kontrole. Obejrzano planszę. Testy zacieków i cztery bramki GIS: 149 zaliczonych. Perf: 288 zaliczonych.
- Następny krok po zakończeniu audio: `Get-Content artifacts/codex-b861-s25/dowody/pytest-audio.log -Tail 10`, następnie publikacja raportu i porównanie SHA-256 dowodów.

- Krok 4. Audio: 695 zaliczonych, jedno ostrzeżenie Welcha dla krótkiej próbki. WYNIKI.md i dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 8 plików. Świeże rendery pozostają do odbioru przez lidera. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b861-s25`, potem kontrola Unity na istniejącym imporcie Dojlid według `artifacts/codex-b861-s25/WYNIKI.md`.

## codex-b863-s25 · B-863

- Krok 1. Przeczytano zasady, raport rundy 228 i ADR 0074. Raporty, HANDOVER i historia potwierdzają otwarte B-863. `sheets --expect-camera` sprawdza nazwy, ale publikuje powtórzone RGB pod dwoma podpisami.
- Następny krok: wdrożyć kontrolę z użyciem `native_rgb_signature` i sprawdzić zmiany przez `git diff -- scripts/map-audit-sheets.py tests/scripts/test_map_audit_sheets.py docs/adr/0074-road-surface-consistency.md`.

- Krok 2. Kontrola zestawu kamer porównuje przed skalowaniem natywne sygnatury RGB. Błąd zatrzymuje publikację. Dodano regresje kopii bajtowej, RGBA, różnicy w niskich bitach RGB16 i przezroczystości oraz zapisano kontrakt w ADR 0074.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Audyt i cztery bramki budżetowe GIS: 210 zaliczonych. Perf: 288 zaliczonych. Audio: 695 zaliczonych i jedno ostrzeżenie Welcha dla krótkiej próbki.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b863-s25/proba.py`.

- Krok 4. Sonda High clear i overcast: 4 odrzucone podmiany i 4 puste cele, zachowane SHA-256 poprzednich publikacji. Obejrzano PNG przed/po. WYNIKI.md, sondę i dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 7 plików.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b863-s25`, potem kontrola Unity High clear i overcast według `artifacts/codex-b863-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b865-s25 · B-865

- Krok 1. Przeczytano zasady, raport rundy 229, ADR 0080 i odbiór B-850. HANDOVER, raporty i kod potwierdzają otwarte B-865. Walidator struktury działa w pomiarze asfaltu, a ścisłe `frames` oświetlenia sprawdza wymiary ogólnym dekoderem.
- Następny krok po wdrożeniu kontroli i regresji: `git diff --check`.

- Krok 2. Tryb ścisły sprawdza strukturę PNG przed odczytem wymiarów i pomiarem. Dodano regresje dla czterech wariantów w obu pogodach, ochrony JSON i JPEG. Zapisano kontrakt w ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_light_metrics_b698.py tests/gis/test_static_audit_cli.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy pomiaru oświetlenia, CLI i cztery bramki budżetowe GIS: 235 zaliczonych.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie testy tools/perf z jego katalogu.

- Krok 4. Audio przez wskazany skrypt: 695 zaliczonych, jedno ostrzeżenie istniejącego testu Welcha dla krótkiej próbki.
- Następny krok w `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q` z `src` na PYTHONPATH.

- Krok 5. tools/perf z własnego katalogu: 288 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b865-s25/proba.py artifacts/codex-b865-s25/dowody/cli`.

- Krok 6. Sonda przed/po na archiwalnych kadrach High clear i overcast: 8/8 podmian odrzuconych po poprawce. Osiem poprzednich JSON zachowało SHA-256, osiem świeżych celów pozostało pustych, a kontrole dały identyczne metryki i pokrycie 2/2 w obu pogodach. Obejrzano dwie plansze PNG.
- Następny krok: skopiować raport i dowody do centralnych artefaktów, sprawdzić je poleceniem `Get-FileHash` i wykonać `git diff --check 6e524019d`.

- Krok 7. Opublikowano WYNIKI.md, sondę i dowody w centralnych artefaktach. Porównano SHA-256 wszystkich 84 plików. Świeże rendery High clear i overcast pozostają do odbioru lidera. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b865-s25` i kontrola istniejącego importu według `artifacts/codex-b865-s25/WYNIKI.md`.

## codex-b867-s25 · B-867

- Krok 1. Przeczytano zasady, raport rundy 230 i ADR 0060. Kod, HANDOVER i raporty potwierdzają otwarte B-867. Oba tryby odbiorowe wywołują wspólny walidator, który przepuszcza chunki APNG.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b867-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą: 18/18 podmian (w tym 8 z rundy 230) przyjętych z kodem 0, pokryciem 2/2 i JSON identycznym z kontrolą. Zapisano oddzielne plansze High clear i overcast dla N-2, maski N-4 i kadru N-4.
- Następny krok po wdrożeniu kontroli i regresji: `git diff --check`.

- Krok 3. Wspólny walidator odrzuca każdy z trzech bloków APNG po sprawdzeniu jego CRC, przed dekodowaniem przez odbiory. Dodano regresje walidatora i opis istniejących kontraktów JSON w ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py tests/scripts/test_hedge_metrics.py tests/scripts/test_paint_contrast.py tests/scripts/test_runoff_ab.py tests/scripts/test_wire_gaps.py tests/gis/test_light_metrics_b698.py tests/gis/test_static_audit_cli.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Testy walidatora, klientów CLI i cztery bramki budżetowe GIS: 588 zaliczonych (310,53 s).
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 5. Audio przez wskazany skrypt: 695 zaliczonych (174,56 s), jedno ostrzeżenie istniejącego testu Welcha dla krótkiej próbki.
- Następny krok w `tools/perf`: `$env:PYTHONPATH = (Resolve-Path src).Path; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`.

- Krok 6. tools/perf z własnego katalogu: 288 zaliczonych (21,30 s).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b867-s25/proba.py po`.

- Krok 7. Sonda po poprawce: 18/18 podmian odrzuconych z kodem 2 i pokryciem 1/2, z poprawną diagnostyką i zachowanym zdrowym pomiarem. Porównano SHA-256 18 wejść i 24 kontrolnych JSON. Obejrzano sześć plansz przed/po.
- Następny krok: skopiować raport, reproduktor i dowody do centralnych artefaktów, sprawdzić `Get-FileHash` i wykonać `git diff --check HEAD~6`.

- Krok 8. Opublikowano WYNIKI.md, reproduktor i dowody w centralnych artefaktach. Zweryfikowano SHA-256 304 plików i 17 odnośników. Odbiór świeżych kadrów Unity pozostaje do wykonania po publikacji #12. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b867-s25` i kontrola istniejącego importu według `artifacts/codex-b867-s25/WYNIKI.md`.

## codex-b869-s25 · B-869

- Krok 1. Raport rundy 231 i stan gałęzi potwierdzają otwarte B-869. `light-metrics.py` nadal haszuje RGB po konwersji Pillow. Skrypt asfaltu ma już wspólną sygnaturę z `match_rgb8=True`, którą można wykorzystać.
- Następny krok: `git diff -- scripts/light-metrics.py tests/gis/test_light_metrics_b698.py docs/adr/0080-lighting-atmosphere-r10.md` po wdrożeniu i dodaniu regresji.

- Krok 2. Tryb ścisły porównuje natywne RGB przez wspólną funkcję z `match_rgb8=True`. Dodano osiem przypadków regresyjnych i opis do ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_light_metrics_b698.py tests/gis/test_light_metrics_b658.py tests/gis/test_static_audit_cli.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Wszystkie testy `test_light_metrics*.py`, regresje CLI audytu i cztery bramki budżetowe GIS zaliczone (249 testów).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b869-s25/proba.py artifacts/codex-b869-s25/dowody`.

- Krok 4. Sonda przed/po na kadrach High clear i overcast: 3/3 różnic dolnych bitów zmieniły kod 1 na 0 i zapisały JSON z pełnym pokryciem. 9/9 kopii odrzucono z zachowaniem SHA-256. Obejrzano planszę PNG.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 5. Wskazany zestaw audio zaliczony (695 testów, jedno ostrzeżenie istniejącego testu Welcha dla krótkiej próbki).
- Następny krok w `tools/perf`: `$env:PYTHONPATH = (Resolve-Path src).Path; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`.

- Krok 6. Zestaw `tools/perf` zaliczony z własnego katalogu (288 testów).
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b869-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force` i porównać skróty kopii.

- Krok 7. Opublikowano WYNIKI.md, reproduktor i dowody. Porównano SHA-256 86 artefaktów, sprawdzono 13 odnośników i `git diff --check`. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b869-s25` i odbiór High clear oraz overcast na istniejącym imporcie według `artifacts/codex-b869-s25/WYNIKI.md`.

## codex-b872-s25 · walidacja liczników sond Gate 3

- Krok 1. Przeczytano reguły, ADR 0033 i odbiór z rundy 232. W raportach i HANDOVER brak wdrożenia B-872. Kod nadal odejmuje niezwalidowane chybienia, a bilans usterek prototypów z B-811 dotyczy osobnych liczników.
- Następny krok po zmianie walidatora: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_ground_coverage.py`.

- Krok 2. Walidator obu grup raportuje surowe liczniki i nie wylicza trafień z wadliwej pary. Zestaw pokrycia Gate 3 zaliczony, 45 testów, w tym 20 nowych prób CLI.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3` oraz uruchomić oddzielnie cztery testy budżetowe GIS.

- Krok 3. Sonda przed/po wykonała 14 wywołań CLI na identycznych archiwalnych kadrach High clear i overcast. Trzy wadliwe przypadki zmieniły kod 0 na 1. Cztery kontrole zachowały wyniki. Obejrzano planszę PNG.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3`.

- Krok 4. Testy offline: Gate 3 359 zaliczonych, 6 pominiętych na Windows; bramki budżetowe GIS 77 zaliczonych; audio 695 zaliczonych, jedno ostrzeżenie Welcha; tools/perf 288 zaliczonych. Wszystkie cztery polecenia zwróciły 0.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b872-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force` po zapisaniu WYNIKI.md.

- Krok 5. Skopiowano raport, reproduktor i dowody do centralnych artefaktów. Sprawdzono skróty 83 plików i 11 odnośników raportu. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b872-s25` i odbiór świeżego audytu oraz High clear i overcast według WYNIKI.md.

## codex-b873-s25 · format ASTC w Gate 3

- Krok 1. Sprawdzono rundę 233, HANDOVER, raporty i historię kodu. B-873 pozostaje otwarte na bazie `344181d05`. Eksporter używa nazw `TextureImporterFormat` oraz `GraphicsFormat`, a konsument nadal dzieli przez niezweryfikowany iloczyn boków bloku.
- Następny krok po przygotowaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b873-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą: 3 próby przerwane przez dzielenie przez zero, ASTC_999x999 dał PASS / 0. Poprawne HDR i GraphicsFormat były klasyfikowane jako duże nieskompresowane tekstury.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_texture_budget.py`.

- Krok 3. Gate 3 rozpoznaje formaty ASTC i waliduje boki przed obliczeniem bpp. Błędy trafiają do JSON i Markdown, a bilans bajtów i progi wymiarów biegną niezależnie. Zaliczone 53 testy budżetu tekstur, w tym 15 nowych prób CLI.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b873-s25/proba.py po`.

- Krok 4. Porównano 10 prób przed i 10 po zmianie. Wszystkie trzy etykiety z rundy 233, niepełna etykieta i audyt mieszany zapisują FAIL / 1 z dwoma raportami. Obejrzano obie plansze PNG High clear i overcast na tych samych kadrach archiwalnych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Pełne Gate 3 i cztery bramki budżetowe GIS zaliczone razem, 451 zaliczonych i 6 pominiętych, kod 0. Zgodne SHA-256 dziesięciu par audytów i czterech źródłowych kadrów.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 6. Wskazany zestaw audio zaliczony, 695 testów, jedno ostrzeżenie istniejącego przypadku Welcha dla krótkiej próbki.
- Następny krok z katalogu `tools/perf`: `$env:PYTHONPATH = (Resolve-Path src).Path; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider`.

- Krok 7. Testy z katalogu `tools/perf` zaliczone, 288 testów, kod 0.
- Następny krok: `robocopy artifacts/codex-b873-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b873-s25 /E /XD renders sheets` i sprawdzić linki oraz skróty kopii po uzupełnieniu WYNIKI.md.

- Krok 8. Opublikowano WYNIKI.md, sondę i dowody. Zweryfikowano SHA-256 125 skopiowanych plików i 14 odnośników raportu. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b873-s25` i odbiór świeżego audytu oraz PNG High clear i overcast na istniejącym imporcie według WYNIKI.md.

## codex-b876-s25 · składnia CSV bramek 1–2

- Krok 1. Sprawdzono rundę 234, ADR 0195, HANDOVER, raporty i historię kodu. B-876 jest otwarte. Wspólny czytnik Gate 1–2 nadal akceptuje obie wadliwe próbki rundy.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_gate12_telemetry.py -k csv_syntax` po dodaniu regresji.

- Krok 2. Odtworzono cztery próby rundy 234, wszystkie z PASS 3/3 dla obu czasów i kodem 0. Dodano trzy przypadki regresji CLI (dwie mutacje prostej, jedna łuku). Przed poprawką wszystkie trzy oblewają asercję odrzucenia wadliwego przejazdu.
- Następny krok: wdrożyć tryb strict i ponowić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_gate12_telemetry.py -k csv_syntax`.

- Krok 3. Wspólny czytnik odrzuca błędy składni. Cztery próby rundy 234 zapisują oba raporty z kodem 0. Obie kontrole mają PASS 3/3, mutacje INCOMPLETE 2/3 z liniami 2002 i 2901. Zaliczone 14 regresji składni, nagłówków i szerokości.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Pełny przebieg offline: 256 testów telemetrii i GIS, w tym 77 budżetowych. Audio: 695 zaliczonych, jedno istniejące ostrzeżenie Welcha. Perf z `tools/perf`: 288 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b876-s25/dowody.py` po przygotowaniu weryfikatora dowodów.

- Krok 5. Sprawdzono cztery zestawy rundy 234, archiwalny ślad playera Win64 40 t i dwie jego mutacje, obejrzano plansze DrivingLab High clear i overcast. WYNIKI.md, pomiary, wejścia i logi skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 81 kopii i 18 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b876-s25` i odbiór śladów oraz kadrów według WYNIKI.md.

## codex-b877-s25 · retencja dowodów WAV

- Krok 1. Przeczytano reguły, rundę 235, decyzję o retencji w HANDOVER i historię skryptu. B-877 jest otwarte. Parser Markdown obejmuje PNG/JPEG, a rejestr audytu mapy ma osobną regułę.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_cleanup_artifacts.py -k wav` po dodaniu próby regresji.

- Krok 2. Próba CLI WAV wykazała przed poprawką 7 kandydatów przy oczekiwanych 3. Obejmuje zwykły odnośnik, spacje, kodowanie procentowe, .WAV, zdalny URL i wyjście poza artifacts/.
- Następny krok: rozszerzyć parser Markdown o WAV i wykonać `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_cleanup_artifacts.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Markdown chroni WAV obok PNG/JPEG. Rejestr audytu mapy zachowuje zakres obrazów. Retencja i cztery bramki GIS: 97 zaliczonych, 1 pominięty test dowiązania Windows.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 4. Zestaw audio z rundy 16: 695 zaliczonych, jedno ostrzeżenie Welcha dla krótkiej próbki.
- Następny krok z katalogu tools/perf: `$env:PYTHONPATH = (Resolve-Path src).Path; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider`.

- Krok 5. Zestaw tools/perf: 288 zaliczonych, kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b877-s25/proba.py` po przygotowaniu odtwarzalnej próby z nagraniami rundy 172.

- Krok 6. Próba na kopiach rundy 172: plany 0/4/4 → 0/4/2. Po wykonaniu pozostały 3/3 podlinkowane dowody ze zgodnym SHA-256 i 2/2 odczyty WAV. Obejrzano planszę pomiarów i archiwalne kadry High clear oraz overcast.
- Następny krok: skopiować raport i dowody do centralnych artefaktów poleceniem `Copy-Item -LiteralPath $pliki -Destination $cel` i porównać SHA-256.

- Krok 7. Opublikowano WYNIKI.md, skrypt próby i dowody. Zweryfikowano 10/10 SHA-256 kopii i 10/10 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b877-s25`, potem próba odbiorowa według WYNIKI.md.

## codex-b879-s25 · B-879

- Krok 1. Sprawdzono instrukcje, ADR 0195, HANDOVER, raport rundy 236 i historię `plot.py`. Wykres fizyki nie sprawdza jeszcze kolejności `t`. Zlokalizowano pełne ślady 40 t z runnera .NET i Unity Win64.
- Następny krok: `git diff -- tools/telemetry/plot.py tests/scripts/test_telemetry_plot.py docs/adr/0195-autopilot-prosta-0-80-0.md` po dodaniu walidacji i testu.

- Krok 2. Dodano walidację ścisłego wzrostu `t` przed rysowaniem i testy cofnięcia, powtórzenia oraz wartości niefinitywnej. ADR 0195 opisuje kod wyjścia i zachowanie PNG.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/scripts/test_telemetry_plot.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Pytest wykresu i czterech budżetów GIS: 109 zaliczonych, kod 0. Runner .NET wygenerował pełny ślad 40 t, 14/14 kontroli PASS.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b879-s25/proba.py` i przegląd PNG oraz skrótów.

- Krok 4. Porównano pełne ślady 12 000 / 5 643 / 12 000 próbek, trzy identyczne pary PNG. Dwie kopie z wadliwym czasem dają kod 2, 0 nowych PNG i 2/2 zachowane skróty. Obejrzano wykresy i archiwum High w obu pogodach. Raport i dowody skopiowano do centralnych artefaktów. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b879-s25`, potem próba Win64 według `artifacts/codex-b879-s25/WYNIKI.md`.

## codex-b881-s25 · tekst zachowanego klipu GPS

- Krok 1. Przeczytano zasady, raport rundy 237 i ADR 0328/0329. Historia kodu, HANDOVER i centralne WYNIKI wskazują otwarte B-881. Pod blokadą są kontrole adresu, ścieżki i SHA, a tekst nie jest sprawdzany.
- Następny krok: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1` z argumentami sondy banku przed poprawką.

- Krok 2. Próba bazowa na kopiach 100 klipów wykazała kod 0 w sześciu wadliwych przypadkach. Manifest, dwa WAV B10 i demo zostały zapisane mimo 99/100 zgodnych tekstów.
- Następny krok: `git diff -- tools/audio/gps/process_pack.py tests/audio/test_gps_process_pack.py tools/audio/tests/test_gps_pack_selection.py` po dodaniu walidacji tekstu i regresji.

- Krok 3. Dodano sprawdzenie tekstu pod blokadą i sześć regresji. Sonda po poprawce daje 1 i 102/102 niezmienione SHA dla siedmiu odrzuconych wariantów. Dwie próby naprawy przywracają 100/100 zgodnych tekstów i WAV.
- Następny krok: `Get-Content artifacts/codex-b881-s25/dowody/pytest-audio.log, artifacts/codex-b881-s25/dowody/pytest-gis.log` i przygotowanie plansz PNG z pomiarów.

- Krok 4. GIS 77/77, tools/perf 288/288. Porównano i obejrzano dwie plansze 960 px. Skopiowano pomiary, plansze, próbki i zakończone logi do centralnych artefaktów po sprawdzeniu SHA.
- Następny krok: `Get-Content artifacts/codex-b881-s25/dowody/pytest-audio.log -Tail 12` po zakończeniu pełnego zestawu audio i zapis WYNIKI.md.

- Krok 5. Audio 735/735 z istniejącym ostrzeżeniem Welcha. WYNIKI.md z kryterium odbioru, dowodami i dwiema propozycjami statusu skopiowano do centralnych artefaktów i sprawdzono SHA. Unity 0, lista kafli do odświeżenia pusta.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b881-s25`, potem odbiór Win64 według `artifacts/codex-b881-s25/WYNIKI.md`.

## codex-b883-s25 · tożsamość ujęcia Gate 3

- Krok 1. Sprawdzono instrukcje, ADR 0246, HANDOVER i centralne WYNIKI. B-883 jest otwarte. Archiwalna próba w clear i overcast daje kod 0 zarówno przy poprawnym manifeście, jak i po zamianie obu par metadanych. Każdy werdykt zawiera 2 PNG i 0 problemów. Obie atrapy w tests/gate3 już zapisują pola emitowane przez runner.
- Następny krok: `git diff -- scripts/g3_poses.py tests/gate3/test_g3_poses.py` po walidacji tożsamości i dodaniu regresji.

- Krok 2. Weryfikator kojarzy wpisy OK i TIMEOUT po oczekiwanej nazwie PNG oraz sprawdza typ i wartość id i index. Dodano regresje CLI dla obu pogód i udokumentowano kontrakt w ADR 0246.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Skorygowano zdublowany dekorator parametryzacji. Ponowna próba archiwalna w obu pogodach daje kod 0 dla kontroli oraz 6 po zamianie, 2 PNG i 4 diagnozy pól na pogodę. Zweryfikowano SHA-256 PNG i logów oraz obejrzano plansze High clear i overcast.
- Następny krok: `Get-Content artifacts/codex-b883-s25/pytest*.log -Tail 12` po zakończeniu testów.

- Krok 4. Powtórzono próbę CLI po zawężeniu mapowania do tekstowej nazwy. Werdykty i SHA są zgodne z krokiem 3. Sprawdzono składnię komend odbiorowych i działanie zamiany pól w PowerShell.
- Następny krok: `Get-Content artifacts/codex-b883-s25/pytest*.log -Tail 12`, potem opublikować WYNIKI.md wraz z dowodami.

- Krok 5. Końcowy odbiór Gate 3 i czterech budżetów GIS: 216 zaliczonych, 6 pominiętych na Windows. Pełny zestaw Gate 3 z budżetami: 475 zaliczonych, 6 pominiętych. Audio: 738 zaliczonych. Perf: 288 zaliczonych. Raport i dowody skopiowano do centralnych artefaktów, sprawdzono 10/10 SHA-256 kopii. Świeże kadry Win64 UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b883-s25`, potem próba Development Win64 według `artifacts/codex-b883-s25/WYNIKI.md`.

## codex-b885-s25 · granice RIFF za PCM

- Krok 1. Przeczytano zasady, raport rundy 239 i ADR 0286. HANDOVER, centralne raporty i kod potwierdzają otwarte B-885. Walidator kończy skan na pierwszym `data`.
- Następny krok: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1` z argumentami lokalnej sondy przed poprawką.

- Krok 2. Próba bazowa na kopiach turbo i wiatru dała 0/0 dla trzech wad za PCM: deklaracji 64/4 B, nagłówka 5/8 B i braku wyrównania. Wszystkie raporty zawierały pomiary obu klipów, także po ponowieniu.
- Następny krok: `git diff -- tools/audio/wav_integrity.py tools/audio/tests docs/adr/0286-audio-pc-pcm-wyjscie.md` po walidacji i dodaniu regresji.

- Krok 3. Walidator skanuje nagłówki i granice danych do końca RIFF. Dodano regresje obu raportów, WAVEX z legalnym blokiem za PCM i przypadek bajtu wyrównania poza RIFF. Kontrakt zapisano w ADR 0286.
- Następny krok: `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1` z argumentami sondy po poprawce, potem testy audio, GIS i perf.

- Krok 4. Audio: 756 zaliczonych, 1 istniejące ostrzeżenie Welch. Budżety GIS: 77 zaliczonych. Perf: 288 zaliczonych. Obejrzano widma przed i po oraz archiwalne kadry High clear i overcast. Skorygowano porównanie klipu kontrolnego w sondzie o dodatkową, pustą dla niego kolumnę CSV.
- Następny krok: `Get-Content artifacts/codex-b885-s25/dowody/kody.txt` po ponowieniu sondy, potem publikacja raportu i weryfikacja SHA-256 kopii.

- Krok 5. Końcowa sonda: w trzech wadliwych przypadkach 0/0 → 1/1, obie poprawne kopie 0/0 → 0/0, ponowienie 1/1 z identycznym CSV, JSON i PNG. Bank worktree: 298 WAV, 0 błędów integralności. Opublikowano WYNIKI.md i dowody, sprawdzono 112/112 SHA-256 i 18/18 odnośników. Unity i generatory świata: 0 uruchomień. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b885-s25`, potem audyt źródeł paczki i odbiór Win64 High według `artifacts/codex-b885-s25/WYNIKI.md`.

## codex-b886-s25 · powtórzony blok PLTE

- Krok 1. Raport rundy 240, HANDOVER, historia i walidator potwierdzają otwarte B-886. ADR 0060 opisuje istniejącą diagnostykę N-2. W3C PNG §11.2.2 dopuszcza co najwyżej jeden blok PLTE.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b886-s25/proba.py przed` po przygotowaniu sondy na kopiach archiwalnych kadrów.

- Krok 2. Próba bazowa na wejściach High clear i overcast dała 0 / complete / 2→2 w 6/6 wariantów z drugim PLTE i po 6 ponowieniach. Cztery poprawne kontrole dały kod 0.
- Następny krok: `git diff -- scripts/png_structure.py tests/scripts/test_png_structure.py docs/adr/0060-dark-accents-berberis-band-grass-chroma.md` po wprowadzeniu kontroli drugiego PLTE.

- Krok 3. Wspólny walidator pamięta pierwszy PLTE i po sprawdzeniu CRC odrzuca drugi. Dodano trzy regresje położenia i treści palety oraz aneks ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b886-s25/proba.py po`, następnie pytest PNG, N-2, N-4, GIS, audio i perf.

- Krok 4. Kandydat z dwiema paletami daje 2 / incomplete / 2→1 w 6/6 prób i ich ponowieniach. Cztery poprawne kontrole dają 0. Obejrzano dwie plansze z klatkami High clear i overcast. Testy PNG, N-2 i N-4 zaliczyły 136 przypadków, a budżety GIS 77.
- Następny krok to `Get-Content artifacts/codex-b886-s25/dowody/kody.txt` po zakończeniu bieżących testów audio i perf, a potem publikacja raportu i weryfikacja dowodów.

- Krok 5. Audio 722 zaliczone, jedno istniejące ostrzeżenie Welch. Perf 288 zaliczone. Ponowiono sondę z jawnym katalogiem wyników. Opublikowano WYNIKI.md i dowody, potwierdzono 177/177 SHA-256 oraz 15/15 odnośników do plików. Unity, importy i generatory świata 0, kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12 to `git merge --no-ff codex-b886-s25`, a potem odbiór High clear i overcast na istniejącym imporcie według `artifacts/codex-b886-s25/WYNIKI.md`.

## codex-b888-s25 · zerowy krok zegara klatek

- Krok 1. Raporty rund 241 i 210, HANDOVER, ADR 0273 oraz kod potwierdzają otwarte B-888. Próba bazowa przy limicie 1 ms daje 0 / VERIFIED dla jednego zatrzymania oraz 0 / UNVERIFIED dla całego zamrożonego śladu.
- Następny krok po wdrożeniu porównania zerowych kroków: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_stream_report_0273.py`.

- Krok 2. Dodano porównanie zerowych odstępów powyżej granicy zaokrąglenia F4/F3 (0,1005 ms), regresje CLI oraz aktualizację ADR 0273. Dwa testy zatrzymania potwierdziły defekt przed poprawką. Raport streamingu i zestawy budżetowe GIS po poprawce: 282 zaliczone.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, potem pytest z `tools/perf` i powtórzenie prób rundy 241.

- Krok 3. Odbiór offline zakończony. Kopie rundy 241 z zatrzymaniem dają 1 / FAIL (16,7 ms i 40 ms), kontrola i zaokrąglenie F4 dają 0 / VERIFIED. Statystyki klatek zgodne przed/po w 4/4 prób. Audio 722 zaliczone (istniejące ostrzeżenie Welch), perf 288. Obejrzano planszę z wynikami i archiwalnym High clear/overcast. WYNIKI.md i dowody opublikowane w głównym katalogu artifacts, sprawdzono 32 skróty SHA-256 i 12 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b888-s25`, potem przejazd High ze streamingiem i kontrola Maczki w dwóch pogodach zgodnie z `artifacts/codex-b888-s25/WYNIKI.md`.

## codex-b890-s25 · powtórzone klucze w eksporcie Gate 3

- Krok 1. Raport rundy 242, HANDOVER, raport B-554 i historia kodu potwierdzają otwarte B-890. Cztery nowe przypadki nie przechodzą na bazie, 16 kontroli przechodzi.
- Następny krok po wdrożeniu walidacji eksportu to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3`.

- Krok 2. Dekoder tworzy słownik osobno dla każdego obiektu i odrzuca zduplikowany odkodowany klucz. Błąd wykorzystuje istniejącą ścieżkę `audit_input=FAIL / invalid`.
- Następny krok to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3`, następnie budżety GIS, audio i perf.

- Krok 3. Gate 3 403 zaliczone i 6 pominiętych, GIS 77 zaliczonych, audio 722 zaliczone z ostrzeżeniem Welch, perf 288 zaliczonych.
- Następny krok to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b890-s25/proba.py artifacts/codex-b890-s25/dowody/ab`.

- Krok 4. Przed/po potwierdza cztery świeże FAIL/invalid, zachowane kontrole i 2/2 renderów we wszystkich 14 raportach. Obejrzano PNG syntetyczne i archiwalne High clear/overcast. Opublikowano WYNIKI.md i dowody, potwierdzono 156 skrótów SHA-256 i 17 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 to `git merge --no-ff codex-b890-s25`, potem odbiór kamery `g3b_eye_s1482` i świeżego eksportu zgodnie z centralnym `artifacts/codex-b890-s25/WYNIKI.md`.

## codex-b892-s25 · kolejność palety PNG w N-2

- Krok 1. Raport rundy 243, HANDOVER i historia walidatora potwierdzają otwarte B-892. B-886 odrzuca drugi PLTE, a brak jedynej palety i jej późna pozycja nadal przechodzą.
- Następny krok po dodaniu regresji to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py`.

- Krok 2. Na bazie 4 regresje odtworzyły wadę, 45 kontroli przeszło, w tym CRC spóźnionego PLTE i duplikaty z B-886.
- Następny krok po poprawce to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py`.

- Krok 3. Wspólny walidator wymaga PLTE dla typu indeksowanego i odrzuca blok po IDAT. Diagnostyka CRC i duplikatów jest sprawdzana przed kolejnością palety.
- Następny krok to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b892-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r243-s25/dowody' artifacts/codex-b892-s25/dowody/ab`.

- Krok 4. Sonda archiwalna High clear i overcast potwierdziła 4/4 odrzuceń i ponowień, 4/4 poprawnych kontroli oraz identyczny pomiar route-s0783. Obejrzano obie plansze PNG. Po poprawce wadliwy zestaw ma 1/2 zmierzonych kadrów.
- Następny krok to `Get-Content artifacts/codex-b892-s25/dowody/kody-testow.txt`, a po zakończeniu testów publikacja raportu i dowodów w katalogu centralnym.

- Krok 5. Zaliczone testy PNG i pomiarów 598, budżety GIS 77, audio 722 z istniejącym ostrzeżeniem Welch, perf 288. Raport i dowody opublikowano centralnie. Zweryfikowano zgodność skrótów 80 kopii i 14 lokalnych odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 to `git merge --no-ff codex-b892-s25`, potem odbiór High clear i overcast według centralnego `artifacts/codex-b892-s25/WYNIKI.md`.

## codex-b894-s25 · walidacja końca PNG w audycie mapy

- Krok 1. Raport rundy 244, HANDOVER i historia audytu potwierdzają otwarte B-894. Wspólny odczyt kadru gry wywołuje Pillow bez walidacji chunków.
- Następny krok po dopisaniu regresji to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.

- Krok 2. Próba bazowa zgłosiła 11 niezaliczonych przypadków i 77 zaliczonych. Siedem przypadków pokazało błędne zaliczenie wadliwego wejścia, cztery dotyczyły zmiany diagnozy uciętych danych w montażu.
- Następny krok po wdrożeniu walidacji to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py tests/scripts/test_png_structure.py`.

- Krok 3. Wspólny odczyt kadru waliduje strukturę przed dekodowaniem przez Pillow w trybie PNG. Plansze zachowują poprzednią publikację, montaż kontynuuje dla poprawnych kamer. Reguła jest zapisana w ADR 0074.
- Następny krok to `Get-Content artifacts/codex-b894-s25/dowody/pytest-po.log -Tail 30`, następnie A/B na archiwalnych kadrach High.

- Krok 4. Próba A/B High clear i overcast potwierdziła 4/4 odrzuceń plansz bez zmiany latest.json ani nowych przebiegów, 4/4 odrzuceń przy pustym wyjściu i 8/8 częściowych montaży z takim samym JPEG poprawnej kamery. Obejrzano obie plansze PNG. Perf: 288 zaliczonych.
- Następny krok to `Get-Content artifacts/codex-b894-s25/dowody/pytest-po.log,artifacts/codex-b894-s25/dowody/pytest-audio.log -Tail 15`, następnie publikacja WYNIKI.md.

- Krok 5. Audyt i walidator PNG z czterema zestawami budżetów GIS: 214 zaliczonych. Audio: 722 zaliczone i jedno ostrzeżenie Welch. Próba CLI: kod 1, pusty katalog. Raport i dowody opublikowano centralnie, sprawdzono 14 odnośników i zgodność SHA-256 233 plików. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 to `git merge --no-ff codex-b894-s25`, następnie odbiór High clear i overcast według centralnego `artifacts/codex-b894-s25/WYNIKI.md`.

## codex-b896-s25 · B-896

- Krok 1. Sprawdzono HANDOVER, raport rundy 245, historię i walidator. B-892 wymaga palety i jej kolejności. B-896 pozostaje otwarte: długość PLTE nie jest sprawdzana. Źródła: ADR 0060 i W3C PNG §11.2.2.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b896-s25/proba.py przed`.

- Krok 2. Próba przed zmianą na High clear i overcast: 6/6 wadliwych palet otrzymało kod 0 i stan complete. Zapisano JSON i logi obu pogód.
- Następny krok: `git diff -- scripts/png_structure.py tests/scripts/test_png_structure.py` po dodaniu kontroli długości i granic PLTE.

- Krok 3. Dodano walidację pełnych wpisów RGB oraz limitu głębi indeksów po CRC, z testami granic i aneksem ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b896-s25/proba.py po` i pytest.

- Krok 4. High clear i overcast: 6/6 odrzuceń i 6/6 identycznych ponowień. Kontrole poprawnej palety i pełne metryki zdrowej kamery zgodne przed/po. Obejrzano oba PNG 960 px.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Zaliczone 794 testy QA/GIS, w tym cztery zestawy budżetowe, 288 perf i 722 audio. Audio zgłosiło jedno ostrzeżenie Welch. Raport i dowody skopiowano centralnie, sprawdzono SHA-256 i odnośniki.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b896-s25`, następnie kontrola Unity według `artifacts/codex-b896-s25/WYNIKI.md`. Kafle do odświeżenia: 0.

## codex-b898-s25 · B-898

- Krok 1. Raport rundy 246, HANDOVER i kod potwierdzają otwarte B-898. Walidator nie kontroluje powtórzeń tRNS ani jego położenia wobec PLTE i IDAT. Baza f9d2a0e61, źródło techniczne W3C PNG §4.8.2 i ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b898-s25/proba.py artifacts/codex-b898-s25/przed`.

- Krok 2. Próba na bazie gałęzi odtworzyła 4/6 fałszywych zaliczeń w High clear i overcast. Każdy wariant wykonano ze znacznikiem JSON oraz ze świeżą ścieżką. Zapisano pomiary, diagnostykę i plansze.
- Następny krok: `git diff -- scripts/png_structure.py tests/scripts/test_png_structure.py docs/adr/0080-lighting-atmosphere-r10.md` po wprowadzeniu kontroli tRNS.

- Krok 3. Wspólny walidator sprawdza duplikaty oraz położenie tRNS po CRC. Uwzględnia opcjonalne PLTE w RGB i wymagane PLTE w PNG indeksowanym. Dodano regresje i opis do ADR 0080.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b898-s25/proba.py artifacts/codex-b898-s25/po`.

- Krok 4. Próby High potwierdziły 6/6 odrzuceń strukturalnych z kodem 1 i ścieżką kamery. Każde zachowało znacznik i nie utworzyło świeżego JSON. Kontrole mają identyczne metryki i pokrycie 2/2 + 2/2. Obejrzano cztery plansze.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` wraz z testami konsumentów walidatora, perf i audio.

- Krok 5. Pierwszy przebieg QA/GIS zaliczył 746 testów. Dwie nowe konfiguracje palety nie ruszyły przez pozostawiony argument size w sygnaturze testu. Usunięto argument. Zestaw perf zaliczył 288 testów.
- Następny krok po zakończeniu audio: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 6. Ponowienie QA/GIS zaliczyło 247 testów, w tym obie konfiguracje palety, ścisłe światło i wszystkie cztery budżety. Perf 288 oraz audio 722 z jednym ostrzeżeniem Welch. Raport i dowody skopiowano centralnie. Zweryfikowano SHA-256 i odnośniki.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b898-s25`, potem kontrola Unity według `artifacts/codex-b898-s25/WYNIKI.md`. Żaden kafel nie wymaga odświeżenia.

## codex-backlog-r247-s25 · nowe luki offline

- Krok 1. Zweryfikowano gałąź i reguły oraz przeczytano rundę 246. ADR 0060 i historia walidatora opisują kolejność i rozmiar PLTE. Sprawdzam osobno powiązanie indeksów obrazu z liczbą rzeczywistych wpisów palety.
- Następny krok po przygotowaniu sondy to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r247-s25/proba.py`.

- Krok 2. Sonda B-899 na kopiach archiwalnych High potwierdziła 2/2 błędne zaliczenia N-2. Usunięcie jednego używanego wpisu PLTE przy stałym IDAT poczerniło 68 015 pikseli clear i 61 730 overcast.
- Następny krok to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, deduplikacja oraz oględziny plansz.

- Krok 3. Scalono main do gałęzi zadania. Zachowano oba wpisy STATUS, w tym odbiór B-898 i wyniki WIP rundy 247.
- Następny krok to `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r247-s25/proba.py artifacts/codex-backlog-r247-s25/dowody/sonda-po-scaleniu`.

- Krok 4. Powtórzenie po scaleniu potwierdziło te same wyniki we wszystkich 6 wariantach i identyczne skróty 2 plansz. Obejrzano High clear i overcast. Sprawdzono 1413 raportów, w tym 244 dostępne poprzednie rundy, oraz kod i historię. B-899 pozostaje otwarte po zamknięciu B-898.
- Następny krok to `Get-Content artifacts/codex-backlog-r247-s25/dowody/pytest-po-scaleniu.log -Tail 16`, następnie publikacja WYNIKI.md z dowodami.

- Krok 5. Zaliczone 209 testów offline, w tym cztery wymagane pliki budżetowe GIS, walidator PNG i N-2. Opublikowano WYNIKI.md i dowody centralnie. Zweryfikowano SHA-256 48 plików i 18 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 to `Get-Content "C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r247-s25/WYNIKI.md"` i zlecenie B-899 według tabeli odbioru.

## codex-b899-s25 · B-899

- Krok 1. Sprawdzono gałąź, HANDOVER, raport rundy 247, ADR 0060 i walidator. B-899 otwarte: długość PLTE jest sprawdzana, próbki obrazu nie są odczytywane.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r247-s25/proba.py' artifacts/codex-b899-s25/przed`.

- Krok 2. Sonda przed zmianą zakończyła się kodem 0 i zapisała wyniki obu pogód w `artifacts/codex-b899-s25/przed`.
- Następny krok po wdrożeniu `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py`.

- Krok 3. Wspólny walidator sprawdza próbki z krótszej palety w trakcie rozpakowywania IDAT. Gate 3 i walidator korzystają z tego samego odwracania filtrów. Testy celowane dały 283 zaliczenia i 6 pominięć środowiskowych.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r247-s25/proba.py' artifacts/codex-b899-s25/po`.

- Krok 4. Powtórzono sondę i obejrzano cztery plansze High. W obu pogodach wariant 63 przeszedł z kodu 0 do 2 i z 2/2 do 1/2. Po pominięciu ścieżek katalogów pełne raporty obu kontroli są identyczne. JSON i stderr wskazują `route-s0470` i granicę indeksu 63.
- Następny krok `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` wraz z testami użytkowników walidatora oraz audio i perf.

- Krok 5. Skopiowano `png_structure.py` do izolowanej fikstury Gate 3, aby jej CLI mogło korzystać ze wspólnej funkcji bez ścieżek worktree. Rozdzielono pytest Gate 3 i GIS po kolizji importów `conftest` przy wspólnym zbieraniu.
- Następny krok po testach GIS, perf i audio `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -rs tests/gate3/test_g3_poses.py`.

- Krok 6. QA/GIS przeszło 908 testów bez pominięć, wraz z czterema zestawami budżetowymi. Trwa sekwencja perf i audio.
- Następny krok `Get-Content artifacts/codex-b899-s25/kody-testow.txt`, następnie osobny pytest Gate 3.

- Krok 7. Odbiór offline zakończony. QA/GIS 908, Gate 3 139 (6 pominięć POSIX), perf 288, audio 722 (1 ostrzeżenie Welch). Skopiowano WYNIKI.md i dowody centralnie. Zweryfikowano 86 plików SHA-256 i 16 odnośników. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12 `git merge --no-ff codex-b899-s25`, potem kontrola świeżych High clear i overcast według `C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b899-s25/WYNIKI.md`.

## codex-b900-s25 · B-900

- Krok 1. Przeczytano zasady, raport rundy 248 i ADR 0103. W kodzie Gate 3 i historii gałęzi brak wdrożenia B-900. Raporty centralne opisują odtworzenie i kryterium odbioru.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r248-s25/proba.py' 'artifacts/codex-b900-s25/przed'`.

- Krok 2. Baza f904c20ab odtworzyła 12 przypadków rundy 248 na klatkach 1920 × 1080. W obu pogodach trafiony RGB16 i alfa 65534 błędnie dają kod 0, nietrafiony RGB16 kod 1.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_editor_renders.py`.

- Krok 3. Gate 3 korzysta z natywnego minimum alfy ze wspólnego modułu. Raport rozróżnia skalę 16-bit. Dodano przypadki regresji obu pogód i zależność rasterio w launcherze.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -rs tests/gate3`.

- Krok 4. 85 testów renderów Gate 3 zaliczonych. Sondy przed i po potwierdzają wszystkie 12 zmian lub zachowań werdyktów, par i p50. Diagnostyka 16-bit osiąga 0/65535 lub 65534/65535 przy pokryciu 2/2.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b900-s25/testy.ps1` i obejrzenie obu plansz High.

- Krok 5. Obejrzano obie plansze 764 × 714. Po zmianie panel wadliwy sygnalizuje niepełne krycie, a panel drugiej pogody pozostaje czytelny. Launcher przechodzi parsowanie PowerShell.
- Następny krok po zakończeniu bieżących testów: `Get-ChildItem artifacts/codex-b900-s25 -Filter '*.exit' | Get-Content` i publikacja WYNIKI.md z logami.

- Krok 6. Pełny zestaw Gate 3: 415 zaliczonych, 6 pominiętych z powodu wymogu hosta POSIX. W tej samej sesji na pierwszym planie trwa kolejny zestaw QA/GIS, następnie perf i audio.
- Następny krok: `Get-Content artifacts/codex-b900-s25/qa-gis.log,artifacts/codex-b900-s25/perf.log,artifacts/codex-b900-s25/audio.log -Tail 8` po zakończeniu bieżącego procesu.

- Krok 7. QA/GIS 910, perf 288 i audio 722 z jednym ostrzeżeniem Welch. Wszystkie cztery budżety zielone. WYNIKI.md i dowody skopiowano centralnie. Zweryfikowano 194 plików SHA-256 i 16 linków. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: zebrać świeże High clear i overcast, następnie `git merge --no-ff codex-b900-s25` i powtórzyć kontrolę według `C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b900-s25/WYNIKI.md`.

## codex-b901-s25 · B-901

- Krok 1. Przejrzano reguły, ADR 0080 i 0341, HANDOVER, raport rundy 249, historię oraz kod na `dfbb64177`. Wdrożenie jest otwarte. `load_rgb` nadal konwertuje `I;16` bezpośrednio do RGB, a odcisk duplikatów już używa próbek natywnych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r249-s25/proba.py' artifacts/codex-b901-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r229-s25/dowody/proby/swiatlo/wejscie'`
- Krok 2. Sonda przed zmianą na klatkach High 1920 × 1080 odtworzyła `clip` 100,00%, p50 100,00% i maskę nieba 75,00% w obu pogodach. Kontrolne L8 zwróciło `clip` 0,00%, a obie kopie L8/L16 zostały odrzucone kodem 1.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_light_metrics_b901.py`
- Krok 3. Dodano regresję sprawdzającą wszystkie 65 536 próbek L16 i równość po skalowaniu. Przed poprawką test wykazał 65 406 błędnych próbek w pierwszym kanale RGB (kod 1).
- Następny krok: poprawić `load_rgb`, potem uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_light_metrics_b901.py`.
- Krok 4. `load_rgb` zaokrągla próbki PNG L16 w `uint32` przed powieleniem szarości do RGB i skalowaniem. ADR 0080 opisuje konwersję. Regresja wyczerpująca przechodzi (1/1).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q (Get-ChildItem tests/gis/test_light_metrics_*.py).FullName tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 5. Porównano 10 wywołań CLI na identycznych plikach wejściowych. Osiem poprawnych pełnych JSON odpowiada L8 poza ścieżkami. Obie kopie nadal dają kod 1, obie ścieżki i zachowany raport. Obejrzano PNG przed/po w High clear i overcast, a natywne piksele obu kadrów po zmianie są zgodne z L8.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q (Get-ChildItem tests/gis/test_light_metrics_*.py).FullName tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 6. Pytest przez `wgpy.cmd` zakończył się kodem 0 (342 zaliczone w 98,49 s), w tym cztery wymagane pliki budżetowe, testy natywnego krycia i walidacji PNG. `git diff --check dfbb64177` przechodzi.
- Następny krok po zapisaniu `WYNIKI.md`: `Copy-Item -LiteralPath 'artifacts/codex-b901-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force`.
- Krok 7. Opublikowano `artifacts/codex-b901-s25/WYNIKI.md` z planszami i instrukcją odbioru. Zweryfikowano SHA-256 wszystkich 81 skopiowanych plików. Odbiór offline PASS. Kafle do odświeżenia: 0. Świeże klatki z #12 pozostają UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b901-odbior`, następnie High clear/overcast według WYNIKI.md.

## codex-b902-s25 · B-902

- Krok 1. Raport r250, HANDOVER, historia skryptu i ADR 0074 potwierdzają otwarte wdrożenie. Oba tryby sprawdzają CRS przed odczytem, a geometria siatki pozostaje niesprawdzona.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r250-s25/proba.py' artifacts/codex-b902-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r229-s25/dowody/proby/swiatlo/wejscie'`
- Krok 2. Sonda przed poprawką zwróciła kod 0 i 8 JPEG dla rastra prostokątnego. Odstęp w pionie zmalał ze 160 do 40 px, a pokrycie drogi do 41,3% (N) i 23,8% (E).
- Następny krok: wdrożyć sprawdzenie transformacji przed odczytem i uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.
- Krok 3. Wspólna walidacja siatki działa przed odczytem w obu trybach. Dodano regresje dla prostokąta, obrotu, ścinania i odwróconych osi, wraz z kontrolą SHA-256 publikacji. Test ukierunkowany zaliczył 7 przypadków. ADR 0074 opisuje zmianę.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pytest przez wgpy.cmd zaliczył 170 testów w 77,42 s, w tym cztery pliki budżetowe. Sonda po poprawce daje 0 nowych JPEG przy kodzie 1 dla wszystkich trzech wywołań z prostokątnym rastrem, a wszystkie 8 JPEG kontroli ma identyczne SHA-256.
- Następny krok: złożyć plansze przed/po i obejrzeć `Get-ChildItem artifacts/codex-b902-s25/dowody/*.png`, potem opublikować WYNIKI.md.
- Krok 5. Obejrzano trzy PNG przed/po (High clear, High overcast, pion). Opublikowano WYNIKI.md z kryterium odbioru, propozycją wiersza i dowodami. Kopię 91 plików sprawdzono SHA-256. Kafle do odświeżenia: 0. Świeże kadry #12: UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b902-odbior`, następnie kontrola przed i po integracji według WYNIKI.md.

## codex-b903-s25 · B-903

- Krok 1. Przeczytano reguły, ADR 0060 i 0340, HANDOVER i raport rundy 251. W historii skryptu i raportach brak wdrożenia. Filtr N-2 przepuszcza oba zrzuty, choć Visual QA pomija je przy liczeniu klatek głównych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r251-s25/proba.py' artifacts/codex-b903-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts'`
- Krok 2. Sonda przed poprawką odtworzyła 4/4 kamery dla mieszanych katalogów, kod 2 przy lusterkach po jednej stronie oraz kod 0 dla samych lusterek po obu stronach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_dark_accents.py -k mirror_dumps`
- Krok 3. Dodano regresję CLI w obu trybach. Przed poprawką wszystkie 4 warianty odtworzyły błąd (poprawne i uszkodzone PNG, nazwy standardowe i mieszana wielkość liter).
- Następny krok po wdrożeniu filtra: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py -k mirror_dumps`
- Krok 4. Wspólny filtr N-2 pomija dwie dokładne nazwy zrzutów przed otwarciem pliku. ADR 0060 opisuje wynik dla pustego zestawu. Regresja zaliczona 4/4.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 5. Sonda przed i po użyła 16 kopii o identycznych SHA-256. Pełne metryki obu zestawów i pomiaru pojedynczego są zgodne z kontrolą w obu pogodach. Obejrzano cztery plansze High clear/overcast przed i po.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 6. Pełny zestaw offline przez wgpy.cmd zaliczył 225 testów w 104,42 s (kod 0), w tym cztery wymagane pliki GIS i walidację PNG. `git diff --check d01d81d09` przeszedł.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b903-s25/WYNIKI.md','artifacts/codex-b903-s25/dowody' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b903-s25' -Recurse`
- Krok 7. Opublikowano WYNIKI.md i dowody w katalogu centralnym. SHA-256 zgodny dla 128 plików. Odbiór offline PASS. Kafle do odświeżenia: 0. Świeże kadry #12: UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b903-odbior, następnie High clear/overcast według WYNIKI.md.

## codex-b904-s25 · B-904

- Krok 1. Przeczytano reguły, ADR 0103 i 0111, HANDOVER i raport rundy 252. Kod i historia nie zawierają wdrożenia. Raport publikuje PNG po samej nazwie kamery.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r252-s25/proba.py' artifacts/codex-b904-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b806-s25/wejscia/kontrola/sbs-r200'`
- Krok 2. Sonda przed zmianą opublikowała 8/8 PNG także po podmianach. Po zamianie obu plansz w każdej pogodzie High tylko 4/8 zgadzały się z rekordami. Blokady 0.
- Następny krok: `git diff -- tools/refs/sbs_gate3.py tools/refs/sbs_report.py tools/refs/sbs_report_template.html`
- Krok 3. Zapis SHA-256 przy kompozycji, weryfikacja kopii przed publikacją, blokady w raporcie i status pakietów historycznych. Dodano regresje dla par podstawowych, C i zamiany między pogodami oraz opis w ADR 0111.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py tests/gis/test_sbs_gate3.py tests/gis/test_sbs_pairs.py tests/gis/test_sbs_photometry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 4. Pierwszy pytest zaliczył 329 testów, 5 nowych wariantów A/B próbowało odczytać recenzję pustego wpisu C odziedziczonego z fixture. Usunięto ten wpis z zestawu A/B.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b904-s25/proba.py artifacts/codex-b904-s25/dowody/po 'C:/Users/matma/Documents/Claude/kamion/artifacts' artifacts/codex-b904-s25/dowody/przed`
- Krok 5. Pełny pytest zaliczył 334 testy, w tym cztery pliki budżetowe. Sonda A/B i C uzyskała 8, 6, 4, 4 i 8 publikacji. Obejrzano dwa PNG High. Zawijanie SHA dodano w HTML, po nim testy raportu 82/82 i Chrome 4/4.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b904-s25/WYNIKI.md' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b904-s25'`
- Krok 6. Opublikowano WYNIKI.md i dowody w katalogu centralnym. Zgodne SHA-256 dla 256 plików, wszystkie 15 linki działają. Odbiór offline PASS. Kafle do odświeżenia 0. Świeże kadry #12 UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b904-odbior, następnie odbiór High clear i High overcast według WYNIKI.md.

## codex-b905-s25 · B-905

- Krok 1. Przeczytano reguły, ADR 0211 i 0274, HANDOVER i raport rundy 253. W kodzie wciąż każda niezerowa warstwa trafia do osi pomostów. Nie znaleziono wcześniejszego wdrożenia B-905.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b905-s25/proba.py`
- Krok 2. Sonda przed zmianą odtworzyła 114,5/113,2 m na dolnej jezdni oraz `under/file` powyżej. Standardowy eksport C dał 403 kamery. Zapisano JSON, CSV i logi.
- Następny krok: `git diff -- scripts/map-audit-cameras.py tests/scripts/test_map_audit_cameras.py docs/adr/0211-tunel-plyta-nad-wykopem-dk8.md`
- Krok 3. Oddzielono tunele od osi pomostów, ustawiono jawne `seat=file` dla kamer w tunelu i zachowano regułę B-511 dla prawdziwego pomostu. Dodano regresje eksportu w obu kierunkach i zapis w ADR 0211.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_cameras.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
- Krok 4. Pytest przez wgpy zaliczył 117 testów w 58,25 s (kod 0), w tym cztery wymagane pliki budżetowe GIS.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/map-audit-cameras.py --region bialystok-industrial-c --out artifacts/codex-b905-s25/dowody/po/region-c.json`
- Krok 5. Sonda przed/po potwierdziła parametry tunelu, drogi powyżej i mostu w obu kierunkach. C: 403 → 403 kamery, JSON i CSV zgodne bajtowo. Zapisano parę kamer na grafie Kleeberga i obejrzano plansze A/B oraz archiwalne ujęcia High clear/overcast.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b905-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse`
- Krok 6. Opublikowano WYNIKI.md i dowody. Zgodne SHA-256 dla 84 plików, wszystkie 16 linków działają. Odbiór offline PASS. Kafle do odświeżenia 0. Świeże kadry #12 UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b905-odbior`, następnie pętla High clear/overcast z WYNIKI.md.

## codex-b906-s25 · B-906

- Krok 1. Przeczytano reguły, ADR 0246, HANDOVER i raport rundy 254. W raportach oraz historii skryptu brak wdrożenia. Weryfikator nadal konwertuje `failed` przez `int(... or 0)`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b906-s25/proba.py przed`.
- Krok 2. Sonda przed zmianą wykonała 26 weryfikacji. Brak, null, liczba ujemna, ułamek, 0.0, false i tekst "0" zaliczały przebieg w obu pogodach. Tekst "brak" kończył się kodem 1 i tracebackiem.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_g3_poses.py`.
- Krok 3. Walidacja wymaga nieujemnej liczby całkowitej JSON i zgodności z DONE bieżącego przebiegu. Dodatni licznik nadal dyskwalifikuje. Dodano 26 wariantów regresji CLI i opis w ADR 0246.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_g3_poses.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pytest przez wgpy.cmd zaliczył 242 testy (kod 0), w tym cztery wymagane pliki GIS. Pominięto 6 integracji launchera wymagających hosta POSIX.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b906-s25/proba.py po`.
- Krok 5. Sonda przed/po wykonała 52 weryfikacje CLI. Po poprawce oba poprawne zera dają kod 0, pozostałe 24 przypadki kod 6 z pełnym JSON i po 2 PNG. Zgodne SHA-256 czterech źródłowych kadrów. Obejrzano cztery plansze High clear/overcast przed i po.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b906-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse`.
- Krok 6. Opublikowano WYNIKI.md i dowody centralnie. SHA-256 zgodny dla 219 plików, wszystkie 11 linki działają. Odbiór offline PASS. Kafle do odświeżenia 0. Świeże kadry #12 UNVERIFIED.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b906-odbior`, następnie kontrola High clear i overcast według WYNIKI.md.

## codex-b908-s25 · B-908

- Krok 1. Sprawdzono instrukcje, ADR 0195, GATE-2, HANDOVER, raport rundy 255, historię skryptu i raporty WYNIKI. Brak wdrożenia. Analizator pomija brak kąta lub filtruje wadliwe próbki, więc nie odrzuca śladu.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b908-s25/proba.py przed`.
- Krok 2. Sonda przed poprawką wykazała PASS w 14 przejazdach, w tym 10 z ubytkiem w oknie lub bez kolumny. Wszystkie raporty zapisane z kodem 0.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py`.
- Krok 3. Dodano kontrolę kompletności kąta w oknie obu zestawów, diagnostykę w JSON i Markdown, opis w GATE-2 i 12 wariantów testu CLI z drugim zdrowym przejazdem w tym samym raporcie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Powtórzono sondę dla CSV o zgodnych SHA-256. Po poprawce 10 wadliwych przejazdów daje FAIL, 4 kontrolne zachowują PASS i 4,0°. Kod raportowania 0 we wszystkich 14 uruchomieniach przed i po łącznie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 5. Pełny zestaw weryfikacyjny przez wgpy.cmd, w tym cztery pliki budżetowe GIS, zakończył się wynikiem 289 zaliczonych w 125,95 s i kodem 0.
- Następny krok po obejrzeniu plansz i zapisaniu raportu: `Copy-Item -LiteralPath 'artifacts/codex-b908-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse`.
- Krok 6. Obejrzano cztery plansze High clear/overcast przed i po. Opublikowano WYNIKI.md w katalogu centralnym, sprawdzono SHA-256 96 plików i 13 linków. Odbiór offline PASS. Świeże kadry #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b908-odbior`, następnie kontrola DrivingLab według WYNIKI.md.

## codex-b910-s25 · B-910

- Krok 1. Przeczytano zasady, ADR 0260/0261/0266 i raport rundy 256. HANDOVER, raporty i historia nie pokazują wdrożenia. Parser nadal ocenia `isEditor` po prawdziwości wartości i pomija `platform`.
- Następny krok po przygotowaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b910-s25/proba.py przed`.
- Krok 2. Sonda przed poprawką wykonała 17 ocen CLI. Uzyskano 14 PASS i 3 INVALID. W katalogu z wcześniejszym PASS usunięcie `isEditor` nadal daje PASS. Wszystkie oceny zachowują 5666 klatek i p99 15 ms.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests/test_pc_metrics.py -k win64_provenance`.
- Krok 3. Wdrożono ścisłą kontrolę pojedynczych pól `isEditor` i `platform` w głównym obiekcie. Regresja CLI sprawdza diagnostykę i zastępowanie poprzedniego PASS w obu formatach. Zaktualizowano ADR 0266. Test celowany: 13 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pełny zestaw `tools/pcperf/tests` i cztery wymagane pliki GIS przez wgpy.cmd: 851 zaliczonych, 129,24 s, kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b910-s25/proba.py po`.
- Krok 5. Sonda przed/po wykonała 34 oceny. Po poprawce 3 PASS i 14 INVALID. Wcześniejszy PASS zastępują świeże JSON i Markdown, a wszystkie oceny zachowują 5666 klatek i p99 15 ms. Obejrzano cztery plansze High clear/overcast z archiwalnym kadrem i aktualnymi wynikami CLI.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b910-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse`.
- Krok 6. Opublikowano WYNIKI.md z dowodami w centralnym katalogu zadania. Zweryfikowano SHA-256 282 plików i 14 odnośników. Odbiór offline PASS. Świeże kadry i pomiar #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok lidera po publikacji #12: `pwsh scripts/pc-metrics.ps1 -Exe $exe12 -Scene knyszyn-w -Tier High -Fps 60 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany -OutDir $oryginal`, następnie ocena kopii i visual-QA według WYNIKI.md.

## codex-b912-s25 · B-912

- Krok 1. Przeczytano zasady, raport rundy 257 i ADR 0010/0245. HANDOVER, raporty i historia nie pokazują wdrożenia. Gate3Audit klasyfikuje każdą instancję najwyżej raz po trafieniu. Raport sprawdza sumy prototypów i zakres chybień, lecz przyznaje wyjątki bez sprawdzenia sumy usterek względem trafień.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_ground_coverage.py -k instance_defects_fit_ground_hits`.
- Krok 2. Regresja CLI przed poprawką: cztery sprzeczne zestawy nadal dają kod 0, obie poprawne kontrole przechodzą. Testy podstawiają starszy PASS w obu formatach i sprawdzają oba kadry High.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_ground_coverage.py`.
- Krok 3. Dodano sprawdzenie sumy uniesionych i zagłębionych instancji przed rozpatrzeniem wyjątków. JSON i Markdown zawierają liczniki. Testy osadzenia: 51 zaliczonych, 17,83 s.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pełny zestaw Gate 3 i cztery wymagane pliki budżetowe GIS: 534 zaliczone, 6 pominiętych, 189,09 s, kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b912-s25/proba.py artifacts/codex-b912-s25/dowody/sonda`.
- Krok 5. Sonda przed i po wykonała 16 ocen CLI. Cztery sprzeczne zestawy zmieniły PASS/0 na FAIL/1. Uzasadnione wyjątki 2/2, pusta grupa, słupek i suma prototypów dały oczekiwane wyniki. Obejrzano cztery plansze High clear/overcast. Oba wejściowe PNG są zgodne bajtowo we wszystkich ocenach.
- Następny krok po zapisaniu WYNIKI.md: `Copy-Item -Path 'artifacts/codex-b912-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b912-s25' -Recurse -Force`.
- Krok 6. Opublikowano WYNIKI.md z planszami i dowodami. Zweryfikowano SHA-256 174 plików oraz 16 odnośników. Odbiór offline PASS. Świeże kadry i audyt na imporcie #12 UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b912-odbior`, następnie audyt i visual-QA według WYNIKI.md.

## codex-b914-s25 · B-914

- Krok 1. Przeczytano reguły, rundę 258 i ADR 0195. HANDOVER, raporty i historia kodu potwierdzają B-823/B-908. B-914 jest otwarte. Dopasowanie promienia dostaje `x` i `z` bez kontroli skończoności.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py -k circle_position`.
- Krok 2. Dodano regresje CLI. Na bazie sprzed poprawki wszystkie 8 przypadków kończy się błędem procesu w 5,05 s, w tym ponowna publikacja i przejazd 40 t.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py`.
- Krok 3. Dodano walidację pozycji przed dopasowaniem promienia oraz opis w ADR 0195. Diagnostyka korzysta z oryginalnej treści CSV. Pozostałe kontrole, w tym przegub, są nadal oceniane. Dopasowano asercję testu do istniejącego zapisu Markdown.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate12_telemetry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Sonda przed i po porównała SHA-256 dla 7 par wejść. Przy 6 usterkach kod zmienił się z 1 na 0, liczba świeżych raportów z 0 na 2. Kontrola zachowała 50,00 m. Obejrzano cztery plansze High clear/overcast z archiwalnym tłem DrivingLab.
- Następny krok po zakończeniu pytest: `Get-Content artifacts/codex-b914-s25/dowody/pytest.log -Tail 10` i publikacja WYNIKI.md.
- Krok 5. Pytest: 297 zaliczonych w 123,09 s, kod 0. Zestaw objął Gate 1–2 (B-823/B-908) i cztery wymagane pliki GIS. Opublikowano WYNIKI.md z planszami i dowodami. Zweryfikowano SHA-256 130 plików i 15 odnośników. Odbiór offline PASS. Player #12 i świeże kadry UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: `& $exe12 -scene DrivingLab -autopilot circle50 -speed 40 -trailer solo -telemetry 1`, następnie ocena oryginałów i kopii oraz visual-QA według WYNIKI.md.

## codex-b917-s25 · B-917

- Krok 1. Przeczytano reguły, rundę 259 i ADR 0074. HANDOVER, raporty i historia kodu potwierdzają B-853/B-913, ale B-917 jest otwarte. Oba tryby konwertują współrzędne bez kontroli skończoności.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py -k camera_coordinates`.
- Krok 2. Dodano regresje obejmujące oba tryby, obie kolejności i pięć pól liczbowych. Na bazie sprzed poprawki wszystkie 24 próby nie spełniają kontraktu (3,47 s).
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py`.
- Krok 3. Wspólna walidacja wiersza pomija wadliwą kamerę przed obliczeniami. Sprawdza E/N/heading_deg w obu trybach, a lat/lon w montażu drogowym. Uzupełniono ADR 0074.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pytest: 213 zaliczonych w 70,79 s, kod 0. Sonda przed/po: 4 pary kontrolne i 24 pary mutacji, zgodność bajtowa poprawnych JPEG. Obejrzano cztery PNG High clear/overcast z archiwalnym kadrem i syntetycznym ortofoto.
- Następny krok po zapisaniu WYNIKI.md: `Copy-Item -Path 'artifacts/codex-b917-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b917-s25' -Recurse -Force`.
- Krok 5. Opublikowano WYNIKI.md z obrazami, pomiarami i proponowanym wierszem backlogu. W kopii centralnej sprawdzono SHA-256 210 plików i cele 13 odnośników. Odbiór offline PASS. Świeże kadry #12 UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12 i sprawdzeniu PHONE_RUN: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b917-odbior`, następnie visual-QA i kontrola partii według WYNIKI.md.

## codex-b918-s25 · B-918

- Krok 1. Przeczytano reguły, rundę 260 i ADR 0240. HANDOVER, raporty i historia kodu potwierdzają B-701/B-844/B-889. B-918 pozostaje otwarte: POSITION i indices są używane jako indeksy listy przed walidacją.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/rendering/test_thin_shadow_audit.py -k accessor_reference`.
- Krok 2. Dodano 11 regresji z poprawnym przebiegiem i ponowieniem na tej samej ścieżce raportu. Przed poprawką 11 prób nie spełnia kontraktu (2,57 s).
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/rendering/test_thin_shadow_audit.py`.
- Krok 3. Wspólna kontrola typu i zakresu odwołań działa przed odczytem akcesora; brak POSITION trafia do istniejącej ścieżki invalid_geometry. Zaktualizowano ADR 0240.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/rendering/test_thin_shadow_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 4. Pytest: 288 zaliczonych w 79,35 s, kod 0, w tym wszystkie cztery wymagane pliki GIS. Sonda CLI przed i po: 11 błędnych odwołań daje kod 2 i 0 prototypów. Trzy poprawne próbki i lokalne street_props.glb zachowały raporty bajtowo. Obejrzano cztery plansze PNG High clear/overcast z archiwalnym tłem.
- Następny krok po zapisaniu WYNIKI.md: `Copy-Item 'artifacts/codex-b918-s25/*' 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b918-s25' -Recurse -Force`.
- Krok 5. Opublikowano WYNIKI.md z dowodami i instrukcją odbioru. W kopii centralnej zweryfikowano SHA-256 114 plików i cele 13 odnośników. Odbiór offline PASS. Świeże kadry #12 UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b918-s25/WYNIKI.md'` i uruchomienie kontroli na przypiętej bibliotece oraz istniejącym imporcie.

## codex-b920-s25 · jednoznaczność zakończenia procesu PC

- Krok 1. Przeczytano zasady, raport rundy 261 i ADR 0266. HANDOVER, archiwum raportów oraz kod potwierdzają otwarte B-920. W parserze zwykły odczyt JSON zachowuje ostatnią wartość powtórzonego pola.
- Następny krok po przygotowaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b920-s25/proba.py przed`.

- Krok 2. Sonda przed zmianą potwierdziła 7/9 powielonych deklaracji z kodem 0 i kwalifikacją do bramki, przy 5666 klatkach po rozgrzewce i p99 15,0 ms we wszystkich próbach.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py`.

- Krok 3. Wykryto powtórzenia nazw na głównym poziomie metadanych. Raporty JSON i Markdown publikują bieżący INVALID ze skrótami wejść. Zaktualizowano ADR 0266. Pytest tools/pcperf/tests: 792 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b920-s25/proba.py po`.

- Krok 4. Po poprawce 9/9 powtórzeń dało świeży INVALID i kod 2. Wszystkie 6 kontroli zachowało identyczny JSON. Obejrzano cztery plansze High clear/overcast i porównano piksele tła w obu parach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Cztery wymagane pliki testów GIS: 77 zaliczonych, kod 0.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`.

- Krok 6. Pytest z katalogu `tools/perf`: 288 zaliczonych, kod 0.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 7. Audio przez test-audio.ps1: 722 zaliczone, jedno ostrzeżenie Welch z istniejącego testu. Osobna próba CLI przez wgpy.cmd, z powtórzeniem obu pól i ponowieniem na tym samym --out, zastąpiła PASS werdyktem INVALID i dała kod 2.
- Następny krok po zapisie raportu: `Copy-Item -LiteralPath 'artifacts/codex-b920-s25' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts' -Recurse -Force`.

- Krok 8. Raport WYNIKI.md, sonda, logi i PNG skopiowano do centralnych artefaktów. Sprawdzono skróty kopii i wszystkie odsyłacze. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b920-s25`, potem próba kopii pomiaru PC oraz kontrola High clear/overcast według WYNIKI.md.

## 2026-12-10 — B-922 (codex-b922-s25)
- Krok 1. Audyt kodu i raportów potwierdził otwartą lukę. Sonda przed zmianą dała po 3 fałszywe zaliczenia na pogodę, przy 1 PNG na próbę.
- Następny krok po wdrożeniu porównania liczników: `pwsh -NoProfile -File artifacts/codex-b922-s25/proba.ps1 po`.

- Krok 2. Weryfikator porównuje trzy liczniki DONE bieżącego runu i podaje numery linii. Po zmianie wszystkie 8 sprzecznych prób odrzucono przy 1 PNG na próbę. Pytest Gate 3 — 193 zaliczone, 6 pominiętych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Budżety GIS 77/77, .NET 17/17 i perf 288/288. Na obejrzanych archiwalnych kadrach High clear i overcast wyniki 0/0/6 → 0/6/6, 1 PNG na próbę.
- Następny krok po zakończeniu testów audio: `Get-Content artifacts/codex-b922-s25/pytest-audio.log -Tail 10`, uzupełnić WYNIKI i skopiować artefakty do katalogu centralnego.

- Krok 4. Audio 722/722 z jednym ostrzeżeniem Welch. Raport WYNIKI.md i dowody skopiowane do centralnych artefaktów codex-b922-s25 i sprawdzone przez SHA-256. Kafle do odświeżenia — 0.
- Następny krok dla lidera po publikacji #12 i zajęciu slotu: `pwsh scripts/g3-poses.ps1 -Exe $developmentExe -Tier High -Only 1 -Lighting clear,overcast`. Weryfikacja oryginału i dwóch kopii logu według WYNIKI.md.

## 2026-12-10 — B-925 (codex-b925-s25)
- Krok 1. Audyt ADR 0291, HANDOVER i raportu rundy 263 oraz próba CLI potwierdziły lukę. Ponowna analiza dała D3D12 2/2, kod 0. Z jednym śladem i z kopią JSON było 1/2, kod 2.
- Następny krok po wdrożeniu deduplikacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_d3d_summary.py`.

- Krok 2. Plan liczy parę SHA-256 plików wejściowych raz, zachowuje regułę B-547 dla archiwów oraz porównuje konfigurację każdego ważnego katalogu. Zaktualizowano ADR 0291. Pytest d3d-summary: 368 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda przed/po potwierdziła pięć wariantów. Dwie kolejności ponownej analizy: D3D12 2/2 i kod 0 → 1/2 i kod 2. Niezależna próba: 2/2 i kod 0 z widocznym FAIL. Obejrzano oba PNG z CLI.
- Krok 3, testy. D3D i analizator PC 626/626, GIS 77/77, perf 288/288, audio 722/722 z ostrzeżeniem Welch.
- Następny krok po zapisie raportu: Copy-Item -Path 'artifacts/codex-b925-s25/*.txt','artifacts/codex-b925-s25/*.png','artifacts/codex-b925-s25/*.log','artifacts/codex-b925-s25/WYNIKI.md' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b925-s25' -Force.

- Krok 4. Raport WYNIKI.md, logi oraz PNG opublikowano w centralnym katalogu `artifacts/codex-b925-s25`. Skróty 18 kopii i wszystkie odsyłacze sprawdzono. Kafle do odświeżenia — 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b925-s25`, potem `& $wg -X utf8 -B scripts/d3d-summary.py $paraAB --expect 60=2` dla zestawu niezależnego i ponownej analizy według WYNIKI.md.

### codex-b924-s25 · B-924

- Krok 1. Przeczytano zasady, ADR 0060, raport rundy 263 i HANDOVER. B-898 sprawdza kolejność i liczbę bloków tRNS. Wspólny walidator nadal pomija długości danych i obecność kanału alfa.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b924-s25/proba.ps1 przed`.

- Krok 2. Próba na kadrach archiwalnych potwierdziła 6/6 wadliwych wejść z kodem 0, stanem complete i 2+2 kadrami. Osiem kontroli dało ten sam stan.
- Następny krok po wdrożeniu kontroli tRNS: `pwsh -NoProfile -File artifacts/codex-b924-s25/proba.ps1 po`.

- Krok 3. Wspólny walidator sprawdza długość tRNS dla szarości, RGB i palety oraz odrzuca blok przy własnym kanale alfa. Dodano regresje struktury i pełnego krycia.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b924-s25/proba.ps1 po` i pytest przez wgpy.cmd.

- Krok 4. Włączono main do codex-b924-s25. W STATUS.md zachowano wpisy B-925 i B-924.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b924-s25/proba.ps1 po`.

- Krok 5. Na tych samych wejściach offline 6/6 wadliwych wariantów po zmianie zwraca `2 / incomplete / 2+1`, a 8/8 kontroli `0 / complete / 2+2`. Obejrzano cztery plansze High clear i overcast. Uzupełniono ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 6. GIS 77/77 i perf 288/288. Nowy test krótkiej tablicy alfa ujawnił istniejące ostrzeżenie Pillow dla samych jawnych alf 255. Próbka podaje teraz przezroczystość jedynego nieużywanego wpisu, a użyte indeksy korzystają z domyślnej alfy 255.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py`.

- Krok 7. Format i N-2 165/165, osobny przebieg zacieków 90/90, audio 722/722 z ostrzeżeniem Welch. Powtórzono próby po przygotowaniu wejść z czterech oryginałów o potwierdzonym SHA-256. Porównania oryginałów dały 0 i `complete / 2+2` w obu pogodach.
- Następny krok: `Get-Content artifacts/codex-b924-s25/pytest-png.log -Tail 10`, uzupełnić raport o wynik kontroli pozostałych odbiorców walidatora i skopiować dowody.

- Krok 8. Raport, źródła, sonda i plansze trafiły do centralnych artefaktów `codex-b924-s25`. Zweryfikowano 140 kopii przez SHA-256 i 18 odsyłaczy. Części obrazowe plansz przed i po mają identyczne piksele.
- Następny krok: `Get-Content artifacts/codex-b924-s25/pytest-png.log -Tail 10` po zakończeniu rozszerzonego przebiegu, następnie zaktualizować raport.

- Krok 9. Rozszerzony przebieg uruchomiony przed korektą próbki dał 1312 zaliczonych, 6 pominiętych i 3 niepowodzenia. Obie próby palety przeszły po korekcie, a przypadek zacieków zakończony kodem Windows przeszedł w komplecie i pojedynczo. Raport zawiera wyniki i polecenia odbioru na istniejącym imporcie. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b924-s25`, potem kontrola High clear i overcast według `artifacts/codex-b924-s25/WYNIKI.md`.

## codex-b926fix-s25 — izolacja testów kamer B-926

- Krok 1. Raport B-926 potwierdza wdrożenie eksportera, bez poprawki izolacji. Reprodukcja GIS → kamery: 42 zaliczone, 18 błędów. Przyczyna: sesyjny autouse GIS utrzymuje `GAMEPLAY_LANE_WIDEN_M=0` w współdzielonym module `roads.standards` poza testami GIS.
- Następny krok: `git diff -- tests/gis/conftest.py tests/gis/test_route_links_s23.py` po ograniczeniu sesyjnego trybu pomiarowego do jawnych operacji.

- Krok 2. Zastąpiono sesyjny autouse jawnym kontekstem dla geometrii bez poszerzenia. Fixture pomostów używa go tylko podczas obliczeń, a kontrola `generated_world` sprawdza też przywrócenie ustawienia D94.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_effective_graph_readers.py tests/scripts/test_map_audit_cameras.py`.

- Krok 3. Obie kolejności GIS i kamer: po 60 zaliczonych. Osobno: kamery 41, GIS 19, arkusze 136. Obejrzano PNG z pomiarem syntetycznym 1,375 → 1,500 m.
- Następny krok: `Get-Content artifacts/codex-b926fix-s25/po-budzety.log,artifacts/codex-b926fix-s25/po-gis-d94.log -Tail 4`, potem zapisać `WYNIKI.md`.

- Krok 4. Budżety GIS 77/77. Dodatkowy przebieg z D94, Putry i kamerami 100/100. Skopiowano raport i dowody do centralnych artefaktów i sprawdzono sumy SHA-256. Kafle do odświeżenia: 0. Unity High clear i overcast: UNVERIFIED.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b926fix-s25`, potem kontrola High clear i overcast na istniejącym imporcie C według `artifacts/codex-b926fix-s25/WYNIKI.md`.

## codex-b930-s25 — B-930, granice zegarów atrybucji D69

- Krok 1. Sprawdzono instrukcje, ADR 0333, HANDOVER i raporty. Runda 266 dokumentuje reprodukcję, a bieżący kod nadal odejmuje przesunięcie w float.
- Następny krok: `git diff -- tools/pcperf/pacing_attribution.py tools/pcperf/tests/test_pacing_attribution.py` po wdrożeniu wspólnej arytmetyki zegara.

- Krok 2. Dekodowanie zegarów i porównania atrybucji używają tych samych dokładnych wartości dziesiętnych. Dodano regresje obu CSV, krańców okna, granicy 2,5 s i kolejności poniżej rozdzielczości float. Testy atrybucji: 273 zaliczone.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Uruchomiono analizator z 2839e5f7d i po zmianie na tych samych CSV. Oba formaty zmieniają 12/1 → 13/0 na końcu próbki. Równa luka 2,5 s zmienia liczniki pokrycia z 1/0 na 2/1. Obejrzano cztery PNG z dołączonymi archiwalnymi kadrami High.
- Następny krok: `Get-Content artifacts/codex-b930-s25/pytest-audio.log -Tail 10`, uzupełnić WYNIKI.md i opublikować dowody lokalnie.

- Krok 4. Odbiór offline zaliczony: PCPerf 820, bramki budżetowe GIS 77, tools/perf 288, audio 722 z jednym ostrzeżeniem Welch. Raport i dowody skopiowano do centralnych artefaktów (124 pliki zweryfikowane SHA-256, 17 odsyłaczy). Świeże High clear/overcast i przejazd #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b930-s25`, potem przeliczyć zapisane CSV jednego przejazdu High według `artifacts/codex-b930-s25/WYNIKI.md`.

## codex-b932-s25 — B-932, wyniki sprzątania artefaktów

- Krok 1. Sprawdzono instrukcje, HANDOVER, kod i raporty. Runda 267 dokumentuje reprodukcję, a bieżący skrypt nadal liczy nieudane usunięcia. Pozycja B-932 nie wskazuje ADR.
- Następny krok: `git diff -- scripts/cleanup-artifacts.py tests/scripts/test_cleanup_artifacts.py` po oddzieleniu planu od wykonania.

- Krok 2. Bieżące wykonanie rozlicza oba rodzaje plików po `unlink()`. Dodano regresje blokady Windows dla pliku ogólnego i APK oraz zniknięcia po planie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_cleanup_artifacts.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy sprzątania 23 zaliczone, 1 pominięty. Sonda Windows pod blokadą wykazała 2 zgłoszone pliki i kod 0 przed zmianą oraz 1 usunięty (7 B), 1 błąd i kod 1 po zmianie. Obejrzano cztery PNG z kontekstem archiwalnym.
- Następny krok: `Get-Content artifacts/codex-b932-s25/pytest-gis.log,artifacts/codex-b932-s25/pytest-audio.log,artifacts/codex-b932-s25/pytest-perf.log -Tail 10` i zakończyć raport.

- Krok 4. Odbiór offline zaliczony. Sprzątanie 23 + 1 pominięty, GIS 77, tools/perf 288, audio 722 z jednym ostrzeżeniem Welch. Raport i 12 plików dowodowych skopiowano do centralnych artefaktów i sprawdzono SHA-256. Świeże Unity High clear i overcast: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b932-s25`, potem powtórzyć sondę Windows komendą z `artifacts/codex-b932-s25/WYNIKI.md`.

## codex-b934-s25 — B-934, licznik klatek ponad 100 ms

- Krok 1. Sprawdzono instrukcje, ADR 0291, HANDOVER i raporty. Jedyny wpis w raportach to sonda rundy 268. Bieżący kod nadal czyta licznik bez walidacji.
- Następny krok: `git diff -- scripts/d3d-summary.py tests/scripts/test_d3d_summary.py docs/adr/0291-d3d11-domyslne-windows.md` po wdrożeniu kontroli.

- Krok 2. Plan A/B sprawdza typ i zakres licznika, zgodność z maksimum i udziałem oraz powielenia kluczy. Brak metryki daje UNVERIFIED. Testy zestawienia 394/394.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Sonda 11 par przed i po potwierdziła 7 odrzuceń i 4 zachowane pary. Obejrzano cztery plansze High clear i overcast z kadrami archiwalnymi.
- Następny krok: `Get-Content artifacts/codex-b934-s25/pytest-gis.log,artifacts/codex-b934-s25/pytest-audio.log,artifacts/codex-b934-s25/pytest-perf.log -Tail 6`, potem opublikować WYNIKI.md.

- Krok 4. Odbiór offline zaliczony. D3D 394, GIS 77, tools/perf 298, audio 722 z jednym ostrzeżeniem Welch. Raport i dowody skopiowano do centralnych artefaktów i sprawdzono 80 plików SHA-256 oraz 13 odsyłaczy. Świeże Unity High clear/overcast i przejazd #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b934-s25`, potem uruchomić sondę odbiorczą z `artifacts/codex-b934-s25/WYNIKI.md`.

## codex-b936-s25 — B-936, typ znacznika przejazdu

- Krok 1. Sprawdzono instrukcje, ADR 0074, 0229, 0231 i 0262, HANDOVER oraz raporty. Runda 269 odtworzyła błąd, a eksporter nadal używa prawdziwości wartości w Pythonie.
- Następny krok po dodaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py -k no_standalone_start`.

- Krok 2. Dodano regresję dziewięciu typów wejścia w trzech trybach oraz trzy poprawne kontrole na stacji 90 m. Przed poprawką 27 oczekiwanych niepowodzeń i 3 poprawne kontrole.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py`.

- Krok 3. Eksporter sprawdza typ JSON znacznika przed wyborem startu i zapisem. Dopisano kontrakt do ADR 0231. Katalog i kontrola startu: 320 testów zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b936-s25/proba.py`, po zapisaniu sondy na kopiach danych.

- Krok 4. Sonda 90 wywołań przed/po potwierdziła 27 odrzuceń złego typu po poprawce. Wszystkie odrzucenia zachowały SHA-256. GIS 77, tools/perf 298, audio 722 z jednym ostrzeżeniem Welch. Obejrzano cztery plansze High clear i overcast na kadrach archiwalnych.
- Następny krok: `Get-Content artifacts/codex-b936-s25/WYNIKI.md` po zapisaniu raportu, następnie skopiować dowody do centralnych artefaktów i sprawdzić SHA-256.

- Krok 5. Opublikowano WYNIKI.md z kryterium offline, propozycjami wierszy i kontrolą lidera. Zweryfikowano SHA-256 13 plików oraz 13 odsyłaczy. Świeże Unity i menu Win64: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b936-s25`, potem powtórzyć sondę i sprawdzić menu według WYNIKI.md.

## codex-b938-s25 — B-938, chronologia raportu SBS

- Krok 1. Sprawdzono instrukcje, ADR 0103 i 0111, HANDOVER, historię i raporty. Runda 270 odtworzyła błąd. Kod nadal porządkuje tekstowo znaczniki czasu.
- Następny krok po wdrożeniu poprawki: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.

- Krok 2. Raport porównuje UTC do 100 ns, a nieustalona chronologia wstrzymuje trend i zachowuje plansze. Dodano regresje. Testy SBS 276/276.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy budżetowe GIS 77/77, tools/perf 298/298, audio 722/722 z jednym ostrzeżeniem Welch. Wszystkie trzy zestawy zwróciły kod 0.
- Następny krok po zapisaniu sondy: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b938-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r270-s25'`.

- Krok 4. Sonda CLI zaliczyła 12 wywołań, w tym odwrócone wejścia, różnicę 100 ns oraz brak czasu, błędny czas i remis. Obejrzano cztery PNG High clear/overcast przed i po.
- Następny krok: `Get-Content artifacts/codex-b938-s25/WYNIKI.md` po zapisaniu raportu, potem skopiować artefakty i sprawdzić SHA-256.

- Krok 5. Opublikowano WYNIKI.md, propozycje wpisów i instrukcję odbioru. Sprawdzono JS w dwóch raportach, 15 odsyłaczy i SHA-256 30 plików. Świeże Unity High clear/overcast na #12 pozostaje UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b938-s25`, potem kontrola według WYNIKI.md.

- B-940, krok 1. Sprawdzono gałąź, HANDOVER, raporty i walidator. Jedyny raport z B-940 to runda 271. PLTE dla typów 0 i 4 nie jest sprawdzane.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b940-s25/proba.py przed` po zapisaniu sondy.

- B-940, krok 2. Próba bazowa zakończona: 18 wywołań CLI. Wszystkie 4 podmiany L/LA z paletą miały kod 0 i pokrycie 2/2. Wadliwe CRC wykryto w obu pogodach.
- Następny krok po dopisaniu testów: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_png_structure.py -k grayscale`.

- B-940, krok 3. Regresja odtworzona w pytest dla wszystkich 7 par typu i głębi. Poprawne szare PNG i diagnostyka uszkodzonego CRC przeszły przed ostatnią asercją.
- Następny krok po poprawce: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_png_structure.py tests/scripts/test_dark_accents.py`.

- B-940, krok 4. Walidator odrzuca PLTE dla typów 0 i 4 po sprawdzeniu CRC. Dodano aneks ADR 0060. Pakiet testów walidatora i jego klientów: 709/709.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b940-s25/proba.py po`.

- B-940, krok 5. Po zmianie 18/18 prób CLI, w tym 4/4 wadliwych podmian odrzuconych z kodem 2. Obejrzano cztery plansze High clear/overcast przed i po.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- B-940, krok 6. Cztery wskazane zestawy budżetowe GIS: 77/77, kod 0.
- Następny krok: `Push-Location tools/perf; try { & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider } finally { Pop-Location }`.

- B-940, krok 7. Testy uruchomione z katalogu tools/perf: 298/298, kod 0.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- B-940, krok 8. Testy audio: 722/722, kod 0. Welch zgłosił jedno ostrzeżenie o dopasowaniu rozmiaru okna do długości próbki.
- Następny krok po zapisaniu raportu: `Get-Content artifacts/codex-b940-s25/WYNIKI.md`, następnie kopia dowodów i porównanie SHA-256.

- B-940, krok 9. Opublikowano WYNIKI.md z czterema obejrzanymi planszami i instrukcją odbioru Unity. Sprawdzono 17 linków oraz SHA-256 158 plików po skopiowaniu dowodów. Odbiór offline PASS. Kafle 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b940-s25`, potem kontrola Unity według WYNIKI.md.

- B-942, krok 1. Sprawdzono instrukcje, ADR 0266/0276/0291, HANDOVER i raporty. Na bieżącej gałęzi odtworzono wszystkie sześć prób rundy 272. Przesunięcie VRAM daje PASS/0, trzy inne wadliwe wejścia FAIL/1.
- Następny krok: `rg -n 'def _read_csv|except AmbiguousPlayerMetadata' tools/pcperf/pc_metrics.py`, następnie walidacja szerokości i regresje CLI.

- B-942, krok 2. Wspólny czytnik trzech CSV odrzuca złą szerokość przed odczytem metryk. CLI publikuje INVALID i zastępuje ewentualny stary PASS. 17/17 prób ukierunkowanych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tools/pcperf/tests tests/dist/test_pc_metrics_outdir.py tests/dist/test_pc_metrics_resume.py`.

- B-942, krok 3. Sonda przed/po: cztery wadliwe wejścia dają INVALID/2 i bramkę false, poprawne zachowują FAIL/1 dla 6000 MB oraz PASS/0 dla 3000 MB. Testy PC i integracji CLI: 835/835.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- B-942, krok 4. Cztery wskazane zestawy budżetowe GIS: 77/77, kod 0.
- Następny krok: `Push-Location tools/perf; try { & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider } finally { Pop-Location }`.

- B-942, krok 5. Zestaw uruchomiony z tools/perf: 298/298, kod 0.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- B-942, krok 6. Testy audio: 722/722, kod 0. Welch zgłosił jedno ostrzeżenie o dopasowaniu rozmiaru okna do długości próbki.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b942-s25/plansze.py C:/Users/matma/Documents/Claude/kamion/artifacts`, następnie oględziny czterech PNG.

- B-942, krok 7. Obejrzano cztery PNG High clear/overcast. Poprawne raporty JSON przed i po mają identyczne SHA-256. Opublikowano WYNIKI.md i dowody. Sprawdzono 101 skopiowanych plików po SHA-256 oraz 12 linków. Kafle 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b942-s25`, następnie powtórzenie pomiaru High/60 według WYNIKI.md.

- B-944, krok 1. Brak wdrożenia w kodzie, HANDOVER i raportach; na archiwach oba L16 dają p50 100%, sigma 0, kod 0.
- Następny krok po wdrożeniu i dopisaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/scripts/test_hedge_metrics.py`.

- B-944, krok 2. PNG L16 zaokrąglany w pomiarze, odcisk pozostaje natywny; 45 testów żywopłotu zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, następnie porównanie archiwalnych raportów przed/po.

- B-944, krok 3. Wszystkie raporty równoważnych kadrów zgodne po zmianie; RGB bez regresji. GIS 77/77, perf 298/298, audio 722/722. Obejrzano cztery plansze High; opis i dowody w `artifacts/codex-b944-s25/WYNIKI.md`. Kafle: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b944-s25`, potem kontrola Unity według WYNIKI.md.

- B-946, krok 1. Kod, HANDOVER i raporty potwierdzają brak wdrożenia. Sonda na archiwalnym High clear/overcast odtworzyła 0% natywnie i 100% po skalowaniu dla wzoru 1920 px, z błędnym kodem 0.
- Następny krok po wdrożeniu i dopisaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_static_audit_cli.py tests/gis/test_light_metrics_b592.py tests/gis/test_light_metrics_b658.py`.

- B-946, krok 2. Tryb ścisły ogranicza pokrycie wspólną maską natywnego nasycenia i czerni. Regresje progu 50% oraz 50% plus jeden piksel i wcześniejsze kontrole przeszły: 117/117.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestawy perf i audio oraz archiwalna kontrola High.

- B-946, krok 3. GIS 77/77. Sonda porównała 24 przebiegi przed/po na archiwalnym High i potwierdziła poprawne mediany oraz odrzucenie obu rozmiarów wzoru. Obejrzano obie plansze PNG.
- Następny krok: `Get-Content artifacts/codex-b946-s25/testy-perf.log,artifacts/codex-b946-s25/testy-audio.log -Tail 4`, następnie publikacja i weryfikacja WYNIKI.md.

- B-946, krok 4. Perf 298/298, audio 722/722 z jednym ostrzeżeniem okna Welch. Raport i dowody opublikowano, 102 pliki sprawdzono po SHA-256, 11 odnośników prowadzi do dowodów. Kafle 0, Unity 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b946-s25` i kontrola High clear/overcast według `artifacts/codex-b946-s25/WYNIKI.md`.

- B-947, krok 1. Kod, HANDOVER i raporty potwierdzają brak wdrożenia. Sonda przed zmianą odtworzyła po 0 niebiałych pikseli z 518 400 w miniaturze L16 dla High clear i overcast. Dowody w `artifacts/codex-b947-s25/przed/`.
- Następny krok po poprawce dekodera: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py`.

- B-947, krok 2. Dekoder zaokrągla PNG16 przed publikacją JPEG. Przebieg audytu i czterech zestawów budżetowych zaliczył 222 testy, w tym montaż z lokalnym GeoTIFF i kontrolę natywnej tożsamości. Usunięto przestarzałe wywołanie Pillow z asercji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b947-s25/porownaj.py artifacts/codex-b947-s25`, potem oględziny obrazów i końcowe testy.

- B-947, krok 3. Obejrzano oba PNG przed/po. Dla pary L16 High clear liczby niebiałych pikseli po zmianie to 518 399 / 518 396, a dla overcast 518 376 / 518 373. Skróty JPEG RGB8 przed i po są identyczne.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestawy perf i audio.

- B-947, krok 4. Audyt i GIS 222/222, perf 298/298, audio 722/722 z jednym ostrzeżeniem okna Welcha. Opublikowano WYNIKI.md i dowody, zweryfikowano 153 kopie po SHA-256 i 8 odnośników. Unity i kafle: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b947-s25`, potem kontrola High clear/overcast według `artifacts/codex-b947-s25/WYNIKI.md`.

- B-948, krok 1. Raport rundy 276, HANDOVER i kod potwierdzają brak poprawki. Sonda na archiwalnym High odtworzyła Y′ 1,000 zamiast 2,000 dla L16 w obu pogodach, przy dwóch ważnych pomiarach i kodzie 0.
- Następny krok po poprawce dekodowania: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_paint_contrast.py`.

- B-948, krok 2. Dekoder mierzy szary kadr PNG16 po zaokrągleniu na uint32, po sprawdzeniu krycia i natywnej sygnatury. Dodano regresje progów, pomiaru, aliasów, kopii i klucza przezroczystości. Zbiorczy pytest trwa.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b948-s25/porownaj.py artifacts/codex-b948-s25` i oględziny dwóch PNG.

- B-948, krok 3. Kontrast i GIS 191/191. Sonda potwierdziła zgodność wyników L8, RGB8, L16 i RGB16 w High clear/overcast. Obejrzano oba PNG, L16 ma Y′ 2,000 w obu pogodach.
- Następny krok: `Push-Location tools/perf`, `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q`, `Pop-Location`, następnie `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- B-948, krok 4. Perf 298/298, audio 722/722 z jednym ostrzeżeniem okna Welcha. Opublikowano WYNIKI.md, zweryfikowano 102 kopie po SHA-256 i 11 odnośników. Unity i kafle: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b948-s25`, potem kontrola High clear/overcast według `artifacts/codex-b948-s25/WYNIKI.md`.

- B-949, krok 1. Kod, HANDOVER i raporty potwierdziły brak wdrożenia. Sonda przed zmianą odtworzyła p10 L16 = 100% wobec L8 = 38,43% (High clear) i 28,63% (High overcast). Oba porównania zwróciły kod 0.
- Następny krok po zmianie pomiaru: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/scripts/test_dark_accents.py`.

- B-949, krok 2. N-2 zaokrągla próbki w uint32 i konwertuje je do RGB8 przed resamplingiem. Dodano regresje czerni, bieli, granic zaokrąglenia oraz kopii i różnicy L8/L16. Uruchomiono zestawy N-2/GIS, perf i audio.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b949-s25/porownaj.py artifacts/codex-b949-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r277-s25/proba.py` i oględziny High clear oraz overcast.

- B-949, krok 3. Sonda na tych samych wejściach potwierdziła równość pełnych statystyk RGB8/L8/L16 oraz kod 2 dla kopii L8/L16. Obejrzano oba PNG. p10 L16 po poprawce 38,43% clear i 28,63% overcast, zamiast 100%. Perf 298/298.
- Następny krok: `Get-Content artifacts/codex-b949-s25/testy-n2-gis.log,artifacts/codex-b949-s25/testy-audio.log -Tail 10`, potem zweryfikować kopie centralnych artefaktów.

- B-949, krok 4. N-2 i GIS 155/155, perf 298/298, audio 722/722 z jednym ostrzeżeniem okna Welcha. Raport i dowody opublikowano, 75 kopii zweryfikowano po SHA-256 i sprawdzono 10 odnośników. Unity i kafle: 0.
- Następny krok lidera po publikacji #12: `git merge --no-ff codex-b949-s25`, potem kontrola High clear/overcast według `artifacts/codex-b949-s25/WYNIKI.md`.

## codex-b950-s25 · szare PNG L16 w Gate 3

- Krok 1. Reguły, ADR 0103, HANDOVER, raporty i historia kodu potwierdzają otwarte B-950. Odcisk i ekspozycja używają konwersji Pillow do RGB.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r278-s25/proba.py' artifacts/codex-b950-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r229-s25/dowody/proby/farba/wejscie'`.

- Krok 2. Sonda bazowa potwierdziła 4 błędne kody 0. Obie ciemne klatki L16 dostały p50 100%, a obie kopie pogód pozostały niewykryte.
- Następny krok po wdrożeniu i dopisaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3/test_editor_renders.py tests/gate3/test_frame_exposure.py`.

- Krok 3. Wdrożono konwersję L16 do RGB8 po kontroli krycia oraz natywny odcisk do obu kontroli kopii. Uaktualniono ADR 0103. Regresje CLI i ekspozycja: 130 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r278-s25/proba.py' artifacts/codex-b950-s25/dowody/po 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r229-s25/dowody/proby/farba/wejscie' --expect fixed`.

- Krok 4. Sonda potwierdziła zgodność wejść we wszystkich 9 parach. Dwa ciemne L16 i dwie kopie pogód wróciły z PASS/0 do FAIL/1. Obejrzano obie plansze High clear/overcast przed i po.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`. Potem perf i audio.

- Krok 5. Pełne zestawy przez wgpy.cmd: Gate 3 i cztery pliki GIS 650 zaliczonych, 6 pominiętych, perf 298 zaliczonych, audio 722 zaliczone z jednym ostrzeżeniem Welch. Wszystkie kody 0.
- Następny krok po zapisie WYNIKI.md: `Copy-Item -Path 'artifacts/codex-b950-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b950-s25' -Recurse -Force`.

- Krok 6. WYNIKI.md, plansze przed i po oraz logi są w centralnych artefaktach. Zweryfikowano SHA-256 181 plików i 17 odsyłaczy. Odbiór Unity #12 pozostaje UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12 i zebraniu klatek bazowych: `git merge --no-ff codex-b950-s25`. Powtórzyć High clear/overcast według WYNIKI.md.

## codex-b951-s25 · szare PNG L16 w kompozycji SBS

- Krok 1. Przeczytano zasady, ADR 0103 i 0111 oraz dowody rundy 279. HANDOVER, centralne raporty, historia pliku i aktualna konwersja Pillow potwierdzają otwarte B-951.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r279-s25/proba.py' artifacts/codex-b951-s25/dowody/przed 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r228-s25/dowody/proby/sbs'`.

- Krok 2. Odtworzono biel L16 w pełnym CLI historycznym w obu pogodach: luma 255,000, L1 histogramów 2,000. Oba trafione klucze tRNS zatrzymały publikację kodem 1.
- Następny krok po wdrożeniu i dopisaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_sbs_gate3.py`.

- Krok 3. Wspólna konwersja Gate 3 i SBS zaokrągla próbki w uint32 po kontroli krycia. Regresje sprawdzają oba tryby, obie pogody, progi zaokrąglenia, SHA i tRNS. Zestaw test_sbs_gate3: 100 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r279-s25/proba.py' artifacts/codex-b951-s25/dowody/po 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r228-s25/dowody/proby/sbs' --expect fixed`.

- Krok 4. Sonda na tych samych wejściach potwierdziła po poprawce zgodność SHA plansz RGB8/L8/L16, L1 0,000 w obu pogodach i odrzucenie tRNS przed publikacją. Obejrzano PNG przed/po High clear i overcast.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gate3 tests/gis/test_sbs_gate3.py tests/gis/test_sbs_photometry.py tests/gis/test_sbs_report.py tests/gis/test_sbs_pairs.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`. Potem perf i audio.

- Krok 5. SBS, Gate 3 i cztery wymagane pliki GIS: 942 zaliczone, 6 pominiętych. Perf z tools/perf: 298 zaliczonych. Audio przez skrypt rundy 16: 722 zaliczone, jedno ostrzeżenie Welcha. Wszystkie kody 0.
- Następny krok po zapisie raportu: `Copy-Item -Path 'artifacts/codex-b951-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b951-s25' -Recurse -Force`.

- Krok 6. WYNIKI.md, PNG i logi opublikowano centralnie. Zweryfikowano SHA-256 137 plików i cele 13 odnośników. Odbiór świeżych klatek Unity #12 pozostaje UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12 i zebraniu klatek bazowych: `git merge --no-ff codex-b951-s25`. Powtórzyć High clear i overcast według WYNIKI.md.

## codex-b952-s25 · kopie kadrów między rolami A/B zacieków

- Krok 1. Przeczytano zasady, raport rundy 280 oraz ADR 0022 i 0196. HANDOVER, centralne WYNIKI.md, historia i kod potwierdzają otwarte B-952. Aktualny indeks RGB obejmuje każdą rolę osobno.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r280-s25/proba.py' 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r155-s25/dowody/zacieki' artifacts/codex-b952-s25/przed`.

- Krok 2. Sonda rundy 280 odtworzyła kod 0 i dwa wiersze przy kopii RGB oraz kryjącym RGBA. `px_ge3` po podmianie wyniósł 168328 (clear) i 308611 (overcast).
- Następny krok po wdrożeniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_runoff_ab.py`.

- Krok 3. Wdrożono odrzucanie kopii między rolami dla różnych ID. Regresje obejmują oba kierunki, RGB/RGBA, wykrywanie automatyczne i jawne, trzecią parę z zerową różnicą oraz natywną precyzję. Pytest A/B: 100 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r280-s25/proba.py' 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r155-s25/dowody/zacieki' artifacts/codex-b952-s25/po --expect fixed`.

- Krok 4. Powtórzono sondę High clear/overcast po poprawce. Kopie RGB/RGBA zwracają kod 1 i 0 wierszy. Pliki stdout kontroli przed i po mają zgodne SHA-256. Obejrzano cztery PNG.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem perf i audio.

- Krok 5. Wszystkie bramki offline zielone. A/B 100, GIS 77, perf 298, audio 722 z jednym ostrzeżeniem Welcha, wszystkie kody 0. Uzupełniono WYNIKI.md o logi i procedurę świeżego odbioru.
- Następny krok: `Copy-Item -Path 'artifacts/codex-b952-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b952-s25' -Recurse -Force`.

- Krok 6. WYNIKI.md i dowody skopiowano do centralnych artefaktów. Zweryfikowano SHA-256 143 plików i cele 15 odnośników. Odbiór świeżych klatek Unity pozostaje UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12 i zebraniu bazy: `git merge --no-ff codex-b952-s25`, następnie sonda High clear/overcast według WYNIKI.md.

## codex-b953-s25

- Krok 1. Sprawdzono zasady, raport rundy 281, ADR 0169/0229/0231/0262/0267, HANDOVER, centralne raporty i historię eksportera. B-953 jest otwarte. Eksporter wciąż konwertuje wartość przez `bool(boundary)`.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r281-s25/proba.py' artifacts/codex-b953-s25/dowody/przed --expect current`.

- Krok 2. Sonda na kopii katalogu 81 regionów odtworzyła 12 → 90 m dla tekstu `"false"` i liczby `1`. Eksport zapisał oba wyniki z kodem 0.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py tests/gis/test_start_clear_0262.py`.

- Krok 3. Dodano walidację typu na pierwszym węźle, regresje wszystkich trybów i zapis w ADR 0262. Zestaw GIS zaliczył 430 przypadków, w tym cztery testy budżetowe. Po starcie zestawu rozszerzono istniejący przypadek z polami zagnieżdżonymi.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_region_catalog_0267.py -k boundary`, następnie sonda rundy 281 z `--expect fixed`.

- Krok 4. Przypadki związane z `boundary` zaliczyły 48 testów. Pierwszy przebieg sondy po zmianie ujawnił, że sonda rundy 281 zostawia wadliwy graf regionu C w kopii przed próbą Knyszyna. Kopia sondy w artefaktach odtwarza graf po każdej próbie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b953-s25/proba.py artifacts/codex-b953-s25/dowody/po-izolowane --expect fixed`.

- Krok 5. Obie odizolowane sondy zwróciły kod 0. Po poprawce wszystkie cztery wadliwe warianty dały kody 1 i zachowały SHA-256, a poprawne stacje wyniosły 12 m i 90 m. Obejrzano PNG sondy oraz archiwalne ujęcia High clear i overcast.
- Następny krok: `Push-Location tools/perf; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider; Pop-Location`, następnie `pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.

- Krok 6. Perf zaliczył 298 testów, audio 722 z jednym ostrzeżeniem Welcha, oba kody 0. Uzupełniono WYNIKI.md o logi i procedurę odbioru.
- Następny krok: `Copy-Item -LiteralPath 'artifacts/codex-b953-s25/WYNIKI.md' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b953-s25'`, następnie weryfikacja kopii dowodów i linków.

- Krok 7. Opublikowano WYNIKI.md i dowody w centralnych artefaktach. Sprawdzono SHA-256 144 plików oraz 15 celów odnośników. Odbiór Unity pozostaje UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok dla lidera po publikacji #12 i zebraniu ujęć bazowych: `git merge --no-ff codex-b953-s25`, potem `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter StartClearanceTests` i porównanie High clear/overcast według WYNIKI.md, pod slotem heavy.

## codex-b954-s25

- Krok 1. Przeczytano zasady, raport rundy 282 i ADR 0004. Raporty centralne, HANDOVER i historia potwierdzają otwarte B-954. Kod już dzieli segmenty przy niedodatnim dt, ale przerwa nie ma wpływu na kod wyjścia.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r282-s25/proba.py' artifacts/codex-b954-s25/dowody/przed --expect current`.

- Krok 2. Sonda przed zmianą odtworzyła kod 0 dla obu błędów czasu. Każdy zachowuje 2 kroki, 2 przerwy, maksimum 0,040 m/s i pierwszą stację 101 m.
- Następny krok po wdrożeniu diagnostyki: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_route_jolt.py`.

- Krok 3. Dodano diagnozę z fizyczną linią i obiema wartościami t, oznaczenie raportu częściowego i kod 1. Dwie regresje obejmują wielowierszowy CSV, ranking kroków po obu stronach przerwy i kontekst koła. Pytest route_jolt: 199 zaliczonych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r282-s25/proba.py' artifacts/codex-b954-s25/dowody/po --expect fixed`.

- Krok 4. Sonda po zmianie zaliczyła wszystkie cztery warianty. Powtórzenie i cofnięcie zwracają kod 1 z diagnozą linii 4. Kontrole zwracają kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 5. Bramki offline zaliczone. GIS 77, perf 298, audio 722 z jednym ostrzeżeniem Welcha, wszystkie kody 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b954-s25/plansza.py artifacts/codex-b954-s25/dowody`, potem obejrzeć PNG i zapisać WYNIKI.md.

- Krok 6. Zestawienie PNG wygenerowano z pomiarów i obejrzano razem z archiwalnym High clear/overcast. Porównanie stdout potwierdziło identyczne raporty kontroli i wyłącznie dwie dodane linie w raportach wadliwych. WYNIKI.md zawiera odbiór i propozycję statusu.
- Następny krok: `Copy-Item -Path 'artifacts/codex-b954-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b954-s25' -Recurse`, potem porównać SHA-256 i cele linków.

- Krok 7. Opublikowano WYNIKI.md i dowody w centralnych artefaktach. Zweryfikowano sumy SHA-256 kopii i cele odnośników. Odbiór Unity i Win64 #12 pozostaje UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok dla lidera po publikacji #12 i zebraniu bazy: `git merge --no-ff codex-b954-s25`, potem sonda `--expect fixed` oraz przejazd i High clear/overcast według WYNIKI.md.

## codex-b955-s25 · B-955

- Krok 1. Sprawdzono kontrakt rundy 283, ADR 0286 i 0313, HANDOVER i raporty. Na bazie `2ac98bab3` launcher nadal analizuje odziedziczony WAV i ignoruje kody narzędzi.
- Następny krok: `Get-Content tools/audio/lufs_runs.ps1`, następnie wdrożyć odizolowanie próby i sprawdzenie wyników przed publikacją.

- Krok 2. Próby dostają izolowany katalog roboczy. Publikacja następuje po walidacji wyników, a udane powtórzenie zachowuje osobną ścieżkę.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b955-s25/proba.ps1` po przygotowaniu sondy z atrapą playera i prawdziwymi analizatorami.

- Krok 3. Pierwsza sonda potwierdziła poprawne kody i zachowanie SHA-256. Wykryła zapis `calib.txt` przez `Tee-Object` poza próbą. Oba zapisy tekstowe dostały jawne ścieżki bezwzględne.
- Następny krok: `pwsh -NoProfile -File artifacts/codex-b955-s25/proba.ps1 -Output artifacts/codex-b955-s25/dowody/wynik`.

- Krok 4. Sonda przed/po PASS. Player 17: analizatory 2 → 0, kod partii 0 → 1, wszystkie 7 SHA-256 po poprawce zachowane. Świeże WAV: −18,06 i −24,01 LUFS, kod korekty 1 zachowuje plan +6,01 dB. GIS 77 i perf 298 zaliczonych. Obejrzano cztery spektrogramy oraz archiwalne ujęcia High clear/overcast.
- Następny krok: `Get-Content artifacts/codex-b955-s25/dowody/pytest-audio.log -Tail 12`, potem sporządzić i skopiować raport.

- Krok 5. Audio 722 zaliczone, jedno ostrzeżenie Welcha. WYNIKI.md z propozycją statusu, sondę i dowody skopiowano do centralnego katalogu. Sprawdzono SHA-256 69 plików oraz odnośniki raportu. Unity i player #12 pozostają UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b955-s25/WYNIKI.md' -Encoding utf8`, potem pod slotem heavy `pwsh tools/audio/lufs_runs.ps1 -Exe $exe12 -OutDir $out -Label b955 -Sets el -Tier High` oraz kontrola High clear/overcast według raportu.

## codex-b957-s25 · B-957

- Krok 1. Sprawdzono kontrakt rundy 284, ADR 0291, HANDOVER i centralne raporty. Na bazie `dc56e2bc7` skrypt nadal wywołuje Start po limicie, a odmowa slotu z B-410 jest już obsłużona.
- Następny krok: `Get-Content tests/scripts/test-crash-repro-slot.ps1`, następnie rozszerzyć sondę o scenariusze oczekiwania i uruchomić ją przed zmianą.

- Krok 2. Regresja przed poprawką odtworzyła 5 błędów w 8 scenariuszach. Przy limicie 15 s pierwszy Start z obcym playerem nastąpił w 20 s, także z `-NoSlot`. Sonda potwierdziła również start po pojawieniu się obcego playera podczas odczytu GPU.
- Następny krok: wdrożyć kontrolę limitu w `scripts/crash-repro.ps1`, następnie `pwsh -NoProfile -File tests/scripts/test-crash-repro-wait.ps1`.

- Krok 3. Dodano przerwanie partii z numerem próby i PID, oczekiwanie do terminu oraz kontrolę po odczycie GPU. Regresja 8/8, B-410 4/4. Zajęty slot jest zwalniany raz, także gdy odtworzenie ustawień zgłosi błąd.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, potem zestawy perf i audio.

- Krok 4. Wygenerowano i obejrzano plansze sondy przed/po oraz archiwalne plansze High clear/overcast. Zweryfikowano SHA-256 ośmiu źródłowych kadrów i kopii plansz. Perf: 298 zaliczonych.
- Następny krok: `Get-Content artifacts/codex-b957-s25/dowody/pytest-gis.log,artifacts/codex-b957-s25/dowody/pytest-audio.log -Tail 12`, po zakończeniu testów uzupełnić WYNIKI.md.

- Krok 5. GIS 77/77, perf 298/298, audio 722/722 z jednym ostrzeżeniem Welcha. Parser PowerShell i `git diff --check` zaliczone. Zapisano WYNIKI.md z kryteriami odbioru.
- Następny krok: `Copy-Item -Path 'artifacts/codex-b957-s25/*' -Destination 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b957-s25' -Recurse`, potem porównać SHA-256 i cele odnośników.

- Krok 6. Skopiowano WYNIKI.md i dowody do centralnych artefaktów. Zweryfikowano SHA-256 kopii i cele linków. Unity i player #12 pozostają UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b957-s25`, potem `pwsh -NoProfile -File tests/scripts/test-crash-repro-wait.ps1` i odbiór Win64 oraz High clear/overcast według WYNIKI.md.

## codex-b959-s25 · B-959

- Krok 1. Sprawdzono kontrakt rundy 285, ADR 0010 i 0246, HANDOVER, centralne raporty i historię Gate 3. Na bazie `d5d22aeb2` kontrola zrzutów nadal liczy MD5 pliku. B-422 zachowuje względne ścieżki, a B-548 dotyczy renderów edytora.
- Następny krok — dopisać regresję dekodowania, następnie uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_frame_exposure.py tests/gate3/test_gate3_meta.py`.

- Krok 2. Próba przed zmianą dała 40 zaliczonych i 10 spodziewanych porażek. Oba bezstratne zapisy omijają unikalność, a 8 przypadków uszkodzenia jest rozpoznawanych przez ekspozycję, lecz zalicza unikalność.
- Następny krok — użyć sygnatury natywnych próbek RGB i przekazać diagnostykę odczytu do ekspozycji, potem `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3`.

- Krok 3. Kontrola grupuje zrzuty według wymiarów i natywnych próbek RGB, zachowuje względne ścieżki i raportuje błędy dekodowania. Ekspozycja korzysta z tych samych diagnoz odczytu, a rendery edytora mają własne kontrole.
- Następny krok — sprawdzić `Get-Content artifacts/codex-b959-s25/dowody/pytest-gate3.log -Tail 18`, wykonać próbę na archiwalnym materiale rundy 285 i uruchomić cztery testy budżetowe GIS.

- Krok 4. Gate 3 dał 575 zaliczonych i 6 pominiętych. Ukierunkowany przebieg po dodaniu próby natywnego PNG16 dał 51/51. Sonda potwierdziła 10 kodów i werdyktów przed/po. Obejrzano 6 plansz z raportu i archiwum High clear/overcast.
- Następny krok — po zakończeniu testów sprawdzić `Get-Content artifacts/codex-b959-s25/dowody/pytest-gis.log,artifacts/codex-b959-s25/dowody/pytest-perf.log,artifacts/codex-b959-s25/dowody/pytest-audio.log -Tail 10`, uzupełnić WYNIKI.md i skopiować dowody.

- Krok 5. GIS 77/77, perf 298/298, audio 722/722 z jednym ostrzeżeniem Welcha po poprawieniu ścieżki tymczasowej pierwszego przebiegu audio. Dowody i WYNIKI.md skopiowano do centralnych artefaktów i sprawdzono SHA-256 oraz cele linków. Unity i player #12 pozostają UNVERIFIED. Lista kafli do odświeżenia jest pusta.
- Następny krok dla lidera po publikacji #12 — `git merge --no-ff codex-b959-s25`, potem `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b959-s25/WYNIKI.md' -Encoding utf8` i kontrola High clear/overcast według procedury w raporcie.

### codex-b961-s25
- Sprawdzono HANDOVER, raport rundy 286, B-356 i ADR 0022. CLI bazowe odtworzyło 0/0/0 na pełnym i uszkodzonym skrzyżowaniu oraz 1/1/1 na izolowanej wyrwie.
- Następny krok po wdrożeniu rozdzielania prostych ramion: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py`.
- Rozdzielono prostopadłe pasma wzorca i dodano granice obszarów niepewności. Dodano regresje dla wyrwy przy skrzyżowaniu, obrotu oraz wspólnego węzła i zaktualizowano ADR 0022.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- CLI porównano na 5 wzorcach, każdy przed i po obrocie o 90°. Wyrwa 20 px na skrzyżowaniu daje 0/0/0 → 1/1/1. Uściślono asercję testu jasnego tła, w którym ciemna krawędź nadal zakrywa krok w metryce ogólnej.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_wire_gaps.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Końcowo 240 PASS przez wgpy.cmd, w tym cztery bramki GIS. Obejrzano obie plansze, a raport i dowody skopiowano do wspólnego `artifacts/codex-b961-s25` i porównano sumy plików. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b961-s25`, następnie High clear/overcast według WYNIKI.md.

### codex-b963-s25
- Sprawdzono HANDOVER, raport rundy 287, ADR 0080 i historię skryptu. B-946 sprawdza czerń i nasycenie w natywnym oknie. B-963 pozostaje otwarte: na bazie `6173ad2ae` podmiana daje kod 0 i medianę 99/99/99 w obu pogodach.
- Następny krok po wdrożeniu progu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_static_audit_cli.py -k road_sky`.
- Natywne okno sRGB8 liczy wspólny udział pikseli z luminancją < 200, nasyceniem < 14% i RGB różnym od zera. ADR 0080 opisuje próg, a test regresyjny obejmuje 199/200, dokładnie połowę, większość o jeden piksel i mieszaną partię kamer.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_static_audit_cli.py tests/gis/test_light_metrics_b592.py tests/gis/test_light_metrics_b658.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Zakończono weryfikację offline: 196 PASS, w tym cztery bramki GIS. Podmiana w High clear i overcast: 55,08% → 10,03%, mediana 99/99/99 → brak, kod 0 → 2. Kontrolki zachowały mediany 120/118/114 i 81/80/79.
- Obejrzano cztery PNG i zweryfikowano kopię raportu oraz dowodów w głównym katalogu artifacts. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: sprawdzić High clear i overcast według WYNIKI.md, a potem `git merge --no-ff codex-b963-s25`.

### codex-b965-s25
- Sprawdzono HANDOVER, raport rundy 288, ADR 0049 i historię skryptu. W kodzie działały kontrole wewnątrz katalogów. Regresja przed zmianą dała 8 oczekiwanych porażek i 2 zaliczone pary zgodnych rozmiarów.
- Następny krok po wdrożeniu porównania: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py`.
- Wdrożono porównanie wymiarów wybranych poprawnych par między katalogami i uzupełniono ADR 0049. Rozbieżne kamery wypadają z podsumowań, a ich lokalne wyniki pozostają dostępne.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_paint_contrast.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- W-H6 i budżety GIS 201/201, perf 298/298. Sonda przed/po w zapowiedzianych wymiarach potwierdziła pięć prób. Obie pojedynczo zmniejszone pogody dają 0 → 1 i 1/1 → 0/0 w podsumowaniach. Obejrzano cztery PNG i sprawdzono ich SHA-256.
- Następny krok: `Get-Content artifacts/codex-b965-s25/dowody/pytest-audio.log -Tail 10`, uzupełnić WYNIKI.md i zweryfikować kopię centralną.
- Testy audio 726/726 z jednym ostrzeżeniem Welcha, wszystkie zestawy zakończyły się kodem 0. Centralny WYNIKI.md i dowody zweryfikowano przez SHA-256 dla 52 plików oraz kontrolę 16 odsyłaczy. Unity i player #12 pozostają UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b965-s25/WYNIKI.md' -Encoding utf8`, wykonać kontrolę High clear/overcast według raportu i włączyć gałąź przez `git merge --no-ff codex-b965-s25`.

### codex-b967-s25
- Przeczytano zasady, ADR 0060 i rundę 289. HANDOVER, raporty i historia kodu potwierdzają, że B-967 nadal jest otwarte. D38 agreguje kamery na pełnej precyzji, ale porównanie korzysta tylko z ogólnego zbioru zmierzonych kadrów.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py`.
- Regresja przed poprawką: 6 oczekiwanych porażek przez brak `grass_comparison`; kontrakt obejmuje też dwa kadry wyświetlane jako 2,00%, z których wyłącznie udział tuż powyżej granicy kwalifikuje się do średniej.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py`.
- Dodano `grass_comparison` w JSON oraz podsumowanie D38 na stdout. Skład próbki pochodzi z tych samych niezaokrąglonych danych co dotychczasowe średnie. ADR 0060 dokumentuje cztery stany pokrycia.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Walidacja D38 i czterech bramek GIS: 161/161. Sonda potwierdziła 10 porównań archiwalnych, a kontrola czterech plansz PNG potwierdziła wspólny kadr `route-s1344`. Podmiana daje 29,20% → 29,20% w clear i 38,30% → 38,30% w overcast.
- Następny krok: `Push-Location tools/perf; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider; Pop-Location`; następnie uruchomić skrypt audio rundy 16.
- Zakończono weryfikację: perf 298/298, audio 726/726 z jednym ostrzeżeniem Welcha. Raport i dowody skopiowano do centralnych artefaktów. Sprawdzono SHA-256 12 plików i 10 odsyłaczy raportu. Unity i player #12 pozostają UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b967-s25/WYNIKI.md' -Encoding utf8`, wykonać kontrolę High clear/overcast według raportu, potem `git merge --no-ff codex-b967-s25`.

### codex-b969-s25
- Przeczytano zasady, raport rundy 290 i ADR 0060. HANDOVER, centralne WYNIKI.md i historia skryptu potwierdzają otwarte B-969. Obecny strict sprawdza duplikaty kadrów i nie porównuje masek.
- Następny krok po dodaniu próby regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py`.
- Regresja przed poprawką: 6 oczekiwanych porażek i 44 zaliczone próby. Przypadki obejmują kopię, RGBA, metadane, zmianę tła i równoczesne powielenie kadru oraz maski.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py`.
- Wdrożono odciski natywnego obszaru kwalifikacji magenty. JSON i stderr wskazują obie strony. Przy powielonym kadrze dotychczasowy status pozostaje główny, a kolizja maski ma własny obiekt. Kontrakt opisano w ADR 0060.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_hedge_metrics.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Walidacja po poprawce: żywopłot i cztery bramki budżetowe GIS 127/127, perf 298/298, audio 726/726 z jednym ostrzeżeniem Welcha. Wszystkie zestawy zwróciły kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b969-s25/proba.py`, następnie obejrzeć plansze dowodowe i zapisać WYNIKI.md.
- Sonda na archiwalnym PC High potwierdziła 2/2 pomiary dla oryginałów i kod 2 dla wszystkich czterech podmian w obu pogodach. Obejrzano cztery PNG. Zweryfikowano kopię centralną przez SHA-256 (80 plików) i sprawdzono 12 odsyłaczy raportu. Świeże Unity i player #12 pozostają UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b969-s25/WYNIKI.md' -Encoding utf8, wykonać kontrolę High clear/overcast według raportu, potem git merge --no-ff codex-b969-s25.

### codex-b971-s25
- Raport rundy 291, HANDOVER i historia skryptu potwierdzają otwarte B-971. ADR 0341 wymaga świeżego katalogu odbioru, a bieżący skrypt dopuszcza ponowne użycie.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_windscreen_measure.py -k output_directory`.
- Regresja przed poprawką przez wgpy: ponowny odbiór przy zawężeniu kamer nie zwrócił kodu 2 (1 FAIL). Doraźny pomiar pary ponownie do tego katalogu działał (1 PASS).
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Wdrożono kontrolę pustego katalogu po walidacji kadrów i wyłączne otwarcie `measure.txt` w trybie odbioru. Doprecyzowano kontrakt w ADR 0341.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Pierwszy przebieg zestawu wykrył 9 prób pozytywnych walidacji PNG16 lub krycia, które używały ponownie katalogu odbiorowego. Przeniesiono porównania pozytywne do świeżych katalogów. Próby wadliwych wejść nadal sprawdzają oba stany katalogu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_windscreen_measure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Po dostosowaniu prób walidacji pomiar szyby i cztery bramki budżetowe GIS zaliczyły 145/145, a perf z katalogu `tools/perf` 298/298. Oba zestawy zwróciły kod 0.
- Następny krok po zakończeniu audio przez skrypt rundy 16: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b971-s25/proba.py --archive 'C:/Users/matma/Documents/Claude/kamion/artifacts' --output artifacts/codex-b971-s25/dowody/sonda`.
- Audio zaliczyło 726/726 przez skrypt rundy 16 (jedno ostrzeżenie Welcha). Sonda High clear/overcast potwierdziła 0/4/9 i 0/2/5 oraz kod 2 i zachowane 9/9 SHA-256 dla każdego z trzech ponowień. Obcy plik zachował 1/1 SHA-256, para doraźna 0/1/3.
- Obejrzano cztery PNG. Zweryfikowano centralną kopię 135 plików przez SHA-256 i 16 odsyłaczy raportu. Świeże Unity i player #12 pozostają UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b971-s25/WYNIKI.md' -Encoding utf8`, `git merge --no-ff codex-b971-s25` i kontrola High clear/overcast według raportu.

### codex-b973-s25
- HANDOVER, raport rundy 292 i historia kodu potwierdzają otwarte B-973. ADR 0111 opisuje dotychczasowe bramki publikacji SBS.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py -k duplicate_metric_camera`.
- Regresja przed poprawką: 5 przypadków wykazało problem. Diagnostyka przepuszcza cztery duplikaty, a komunikat dla duplikatu w sheets nie zawiera kontekstu.
- Następny krok po wdrożeniu wspólnej walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py -k duplicate_metric_camera`.
- Walidacja działa osobno dla obu list pairs i wskazuje pozycje od 1. Regresja po poprawce 5/5, kod 0. Kontrakt zapisano w ADR 0111.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py tests/gis/test_sbs_gate3.py tests/gis/test_sbs_pairs.py tests/gis/test_sbs_photometry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Sonda CLI na archiwalnym High clear/overcast: kontrola 0/8/0, 16 błędnych eksportów kod 1, wszystkie ponowienia zachowały 10/10 SHA-256, pojedynczy rozbieżny wpis kod 0 i 1 blokada w każdej pogodzie.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py tests/gis/test_sbs_gate3.py tests/gis/test_sbs_pairs.py tests/gis/test_sbs_photometry.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Walidacja zakończona: SBS/GIS 383/383 na slocie heavy (zwolniony), perf 298/298, audio 726/726 z jednym ostrzeżeniem Welcha. Obejrzano po dwa PNG przed i po dla High clear i overcast. Unity #12: UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b973-s25/WYNIKI.md' -Encoding utf8`, scalenie `git merge --no-ff codex-b973-s25` i kontrola High clear/overcast według raportu.

### codex-b974-s25
- Raport rundy 293, HANDOVER i kod potwierdzają otwarte B-974. Sonda przed zmianą odtworzyła 20/20 oczekiwań na archiwalnym High clear/overcast.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py`.
- Wspólny czytnik indeksu obsługuje opcjonalny BOM i odrzuca brak nagłówka id przed odczytem wierszy. Dodano regresję dla obu poleceń, także dla pustego indeksu i zachowania istniejących JPEG. ADR 0074 opisuje kontrakt.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Testy audytu mapy i cztery bramki budżetowe GIS 248/248, perf z tools/perf 298/298, audio przez skrypt rundy 16 726/726 z jednym ostrzeżeniem Welcha. Wszystkie kody 0. Obejrzano PNG przed zmianą w obu pogodach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r293-s25/proba.py' --archive 'C:/Users/matma/Documents/Claude/kamion/artifacts' --output artifacts/codex-b974-s25/dowody/po --expect corrected`.
- Sondy CLI High clear i overcast spełniły oczekiwania 20/20 przed i 20/20 po. W poprawnym przypadku BOM zgodne 8/8 SHA-256 z kontrolą. Po 12 odrzuconych ponowieniach zachowano 24/24 skróty opublikowanych JPEG.
- Obejrzano cztery PNG przed i po. Centralna kopia ma potwierdzone 219/219 SHA-256 i 13/13 odsyłaczy raportu. Świeże Unity #12 pozostaje UNVERIFIED. Kafle do odświeżenia: brak.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b974-s25/WYNIKI.md' -Encoding utf8`, `git merge --no-ff codex-b974-s25` i visual-qa High clear/overcast według raportu.

### codex-b975-s25
- Raport rundy 294, HANDOVER, raporty centralne, kod i ADR 0103 potwierdzają otwarte B-975. Obecne kontrole porównują kamery w jednej pogodzie albo obie pogody jednej kamery.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r294-s25/proba.py' --archive 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r209-s25/dowody/gate3/kontrola' --output artifacts/codex-b975-s25/dowody/przed`.
- Sonda na archiwalnym High odtworzyła 3/3 błędne PASS przy 4/4 dostarczonych plikach i 2/2 parach. Obie wcześniej obsługiwane kopie dały FAIL.
- Następny krok po wdrożeniu i dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_editor_renders.py -k cross_lighting`.
- Walidacja wykrywa wspólne natywne RGB i wymiary dla różnych kamer i warunków oświetlenia w jednym tierze. Regresja CLI 9/9 obejmuje kryjące RGBA, RGB16 i kontrolę paneli. ADR 0103 opisuje pole JSON.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Zestaw Gate 3 i cztery bramki budżetowe GIS zakończyły się kodem 0: 662 zaliczone, 6 pominiętych.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','-p','no:cacheprovider','tools/audio/tests')`.
- Audio przez skrypt rundy 16 zaliczyło 726/726 z jednym ostrzeżeniem Welcha, kod 0.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Perf z katalogu tools/perf zaliczyło 298/298, kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r294-s25/proba.py' --archive 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r209-s25/dowody/gate3/kontrola' --output artifacts/codex-b975-s25/dowody/po --expect corrected`.
- Sonda High clear/overcast po zmianie zwróciła FAIL dla 3/3 błędnych wariantów. JSON i Markdown wykazały 1/1/2 grupy. Wszystkie 12/12 plansz zachowały SHA-256, 4/4 ekspozycje i 2/2 pary w każdej próbie.
- Następny krok: `Get-Content artifacts/codex-b975-s25/dowody/porownanie.log`, obejrzenie PNG i publikacja WYNIKI.md w katalogu artefaktów.
- Obejrzano cztery porównania High clear/overcast i oba wycinki paneli. Raport oraz dowody opublikowano centralnie. Zweryfikowano 171/171 SHA-256 i 17/17 odsyłaczy. Świeże Unity i player #12: UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b975-s25/WYNIKI.md' -Encoding utf8`, `git merge --no-ff codex-b975-s25` i kontrola High clear/overcast według raportu.

### codex-b976-s25
- Raport rundy 295, HANDOVER, raporty centralne, historia kodu i ADR 0103 potwierdzają otwarte B-976. Walidator struktury PNG działa w innych narzędziach, a Gate 3 opierał się na dekoderze klatek.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b976-s25/proba.py --archive C:/Users/matma/Documents/Claude/kamion/artifacts --output artifacts/codex-b976-s25/dowody/przed --expect current`.
- Sonda przed zmianą dała PASS / 0 dla 8/8 uszkodzonych PNG i 4/4 poprawnych kontroli High clear i overcast. Testy regresji obejmują podstawowy panel, dodatkowe ujęcie oraz plik bez dopasowania.
- Następny krok po wdrożeniu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3/test_editor_renders.py tests/gate3/test_frame_exposure.py -k 'unreadable_editor_render or unreadable_phone_capture'`.
- Gate 3 używa wspólnego walidatora struktury po odczycie PNG, przed utworzeniem panelu, pomiarem ekspozycji i porównaniem RGB. ADR 0103 opisuje zachowanie raportu.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gate3 tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Gate 3, wspólny walidator PNG i cztery bramki GIS zakończyły się kodem 0: 788 zaliczonych, 6 pominiętych. Obejrzano zachowane plansze przed zmianą dla High clear i overcast.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b976-s25/porownaj.py artifacts/codex-b976-s25/dowody`.
- Powtórzenie sondy High clear i overcast dało 8/8 FAIL / 1 dla uszkodzonych PNG i 4/4 PASS / 0 dla kontroli. Pomiary poprawnych klatek, 4/4 plansze kontrolne i 12/12 plansz drugiej kamery są identyczne. Obejrzano cztery porównania.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','-p','no:cacheprovider','tools/audio/tests')`.
- Audio przez skrypt rundy 16 zaliczyło 726/726, kod 0. Zgłoszono jedno ostrzeżenie Welcha przy krótkiej próbce testowej.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Perf z katalogu `tools/perf` zaliczyło 298/298, kod 0.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -v -p no:cacheprovider tests/gate3/test_frame_exposure.py -k 'unmatched and (missing-iend or iend-crc)'` i publikacja reprezentatywnych raportów.
- Regresja zrzutu bez dopasowania zaliczyła 4/4 prób, w tym oba ponowienia po PASS. WYNIKI.md z planszami przed i po oraz raporty zapisano centralnie. Zweryfikowano 191/191 SHA-256 i 18/18 odsyłaczy. Świeże Unity i player #12 pozostają UNVERIFIED. Kafle do odświeżenia: 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b976-s25/WYNIKI.md' -Encoding utf8`, `git merge --no-ff codex-b976-s25` i kontrola High clear/overcast według raportu.

### codex-b978-s25
- Przegląd HANDOVER, raportów centralnych i historii png_opacity potwierdził otwarte B-978. ADR 0060 opisuje istniejącą bramkę N-2, a runda 296 dokumentuje 4 błędnie przyjęte kadry G2/G4.
- Następny krok: `git diff -- tests/scripts/test_dark_accents.py` po dodaniu prób z kluczem trafionym, nieużywanym i zamaskowanym.
- Regresja CLI przed poprawką: 5 niezaliczonych, 9 zaliczonych. Błędy obejmują trafione niezerowe klucze G2/G4 oraz maskowanie nadmiarowych bitów w G1.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py -k grayscale_packed_transparency` po zmianie png_opacity.
- Sonda na archiwalnym High clear/overcast odtworzyła 4/4 fałszywe zaliczenia z rundy 296 i 4/4 z nadmiarowymi bitami klucza. Łącznie 24/24 przebiegi zgodne z oczekiwanym stanem przed zmianą.
- Następny krok: `git diff -- scripts/png_opacity.py` po dopasowaniu klucza do próbek odczytanych przez Pillow.
- Wspólny odczyt krycia maskuje surowy klucz tRNS przed porównaniem z G1 lub przeskalowanymi próbkami G2/G4. Odczyt surowego pola zachowuje najmłodszy bit w G1, gdzie Pillow sprowadza każdy niezerowy klucz do 255. Regresja CLI 14/14, ADR 0060 uzupełniony.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b978-s25/proba.py --central C:/Users/matma/Documents/Claude/kamion --output artifacts/codex-b978-s25/dowody/po --phase po`.
- Obejrzano plansze PNG High clear i overcast. W obu pogodach 4/4 pierwotnych wadliwych prób oraz 4/4 wariantów ze starszymi bitami zmieniło wynik z 0 / complete / 2+2 na 2 / incomplete / 2+1. RGB identyczne przed/po w 24/24 parach, pomiary drugiej kamery zgodne.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` wraz z pozostałymi testami konsumentów png_opacity.
- Rozszerzone testy PNG, Gate 3, konsumentów png_opacity oraz cztery bramki GIS zakończyły się kodem 0: 1892 zaliczone, 6 pominiętych (635,70 s).
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1' -PythonArgs @('-B','-m','pytest','-q','-p','no:cacheprovider','tools/audio/tests')`.
- Audio przez skrypt rundy 16 zakończyło się kodem 0: 726 zaliczonych (197,27 s). Welch zgłosił jedno ostrzeżenie o skróceniu okna dla krótkiej próbki testowej.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Perf z katalogu `tools/perf` zakończyło się kodem 0: 298 zaliczonych (31,13 s).
- Następny krok: `robocopy artifacts/codex-b978-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b978-s25 /E` oraz sprawdzenie skrótów i odsyłaczy raportu.
- WYNIKI.md, sonda, obejrzane plansze High clear/overcast i pełne dowody są w katalogu centralnym. Zgodne SHA-256 207/207 plików i cele 14/14 lokalnych odsyłaczy. Odbiór Unity #12 UNVERIFIED, kafle do odświeżenia 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b978-s25/WYNIKI.md' -Encoding utf8`, integracja `git merge --no-ff codex-b978-s25` i kontrola High clear/overcast zgodnie z raportem.

### codex-b980-s25
- Przegląd centralnych WYNIKI.md, HANDOVER, historii kodu i ADR 0111 potwierdził otwarte B-980. Selektor bierze pierwszy wpis kamery w wersji recenzji.
- Następny krok po dodaniu regresji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py -k duplicate_recognition`.
- Regresja przed poprawką odtworzyła 12/12 niepożądanych eksportów, w tym historię w migawce. Każda próba dotarła do zapisu świeżego HTML.
- Następny krok po walidacji źródeł: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py`.
- Walidacja wszystkich wersji D51 działa przed przygotowaniem plansz. ADR 0111 opisuje indeksy i zachowanie dotychczasowej publikacji.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_sbs_report.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Raport SBS i cztery wymagane bramki budżetowe GIS zaliczyły 195/195, kod 0 w 89,16 s. Slot heavy zwolniony.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b980-s25/proba.py 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r292-s25/dowody/sonda/kontrola/sbs-r292' artifacts/codex-b980-s25/dowody/sonda`.
- Obejrzano cztery PNG High clear/overcast przed i po. CLI dał 18/18 odrzuceń świeżego eksportu oraz 18/18 odrzuceń przy ponowieniu bez zmiany SHA opublikowanych plików. Kontrola 6/6, wszystkie 48 porównań SHA plansz przed i po zgodne.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.
- Audio przez skrypt rundy 16 zaliczyło 726/726, kod 0 w 211,37 s. Welch zgłosił skrócenie okna dla krótkiej próbki testowej.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Z katalogu tools/perf zaliczono 298/298 testów, kod 0 w 26,23 s.
- Następny krok: `robocopy artifacts/codex-b980-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b980-s25 /E`, następnie sprawdzenie SHA plików i odsyłaczy raportu.
- Opublikowano WYNIKI.md, sondę CLI, obejrzane PNG przed i po oraz logi. Po skopiowaniu zgodne SHA-256 157/157 plików zadania i cele 15/15 odsyłaczy. Świeży odbiór #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b980-s25/WYNIKI.md' -Encoding utf8`, następnie `git merge --no-ff codex-b980-s25` i kontrola High clear/overcast według raportu.

### codex-b981-s25
- Przegląd kodu, HANDOVER i raportu rundy 298 potwierdził otwarte B-981. Regresja odtworzyła 20/20 błędów w obu trybach CLI.
- Następny krok po wdrożeniu walidacji: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/rendering/test_thin_shadow_audit.py -k node_transform_replaces_measurement`.
- Walidacja wszystkich węzłów przed selekcją i aktualizacja ADR 0240. Regresja 20/20 po zmianie, obejmuje świeży raport i nadpisanie poprawnego wyniku.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/rendering/test_thin_shadow_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Audyt cieni i cztery wymagane pliki GIS zaliczyły 319/319 w 74,48 s, kod 0. Pomiar bazowy płyty 0,50 m dał 2500 px na azymut, pomiar płyty 0,125 m dał 169 px.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b981-s25/sprawdz-po.py --archive C:/Users/matma/Documents/Claude/kamion/artifacts --before artifacts/codex-b981-s25/dowody/przed --after artifacts/codex-b981-s25/dowody/po`.
- Sonda potwierdziła 28/28 odrzuceń i 8/8 zgodnych SHA-256 poprawnych raportów. Obejrzano cztery plansze offline przed i po z archiwalnym tłem High clear/overcast.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.
- Audio przez skrypt rundy 16 zaliczyło 726/726 w 173,62 s, kod 0. Welch zgłosił skrócenie okna dla krótkiej próbki testowej.
- Następny krok z katalogu `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Z katalogu tools/perf zaliczono 298/298 testów w 22,63 s, kod 0.
- Następny krok: `robocopy artifacts/codex-b981-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b981-s25 /E`, następnie weryfikacja SHA-256 i odsyłaczy raportu.
- Opublikowano WYNIKI.md, sondę i PNG przed/po. Po skopiowaniu zgodne skróty SHA-256 170/170 plików zadania i cele 15/15 odsyłaczy. Świeży visual-qa #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok dla lidera po publikacji #12: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b981-s25/WYNIKI.md' -Encoding utf8`, następnie `git merge --no-ff codex-b981-s25` i kontrola WorldC według raportu.

### codex-b982-s25
- Raport rundy 299, HANDOVER i historia eksporterów potwierdzają otwarte B-982. `at(s)` przycina stacje do zakresu próbek. B-453 i B-839 obejmują kontrakt R16 i ścisły JSON.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py -k route_station` po dodaniu przypadków regresji.
- Regresja CLI odtworzyła 5/5 nieprawidłowych akceptacji. Punkt graniczny 1718 m przeszedł także przed poprawką.
- Następny krok po wdrożeniu kontroli zakresu: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py`.
- Eksporter sprawdza każdą stację interpolacji z kontekstem odcinka lub kamery. Testy Gate 3 zaliczyły 36/36 w 29,35 s, w tym styczna wymagająca stacji −2 m, B-453 i B-839.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Sonda na R16 regionu C potwierdziła 5 odrzuceń świeżego eksportu, 5 odrzuceń ponowienia i 10/10 zachowanych skrótów. Przy 1718 m CLI działa, a pełna trasa daje te same bajty i 30 kamer. Obejrzano PNG High clear i overcast z archiwalnymi kadrami i pomiarami przed/po.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_gate3_segment.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Gate 3 i cztery wymagane pliki GIS zaliczyły razem 113/113 w 103,02 s.
- Następny krok: `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`.
- Skrypt audio rundy 16 dał 726/726 w 168,18 s. Welch zgłosił skrócenie okna dla próbki testowej.
- Następny krok z `tools/perf`: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Testy z `tools/perf` zaliczyły 298/298 w 22,78 s.
- Następny krok: `robocopy artifacts/codex-b982-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b982-s25 /E` po zapisaniu WYNIKI.md, następnie porównanie skrótów dowodów.
- Opublikowano `WYNIKI.md`, reproduktor, PNG przed/po i logi. Kopia centralna ma zgodne SHA-256 13/13 plików zadania i 12/12 działających odsyłaczy. Świeże kadry #12 UNVERIFIED. Kafle do odświeżenia 0.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b982-s25`, potem kontrola High clear/overcast według `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b982-s25/WYNIKI.md' -Encoding utf8`.

### codex-b983-s25
- Raport rundy 300, HANDOVER, historia i eksporter potwierdzają otwarte B-983. Położenie celu bierze drugą próbkę, wysokość celu dziedziczy korektę pomostową z pierwszej.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B scripts/map-audit-cameras.py --out artifacts/codex-b983-s25/dowody/przed.json`.
- Bazowy CLI wyeksportował 399 kamer. Po zmianie drugi eksport zachował kolejność i identyczny SHA-256 indeksu CSV. Kontrole eksportera z kontrolowanymi profilami przeszły 47/47.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_cameras.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` oraz pomiar nawierzchni w GLB.
- Testy kamer i cztery wymagane pliki GIS zaliczone 124/124 w 86,62 s. Sonda potwierdziła zgodność względnego U z profilem do 0,001 m dla 376 kamer kierowcy i zachowanie wszystkich 23 pionowych. Na sześciu przejściach model i kolizja High różnią się o maksymalnie 0,137°, obejrzano plansze clear i overcast.
- Następny krok: dokończyć `pwsh -NoProfile -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r16-s25/test-audio.ps1`, następnie z `tools/perf` `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests`.
- Z katalogu tools/perf zaliczono 298/298 w 33,63 s. Sonda potwierdziła zgodność SHA bazowego eksportu i R16 z rundą 300 oraz jeden poziom nawierzchni GLB na każdej z 12 stacji.
- Następny krok: po zakończeniu audytu audio uzupełnić WYNIKI.md i opublikować `robocopy artifacts/codex-b983-s25 C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b983-s25 /E`.
- Audio zaliczyło 726/726 w 222,76 s. Welch zgłosił skrócenie okna próbki testowej. Opublikowano WYNIKI.md, reproduktor i plansze przed/po. Centralna kopia ma zgodne SHA-256 18/18 plików i 13/13 działających odsyłaczy. Świeże kadry #12 UNVERIFIED. Kafle 0.
- Następny krok dla lidera po publikacji #12: git merge --no-ff codex-b983-s25, potem odbiór High clear/overcast według WYNIKI.md w centralnych artefaktach zadania.

## codex-b985-s25 · jednoznaczne okno pomiaru PC

- Krok 1. Przeczytano zasady, raport rundy 301 i ADR 0266. HANDOVER, raporty i kod potwierdzają otwarte B-985. Parser zachowuje nazwy powtórzeń, lecz wybór okna bierze ostatnią wartość.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-b985-s25/proba.py przed`.

- Krok 2. Sonda bazowa na tym samym śladzie potwierdziła 4 przypadki PASS i 2 FAIL z powieloną deklaracją. Dane i planszę zapisano w artefaktach.
- Następny krok po wdrożeniu kontroli: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests/test_pc_metrics.py`.

- Krok 3. Kontrola odczytu odrzuca powtórzenia pola i obiektu także przy --warmup. Dodano regresje publikacji JSON/MD oraz zachowania kontroli i opis wartości domyślnej. Testy rozgrzewki 33 zaliczone. Sonda po zmianie zwróciła INVALID/2 w 6 wariantach.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tools/pcperf/tests tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 4. Pełne testy PC i cztery testy GIS zakończyły się kodem 0, 929 zaliczonych.
- Następny krok: `Push-Location tools/perf; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q; Pop-Location`. Następnie audio przez test-audio.ps1.

- Krok 5. Perf 298 zaliczonych, audio 726 zaliczonych. Audio zgłosiło jedno ostrzeżenie Welch w teście voice_qa. Oba zestawy zakończyły się kodem 0.
- Następny krok: `Get-Content artifacts/codex-b985-s25/dowody/{przed,po}/pomiary.json` (oba etapy), obejrzeć PNG i zapisać WYNIKI.md.

- Krok 6. Obejrzano obie plansze B-985 oraz archiwalne High clear i overcast. Sprawdzono zgodność 3/3 kompletów metryk kontrolnych oraz 6/6 diagnoz w stderr, JSON i Markdown. Raport i dowody skopiowano do centralnych artefaktów i zweryfikowano skróty kopii oraz odsyłacze.
- Następny krok dla lidera po publikacji #12: `git merge --no-ff codex-b985-s25`, potem próba na zachowanym śladzie High/60 według WYNIKI.md. Kafle do odświeżenia: 0.

## codex-b987-s25 · B-987
- Krok 1. Sprawdzono HANDOVER, raport rundy 302 i ADR 0060. Kontrola odcisków działa tylko wewnątrz katalogów, a zamiana obu ID przechodzi w archiwalnym High clear i overcast.
- Następny krok: wdrożyć kontrolę między zestawami, a potem uruchomić `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py`.
- Krok 2. Wdrożono porównanie odcisków między katalogami, diagnostykę obu ścieżek i filtr D38. Dodano regresje zamiany RGB/RGBA, jednej kolizji z niezależną parą, zgodnych ID i diagnostyki natywnej precyzji. Zapisano sześć przebiegów archiwalnych przed zmianą.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_dark_accents.py tests/scripts/test_png_structure.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Krok 3. Obejrzano obie plansze High. Na tych samych wejściach cztery zamiany zmieniły kod 0 → 2 i D38 2 → 0, przy zachowaniu 2+2 pomiarów. Dwie kontrole zachowały kod 0 i statystyki.
- Następny krok: `Get-Content artifacts/codex-b987-s25/pytest.log -Tail 30`, zakończyć raport i skopiować dowody do wspólnego katalogu.
- Krok 4. Odbiór offline zakończony. 281 testów zaliczonych w 138,37 s, w tym wszystkie cztery pliki budżetowe. Raport i dowody w artifacts/codex-b987-s25. Kontrola Unity czeka na lidera po publikacji #12. Kafle do odświeżenia: 0.
- Następny krok dla lidera: po publikacji #12 `git merge --no-ff codex-b987-s25`, potem wykonać kontrolę Unity opisaną w WYNIKI.md.

## codex-backlog-r304-s25
- Krok 1. Przeczytano zasady, raport rundy 303, HANDOVER i ADR 0074/0240. Do reprodukcji wybrano montaż kadrów per kamera oraz niejednoznaczne nazwy prototypów w audycie cieni.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B artifacts/codex-backlog-r304-s25/proba.py`.

- Krok 2. Sonda potwierdziła 6 przebiegów montażu, 4 kontroli sheets i 8 audytów GLB. Deduplikacja objęła 294/294 wcześniejsze rundy 10–303. Dowody zapisano w artefaktach worktree.
- Następny krok: `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/scripts/test_map_audit_sheets.py tests/rendering/test_thin_shadow_audit.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 3. Testy montażu, audytu cieni i czterech bramek GIS dały 494 zaliczone w 126,68 s. Raport zawiera kryteria odbioru B-991 i B-992.
- Następny krok: `Get-Content artifacts/codex-backlog-r304-s25/dowody/sonda.log`, obejrzeć końcowe plansze High i zweryfikować kopię raportu oraz dowodów.

- Krok 4. Końcowa sonda potwierdziła 18 przebiegów. Obejrzano cztery plansze High clear i overcast. Skopiowano raport z dowodami i potwierdzono SHA-256 112 plików. Unity, import i generowanie świata: 0. Kafle do odświeżenia: 0.
- Następny krok dla lidera: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-backlog-r304-s25/WYNIKI.md'`; po publikacji #12 zlecić B-991 i B-992 według kryteriów w raporcie.

## codex-game-triage-s25 · 11.12.2026
- Krok 1. Przeczytano reguły repozytorium i źródła odbioru #12. Ustalono rozdział między kodem, regeneracją i odbiorem playera. Baza audytu: 1fae0ade2.
- Następny krok: `git log -1 -- docs/owner/BACKLOG-S21.md; rg -n 'CanStartJob|OfferPoseIsCurrent|SetHeads|SampleMotion' game/Assets/_Project`.

- Krok 2. Sporządzono tabelę 253 pozycji i sprawdzono 146 odsyłaczy do commitów. Build #12 ma 81 kafli, odbiór właściciela nadal otwarty. Cztery bramki GIS: 77/77. Obejrzano dwie archiwalne plansze High clear/overcast.
- Następny krok: `Get-ChildItem artifacts/codex-game-triage-s25/zadania -Filter *.md`, następnie sprawdzić rozłączność list zapisu.

- Krok 3. Zapisano 15 zleceń (9 S i 6 M). Audyt 44 ścieżek źródeł i testów oraz 105 par zleceń wykazał 0 wspólnych ścieżek zapisu. Sprawdzono 302 odsyłacze lokalne raportu. Decyzje właściciela wydzielono do osobnej tabeli.
- Następny krok: `git diff --name-status 1fae0ade2..HEAD; Get-ChildItem artifacts/codex-game-triage-s25 -Recurse -File`, następnie publikacja kopii i porównanie SHA-256.

- Krok 4. Opublikowano raport, 15 zleceń i dowody w głównym katalogu artefaktów. SHA-256 kopii zgodne w 20/20 plikach. Zmiany obejmują wyłącznie dokumentację zadania i dowody. Świeże VQA i wyniki playera są bramkami wykonawców oraz lidera.
- Następny krok dla lidera: `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-game-triage-s25/WYNIKI.md'`; po zamknięciu odbioru #12 rozdzielić 15 zleceń na osobne worktree.

## codex-bialystok-prep-s25 — wspólny start Białegostoku

- Zweryfikowano 22 karty rejestru (197 → 218 rekordów) i trzy istniejące DW676. Rozwiązano kolizję ID Dojlid, przypisano ADR 0361–0385 i potwierdzono 0 km² luki w geometrii PRG.
- Dodano staging SHA i sprawdzono 57 wejść dla Bagnówki oraz trzech DW676. Dla 21 pól lider uzupełnia przypięte źródła. Testy rejestru 227/227, bramki budżetowe 77/77.
- Następny krok lidera `pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region bialystok-bagnowka -Root (Get-Location).Path -CheckOnly`, a potem pilot na E: według WYNIKI.md.

## codex-bialystok-ingest-s25
- Odczytano kontrakt planu, cache i stagingu, ADR 0002/0203/0209/0212/0219. Cache GUGiK w worktree jest junctionem do głównego cache.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest index`
- Zapisano wybór arkuszy dla wszystkich 21 nowych kafli, paczki rdzenia i pierścienia oraz podplan NMT 2022 dla dwóch zachodnich kafli.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-skorupy. NMT 2025, 15 plików, 605046035 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-kolonia. NMT 2025, 15 plików, 599417755 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-antoniuk. NMT 2025, 15 plików, 614182637 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-sienkiewicza. NMT 2025, 15 plików, 617469195 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-bema. NMT 2025, 15 plików, 621843119 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.
- Pierwszych 5 kafli przeszło staging. Piaski mają 1 próbkę NoData w NMT. Preflight sprawdzi, czy jest to pojedyncza luka, którą domyka istniejąca reguła IDW.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-piaski. NMT 2025, 15 plików, 624799452 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-pieczurki. NMT 2025, 15 plików, 607566935 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-starosielce-zachod. NMT 2022, 15 plików, 610239379 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-gorne. NMT 2025, 15 plików, 596839333 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-stoczni. NMT 2025, 15 plików, 596008238 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-zabludowska. NMT 2025, 15 plików, 595252689 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.
- Walidacja nagłówka ORTO wykryła różnicę zapisu rozdzielczości poniżej 0,000000001 m. Odbiór porównuje teraz piksel z tolerancją numeryczną 0,00000001 m, po czym sprawdza pełną maskę kafla.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-pieczurki-grabowka. NMT 2025, 15 plików, 598999160 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-bacieczki-polnoc. NMT 2025, 15 plików, 590374930 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-zawady-zachod. NMT 2025, 14 plików, 551169748 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-krywlany-olmonty. NMT 2025, 15 plików, 601339221 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-izabelin. NMT 2025, 15 plików, 595224913 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-bagnowka-sowlany. NMT 2025, 13 plików, 517356594 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-bacieczki-dobrzyniewo. NMT 2025, 15 plików, 588213720 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-dojlidy-solniczki. NMT 2025, 15 plików, 594199436 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-bacieczki-lence. NMT 2025, 12 plików, 471395725 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.
- Leńce przeszły staging. Dla Klepacz dodano pin NMT 2022 z arkuszem zastępczym 2025 tylko w lukach. Lokalny pomiar wykazał 719 próbek z zapasu i jedną pozostałą lukę do odbioru regułą IDW.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.

- GOTOWE: bialystok-starosielce-klepacze. NMT 2022, 16 plików, 647212112 B, CheckOnly OK.
  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest receive`.
- Odbiór wejść 21/21, w tym Klepacze z weryfikacją zapasu NMT. Dodano porównanie dostępnych próbek NMT na krawędziach.
- Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -u -m tools.worldgen.city_ingest seams`.
B-994 po git merge main (fast-forward). Odtworzono kod 0 po podmianie w obu pogodach.
Następnie po poprawce: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_map_audit_sheets.py
B-994 kontrola SHA-256 i regresje, 183 testy zaliczone. Sonda po zmianie OK.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-994 PASS offline, 183 + 77 testów, obejrzane PNG High clear i overcast. Raport artifacts/codex-b994-s25/WYNIKI.md.
Lider po #12: git merge codex-b994-s25
B-995 odtworzone na 5f2bc53ad w obu pogodach. Tekst "false" daje kod 0 i 1 z 2 referencji.
Następnie: rg -n '_mapillary_directional' scripts/map-audit-sheets.py
B-995 walidacja is_pano i izolacja ID, 15 testów celowanych PASS, dodatkowy wariant duplikatu.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_map_audit_sheets.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-995 PASS offline, 262 testy. Obejrzano High clear i overcast. Raport artifacts/codex-b995-s25/WYNIKI.md. Bez odświeżania kafli.
Lider po publikacji #12: git merge codex-b995-s25

B-222 | d1473aa3d, paczka #12 c4ba86cd503d. W worktree 0 Kamion.exe, brak Tractor4x2_TRAKT.prefab. Win64 UNVERIFIED.
Następny krok: git grep -n -E 'ClearRoute|SaveDestination|EndTrip|TryLoadDestination|ChooseTrip|PlayerPrefs' c4ba86cd503d -- game/Assets/_Project/UI/Navigation/NavigationService.cs game/Assets/_Project/Gameplay/NavStreamFollower.cs

B-222 | #12: EndTrip zapisuje „-” przed DeleteKey, bez Save po usunięciu. GIS 77/77 w 63,94 s. Brak pomiaru restartów.
Następny krok: New-Item -ItemType Directory -Force artifacts/s25-g3-anulowanie-gps

B-222 | Raport i 6 scenariuszy w artifacts/s25-g3-anulowanie-gps/WYNIKI.md. Odbiór Win64 UNVERIFIED, lider potrzebuje #12 na izolowanym profilu.
Następny krok: Get-Content artifacts/s25-g3-anulowanie-gps/WYNIKI.md -Encoding utf8

B-217 · Sprawdzono gałąź 91619b003d9e i różnicę BootMenu względem c4ba86cd503d. Sucha próba #12 wskazuje 326a5ef9fd32. B-216 pominięte.
Następnie: git show c4ba86cd503d:game/Assets/_Project/Gameplay/GameBootstrap.cs

B-217 · Model 68/81 zgadza się z ODBIOR-12 dla 5 startów i Wygody. Player poza worktree, manifest i spawn UNVERIFIED.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-217 · Raport gotowy, GIS 77/77 PASS, player #12 UNVERIFIED. Następny krok lidera w katalogu paczki po sprawdzeniu manifestu:
.\Kamion-okno.cmd

## codex-game-triage4-s25 — selekcja na 1a6bc9c24
Sprawdzono raporty fal 1–3. Wykluczono 45 ID, pomijamy tile-* i decyzje właściciela.
Dalej: rg 'B-(158|164|178|233|243)' docs/owner/BACKLOG-S21.md

Dodano 15 kart wdrożeń i regresji, sprawdzono ścieżki zapisu.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Fala 4 gotowa. 15 kart, 36 rozłącznych ścieżek, budżety GIS 77/77. Raport w artifacts/codex-game-triage4-s25/WYNIKI.md.
Lider: git diff --stat 1a6bc9c24 codex-game-triage4-s25

B-153 · 3d783ddad · Wycinek OSM/NMT 81,91 m. Skrzydło NW zaczyna się na 0,585 m, spód pomostu zmienia szerokość. Brak prefabu TRAKT.
Następnie pomiar na trójkątach i test kontaktu. cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-g4-kapa-biebrza-s25/base.py

B-153 · NW dopasowane do siatki pomostu. Na początku 0,142 → 0 m, +16 tris High/Low. Testy obu kierunków 2/2 i mostów 6/6.
Dalej audyt osprzętu i kontrola ujęcia. cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-g4-kapa-biebrza-s25/render.py po

B-153 · GUGiK 2025 i OSM potwierdzają dwa pierwsze maszty. Dodano 2 wysięgniki ze stężeniami i 2 pasy podsypki. 86/86 testów GIS.
Następnie końcowa plansza i profil. cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-g4-kapa-biebrza-s25/render.py po

B-153 · Odbiór offline 834618caf względem 3d783ddad. Prześwit 204/441 → 0/441, min. zakład 39,99 mm. Identyczne skróty siatek drogi, kolizji, słupków, grodzic i kratownic. Unity UNVERIFIED.
Lider po imporcie 09 i przywróceniu TRAKT, pod slotem heavy. pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -Lighting clear

B-243 | Po git merge main (51f25cb5c) przywrócono test z 88d8523b2. 2 FAIL, 1 PASS przed naprawą.
Dalej: git apply artifacts/codex-g4-strzalki-gps-s25/network.patch

B-243 | Odczyt kierunkowego tagu OSM na jednokierunkowych według source_reversed. 65 PASS z B-241 i B-242.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-g4-strzalki-gps-s25/audit.py

B-243 | ce99750f3. 65+77 PASS, zamiana wykryta 3/3. C i Dojlidy bez zmian. VQA UNVERIFIED. Raport artifacts/codex-g4-strzalki-gps-s25/WYNIKI.md.
Lider: git diff 51f25cb5c codex-g4-strzalki-gps-s25 -- tools/worldgen

B-215 | Atrapa z ZIP w Łodzi, obcy cwd: proces 23, CMD 0, oba strumienie puste.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -m pytest -q tests/dist/test_postbuild_windows.py

B-215 | CMD 0 → 23 przy awarii, 1 bez EXE. Postbuild 35/35, budżety zielone. Poza zakresem stary wzorzec D3D12 i katalog regionów.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -m pytest -q tests/dist/test_build_hygiene.py

## codex-game-triage6-s25 · selekcja
Baza 556f1c590. Wykluczono 75 przydziałów z pięciu tabel. Sprawdzono luki GPS, kabiny, dróg i metryk.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Bramki GIS na bazie bez zmian gry — 77/77, 114,77 s. Log w artifacts/codex-game-triage6-s25/budzety.txt.
Następny krok — rg -n 'FlagHgvTimed|FirstBrake' game/Assets/_Project tools/physics-runner/Sim
Gotowe 15 kart w artifacts/codex-game-triage6-s25/zadania. Pliki istniejące i nowe sprawdzone względem bazy.
Następny krok — Get-ChildItem artifacts/codex-game-triage6-s25/zadania/*.md | Measure-Object
Zweryfikowano 15 ID, 105 par bez kolizji i 36 ścieżek. Raport i dowody w artifacts/codex-game-triage6-s25.
Następny krok lidera — git diff --stat 556f1c590 codex-game-triage6-s25

B-066 chwyt | HEAD = main 37ae4ff0594c. Data0.x = wear, Col.a = roughness bazowe, Data1.x = perforacja. Brak prefabu TRAKT.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-066 baza | 77 testów PASS. Blender LOD0/2 neutralny detal, 10/12/2 wszystkie na progu 0.12. PNG i FBX w artifacts/codex-g6-chwyt-kierownicy-s25.
Dalej: rg -n 'rim_wear|leather_wheel' tools/blender/truck/interior/build_interior.py

B-066 | Maska chwytu i podgląd Cycles. LOD0 przy neutralnym detalu 10/2/12 = 0.257/0.324/0.580. LOD2 = 0.250/0.318/0.580.
Dalej: & 'C:/Program Files/Blender Foundation/Blender 4.2/blender.exe' -b --factory-startup --python-exit-code 1 --python artifacts/codex-g6-chwyt-kierownicy-s25/probe.py -- export

B-066 | 3b018e1bc. 77 PASS po zmianie. check_export PASS z przypiętym AO, próbny AO FAIL SHA. VQA/Win64 UNVERIFIED, brak prefabu. Raport i PNG w artifacts/codex-g6-chwyt-kierownicy-s25.
Dalej: & 'C:/Program Files/Blender Foundation/Blender 4.2/blender.exe' -b --factory-startup --python-exit-code 1 --python tools/blender/truck/interior/check_export.py -- --manifest artifacts/codex-g6-chwyt-kierownicy-s25/export/pinned.json

Triage7 | 85a82251a, 253 wiersze backlogu, 90 różnych ID wyłączonych z fal 1–6. Sprawdzono późniejsze scalenia fizyki i kabiny.
Dalej: rg -n 'B-150|B-179|B-244|B-246' docs/owner/BACKLOG-S21.md

Triage7 | 15 kart, 31 istniejących ścieżek, 0 kolizji, GIS 77 PASS w 85,08 s. Bez zmian gry.
Dalej: Get-ChildItem artifacts/codex-game-triage7-s25/zadania/*.md

Triage7 | Karty e50d1cdc0, raport i log. Zgodność SHA 17 plików w katalogu dowodów. Unity i PNG poza triage.
Dalej: git diff --stat 85a82251a codex-game-triage7-s25

R309 | main aktualny, bez odrębnego WIP. B-996 scalone (8a96a2017). Audyt rejestracji Białegostoku.
Dalej: Get-Content scripts/export-region-catalog.py | Select-Object -Skip 237 -First 28

R309 | sync_city przyjęło 3 błędne niepuste manifesty na 3. Zapisano próbę i pomiar.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py

R309 | B-997 do zlecenia, wyniki w raporcie. 79 testów OK, brak kafli do odświeżenia.
Dalej: Get-Content artifacts/codex-backlog-r309-s25/WYNIKI.md

B-032 | Sprawdzono ADR i GATE-3. Są trzy archiwalne zestawy Blender High. Brak lokalnej sceny C i prefabu Tractor4x2_TRAKT.
Następnie: Get-FileHash C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b032-sbs-s25/*-po-*.png
B-032 | Obejrzano 4 × 2 pary Blender High, referencje 4/4 SHA zgodne. Osobny offline_review_g8, D51 bez zmian.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_sbs_report.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-032 | 203/203 testy zielone. Raport i PNG w artifacts/codex-g8-rozpoznanie-s25. Win64 UNVERIFIED.
Następnie: Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g8-rozpoznanie-s25/WYNIKI.md
Fala 9 | Baza 0bc2fcda2, osiem tabel po 15 przydziałów. Sprawdzam pozostałe zakresy z kodem.
Następnie uruchom git log -80 --oneline
Fala 9 | GIS 76/77. Błąd bazowy test_base_m_is_the_measured_median, 1,38 wobec 1,50 m. Bez zmian GIS.
Następnie uruchom Get-Content docs/owner/BACKLOG-S21.md | Select-String "B-115|B-110|B-113"
Fala 9 | 15 kart, 7 S i 8 M. Wspólne pliki administracyjne poza zakresem kodu.
Następnie uruchom Get-ChildItem artifacts/codex-game-triage9-s25/zadania/*.md
Fala 9 | Raport i 15 kart zweryfikowane, 26 ścieżek rozłącznych. GIS 76/77, szczegóły w raporcie.
Następnie uruchom git diff --stat 0bc2fcda2 codex-game-triage9-s25

B-107 · codex-g9-auta-s25 — brak Tractor4x2_TRAKT.prefab w Assets i lokalnego Builds. VQA UNVERIFIED. PC Low ma bias 0,5 i mnożnik 0,8 dla aut i vanów.
Następny krok: rg -n 'LodAt|VehicleCullFactor' game/Assets/_Project/World/Runtime/WorldInstances.cs

B-107 · test EditMode czterech klas, próba offline LodAt co 1 cm w obu kierunkach PASS. 16/34 m, kontrola 20 m, koniec par 150 m. Bez zmiany runtime.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-107 · 76 PASS, 1 FAIL test_base_m_is_the_measured_median (1,37 vs 1,50 m). WYNIKI.md w artifacts/codex-g9-auta-s25. Player, GPU i VQA UNVERIFIED.
Następny krok dla lidera: pwsh -NoProfile -File artifacts/codex-g9-auta-s25/probe.ps1

## B-997
Test offline odtworzył brak walidacji manifestu (1 failed).
Dalej po zmianie sync_city: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py -k registration

B-997: sync_city sprawdza obiekt JSON i region przed rejestracją. Miasto 2/2, razem 265 OK, 2 błędy odtworzone na bazie (katalog i typologia).
Dalej dla lidera: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_region_catalog_0267.py::test_refresh_replaces_stale_derived_fields_and_set tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median

B-999: test offline -CheckOnly przed poprawką: 2 PASS, 1 FAIL dla [1,2].
Po dodaniu porównania size_bytes: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_stage_tile.py

B-999: porównanie size_bytes, regresja 3/3 PASS. GIS 76/77, mediana 1,37 zamiast 1,50 także bez poprawki.
Lider: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median

B-999: test toleruje bajty spoza UTF-8 i sprawdza oba strumienie pwsh.
Dalej: 1..3 | ForEach-Object { cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/scripts/test_stage_tile.py }

B-999: 3 × 3/3 PASS. GIS 76/77, znana mediana 1,37 wobec 1,50. Logi w artifacts/codex-b999-fix-s25.
Lider: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_typology_0238.py::test_base_m_is_the_measured_median

## codex-game-triage11-s25 · filtr
253 ID minus 150 z tabel fal 1–10 daje 103 do oceny. Po kontroli kodu wybieram narzędzia offline, bez odbiorów regionalnych.
Następny krok po zapisaniu kart: git status --short --ignored artifacts/codex-game-triage11-s25

## codex-game-triage11-s25 · przekazanie
15 kart offline, 30 rozłącznych ścieżek, 15 sprawdzonych linków. GIS 76/77, znana różnica mediany B-typology w test_typology_0238.py:524.
Następny krok: git diff --stat ee6fe09be codex-game-triage11-s25

B-1003 | Test CLI przed poprawką 2/4 OK. 2,0004 pominięte, 2,0006 pokazane jako 2,001.
Następny krok po poprawce: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_route_links_s23.py -k main_join_diagnostics

B-1003 | Diagnostyka pełnej odległości i strony styku bez zmiany JSON. Testy celowane 5/5, budżety 76/77.
test_base_m_is_the_measured_median także na bazie 1,37 m vs 1,50 m. Raport artifacts/codex-b1003-s25/WYNIKI.md.
Następny krok lidera: git show codex-b1003-s25 -- tools/worldgen/streaming/route_links.py

B-170 | Przed zmianą 1/2. README i ZIP różne dla dwóch dat, wersja widoczna.
Następny krok po usunięciu daty — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/dist/test_g11_170.py

B-170 | Usunięto datę z szablonu. README i ZIP identyczne, testy 2/2. tests/dist 644/646 (D3D12 i katalog regionów). Raport artifacts/codex-g11-readme-s25/WYNIKI.md.
Następny krok lidera — git diff 926394992^ codex-g11-readme-s25 -- dist/windows/README.txt.in tests/dist/test_g11_170.py

R312 — odtworzono B-1007–1010 na prywatnych danych, bez Unity. Sprawdzono junction derived.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B artifacts/codex-backlog-r312-s25/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

R312 — budżety 76/77, znana mediana 1,37 m. Próba _restore z atrapami operacji plikowych dla B-1002.
Następnie: Get-Content artifacts/codex-backlog-r312-s25/pomiar.txt

R312 — raport gotowy, B-1007–1010, cztery różne pliki. Lider: przegląd B-1002 i B-1010.
Następnie: Get-Content artifacts/codex-backlog-r312-s25/WYNIKI.md

B-1004/1007: przed poprawką 6 porażek i 2 sukcesy w nowych testach menu.
Następnie popraw sync_city i uruchom cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py

B-1004/1007: walidacja ID i etapu przed rejestracją. 8/8 nowych testów i budżety OK. 274 OK, 1 błąd seams odtworzony na pierwotnym teście (indeks 24).
Następnie lider sprawdza styki: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py::test_city_membership_and_seams

## B-1006 / B-1009 po scaleniu main (026ded245)
Walidacja schematu i granic gotowa. 96/97 testów, budżety 77/77. Po integracji codex-szwy-bialystok-s25 sprawdzić Solniczki.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py

B-095 G12 — 17/17 testów odniesienia, brak kombinacji faz i przesunięć
Następny krok: $cache="$env:LOCALAPPDATA/uv/cache/archive-v0"; $env:PYTHONPATH="$cache/bG-mytFP-Z_TfbK2;$cache/7O-N7kqqQ9uaNpWs"; $env:PYTHONDONTWRITEBYTECODE="1"; cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/audio/tests/test_g12_phase.py

B-095 G12 — B-095 fazy i kontrola 6/6, legacy myli oktawę w 9/9 okien z silną drugą harmoniczną
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-095 G12 — budżety GIS 77/77, raport WYNIKI.md w artifacts/codex-g12-oktawa-s25
Następny krok: git show 766802f47

### codex-backlog-r313-s25 · 245f561b3
Przegląd zasad i rund 310–312. Przygotowano blokadę zapisów pytest z r312.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B artifacts/codex-backlog-r313-s25/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Odtworzono B-1011–1014 w czterech plikach. Zapisano pomiar.txt.
Następny krok: Get-Content artifacts/codex-backlog-r313-s25/pomiar.txt
Budżety 77/77 PASS, 8 junctionów, brak BLOCK.
Następny krok: rg -n far_field_gis_cache tests/gis
B-1002 potwierdzono dla znikającego cache na atrapach. WYNIKI.md zawiera cztery propozycje B-1011–1014.
Następny krok lidera: Get-Content artifacts/codex-backlog-r313-s25/WYNIKI.md

B-1011 — test z samym nagłówkiem CSV odtworzył KeyError (1 failed).
Następny krok po dodaniu walidacji — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py

B-1011 — SystemExit z nazwą CSV i ID. Menu 9/9, budżety zielone. Łącznie 97 zaliczonych, 1 błąd seams odtworzony też przed poprawką.
Następny krok lidera — git show codex-b1011-s25

R314 — wznowienie, git merge main FF do c66324cee. Brak osobnego WIP w HEAD. Przygotowano ochronę zapisów z r313. Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B artifacts/codex-backlog-r314-s25/guard.py tests/gis/test_budget_0221.py

R314 — 77/77 testów budżetowych. Następnie: rg -n 'build_world\(' tests/gis

R314 — cztery próby i symulacja unlink B-1002. Następnie: Get-Content artifacts/codex-backlog-r314-s25/pomiar.txt

R314 — raport gotowy. B-1017 po odrzuceniu duplikatu B-1001 bada typ list. Następnie: Get-Content artifacts/codex-backlog-r314-s25/WYNIKI.md -Encoding utf8

G13 zapytania 13.12 — kod 63a6a4328 i test a095f470b już na main. Ponowny odbiór offline 1/1 i refs 59/59. Raport w artifacts/codex-g13-zapytania-s25/WYNIKI.md.
Następny krok lidera — git show 63a6a4328 -- tools/refs/open_sources.py

## B-237 — codex-g14-trend-s25
Przegląd test_sbs_report.py i test_sbs_photometry.py wykazał brak testu mieszanej pary po zmianie kolejności i pustych median przy braku par.
Następny krok po dodaniu testu: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_regression_237.py`
Dodano dwa testy B-237. Wynik 2/2 PASS, 0,36 s. Brak błędu produkcyjnego.
Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
Budżety 77/77 PASS w 84,03 s. Raport i logi w artifacts/codex-g14-trend-s25.
Następny krok lidera: `git show 3974eccd8 -- tests/gis/test_regression_237.py`
B-1016 testy przed poprawką: 5 błędów, 24 zaliczone. Do dodania walidacja tiles przed paths.
Następny krok po poprawce: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_route_links_paths.py`
B-1016: corridor wymaga niepustej listy tiles. Po zmianie 29/29 PASS.
Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
B-1016: budżety 77/77 PASS. Dowody w artifacts/codex-b1016-s25.
Następny krok lidera: `git diff e031c7c2e^..e54542e9c -- tools/worldgen/streaming/route_links.py tests/gis/test_route_links_paths.py`

### codex-seams-odswiez2-s25
Odtworzono błąd w wierszu Izabelina. Regeneracja CSV po dodaniu grafu Dojlid Górnych.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py
Eksporter sprawdza pliki grafów z planu. Test porównuje pełną regenerację CSV bez stałej liczby kafli. Oba grafy ma 45 → 49 par, wszystkie UNVERIFIED. Miasto i budżety 114/114.
Następny krok dla lidera — git diff codex-seams-odswiez2-s25~2 codex-seams-odswiez2-s25

B-308 | a70abda28: brak CompanyDirectory i testów. Odczytano zasady, kartę i RegionCatalog.
Dalej: git grep -n GlobalPosition -- game/Assets/_Project

B-308 | DrivingLab High clear i overcast: 0/2, brak data w PlaceVehiclesForPreview:300. Slot zwolniony. Unity dodało nieśledzone .meta nawigacji.
Dalej po PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-brama-s25

B-308 | Katalog v1, dwie firmy WORKING_VALUE i walidacja kluczy
Dalej: git diff --stat HEAD~1

B-308 | 11 przypadków EditMode w pamięci
Dalej: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-308 | XML 11/11, pełny EditMode 1859 OK, 189 pominiętych, 2 błędy poza kartą. GIS 77/77. Boot clear 4/4 bez zmian, po overcast zabrakło miejsca.
Dalej: Get-PSDrive C

## codex-beam-bridge-fix-s25 — regresja
DK65-Grajewo-09 offline przed poprawką — tuple TypeError w linii 399, numpy PASS.
Po konwersji xy na tablicę powtórzyć: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_biebrza_cap.py -k active_span`

## codex-beam-bridge-fix-s25 — poprawka
_rail_approaches normalizuje xy przed odejmowaniem. Oba warianty PASS, 87/87 testów offline. Bez regeneracji i Unity.
Lider po integracji przed regeneracją DK65: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-beam-bridge-fix-s25`

## tile-podlaskie-105-094-s25 — kontrola wejść
OSM i BDOT 2002 zgodne SHA. Brak rekordu Region i pinów NMT/orto, derived i gugik współdzielone. Ingest wstrzymany.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
### Regresja
77/77 PASS w 78,36 s, tests.log. Dalej po zapisaniu skryptu dowodowego:
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B artifacts/tile-podlaskie-105-094-s25/audit.py
### Graf roboczy OSM
DK19 2259,930 m N–S i S–N, 13 węzłów z dojazdami, 16 punktów QA. Koniec 105-095 zgodny do zapisu 0,001 m.
Dalej: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B artifacts/tile-podlaskie-105-094-s25/coverage.py
### Kamery i pokrycie
4 kamery WORKING_VALUE. 488 ASC i 502 TIF bez pokrycia. Lider musi dostarczyć wpis Region, prywatny staging i przypięte arkusze. Po przygotowaniu:
& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/worldgen/ingest.py --region podlaskie-105-094
B-1019 — test przed poprawką: 2 błędy dla podwójnego label, 2 poprawne przypadki pojedyncze.
Po walidacji nagłówka uruchom: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py -k city_menu
B-1019 — city_menu odrzuca powtórzone kolumny przed iteracją. Katalog i budżety 116/116 PASS.
Lider — przegląd: git diff cf0700dce^..codex-b1019-s25 -- scripts/export-region-catalog.py tests/gis/test_bialystok_full.py

B-1025. Odtworzono 49 i 0 styków zależnie od kolejności. Dodano kontrolę kluczy JSON i testy zachowania CSV.
Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
B-1025. Pytest z budżetami 122/122 PASS. Raport w artifacts/codex-b1025-s25/WYNIKI.md.
Następny krok lidera: `git show 6a5eb1bf4 -- scripts/export-bialystok-seams.py tests/gis/test_bialystok_full.py`

## codex-petla-tykocin-s25 • 1
Baza main 9d9f2532, inwentaryzacja danych i ADR. Dalej: git grep -n Graph.Neighbors -- "*StreamingPolicy.cs"

## codex-petla-tykocin-s25 • 2
Graf, mapa OSM, specyfikacja i CSV. 45 kafli, obie trasy domknięte. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## codex-petla-tykocin-s25 • 3
77 testów OK. Preflight lokalny 45 braków scen + 25 poza pętlą. Obejrzano i poprawiono mapę. Dalej: git diff --check

## codex-petla-tykocin-s25 • 4
WYNIKI.md, mapa, CSV, petla.json i cztery zlecenia w artifacts/codex-petla-tykocin-s25. Lider w projekcie #12: $ids = (Get-Content "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-tykocin-s25\petla.json" -Raw | ConvertFrom-Json).regions -join ","; cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts/check-build-scenes.py --regions $ids --require-tiles --require-high

B-1025 | Scalono main, oba testy niezależnie sprawdzają zachowanie CSV.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-1025 | PASS po 7018c3a36, 126 testów w 131,56 s, w tym cztery zestawy budżetowe. Dowód w artifacts/codex-b1025-s25/pytest-merge.txt.
Lider przed integracją: git diff main...codex-b1025-s25 --stat
B-1027 | Testy offline, przed poprawką brak SystemExit dla niedomkniętego opisu, poprawny opis zachowany.
Dalej po zmianie city_menu: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py -k description
B-1027 | Ścisły CSV w city_menu, oba testy przeszły.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-1027 | PASS 128 testów w 157,15 s wraz z budżetami. Dowody w artifacts/codex-b1027-s25/.
Lider: git diff a35ab4b80~1..codex-b1027-s25

### 105-094 scalenie main i ADR 0389
Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-105-094 -DetachDerived

### 105-094 staging 12 plików prywatnych
Dalej: wgpy.cmd tools/worldgen/ingest.py --region podlaskie-105-094

### 105-094 region offline 344 budynki i trasa w obie strony
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-105-094-s25

### 105-094 świat i eksport 2261 m
Dalej: wgpy.cmd tools/worldgen/qa_report.py --region podlaskie-105-094

### 105-094 QA GIS 0 kolizji próbka poza S ostrzeżenie W
Dalej: wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

### 105-094 75 PASS 2 SKIP bez błędów ADR 0389 i odbiór warunkowy
Dalej: wgpy.cmd tools/worldgen/qa/seams.py --tiles podlaskie-105-094,podlaskie-105-095,podlaskie-105-093 --json seams.json --md seams.md

## codex-podlasie-karty3-s25 — rozpoznanie
Sprawdzono format karty 80, plan i 38 katalogów. Część centrów jest zajęta, typologie mają różne formaty.
Następny krok: Import-Csv artifacts/codex-podlasie-karty2-s25/etap-2b.csv

Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych w 153,52 s. Log w artifacts/codex-podlasie-karty3-s25/testy.log.
Następny krok: Get-Content artifacts/codex-podlasie-plan-s25/bdot.py

Wygenerowano 80 kart 81–160, indeks, wykaz 227 godeł i tabelę SIMC. Sprawdzono algorytm godeł na kartach 21–80.
Następny krok: Get-ChildItem artifacts/codex-podlasie-karty3-s25/zadania -Recurse -Filter task.md | Measure-Object

Kontrola 80 kart bez kolizji. Raport i ograniczenia w WYNIKI.md.
Następny krok lidera: Get-Content artifacts/codex-podlasie-karty3-s25/zadania/81*/task.md

### podlaskie-066-084 — 12 wejść SHA, prywatny staging
Dalej: wgpy.cmd tools/worldgen/ingest.py --region podlaskie-066-084

### podlaskie-066-084 — ingest wskazał zaakceptowany indeks offline
Dalej: wgpy.cmd tools/worldgen/build_region.py --region podlaskie-066-084 --offline-index

### podlaskie-066-084 — region offline NMT 2025
Dalej: Get-Content Data/Regions/podlaskie-066-084/roads.graph.json

### podlaskie-066-084 — trasa N-W i kadry QA
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-066-084-s25

### podlaskie-066-084 — świat i eksport, obie trasy OK
Dalej: wgpy.cmd tools/worldgen/qa/route_obstacles.py --tiles podlaskie-066-084

### podlaskie-066-084 — QA GIS, ostrzeżenia na szwach, brak korekt ręcznych
Dalej: wgpy.cmd tools/worldgen/qa/edge_closures_check.py podlaskie-066-084

### podlaskie-066-084 — szwy N i W 11 dróg bez FAIL, sprawdzono orto
Dalej: wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

### podlaskie-066-084 — ADR 0416, KRTG zweryfikowany, budżety 75 passed 2 skipped
Dalej: git show --stat HEAD

### podlaskie-066-084 — raport WYNIKI.md i SHA256.txt, odbiór Win64 oczekuje
Dalej: Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-066-084-s25\WYNIKI.md

### codex-game-triage19-s25 · karty
Z BACKLOG-S23 wybrano 15 kart po B-415. AI-03–06 pozostają w planie traffic.
Dalej: Get-Content artifacts/codex-game-triage19-s25/zadania/*.md | Select-String '^Zależności'

### codex-game-triage19-s25 · odbiór
48 rozłącznych ścieżek, 12 kart startowych i 3 zależne. Raport i karty w katalogu dowodów.
Dalej: Get-Content artifacts/codex-game-triage19-s25/WYNIKI.md

### codex-podlasie-karty3-s25 — wznowienie na 4a4f4f583
Scalenie main bez zmian. Cztery zestawy GIS przez wgpy.cmd, 77/77 w 192,61 s.
Dalej: Get-ChildItem artifacts/codex-podlasie-karty3-s25/zadania/*/task.md | Measure-Object

### codex-podlasie-karty3-s25 — odbiór dokumentacji
160 unikalnych pól, 80/80 odnośników, 305/305 godeł zgodnych z CSV. ADR przydziela lider.
Dalej: Get-Content artifacts/codex-podlasie-karty3-s25/zadania/81*/task.md

- codex-ui-projekt-s25 — inwentarz widoków. Dalej: `Get-Content docs/design/UI-INWENTARZ.md`.

- codex-ui-projekt-s25 — cztery palety i własne symbole SVG, kontrasty AA. Dalej: `node tools/ui/mockups/check.mjs`.

- codex-ui-projekt-s25 — makiety HTML i renderer Edge z kontrolą przepełnień. Dalej: `node tools/ui/mockups/render.mjs ../../../artifacts/codex-ui-projekt-s25 > ../../../artifacts/codex-ui-projekt-s25/kontrasty.csv`.

- codex-ui-projekt-s25 — odbiór plansz PC i wariantu telefonu, uzupełnienie S23. Dalej: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- codex-ui-projekt-s25 — specyfikacja, 18 kart i raport, 77 testów GIS zaliczonych. Dalej: `Invoke-Item ../../../artifacts/codex-ui-projekt-s25/porownanie.png`.

S24 · Sprawdzono S21–23, D102–103, P1 Maczka i stan kodu. Ustalono granice odbioru.
Dalej: rg 'B-4' docs/owner/BACKLOG-S23.md

S24 · 45 propozycji B-501–545, rozdzielone od kart AI i UI.
Dalej: Get-Content artifacts/codex-game-triage13-s25/zadania/hud.md

S24 · Sprawdzono 15 kart, 60 rozłącznych ścieżek i zgodność z tabelą.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

S24 · GIS 77/77, raport i karty gotowe.
Dalej: Get-Content artifacts/codex-game-backlog24-s25/zadania/okno.md

Fala 20 · B-501–515 z S24 przepisane na 15 kart g20 po fali 19. Zachowany prefiks S24.
Dalej: Get-ChildItem artifacts/codex-game-triage20-s25/zadania/*.md | Select-String '^- '
Fala 20 · 60 unikalnych ścieżek, 0 kolizji z 58 kartami, GIS 77/77. Raport i kolejność gotowe.
Dalej: Get-Content -Encoding utf8 artifacts/codex-game-triage20-s25/WYNIKI.md
B-508 | D102 sprawdzone. DeliveryLedger nie ma czasu operacji, test zegara nie porównuje sald.
Dalej: Get-Content game/Assets/_Project/Gameplay/DeliveryLedger.cs
B-508 | Reguła i 4 próby w pamięci. WORKING_VALUE brak korekty daje +3,02 PLN w dniu 2.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-bilans-s25
B-508 | 4/4, GIS 77/77. EditMode 2166 zaliczonych, 189 pominiętych, 7 porażek poza kartą. Slot zwolniony. Nieśledzony .meta nawigacji pozostawiony.
Dalej: Get-Content -Encoding utf8 artifacts/codex-g20-bilans-s25/WYNIKI.md

### codex-podlasie-karty3-s25 — WIP Podlasie — sprawdzenie kart po aktualizacji main
Po aktualizacji do e61d7d86b sprawdzono numery 1–160 i 160 unikalnych ID. Żadne z pól 81–160 nie ma katalogu w Data/Regions. Wszystkie odnośniki do typologii prowadzą do istniejących plików (31), a 305 par karta–godło zgadza się z arkusze.csv (227 wierszy). Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

### codex-podlasie-karty3-s25 — Podlasie 81–160 — potwierdzenie testów GIS po wznowieniu
Ponowny pomiar na 630a7da82 po aktualizacji z main — 77/77 testów GIS zaliczonych w 268,23 s. Liczba kart przed i po tym wznowieniu wynosi 80 w zakresie 81–160. Treść kart bez zmian. Lider — przydziel ADR po przeglądzie `Get-Content artifacts/codex-podlasie-karty3-s25/zadania/81*/task.md -Encoding utf8`.

### codex-game-triage21-s25 · audyt 56d07bfd7
S24 ma 45 pozycji, po B-501–515 zostaje 30. Do kart przechodzi 10, w tym dwie po B-516 i jedna po B-518. Brak B-320 i B-322 w bazie blokuje B-544 i B-522.
Następny krok — `Get-Content docs/owner/BACKLOG-S24.md -Encoding utf8 | Select-String "^\| B-5(16|17|18|20|27|34|35|36|39|45) "`

### codex-game-triage21-s25 · karty
10 kart w zadania/, B-534 omija zapis AmtController.cs z B-326. B-516 udostępnia punkty rozszerzeń dla B-517 i B-520.
Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

### codex-game-triage21-s25 · odbiór
GIS 77/77 w 78,74 s. 45 unikalnych ścieżek, 0 kolizji z 58 kartami. Raport obejmuje 20 odroczeń.
Lider — `Get-Content artifacts/codex-game-triage21-s25/WYNIKI.md -Encoding utf8`, zacznij od B-516 i B-518.

KTL 05 — zapis surowych masek i podział na rozłączne powierzchnie w parcels.py.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/ktl-5/check.py

KTL 05 — poprawiono szew z 3 różnic do 0, po obu stronach 81 węzłów. 77 testów zielonych.
Następny krok lidera po podłączeniu sekcji: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/ktl-5/check.py

## podlaskie-110-113 / ADR 0498
Potwierdzono rejestr i indeksy prep3. Brak sześciu rastrów lokalnie, skopiowano paczki 2011 i OSM do prywatnego stagingu.
Dalej po uzupełnieniu rastrów: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-110-113 -CacheRoot artifacts/tile-podlaskie-110-113-s25/cache -DetachDerived

podlaskie-110-113 — 77 testów budżetowych zaliczonych (93,68 s), budgets.log.
Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-110-113 -CacheRoot artifacts/tile-podlaskie-110-113-s25/cache -CheckOnly

podlaskie-110-113 — prywatny staging 10/10 SHA, NMT 2025 i orto 2024 z URL indeksów.
Dalej: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B tools/worldgen/ingest.py --region podlaskie-110-113

podlaskie-110-113 — ingest wskazał offline-index, build_region 54 węzły, 52 krawędzie, 226 budynków.
Dalej po zapisaniu trasy: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/roads/build_world.py --region podlaskie-110-113 --check-route

podlaskie-110-113 — Konopnickiej N–S i S–N po 8 węzłów, 2218,045 m osi. Cztery kamery i punkty QA.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-110-113-s25

podlaskie-110-113 — świat i eksport 1109 pkt, zero przeszkód. Trzy pary przed ResolveClosures, pięć ostrzeżeń poza trasą.
Dalej: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/qa_report.py --region podlaskie-110-113

podlaskie-110-113 — ADR 0498, 208 centroidów BDOT w polu, szew E bez FAIL. W/N/S i Win64 oczekują.
Dalej po integracji: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/qa/seams.py --tiles 'podlaskie-110-113,dk19-sokolka-19,podlaskie-111-113,podlaskie-110-112,dk19-sokolka-21' --json 'C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-110-113-s25/all.json' --md 'C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-110-113-s25/all.md'

podlaskie-093-061 ADR 0501 — Karta 116, pin 2025 i wspólny junction do odpięcia
Dalej: $rid='podlaskie-093-061'; pwsh scripts/stage-podlasie.ps1 -Region podlaskie-093-061 -CacheRoot C:/Users/matma/Documents/Claude/kamion/artifacts/../.claude/worktrees/codex-podlasie-prep3-s25/artifacts/codex-podlasie-prep3-s25/cache -DetachDerived

podlaskie-093-061 ADR 0501 — Staging prywatny, 12 SHA i ingest offline
Dalej: $rid='podlaskie-093-061'; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/build_region.py --region podlaskie-093-061 --offline-index

podlaskie-093-061 ADR 0501 — build_region 79,97 s, graf i teren
Dalej: $rid='podlaskie-093-061'; Get-Content Data/Regions/podlaskie-093-061/roads.graph.json -First 40

podlaskie-093-061 ADR 0501 — Trasa S–E i 8 miejsc QA
Dalej: $rid='podlaskie-093-061'; pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-093-061-s25

podlaskie-093-061 ADR 0501 — Budżety 75 zaliczonych, 2 pominięte
Dalej: $rid='podlaskie-093-061'; pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-093-061-s25

podlaskie-093-061 ADR 0501 — ADR 0501, zgodne 2 portale południowe i audyt OSM
Dalej: $rid='podlaskie-093-061'; Get-Content artifacts/tile-podlaskie-093-061-s25/slot.log -Tail 1

podlaskie-093-061 ADR 0501 — Kontrola trasy w obu kierunkach
Dalej: $rid='podlaskie-093-061'; & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' tools/worldgen/roads/build_world.py --region podlaskie-093-061 --context --refresh-restrictions (pod heavy)

podlaskie-093-061 ADR 0501 — Świat i eksport 853 punktów, zero kolizji
Dalej: $rid='podlaskie-093-061'; Get-Content artifacts/tile-podlaskie-093-061-s25/route_obstacles.json

podlaskie-093-061 ADR 0501 — QA GIS i szew S, player oczekuje na uzgodnienie
Dalej: $rid='podlaskie-093-061'; Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-093-061-s25/WYNIKI.md'

## tile-podlaskie-070-120-s25 • ADR 0538
Rejestr i pin 2025 potwierdzone. CheckOnly 12/12. D: 39,68 GiB, staging zatrzymany przez próg 40 GiB. Junctiony bez zmian.
Dalej po zwolnieniu miejsca z katalogu Git D:/kamion-wt/tile-podlaskie-070-120-s25: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-070-120 -CacheRoot C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep3-s25/artifacts/codex-podlasie-prep3-s25/cache -DetachDerived
S61 13 way, 4 przecięcia, wlot południowy do zatwierdzenia. Testy GIS 77/77. ADR 0538 proponowany.
Dalej: Get-PSDrive D
Orto i BDOT obejrzane, 310 centroidów, Z 140,75 m. Raport artifacts/tile-podlaskie-070-120-s25/WYNIKI.md. Odbiór GIS i playera czeka na miejsce.
Dalej po zapewnieniu >40 GiB + 434281013 B: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-070-120 -CacheRoot C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep3-s25/artifacts/codex-podlasie-prep3-s25/cache -DetachDerived

### ADR 0527 — Krynki
Karta 142 w blocked81-160.csv, brak osm_bbox_wgs84. CheckOnly odrzucony, derived to junction. Bez zapisu do cache.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Budżety 77/77 w 82,85 s. Dalej kontrola PRG i OSM: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-120-107-s25/audit.py
ADR 0527 proponowany. BDOT potwierdza granicę, luka po tolerancji 7434,70 m². W↔S do decyzji lidera. 77 testów OK, brak 8 rastrów lokalnie.
Po zatwierdzeniu wyjątku, coverage i udostępnieniu cache: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-120-107 -CheckOnly

Fala 22 · 20 szkiców S24 wstrzymanych po przeglądzie zależności. 0 do startu.
Następny krok — Get-Content docs/11_DECYZJE_WLASCICIELA.md -Tail 16

Fala 22 · 80 rozłącznych ścieżek, 62 karty porównawcze, 77 testów GIS zielonych, 30 propozycji S25.
Następny krok — Get-Content artifacts/codex-game-triage22-s25/WYNIKI.md

## 0468 · podlaskie-064-098 · preflight
Rejestr i coverage 4+4 obecne. Brak 11 plików lokalnie, derived to junction. Dowód inputs.csv. Następnie — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-064-098-s25/seams.py

0468 · PBF potwierdza 2593,41 m DW677 i 1730,44 m DW679. Szwy i relacje w osm.json. Następnie — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

0468 · 77 testów GIS OK. Kandydat DW677 N–S, 7 punktów QA, 8 kamer, bez korekt. Następnie po udostępnieniu wejść — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-064-098 -CheckOnly

0468 · ADR i raport częściowy C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-064-098-s25/WYNIKI.md. -CheckOnly nie znajduje lokalnego cache prep3. Po dostarczeniu wejść i potwierdzeniu prywatnych zapisów — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-064-098 -DetachDerived
 
## tile-podlaskie-064-099-s25 ADR 0467 — staging prywatny, 12 SHA OK, generated brak. Dalej: wgpy.cmd -B tools/worldgen/build_region.py --region podlaskie-064-099 --offline-index
0467 build_region offline 107,43 s, 885 krawędzi, Z 105,97. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-064-099-s25
0467 DW645 i DW677 w obu kierunkach OK. Dalej po Acquire heavy: wgpy.cmd -B tools/worldgen/roads/build_world.py --region podlaskie-064-099 --context --refresh-restrictions
0467 world OOM vegetation.py, slot zwolniony. Dalej: wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
0467 budżety 75 passed, 2 skipped. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-064-099-s25
0467 world i export OK. Dalej: wgpy.cmd tools/worldgen/qa/route_obstacles.py --tiles podlaskie-064-099 --out C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-064-099-s25/route_obstacles.json
### podlaskie-065-099 • ADR 0466 • kontrola wejść
Pin NMT 2025, indeks 4+4. Lokalny staging niekompletny, derived jest junction. Dalej: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
0466 • 77 testów OK w 128,67 s. Dalej: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/tile-podlaskie-065-099-s25/osm.py
0466 • DW645 S-W i W-S ciągłe w OSM. Propozycja S-W, 6 kamer i 4 punkty kontroli. Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-065-099 -CheckOnly
0466 • ADR i raport częściowy. Po dostarczeniu lokalnego cache: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-065-099 -CheckOnly
Fala 23 · 10 kart S25 na bf34e0957. Dalej sprawdź zapis komendą: Select-String '^- ' artifacts/codex-game-triage23-s25/zadania/*.md
Fala 23 · 30 rozłącznych ścieżek, 62 dokumenty porównawcze, 11 zgodnych kopii. Lider: Get-Content artifacts/codex-game-triage23-s25/WYNIKI.md

## B-602 · codex-g23-cena-s25
07668c261 zawiera bf34e0957. Capture traci wersję przy null i dopuszcza ujemny koszt. M06 wymaga ceny dodatniej.
Dalej: git diff --check -- game/Assets/_Project/Gameplay/FuelPriceState.cs
Dodano 5 stanów i wersję także dla odrzuconych cen. Koszt pochodzi z Capture.
Dalej: git diff --cached --check -- game/Assets/_Project/Tests/EditMode/Wave23B602Tests.cs
Dodano 6 przypadków WORKING_VALUE, w tym 1,25 l × 6,123 PLN/l.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
GIS 77/77. Następny krok po kontroli PHONE_RUN i zajęciu heavy (g23-cena-s25), zwolnienie w finally.
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
Win64 B-602 6/6, całość 2277 zal., 189 pom., 1 błąd TrailerAxleSyncTests. Raport i XML w artifacts/g23-cena-s25. 11 wygenerowanych .meta poza commitem.
Lider: git diff 07668c261..codex-g23-cena-s25

### podlaskie-093-136 — ADR 0480, 12 SHA OK, staging zatrzymany przy 31,19 GiB na D
Następny krok — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py

### podlaskie-093-136 — 77 testów GIS zaliczonych w 92,79 s
Następny krok — Get-PSDrive D

### podlaskie-093-136 — DW664 2066,42 m W–E, 6 kamer i 6 kontroli, NMT i orto pełne
Następny krok — Get-Content Data/Regions/podlaskie-093-136/route_endpoints.json

### podlaskie-093-136 — BDOT 295 centroidów, ADR 0480, staging oczekuje na miejsce
Następny krok — Set-Location (git rev-parse --show-toplevel); Get-PSDrive D

### podlaskie-107-069 — wznowienie ADR 0525
git merge main bez zmian. Region zgodny z b3c1adf72. derived jest junction do main, brak world pod bieżącą ścieżką. Bez zapisu do cache.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

### podlaskie-107-069 — odbiór GIS warunkowy po wznowieniu
77/77 testów w 109,13 s. PBF i 22 pliki regionu zgodne po uwzględnieniu EOL. Brak prywatnego world i 11 wejść GUGiK. Raport w artifacts/tile-podlaskie-107-069-s25/WYNIKI.md.
Następny krok po udostępnieniu cache prep3 w worktree — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-107-069 -CheckOnly

### codex-game-triage24-s25 — karty
10 kart S25, 24 unikatowe ścieżki zapisu. Sprawdzono pliki odniesienia i 72 karty innych zleceń.
Następny krok — Get-Content artifacts/codex-game-triage24-s25/zadania/*.md -Encoding utf8

### codex-game-triage24-s25 — raport
WYNIKI.md zawiera kolejność, zależności i zakres pomiarów. Zweryfikowano odnośniki.
Następny krok — Get-Content artifacts/codex-game-triage24-s25/WYNIKI.md -Encoding utf8

### podlaskie-084-099 • wznowienie ADR 0545
Scalono main do gałęzi zadania. Brak świata w bieżącym derived (junction do main). Bez zapisu do cache.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

### podlaskie-084-099 • odbiór GIS warunkowy
77/77 testów w 279,88 s. Potwierdzono KRTG i 23 pliki regionu z uwzględnieniem EOL. Brak 4 rastrów wejściowych i 250 produktów derived. Wlot W 0,93 m poza polem, szwy i player oczekują. Dowody w artifacts/tile-podlaskie-084-099-s25/WYNIKI.md.
Następny krok po przywróceniu prep3 — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-084-099 -CheckOnly
R318. git merge main bez zmian. Budżety 77 passed, 8 junction, brak BLOCK.
Następnie: Get-Content scripts/export-bialystok-seams.py
R318. Odtworzono B-1031–1034 na czterech plikach, wyniki w pomiar.txt.
Następnie: Get-Content tests/gis/test_world_roads.py -Head 68
R318. Izolacja 7/7 ścieżek prywatnych. Raport i dowody gotowe.
Następnie: Get-Content artifacts/codex-backlog-r318-s25/WYNIKI.md

B-616 | 8cfcb26a5 zawiera 625905a21. Brak lokalnej pary i ID w KTL1. Plan pomiaru WORKING_VALUE.
Dalej: Get-Content tools/tilelab/pack.py

B-616 | Parser KTL1 i rozłączne zakresy GLB, CSV z deltą GLB minus KTL.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave25_b616.py

B-616 | 5 prób zielonych, w tym brak i ucięcie obu plików.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-616 | WORKING_VALUE 1012/169084 B, bilans 0/0 B błędu. 77 testów budżetowych OK. Teren UNVERIFIED.
Dalej: Get-Content artifacts/g25-bajty-s25/WYNIKI.md -Encoding utf8

codex-game-triage26-s25 | Baza 24702b62f, dyspozycja 22:25: z 30 tematów S26 wybrano B-701–706, 708, 715, 722, 723, 729, 730. Sprawdzono API i referencje asmdef; TileLab poza zestawem EditMode.
Dalej: Get-Content docs/owner/BACKLOG-S26.md | Select-String 'B-70[1-68]|B-715|B-72[239]|B-730'

codex-game-triage26-s25 | Rozpisano 12 kart w zadania/, w tym 6 dla pętli dostaw, 3 próby Unity bez zmian produkcyjnych, 1 próba .NET i 2 kontrole HDD.
Dalej: rg '^# |^- `' artifacts/codex-game-triage26-s25/zadania --no-ignore

codex-game-triage26-s25 | 12/30 kart S26, 36 unikalnych ścieżek, 28 odwołań bez braków, 0 trafień w 722 kartach. Osobne listy UI i kierownic niedostępne; zapis tych prób tylko w testach. Doprecyzowano B-701 i B-723.
Dalej: Get-Content artifacts/codex-game-triage26-s25/WYNIKI.md -Encoding utf8

## B-729 · przegląd
Brak obu skryptów. Potwierdzono contentSha256 w metadanych Windows i D106. Próby tylko na kopiach WORKING_VALUE.
Następny krok po dodaniu skryptu i fikstur: pwsh -NoProfile -File tests/scripts/test-g26-b729-match.ps1
B-729 · Dodano odczyt trzech kopii i liczniki PNG. Brak pliku zwrócił UNVERIFIED, exit 2.
Następny krok: pwsh -NoProfile -File tests/scripts/test-g26-b729-match.ps1
B-729 · 7 prób WORKING_VALUE, exit 0. MATCH 1, REJECTED 3, UNVERIFIED 3.
Następny krok: git diff --check bf8d33b20 HEAD
B-729 · 77 testów GIS PASS, exit 0. Raport i stdout w artifacts/codex-g26-archiwum-s25 oraz artifacts/g26-archiwum-s25.
Następny krok lidera: pwsh -NoProfile -File tests/scripts/test-g26-b729-match.ps1
B-730 · Preflight tylko do odczytu. Obsługa files i pojedynczego local_path OSM. Próba błędnego ID wykazała 3 problemy.
Następny krok: pwsh -NoProfile -File tests/scripts/test-g26-b730-sources.ps1
B-730 · 15 prób WORKING_VALUE PASS, w tym blokada odczytu. 15 porównań drzewa i SHA-256 bez różnic.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-730 · GIS 77/77 PASS, exit 0. Raport i dowody w artifacts/g26-zrodla-s25 oraz artifacts/codex-g26-zrodla-s25.
Następny krok lidera: pwsh -NoProfile -File tests/scripts/test-g26-b730-sources.ps1

### codex-game-triage27-s25 · 16.12
Po 12 kartach fali 26 wybrano 13 z pozostałych 18 tematów S26. Karty w artifacts/codex-game-triage27-s25/zadania.
Następny krok — `Get-ChildItem artifacts/codex-game-triage27-s25/zadania/*.md | Select-String '^- ' | Group-Object Line | Where-Object Count -gt 1`
Zweryfikowano 29 odwołań i 40 rozłącznych ścieżek zapisu. Kolejność oraz 5 pozostałych tematów w WYNIKI.md.
Następny krok lidera — `Get-Content artifacts/codex-game-triage27-s25/zadania/skret.md`

0467 Scalono main fe26a4bc0, zachowano oba dzienniki. Dalej — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/qa/edge_closures_check.py podlaskie-064-099
0467 · 128 GLB zgodnych rozmiarem, SHA rastrów OK. Konflikt E 238234228/85522888 pozostaje. Dalej — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
0467 · ADR i C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-064-099-s25/WYNIKI.md gotowe. Po merge 75 passed, 2 skipped. Przed Win64 z kartą 81 sprawdzić konflikt E — & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/qa/edge_closures_check.py podlaskie-064-099

## codex-game-backlog27-s25 · rozpoznanie
Baza d5ae0a9a7. Sprawdzono P1 Maczki, D102/103/105, zakres UI-01–18 i stan klas streamingu.
Następny krok — porównać zakresy poleceniem `rg '^\| B-' docs/owner/BACKLOG-S2[12].md --glob '*.md'` (w PowerShell użyj Get-ChildItem docs/owner/BACKLOG-S2[12].md | Select-String '^\| B-').
S27 · 46 pozycji B-801–846, porównanie z 253 ID S21 i 45 ID S22. Do fali 18 wybrano pierwsze 15.
Następny krok — `Get-Content docs/owner/BACKLOG-S27.md | Select-String '^\| B-8' | Select-Object -First 15` i przygotowanie kart.
S27 · przygotowano 15 kart B-801–815 w formacie fali 13. Następny krok
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
S27 · 77 testów GIS PASS, 15 kart i raport skopiowane wraz z backlogiem do katalogu lidera. Bez Unity i zmian gry.
Następny krok lidera — `Get-Content artifacts/codex-game-backlog27-s25/zadania/B-802.md`.
S27 · fala 28 · 10 kart B-801–808, 813 i 815 z osobnymi testami. Audio w PlayMode.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
S27 · fala 28 · 40/40 różnych ścieżek, 77 testów GIS PASS w 105,40 s. WYNIKI.md zawiera kolejność i granice kontroli.
Następny krok lidera — Get-Content artifacts/codex-game-triage28-s25/zadania/b802.md

B-801 | B-516 testuje gotowy plan w PlayMode, brak zmiany celu GPS. Baza jest potomkiem 388013a18.
Następny krok: git diff -- game/Assets/_Project/Gameplay/NavStreamFollower.cs game/Assets/_Project/World/Runtime/Streaming/RoutePrefetch.cs

B-801 | GPS przekazuje zaakceptowany plan i RouteS. Ślad po rezerwacji i bramce retry. Bez zmian Ready.
Następny krok: Get-Content game/Assets/_Project/Tests/EditMode/FullMapEtaTests.cs

B-801 | Makieta EditMode z trzema przebiegami, próg 600 m WORKING_VALUE, odczyt z bliskości przy 950 m.
Następny krok: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g28-b801-s25

B-801 | Czwarty wariant zmienia cel w trakcie planowania S8. Sprawdza też brak starego celu w czasie planowania Tykocina.
Następny krok po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-801 | 4/4 PASS, GIS 77/77. EditMode 2393 PASS, 189 pominiętych, 1 FAIL TrailerAxleSyncTests:225. Slot zwolniony, XML i raport w artifacts/g28-b801-s25.
Następny krok lidera: git diff 973056191..17a564dc2 -- game

Fala 29 | 10 kart S27 z b733f0ad8. Następny krok — kontrola list zapisu.
Get-Content artifacts/codex-game-triage29-s25/zadania/*.md | Select-String '^- .*game/' | Group-Object Line | Where-Object Count -gt 1

Fala 29 | b8bb236a3, 40/40 unikalnych ścieżek, GIS 77/77 w 90,57 s. Raport w artifacts/codex-game-triage29-s25/WYNIKI.md.
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Następny krok lidera — Get-Content artifacts/codex-game-triage29-s25/WYNIKI.md

B-816 · S24 i B-802 nie łączą pomiarów z decyzją. Odnoga = Target, kierunek wymaga jawnego wejścia.
Następny krok → Get-Content game/Assets/_Project/World/Runtime/Streaming/LoadPhaseTrace.cs

B-816 · Ostatnia pełna para Ready dla kierunku, celu i tieru może przyspieszyć start.
Następny krok → git diff --check

B-816 · Dodano trzy przypadki EditMode z kontrolą granicy w metrach i przerwaniem po I/O.
Następny krok → pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g29-b816-s25

B-816 · GIS 77/77, B-816 3/3, High 30→60 m, Low 30→30 m. EditMode ma jeden błąd TrailerAxleSyncTests poza kartą.
Następny krok → Get-Content artifacts/g29-b816-s25/trace.txt

Fala 30 · 10 kart z S27 po odjęciu 20 kart fal 28–29. Sprawdzono listy zapisu.
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Fala 30 · GIS 77/77. Po sprawdzeniu KTL-18 zamiana B-817 na B-842. 10 kart, 36 różnych ścieżek.
Następny krok → Get-Content -Encoding UTF8 artifacts/codex-game-triage30-s25/WYNIKI.md

B-812 baza 428a939c4. Brak próby ShiftEngage → Idle w DrivelineSfxTests.
Dalej: Get-Content game/Assets/_Project/Audio/EngineLayerGrid.cs
B-812 GIS 77/77. Dodano trzy przebiegi PlayMode na bazie produkcyjnej.
Po PHONE_RUN i zajęciu heavy: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Wave30B812Tests
B-812 baza XML potwierdza nadmiarową flagę 4 po anulowaniu (3 zamiast 2).
Dalej: git diff -- game/Assets/_Project/Audio/DrivelineSfx.cs
B-812 AmtClutchClosed tylko przy ShiftEngage → Drive. API bez zmian.
Po PHONE_RUN i zajęciu heavy: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64
B-812 po zmianie 12/12, GIS 77/77. Pełny PlayMode 630/707 zielonych, 32 błędy poza kartą. Dowody artifacts/g30-b812-s25.
Lider: git diff 428a939c4..codex-g30-b812-s25 -- game/Assets/_Project/Audio game/Assets/_Project/Tests/PlayMode

podlaskie-082-101 — ADR 0570, brak pierwszego ASC w głównym cache, junctiony bez zmian
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py

podlaskie-082-101 — Budżety 77 PASS w 169,02 s
Następnie: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-082-101 -CheckOnly

podlaskie-082-101 — 15 SHA zgodnych, prywatny staging
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region podlaskie-082-101

podlaskie-082-101 — build_region 13 węzłów 10 krawędzi 47 budynków
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region podlaskie-082-101 --check-route

podlaskie-082-101 — DK64 S-W i W-S po 4 węzły, 4 punkty QA
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-082-101-s25

podlaskie-082-101 — ADR 0570, orto i OSM, 41 BDOT + 6 OSM, 6 przecięć
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa_report.py --region podlaskie-082-101

podlaskie-082-101 — build_world i eksport 444 punktów, heavy zwolniony
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/route_obstacles.py --tiles podlaskie-082-101 --out artifacts/tile-podlaskie-082-101-s25/route_obstacles.json

podlaskie-082-101 — QA 0 koliderów, 0 braków nawierzchni, jasny materiał na DK64
Następnie: Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-082-101-s25/WYNIKI.md

podlaskie-082-101 — Magazyn 260 plików 503131235 B, zweryfikowane SHA-256, player oczekuje
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/seams.py --tiles podlaskie-082-101,podlaskie-082-100 --json artifacts/tile-podlaskie-082-101-s25/s.json --md artifacts/tile-podlaskie-082-101-s25/s.md

S28 • Baza e6bb7997a, sprawdzone S21–S27, UI-01–18 i ślady P1. Zapisano warunki odbioru.
Następnie → Get-Content docs/owner/BACKLOG-S28.md

S28 • B-901–942, 42 zadania i 6 pytań do właściciela. Porównanie z S21–S27 i UI-01–18 w backlogu.
Następnie → Get-ChildItem artifacts/codex-game-backlog28-s25/zadania

S28 • Przygotowano 15 kart fali 18, sprawdzono zgodność kryteriów z tabelą.
Następnie → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

S28 • Raport i 15 kart skopiowane do artifacts lidera, zgodność SHA-256. Testy GIS 77/77. Bez Unity i zmian kodu.
Następnie → Get-ChildItem artifacts/codex-game-backlog28-s25/zadania/*.md

## codex-game-triage31-s25 — dobór
Baza a2ff3f385. Z 42 wierszy S28 wybrano 11 prób offline. B-913 dzieli TruckAudioController.cs z B-840.
Następny krok — `Select-String '^\| B-9(02|04|05|07|08|12|21|22|23|34|37) ' docs/owner/BACKLOG-S28.md`

## codex-game-triage31-s25 — karty
11 kart EditMode, osobne testy i metadane. B-912 odbiera sygnał po stronie audio.
Następny krok — `git diff --check a2ff3f385 HEAD`

## codex-game-triage31-s25 — odbiór
11 kart, 43 rozłączne ścieżki po ograniczeniu B-904, GIS 77/77. Raport i dowody skopiowane do artifacts/codex-game-triage31-s25.
Następny krok lidera — `git diff --stat a2ff3f385 codex-game-triage31-s25`

### B-904 · codex-g31-b904-s25
Baza 14bedd13a. Oddzielne testy cache i łączy. Klucz obserwowalny przez TileOf i Links[i].id.
Dalej: pwsh artifacts/g31-b904-s25/proba.ps1
Próba offline na bazie 14bedd13a: 6/6 zgodnych śladów, odczyty wsi 1/1/2 w każdym kierunku. Bez potrzeby zmiany runtime.
Dalej: Copy-Item artifacts/g31-b904-s25/B904Tests.cs game/Assets/_Project/Tests/EditMode/
Test B904Tests i meta dodane. Ślady przed i po identyczne w 6 przejazdach.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g31-b904-s25
GIS przez wgpy.cmd, exit 0. Wynik w gis.txt.
Dalej pod slotem heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
EditMode Win64 B904 E/W 2/2. Razem 2444 passed, 189 skipped, 1 failed (TrailerAxleSyncTests.cs:225). Slot zwolniony. 11 wygenerowanych .meta poza commitem.
Dalej: git diff --check 14bedd13a HEAD

## tile-podlaskie-112-115-s25 · ADR 0622
Karta 236, indeks 4+4. Brak cache w artifacts prep4, derived współdzielony przed stagingiem.
Następny krok: & 'C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/tile-podlaskie-112-115-s25/input.py

## tile-podlaskie-112-115-s25 · ADR 0622
WFS 8/8 i SHA 12/12. Staging blokuje rezerwa 40 GiB.
Następny krok: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-112-115 -CacheRoot artifacts/podlaskie-112-115/cache -DetachDerived

## tile-podlaskie-112-115-s25 · ADR 0622
OSM 1268B W–E przez 70989620, 39227171 i 1528743966. Pominięto prywatne dojazdy.
Następny krok: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## tile-podlaskie-112-115-s25 · ADR 0622
Budżety 77 passed w 205,90 s, budgets.log.
Następny krok: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/tile-podlaskie-112-115-s25/pre.py

## tile-podlaskie-112-115-s25 · ADR 0622
Oś OSM 2097,39 m, 3 węzły kolejowe, 7 punktów QA i 14 kamer do sprawdzenia na grafie.
Następny krok: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-112-115 -CacheRoot artifacts/podlaskie-112-115/cache -DetachDerived

## tile-podlaskie-112-115-s25 · ADR 0622
ADR 0622 proponowany. Ponowny staging zatrzymany przez próg 40 GiB. Dowody w WYNIKI.md.
Następny krok: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-112-115 -CacheRoot artifacts/podlaskie-112-115/cache -DetachDerived

## codex-game-triage32-s25 · dobór
Baza 25e300746. S28 ma 42 pozycje, 11 scalonych z fali 31. Wybrano B-903, 906, 911, 913, 914, 931, 933, 939, 940 i 941. B-911 tylko w mapperze i testach.
Następny krok — sprawdź kontrakty przed zapisaniem kart poleceniem `rg "Slot\(|Pedal" game/Assets/_Project/Input`.
Zapisano 10 kart. B-938 zastępuje B-931, bo podgląd pedałów nie obsługuje jazdy, a sterownik HID ma osobną kartę. B-911 korzysta z istniejącego wywołania Slot.
Następny krok — `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
Kontrola zakończona. 40 różnych ścieżek, 0 trafień w 108 dokumentach, GIS 77/77. Raport w artifacts/codex-game-triage32-s25/WYNIKI.md.
Następny krok lidera — `git diff --stat 25e300746 codex-game-triage32-s25`.
Fala 33 — po rezerwacji 21 z 42 pozycji S28 brak samodzielnej dziesiątki. S29 zawiera 30 propozycji.
Następny krok — `Get-Content docs/owner/BACKLOG-S29.md`.
Fala 33 — 10 kart D107. B-1009 czyta model z zakresu B-921 bez zapisu do niego.
Następny krok — `git diff --check 58c28bb1b HEAD`.
Fala 33 — 31 unikalnych ścieżek, 0 trafień w 151 dokumentach, GIS 77/77. Raport WYNIKI.md.
Następny krok lidera — `git diff --stat 58c28bb1b codex-game-triage33-s25`.

B-1001 · Pomiar Find na ed085c4bc, model identyczny z 58c28bb1b. WORKING_VALUE [A,X,C,X] → [N,C,N,A], odwrotnie [R] bez zmian.
Następnie po dodaniu porównania i asercji uruchom `dotnet run --project artifacts/g33-b1001-s25/probe`.

B-1001 · ChangesSince i 3 testy EditMode. Próba .NET PASS, dodane [N], wycofane [X].
Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

B-1001 · Budżety 77/77, raport artifacts/g33-b1001-s25/WYNIKI.md. Unity UNVERIFIED.
Następnie lider w zbiorczym odbiorze D107 po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.

G34 · Z BACKLOG-S29 wybrano 18 kart offline D107, w tym dwie próby regresji AI.
Następnie sprawdź ścieżki poleceniem `Select-String '^- ' artifacts/codex-game-triage34-s25/zadania/*.md | Group-Object Line | Where-Object Count -gt 1`.
G34 · 68 unikalnych ścieżek, 0 trafień w 85 kartach, GIS 77/77. Raport i kolejność w WYNIKI.md.
Następnie lider otwiera indeks poleceniem `Get-Content artifacts/codex-game-triage34-s25/WYNIKI.md -Encoding utf8` i zleca karty zgodnie z D107.

### B-1011 — próba bazowa
.NET zwrócił A i B, bez informacji o rampie. C pozostała dostępna.
Następnie po dodaniu modelu: Copy-Item game/Assets/_Project/Gameplay/RampWithdrawal.cs artifacts/g34-b1011-s25/proba/

B-1011 — model i NUnit gotowe. Próba .NET PASS, 1/2 zbieżności, 9 par stanów i brak mapowania.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-1011 — 77 testów budżetowych PASS. Raport lokalny, Unity UNVERIFIED do odbioru D107.
Następnie dla lidera: Get-Content artifacts/g34-b1011-s25/WYNIKI.md

## B-1030 · baza cc099981c
7 prób WORKING_VALUE zapisano w artifacts/g34-b1030-s25/przed.log. AxisCalibrator jest strukturą, więc kopia przetrwa Reset.
Następnie po dodaniu modelu i asercji uruchom `dotnet run --project artifacts/g34-b1030-s25/proba`.
B-1030 · Dodano PedalRangeChange i NUnit EditMode. Próba .NET 7/7 PASS, Unity UNVERIFIED (D107).
Następnie uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
B-1030 · Budżety 77/77 PASS. Raport i logi w artifacts/g34-b1030-s25. Odbiór Unity D107 pozostaje u lidera.
Następnie lider może powtórzyć `dotnet run --project artifacts/g34-b1030-s25/proba` i uwzględnić Game.Tests.B1030Tests w odbiorze fali.

## codex-game-triage35-s25 · 16.12.2026
S29 ma 28 kart i dwie blokady. Przygotowano S30 i 16 kart D107.
Następny krok: git grep -n D107 -- artifacts/codex-game-triage35-s25/zadania

Fala 35 · sprawdzono 64 unikalne ścieżki, bez kolizji w 856 dokumentach. Raport gotowy.
Następny krok lidera: Get-Content artifacts/codex-game-triage35-s25/WYNIKI.md -Encoding utf8

Fala 36 · S30 ma 16 kart. Zaproponowano 15 pozycji S31. Dalej: Get-Content docs/owner/BACKLOG-S31.md -Encoding utf8
Fala 36 · 15 kart, 60 nowych ścieżek, brak kolizji w 3293 dokumentach. Dalej: Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/lead-s25/queue.txt
Fala 36 · potwierdzono 17 zleceń w kolejce. Dalej: Get-Content artifacts/codex-game-triage36-s25/WYNIKI.md -Encoding utf8
Fala 38 · S32 kończy się na B-1315. Zaproponowano 15 kart S33. Dalej uruchom Get-Content docs/owner/BACKLOG-S33.md
Fala 38 · 15 kart i 16 zleceń przygotowanych, 60 rozłącznych ścieżek. Dalej uruchom Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/lead-s25/queue.txt
Fala 38 · potwierdzono 16 wpisów. Dalej uruchom Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-game-triage38-s25/WYNIKI.md

## codex-game-triage39-s25
S34 B-1501–1515 proponuje 15 niezależnych funkcji. W bazie febbc8e81 scalono g36 i g37, brak g38.
Następny krok: Get-Content docs/owner/BACKLOG-S34.md

15 kart S34 gotowych. Sprawdzono rozłączność 60 ścieżek i brak kolizji z dostępnymi zleceniami.
Następny krok: git log main -50 --oneline

W kolejce zweryfikowano 17 wpisów g39, odbioru g36–38 i triage40. G38 bez scaleń w febbc8e81.
Następny krok: git log main --oneline --grep='merge: codex-g38-'

## codex-game-triage40-s25 · S35
B-1601–1615, niezależne obliczenia dla ładunków paletowych. Następnie: Get-Content artifacts/codex-game-triage40-s25/plan.txt

## g40 · walidacja
15 kart, 60 rozłącznych ścieżek, 16 zweryfikowanych task.md. Następnie: Get-Content artifacts/codex-game-triage40-s25/kolejka.txt

## g40 · zlecono
Potwierdzono zapis 16 nazw w kolejce. Raport w artifacts/codex-game-triage40-s25/WYNIKI.md. Po odbiorze: Get-Content artifacts/codex-odbior-g36-g38-s25/WYNIKI.md

### codex-podlasie-produkty7-s25
Brak worktree tile-podlaskie. Dwa scalone odbiory z exit=0 mają prywatne Library. Pomijam popraw3 (started).
Następny krok — Get-Process Unity -ErrorAction SilentlyContinue
Usunięto 42 090 plików cache w dwóch Library. Pozostało po 13 031 plików .meta. Temp nie było.
Następny krok — Get-PSDrive C,D,E
Zweryfikowano SHA-256 C i F dla 15 manifestów i ich plików. Dziewięć światów po 130 GLB, sześć paczek dowodowych.
Następny krok — Get-ChildItem F:\kamion-archiwum\produkty-podlasie -Directory
15 junctionów do sprawdzonych paczek na F. Dodatkowe kopie na F w katalogu zadania.
Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py
Kontrola końcowa 259 junctionów, 77 testów GIS zaliczonych. Raport i CSV w artifacts/codex-podlasie-produkty7-s25.
Następny krok lidera — git diff main...codex-podlasie-produkty7-s25 -- docs/produkty-podlasie-s25.md STATUS.md

## codex-game-triage42-s25 · S37
B-1801–1815 wolne. Zaproponowano 15 modeli LooseBulk. G38 potwierdzone 82/82, g39–41 obecne 84/180 plików na 36f0a0379.
Następny krok — `Get-Content docs/owner/BACKLOG-S37.md | Select-String '^\|B-'`
Przygotowano 15 kart, 60 unikalnych ścieżek bez trafień w innych zadaniach i 17 plików task.md.
Następny krok — `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-game-triage42-s25/zlecenia.txt`
Dopisano i odczytano 17 zleceń. Raport w artifacts/codex-game-triage42-s25/WYNIKI.md. Odbiór ma ponownie sprawdzić 24 brakujące karty.
Następny krok po odbiorze — `Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-odbior-g39-g41-s25/WYNIKI.md`

## codex-game-triage43-s25 · S38
Na e2bbd0c2d4 sprawdzono CargoFit i dodano 15 propozycji B-1901–1915. Odbiór g39–41 w toku.
Następnie: Get-Content docs/owner/BACKLOG-S38.md

G43 · 15 kart w artifacts/codex-game-triage43-s25/zadania. 60 rozłącznych nowych ścieżek. W main g39–41 komplet 36/45, g42 1/15.
Następnie: Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/lead-s25/queue.txt

G43 · zweryfikowano task.md i dopisano 15 kart oraz triage44 do kolejki. Odbiór g39–41 UNVERIFIED, bez powtórnego zlecenia.
Następnie: Get-ChildItem C:/Users/matma/Documents/Claude/kamion/artifacts/codex-odbior-g39-g41-s25

B-2101 — DockTransferLink, 3 stany przydziału, bramka CargoFit. BACKLOG-S40 brak w gałęzi.
Następnie: Get-Content game/Assets/_Project/Gameplay/DockTransferLink.cs

B-2101 — 3 przypadki EditMode i próba SDK poza Assets. Log w artifacts/codex-g45-b2101-s25/dotnet.log.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-2101 — 28/28 asercji SDK, 77/77 pytest. Raport i próba skopiowane. Unity UNVERIFIED do odbioru D107.
Następnie (lider): dotnet run --project artifacts/codex-g45-b2101-s25/proba

B-2115 — DockTransferGate i meta, 5 stanów, kolejność dziennika skanów.
Następnie: Get-Content game/Assets/_Project/Gameplay/DockTransferGate.cs

B-2115 — 7 testów EditMode do odbioru, 29 asercji offline PASS.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-2115 — 77/77 pytest, 29/29 SDK, raport WYNIKI.md. Unity UNVERIFIED (D107).
Następnie (lider): dotnet run --project artifacts/codex-g45-b2115-s25/proba

B-2305 | D102–107 przeczytane, S42 brak. CargoFit identyczny z d3589a9100, SDK 10.0.404.
Dalej: New-Item -ItemType Directory -Force artifacts/codex-g47-b2305-s25/proba
B-2305 | PickupSlots sortuje kopię po minucie i ID ordinal, zwraca salda i pierwszy niedobór. Kontrola zakresów i sumy Int64.
Dalej: Copy-Item game/Assets/_Project/Gameplay/{CargoFit,PickupSlots}.cs artifacts/codex-g47-b2305-s25/proba/ (bash)
B-2305 | .NET 34/34, pięć testów NUnit przygotowanych do odbioru D107.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-2305 | Budżety 77/77, raport i logi w artifacts/codex-g47-b2305-s25 oraz kopii centralnej. Unity UNVERIFIED D107.
Dalej (lider, odbiór fali po zajęciu slotu): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
B-2506 — model QuarryScale, jedna para odczytów, 5 stanów.
Następnie: dotnet new console -o artifacts/codex-g49-b2506-s25/proba --no-restore
B-2506 — 14/14 prób .NET, równoważny NUnit przygotowany, Unity UNVERIFIED.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-2506 — pytest 77/77, raport i logi w artifacts/codex-g49-b2506-s25/WYNIKI.md.
Lider po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
B-2511 — model QuarryIntake, grupowanie dostaw i kontrola pojemności. BACKLOG-S44 niedostępny.
Następnie: Get-Content game/Assets/_Project/Gameplay/QuarryIntake.cs
B-2511 — 6 testów NUnit EditMode, wykonanie odłożone zgodnie z D107.
Następnie: Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/QuarryIntake.cs (New-Item -ItemType Directory artifacts/codex-g49-b2511-s25/proba -Force)
B-2511 — .NET SDK 10.0.404, 26/26 asercji, 55 kg wolne.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-2511 — 77/77 pytest, raport i próba w artifacts/codex-g49-b2511-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po zajęciu slotu przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-2805 — model NurseryRack w mm, pełna suma i pierwszy poziom od 1. BACKLOG-S47 niedostępny w docs.
Następnie przygotować próby offline i NUnit. Komenda startowa: dotnet new console -o artifacts/codex-g52-b2805-s25/proba --no-restore
B-2805 — 15/15 prób .NET, granica 570 mm, 15 równoważnych testów NUnit do odbioru.
Następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-2805 — GIS 77/77, raport i logi w artifacts/codex-g52-b2805-s25/WYNIKI.md. Unity UNVERIFIED (D107).
Lider po zajęciu slotu przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-2902 | Model ExhibitPairs grupuje po dwóch ID ordinal i zachowuje werdykt CargoFit. Brak BACKLOG-S48 w drzewie.
Następny krok: Copy-Item game/Assets/_Project/Gameplay/ExhibitPairs.cs,game/Assets/_Project/Gameplay/CargoFit.cs artifacts/codex-g53-b2902-s25/proba

B-2902 | Dodano 4 testy NUnit i próbę SDK na kopiach poza Assets. Kod wyjścia dotnet: 0.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-2902 | 44 asercje .NET i 77 testów GIS PASS. Raport i logi w artifacts/codex-g53-b2902-s25. Unity UNVERIFIED (D107).
Następny krok lidera po zajęciu slotu zbiorczego: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

263 ADR 0649 | dd73eef5e3, CheckOnly 14 OK, baza 77 testów OK. Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-076-127 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -DetachDerived
263 staging 14 OK, lokalne katalogi. Dalej: C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/build_region.py --region podlaskie-076-127 --offline-index
263 build_region OK 60/55, 257 budynków. Dalej: Get-Content Data/Regions/podlaskie-076-127/roads.graph.json
263 PBF urwany na n1855114242, QA i końce DK65. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-076-127-s25
263 check-route oba kierunki w route.log i reverse.log. Dalej w slocie: C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region podlaskie-076-127 --context --refresh-restrictions
263 world/export OK 912 pkt. Dalej: C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/qa/seams.py --tiles podlaskie-076-127,podlaskie-076-126 --json C:\Users\matma\Documents\Claude\kamion/artifacts/tile-podlaskie-076-127-s25/S.json --md C:\Users\matma\Documents\Claude\kamion/artifacts/tile-podlaskie-076-127-s25/S.md
263 QA GIS 0 FAIL na szwach, 75 passed 2 skipped. DK65 urwana przed N, decyzja lidera. Dalej po dostarczeniu szerszego PBF i aktualizacji pinów: C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/build_region.py --region podlaskie-076-127 --offline-index

B-3002 · Model z bramką CargoFit i iteracyjnym szukaniem ścieżek powiększających.
Dalej przygotowanie próby i NUnit. Komenda przygotowania katalogu: New-Item -ItemType Directory -Force artifacts/codex-g54-b3002-s25/proba
B-3002 · 5 testów NUnit do odbioru. Próba .NET PASS, 512 grafów (247 pełnych, 265 bez rozwiązania).
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-3002 · GIS 77 passed. Raport i logi w artifacts/codex-g54-b3002-s25. Unity UNVERIFIED, B3002Tests do odbioru fali.
Powtórzenie offline: dotnet run --project artifacts/codex-g54-b3002-s25/proba

## ADR 0684 / podlaskie-068-093
Rejestr 298 obecny. CheckOnly exit 1, brak cache prep5 i 10 rastrów (382838188 B). SHA 7/17 OK. Nie odpięto derived. Następnie:
    & 'C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd' 'C:\Users\matma\Documents\Claude\kamion/artifacts/tile-podlaskie-068-093-s25/szwy.py'

ADR 0684: DK63 S ↔ W, 1045,386 m w PBF. Przejazd kolejowy przy W. Następnie:
    & 'C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

ADR 0684: cztery zestawy GIS, 77 passed w 130,66 s, exit 0. Następnie:
    & 'C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd' 'C:\Users\matma\Documents\Claude\kamion/artifacts/tile-podlaskie-068-093-s25/bdot.py'

ADR 0684: BDOT10k 321 centroidów, 327 obrysów. Oczekuje na cache prep5 od lidera. Następnie:
    pwsh scripts/stage-podlasie.ps1 -Region podlaskie-068-093 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -CheckOnly

## Podlasie, partia 02
Jedno uruchomienie dispatch.py 2 zakończone kodem 0. queue.txt 44 → 75 (30 kafli i kontynuacja 03), later-tiles.txt 241 → 211. W blocked.txt jest 12 blokad.
Następny krok dla lidera to podgląd partii poleceniem `Get-Content "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep5-s25\batch-02.txt"`.

B-3105 · Model z walidacją i wyborem rampy po CargoFit. D107, bez Unity.
Następnie: Get-Content game/Assets/_Project/Gameplay/IceCreamDockSlot.cs

B-3105 · 5 metod NUnit do odbioru, 26/26 asercji offline. Unity UNVERIFIED.
Następnie: dotnet run --project artifacts/codex-g55-b3105-s25/proba

B-3105 · 77/77 GIS, raport i logi gotowe. Lider: odbiór EditMode wg D107.
Następnie: Get-Content artifacts/codex-g55-b3105-s25/WYNIKI.md

<<<<<<< HEAD
B-3108 — Model scala otwarcia po CargoFit. Następnie `dotnet new console -o artifacts/codex-g55-b3108-s25/proba --no-restore`.
B-3108 — 20/20 asercji .NET, trzy testy EditMode do odbioru. Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
B-3108 — GIS 77/77, raport i logi w artifacts/codex-g55-b3108-s25. Unity UNVERIFIED (D107). Lider przed odbiorem EditMode B3108Tests: `dotnet run --project artifacts/codex-g55-b3108-s25/proba`.

B-3203 | Model StageTourCrates po lekturze zasad i D102-D107. Limity na grupę, całe kg, kontrola sumy.
Następny krok po dodaniu prób: dotnet run --project artifacts/codex-g56-b3203-s25/proba
B-3203 | 28/28 asercji offline, 5 testów NUnit do odbioru.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-3203 | GIS 77/77, raport artifacts/codex-g56-b3203-s25/WYNIKI.md. Unity UNVERIFIED do zbiorczego EditMode g54–56 (B3203Tests).
Lider może powtórzyć próbę: dotnet run --project artifacts/codex-g56-b3203-s25/proba

B-3307 · 63311626a1 — brak modelu i testów. Sprawdzono S52, D102–107, CargoFit oraz SDK 10.0.404.
Dalej po dodaniu modelu i metadanych: git diff --cached --check
B-3307 · Model rozróżnia pominięcie kontroli, błędny plan lub skan, wstrzymanie i wydanie. Cztery listy różnic ordinal.
Dalej: dotnet new console --no-restore -o C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g57-b3307-s25/proba
B-3307 · Dodano 8 przypadków NUnit EditMode i drugie unikalne GUID. Utworzono projekt próby poza repo.
Dalej: Copy-Item game/Assets/_Project/Gameplay/{CargoFit,LibrarySealScan}.cs C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g57-b3307-s25/proba (bash: cp)
B-3307 · .NET 30/30, zamiana plomb 2 niezgodności, budżety 77/77. Raport artifacts/codex-g57-b3307-s25/WYNIKI.md. Unity UNVERIFIED do odbioru fali.
Odtworzenie próby z kopiowaniem źródeł: pwsh -File C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g57-b3307-s25/check.ps1

## codex-game-triage58-s25 · S53
Zarezerwowano B-3401–3415 i opisano 15 modeli dla baz drogowych. CargoFit obecny na 8dcffbf5ac.
Następny krok: git grep -n LooseBulk -- game/Assets/_Project/Gameplay/CargoFit.cs

G58 · 15 kart, 60 unikalnych ścieżek, brak kolizji nazw w 1023 dokumentach i kodzie HEAD/main.
Następny krok: Get-Content artifacts/codex-game-triage58-s25/jobs.txt

G58 · 15/15 task.md zgodnych z kartami, odczyt kolejki potwierdził 15 wpisów. Realizacja UNVERIFIED.
Następny krok lidera: Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-game-triage58-s25/WYNIKI.md -Encoding utf8
tile-podlaskie-089-149-s25 – wpis 354 potwierdzony, brak cache prep5, CheckOnly exit 1. SHA OSM OK. Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-089-149-s25 – 77 testów OK, 137,49 s. Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' 'C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-089-149-s25/audit.py'
tile-podlaskie-089-149-s25 – ADR 0740, pomiar OSM S–N i S–E. Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-089-149 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly
tile-podlaskie-099-144-s25 — coverage 366, CheckOnly exit 1, brak cache prep5. Dalej & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-099-144-s25 — 77 testów OK w 115,30 s. Dalej & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B artifacts/tile-podlaskie-099-144-s25/audit.py
tile-podlaskie-099-144-s25 — ADR 0752, DK16 S–E, hgv=delivery, decyzja kontekstowa oczekuje. Dalej pwsh scripts/stage-podlasie.ps1 -Region podlaskie-099-144 -CacheRoot 'C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -CheckOnly

B-3402 | c7adb10cc0: brak modelu i testów. Sprawdzono D102–107, S53 i CargoFit. SDK 10.0.404.
Dalej: dotnet new console -o artifacts/codex-g58-b3402-s25/proba --no-restore

B-3402 | GritCoverage + meta. Kopia z CargoFit w SDK Release: 0 błędów, 0 ostrzeżeń.
Dalej: dotnet run --project artifacts/codex-g58-b3402-s25/proba -c Release

B-3402 | 19 przypadków, 78 asercji offline PASS. NUnit przygotowany, Unity UNVERIFIED. Oba GUID unikalne.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-3402 | 77/77 GIS PASS, kopie SHA256 zgodne, WYNIKI.md i logi w artifacts/codex-g58-b3402-s25. Unity UNVERIFIED.
Dalej dla lidera po integracji fali w slocie heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-3509 | Model pomiaru i kontrola nakładania. Dalej po dodaniu prób: dotnet run --project artifacts/codex-g59-b3509-s25/proba
B-3509 | 7 przypadków EditMode, 31/31 asercji offline PASS. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-3509 | GIS 77/77 PASS, kopie SHA256 zgodne, artifacts/codex-g59-b3509-s25/WYNIKI.md. Unity UNVERIFIED. Lider po zajęciu slotu heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

### tile-podlaskie-072-100-s25 — ADR 0787
Karta 401 w coverage.csv. Brak cache prep5, E: poniżej progu 40 GiB, derived nadal współdzielony. Kolejno: Import-Csv C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-100-s25\inputs.csv | Where-Object exists -eq True | ForEach-Object { Get-FileHash $_.local_path }
ADR 0787 — SHA OSM i 3 archiwów zgodne. DK64 W ↔ N przez most. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
ADR 0787 — 77 testów OK, BDOT 226 centroidów, 232 obrysy. Brak cache prep5. Raport artifacts/tile-podlaskie-072-100-s25/WYNIKI.md. Dalej po przywróceniu cache: Set-Location E:\kamion-wt\tile-podlaskie-072-100-s25; pwsh scripts/stage-podlasie.ps1 -Region podlaskie-072-100 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

## 0812 podlaskie-071-083 — kontrola wejść
Karta 426 obecna, brak cache prep5 (CheckOnly exit 1), derived nadal współdzielony. Dalej: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Testy GIS 77/77. Dalej: cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-071-083-s25/audit.py
ADR 0812. Audyt OSM zakończony, brak 11 wejść. Po przywróceniu prep5: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-071-083 -CacheRoot 'C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -CheckOnly

## codex-game-triage61-s25 · S56
Zarezerwowano B-3701–3715 i opisano modele pralni. Dalej sprawdź komplet pozycji poleceniem rg '^## B-' docs/owner/BACKLOG-S56.md.
Przygotowano karty i task.md. Dalej sprawdź ścieżki przed zleceniem — Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-game-triage61-s25/sciezki.txt' | Group-Object | Where-Object Count -gt 1
Zlecono 15 kart, potwierdzono pojedyncze wpisy i 60 rozłącznych ścieżek. Lider po wykonaniu sprawdzi wyniki — Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts/codex-g61-b37*-s25/cli.status'
Usunięto pusty wiersz na końcu S56. Kontrola — git diff --check a7e8a8be90 HEAD

B-3711: model dwuprzebiegowy, CargoFit, sumy long i kontrola manifestu.
Dalej po dodaniu prób: dotnet run --project C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g61-b3711-s25/proba

B-3711: 7 przypadków Game.Tests.B3711Tests, 34/34 asercje offline. Unity UNVERIFIED.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-3711: 77/77 GIS, oba GUID unikalne. Raport w C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g61-b3711-s25/WYNIKI.md.
Dalej dla lidera po integracji: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
=======
B-3112 Model gotowy. NoSolution podaje postoj i powod przerwania ciaglosci.
Nastepny krok: dotnet new console -o artifacts/codex-g55-b3112-s25/proba --no-restore

B-3112 Dodano 15 testów NUnit. Próba .NET 15/15, 60 asercji.
Następny krok: Get-Content artifacts/codex-g55-b3112-s25/run.log

B-3112 Budżety 77/77. Raport lokalny gotowy. Unity UNVERIFIED do odbioru D107.
Następny krok lidera: Get-Content artifacts/codex-g55-b3112-s25/WYNIKI.md -Encoding UTF8
>>>>>>> codex-g55-b3112-s25

## B-3806
Model rozładunku z bramką CargoFit, rzędy od zera, porządek ordinal. Cele definiuje początkowy ładunek.
Następny krok — dotnet new console -o artifacts/codex-g62-b3806-s25/proba --no-restore
Dodano 7 przypadków Game.Tests.B3806Tests i kopie modelu oraz CargoFit do próby SDK.
Następny krok — dotnet run --project artifacts/codex-g62-b3806-s25/proba
.NET 35/35 asercji, 0 błędów i ostrzeżeń. Budżety 77/77. Unity UNVERIFIED do zbiorczego EditMode D107.
Następny krok lidera — Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g62-b3806-s25/WYNIKI.md -Encoding utf8

## B-3902 · codex-g63-b3902-s25
Przeczytano zasady, D102–107 i S58. CargoFit rozróżnia brak deklaracji i pusty zestaw.
Następny krok po dodaniu modelu: `git diff --cached --check`.
Model liczy pełne worki w Int64, brak odmiany oznacza zapas 0. Dodano 1 GUID.
Następny krok: Copy-Item game/Assets/_Project/Gameplay/PotatoSeedOrder.cs artifacts/codex-g63-b3902-s25/proba
NUnit Game.Tests.B3902Tests, 12 przypadków. Drugi GUID.
Następny krok: dotnet run --project artifacts/codex-g63-b3902-s25/proba
Offline 35/35, kompilacja bez ostrzeżeń.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
GIS 77/77. Raport artifacts/codex-g63-b3902-s25/WYNIKI.md. Unity UNVERIFIED do zbiorczego XML.
Następny krok lidera po odbiorze: Select-String -Path artifacts/tests/*.xml -Pattern 'Game.Tests.B3902Tests'
B-3701 · Model LinenRoomSets, unikalny stan według rodzaju, kontrola iloczynu i bramka CargoFit.
Następny krok: Get-Content game/Assets/_Project/Gameplay/LinenRoomSets.cs
B-3701 · 8 przypadków NUnit EditMode. Unity UNVERIFIED.
Następny krok: dotnet new console -o C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g61-b3701-s25\proba --no-restore
B-3701 · .NET 39/39, 5 ostrzeżeń CS8625, GIS 77/77. Raport artifacts/codex-g61-b3701-s25/WYNIKI.md. Unity UNVERIFIED.
Następny krok lidera po odbiorze: Select-String -Path artifacts/tests/*.xml -Pattern "Game.Tests.B3701Tests"

Podlasie 08 — queue.txt 21 → 52 (30 kafli i kontynuacja 09), later-tiles.txt 61 → 31. Zweryfikowano batch-08.txt.
Następny krok lidera — Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep5-s25\blocked.txt'

tile-podlaskie-091-154-s25 — karta 514, ADR 0900. CheckOnly exit 1, brak katalogu prep5. Bez odpinania junctionów.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/tile-podlaskie-091-154-s25/osm.py
OSM 261108 SHA zgodne. DW662 2419,18 m, S61 3829,05 m. Szew S 2018/2025 do pomiaru.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
ADR 0900 proponowany. 77 passed w 94,66 s. Raport artifacts/tile-podlaskie-091-154-s25/WYNIKI.md. Lider przywraca cache prep5.
Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-091-154 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

## codex-podlasie-auto-kafle-09-s25
Partia 9 zapisana raz. Kolejka 30 → 61 (30 kafli i kontynuacja), pozostał tile-podlaskie-061-114-s25.
Następny krok lidera — kontrola listy: Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\later-tiles.txt'

## tile-podlaskie-094-158-s25 — kontrola wejść
Karta 522 i baza 182c8836bd potwierdzone. CheckOnly=1, brak cache prep5, wspólny derived pozostawiony bez zapisu. SHA OSM zgodne.
Dalej — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## tile-podlaskie-094-158-s25 — budżety
77 passed in 101.98s, log artifacts/tile-podlaskie-094-158-s25/tests.log. Testy bazowe bez wygenerowanego kafla.
Dalej — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/tile-podlaskie-094-158-s25/osm.py

## tile-podlaskie-094-158-s25 — ADR 0908 i OSM
24 przecięcia, 8 połączeń kierunkowych S61, bez włączeń lokalnych. Brak 14 wejść GUGiK. Raport w artifacts/tile-podlaskie-094-158-s25/WYNIKI.md.
Po przywróceniu cache — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-094-158 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

## Podlasie – partia 10
Dopisano tile-podlaskie-061-114-s25 raz. Kolejka 40 → 41, pozostało 0 gotowych, 12 blokad.
Następny krok lidera — Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep5-s25\blocked.txt'

tile-podlaskie-057-111-s25 • 554/0940 w coverage, CheckOnly exit 1, brak cache prep5. Derived nadal junction, brak zapisu. Następnie — & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' 'artifacts/tile-podlaskie-057-111-s25/audit.py'
tile-podlaskie-057-111-s25 • DW647 E–S 345,327 m oraz S–W 56,792 m. Dowód artifacts/tile-podlaskie-057-111-s25/osm.log.
Dalej — & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-057-111-s25 • 77 passed in 79.75s, exit 0. Dalej — Get-Content artifacts/tile-podlaskie-057-111-s25/inputs.csv
tile-podlaskie-057-111-s25 • ADR 0940 proponowany, odbiór oczekuje. Raport artifacts/tile-podlaskie-057-111-s25/WYNIKI.md.
Po przywróceniu prep5 — pwsh scripts/stage-podlasie.ps1 -Region podlaskie-057-111 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

tile-podlaskie-105-153-s25 — CheckOnly 1, brak cache prep5, zgodny SHA OSM
Następnie: & C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

tile-podlaskie-105-153-s25 — 77 testów GIS OK w 113,24 s
Następnie: & C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-105-153-s25\seams.py

tile-podlaskie-105-153-s25 — ADR 0892, 17 przecięć, DK16 hgv=no w obu kierunkach
Następnie: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-105-153 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly

G64 · Zarezerwowano B-4001–4015 i opisano 15 niezależnych kart S59. CargoFit jest na d17d11918e.
Następny krok: rg '^## B-' docs/owner/BACKLOG-S59.md

G64 · 15 kart w kolejce, 60 rozłącznych ścieżek, GIS 77 passed. Dowody w artifacts/codex-game-triage64-s25/WYNIKI.md. Odbiór Unity D107 pozostaje UNVERIFIED.
Następny krok lidera: git diff main...codex-game-triage64-s25 -- docs/owner/BACKLOG-S59.md STATUS.md

B-4202 codex-g66-b4202-s25 · Model wyboru beczek i walidacja CargoFit.
Następny krok: Copy-Item game/Assets/_Project/Gameplay/ApiaryDrumLoad.cs,game/Assets/_Project/Gameplay/CargoFit.cs C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g66-b4202-s25\proba

B-4202 codex-g66-b4202-s25 · 6 przypadków NUnit do odbioru D107.
Następny krok: dotnet new console -o C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g66-b4202-s25\proba --no-restore

B-4202 codex-g66-b4202-s25 · .NET 4028/4028, GIS 77/77. Unity UNVERIFIED do zbiorczego XML D107.
Następny krok lidera: Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g66-b4202-s25\WYNIKI.md'

B-4001 codex-g64-b4001-s25 · Model zamknięcia nakładu, walidacja historii i CargoFit. Baza 80a037bf bez modelu i testów.
Następny krok · Get-Content game/Assets/_Project/Gameplay/NewsprintCutoff.cs

B-4001 · Game.Tests.B4001Tests, 14 przypadków EditMode. Kopie do odbioru offline.
Następny krok · dotnet --version

B-4001 · .NET SDK 10.0.404, kompilacja bez ostrzeżeń i błędów, 28/28 asercji offline.
Następny krok · cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-4001 · GIS 77/77. Unity UNVERIFIED do zbiorczego odbioru D107, w XML sprawdzić 14 przypadków Game.Tests.B4001Tests.
Następny krok lidera · Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g64-b4001-s25\WYNIKI.md'

B-4101 · Model HoneyCollection, bramka CargoFit, nadmiar osobno dla każdej pasieki.
Następny krok · Copy-Item game/Assets/_Project/Gameplay/HoneyCollection.cs,game/Assets/_Project/Gameplay/CargoFit.cs 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g65-b4101-s25/proba'
B-4101 · Dodano 15 przypadków NUnit Game.Tests.B4101Tests.
Następny krok · dotnet new console -o 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g65-b4101-s25/proba' --no-restore
B-4101 · .NET 10.0.404, 0 błędów i ostrzeżeń, 28/28 asercji offline.
Następny krok · cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-4101 · GIS 77/77, GUID unikalne, Unity UNVERIFIED do odbioru D107 (15 przypadków Game.Tests.B4101Tests).
Następny krok lidera · Get-Content 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g65-b4101-s25/WYNIKI.md'

B-4412 · Model CeramicResupply, walidacja i wybór po czasie, mm i ID. BACKLOG-S63 nieobecny.
Następny krok · Get-Content game/Assets/_Project/Gameplay/CeramicResupply.cs
B-4412 · Dodano 8 przypadków Game.Tests.B4412Tests.
Następny krok · dotnet run --project artifacts/codex-g68-b4412-s25/proba
B-4412 · Offline 8/8, 62 asercje, GIS 77/77. Unity UNVERIFIED do zbiorczego XML D107.
Następny krok lidera · Get-Content C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g68-b4412-s25/WYNIKI.md

## B-4601 codex-g70-b4601-s25
Model porównania i bramka CargoFit, kompilacja kopii .NET 10.
Następny krok: Get-Content game/Assets/_Project/Gameplay/WindowRackManifest.cs (przegląd przed NUnit).

B-4601: 6 przypadków NUnit, kompilacja kopii z NUnit 3.14 bez ostrzeżeń i błędów.
Następny krok: dotnet build artifacts/codex-g70-b4601-s25/proba (następnie konsola offline).

B-4601 offline 30/30 asercji, budżety 77/77. Unity UNVERIFIED do XML fali. Raport i logi gotowe.
Następny krok: Get-Content artifacts/codex-g70-b4601-s25/WYNIKI.md

B-4613 model WindowRackNesting, grupy ordinal, CargoFit i checked. Baza 7e452c4 bez modelu i testów.
Następny krok: Get-Content game/Assets/_Project/Gameplay/WindowRackNesting.cs

B-4613 dodano Game.Tests.EditMode.B4613Tests i kopie offline.
Następny krok: dotnet test C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g70-b4613-s25/proba --logger trx

B-4613 offline 14/14 przypadków, 58 asercji, budżety 77/77. Unity UNVERIFIED do XML fali D107.
Następny krok: Get-Content C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g70-b4613-s25/WYNIKI.md

B-4712: Replay, walidacja definicji, zwroty przed wydaniami, oryginalne indeksy.
Dalej: Get-ChildItem "$HOME/.nuget/packages" -Filter "*nunit*"

B-4712: NUnit, 9 przypadków. Dalej:
dotnet test C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g71-b4712-s25/proba/proba.csproj

B-4712: offline 9/9, 27 asercji, GIS 77/77. artifacts/codex-g71-b4712-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po zbiorczym EditMode: Select-String -Path artifacts/tests/*.xml -Pattern "Game.Tests.EditMode.B4712Tests"

B-4901 Model, CargoFit, sumowanie i opcjonalny stan paczek. Baza 304a594e bez modelu i testów.
Dalej: Get-Content game/Assets/_Project/Gameplay/ParquetRooms.cs

B-4901 Dodano 10 przypadków NUnit EditMode. Unity UNVERIFIED.
Dalej: dotnet test C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g73-b4901-s25/proba/proba.csproj

B-4901 Offline 10/10, 71 asercji, GIS 77/77. Raport artifacts/codex-g73-b4901-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po odbiorze fali 73: Select-String -Path artifacts/tests/*.xml -Pattern 'Game.Tests.EditMode.B4901Tests'

tile-podlaskie-097-072-s25 — karta 403, ADR 0789. CheckOnly exit 1, brak cache prep5, derived nadal junction. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-097-072-s25 — 77 testów OK, 119,94 s. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-072-s25/audit.py
tile-podlaskie-097-072-s25 — zgodne XY DK19 na E i S, brama na 210042889. Po przywróceniu cache przez lidera: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-097-072 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly
tile-podlaskie-117-079-s25 — ADR 0957, stage -CheckOnly odrzucony. Korekta diagnozy: 4 arkusze, brakuje 1 próbki NMT z buforem. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-117-079-s25 — OSM SHA zgodne, wariant W–W przez 1900545130 i 1852166371, bez potwierdzenia manewru. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-117-079-s25 — 77/77 w 112,43 s. Dalej: Get-Content 'C:\Users\matma\Documents\Claude\kamion/artifacts/tile-podlaskie-117-079-s25/west.csv'
tile-podlaskie-117-079-s25 — 8/8 XY W zgodnych z ways.csv 116-079. ADR 0957, brak zatwierdzonego pokrycia. Po uzupełnieniu przez lidera: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-117-079 -CheckOnly
tile-podlaskie-090-150-s25 — 18.12 ponowny CheckOnly odrzucony, brak coverage. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
tile-podlaskie-090-150-s25 — 77 passed w 125,15 s na bazie repozytorium. Dalej: Get-Content Data/SourceManifests/wave-offline-nmt-podlaskie-090-150.json
tile-podlaskie-090-150-s25 — 2/2 osi N zgodne z kartą 86, obie trasy geometryczne DW662, SHA 1/12. Po uzupełnieniu NMT i zatwierdzeniu przez lidera: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-090-150 -CheckOnly

## tile-podlaskie-071-083-s25 — preflight
182c8836bd obecny, karta 426, powiaty 1416 i 2014. CheckOnly exit 1, brak cache prep5. Derived nadal wspólny, bez zapisu.
Dalej: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-071-083 -CacheRoot 'C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -CheckOnly

## tile-podlaskie-071-083-s25 — OSM
4/15 SHA zgodne w raw, 11 braków. Dwa dojazdy wracają przez kartę 424, NMT 2022/2025. ADR 0812.
Dalej: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## tile-podlaskie-071-083-s25 — testy i raport
77 passed, 95,24 s. Blokada prep5, potrzebne przywrócenie cache przez lidera. Wyniki w artifacts/tile-podlaskie-071-083-s25/WYNIKI.md.
Dalej po przywróceniu: pwsh scripts/stage-podlasie.ps1 -Region podlaskie-071-083 -CacheRoot 'C:/Users/matma/Documents/Claude/kamion/.claude/worktrees/codex-podlasie-prep5-s25/artifacts/codex-podlasie-prep5-s25/cache' -CheckOnly
Fala 74 · Zarezerwowano B-5001–5015, propozycja S69. Następnie sprawdź nazwy przed wygenerowaniem kart przez rg -n "Rink|B50[01][0-9]Tests" game/Assets/_Project -g "*.cs"
Fala 74 · 15 kart i task.md zweryfikowanych, 60 rozłącznych ścieżek. Po wysłaniu sprawdź kolejkę przez Select-String codex-g74- ../../..//artifacts/lead-s25/queue.txt
Fala 74 · 15 zleceń w kolejce, raport i manifest w artifacts/codex-game-triage74-s25. Lider po integracji sprawdza komplet plików z katalogu głównego repo przez Get-Content artifacts/codex-game-triage74-s25/sciezki.txt | ForEach-Object { git cat-file -e "HEAD:$_" }

B-5001 · Model RinkDeck, dwie orientacje, CargoFit i kontrola zakresu mm².
Dalej: Get-Content game/Assets/_Project/Gameplay/RinkDeck.cs (przygotowanie prób NUnit).

B-5001 · Game.Tests.EditMode.B5001Tests 17/17 offline, 64 asercje. Unity UNVERIFIED.
Dalej: git ls-files "*test_budget_0221.py" "*test_typology_0238.py" "*test_world_v31.py" "*test_hero_bridge.py"

B-5001 · Budżety 77/77, GUID unikalne, artifacts/codex-g74-b5001-s25/WYNIKI.md. Unity UNVERIFIED.
Dalej (lider, odbiór D107 po zajęciu slotu): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-5107 · Po lekturze zasad i D102–107 dodano FencingForks.Select, 2 kieszenie, kontrola CargoFit i ID.
Dalej: Get-Content game/Assets/_Project/Gameplay/FencingForks.cs | Select-String "Status"

B-5107 · B5107Tests, 16 przypadków NUnit do odbioru XML.
Dalej: dotnet new console -o artifacts/codex-g75-b5107-s25/check --no-restore

B-5107 · .NET 12/12, 0 błędów i ostrzeżeń, budżety 77/77, oba GUID unikalne. Unity UNVERIFIED. Raport artifacts/codex-g75-b5107-s25/WYNIKI.md.
Dalej dla lidera przy odbiorze fali D107 po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-5212 | Sprawdzono D102–107, S71 i CargoFit. Brak modelu i testów na 3108ea6e.
Następnie: git add game/Assets/_Project/Gameplay/ChessLabels.cs game/Assets/_Project/Gameplay/ChessLabels.cs.meta STATUS.md

B-5212 | ChessLabels.Compare liczy trzy listy przedziałów po granicach long.
Następnie: Copy-Item game/Assets/_Project/Gameplay/ChessLabels.cs,game/Assets/_Project/Gameplay/CargoFit.cs artifacts/codex-g76-b5212-s25/proba

B-5212 | Przygotowano 7 przypadków NUnit i kopie modelu oraz CargoFit.
Następnie: dotnet run --project artifacts/codex-g76-b5212-s25/proba

B-5212 | .NET 10 Release 0 błędów i ostrzeżeń, 32/32 asercje, GUID unikalne.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-5212 | GIS 77/77. Raport i próba w artifacts/codex-g76-b5212-s25. Unity UNVERIFIED do zbiorczego XML.
Następnie (lider, odbiór fali): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-5306 | Model LoomCrates, stan po poprawnym prefiksie. Dalej: git diff --check -- game/Assets/_Project/Tests/EditMode/B5306Tests.cs
B-5306 | NUnit, 8 przypadków. Dalej: dotnet run --project C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g77-b5306-s25/proba -c Release
B-5306 | .NET 69/69, GIS 77/77. Raport artifacts/codex-g77-b5306-s25/WYNIKI.md. Unity UNVERIFIED. Dalej (lider po zajęciu slotu): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
B-5701 | LanePinSets, pełne wydania według kolejności torów, niedobór bez pobrania. Dalej: git diff --check -- game/Assets/_Project/Tests/EditMode/B5701Tests.cs
B-5701 | 7 przypadków NUnit. Dalej: dotnet run --project C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g81-b5701-s25/proba -c Release
B-5701 | .NET 43/43, GIS 77/77, artifacts/codex-g81-b5701-s25/WYNIKI.md. Unity UNVERIFIED. Dalej (lider po zajęciu slotu): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64

B-6107 · Model przecięcia dwóch zmian, walidacja i CargoFit. BACKLOG-S80 nieobecny.
Dalej: Get-Content game/Assets/_Project/Gameplay/FossilTourEscort.cs

B-6107 · Dodano NUnit i kopie do próby D107.
Dalej: dotnet test C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g85-b6107-s25/proba/proba.csproj -- NUnit.TestOutputXml=C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g85-b6107-s25/proba

B-6107 · Offline 22/22, 63 asercje, GIS 77/77. Unity UNVERIFIED do odbioru fali.
Dalej dla lidera po odbiorze: Select-String -Path artifacts/tests/*.xml -Pattern 'Game.Tests.EditMode.B6107Tests'

B-5801 · Model SeedlingOrder, 3 klucze sumowania, wspólny zapas gatunku i pochodzenia.
Dalej: Copy-Item game/Assets/_Project/Gameplay/*Order.cs artifacts/codex-g82-b5801-s25/proba

B-5801 · Przygotowano 14 przypadków NUnit i kopie do próby SDK.
Dalej: dotnet run --project artifacts/codex-g82-b5801-s25/proba

B-5801 · SDK 14/14, 45 asercji, GIS 77/77. Raport artifacts/codex-g82-b5801-s25/WYNIKI.md. Unity UNVERIFIED.
Dalej po zbiorczym EditMode: Select-String -Path artifacts/tests/*.xml -SimpleMatch 'Game.Tests.EditMode.B5801Tests'
B-5813 · Model z walidacją i wspólnym limitem, brak planu przy odmowie CargoFit.
Dalej: Copy-Item game/Assets/_Project/Gameplay/SeedlingReplant.cs,game/Assets/_Project/Gameplay/CargoFit.cs C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g82-b5813-s25/proba
B-5813 · 15 przypadków NUnit przygotowanych do odbioru D107. Kopie w proba.
Dalej: dotnet run --project C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g82-b5813-s25/proba
B-5813 · SDK 41/41 asercji, GIS 77/77. Raport artifacts/codex-g82-b5813-s25/WYNIKI.md. Unity UNVERIFIED, 15 przypadków.
Dalej po zbiorczym EditMode: Select-String -Path artifacts/tests/*.xml -SimpleMatch 'Game.Tests.EditMode.B5813Tests'
B-5905 · 34fe6afc2d zawiera już model i 9 przypadków. Próba bazowa 60/60. Jawna kontrola pustej palety, dwa nowe GUID bez kolizji.
Dalej: Get-Content game/Assets/_Project/Tests/EditMode/B5905Tests.cs
B-5905 · 14 przypadków NUnit skompilowanych, próba .NET 97/97.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
B-5905 · GIS 77/77, raport artifacts/codex-g83-b5905-s25/WYNIKI.md. Unity UNVERIFIED.
Dalej po zbiorczym EditMode: Select-String -Path artifacts/tests/*.xml -SimpleMatch 'Game.Tests.EditMode.B5905Tests'
B-6902 · Model FIFO z tarą i CargoFit. Dalej: Copy-Item game/Assets/_Project/Gameplay/{CargoFit,FlaxOilPickup}.cs proba/ (bash w katalogu roboczym z podstawioną ścieżką proba).
B-6902 · 20 przypadków NUnit. Dalej po przygotowaniu próby: dotnet run --project C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g93-b6902-s25/proba -c Release
B-6902 · Offline 91/91, GIS 77/77, C:/Users/matma/Documents/Claude/kamion/artifacts/codex-g93-b6902-s25/WYNIKI.md. Unity UNVERIFIED. Po odbiorze fali: Select-String -Path artifacts/tests/*.xml -SimpleMatch 'Game.Tests.EditMode.B6902Tests'

B-7101 — model wyboru wypału, walidacja i bramka CargoFit. BACKLOG-S90 brak na gałęzi.
Następnie: Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/KilnTileShade.cs C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g95-b7101-s25\proba

B-7101 — 6 przypadków NUnit EditMode, kopie źródeł do próby offline.
Następnie: dotnet run --project C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g95-b7101-s25\proba

B-7101 — .NET SDK 10.0.404, 33/33 asercje offline, kompilacja bez ostrzeżeń.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

B-7101 — GIS 77/77, raport C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g95-b7101-s25/WYNIKI.md. Unity UNVERIFIED (D107).
Następnie po zbiorczym odbiorze: Select-String -Path <plik-XML> -Pattern 'Game.Tests.EditMode.B7101Tests'

B-7601 — model PuzzleDepotSheets i bramka CargoFit. W bazie brak modelu i testów.
Następnie przygotować NUnit i sprawdzić pliki poleceniem git diff --cached --check.

B-7601 — przygotowano 7 przypadków NUnit EditMode, oba pliki meta.
Następnie na kopii SDK dotnet run --project artifacts/codex-g100-b7601-s25/Offline.csproj.

B-7601 — offline 33/33 asercje, GIS 77/77. Raport artifacts/codex-g100-b7601-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po integracji fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 (sprawdzić Game.Tests.EditMode.B7601Tests w XML).

B-7802 — sprawdzono D102–D107, S97 i CargoFit. Na aea1997 brak modelu i testów B-7802.
Następny krok: New-Item game/Assets/_Project/Gameplay/MiniGolfJoints.cs -ItemType File

B-7802 — model z walidacją i bilansem ordinal, dwa GUID. Brak reguły przerywa obliczenie bez częściowego wyniku.
Następny krok: New-Item game/Assets/_Project/Tests/EditMode/B7802Tests.cs -ItemType File

B-7802 — przygotowano 6 przypadków NUnit EditMode, w tym powtórzenie i sprawdzenie danych wejściowych.
Następny krok: Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/MiniGolfJoints.cs,game/Assets/_Project/Tests/EditMode/B7802Tests.cs C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g102-b7802-s25/proba

B-7802 — .NET Release 42/42 asercje, GIS 77/77, GUID unikalne. Raport artifacts/codex-g102-b7802-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po integracji fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 (6 przypadków Game.Tests.EditMode.B7802Tests w XML).
B-8115: odczytano zasady, D102–107 i CargoFit. Brak BACKLOG-S100 i modelu. SDK 10.0.404.
Dalej: Get-Content game/Assets/_Project/Gameplay/CargoFit.cs.meta
B-8115: model rozliczeń, próg D102, walidacja historii. Kopie 2 plików w proba.
Dalej: dotnet run --project artifacts/codex-g105-b8115-s25/proba -c Release
B-8115: dodano 6 przypadków NUnit. Build modelu 0 błędów, 0 ostrzeżeń.
Dalej: dotnet run --project artifacts/codex-g105-b8115-s25/proba -c Release
B-8115: 6/6 offline, 52 asercje, GIS 77/77. Raport artifacts/codex-g105-b8115-s25/WYNIKI.md. Unity UNVERIFIED.
Lider po integracji: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 (Game.Tests.EditMode.B8115Tests, 6 w XML).

B-8405 — model dostępu i walidacja całego manifestu. Dalej: Get-Content game/Assets/_Project/Gameplay/MicrofilmStackAccess.cs (przygotowanie prób NUnit).
B-8405 — przygotowano 8 przypadków NUnit. Dalej: dotnet run --project artifacts/codex-g108-b8405-s25/proba
B-8405 — .NET 26/26, GIS 77/77, raport artifacts/codex-g108-b8405-s25/WYNIKI.md. Unity UNVERIFIED. Dalej lider po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode (sprawdzić 8 przypadków w XML).

## tile-podlaskie-092-156-r3-s25 — SHA 13 wejść OK, GRID1 1, braki 0
Następnie `pwsh scripts/stage-podlasie.ps1 -Region podlaskie-092-156 -CacheRoot F:\kamion-archiwum\cache-prep\podlaskie-092-156 -DetachDerived`

## tile-podlaskie-092-156-r3-s25 — Prywatny staging 13 plików w zarejestrowanym celu junction D
Następnie `& 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' tools/worldgen/build_region.py --region podlaskie-092-156 --offline-index`

## tile-podlaskie-092-156-r3-s25 — Offline 81 węzłów 79 krawędzi 67 budynków Z 202.98 m
Następnie `Get-Content Data/Regions/podlaskie-092-156/roads.graph.json`

## tile-podlaskie-092-156-r3-s25 — S61 S–E od karty 517 i 10 punktów QA
Następnie `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-156-r3-s25`

## tile-podlaskie-092-156-r3-s25 — Koniec 5 m od E na 692571985, przy 20 m snap na drogę 1426379092
Następnie `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-156-r3-s25`

## tile-podlaskie-092-156-r3-s25 — Check-route S61 OK
Następnie `& 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' tools/worldgen/roads/build_world.py --region podlaskie-092-156 --context --refresh-restrictions`

## tile-podlaskie-092-156-r3-s25 — Świat context i eksport trasy
Następnie `& 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' tools/worldgen/qa_report.py --region podlaskie-092-156`

## tile-podlaskie-092-156-r3-s25 — 1847 m trasy, testy 75 OK 2 pominięte
Następnie `& 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' tools/worldgen/qa/route_obstacles.py --tiles podlaskie-092-156 --out artifacts/tile-podlaskie-092-156-r3-s25/route_obstacles.json`

## tile-podlaskie-092-156-r3-s25 — DW662 od n3691222730, 0 kolizji i braków. S61 3 kolizje
Następnie `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-156-r3-s25`

## tile-podlaskie-092-156-r3-s25 — Świat context i eksport trasy
Następnie `& 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' tools/worldgen/qa_report.py --region podlaskie-092-156`

## tile-podlaskie-092-156-r3-s25 — QA GIS E 8 dróg bez FAIL, S61 oba kierunki do poprawy, DW662 0 kolizji
Następnie `Get-Content 'C:/Users/matma/Documents/Claude/kamion/artifacts/tile-podlaskie-092-156-r3-s25/WYNIKI.md'`

## tile-podlaskie-092-156-r3-s25 — Archiwum 361 plików SHA OK, usunięto 1390670275 B
Następnie `Get-FileHash 'C:/Users/matma/Documents/Claude/kamion/artifacts/produkty-podlasie/podlaskie-092-156/revisions/7a1dcd03a4a5ac8e4865d5cad2fcbf361e89c9eb/manifest.json'`

## B-8514
Model RailExpoBoxes w dwóch przebiegach, nadmiar na starcie lub po odbiorach.
Następnie: dotnet new console -o artifacts/codex-g109-b8514-s25/proba --no-restore
B-8514 przygotowano 5 metod NUnit EditMode.
Następnie: dotnet run --project artifacts/codex-g109-b8514-s25/proba
B-8514 offline 5/5, 44 asercje, budżety 77/77. Raport artifacts/codex-g109-b8514-s25/WYNIKI.md.
Lider po zbiorczym EditMode: Select-String -Path artifacts/tests/*.xml -Pattern 'Game.Tests.EditMode.B8514Tests'
