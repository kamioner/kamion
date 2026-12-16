Baza a0ccf72ae zawiera 630693abc. Brak BACKLOG-S31.md, zakres z karty. Zapisano próbę OfferMargin A–E (WORKING_VALUE).
Następnie po dodaniu OfferTradeoff i asercji uruchom `dotnet run --project artifacts/codex-g36-b1208-s25/proba`.
OfferTradeoff i próba .NET PASS. B → A,D, remis pominięty, E osobno. Sprawdzono też straty i pustą listę.
Następnie dodaj NUnit i sprawdź GUID komendą `rg "^guid:" game/Assets/_Project/Tests/EditMode/B1208Tests.cs.meta game/Assets/_Project/Gameplay/OfferTradeoff.cs.meta`.
Trzy testy NUnit gotowe, GUID unikalne w Assets. Budżety GIS 77/77. Raport WYNIKI.md. Unity UNVERIFIED.
Lider po zajęciu slotu przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
