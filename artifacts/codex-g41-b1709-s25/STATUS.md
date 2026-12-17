1. Sprawdzono zasady i D102–107. HEAD 36f0a0379 zawiera bazę 56bd151e3, CargoFit bez różnic. Próba bazowa zwróciła trzy werdykty bez sum.
Następnie po dodaniu modelu i asercji wykonaj `dotnet run --project artifacts/codex-g41-b1709-s25/proba`.
2. Model i próba .NET 10.0.404 gotowe. 22/22 PASS, zimno 30 i ciepło 35 (WORKING_VALUE).
Następnie po zapisaniu NUnit wykonaj `git diff --cached --check`.
3. Dodano 22 testy NUnit bez uruchamiania. Oba GUID występują po jednym razie w Assets. Kontrola diff czysta.
Następnie wykonaj `dotnet run --project artifacts/codex-g41-b1709-s25/proba` i porównaj z po.log.
4. Powtórzenie .NET zgodne z logiem, 77 testów GIS PASS. Zapisano WYNIKI.md. Unity UNVERIFIED.
Lider po zajęciu slotu w odbiorze fali wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
