# B-6913 · Zwrot skrzyń do gospodarstw

Gałąź codex-g93-b6913-s25. SHA kodu i testów 3d0a138da7d8f05243e86396ef67e53c826ed7c6.
Model Game.Gameplay.FlaxOilReturns i klasa Game.Tests.EditMode.B6913Tests wraz z dwoma unikalnymi .meta.

## Próba offline
.NET SDK 10.0.404 Release, kontrola przepełnień, 0 błędów i 0 ostrzeżeń. 8/8 przypadków i 41/41 asercji. Kopie modelu i CargoFit bez zmian. Program.cs wywołuje metody kopii testów przez refleksję. Counter.AreEqual zlicza udane Assert.AreEqual z lokalnego NUnit 3.14.0. Log offline.log.
Budżety GIS 77/77 w 128,13 s, log budzet.log.

## Przed i po (WORKING_VALUE)
- a 2 → wydanie 3 → zwrot 4 → 1, Z 4 → 4. Kolejność Z, a. Brak pełnego zwrotu.
- A long.MaxValue − 1 → wydanie 1 → zwrot long.MaxValue → 0, B 2 → zwrot 2 → 0. Pełny zwrot.
- B 0 → wydanie 5. A 1 → próba zwrotu 2. ExcessReturn na z (indeks 1), bez sald. Dalszy zwrot 1 i wydanie 4 dałyby dla A końcowe 2, gdyby pominąć naruszenie.
- Pusta lista gospodarstw jest błędem danych. Pusta historia zachowuje salda. Pierwszy błąd zatrzymuje odtwarzanie. Unknown i Incompatible pozostawiają Outcome równy null.

## Powtórzenie z katalogu worktree
~~~powershell
dotnet build artifacts/codex-g93-b6913-s25/proba -c Release
dotnet run --project artifacts/codex-g93-b6913-s25/proba -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED według D107. Bez build_world i visual-qa. Lider sprawdza 8 przypadków Game.Tests.EditMode.B6913Tests w XML zbiorczego odbioru EditMode.
