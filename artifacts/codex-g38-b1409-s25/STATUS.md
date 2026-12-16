1. HEAD febbc8e81 zawiera bazę a2b6e13f4. Próba bazowa PASS, dolano 10 l do 50 l (WORKING_VALUE). Następnie po dodaniu modelu uruchom 'dotnet run --project artifacts/codex-g38-b1409-s25/proba'.
2. Model i próba PASS. Zapas 3 l, granica 0 l, deficyt 1 l (WORKING_VALUE). Po zapisaniu NUnit ponów dotnet run --project artifacts/codex-g38-b1409-s25/proba.
3. Dodano NUnit EditMode (UNVERIFIED D107). Następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77 PASS, raport zapisany. Odbiór fali przez lidera (D107): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
