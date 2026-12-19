# B-6712 Gotowość torów

Przed (e26c29a047f7280fed243e062de7200e81346f71) brak modelu i klasy testowej, 0 przypadków B-6712. Brak wyniku odniesienia dla czasów torów.
Po (SHA kodu 236c31c0f2c89e7d3b94afa07ae461620ed1d753) dodano Gameplay/BowlingLaneRelease.cs i Tests/EditMode/B6712Tests.cs wraz z dwoma unikalnymi .meta pod game/Assets/_Project.

## Próba offline

Z korzenia worktree w PowerShell

    pwsh -File artifacts/codex-g91-b6712-s25/proba/run.ps1
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

SDK 10.0.404 Release, 0 błędów i ostrzeżeń. offline.log zawiera 6/6 PASS, 43 udane asercje. Skrypt kopiuje CargoFit i model, usuwa z kopii testów import NUnit i atrybuty Test, uruchamia te same ciała metod z lokalnymi asercjami. gis.log zawiera 77/77 PASS w 86,22 s. Nie mierzono budżetów przed zmianą.

## Dane i wyniki WORKING_VALUE

- Dostawy x=1439, y=12, x=1500 i montaż 5 dają 1444. Liczy się pierwsza dostawa każdego modułu, bez resetu o północy.
- Zdarzenia s=90, x=8, s=40 dają z=40, Z=43, a=43 w obu przebiegach. Wspólny moduł pozostaje dostępny dla każdego toru. Montaż niezależny. Remisy ordinal.
- Tylko x=0 daje C=0, A i B bez terminu (brak X i y). Brak terminu to null dla toru. Unknown i Incompatible dają null całej listy. Compatible pozwala liczyć.
- Czas i montaż w nieujemnych całkowitych minutach Int64. Maksimum osiągalne, przekroczenie zgłasza OverflowException. Błędne dane i powielone definicje zgłaszają wyjątki argumentów. Każdy tor wymaga minimum jednego modułu.

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa, brak zmian wizualnych. Lider uruchamia Game.Tests.EditMode.B6712Tests (6 przypadków) w zbiorczym EditMode i potwierdza w XML.
