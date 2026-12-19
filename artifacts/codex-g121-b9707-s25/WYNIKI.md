# B-9707 · Wybór rampy hali (TableTennisDockChoice)

Gałąź `codex-g121-b9707-s25`. Kod w commicie `d86714f9b4bf3df9e6f320bab7ff4e3aa22d659a` (4 commity WIP: `2a844e405d` model, `a36de8c152` testy, `189441d4aa` + `d86714f9b4` proba offline).

## Zmienione pliki (poza STATUS.md i artifacts)

- `game/Assets/_Project/Gameplay/TableTennisDockChoice.cs` — git blob `4803418f01b43419e8686c0d02a461eb7793ed6f`, SHA-256 `27a97bbdb8f04ea8e674e1a125587cc2828167d0b7adef5a43478bb104f00663`
- `game/Assets/_Project/Gameplay/TableTennisDockChoice.cs.meta` — GUID `bd1b6e69ebeb4774b3b300562b300cb2` (unikalny w repo)
- `game/Assets/_Project/Tests/EditMode/B9707Tests.cs` — git blob `87b2a40e85de9d9c322bac5e72aba8f4c4dee4dc`, SHA-256 `84fa4eb14e1b…`
- `game/Assets/_Project/Tests/EditMode/B9707Tests.cs.meta` — GUID `d15a65fc16ff4835b98130b00b595dc1` (unikalny w repo)
- Dowody: `artifacts/codex-g121-b9707-s25/proba/` (kopie SHA-256 zgodne z repo: CargoFit `4fa1a2227879…`, model `27a97bbdb8f0…`), `proba/build.log`, `proba/offline.log`, `gis.log`

## Model — co robi

`Game.Gameplay.TableTennisDockChoice.Choose(declared, arrivalMinute, serviceMinutes, docks, reservations)` → `(CargoFit.Verdict Fit, Outcome? Status, Choice? Selection)`.

- Najpierw `CargoFit.Check(CargoFit.Feature.Pallets, declared)`; przy `Unknown`/`Incompatible` zwraca werdykt z `Status = null` (bez wyniku), przed walidacją danych.
- Dla każdej rampy: okno pracy `[OpenMinute, CloseMinute)`, rezerwacje `[od, do)`; szuka najwcześniejszej luki `start ≥ max(przyjazd, otwarcie)` takiej, że `[start, start+obsługa)` nie nachodzi na rezerwacje, a `start+obsługa ≤ zamknięcie`. **Styk dozwolony** (koniec obsługi = początek rezerwacji i odwrotnie, oraz koniec = zamknięcie).
- Wybór: najwcześniejszy `start` (równoważne najmniejszemu oczekiwaniu `WaitMinutes = start − przyjazd`); remis po ID ordinal (`string.CompareOrdinal`).
- `InvalidData` (błędne dane: null-e, ujemny przyjazd, obsługa ≤ 0, puste/whitespace ID, duplikaty ramp, `open < 0`, `close ≤ open`, rezerwacja z nieznaną rampą lub `end ≤ start`) vs `Infeasible` (brak luki / pusta lista ramp) vs `Selected`.
- Kolejność zdarzeń: sortowanie bloków stabilne po oryginalnym indeksie; wejścia nie są modyfikowane. Przepełnienia omijane formą odejmowania (`close − start >= service`, `block.Start − start >= service`); `finish = start + service` liczone dopiero po weryfikacji `≤ CloseMinute ≤ long.MaxValue`.
- Czas w ciągłych minutach symulacji, przedziały [od, do); dane fikcyjnego scenariusza = WORKING_VALUE. Jednostki masy/długości/kwot (g/mm/grosze) nie występują w tym modelu. Bez zapisu gry, UI, świata, AI (D102/D107).

## Przed / po

- Przed: brak `TableTennisDockChoice` i `B9707Tests` (sprawdzone `grep`/`ls` przed zmianą).
- Po: model + 8 przypadków NUnit w klasie **`Game.Tests.EditMode.B9707Tests`** (pełna nazwa klasy), 8 metod testowych.

## Komendy i wyniki (z katalogu worktree)

1. `dotnet build artifacts/codex-g121-b9707-s25/proba/Probe.csproj --disable-build-servers -c Release` → exit 0, **0 błędów, 0 ostrzeżeń** (`TreatWarningsAsErrors=true`, `net10.0`, `LangVersion=9.0`, .NET SDK 10.0.404) — `proba/build.log`
2. `dotnet run --project artifacts/codex-g121-b9707-s25/proba/Probe.csproj -c Release --disable-build-servers --no-build` → exit 0, **8/8 PASS, 73 asercje** — `proba/offline.log`:
   `CargoGatePrecedesValidationAndCoversAllVerdicts`, `SettlesTypicalScenarioExactly`, `BoundaryTouchIsAllowedOnBothSidesAndAtClosing`, `EarliestStartWinsThenOrdinalIdTieBreak`, `RejectsInvalidData`, `RejectsInvalidReservationsEvenOutsideWindow`, `ReportsInfeasibleWhenNoGapFitsAndNeverOverflows`, `IsRepeatableAndLeavesInputsUnchanged`
3. `cmd //c "C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py > artifacts/codex-g121-b9707-s25/gis.log 2>&1"` → exit 0, **77 passed in 95.54s** — `gis.log`

## Dane scenariusza (WORKING_VALUE, minuty symulacji) i wynik typowy

Rampy: R1 [0,480), R2 [0,600), R3 [60,420). Rezerwacje: R1 [60,120) i [200,260), R2 [0,90), R3 [100,140). Przyjazd 30, obsługa 60.
Luki: R1 od 120 (oczekiwanie 90), R2 od 90 (60), R3 od 140 (110) → wynik `Choice("R2", 90, 150, 60)`, `Outcome.Selected`.
Próba graniczna: Rampa A [0,200), rezerwacja [50,100), przyjazd 0, obsługa 50 → `Choice("A", 0, 50, 0)` (koniec obsługi dokładnie na początku rezerwacji — dozwolone). Luka [10,20) między rezerwacjami [0,10) i [20,30) dla obsługi 10 → `Choice("A", 10, 20, 10)`.

## Unity

**UNVERIFIED** (D107) — Unity nie uruchamiano. Testy EditMode pisane, do zbiorczego odbioru fali: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, w XML szukać 8 przypadków `Game.Tests.EditMode.B9707Tests`. Bez build_world, bez visual-qa (zadanie czysto modelowe, brak zmian wizualnych).

## Co nie zostało zrobione / następny krok dla lidera

- Brak integracji z grą (osobne zlecenie), brak UI/zapisu/scen.
- Lider: `git merge --no-ff codex-g121-b9707-s25`, potem zbiorczy EditMode (XML) i ewentualna integracja modelu.
- `docs/owner/BACKLOG-S116.md` nie istnieje w tym worktree (nie scalony) — zadanie wykonane wg nagłówka karty.
