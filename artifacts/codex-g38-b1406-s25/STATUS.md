1. WORKING_VALUE. FuelQuote dla żądania 45 l zwrócił 40 l i 200 PLN. HEAD febbc8e81 zawiera a2b6e13f4.
Następnie po dodaniu modelu i testów uruchomić `dotnet run --project artifacts/codex-g38-b1406-s25/proba`.
2. Model i próba .NET PASS. WORKING_VALUE 40 l, stan 60 l, 200 PLN, niedobór 5 l.
Następnie rozszerzyć asercje i wykonać `dotnet run --project artifacts/codex-g38-b1406-s25/proba`.
3. Próba rozszerzona PASS, dodano 8 testów EditMode bez uruchamiania.
Następnie `git diff --check febbc8e81 HEAD` i raport.
4. git diff --check PASS. Raport i logi gotowe. Unity UNVERIFIED do odbioru fali.
Lider po integracji w ramach D107 wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
