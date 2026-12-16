B-1314. HEAD a2b6e13f4 zawiera a0ccf72ae. Przeczytano zasady, D102–107 i S32. Pięć prób OfferMargin zapisano w przed.log.
Następnie po dodaniu rankingu uruchomić `dotnet run --project artifacts/codex-g37-b1314-s25/proba`.
Ranking i kopie czterech źródeł w obj. Próba .NET 6/6 PASS, w tym granica decimal i brak mutacji.
Następnie po dopisaniu NUnit sprawdzić `git diff --cached --check`.
Dodano 6 testów NUnit i raport. GUID unikalne, git diff --cached --check bez błędów. Unity UNVERIFIED.
Lider przy odbiorze fali wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
