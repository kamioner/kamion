# B-9613 | codex-g120-b9613-s25 · ShuttleReserveRun (awaryjny dowóz lotek)

Gałąź `codex-g120-b9613-s25`, ostatni commit z tym zadaniem: `01880e49c4` (WIP) + końcowy commit z WYNIKI.md.
Baza: `67ce9638f2` (HANDOVER auto-merge). Tylko 4 pliki w repo: `game/Assets/_Project/Gameplay/ShuttleReserveRun.cs` (+`.meta`, guid `300c79f35b514ba2b54969dc78d5a05b`) i `game/Assets/_Project/Tests/EditMode/B9613Tests.cs` (+`.meta`, guid `3c243418360a45afbf2a805a7c3b024b`). GUID-y unikalne w `game/Assets` (sprawdzone grepem). ProjectSettings/Packages/asmdef nietknięte; Unity nieuruchamiany (D107).

## SHA kodu (sha256.txt)
- `ShuttleReserveRun.cs` — `d9e255519c46b7881a9fd85389ca14d60b9993ca25328cae32e13efc4f7252c3`
- `B9613Tests.cs` — `ca319514cb80695211b99aaf339adcbd350bbc6b3fdfe1c82849946388b6604c`
- `proba/Program.cs` — `a43be1e8d61d03b5d130d5f18117c932c9c47cc85ccdb38f4c6ed8a6758e5625`

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`ShuttleReserveRun.Calculate(CargoFit.Feature? declared, long initialStock, IReadOnlyList<Move> consumption, IReadOnlyList<Move> deliveries)` → `(CargoFit.Verdict Status, Result? Result)`.
- Werdykt `CargoFit.Check(CargoFit.Feature.Pallets, declared)` liczony PRZED walidacją; `Unknown`/`Incompatible` → werdykt bez wyniku (`Result == null`).
- Zdarzenia sortowane po (minuta, faza: dostawa=0 przed zużyciem=1, ID ordinal) — dostawy księgowane przed zużyciem w tej samej minucie; pozostałe remisy po ID ordinal.
- Wynik: `FirstShortageMinute` (−1 gdy brak), `ShortageTubes` (niedobór w pierwszej minucie ujemnego stanu), `MinimalExtraInitialStock` = `max(0, −minBilans)` — minimalny dodatkowy stan początkowy bez przerw w całym biegu; późniejszy dowóz NIE usuwa wcześniejszej przerwy (próba graniczna).
- Błędne dane (null listy, puste/zdublowane ID w liście, minuta < 0, tubusy ≤ 0, initialStock < 0) → `ArgumentNullException`/`ArgumentException`; przepełnienia bilansu → `OverflowException` (`checked`). Wejście nie jest modyfikowane. Czas w ciągłych minutach, przedziały półotwarte jak w B-9605.

## Odbiór D107 — testy i próba offline
Pełna nazwa klasy: `Game.Tests.EditMode.B9613Tests`, 7 przypadków NUnit EditMode (`B9613Tests.cs`):
1. `TypicalRunReportsFirstShortageAndMinimalExtraStock` — dokładny wynik typowy (WORKING_VALUE): start 12; zużycie c1@30×5, c2@90×10, c3@150×6, c4@240×15; dostawy d1@60×8, d2@180×20 → bilans 7, 15, 5, **−1**, 19, 4 → (minuta 150, niedobór 1, extra 1).
2. `LaterDeliveryDoesNotRemoveEarlierGap` — próba graniczna: zużycie 5@10, dostawa 10@20, start 0 → (10, 5, 5).
3. `DeliveryIsBookedBeforeConsumptionAtTheSameMinute` — 0 + dostawa 5@10 − zużycie 5@10 = 0 (brak niedoboru); wariant 6+1 vs 6 → (10, 1, 1).
4. `GatePrecedesValidation` — trzy werdykty CargoFit (Unknown: null i bit 8; Incompatible: None) bez wyniku i przed walidacją.
5. `RejectsInvalidData` — 8 wariantów błędnych danych.
6. `RejectsOverflowOfTheBalance` — 2 przepełnienia.
7. `RepeatDoesNotMutateInputs` — powtarzalność, brak mutacji wejścia (start 12; 5@30, 20@90; dostawa 8@60 → (90, 5, 5)).

Komendy (z katalogu worktree, .NET SDK 10.0.404, C# 9, NUnit 3.14.0 lokalny):
~~~powershell
dotnet run --project artifacts/codex-g120-b9613-s25/proba -c Release   # offline.log
dotnet build artifacts/codex-g120-b9613-s25/CompileTests.csproj -c Release # build.log
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py  # gis.log
~~~

## Wyniki przed / po
- Przed: model i testy B-9613 nie istniały (`git ls-files | grep -i shuttle` → tylko B-9601/9602/9603/9605); pytest GIS baseline 77/77 PASS (144,13 s).
- Po: `offline.log` — `PASS total assertions: 41` (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `ShuttleReserveRun.cs` w `proba/`, łącznie z 5 kontrolami samego CargoFit). `build.log` — kompilacja `Game.Tests.EditMode.B9613Tests` (7 przypadków) vs nunit.framework 3.14.0: **0 błędów, 0 ostrzeżeń**. `gis.log` — **77 passed in 129,81 s** (zielone, bez zmian).
- Liczba asercji offline: 41; przypadków NUnit: 7.

## Czego nie zrobiłem
- Unity NIEuruchamiany (D107): EditMode w Unity **UNVERIFIED** — do zbiorczego odbioru fali z XML. Lider po scaleniu i zajęciu slotu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdzenie 7 przypadków `B9613Tests` w `artifacts/tests/*.xml`.
- Bez zmian wizualnych, bez build_world/visual-qa, bez zapisu gry/UI/AI/scen/świata (poza zakresem karty). Integracja z grą osobno. Dane scenariusza to fikcyjne WORKING_VALUE.

## Następny krok dla lidera
`git merge --no-ff codex-g120-b9613-s25`, potem zbiorczy odbiór fali (slot heavy) i EditMode Win64 z XML; w razie uwag do modelu — poprawki na gałęzi `codex-g120-b9613-s25`.
