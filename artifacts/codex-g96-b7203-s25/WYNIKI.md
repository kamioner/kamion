# B-7203 · Paczki szprych
Gałąź codex-g96-b7203-s25. SHA kodu 9b2715766451aacd43f82303248e07a17b101052.
Przed a259c2330356ea391f0c734f54321033086fa007 brak modelu i 0 przypadków B7203. Po zmianie VeloPartsSpokes.cs oraz B7203Tests.cs z nowymi .meta.
Game.Tests.EditMode.B7203Tests ma 7 przypadków. Offline 7/7 i 76/76 asercji, SDK 10.0.404, C# 9 checked, 0 błędów i ostrzeżeń. Checks.cs to kopia bez importu NUnit i atrybutów Test, Program.cs liczy asercje. Logi dotnet.log i gis.log (77/77 GIS).

Dane WORKING_VALUE. Przed pakowaniem Z potrzebuje 9 szt. 280 mm oraz 2+4 szt. 300 mm, a filia a potrzebuje 4 szt. 300 mm. Po pakowaniu Z dostaje 2×8 i 1×10, zostaje 7 i 4 szt. Filia a dostaje 1×10, zostaje 6. Dwie identyczne strony po 10 dają 2 paczki po 10 bez reszty.
Przyjęto globalne ID koła i jedną dodatnią wielkość paczki na długość. Brak długości daje Infeasible, duplikaty i przepełnienie InvalidData. Puste zamówienie jest poprawne. CargoFit blokuje przed walidacją.

Komendy z katalogu worktree
~~~powershell
$p='artifacts/codex-g96-b7203-s25/proba'
dotnet build $p -c Release
dotnet "$p/bin/Release/net10.0/proba.dll"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
BACKLOG-S91.md nieobecny. Bez Unity, visual-qa i build_world. Unity UNVERIFIED. Lider przy odbiorze fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 7 przypadków w XML.
