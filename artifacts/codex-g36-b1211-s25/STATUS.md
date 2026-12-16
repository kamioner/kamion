# B-1211
Sprawdzono kontrakt GateWaypoint i dokładne klucze CompanyDirectory. HEAD a0ccf72ae zawiera 630693abc. Brak BACKLOG-S31, zakres z karty.
Dalej: `Get-Content game/Assets/_Project/Gameplay/DeliveryReceipt.cs`
Model bazowy porównuje tylko GateId. Zgodność 3/7 (WORKING_VALUE), kopie zależności skompilowane bez atrap.
Dalej: `dotnet run --project artifacts/codex-g36-b1211-s25/proba` po dodaniu YardGateChange.
YardGateChange i testy NUnit gotowe. .NET 7/7 oraz przerwa null PASS (WORKING_VALUE).
Dalej: `git diff --cached --check` i raport.
Raport i logi zapisane. Kontrola git diff --check bez błędów. Unity UNVERIFIED.
Dalej dla lidera przy odbiorze: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
