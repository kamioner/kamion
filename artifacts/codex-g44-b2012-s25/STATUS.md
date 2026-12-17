1. Baza b887c95397, CargoFit identyczny z e2bbd0c2d4. 9 prób bazowych OK, brak bilansu.
Dalej po dodaniu ReceiptReturnLoad i asercji: `dotnet run --project artifacts/codex-g44-b2012-s25/proba`
2. ReceiptReturnLoad i próba .NET PASS. Salda kg/miejsca dla Pallets wynoszą -50/+2, 0/0, +100/-1 (WORKING_VALUE).
Dalej po dodaniu NUnit i raportu: `git diff --cached --check`
3. NUnit zapisany, GUID-y unikalne w Assets, ponowne .NET PASS, 77 testów GIS PASS. Unity UNVERIFIED do odbioru fali.
Lider przy odbiorze zbiorczym: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`
