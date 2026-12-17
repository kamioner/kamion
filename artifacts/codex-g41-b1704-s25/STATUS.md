1. HEAD 36f0a0379 zawiera bazę fali. Próba CargoFit zapisana w przed.log, bez informacji o stabilizacji.
Następnie po dodaniu modelu uruchom `dotnet run --project artifacts/codex-g41-b1704-s25/proba`.
2. Model i asercje .NET PASS. Pierwotna próba progu wygasała przy kontroli, zachowana jako przypadek utraty ważności. Dodano pomiar w chwili kontroli i bazę prog.log.
Następnie po dopisaniu NUnit uruchom `git diff --cached --check`.
3. GIS 77/77 PASS, dodano NUnit bez uruchamiania.
Następnie sprawdź `git diff 36f0a0379 --stat` i zapisz raport.
4. Raport i dowody gotowe. Unity UNVERIFIED do odbioru fali.
Lider po zajęciu slotu w ramach odbioru uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
