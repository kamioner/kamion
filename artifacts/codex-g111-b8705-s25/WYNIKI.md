# B-8705 | codex-g111-b8705-s25 · DairyHaulDock (okno załadunku)

Gałąź `codex-g111-b8705-s25`, ostatni commit z tym zadaniem: `d1e5111ad8` (WIP) + końcowy commit z WYNIKI.md.
Baza: `7c1c5543b2`. Tylko 4 pliki w repo: `game/Assets/_Project/Gameplay/DairyHaulDock.cs` (+`.meta`, guid `857ded80fc6c4dda9dc650aa2e648479`) i `game/Assets/_Project/Tests/EditMode/B8705Tests.cs` (+`.meta`, guid `e0322237a178420d9ccf3acb13795487`). GUID-y unikalne w `game/Assets` (sprawdzone grepem). ProjectSettings/Packages/asmdef nietknięte; Unity nieuruchamiany (D107).

## SHA kodu (sha256.txt)
- `DairyHaulDock.cs` — `7f87cd58ffe6a223d8d054f166dd5092758030fd1915c3a1f104abb3756396fa`
- `B8705Tests.cs` — `8ac88e4fd18a8869af5b7e1b94b19821675e8ad34d58fe0887ae56411e3537f1`
- `proba/Program.cs` — `9fcd806d348505f65bb2f04504f44f45c14c1c71e72bdebd1a63dda1ed29182b`
- kopie w `proba/` (CargoFit.cs, DairyHaulDock.cs) — sha256 identyczne jak pliki źródłowe (CargoFit tylko odczyt).

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`DairyHaulDock.Find(CargoFit.Feature? declared, long arrivalMinute, long serviceMinutes, IReadOnlyList<Ramp> ramps)` → `(Outcome Status, Slot? Slot)`.
- Werdykt `CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared)` liczony PRZED walidacją; `Unknown`/`Incompatible` → werdykt bez wyniku (`Slot == null`).
- `Ramp` = `Id` + `Window` (godziny pracy `[Open, Close)`) + lista `Blockade` (`Id`, `[Start, End)`). Zdarzenia sortowane po (początek, ID ordinal); nakładające się blokady scalane; kursor startu = `max(przyjazd, otwarcie)`, przesuwany za koniec każdej blokady, której nie da się wyprzedzić.
- Próba graniczna: koniec obsługi dokładnie na początku blokady jest możliwy (`start + czas <= blokada.Start`, przedziały półotwarte); koniec obsługi na granicy okna też (`<= Close`).
- Wynik: najwcześniejszy `start` spośród ramp, remisy po ID ordinal (`string.CompareOrdinal`); `Found` + `Slot(RampId, Start, End)` albo `NoSlot` (niewykonalność) z `Slot == null`.
- Błędne dane (`InvalidData`): null listy, pusty/zdublowany ID rampy lub blokady, `arrivalMinute < 0`, `serviceMinutes <= 0`, `Open < 0`, `Close <= Open`, `Start < 0`, `End <= Start`. Przepełnienie końca przedziału pilnowane (`Fits` + `checked`) i raportowane jako `NoSlot`, nie błąd danych. Wejście nie jest modyfikowane (sortowanie na kopii). Czas w ciągłych minutach symulacji.

## Odbiór D107 — testy i próba offline
Pełna nazwa klasy: `Game.Tests.EditMode.B8705Tests`, 8 przypadków NUnit EditMode (`B8705Tests.cs`):
1. `TypicalEarliestWindowAcrossRamps` — dokładny wynik typowy (WORKING_VALUE): R1 [360,720) z blokadami B2[420,470), B1[400,430), B3[600,640) (B1+B2 scalone w [400,470)); R2 [300,500) bez blokad; przyjazd 390, obsługa 40 → R2 [390,430); sama R1 → [470,510).
2. `BoundaryServiceEndsExactlyAtBlockadeStart` — próba graniczna: A [0,100), blokada B [50,80), przyjazd 10, obsługa 40 → [10,50).
3. `BoundaryServiceEndsExactlyAtWindowClose` — koniec na granicy okna: A [0,100), blokada [20,50), przyjazd 60, obsługa 40 → [60,100).
4. `OrdinalTieBreakOnEqualStart` — remisy "b" vs "A" przy tym samym starcie → "A".
5. `CargoFitVerdictsPrecedeValidation` — trzy werdykty: Unknown (null, bit 8), Incompatible (None, samo Pallets) bez wyniku i przed walidacją; Compatible przechodzi do walidacji.
6. `InvalidDataIsDistinguishedFromInfeasible` — 13 wariantów błędnych danych vs NoSlot (pełna blokada, za długa obsługa, pusta lista ramp).
7. `OverflowOfSlotEndIsInfeasibleNotInvalid` — `long.MaxValue-1` + 2 min → NoSlot; + 1 min → [MaxValue-1, MaxValue].
8. `RepeatableAndDoesNotMutateInput` — powtarzalność, brak mutacji wejścia (kolejność i wartości blokad/ramp zachowane).

Komendy (z katalogu worktree, .NET SDK 10.0.404, C# 9, NUnit 3.14.0 lokalny):
~~~powershell
dotnet run --project artifacts/codex-g111-b8705-s25/proba -c Release   # offline.log
dotnet build artifacts/codex-g111-b8705-s25/CompileTests.csproj -c Release # build.log
pwsh -NoProfile -Command "cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py" # gis.log
~~~

## Wyniki przed / po
- Przed: model i testy B-8705 nie istniały (`git ls-files | grep -i DairyHaul` → pusto); pytest GIS baseline 77/77 PASS.
- Po: `offline.log` — `PASS total assertions: 61` (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `DairyHaulDock.cs` w `proba/`, w tym 3 kontrole samego CargoFit). `build.log` — kompilacja `Game.Tests.EditMode.B8705Tests` (8 przypadków) vs nunit.framework 3.14.0: **0 błędów, 0 ostrzeżeń**. `gis.log` — **77 passed in 159,00 s** (zielone, bez zmian).
- Liczba asercji offline: 61; przypadków NUnit: 8.

## Czego nie zrobiłem
- Unity NIEuruchamiany (D107): EditMode w Unity **UNVERIFIED** — do zbiorczego odbioru fali z XML. Lider po scaleniu i zajęciu slotu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdzenie 8 przypadków `B8705Tests` w `artifacts/tests/*.xml`.
- Bez zmian wizualnych, bez build_world/visual-qa, bez zapisu gry/UI/AI/scen/świata (poza zakresem karty). Integracja z grą osobno. Dane scenariusza to fikcyjne WORKING_VALUE.

## Następny krok dla lidera
`git merge --no-ff codex-g111-b8705-s25`, potem zbiorczy odbiór fali (slot heavy) i EditMode Win64 z XML; w razie uwag do modelu — poprawki na gałęzi `codex-g111-b8705-s25`.
