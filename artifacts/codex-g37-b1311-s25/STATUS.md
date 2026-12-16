1. Baza LINQ na kopii DeliveryLedger, SDK 10.0.404. Sześć przypadków WORKING_VALUE w przed.log.
Po dodaniu PayoutConcentration uruchom ''dotnet run --project artifacts/codex-g37-b1311-s25/proba''.
2. PayoutConcentration i kontrola kolejności. 6/6 PASS, po.log.
Po dodaniu NUnit sprawdź git diff --cached --check.
3. Dodano 6 testów NUnit i WYNIKI.md. Unity UNVERIFIED (D107).
Lider przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode
