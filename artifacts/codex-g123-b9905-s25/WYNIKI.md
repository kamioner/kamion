# B-9905 | codex-g123-b9905-s25 · FloorballHelmetPeak (kaski na rozgrzewkę)

Gałąź `codex-g123-b9905-s25`, ostatni commit z tym zadaniem: HEAD gałęzi (patrz `git log`; WIP model+testy `77f6cd632c`, STATUS `3addf5d11b`, końcowy commit dodaje WYNIKI.md).
Baza: `4fd09b976b` (HANDOVER auto-merge). Tylko 4 pliki w repo: `game/Assets/_Project/Gameplay/FloorballHelmetPeak.cs` (+`.meta`, guid `5273beefd1414841a68d3b32c52cc867`) i `game/Assets/_Project/Tests/EditMode/B9905Tests.cs` (+`.meta`, guid `55b2089584a34f02bd22a2b17f173a00`). GUID-y unikalne w `game/Assets` (grep: każdy występuje dokładnie raz, tylko we własnym `.meta` — `guid.log`). ProjectSettings/Packages/asmdef nietknięte; Unity nieuruchamiany (D107); brak zmian w Data/.

## SHA kodu (sha256.txt)
- `game/Assets/_Project/Gameplay/FloorballHelmetPeak.cs` — `9bba9bfa9207a2c15cf83552cd6e907d373ca790c2c95dc41fb420eeb4711fdf`
- `game/Assets/_Project/Tests/EditMode/B9905Tests.cs` — `26c9d6a831f90d2a4f6b28b4036f3fc8a6dae0e10b4bbebcb787457405ce334c`
- kopie w `proba/` identyczne: `proba/FloorballHelmetPeak.cs` = `9bba9bfa…`, `proba/CargoFit.cs` = `4fa1a222…` (= sha `game/Assets/_Project/Gameplay/CargoFit.cs`)
- `proba/Program.cs` — `7c0b8a745108c427951b123559ef9e2fc2a285e0e75ef2d2f4185eedd98b5803`

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`FloorballHelmetPeak.Evaluate(CargoFit.Feature? declared, IReadOnlyList<Hall> halls, IReadOnlyList<Reservation> reservations)` → `Result`.
- Werdykt `CargoFit.Check(CargoFit.Feature.Pallets, declared)` liczony PRZED walidacją; `Unknown`/`Incompatible` → `Outcome.FitBlocked` bez wyniku (`Output = null`, `Error = null`).
- Rezerwacja grupy: `Count` kasków rozmiaru `SizeId` z hali `HallId` w półotwartym oknie `[IssueMinute, ReturnMinute)` (ciągłe całkowite minuty symulacji). Zdarzenia sortowane po minucie; **w tej samej minucie zwrot księgowany przed wydaniem**, remisy tej samej minuty i typu zachowują kolejność wejścia; wyniki sortowane po ID ordinal (hale, rozmiary).
- Per hala i rozmiar: `Peak` (szczyt równoczesnych wypożyczeń), `PeakMinute` (pierwsza minuta szczytu), `Stock` (stan hali), `ExtraSpare = max(0, Peak - Stock)` — dodatkowy zapas do dowozu ponad stan hali; `Report.TotalExtraSpare` (suma nasycana).
- `Outcome`: `InvalidData` (błędne dane: null/blank/nieprzycięte ID, duplikaty hal/rezerwacji/rozmiarów, nieznane odwołania hala/rozmiar, ujemne minuty, niedodatni Count, ujemny stan) vs `Infeasible` (niewykonalność: puste okno `ReturnMinute <= IssueMinute`); walidacja strukturalna ma pierwszeństwo przed wykonalnością. Wejście nie jest modyfikowane; liczniki nasycane do `long.MaxValue` (brak przepełnienia).
- Dane scenariusza fikcyjne, wszystkie wartości WORKING_VALUE (rozmiary S/M/L, minuty 0–60).

## Odbiór D107 — testy i próba offline
Pełna nazwa klasy: `Game.Tests.EditMode.B9905Tests`, 6 przypadków NUnit EditMode (`B9905Tests.cs`):
1. `TypicalScenarioComputesPeakAndExtraSparePerHallAndSize` — dokładny wynik typowy: HALA-A {L: peak 3@40, extra 0; M: peak 11@20, extra 3; S: peak 12@15, extra 2}, HALA-B {L: peak 7@0, extra 1; M: peak 4@5, extra 0}, TotalExtraSpare 6.
2. `SameMinuteReturnIsBookedBeforeIssue` — próba graniczna: zwrot i wydanie w minucie 20 → szczyt zostaje 4@10 (nie 8@20).
3. `CargoFitVerdictsRunBeforeValidation` — trzy werdykty (Unknown: null i bit 8; Incompatible: None i Refrigeration z Missing=[Pallets]) bez wyniku; Compatible z pustymi danymi idzie dalej.
4. `RejectsInvalidIdsReferencesRangesAndCounts` — 20 wariantów błędnych danych.
5. `EmptyRentalWindowIsInfeasibleNotInvalidData` — zwrot == wydanie i zwrot < wydanie → Infeasible; oba problemy naraz → InvalidData.
6. `HugeCountsSaturateAndRepeatedCallsDoNotMutateInputs` — Count = long.MaxValue ×2 → peak/extra nasycone, powtórzenie deterministyczne, wejście niezmienione.

Komendy (z katalogu worktree, .NET SDK 10.0.404, C# 9, NUnit 3.14.0 lokalny):
~~~powershell
dotnet run --project artifacts/codex-g123-b9905-s25/proba -c Release    # offline.log
dotnet build artifacts/codex-g123-b9905-s25/CompileTests.csproj -c Release # build.log
MSYS_NO_PATHCONV=1 cmd /c "C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd" -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py  # gis.log
~~~

## Wyniki przed / po
- Przed: model i testy B-9905 nie istniały (`git ls-files | grep -i helmetpeak` → pusto); pytest GIS baseline 77/77 PASS.
- Po: `offline.log` — `PASS total assertions: 166` (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `FloorballHelmetPeak.cs` w `proba/`, łącznie z bramką CargoFit i próbą graniczną). `build.log` — kompilacja `Game.Tests.EditMode.B9905Tests` (6 przypadków) vs nunit.framework 3.14.0: **0 błędów, 0 ostrzeżeń**. `gis.log` — **77 passed in 158,81 s** (zielone, bez zmian).
- Liczba asercji offline: 166; przypadków NUnit: 6.
- Unity EditMode: **UNVERIFIED** — do zbiorczego odbioru fali z XML (D107): `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, szukać 6 przypadków `Game.Tests.EditMode.B9905Tests`.

## Co nie zostało zrobione
- Nie uruchomiono Unity ani build_world (decyzja właściciela 16.12 / D107); testy EditMode napisane, uruchomi je odbiór fali. Brak integracji z grą (osobny odbiór), brak zmian UI/skórek/świata/KTL/zapisu (D102 zakres karty).
- Nie róbiono wizualnej pętli QA (karta czysto logiczna, brak zmian wizualnych).
