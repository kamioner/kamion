1. Sprawdzono D102–D107 i kontrakt na 630693abc (potomek c250c424d). FindIndex zwraca -1 również dla duplikatów.
Następnie po dodaniu logiki i próby: dotnet run --project artifacts/g35-b1109-s25/proba
2. SDK 10.0.404, próba 8/8 PASS. WORKING_VALUE dla A 0 PLN, B +50 PLN, spadek A -25 PLN.
Następnie po dopisaniu NUnit i raportu: git diff --cached --check
3. Dodano 2 testy EditMode i WYNIKI.md. Unity UNVERIFIED (D107).
Następnie lider w zbiorczym odbiorze po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
