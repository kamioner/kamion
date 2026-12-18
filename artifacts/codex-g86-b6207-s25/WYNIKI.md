# B-6207 · codex-g86-b6207-s25
Przed (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoStops, brak wyniku odniesienia.
Po (SHA kodu i testów b1b1e9fa1233f4b011c629c504b956d97db94e44) dodano Gameplay/GelatoStops.cs i Tests/EditMode/B6207Tests.cs z dwoma unikalnymi .meta w game/Assets/_Project.
Kopie modelu i CargoFit zgodne SHA-256 z plikami gry. SDK 10.0.404, C# 9, 0 błędów i 0 ostrzeżeń.
Game.Tests.EditMode.B6207Tests ma 6 przypadków. Konsolowy odpowiednik Checks.cs bez NUnit z licznikiem Equal w Program.cs przeszedł 6/6 i 63/63 asercji (offline.txt).
WORKING_VALUE — start 1430, odcinki 8 i 4, okna [1445,1450) i [1440,1456), obsługa 5 i 2. Przyjazdy 1438 i 1454, oczekiwanie 7 i 0, końce 1450 i 1456, spóźnienie 0.
WORKING_VALUE — start 0, B/Z/A, odcinki 0/2/1, zamknięcia 4/8/8, obsługa 4/3/2. Końce 4/9/12, pierwszy Z o 1 min za późno.
Założenia — trasa niepusta w kolejności odcinków, obsługa dodatnia, ID ordinal bez skrajnych spacji. Błąd danych w dalszej części unieważnia cały wynik.
## Powtórzenie z katalogu worktree
~~~powershell
dotnet build artifacts/codex-g86-b6207-s25/proba -c Release
dotnet run --project artifacts/codex-g86-b6207-s25/proba -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
GIS 77/77 w 171,35 s (gis.txt). Bez zmian wizualnych, build_world i integracji.
Unity UNVERIFIED. Lider uruchamia zbiorczy EditMode według D107 i sprawdza 6 przypadków klasy w XML.
