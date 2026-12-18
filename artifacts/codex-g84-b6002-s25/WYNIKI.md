# B-6002 · Bandy po obu stronach

Gałąź codex-g84-b6002-s25. SHA kodu z testami b18dcc6264284fbe17758de7f45607acc845e5b5.
Przed zmianą (64c81ca48dd53cebe6499b38e6489cba8b44a4dd) brak modelu i testów karty. Po zmianie Game.Gameplay.BilliardRailPairs.Match i 5 przypadków Game.Tests.EditMode.B6002Tests. Oba nowe GUID występują po jednym razie w game.
BACKLOG-S79 nieobecny na gałęzi.

## Dane i wyniki offline (WORKING_VALUE)
- Przed parowaniem r2 prawa A, z lewa B, a lewa A, Z lewa A, r1 prawa A, b lewa A, wszystkie 900 mm. Po obu przebiegach pary (a,r2), (Z,r1), reszta z,b. Wejście bez zmian. Dobór ordinal, kolejność par według pierwszego elementu w manifeście.
- Przed parowaniem lewe A i B po 900 mm, prawe a 900 i B 901 mm. Po sprawdzeniu 0 par, 4 pozostałe w kolejności wejścia. Profil rozróżnia wielkość liter.
- Dwie bandy int.MaxValue mm i jedna 1 mm dały 1 parę i 1 pozostałą. Brak arytmetyki długości. Pusta lista daje 0 par. Odrzucono 7 wadliwych wejść wyjątkami argumentów.
- Pallets z opcjonalnym Refrigeration daje Compatible. Brak deklaracji i nieznany bit dają Unknown. None i LooseBulk dają Incompatible. Obie blokady pomijają odczyt manifestu i zwracają puste listy.
- SDK 10.0.404, C# 9, kontrola przepełnienia, 0 błędów i ostrzeżeń (build.log). OfflineChecks powtarza treść przypadków bez NUnit, z własnymi asercjami. 61/61 PASS (offline.log). Budżety GIS 77/77 PASS (budget.log).

## Odtworzenie z katalogu worktree
~~~powershell
$p = 'artifacts/codex-g84-b6002-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/BilliardRailPairs.cs,game/Assets/_Project/Gameplay/CargoFit.cs $p
dotnet build $p -c Release --disable-build-servers
dotnet run --project $p -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED. Bez build_world i visual-qa. Lider przy odbiorze fali sprawdza XML EditMode dla 5 przypadków Game.Tests.EditMode.B6002Tests.
