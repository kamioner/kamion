1. Start a2b6e13f4 zawiera a0ccf72ae. Próba bazowa WORKING_VALUE dała netto 30, 30, 31 PLN. Przy 10 PLN brak bazy.
Następnie po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g37-b1315-s25/proba
2. OfferUpgradeCost i kopie źródeł w obj. Próba .NET 7/7 PASS, w tym brak mutacji, dopłata 10 PLN (WORKING_VALUE).
Następnie po zapisaniu NUnit: git diff --check
3. Dodano 7 testów EditMode, wykonanie Unity UNVERIFIED (D107).
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77/77 PASS, raport zapisany. Unity UNVERIFIED do odbioru fali.
Powtórzenie offline: dotnet run --project artifacts/codex-g37-b1315-s25/proba
