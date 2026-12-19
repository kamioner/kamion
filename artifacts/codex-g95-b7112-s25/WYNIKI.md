# B-7112 | codex-g95-b7112-s25
Baza a259c2330356ea391f0c734f54321033086fa007 bez modelu i testów B-7112. SHA kodu z NUnit 4bb6cb2f5edddb7c7fff28ecf826d89460124547.
Dodano Gameplay/KilnTileCracks.cs i Tests/EditMode/B7112Tests.cs pod game/Assets/_Project oraz oba .meta z unikalnymi GUID.
WORKING_VALUE dla manifestu z,a,Z,A,B,b,unused. Przed przewozem b,a,B,A (4), po z,b,Z,B (4). Nowe Z,z (2), wcześniejsze B,b (2), znikające A,a (2). Identyczne protokoły dają 0 nowych i 0 znikających.
Założenia: manifest niepusty, protokoły mogą być puste. Duplikaty w każdym zbiorze, ID null, puste, z białymi znakami na brzegach lub spoza manifestu skutkują ArgumentException lub jej podtypem. Unknown i Incompatible zwracają null zamiast raportu przed walidacją. Brak pól liczbowych i sumowania. ID ordinal.
.NET SDK 10.0.404, C# 9. offline.log PASS 86 048 asercji (4096 par podzbiorów sześciu ID × 3 przebiegi × 7 kontroli + 8 kontroli CargoFit + 24 błędy danych). Niezależny program używa masek bitowych. build.log kompilacja Game.Tests.EditMode.B7112Tests (13 przypadków, lokalny NUnit 3.14.0), 0 błędów i ostrzeżeń. gis.log 77/77 PASS w 133,77 s.
Komendy z katalogu worktree
~~~powershell
dotnet run --project artifacts/codex-g95-b7112-s25/proba -c Release
dotnet build artifacts/codex-g95-b7112-s25/CompileTests.csproj -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
BACKLOG-S90 nieobecny. Bez zmian wizualnych, Unity, visual-qa i build_world. Unity UNVERIFIED. Lider po integracji i zajęciu slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 13 przypadków w XML.
