# B-7105 · Prześwit nad reliefem
Gałąź codex-g95-b7105-s25. SHA kodu i testów da8dfa056c5aaf1a73cf4342ac5479e8c69ef69e. Próba 98a6bad7a5.
Przed (a259c2330356ea391f0c734f54321033086fa007) brak modelu i 0 przypadków B7105. Brak wyniku bazowego przydziału.
Po zmianie Game.Gameplay.KilnTileRelief.Assign zwraca cały plan albo zero par. Unknown i Incompatible dają null zamiast planu.
Pliki gry to Gameplay/KilnTileRelief.cs i Tests/EditMode/B7105Tests.cs pod game/Assets/_Project oraz oba .meta z unikalnymi GUID. Poza grą STATUS.md i niniejsze dowody.
Przyjęto wysokość z reliefem plus luz na kafel. Pusta lista kafli to InvalidData, brak komór to NoSpace. ID bez skrajnych spacji, unikalne osobno dla obu typów.
Dane WORKING_VALUE w mm. Kafle low 18+0 i high 15+5, wolne komory 30, 19, 20 i zajęta 20. Wynik high→20, low→19. Dla 20+0 i 18+1 przy 20 i 18 wynik NoSpace, 0 par, komora 20 nadal dostępna.
SDK 10.0.404 skompilował kopie modelu, CargoFit i Game.Tests.EditMode.B7105Tests (6 przypadków). OfflineChecks powtarza ciała metod bez atrybutów z licznikiem asercji. offline.log potwierdza 6/6 PASS, 65 asercji. budget.log potwierdza 77/77 PASS w 136,21 s.

~~~powershell
dotnet run --project artifacts/codex-g95-b7105-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

BACKLOG-S90 nieobecny. Bez build_world, Unity i renderów. Unity UNVERIFIED według D107. Lider przy odbiorze fali uruchamia po zajęciu slotu `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza 6 przypadków w XML.
