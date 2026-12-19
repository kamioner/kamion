# B-9711 | codex-g121-b9711-s25 · TableTennisSpareTrip (czy zdążę po zapasowe piłeczki)

Gałąź `codex-g121-b9711-s25`, ostatni commit z tym zadaniem: `a1756a12ae` (WIP) + końcowy commit z WYNIKI.md.
Baza: `e9b2f5362d` (HANDOVER auto-merge). Tylko 4 pliki w repo: `game/Assets/_Project/Gameplay/TableTennisSpareTrip.cs` (+`.meta`, guid `3a3b82649fb34d8b89c651311de734c5`) i `game/Assets/_Project/Tests/EditMode/B9711Tests.cs` (+`.meta`, guid `7ff1d4cc4f9b44b783e7f9c31a633160`). GUID-y unikalne w `game/Assets` (sprawdzone grepem). ProjectSettings/Packages/asmdef nietknięte; Unity nieuruchamiany (D107).

## SHA kodu (sha256.txt)
- `TableTennisSpareTrip.cs` — `882b3293ec6226603cf8ddf5c41182adc3088fa004d983ff1d669b302ebcc11f`
- `B9711Tests.cs` — `06c6cf252305b396a615af8537d345a66e1ee8e4bd2099ff2d0142b46f7e62b6`
- `proba/Program.cs` — `02f91bf3a9b0689cbc3735e75a5a46bda9226323efe99498aad680bf92031fcd`

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`TableTennisSpareTrip.Plan(CargoFit.Feature? declared, string originId, string terminalId, long departMinute, long deadlineMinute, long speedMmPerMinute, string requiredClass, IReadOnlyList<Warehouse> warehouses, IReadOnlyList<Leg> legs)` → `(CargoFit.Verdict Fit, Outcome? Status, Variant? Selection)`.
- Werdykt `CargoFit.Check(CargoFit.Feature.Pallets, declared)` liczony PRZED walidacją; `Unknown`/`Incompatible` → werdykt bez wyniku (`Status == null`, `Selection == null`).
- Warianty objazdu `origin → magazyn → terminal` dla magazynów mających żądaną klasę piłeczek; uwzględnione oba odcinki (mm), prędkość (mm/min, czas w ciągłych minutach), okno magazynu `[OpenMinute, CloseMinute)` (półotwarte, dotknięcie dozwolone) oraz czas wydania. Powrót musi być `<= deadlineMinute` (powrót równy terminowi = na czas).
- Wśród powrotów na czas zwycięża najkrótszy dystans całkowity (`TotalMm`), potem najwcześniejszy powrót (`ReturnMinute`), potem ID ordinal magazynu.
- `Outcome`: `InvalidData` (błędne dane: null/blank/nieprzycięte ID, duplikaty, zakresy, brak odcinka dla magazynu ze zapasem, przepełnienie `TotalMm` → `OverflowException`), `NoStock` (żaden magazyn nie ma klasy — to NIE spóźnienie), `Late` (zapas jest, ale żaden powrót nie zdążył albo okno zamknięte przed przyjazdem), `Selected`. Wejście nie jest modyfikowane.
- Dane scenariusza fikcyjne, wszystkie wartości WORKING_VALUE (prędkość 1 000 000 mm/min = 1 km/min).

## Odbiór D107 — testy i próba offline
Pełna nazwa klasy: `Game.Tests.EditMode.B9711Tests`, 7 przypadków NUnit EditMode (`B9711Tests.cs`):
1. `CargoGatePrecedesValidationAndCoversAllVerdicts` — trzy werdykty CargoFit (Unknown: null i bit 8; Incompatible: None) bez wyniku i przed walidacją; Compatible idzie dalej.
2. `SettlesTypicalScenarioExactly` — dokładny wynik typowy (WORKING_VALUE): Baza→Hala, odjazd 600, termin 720, klasa PRO; M1 (najbliższy, tylko TRENING), M2 (20+20 km, okno [600,700), wydanie 15), M3 (40+10 km, wydanie 5) → M2: arrive 620, service 620, depart 635, return 655, total 40 000 000 mm (M3 ma 50 km mimo tego że też wraca o 655).
3. `BoundaryNearestWarehouseLacksStockFartherMakesDeadline` — próba graniczna: najbliższy magazyn N bez klasy A, dalszy F zdąża z powrotem równo na termin (200 == deadline).
4. `ShortestDistanceThenEarliestReturnThenOrdinalId` — dystans bije wcześniejszy powrót (K 20 km/120 min vs A2 60 km/60 min → K); przy równym dystansie najwcześniejszy powrót (60 < 140), przy równym powrocie ID ordinal (A2 < Y).
5. `DistinguishesNoStockFromLate` — NoStock (klasy X nikt nie ma), Late (powrót 85 > deadline 50; okno zamknięte przed przyjazdem; powrót o minutę po terminie 84) oraz Selected przy powrocie równym terminowi (85).
6. `RejectsInvalidData` — 24 warianty błędnych danych (ID, zakresy, duplikaty, referencje odcinków, brak odcinka powrotnego dla magazynu ze zapasem).
7. `RepeatDoesNotMutateInputs` — powtarzalność wyniku i brak mutacji wejścia.

Komendy (z katalogu worktree, .NET SDK 10.0.404, C# 9, NUnit 3.14.0 lokalny):
~~~powershell
dotnet run --project artifacts/codex-g121-b9711-s25/proba -c Release   # offline.log
dotnet build artifacts/codex-g121-b9711-s25/CompileTests.csproj -c Release # build.log
cmd //c "C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py"  # gis.log
~~~

## Wyniki przed / po
- Przed: model i testy B-9711 nie istniały (`git ls-files | grep -i spairetrip` → pusto); pytest GIS baseline 77/77 PASS.
- Po: `offline.log` — `PASS total assertions: 84` (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `TableTennisSpareTrip.cs` w `proba/`, łącznie z kontrolami bramki CargoFit). `build.log` — kompilacja `Game.Tests.EditMode.B9711Tests` (7 przypadków) vs nunit.framework 3.14.0: **0 błędów, 0 ostrzeżeń**. `gis.log` — **77 passed in 87,79 s** (zielone, bez zmian).
- Liczba asercji offline: 84; przypadków NUnit: 7.

## Czego nie zrobiłem
- Unity NIEuruchamiany (D107): EditMode w Unity **UNVERIFIED** — do zbiorczego odbioru fali z XML. Lider po scaleniu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdzenie 7 przypadków `B9711Tests` w `artifacts/tests/*.xml`.
- Bez zmian wizualnych, bez build_world/visual-qa, bez zapisu gry/UI/AI/scen/świata (poza zakresem karty). Integracja z grą osobno. Dane scenariusza to fikcyjne WORKING_VALUE.

## Następny krok dla lidera
`git merge --no-ff codex-g121-b9711-s25`, potem zbiorczy odbiór fali (slot heavy) i EditMode Win64 z XML; w razie uwag do modelu — poprawki na gałęzi `codex-g121-b9711-s25`.
