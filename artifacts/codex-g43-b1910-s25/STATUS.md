1. Baza e2bbd0c2d4, zakres z karty (brak S38). CargoFit zwrócił Unknown, Incompatible, Compatible. Brak bilansu.
Dalej po dodaniu logiki wykonaj `dotnet run --project artifacts/codex-g43-b1910-s25/proba`.
2. CrateSwapSlip i próba .NET przeszły 19 asercji, w tym granice int.
Dalej po dodaniu B1910Tests wykonaj `git diff --cached --check`.
3. Cztery testy NUnit przygotowane, Unity UNVERIFIED. GIS 77 PASS. Raport i logi zapisane.
Dalej lider w ramach odbioru fali po zajęciu slotu wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
