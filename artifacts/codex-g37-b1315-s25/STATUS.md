1. Start a2b6e13f4 zawiera a0ccf72ae. Próba bazowa WORKING_VALUE dała netto 30, 30, 31 PLN. Przy 10 PLN brak bazy.
Następnie po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g37-b1315-s25/proba
2. OfferUpgradeCost i kopie źródeł w obj. Próba .NET 7/7 PASS, w tym brak mutacji, dopłata 10 PLN (WORKING_VALUE).
Następnie po zapisaniu NUnit: git diff --check
