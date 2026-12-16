## 1. Baza
OfferMargin dla dwóch zapłat (WORKING_VALUE) zapisany w przed.log. HEAD a0ccf72ae zawiera 630693abc.
Następnie po dodaniu OfferCashReserve uruchomić `dotnet run --project artifacts/codex-g36-b1207-s25/proba`.
## 2. Logika i testy
PASS w .NET dla obu zapłat i sald. Dodano testy NUnit do odbioru fali.
Następnie sprawdzić GUID i zakres zmian poleceniem `git diff --stat a0ccf72ae HEAD`.
## 3. Odbiór offline
GUID unikalne w Assets, diff --check bez błędów, raport w WYNIKI.md. Unity UNVERIFIED.
Następnie lider w ramach odbioru fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
