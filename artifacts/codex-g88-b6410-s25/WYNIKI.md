# B-6410 · Pakowanie nakładu
Gałąź codex-g88-b6410-s25. SHA kodu i testów 818e892932f0b5e3f30def5afbfa86ae6e08d1a9.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak BookCartons i B6410Tests, 0 przypadków karty. Po zmianie Game.Gameplay.BookCartons.Pack i 8 przypadków Game.Tests.EditMode.B6410Tests. Pliki w game/Assets/_Project/Gameplay/BookCartons.cs i Tests/EditMode/B6410Tests.cs oraz dwa unikalne .meta.
## Dane i wyniki WORKING_VALUE
11 książek po 200 g. Typ S ma tarę 100 g, limit 1100 g, 8 sztuk i stan 3. Pojemność 5, wynik 5+5+1, 3 kartony, tara 300 g, ostatni brutto 300 g. Przy stanie 1 typu L (potrzeba 2) i 0 XL nadal wygrywa S. Dla 16 po 50 g typ S daje 2 pełne po 500 g. Limit 100 g przy tarze 100 g daje Infeasible.
Przyjęto pełne wcześniejsze kartony, dodatni nakład, dopuszczalną zerową tarę i brak skrajnych spacji w ID. Pusta lista oznacza niewykonalność. Remis po liczbie i tarze rozstrzyga ID ordinal. Dla int.MaxValue sztuk po 1 g i tary int.MaxValue − 1 wynik tary wynosi 4611686011984936962 g.
## Odtworzenie z katalogu worktree
~~~powershell
$p = 'artifacts/codex-g88-b6410-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/BookCartons.cs $p
dotnet build "$p/Probe.csproj" -c Release
dotnet run --no-build -c Release --project "$p/Probe.csproj"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
SDK 10.0.404, offline.log — 0 błędów, 0 ostrzeżeń, 56/56 asercji w 8 metodach konsolowych odpowiadających NUnit. gis.log — 77/77 w 368,19 s.
Unity UNVERIFIED. Bez build_world i visual-qa. Lider uruchamia zbiorczo pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 8 przypadków klasy w XML.
