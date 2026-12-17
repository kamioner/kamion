# B-1803
1. Baza 36f0a0379, brak S37. Sprawdzono CargoFit, zapisano model bazowy i projekt próby.
Następnie po dodaniu logiki: dotnet run --project artifacts/codex-g42-b1803-s25/proba
2. Próba .NET PASS. B+C 10 kg, remis Z+b, przerwanie A 6 kg, oba wykluczenia bez węzłów.
Następnie rozszerzyć testy i wykonać dotnet run --project artifacts/codex-g42-b1803-s25/proba
3. PASS 500 porównań, walidacja i long.MaxValue. Dodano NUnit, potwierdzono unikalność GUID.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77 PASS, zapisano WYNIKI.md. Unity UNVERIFIED. Następna komenda dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
