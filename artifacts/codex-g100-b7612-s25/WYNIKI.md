# B-7612 · codex-g100-b7612-s25
Baza 4e1b3ce63ae3592fc161e1c07a7bf7ea393a5a06 bez modelu i testów tej karty.
SHA kodu i testów 9d14df73d1ce93139abd1c4d9fc6b0898686e5fd.
Dodano Gameplay/PuzzleDepotSpare.cs i Tests/EditMode/B7612Tests.cs pod game/Assets/_Project oraz oba .meta. Każdy GUID występuje raz w game.

## Dane WORKING_VALUE i wyniki
Kolejność listy określa wpływ. Pozycje od 1, rewizja jako ID. Jedna definicja z ilością na klucz w zapasie i w każdym zgłoszeniu.
D/R przed wysyłką ma po jednej sztuce pozycji 1 i 2. Z żąda 1,2,3 i odpada bez pobrania. Y otrzymuje 1, A już jej nie dostaje. Po wysyłce stan wynosi 0 i 1. Wejście bez zmian.
Drugi test zaczyna z D/R/1 = 0, D/R/2 = long.MaxValue, d/R/1 i D/r/1 po 1. Po dwóch odmowach i pełnej wysyłce zostaje tylko 1 sztuka D/r/1.
Błędne definicje powodują ArgumentException. Unknown i Incompatible zwracają null zamiast wyniku.

## Odtworzenie offline w PowerShell
SDK 10.0.404, C# 9, NUnit 3.14.0. Game.Tests.EditMode.B7612Tests — 5/5 przypadków, 21 asercji. Log offline.log. Budżety GIS 77/77, log gis.log.
~~~powershell
$a = 'artifacts/codex-g100-b7612-s25'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/PuzzleDepotSpare.cs,game/Assets/_Project/Tests/EditMode/B7612Tests.cs "$a/proba"
dotnet test "$a/proba" --logger 'console;verbosity=normal'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Unity UNVERIFIED według D107. Bez build_world i visual-qa. Lider przy odbiorze fali sprawdza 5 przypadków klasy w XML EditMode.
