# B-1211 — zmiany bramy na posesji

Gałąź codex-g36-b1211-s25, start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g36-b1211-s25/proba` (SDK 10.0.404, kod wyjścia 0).
MSBuild kopiuje do obj źródła YardGateChange, GateWaypoint, CompanyDirectory, DeliveryReceipt i DeliveryLedger. Bez atrap silnika i bez operacji na profilu.

## Wyniki WORKING_VALUE

[Przed](przed.log) i [po](po.log) zawierają wejścia i indeksy od zera. Kontrolny model porównujący wyłącznie GateId uzyskał 3/7 zgodnych tras. To model próby, nie pomiar poprzedniej funkcji gry. YardGateChange.Indices uzyskał 7/7. Dla X/a,X/b,Y/c,X/a w R wynik zmienił się z [1,2,3] na [1], dla R/X/a,S/X/b z [1] na []. Dodatkowa asercja przerwania sąsiedztwa przez null przeszła. Lista null powoduje ArgumentNullException.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/YardGateChange.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1211Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs oraz proba/proba.csproj.

Wspólna logika bez integracji widoków. Unity UNVERIFIED (D107). Lider uruchamia przy odbiorze fali `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza Game.Tests.EditMode.B1211Tests. Bez visual-qa i testów GIS, brak zmian obrazu i generatorów.
