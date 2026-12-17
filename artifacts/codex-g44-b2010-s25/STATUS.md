1. Sprawdzono bazę i decyzje. Zapisano wejście WORKING_VALUE i wynik CargoFit w przed.log.
Dalej po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g44-b2010-s25/proba
2. ReceiptEvidenceGap i próba .NET PASS. Sprawdzono także błędne dane i kolejność Ordinal.
Dalej po dodaniu B2010Tests: git diff --cached --check
3. Dodano 4 testy NUnit i raport. GUID unikalne, ponowna próba .NET PASS. Unity UNVERIFIED.
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
