# WYNIKI — mistral-testy-offline-s25

Gałąź: `mistral-testy-offline-s25`, worktree `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-testy-offline-s25`, ostatni commit `53ce249111` (3 commity: `f11a5d7456`, `6079452bad`, `53ce249111`). Bez pusha, bez scalania, `ProjectSettings/` i `HANDOVER.md` nietknięte.

## 1. Przyczyna błędów kompilacji na main (poprawka lidera 18:03) — POTWIERDZONA

Na main `dotnet test` nie kompilował się przez **10 nieśledzonych plików w głównym folderze**, nie przez main. Każdy z nich to kopia bajt-do-bajta (blob z `git hash-object` jest w historii) pliku z **niescalonej gałęzi codex-b15x/b19x**; żaden blob nie występuje w drzewie main (sprawdzone też po nazwach metod testowych), żaden nie ma treści spoza historii git. Szczegóły: `untracked-vs-history.tsv`.

| Plik (nieśledzony w głównym tools/) | Z gałęzi | W main? |
|---|---|---|
| controls-runner/RebindTests/{RebindPromptTests.cs, RebindTests.csproj} | codex-b192-s25 | NIE |
| controls-runner/Tests/{InputSystemShim.cs, WheelCalibrationTests.cs} | codex-b190-s25 / codex-b191-s25 | NIE |
| nav-runner/Tests/{CargoCatalogTests, CargoSceneAvailabilityTests, NavOfferPoseTests, NavStreetNameTests, NavTripRepeatedTileTests, TripSelectionTests}.cs | codex-b154/b156/b157/b158/b193/petla-odbior3-s25 | NIE |

- `NavOfferPoseTests.cs` wymaga typu `NavOfferPose`, którego **nie ma w main** (`git grep` puste) — ten plik nie skompiluje się na main nawet po dołączeniu źródeł. `WheelCalibrationTests.cs` wymaga `WheelSettings`/`WheelProfiles`, które są w main, ale nie w `ControlsTests.csproj` — stąd błąd „nie widzi WheelSettings i WheelProfiles” tylko w głównym folderze (tam glob `*.cs` podchwytuje nieśledzone pliki).
- W czystym worktree oba projekty kompilują się od ręki. **Nic nie dodawałem do csproj „z tego powodu”** i niczego nie usuwałem w głównym folderze (zakaz). Jedyne dodane do csproj to 4 pliki gry potrzebne mojemu nowemu testowi ZC-25 (sekcja 3).
- Wniosek: „od którego commita” nie ma sensu — main jest OK; winne są lokalne nieśledzone pliki (zgodnie z `0a3243146b`).

## 2. Wyniki zestawów offline w worktree (prawdziwe dane: junctiony `Data/raw/*`, `Data/Regions`, `game/Assets/_Project/UI/Resources`)

| Zestaw | Przed (czysty worktree) | Po zmianach (fix ZC-25) | Komenda |
|---|---|---|---|
| controls-runner | 21/21 PASS, exit 0 | **25/25 PASS, exit 0** (21 + 4 nowe ZC-25) | `dotnet test tools/controls-runner/Tests/ControlsTests.csproj` |
| nav-runner | 219/219 PASS, exit 0 (6 s, Release) | **219/219 PASS, exit 0** | `dotnet test tools/nav-runner/NavRunner.sln -c Release` |
| GIS budżetowe (kontrola regresji) | — | **77/77 PASS** (183 s) | `wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` |

