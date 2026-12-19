# B-7311 · Kursy na zaplecze
Gałąź codex-g97-b7311-s25, SHA kodu a5573b86d1e6f0178b9513acf3e5018e6cb497cc.
Przed (4e1b3ce63a) brak modelu i klasy testowej, 0 przypadków B-7311.
Po zmianie dodano Gameplay/BalloonMeetShuttle.cs i Tests/EditMode/B7311Tests.cs pod game/Assets/_Project oraz dwa .meta z unikalnymi GUID.
Game.Tests.EditMode.B7311Tests ma 7 przypadków. Próba .NET SDK 10.0.404 wykonała 44/44 asercje w 7/7 odpowiednikach bez runnera Unity. Kopie modelu i CargoFit zgodne SHA-256 z kodem gry.
Dane WORKING_VALUE dla 2 miejsc i 10 g dały z(7) | a(4), A(1) | b(2), czyli 3 kursy o masach 7, 5 i 2 g.
Przy limicie long.MaxValue suma (limit − 1) + 1 weszła do pierwszego kursu, kolejny gram do drugiego. Paleta 11 g przy 10 g daje Infeasible bez planu.
Pusta kolejka daje 0 kursów. Błędne dane mają pierwszeństwo przed niewykonalnością po przejściu CargoFit. Unknown i Incompatible nie zwracają wyniku.
Komendy z katalogu worktree i logi dotnet.log oraz pytest.log (77/77 w 112,96 s)
```powershell
dotnet run --project artifacts/codex-g97-b7311-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
Unity UNVERIFIED. Bez build_world i visual-qa. Lider przy odbiorze fali powinien sprawdzić 7 przypadków klasy w XML EditMode.
