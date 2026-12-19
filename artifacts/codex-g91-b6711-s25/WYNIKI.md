# B-6711 — odbiór automatów
Gałąź codex-g91-b6711-s25. SHA kodu e4bf3267a8bdb8ff8f134a847d832f7c4b0d7da5.
Przed (790b1825) brak modelu i przypadków B-6711. Po zmianie Gameplay/BowlingSetterReceipt.cs i Tests/EditMode/B6711Tests.cs pod game/Assets/_Project oraz oba nowe .meta z unikalnymi GUID.
Game.Tests.B6711Tests ma 6 przypadków. Offline .NET SDK 10.0.404, C# 9, Release — 0 błędów, 0 ostrzeżeń, 33/33 asercje (offline.log). Skrypt kopiuje model i CargoFit, przenosi treść przypadków bez atrybutów NUnit do konsoli z własnymi asercjami.
WORKING_VALUE dla sali H, palety. Manifest a,Z,A przed skanowaniem ma 3 pozycje. Po X,A,X,A,X zaliczono 1, braki Z,a, obcy X raz i 3 powtórki. Drugi przebieg identyczny. Dla A,B bez skanów 0/2, po B,A 2/2.
Założenia — jeden niepusty manifest na salę, ID ordinal bez normalizacji. Pusty odczyt unieważnia dane. Unknown i Incompatible kończą kurs bez raportu. Liczba zaliczonych to różnica liczności zbioru przed i po, ograniczona długością manifestu.
Komendy z katalogu worktree
~~~powershell
pwsh artifacts/codex-g91-b6711-s25/proba/run.ps1
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
Budżety GIS 77/77 w 102,17 s (budgets.log). Bez Unity, build_world i visual-qa. Brak zmian wizualnych.
Lider — zbiorczy EditMode Win64, potwierdzić w XML 6 przypadków Game.Tests.B6711Tests. Unity UNVERIFIED.
