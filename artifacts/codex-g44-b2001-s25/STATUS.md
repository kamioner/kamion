# B-2001
Baza e2bbd0c2d4 zgodna. Brak S39, stosuję kartę. CargoFit jest samodzielny. SDK 10.0.404.
Następnie `dotnet run --project artifacts/codex-g44-b2001-s25/proba` po przygotowaniu modelu bazowego.
Model bazowy i 6 przypadków WORKING_VALUE sprawdzone w .NET. Następnie po dodaniu logiki ponownie
`dotnet run --project artifacts/codex-g44-b2001-s25/proba`.
ReceiptSealTrail i 6 porównań po zmianie PASS. Następnie rozszerzenie prób i NUnit,
`dotnet run --project artifacts/codex-g44-b2001-s25/proba`.
Rozszerzone asercje PASS. NUnit napisane, Unity UNVERIFIED.
Następnie `git diff --check e2bbd0c2d4 HEAD` i kontrola GUID oraz budżetów.
77 testów GIS PASS, GUID unikalne, raport gotowy. Unity UNVERIFIED.
Lider po zajęciu slotu przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