- **Prawdziwych błędów: 0** — w worktree oba zestawy przechodzą w całości, więc nie było czego wyjaśniać pojedynczo. Raportowane wcześniej **151 FAIL „na kopii bez Data”** to brak danych, nie błędy kodu: testy nav czytają grafy regionów z `game/Assets/_Project/UI/Resources/CabDisplay/Nav/<region>_route.bytes` i dane z `Data/Regions` (repo root przez walk-up z katalogu bin); na kopii bez Data te ścieżki nie istnieją. W tym worktree dane są → 219/219. Sam wynik 151 FAIL nie odtwarzałem (kopia bez Data nie istnieje) — oznaczam **UNVERIFIED**, ale przyczyna jest spójna z tym, że tu jest 0 FAIL.
- Jeden skrypt równoległy: **`scripts/test-offline.ps1`** — `pwsh scripts/test-offline.ps1 -OutDir artifacts/mistral-testy-offline-s25` uruchamia oba `dotnet test` naraz (dwa procesy, `Wait-Process`), pisze logi per zestaw + podsumowanie `offline-tests-<ts>.md`, exit 0 tylko gdy oba zielone. Przebieg końcowy: `offline-tests-20261222-181545.md` → controls 25/25, nav 219/219, WYNIK OK, exit 0.
- Dowody: `controls-runner-test.log`, `nav-runner-test.log`, `controls-runner-20261222-181545.log`, `nav-runner-20261222-181545.log`, `offline-tests-20261222-181545.md`, `gis-budget-tests.log` w `artifacts/mistral-testy-offline-s25/` (worktree + kopia w głównym `C:\Users\matma\Documents\Claude\kamion\artifacts\mistral-testy-offline-s25\`).

## 3. Ustalenie ZC-25 (artifacts/grok-zc-25-s25/USTALENIA.tsv, WheelSettings.cs 25-34) — POTWIERDZONE i naprawione

Potwierdzenie w kodzie: `WheelSettings.Shared` (WheelSettings.cs:33-34) włącza oś wspólną przez `combinedAxis`/wykrycie dwukierunkowego gazu, ale `WheelCalibrationRecord` nie miał pola kalibracji tej osi, a `HidWheelDriverInput.Bind` brało `p.combined.calibration` (w każdym profilu w `wheel_profiles.json` to `-1..1`, środek 0, `control:""`) i przy pustym `combined.control` spadało na oś gazu (`?? m_Throttle`) — stąd gaz przy spoczynku (dla profili z `throttle.rawMin=1` odczyt spoczynku = pełny gaz) i hamulec, który nigdy nie wchodzi na osi 0..1. Wszystkie wysłane profile mają pusty `combined.control`, więc fallback był zawsze aktywny przy „wspólna”.

Naprawa (najmniejsza):
- `WheelSettings.cs`: `WheelCalibrationRecord += hasCombined, combined` (+ Sanitize) oraz czysta metoda `WheelSettings.CombinedCalibration(p, rec, combinedControlPresent, out calibrated)` — zapisana kalibracja wygrywa; zgoda profilu tylko gdy profil ma własny `combined.control`.
- `HidWheelDriverInput.cs`: `Bind` używa `CombinedCalibration`; `Sample` przy skalibrowanej osi wspólnej robi `SplitCombined`, a bez kalibracji — zwykłe znaczenie pedału (`AutoPedal`, spoczynek = pierwszy odczyt, **hamulec 0**), bez wzoru -1..1/środek 0.
- `PcWheel.cs` (`PedalPreview`): ten sam wybór kalibracji; `Capture` zapisuje kalibrację osi wspólnej (spoczynek + oba końce przez `ToSteering`) zarówno gdy `combined` jest zbindowane, jak i przy wykryciu dwukierunkowego gazu (`CaptureCombined`).
- Test: `tools/controls-runner/Tests/WheelCombinedAxisZC25Tests.cs` (4 testy: zapisana kalibracja wygrywa i `SplitCombined` daje 0/0 w spoczynku, fallback na oś gazu nie jest traktowany jako skalibrowany, flaga `calibrated` profilu, Sanitize/SetCalibration rekordu) + 4 pliki gry dołączone do `ControlsTests.csproj`. Wynik: **25/25 PASS**.
- **UNVERIFIED**: kompilacja/edyt-mode w Unity (`WheelLabTests` po zmianie, zachowanie na prawdziwym kole HID) — brak slotu Unity w tym zadaniu offline; `JsonUtility` w shimie offline jest płaski, więc round-trip JSON zagnieżdżonych rekordów testuje tylko suita Unity.

## 4. Zmienione pliki (git diff main...HEAD)

- `game/Assets/_Project/Input/WheelSettings.cs` (+19) — hasCombined/combined, CombinedCalibration.
- `game/Assets/_Project/Input/HidWheelDriverInput.cs` (+24/-…) — Bind/Sample osi wspólnej.
- `game/Assets/_Project/Input/PcWheel.cs` (+41) — PedalPreview: zapis i odczyt kalibracji osi wspólnej.
- `tools/controls-runner/Tests/ControlsTests.csproj` (+4 include: WheelSettings, WheelDeviceProfile, WheelSteeringMap, ForceFeedback) — wyłącznie dla nowego testu offline.
- `tools/controls-runner/Tests/WheelCombinedAxisZC25Tests.cs` (nowy, 4 testy).
- `scripts/test-offline.ps1` (nowy — oba zestawy równolegle).
- `STATUS.md`, `artifacts/mistral-testy-offline-s25/*` (dowody).

## 5. Czego nie zrobiłem

- Nie usuwałem 10 nieśledzonych plików w głównym `tools/` (zakaz) — lider powinien to zrobić przed/po scaleniu (lista w TSV).
- Nie dodawałem źródeł gry do csproj „z powodu” błędów kompilacji na main (poprawka 18:03) — main kompiluje się w czystym checkoucie.
- Nie uruchamiałem Unity (slot heavy) — EditMode/PlayMode i zachowanie na kole HID: **UNVERIFIED**.
- Nie odtwarzałem kopii bez Data (wynik 68/151 z HANDOVER): **UNVERIFIED**, przyczyna wskazana w sekcji 2.
- Nie ruszałem `ProjectSettings/`, `Packages/`, asmdef, `HANDOVER.md`, innych worktree, `Data/raw/derived`, `Data/Regions/*/generated`.

## 6. Następny krok dla lidera

1. `git merge --no-ff mistral-testy-offline-s25` (po usunięciu starych nieśledzonych plików w głównym `tools/controls-runner` i `tools/nav-runner/Tests`).
2. `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <lider>`; `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` (WheelLabTests po fixie ZC-25) — oczekiwane zielone; potem `-Release` slotu.
3. Opcjonalnie: zlecić codex-b155..b193 (testy z nieśledzonych plików) jako osobne zadania — same testy są w historii git na tych gałęziach.
