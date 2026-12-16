1. Baza FuelQuote i RefuelVolume skompilowana offline. WORKING_VALUE 20 l / 100 PLN → 10 l / 50 PLN.
Dalej po dodaniu FuelOrderRevision: dotnet run --project artifacts/codex-g38-b1410-s25/proba
2. FuelOrderRevision liczy różnicę po minus przed. Próba WORKING_VALUE dała -10 l, -50 PLN, true. Wejście bez zmian.
Dalej po dopisaniu przypadków brzegowych i NUnit: dotnet run --project artifacts/codex-g38-b1410-s25/proba
3. Próba .NET PASS, dodano 4 testy NUnit, sprawdzono GUID i zapisano WYNIKI.md. Unity UNVERIFIED (D107).
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
