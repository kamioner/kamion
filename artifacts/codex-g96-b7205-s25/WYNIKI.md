# B-7205 · codex-g96-b7205-s25

Przed zmianą (b1597da884) brak modelu i testów B-7205, brak wyniku bazowego.
SHA kodu z testami a4b394bf53f2e95cff75c3cca7ea06dcb17e53c5.
Zmiany w Gameplay/VeloPartsChains.cs i Tests/EditMode/B7205Tests.cs oraz obu nowych .meta pod game/Assets/_Project.

Po zmianie dla jednego modelu zgodność po ID ordinal. ID rolek i partii spinek są unikalne w obrębie swojej listy.
Dane WORKING_VALUE dla 11 ogniw ze spinką, zgodność X, dodatkowe niezgodne zapasy x po 100 sztuk.

| Rolki przed cięciem | Zgodne spinki | Wynik |
|---|---:|---:|
|20 + 10|8|3|
|20 + 10|2|2|
|9 + 9|5|0|
|19 + 19|5|2|
|10 + 0|0|0|
|10 + 0|1|1|

Dla 2 ogniw i dwóch zapasów po int.MaxValue w każdej kategorii wynik 4294967294.
Brak zasobów daje zero, błędne dane wyjątek argumentu, Unknown i Incompatible werdykt bez liczby.

## Odtworzenie z katalogu worktree

~~~powershell
dotnet run --project artifacts/codex-g96-b7205-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

SDK 10.0.404, lokalna biblioteka NUnit 3.14.0. Kopie modelu, CargoFit i klasy NUnit skompilowane razem.
Program.cs wykonał niezależne asercje offline, 46/46 PASS (offline.log). GIS 77/77 PASS (gis.log).
Game.Tests.EditMode.B7205Tests ma 10 przypadków. Unity UNVERIFIED, lider uruchamia EditMode zbiorczo i sprawdza XML.
Bez Unity, build_world i visual-qa. Brak zmian wizualnych. BACKLOG-S91.md nieobecny.
