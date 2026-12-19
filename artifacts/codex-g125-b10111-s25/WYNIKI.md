# WYNIKI — codex-g125-b10111-s25 · B-10111 · Dostęp do palet od tyłu · HandballRearUnload

Gałąź `codex-g125-b10111-s25`, baza `0105a0f3d4` (start-job worktree). Unity NIEuruchamiany (D107) — kompilacja i testy offline przez .NET SDK 10.0.404. Tylko 4 pliki w repo; ProjectSettings/Packages/asmdef nietknięte; `git status` czysty poza `artifacts/`.

## Zmienione pliki (commit `948e50290c`)
- `game/Assets/_Project/Gameplay/HandballRearUnload.cs` (+`.meta`, GUID `54fe77339bdf468ba190ad0f6bf34aff`, unikalny w `game/Assets` — guid.log)
- `game/Assets/_Project/Tests/EditMode/B10111Tests.cs` (+`.meta`, GUID `cc5a3d968ae242399762e75efb98fed0`, unikalny — guid.log)

## SHA kodu (sha256.txt)
- `HandballRearUnload.cs` — `99a925aaedb393df1d9ca63b2eb1afe0c38d50d1b872ffd01cf08afb5c178bd0`
- `B10111Tests.cs` — `a21ae98680bfe60f20bd0de75ec306aaf22eadf80b316d15d65cb4f078064d25`
- `proba/Program.cs` — `bbc7da389c98f8a41933a69caec64dea62b712cf6a548201976239cd69e534fc`
- Kopie w `proba/` zgodne SHA-256 z plikami w repo (`HandballRearUnload.cs`, `CargoFit.cs`).

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`Game.Gameplay.HandballRearUnload.Evaluate(CargoFit.Feature? declared, IReadOnlyList<Row> rows, IReadOnlyList<string> hallOrder)` → `HandballRearUnload.Result`.
- Rzędy niezależne, palety od drzwi (`PalletsFromDoor[0]` = przy drzwiach); kolejność postojów = `hallOrder` (kolejność zdarzeń zachowana).
- Na każdym postoju w każdym rzędzie: palety obce przed najgłębszą paletą danej hali → `TemporarilyRemovedPalletIds` (chwilowo wyjęte); palety hali do tej głębokości → `DeliveredPalletIds` (dostarczone, usunięte); reszta zachowuje kolejność od drzwi (`RemainingPalletIds`). Wspólna przeszkoda na postój liczona raz (zbiór na poziomie postoju, sortowanie po ID ordinal).
- `CargoFit.Check(CargoFit.Feature.Pallets, declared)` PRZED walidacją; `Unknown`/`Incompatible` → werdykt bez wyniku (`Status.Unknown`/`Incompatible`, puste `Stops`).
- `InvalidData` (z `ErrorCode`): null-e, ujemne `Count`, puste/whitespace/trimowane ID, duplikaty hal/rzędów/palet (także między rzędami), przepełnienia (`checked`). `Infeasible`: paleta hali spoza trasy (`hall_not_in_route` + `UnvisitedHallIds` + `UndeliveredPalletIds`). Kontrola zachowania: `conservation_mismatch`.
- Wejście nie jest modyfikowane (kopie robocze). Remisy po ID ordinal (rows sortowane ordinal przed postojami). Dane scenariusza fikcyjne `WORKING_VALUE`.

## Odbiór D107 — testy NUnit EditMode
Pełna nazwa klasy: `Game.Tests.EditMode.B10111Tests` — 8 przypadków:
1. `TypicalMultiRowRouteCountsSharedObstacleOnceAndRestoresOrder` — dokładny wynik typowy (2 rzędy, 3 postoje, 7 palet; totalRemoved 3, peak 2, delivered 7).
2. `BoundaryTwoDeliveriesOnOneStopShareTheSameBlockingPallet` — próba graniczna: dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą (liczona raz).
3. `CargoFitThreeVerdictsGateEvaluationBeforeAnyPlan` — trzy werdykty CargoFit (Unknown null, Unknown flag 128, Incompatible Refrigeration/None z `MissingFeatures=[Pallets]`, Compatible z extra LooseBulk).
4. `InvalidIdentifiersDuplicatesAndRangesReturnInvalidData` — błędne dane: 12 kodów błędów + duplikaty palet w rzędzie i między rzędami.
5. `PalletForHallMissingFromRouteReturnsInfeasible` — niewykonalność (hala poza trasą).
6. `EmptyStopAndEmptyManifestRemainComplete` — pusty postój i pusty manifest.
7. `RepeatabilityAndRowPermutationProduceIdenticalPlanWithoutMutatingInput` — powtarzalność, permutacja rzędów, brak mutacji wejścia.
8. `OrdinalRowAndPalletOrderingIsCaseSensitive` — remisy po ID ordinal (case-sensitive).

## Komendy (z katalogu worktree)
```powershell
dotnet run --project artifacts/codex-g125-b10111-s25/proba -c Release    # offline.log
dotnet build artifacts/codex-g125-b10111-s25/CompileTests.csproj -c Release # build.log
pwsh -NoProfile -Command "cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py" # gis.log
```

## Wyniki przed / po
- Przed: model i testy B-10111 nie istniały (`git ls-files | grep -i HandballRearUnload` → pusto); pytest GIS baseline zielony.
- Po:
  - `offline.log` — **`PASS total assertions: 180`** (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `HandballRearUnload.cs` w `proba/`, 8 scenariuszy jak w NUnit).
  - `build.log` — kompilacja `Game.Tests.EditMode.B10111Tests` (8 przypadków) vs nunit.framework 3.14.0: **Kompilacja powiodła się, 0 ostrzeżeń, 0 błędów** (12,28 s).
  - `gis.log` — **77 passed in 172.93s** (test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge — zielone, bez zmian).
- Liczba asercji offline: **180**; przypadków NUnit: **8**.

## Czego nie zrobiłem
- Unity NIEuruchamiany (D107): EditMode w Unity **UNVERIFIED** — do zbiorczego odbioru fali z XML. Lider po scaleniu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdzenie 8 przypadków `Game.Tests.EditMode.B10111Tests` w `artifacts/tests/*.xml`.
- Bez zmian wizualnych, bez build_world/visual-qa, bez zapisu gry/UI/skórek/ruchu AI/scen/świata/KTL/kierownic (poza zakresem karty). Integracja z grą osobno. Dane scenariusza to fikcyjne `WORKING_VALUE`. Nie ruszano `game/ProjectSettings/`, `game/Packages/`, `.asmdef`.

## Następny krok dla lidera
`git merge --no-ff codex-g125-b10111-s25`, potem zbiorczy EditMode: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` (szukać 8 przypadków `Game.Tests.EditMode.B10111Tests`).
