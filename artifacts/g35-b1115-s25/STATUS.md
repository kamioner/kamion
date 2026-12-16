## 1. Baza
Odczytano zasady i kontrakt. Próba .NET zapisała 4 przypadki WORKING_VALUE w przed.log.
Po dodaniu rankingu i asercji uruchom `dotnet run --project artifacts/g35-b1115-s25/proba`.

## 2. Ranking i testy
.NET SDK 10.0.404, 4/4 PASS. Dodano 4 testy EditMode, Unity UNVERIFIED.
Następnie sprawdź zgodność wejść poleceniem `Compare-Object (Get-Content artifacts/g35-b1115-s25/przed.log) (Get-Content artifacts/g35-b1115-s25/po.log | Where-Object { $_ -notmatch '^(max=|PASS)' })`.

## 3. Odbiór offline
Wejścia zgodne, GUID unikalne, budżety 77/77 PASS. Raport w WYNIKI.md. Unity pozostaje do odbioru fali.
Następna komenda dla lidera przed zbiorczym EditMode z B1115Tests — `dotnet run --project artifacts/g35-b1115-s25/proba`.
