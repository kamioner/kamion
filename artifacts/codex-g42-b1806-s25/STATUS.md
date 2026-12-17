Baza 36f0a0379 bez S37, zakres z karty. Próba CargoFit zwróciła trzy różne werdykty, bez harmonogramu.
Następnie po dodaniu modelu i asercji: dotnet run --project artifacts/codex-g42-b1806-s25/proba
Model FIFO skompilowany z CargoFit na kopiach .NET, 0 błędów i ostrzeżeń.
Następnie: dotnet run --project artifacts/codex-g42-b1806-s25/proba
PASS .NET, 3 przydziały i 1 pominięcie. Dodano 4 testy NUnit, GUID unikalne w Assets.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Budżety GIS 77/77 PASS, raport gotowy. Unity UNVERIFIED wg D107.
Lider przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
