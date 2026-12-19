# B-6705 · Buty na otwarcie
Gałąź codex-g91-b6705-s25. SHA kodu i testów b54a80f07ae33b6b8b8869fd2c847b0ad231eb0f.
Przed zmianą (dfc84b491579595172e8c82149e1f1412a779f70) brak modelu i przypadków B6705. Po zmianie 1 model, 5 przypadków Game.Tests.EditMode.B6705Tests, 2 unikalne GUID.
Pliki w game/Assets/_Project to Gameplay/BowlingShoePairs.cs i Tests/EditMode/B6705Tests.cs oraz ich .meta.

## Próba WORKING_VALUE
|ID|Zamówione|Lewe przed|Prawe przed|Pary po|Brak par|Lewe po|Prawe po|
|---|---:|---:|---:|---:|---:|---:|---:|
|40|3|4|6|3|0|1|3|
|41|4|5|2|2|3|3|0|
|42|2|0|0|0|2|0|0|
|43|0|1|2|0|0|1|2|

Brak wpisu oznacza zero. Jeden wpis na ID w każdym zestawie. Wyniki w kolejności ordinal. Minimum i odejmowanie bez sumowania zabezpieczają zakres do long.MaxValue. Błędne dane zgłaszają wyjątek, Unknown i Incompatible zwracają null zamiast bilansu.

## Odtworzenie z katalogu worktree
~~~powershell
dotnet run --project artifacts/codex-g91-b6705-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
SDK 10.0.404, kopie CargoFit i BowlingShoePairs, odpowiedniki metod testowych bez NUnit z własnym licznikiem. offline.log potwierdza 5/5 i 75 asercji. gis.log potwierdza 77/77 w 119,74 s.
Unity UNVERIFIED zgodnie z D107. Lider uruchamia EditMode dla Game.Tests.EditMode.B6705Tests w odbiorze fali i sprawdza 5 wyników w XML. Bez build_world i zmian wizualnych.
