# B-6208 · codex-g86-b6208-s25
Kod z testami 2f95152e3c25c2d08c3fc89b685851af0369eb45. Model ff15db9017. Próba 328f558155.
Przed e578c46a brak modelu i testów, brak pomiaru. Po zmianie Gameplay/GelatoDoors.cs i Tests/EditMode/B6208Tests.cs oraz oba nowe .meta pod game/Assets/_Project.
Założenia: minuty od zera, dodatnia długość zgłoszenia i postoju, unikalne niepuste ID ordinal. InvalidData odróżnia błąd od Incompatible. Unknown i Incompatible kończą pomiar przed walidacją.
WORKING_VALUE postój [1430,1460), tył [1450,1470), bok [1420,1440), tył [1435,1442). Surowo 47 min, po przycięciu i scaleniu 22 min, najdłużej 12 min.
WORKING_VALUE postój [0,14), [1,4), [1,8), [2,3), [8,11), [12,13). Surowo 15 min, po scaleniu 11 min, najdłużej 10 min.
.NET SDK 10.0.404 Release, build.log 0 błędów i ostrzeżeń. proba.log PASS 46 679 asercji, w tym 23 odpowiedniki NUnit i 36³ kombinacji postoju i dwóch otwarć o końcach 0–8 sprawdzonych minuta po minucie.
gis.log PASS 77/77 w 168,38 s. Komendy z katalogu worktree
~~~powershell
dotnet build artifacts/codex-g86-b6208-s25/proba -c Release
dotnet run --no-build -c Release --project artifacts/codex-g86-b6208-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Bez integracji, build_world i visual-qa. Unity UNVERIFIED według D107. Lider sprawdza Game.Tests.EditMode.B6208Tests (7 przypadków) w XML zbiorczego odbioru EditMode.
