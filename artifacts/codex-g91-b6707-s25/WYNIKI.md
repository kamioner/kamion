# B-6707 · Wjazd do zaplecza

Gałąź codex-g91-b6707-s25. SHA kodu i testów 354d1697a218f3665a28836680092fa8c1ea3146.
Przed (9abf4deb5798d187807e83717a053593b2645ec3) brak modelu i 0 przypadków B6707Tests, bez wyniku odniesienia. BACKLOG-S86.md nieobecny.
Po zmianie w game/Assets/_Project dodano Gameplay/BowlingDoorPassage.cs i Tests/EditMode/B6707Tests.cs oraz ich .meta. Oba nowe GUID sprawdzone w game/Assets.
Dowody w tym katalogu obejmują STATUS.md, proba (kopie źródeł, Program.cs i proba.csproj), test.log i budgets.log.

## Wynik offline

.NET SDK 10.0.404, lokalna biblioteka NUnit 3.14.0. Program konsolowy wywołał metody na kopii Game.Tests.EditMode.B6707Tests. PASS 8/8, 34 wywołania asercji (kolejno 4 + 5 + 2 + 2 + 8 + 6 + 5 + 2). Budżety GIS 77/77 w 130,34 s.

WORKING_VALUE w mm. Skrzynia 900 × 600 × 1500, luz 20 z każdej strony i 10 nad skrzynią. Brama 940 × 1510 pozwala jechać prosto. Dodanie drugiej 640 × 1510 wymusza obrót o 90° przed pierwszą. Przy 640 × 1509 brama jest za niska, przy 639 × 1510 za wąska.
Gdy pasują obie orientacje, pozostaje początkowa. Pierwszą przeszkodę wyznacza kolejność trasy, przy obu brakach w tej samej bramie raportowana jest wysokość. ID porównywane ordinal. Błędne dane przy Compatible powodują wyjątek argumentu. Unknown i Incompatible kończą ocenę bez wyniku geometrii.

## Powtórzenie z katalogu worktree

~~~powershell
$a = 'artifacts/codex-g91-b6707-s25'
$g = 'game/Assets/_Project'
Copy-Item $g/Gameplay/CargoFit.cs,$g/Gameplay/BowlingDoorPassage.cs,$g/Tests/EditMode/B6707Tests.cs $a/proba
dotnet run --project $a/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
git diff --check 9abf4deb HEAD
~~~

Unity UNVERIFIED według D107. Bez Unity, build_world i visual-qa. Lider przy odbiorze fali sprawdza w XML EditMode komplet 8 przypadków Game.Tests.EditMode.B6707Tests.
