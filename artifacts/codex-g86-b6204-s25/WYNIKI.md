# B-6204 · Gotowość chłodni
Gałąź codex-g86-b6204-s25. SHA kodu z testami 3f22966ef553f3100ff176275115ac18f4d3aa19. Model a8b062bd6f.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak obu plików C#, 0 przypadków B-6204 i brak wyniku dla danych próby.
Po zmianie dodano game/Assets/_Project/Gameplay/GelatoPrecool.cs i game/Assets/_Project/Tests/EditMode/B6204Tests.cs z osobnymi .meta. Każdy GUID występuje raz. Uzupełniono STATUS.md.
Model przyjmuje nieujemne minuty, dodatni czas i unikalne niepuste ID pomiarów (ordinal). Pusta historia daje Infeasible. Błędny ogon unieważnia wynik. Dodawanie dopiero po sprawdzeniu długości serii wyklucza przepełnienie.
Dane WORKING_VALUE dla obu cech, zakres od −200 do −180 dziesiątych °C, cel 5 minut.
- [1438,1440) przy −200 i [1440,1448) przy −180 dały dwukrotnie 1443 bez zmiany wejścia.
- Przy −190 od 0 do 4, luce [4,5) i końcu 9 brak gotowości. Po wydłużeniu do 10 wynik 10. Zamiast luki −201 albo −179 również resetuje serię.
- Przy końcu long.MaxValue ostatnie 5 minut wystarcza, 4 nie. Null i nieznany bit dają Unknown, pojedyncze cechy Incompatible. Operacja pominięta.
.NET SDK 10.0.404, offline.log, 26 wywołań, 99/99 asercji. Kopie trzech źródeł zgodne SHA-256. NUnit tylko skompilowano. Program.cs wykonuje osobne asercje. GIS 77/77 w 150,63 s (gis.log).
Komendy z katalogu worktree
```powershell
dotnet run --project artifacts/codex-g86-b6204-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
Unity UNVERIFIED. Bez build_world, renderów i integracji. Lider po zajęciu slotu w zbiorczym odbiorze fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza w XML 20 przypadków Game.Tests.EditMode.B6204Tests.
