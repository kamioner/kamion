B-2013. HEAD początkowy b887c95397 zawiera e2bbd0c2d4, CargoFit.cs bez różnic. Baza PASS dla 12 kombinacji, bez wyceny.
Po dodaniu modelu uruchom `dotnet run --project artifacts/codex-g44-b2013-s25/proba`.
Model i próba .NET PASS. WORKING_VALUE 1600 → 1100 → 900 gr, zero, oba przepełnienia i walidacja.
Po dodaniu NUnit sprawdź `git diff --cached --check`.
GIS 77 PASS. Dodano 5 testów NUnit, oba GUID unikalne, raport gotowy. Unity UNVERIFIED (D107).
Lider przy odbiorze fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
