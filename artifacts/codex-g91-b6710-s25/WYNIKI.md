# B-6710 · Kolejność rozładunku
Gałąź codex-g91-b6710-s25. SHA kodu z testami f94feced08b48e53c5864d371efaaa26937b079f. Model d8818d0ab9.
Przed (37763f819c53b61468c4d854f5ff708bc37cb841) brak modelu i 0 przypadków B6710. Wynik rozładunku niedostępny.
Po zmianie Game.Gameplay.BowlingStopAccess.Check sprawdza CargoFit, cały manifest i dostęp od góry bez zmiany wejść.
Pusta trasa lub brak stosów oznacza InvalidData. Pojedynczy pusty stos i postój bez dostaw są dozwolone.
Zmiany gry obejmują Gameplay/BowlingStopAccess.cs i Tests/EditMode/B6710Tests.cs pod game/Assets/_Project oraz oba nowe .meta. GUID unikalne w game.
## Próba offline
.NET SDK 10.0.404, NUnit 3.14.0, Game.Tests.EditMode.B6710Tests. PASS 14/14, 85 asercji (21 wywołań Expect po 4 i 1 porównanie kolekcji). Log test.log.
Kopie modelu, CargoFit i testów w proba zgodne z oryginałami według SHA-256. GIS 77/77 PASS w 108,80 s, log gis.log.
Dane WORKING_VALUE dla trasy Z → B → A → C, od góry, zapis ID/sala
- [p/Z,P/Z,b/B], [q/Z,c/C], [] → Clear.
- [1/C,2/A], [3/Z,4/B,9/C,5/A,6/B] → dwukrotnie Blocked na B przez 9.
- [a/C,1/Z], [X/A,0/B,2/Z] → na Z przeszkoda X w obu kolejnościach stosów (ordinal).
- Duplikaty i nieznane sale → InvalidData. Unknown i Incompatible → brak wyniku operacji.
## Polecenia z katalogu worktree
~~~powershell
dotnet test artifacts/codex-g91-b6710-s25/proba/Probe.csproj --logger 'console;verbosity=normal'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Unity UNVERIFIED (D107). Bez build_world i visual-qa. Lider uruchamia zbiorczy EditMode i potwierdza 14 przypadków w XML.
