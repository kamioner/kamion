1. Baza a0ccf72ae zawiera 630693abc. Brak S31, zakres z karty. Próba .NET zapisała 6 projekcji WORKING_VALUE w przed.log.
Następnie dodanie logiki i ponowienie próby przez `dotnet run --project artifacts/codex-g36-b1201-s25/proba`.
2. FindLongest przeszedł 6/6 asercji .NET, oba remisy dały dni 4–5.
Następnie testy NUnit i kontrola przez `git diff --cached --check`.
3. Dodano 6 przypadków NUnit i WYNIKI.md. GUID unikalne w Assets, diff --check czysty. Unity UNVERIFIED.
Następnie lider w ramach odbioru fali po zajęciu slotu wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
