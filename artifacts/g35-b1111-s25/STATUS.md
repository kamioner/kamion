# B-1111
1. Baza 630693abc zawiera c250c424d. Próba WORKING_VALUE 2→4, próg 3, Remaining 1→0, ID 3. Próg 0 bez ID.
Dalej po dodaniu porównania: dotnet run --project artifacts/g35-b1111-s25/proba

2. Compare i próba .NET przeszły 8 przypadków WORKING_VALUE. Zmiana profilu albo progu daje pusty wynik.
Dalej po dodaniu NUnit: git diff --cached --check

3. NUnit EditMode obejmuje osiem scenariuszy i drugiego klienta. Unity UNVERIFIED (D107).
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

4. GIS 77/77 PASS, raport i logi zapisane. Kolejny krok lidera przy odbiorze fali 35 po zajęciu slotu:
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
