# B-6511 Przeniesienie pokazu

Gałąź codex-g89-b6511-s25. SHA kodu i testów 1f999368fabf135b8e7ae775aa229f494cd21557.
Przed (fc8c2f65468c7e60de0f13327dc1085e49668ffa) brak CinemaRain i przypadków B6511. BACKLOG-S84 nie był dostępny.
Po zmianie Game.Gameplay.CinemaRain.Select i Game.Tests.EditMode.B6511Tests (7 przypadków). Oba pliki .cs mają nowe .meta z unikalnymi GUID w game.

## Dane WORKING_VALUE i wynik
Wyjazd przy zamknięciu w minucie 1435, seans 1455, 80 miejsc, wide, deklaracja Pallets | Refrigeration.
Z 5 sal odpadają 3 (79 miejsc przy dojeździe 1 min, Wide zamiast wide, gotowość 1456).
Z 2 dopuszczalnych wygrywa B (8 min zamiast 9), przyjazd 1443, koniec montażu 1455.
Przy remisie B przed a ordinal. Czas po starcie daje NoHall. Błędne dane i przepełnienia dają InvalidData.
Unknown i Incompatible blokują wybór. Wymagane dodatnie pojemności, klucze bez skrajnych spacji.

## Odtworzenie z katalogu worktree
~~~powershell
dotnet new console -o artifacts/codex-g89-b6511-s25/proba --no-restore # tylko przy tworzeniu projektu
pwsh -NoProfile -File artifacts/codex-g89-b6511-s25/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
.NET SDK 10.0.404 Release, offline.log PASS 7/7, 66/66 asercji. Skrypt kopiuje CargoFit i model, usuwa import NUnit oraz atrybuty Test z kopii testów i wykonuje metody przez Program.cs z lokalnymi asercjami.
gis.log PASS 77/77 w 130,21 s. Bez Unity, visual-qa i build_world. Unity UNVERIFIED według D107.
Lider po integracji uruchamia zbiorcze EditMode (pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64) i sprawdza 7 przypadków klasy w XML.
