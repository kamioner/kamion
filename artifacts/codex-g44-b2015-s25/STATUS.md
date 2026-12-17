1. Sprawdzono zasady, pochodzenie bazy i CargoFit. Zapisano 7 prób WORKING_VALUE w przed.log.
Dalej: Get-Content game/Assets/_Project/Gameplay/CargoFit.cs,artifacts/codex-g44-b2015-s25/proba/Program.cs

2. Dodano bramkę i sprawdzono 7/7 scenariuszy WORKING_VALUE, podpis dozwolony w 1.
Dalej: dotnet run --project artifacts/codex-g44-b2015-s25/proba

3. Cztery wskazane zestawy GIS przez wgpy.cmd, 77 passed.
Dalej: Get-Content artifacts/codex-g44-b2015-s25/po.log

4. Napisano 7 metod NUnit bez uruchamiania. Próba .NET PASS także dla permutacji i wadliwych danych.
Dalej: git diff --check b887c95397 HEAD

5. Zapisano WYNIKI.md. Unity UNVERIFIED do zbiorczego odbioru przez lidera.
Dalej (lider przy odbiorze fali): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
