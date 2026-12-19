# WYNIKI — codex-g111-b8708-s25 · B-8708 · Czas otwarcia drzwi (DairyHaulDoor)

Gałąź: `codex-g111-b8708-s25` (worktree `.claude/worktrees/codex-g111-b8708-s25`). Ostatni commit: `ff7f488ec6` + kolejne WIP (patrz `git log`).
Zakres: S106 / BACKLOG-S106 B-8708, D102–D107 (w szczególności D107: testy offline, Unity zbiorczo).

## Wynik

- Model `Game.Gameplay.DairyHaulDoor` + NUnit EditMode `Game.Tests.EditMode.B8708Tests` — zielone offline.
- Próba offline (.NET SDK 10.0.404, kopie `CargoFit.cs` + `DairyHaulDoor.cs` o identycznym SHA-256 jak w `game/`): **8/8 przypadków PASS, 81/81 asercji**, kompilacja `Release` z `TreatWarningsAsErrors` bez błędów i ostrzeżeń, exit 0. Log: `proba/proba.log`.
- Testy budżetowe GIS: **77/77 passed** (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`, 90,20 s). Log: `gis.log`.
- Unity **UNVERIFIED** — celowo nie uruchamiany (D107, decyzja właściciela 16.12); testy EditMode do zbiorczego odbioru z XML: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.

## Zmienione pliki (4, tylko te z karty + STATUS.md i artefakty)

| Plik | SHA-256 | GUID .meta |
|---|---|---|
| `game/Assets/_Project/Gameplay/DairyHaulDoor.cs` | `c0151d67ad266f4e9505208cf540ee6e290d072dcc34b7f2e6d2827fcfc2eec1` | `58d35e5d76754ef4b0836ed91fd22388` |
| `game/Assets/_Project/Gameplay/DairyHaulDoor.cs.meta` | — | jw. |
| `game/Assets/_Project/Tests/EditMode/B8708Tests.cs` | `6f96f3a5c18ca1581dd05d8a4c65538f43af185328421e9ad8e3f29e10e4cd72` | `fba72195274f46e1b907141ee85c5b42` |
| `game/Assets/_Project/Tests/EditMode/B8708Tests.cs.meta` | — | jw. |

Pełna nazwa klasy testów: `Game.Tests.EditMode.B8708Tests`. Liczba przypadków NUnit: **8** (`[Test]`), asercje: **81** (lustro offline policzyło 81/81; patrz `proba/proba.log`). GUID-y unikalne w całym `game/Assets` (sprawdzone grefem po wszystkich `.meta` przed zapisem). Kopia modelu w próbie ma identyczny SHA-256 jak plik w `game/` (`proba/DairyHaulDoor.cs` = `c0151d67…`, `CargoFit.cs` tylko odczyt, niezmieniony, `4fa1a222…`). `ProjectSettings/`, `Packages/`, `.asmdef` nietknięte; `git status` czysty po commicie.

## Semantyka modelu

`DairyHaulDoor.Evaluate(CargoFit.Feature? declared, long courseStart, long courseEnd, IReadOnlyList<string> doors, IReadOnlyList<Opening> openings)` → `(Outcome Status, Report? Report)`.

- Najpierw `CargoFit.Check(Pallets | Refrigeration, declared)`; `Unknown`/`Incompatible` → werdykt bez wyniku (`Report` = null).
- Błędne dane (`InvalidData`, wynik null): `courseStart < 0`, `courseEnd <= courseStart`, null `doors`/`openings`, pusty/zduplikowany/nieprzycięty ID drzwi, nieznany `DoorId` (odwołanie), pusty/zduplikowany ID zdarzenia, `From < 0`, `To <= From`.
- Otwarcia przycinane do `[courseStart, courseEnd)`; koniec obsługi dokładnie na granicy okna dopuszczalny; otwarcia poza oknem odpadają bez błędu. Stykające się (`from <= okres.To`) i nakładające się otwarcia różnych drzwi scalane w jeden okres bez przerwy.
- Wynik `Report`: `TotalOpenMinutes` (suma długości scalonych przedziałów), `LongestContinuousMinutes` + `LongestFrom`/`LongestTo` (najdłuższe ciągłe otwarcie dowolnych drzwi; remis: pierwszy okres w kolejności zdarzeń), `Periods` (scalone przedziały, chronologicznie).
- Niewykonalność odróżniona od błędnych danych: `NoOpenings` — żadne otwarcie nie zachodzi na kurs (wynik null).
- Kolejność zdarzeń zachowana (kopia listy przed sortowaniem — wejście nie jest modyfikowane); sortowanie po `(From, ID ordinal)`; remisy po `string.CompareOrdinal`.
- Przepełnienia: `checked()` na długości i sumie; przedziały rozłączne w oknie, więc suma mieści się w `long` (przypadek `long.MaxValue` przetestowany bez wyjątku).

## Dane (fikcyjny scenariusz, WORKING_VALUE) i wyniki przed/po

Przed: model i testy nie istniały (brak plików `DairyHaulDoor*`/`B8708*`), próba 0/0.

| Przypadek | Wejście (WORKING_VALUE) | Wynik po |
|---|---|---|
| Typowy | kurs [480,600), drzwi L,P; o1 L [470,500), o2 P [495,520), o3 L [530,560) | `Computed`, total 70, longest 40 [480,520), okresy {[480,520), [530,560)} |
| Próba graniczna | kurs [0,30); o1 L [0,10), o2 P [10,20) (stykające), o3 L [25,30) (koniec na granicy okna) | `Computed`, total 25, longest 20 [0,20), okresy {[0,20), [25,30)} |
| Przycięcie do okna | kurs [100,200); o1 [0,50), o2 [250,300), o3 [50,250), o4 [200,260) | `Computed`, total 100, longest 100 [100,200), 1 okres |
| Błędne dane | 13 wariantów (zakresy kursu, null-e, duplikaty/blank ID, nieznane odwołanie DoorId, From<0, To<=From) | `InvalidData`, wynik null (13×2 asercje) |
| Werdykty CargoFit | declared: null, `(Feature)8\|Pallets`, `Pallets`, `LooseBulk`, `Pallets\|Refrigeration\|LooseBulk` | `Unknown`, `Unknown`, `Incompatible`, `Incompatible`, `Computed` total 10 |
| Niewykonalność | kurs [20,30); otwarcia [0,10) i [40,50) poza kursem | `NoOpenings`, wynik null |
| Powtarzalność | dwa wywołania na liście 3 otwarć + kontrola kolejności wejścia | identyczne wyniki, wejście niezmienione |
| Przepełnienie | kurs [0, long.MaxValue) z otwarciem [0, MaxValue); kurs [MaxValue−10, MaxValue) | total/longest = `long.MaxValue` oraz 10 — bez wyjątku |

## Komendy i logi

- Próba offline: `DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet run --project artifacts/codex-g111-b8708-s25/proba -c Release` (cwd = worktree) → `proba/proba.log`: 8 PASS + `ASSERTIONS 81/81`, exit 0. Projekt `proba/proba.csproj` (net10.0, `TreatWarningsAsErrors`), kopie `CargoFit.cs`/`DairyHaulDoor.cs` + `Program.cs` (lustrzane asercje NUnit).
- GIS: `pwsh -NoProfile -Command "& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py"` → `gis.log`: `77 passed in 90.20s`, exit 0.
- SHA-256: `sha256sum …` → `sha256.txt`.

## Czego nie zrobiłem

- Nie uruchamiałem Unity ani `build_world` (D107 — zbiorczy odbiór fali; nie pobierano slotu heavy). Testy EditMode `B8708Tests` napisane, **nieuruchomione w Unity** — UNVERIFIED do odbioru z XML.
- Brak wizualnej pętli (zadanie czysto modelowe, bez scen/UI — visual-qa nie dotyczy).
- Bez integracji z dyspozytorną, bez zapisu gry/UI/świata (poza zakresem karty). `QualitySettings.asset` nietknięty.
- Nie modyfikowałem `CargoFit.cs` ani innych modeli fali (dane wprost, bez importów).
- Założenie semantyczne (udokumentowane w kodzie): „najdłuższe ciągłe otwarcie dowolnych drzwi” liczone po scaleniu wszystkich drzwi (unia), a „brak otwarć w kursie” = `NoOpenings` (niewykonalność), odróżnione od `InvalidData`.

## Następny krok dla lidera

`git merge --no-ff codex-g111-b8708-s25`, potem zbiorczy odbiór fali: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` (XML z `B8708Tests`, 8 przypadków) — oczekiwane 8/8.
