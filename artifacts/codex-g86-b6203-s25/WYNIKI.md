# B-6203 · GelatoStacks
Gałąź codex-g86-b6203-s25. SHA kodu z testami be5f45a900677a6bca5fdef49132e2c25eb7974a.
Przed e578c46ac8799e7242e428e2ec0acaf1656a4dfd nie zawierał modelu ani testów B-6203 (0 przypadków, brak wyniku porównawczego).
Po zmianie w game/Assets/_Project dodano Gameplay/GelatoStacks.cs i Tests/EditMode/B6203Tests.cs oraz oba .meta. Poza grą zmieniono STATUS.md i dodano dowody.
Game.Tests.EditMode.B6203Tests ma 15 przypadków. Próba .NET 10.0.404 na kopiach CargoFit i GelatoStacks odtwarza treść asercji przez object.Equals bez NUnit. PASS 15/15, 76 asercji (offline.log).
Dane WORKING_VALUE: 13 kartonów po 100 g, 4 na warstwę 200 mm, podstawa 100 mm i 100 g, limit 500 mm i 900 g. Wynik ordinal dla [a,Z,b] to Z 8 szt. (500 mm, 900 g), a 5 szt. (500 mm, 600 g). Obie mają 2 warstwy.
Przy 499 mm lub 899 g pojemność spada do 1 warstwy, przy 299 mm lub 499 g do 0. Przyjęto identyczne palety i wymóg pojemności co najmniej jednej pełnej warstwy nawet dla jednego kartonu. Niedobór palet nie daje częściowego planu.
Komendy z katalogu worktree
```powershell
pwsh -File artifacts/codex-g86-b6203-s25/proba/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
GIS 77/77 PASS w 155,62 s (gis.log). Bez Unity, visual-qa, build_world i integracji. Unity UNVERIFIED do zbiorczego odbioru D107. Lider sprawdza 15 przypadków klasy w XML EditMode.
