# B-6006 · Ramy w skrzyni
Gałąź codex-g84-b6006-s25. SHA kodu i testów 4ff7661dbbabea2524ce50ccb7bb6b6c3b44789b.
Przed zmianą (64c81ca48dd53cebe6499b38e6489cba8b44a4dd) brak modelu i przypadków B6006, wynik pakowania niedostępny.
Po zmianie Game.Gameplay.BilliardFrameNest.Pack liczy w O(1). Zmienione pliki gry to Gameplay/BilliardFrameNest.cs i Tests/EditMode/B6006Tests.cs oraz oba .meta pod game/Assets/_Project. Oba GUID występują po jednym razie w game.
Jednorodna partia o dodatniej liczności, wysokości i przyroście. ID bez skrajnych spacji. Dno i pokrywa nieujemne, suma powyżej wysokości oznacza InvalidData. Unknown i Incompatible blokują przed walidacją. Brak obliczeń oznacza luz null.
Dane WORKING_VALUE w mm, dno 10, pokrywa 20, pierwsza rama 100, przyrost 20.

| Skrzynia | Partia | Wolne przed | Załadowano | Luz po |
|---:|---:|---:|---:|---:|
|129|5|99|0|99|
|130|5|100|1|0|
|170|5|140|3|0|
|177|5|147|3|7|
|177|2|147|2|27|

.NET SDK 10.0.404, Release z kontrolą przepełnienia. 125/125 asercji offline, w tym porównanie z dokładaniem ram pojedynczo, skrajne int, błędy danych i bramka CargoFit. Log offline.log. Budżety GIS 77/77 w 108,82 s, gis.log.

## Odtworzenie w PowerShell z katalogu worktree
~~~powershell
$p='artifacts/codex-g84-b6006-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/BilliardFrameNest.cs,game/Assets/_Project/Gameplay/CargoFit.cs $p
dotnet run --project $p -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider przy odbiorze fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza w XML 23 przypadki Game.Tests.EditMode.B6006Tests.
