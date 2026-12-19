# B-6702 · codex-g91-b6702-s25
Przed (1d4ce4c97ddf42ecb3fc5b4d9f75a45ec0404102) brak modelu i 0 przypadków B6702. BACKLOG-S86 nieobecny.
Po (SHA kodu e15e1d968f88b60aeabd419a1c580a6031497481) dodano Gameplay/BowlingPanelLot.cs i Tests/EditMode/B6702Tests.cs pod game/Assets/_Project oraz oba .meta z unikalnymi GUID.
Game.Tests.EditMode.B6702Tests — 6/6 offline, 46 asercji, 0 błędów (.NET SDK 10.0.404, NUnit 3.14.0, offline.log). Budżety GIS 77/77 w 110,75 s (budzet.log).

## Dane i wyniki WORKING_VALUE
- Tor 1000 mm, A 2×600, B 5×340, C 3×250. Wybrano 3×340 = 1020 mm, naddatek 20 mm. Zapas wejściowy pozostaje bez zmian.
- Tor 1000 mm, a 2×500 i Z 4×250. Obie serie dają 0 mm naddatku. Wygrywa Z ordinal także po odwróceniu kolejności.
- Tor 1000 mm, A 1×600, B 1×400, C 0×1000. Infeasible mimo sumy 1000 mm. Pusty magazyn również Infeasible.
- InvalidData dla braku listy, niedodatnich długości, pustego lub powtórzonego ID i ujemnego zapasu. Unknown i Incompatible bez statusu operacji i wyboru.
- Długości wejściowe i zapas typu int. Dla 2147483647 mm dwa panele po 2147483646 mm dają 4294967292 mm w long.

## Odtworzenie w PowerShell z katalogu worktree
~~~powershell
$p = 'artifacts/codex-g91-b6702-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/BowlingPanelLot.cs,game/Assets/_Project/Tests/EditMode/B6702Tests.cs $p
dotnet run --project $p -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Unity UNVERIFIED według D107. Bez Unity, build_world i visual-qa. Lider uruchamia zbiorczy EditMode i potwierdza 6 przypadków w XML Unity. XML w offline.log pochodzi z .NET.
