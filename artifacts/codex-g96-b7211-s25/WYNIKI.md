# B-7211 · Zamiana dostaw między warsztatami
Gałąź codex-g96-b7211-s25. SHA kodu i testów 5baa9eaa7fb3fdfd903b8fa77b4dd1a10cc2d622.
Przed zmianą (8d3c97468214de7ef8105abc2304cfe2884cddb2) brak modelu i 0 przypadków B7211. Po zmianie 7 przypadków Game.Tests.EditMode.B7211Tests. Pliki w game/Assets/_Project to Gameplay/VeloPartsSwap.cs oraz Tests/EditMode/B7211Tests.cs i ich dwa nowe .meta. Poza grą STATUS.md i dowody.

## Dane WORKING_VALUE i wynik
Manifest A [a,d,M], B [b,c,z,K]. Skany kolejno z/A, x/B, b/B, d/B, a/A, c/A, X/A, z/A, x/B. Pojazd Pallets | Refrigeration.
Przed korektą 3 skrzynie w złej filii. Wynik w obu powtórzeniach A→B [z,c], B→A [d], brak [K,M], obce [x,X]. Dwie skrzynie na miejscu [a,b]. Plan nie wykonuje przewozów. Wejścia pozostały bez zmian.
Pierwszy skan ustala kolejność. Identyczne odczyty liczą się raz. Sprzeczne lokalizacje także obcego ID, duplikaty manifestu, nieznane filie i wadliwe ID powodują wyjątek argumentu. Braki sortowane ordinal. Brak obliczeń wielkości liczbowych. Unknown i Incompatible zwracają null zamiast planu przed walidacją.

## Weryfikacja z katalogu worktree
SDK 10.0.404. Kopie modelu i CargoFit zgodne bajtowo. Offline.cs zawiera odpowiedniki metod testowych z asercjami Verify z Program.cs, bez uruchamiania NUnit.
~~~powershell
dotnet build artifacts/codex-g96-b7211-s25/proba -c Release
dotnet run --project artifacts/codex-g96-b7211-s25/proba -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
build.log — 0 błędów, 0 ostrzeżeń. offline.log — PASS 7/7, 48/48 asercji. gis.log — 77/77 w 129,50 s.
Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider przy odbiorze fali uruchamia EditMode i potwierdza w XML 7 przypadków Game.Tests.EditMode.B7211Tests.
