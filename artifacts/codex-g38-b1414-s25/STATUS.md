1. HEAD febbc8e81 zawiera a2b6e13f4. Oba kontrakty bez zmian. Zapisano próbę bazową Find.
Następnie po dodaniu filtra uruchomić dotnet run --project artifacts/codex-g38-b1414-s25/proba
2. Filtr i próba .NET PASS. Grupy 1/1/1, brak mutacji, migawki przez północ.
Następnie po dopisaniu NUnit sprawdzić git diff --cached --check
3. Dodano testy NUnit bez uruchamiania. Sprawdzono GUID i diff.
Następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77/77 PASS. Raport gotowy. Unity UNVERIFIED.
Następnie lider w odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
