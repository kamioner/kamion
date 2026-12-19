# B-7710 — pozostałość po poprzednim kursie

SHA kodu i testów 4fc60e1b7913f5079cbf3480a38fdd9efbd2159f. Baza 4e1b3ce63ae3592fc161e1c07a7bf7ea393a5a06 nie zawierała modelu ani testów B-7710.
Dodano game/Assets/_Project/Gameplay/CulletResidue.cs oraz game/Assets/_Project/Tests/EditMode/B7710Tests.cs i ich .meta. Oba GUID występują po jednym razie w game. Aktualizowano STATUS.md.

.NET SDK 10.0.404, NUnit 3.14.0, Game.Tests.EditMode.B7710Tests — 21/21, 71 wykonanych asercji (10 × 4 + 5 sprawdzeń grama mniej + 6 × 2 + 4 × 3 + 2). Log test.log. Budżety GIS 77/77, gis.log.

## Dane WORKING_VALUE i wyniki
| Resztki przed (g) | Zasyp (g) | Limit ppm | Usunąć (g) | Resztki po / mieszanka (g) |
|---:|---:|---:|---:|---:|
|17|9990|1000|7|10 / 10000|
|17|9989|1000|8|9 / 9998|
|17|9990|0|17|0 / 9990|
|10|9990|1000|0|10 / 10000|

W pierwszym wierszu po usunięciu 6 g udział 11/10001 przekracza 1000 ppm. Model porównuje dokładne iloczyny i zostawia największą dopuszczalną całkowitą liczbę gramów. Sprawdzono także long.MaxValue. Przyjęto, że kurs wymaga dodatniego zasypu. Zero oznacza Infeasible, ujemne masy i limit poza 0–1 000 000 oznaczają InvalidInput. CargoFit ma pierwszeństwo. Model przyjmuje wyłącznie skalary, bez ID, definicji i zdarzeń.

## Odtworzenie w PowerShell z katalogu worktree
~~~powershell
$p = 'artifacts/codex-g101-b7710-s25/proba'
$g = 'game/Assets/_Project'
Copy-Item "$g/Gameplay/CargoFit.cs","$g/Gameplay/CulletResidue.cs","$g/Tests/EditMode/B7710Tests.cs" $p
dotnet restore $p --source "$HOME/.nuget/packages"
dotnet test $p --no-restore --logger 'console;verbosity=detailed'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED według D107. Lider uruchamia zbiorcze EditMode i potwierdza w XML 21 przypadków klasy Game.Tests.EditMode.B7710Tests. Bez build_world, visual-qa i integracji z grą.
