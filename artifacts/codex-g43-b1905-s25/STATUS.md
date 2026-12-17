1. Baza e2bbd0c2d4 bez S38, zakres z karty. Model osobnych partii WORKING_VALUE daje 4 miejsca i niedobór 2.
Następnie po dodaniu logiki uruchomić `dotnet run --project artifacts/codex-g43-b1905-s25/proba`.
2. CrateSlotDemand i próba .NET PASS. Po grupowaniu 3 miejsca, 8 wolnych sztuk i brak 1 miejsca (WORKING_VALUE).
Następnie rozszerzyć asercje i wykonać `dotnet run --project artifacts/codex-g43-b1905-s25/proba`.
3. Asercje .NET PASS, pytest 77 PASS, dodano 4 testy NUnit bez uruchamiania.
Następnie lider przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` po zajęciu slotu.
