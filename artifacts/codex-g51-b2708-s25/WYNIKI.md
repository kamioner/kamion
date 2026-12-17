# B-2708 — wybór wagi

Gałąź codex-g51-b2708-s25. Model 6982741c10, próby c25ad7ab6d.
W grze dodano Gameplay/GrainScale.cs i Tests/EditMode/B2708Tests.cs wraz z .meta pod game/Assets/_Project. CargoFit bez zmian. Poza grą dodano wpisy STATUS.md, projekt proba, logi i ten raport.

## Wynik

Wszystkie dane prób to WORKING_VALUE. Zestaw ma 16 500 mm i 40 000 kg brutto. Przy LooseBulk samo CargoFit.Check zwraca Compatible. GrainScale.Choose zwraca Found z wagą B, 800 m. A jest krótsza o 1 mm, B spełnia oba limity dokładnie.

| ID | Otwarta | Pomost mm | Limit kg | Droga m |
|---|---|---:|---:|---:|
| A | tak | 16499 | 40000 | 200 |
| B | tak | 16500 | 40000 | 800 |
| C | tak | 17000 | 42000 | 900 |
| D | nie | 16500 | 40000 | 100 |
| E | tak | 16500 | 39999 | 300 |
| a | tak | 16500 | 40000 | 800 |

| Wejście | CargoFit | GrainScale |
|---|---|---|
| A,B,C lub D,E,C,B | Compatible | Found B 800 m |
| a,B lub B,a | Compatible | Found B 800 m, ordinal |
| A,D,E lub pusta lista | Compatible | NoMatch |
| declared null lub nieznany bit 8 | Unknown | Unknown |
| None | Incompatible | Incompatible |
| LooseBulk i brak listy, niedodatni wymiar lub masa, puste ID albo ujemna droga | Compatible | InvalidInput |
| Wszystkie pomiary long.MaxValue, waga M | Compatible | Found M long.MaxValue m |
| LooseBulk z Pallets, 1 mm i 1 kg, M oraz H w odległości 0 m | Compatible | Found H 0 m |

Próby null i None celowo przekazują zerowe parametry i brak listy. Bramka poprzedza walidację. Przy Compatible błędny wpis unieważnia całą listę, także po znalezieniu kandydata. Wywołujący dostarcza stan otwarcia, długość, masę brutto i odległości. Porównania bez dodawania i odejmowania eliminują ryzyko przepełnienia pomiarów. Zakładamy jednoznaczne ID wag.

## Dowody i ograniczenia

- .NET SDK 10.0.404, C# 9, kontrola przepełnień włączona. Kopie CargoFit.cs i GrainScale.cs zgodne według SHA-256. Polecenie z worktree `dotnet run --project artifacts/codex-g51-b2708-s25/proba` dało 18/18 PASS, kod 0. [Pełne wejścia i asercje](proba/Program.cs) sprawdzają werdykt, status, obecność wyboru, ID i metry. [Log .NET](dotnet.log).
- [Log GIS](pytest.log) — 77/77 PASS w 93,48 s, kod 0. Polecenie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- BACKLOG-S46 niedostępny w worktree. Bez integracji z ekonomią, zapisem, światem ani UI. Brak zmian wizualnych i PNG. Unity i 18 prób NUnit EditMode UNVERIFIED zgodnie z D107.
- Lider po zajęciu slotu w odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza B2708Tests.
