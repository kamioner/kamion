1. Baza b887c95397 zawiera e2bbd0c2d4. CargoFit zwrócił trzy werdykty bez analizy historii. Dalej po dodaniu modelu uruchom dotnet build artifacts/codex-g44-b2014-s25/proba
2. Model i CargoFit skompilowane z kopii bez błędów. GUID bez kolizji. Dalej po dodaniu asercji uruchom dotnet run --project artifacts/codex-g44-b2014-s25/proba
3. Próba .NET PASS. Dalej po dodaniu NUnit i raportu uruchom git diff --cached --check
4. Dodano NUnit i raport. Dalej lider przy odbiorze fali uruchamia pwsh scripts/test.ps1 -Platform EditMode po zajęciu slotu.
