# B-5604 · Skrzynia na barierki

Gałąź codex-g80-b5604-s25. SHA kodu z testami 162152b9f116f068f4056ccdb23abddb494d7be1. Model w 3a181fe7da, próba w c303c4b49c.

Przed zmianą (955a93a1106eeeaababef8d927610491f18aeaeb) brak StandRailCrate i B5604Tests, 0 przypadków karty. Po zmianie dodano Gameplay/StandRailCrate.cs i Tests/EditMode/B5604Tests.cs pod game/Assets/_Project wraz z dwoma .meta (unikalność w guid.log), STATUS.md uzupełniony. Dowody i projekt konsolowy w katalogu raportu.

## Dane i wyniki WORKING_VALUE

Pakiet 1000 × 400 × 200 mm, 5000 g, luz 10 mm z każdej strony. Przy limicie 5000 g wnętrze A 1020 × 420 × 220 mm pasuje bez obrotu. Skrócenie dowolnego wymiaru o 1 mm lub limit 4999 g daje NoFit. W konkurencji z A o wysokości 221 mm wygrywa Z 420 × 1020 × 220 mm po obrocie o 90°. Przy równej objętości Z przed a według ID ordinal. Dwie orientacje tej samej skrzyni dają pierwszeństwo ustawieniu prostemu.

Pusty katalog oznacza NoFit. Brak katalogu, niepoprawne lub powtórzone ID, niedodatnie wymiary, masa lub limit, ujemny luz i przepełnienie wymiaru z luzem (Int32) lub objętości (Int64) oznaczają InvalidData. Unknown i Incompatible kończą dobór przed walidacją bez wyniku operacji.

## Odtworzenie z katalogu worktree w PowerShell

~~~powershell
$p = 'artifacts/codex-g80-b5604-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/StandRailCrate.cs $p
Get-Content game/Assets/_Project/Tests/EditMode/B5604Tests.cs -Encoding utf8 | Where-Object { $_.Trim() -notin 'using NUnit.Framework;', '[Test]' } | Set-Content "$p/Offline.cs" -Encoding utf8
dotnet run --project $p -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

.NET SDK 10.0.404, offline.log — 10/10 przypadków, 97 asercji. Program.cs wykonuje kopie metod z własnymi AreEqual i IsNull. GIS w gis.log — 77 zaliczonych w 106,07 s.

Unity UNVERIFIED według D107. Lider uruchamia Game.Tests.EditMode.B5604Tests w zbiorczym EditMode i potwierdza 10 wyników w XML. Bez Unity, visual-qa, build_world i integracji z grą. D102 bez zmian.
