# B-6004 · codex-g84-b6004-s25

SHA kodu i testów 168bbc6163b66a0d4428b52edb995792fdbd9f12. Przed zmianą (64c81ca48dd53cebe6499b38e6489cba8b44a4dd) brak modelu i przypadków B6004. BACKLOG-S79 niedostępny.
Po zmianie Game.Gameplay.BilliardPocketStock i Game.Tests.EditMode.B6004Tests oraz dwa unikalne .meta. Jedno zamówienie, brak sortowania. Limit 0 jest poprawny. Unknown i Incompatible zachowują zapas i pomijają obliczenia braków. Przy Compatible błędne dane zgłaszają wyjątek. Popyt liczony w Int64.

WORKING_VALUE · receptura 2 boczne i 4 narożne. Pary w kolejności boczne/narożne.

| Przed | Limit | Pakiety | Po | Braki do limitu |
|---|---:|---:|---|---|
|10/21|3|3|4/9|0/0|
|5/11|4|2|1/3|3/5|
|2/16|4|1|0/12|6/0|
|8/3|4|0|8/3|0/13|
|8/16|4|4|0/0|0/0|
|8/16|0|0|8/16|0/0|

.NET SDK 10.0.404, osobna próba na kopiach modelu i CargoFit, 59/59 asercji (offline.log). GIS 77/77 (gis.log).

~~~powershell
dotnet run --project artifacts/codex-g84-b6004-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED według D107. Bez build_world i visual-qa. Lider przy odbiorze fali po zajęciu slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza w XML 16 przypadków Game.Tests.EditMode.B6004Tests.
