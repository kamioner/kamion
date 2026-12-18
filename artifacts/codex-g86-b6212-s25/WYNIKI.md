# B-6212 · Częściowy odbiór

Gałąź codex-g86-b6212-s25. SHA kodu z testami 807ef89393344331a9db70afe468722d002a9278.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoReceipt i B6212Tests, 0 przypadków tej klasy. Brak bazowego pomiaru GIS.
Po zmianie Game.Tests.EditMode.B6212Tests w .NET SDK 10.0.404, NUnit 3.14.0, C# 9 — 11/11 przypadków, 102 asercje, 0 pominiętych. GIS 77/77 w 157,17 s.

Dane WORKING_VALUE, kolejno przyjęte, odmówione i nierozliczone
- Z przed odbiorem 12 kartonów, po odbiorze 5 + 5 + 2 = 12. Odmowy obejmują 2 za opakowanie i 3 za temperaturę.
- a przed odbiorem 4, po odbiorze 0 + 0 + 4 = 4. Razem 16 przed i po. Dwa wywołania zachowują wejścia i kolejność ordinal Z, a.
- int.MaxValue rozliczono dokładnie. Dodatkowy karton lub obce ID unieważniają cały dokument, 0 zwróconych pozycji.
- Brak deklaracji daje Unknown, pojedyncza cecha Incompatible, obie Compatible. Blokada poprzedza walidację.
- Przyjęto niepustą dostawę z unikalnymi ID bez skrajnych spacji, dodatnie ilości i powód tylko dla odmowy. Pusta lista decyzji pozostawia całość nierozliczoną.

Pliki gry pod game/Assets/_Project obejmują Gameplay/GelatoReceipt.cs i Tests/EditMode/B6212Tests.cs wraz z .meta. Oba nowe GUID występują po razie w game. Poza grą zmieniono STATUS.md i dodano dowody w tym katalogu. Kopie w proba obejmują również niezmieniony CargoFit.

## Powtórzenie z katalogu worktree (pakiety w lokalnej pamięci NuGet)

~~~powershell
$a='artifacts/codex-g86-b6212-s25'
dotnet test "$a/proba/Receipt.csproj" -- NUnit.TestOutputXml=. | Tee-Object "$a/dotnet.log"
Copy-Item "$a/proba/bin/Debug/net10.0/Receipt.xml" $a
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py 2>&1 | Tee-Object "$a/gis.log"
~~~

Dowody w tym katalogu to dotnet.log, Receipt.xml (.NET) i gis.log. Unity UNVERIFIED zgodnie z D107. Bez build_world, zmian wizualnych i integracji. Lider po integracji fali uruchamia pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 i sprawdza 11 przypadków klasy w XML Unity.
