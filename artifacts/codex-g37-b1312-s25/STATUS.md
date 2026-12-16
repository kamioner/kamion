1. Baza a2b6e13f4 zawiera a0ccf72ae. Trzy źródła bez różnic. Próba bazowa 6 przypadków, koszt 75, wynik 25 PLN (WORKING_VALUE).
Następnie po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g37-b1312-s25/proba
2. Próba .NET PASS. Limit 70, zapas −5 PLN, cel 101 nieosiągalny (WORKING_VALUE). Puste wejście, remis i brak mutacji PASS.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
3. Dodano 5 testów NUnit, oba GUID unikalne w Assets. GIS 77 PASS. Unity UNVERIFIED (D107).
Następnie lider przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
