# B-7109 · codex-g95-b7109-s25
SHA kodu i testów 2b2f5f266d5c0ffa2d1b3b2caad87fa1563e44fd. Przed a259c2330356ea391f0c734f54321033086fa007 brak modelu i przypadków B7109, brak wyniku odniesienia.
Po zmianie w game/Assets/_Project dodano Gameplay/KilnTileDoor.cs i Tests/EditMode/B7109Tests.cs oraz ich .meta. Każdy GUID występuje raz w śledzonych meta gry.
Przyjęto dwa poziome limity otworu i stały pionowy prześwit, wszystkie obowiązkowe w mm. Równość dozwolona. Porównania bez sum i iloczynów.
WORKING_VALUE skrzynia 800×600×900, A 800×800×900 dopuszcza oba ustawienia, a 800×600×900 tylko pierwotne, b 600×800×900 tylko obrót. a,b i b,a dają None.
Brak 1 mm na każdej z osi blokuje przejście. Błędne dane zgłaszają ArgumentException lub podtyp. Unknown i Incompatible dają null przed walidacją.
.NET SDK 10.0.404, build.log 0 błędów i ostrzeżeń, run.log 29/29 asercji offline, budget.log 77/77 w 99,03 s. Kopie i program w proba.
Komendy z worktree
~~~powershell
dotnet build artifacts/codex-g95-b7109-s25/proba -c Release
dotnet run --project artifacts/codex-g95-b7109-s25/proba -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Game.Tests.EditMode.B7109Tests — 7 przypadków przygotowanych. Unity UNVERIFIED według D107. Bez build_world i visual-qa.
Lider po integracji fali uruchamia pwsh scripts/test.ps1 -Platform EditMode i potwierdza 7 przypadków w XML.
