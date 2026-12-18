# B-6501 · Dobór ekranu
Gałąź codex-g89-b6501-s25. Przed 34fe6afc2d3ddd63ba1e027fd87b011c9c3018c1 brak modelu i klasy testowej, 0 przypadków B-6501. BACKLOG-S84 nie był scalony.
Po b6506e70e6857cacb594213906f5132c2b4ad2b1 dodano Gameplay/CinemaScreen.cs i Tests/EditMode/B6501Tests.cs pod game/Assets/_Project oraz oba .meta. Każdy nowy GUID występuje raz. Kopie trzech plików C# zgodne według SHA-256.
Game.Tests.EditMode.B6501Tests — 8/8 PASS, 58 asercji, 0 błędów. SDK 10.0.404, NUnit 3.14.0. Log offline.log zawiera XML z .NET. Pierwszy licznik poza runnerem zwracał zero, pomiar końcowy pochodzi z NUnitTestAssemblyRunner.
Dane WORKING_VALUE w proba/B6501Tests.cs. Pole 3200 × 1800 mm i film 32:18 dają ekran b o powierzchni 5 760 000 mm². Przy polu 3200 × 2000 i filmie 16:9 odpada 3200 × 1801. Sprawdzono też oba limity, Int32.MaxValue, przepełnienie iloczynu 32-bitowego, remis Z przed a, powtarzalność i brak zmian wejścia.
Pusty katalog oznacza NoFit. Null, niepoprawne wymiary, puste ID, skrajne odstępy w ID lub duplikaty oznaczają InvalidData. Unknown i Incompatible wykluczają wynik przed walidacją.
Budżety po zmianie 77/77 PASS w 122,23 s (budget.log). Przed zmianą nie mierzono budżetów.

## Powtórzenie z katalogu worktree
~~~powershell
dotnet run --project artifacts/codex-g89-b6501-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Unity UNVERIFIED według D107. Bez build_world i visual-qa. Lider uruchamia zbiorcze EditMode i potwierdza 8 przypadków w XML Unity.
