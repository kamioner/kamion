# B-5806 · Dobór stojaków

Gałąź codex-g82-b5806-s25. Baza b595fb68219193e29e4fed968b70f5cd3e52e111 bez modelu i przypadków B-5806. SHA kodu i testów a56b3d50519f3c573e21f8785dc5a81e65a58221. Próba 01274f8e6a.

Zmiany w grze obejmują Gameplay/SeedlingRackPick.cs oraz Tests/EditMode/B5806Tests.cs pod game/Assets/_Project i dwa nowe .meta. Poza grą STATUS.md i niniejszy katalog dowodów.

Po kontroli CargoFit model przechowuje najkrótszy wybór dla każdej osiągalnej sumy poniżej celu. Przy równej długości wygrywa nowy, mniejszy pierwszy ID ordinal. Koszt rośnie z liczbą osiągalnych sum. Przyjęto zero tac jako pusty wybór, dodatnie pojemności, unikalne ID także dla niedostępnych. Suma w long mieści iloczyn dwóch dodatnich int.

## Próba offline

Dane WORKING_VALUE dla 10 tac obejmują Z=8, B=4, A=6 i niedostępny X=10. Punkt odniesienia Z+B daje 2 puste miejsca. Po doborze A+B daje 0 przy tej samej liczbie 2 stojaków. Brak wcześniejszej implementacji do pomiaru.

.NET SDK 10.0.404, lokalna biblioteka NUnit 3.14.0 do kompilacji. Program.cs osobno sprawdza wszystkie podzbiory dla 1024 konfiguracji pięciu stojaków (niedostępny lub pojemność 1–3) i celów 0–16 oraz 6 przykładów. Razem 17414 scenariuszy, z kontrolą danych błędnych i CargoFit 261226 asercji PASS. Log offline.log. Budżety GIS 77 passed in 145.71s w gis.log.

Z katalogu worktree w PowerShell

~~~powershell
dotnet run --project artifacts/codex-g82-b5806-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED. Game.Tests.EditMode.B5806Tests ma 14 przypadków do zbiorczego odbioru z XML. Lider po integracji i rezerwacji slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza klasę w artifacts/tests/*.xml. Bez Unity, build_world, renderów i zmian wizualnych w tym zadaniu.
