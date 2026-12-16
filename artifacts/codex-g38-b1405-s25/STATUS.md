1. Sprawdzono zasady i D102–107. Brak S33, zakres z karty. Próba bazowa PASS (przed.log).
Następnie po dodaniu symulacji sprawdź kompilację przez `dotnet build artifacts/codex-g38-b1405-s25/proba`.
2. CargoUpgradeReach kompiluje się na kopii źródeł. Kolejność ID zgodna z wejściem, symulacje niezależne.
Następnie dodaj asercje i wykonaj `dotnet run --project artifacts/codex-g38-b1405-s25/proba`.
3. Próba .NET PASS. Dodano 4 testy NUnit do odbioru fali.
Następnie sprawdź zakres przez `git diff --stat f9f5f39e8 HEAD`.
4. GIS 77 PASS, GUID unikalne, raport WYNIKI.md. Unity UNVERIFIED do odbioru fali.
Lider może powtórzyć próbę przez `dotnet run --project artifacts/codex-g38-b1405-s25/proba`.
