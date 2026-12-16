1. Sprawdzono kontrakt i projekcję WORKING_VALUE. Dni 5 i 6 kończą się saldem -2,25 PLN, dzień 6 bez operacji. Druga seria pusta.
Następnie po dodaniu logiki i asercji uruchom `dotnet run --project artifacts/g35-b1112-s25/proba`.
2. Dodano DayBalanceExtremes i testy NUnit. .NET PASS dla serii chronologicznej, odwróconej i pustej.
Następnie sprawdź GUID i zakres zmian poleceniem `git diff --stat 630693abc HEAD`.
