Baza e2bbd0c2d4 bez S38. Model porównawczy WORKING_VALUE po zsumowaniu grup daje 3 skrzynki.
Dalej po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g43-b1901-s25/proba
.NET SDK 10.0.404 potwierdził Unknown, Incompatible i Compatible oraz dług A 5 i nadpłatę B 2 (WORKING_VALUE).
Dalej po dodaniu przypadków brzegowych: dotnet run --project artifacts/codex-g43-b1901-s25/proba
Asercje .NET PASS. Dodano 5 testów NUnit do odbioru fali, GUID bez kolizji.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
GIS 77/77 PASS. Raport i logi w katalogu zadania. Unity UNVERIFIED.
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
