Baza 630693abc zawiera c250c424d. Próba bazowa PASS, indeksy WORKING_VALUE 5, 5, -1, -1, -1.
Następnie po dodaniu ReceiptPage i asercji: dotnet run --project artifacts/g35-b1107-s25/proba
ReceiptPage i NUnit gotowe. Próba .NET PASS dla 7 przypadków WORKING_VALUE. Unity UNVERIFIED.
Następnie: git diff --check 630693abc HEAD
Raport gotowy, GUID-y unikalne, git diff --check PASS.
Odbiór fali przez lidera: pwsh scripts/test.ps1 -Platform EditMode
