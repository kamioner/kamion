# B-6504 · Krzesła dla widzów
Gałąź codex-g89-b6504-s25. SHA kodu i testów c16b59cbceeee74c3235b527e5c3bf7ace128732.
Przed (fc8c2f65468c7e60de0f13327dc1085e49668ffa) brak CinemaSeats i B6504Tests, 0 przypadków karty, brak wyniku do porównania.
Po zmianie w game/Assets/_Project dodano Gameplay/CinemaSeats.cs i Tests/EditMode/B6504Tests.cs oraz oba .meta. Każdy GUID występuje raz. Uzupełniono STATUS.md.
Game.Gameplay.CinemaSeats.Calculate przyjmuje zagregowane liczby, bez list i ID. Ujemne liczby lub niedodatnia pojemność powodują ArgumentOutOfRangeException przed oceną CargoFit. Unknown i Incompatible zwracają null zamiast planu. Sumowanie w long.

| WORKING_VALUE rezerwacje + rezerwa − sprawne lokalne | pojemność | dowóz | stosy | ostatni |
|---|---:|---:|---:|---:|
|50 + 5 − 32|10|23|3|3|
|50 + 5 − 35|10|20|2|10|
|50 + 5 − 55 lub 60|10|0|0|0|
|0 + 1 − 0|10|1|1|1|
|2147483647 + 2147483647 − 0|1|4294967294|4294967294|1|

.NET SDK 10.0.404, NUnit 3.14.0, Game.Tests.EditMode.B6504Tests. Offline 16/16, 50 asercji (6×5 + 5×2 + 4×2 + 1×2), w tym powtarzalność. Log offline.log. Budżety GIS 77/77 w 110,47 s, log gis.log.
Komendy z katalogu worktree

~~~powershell
$p='artifacts/codex-g89-b6504-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/CinemaSeats.cs,game/Assets/_Project/Tests/EditMode/B6504Tests.cs $p
dotnet test $p --logger 'console;verbosity=normal'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED. Lider uruchamia zbiorczy EditMode i potwierdza 16 przypadków w XML. Bez Unity, build_world i visual-qa zgodnie z kartą. Brak zmian wizualnych. BACKLOG-S84.md nieobecny na gałęzi.
