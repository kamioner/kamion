Baza e2bbd0c2d4, brak S39, zakres z karty. Model sumy WORKING_VALUE 10/10, delta 0.
Dalej: New-Item game/Assets/_Project/Gameplay/ReceiptLotVariance.cs
Dodano porównanie partii i kontrolę sum Int64. Kopia kodu w obj.
Dalej: dotnet run --project artifacts/codex-g44-b2002-s25/proba
Próba PASS, WORKING_VALUE brak A 6 i nadwyżka B 6. GIS 77 passed.
Dalej: New-Item game/Assets/_Project/Tests/EditMode/B2002Tests.cs
Dodano 4 testy NUnit EditMode, Unity UNVERIFIED.
Dalej: git diff --check e2bbd0c2d4 HEAD
Raport gotowy, GUID unikalne, diff --check czysty. Następna komenda dla lidera przy odbiorze fali D107
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
