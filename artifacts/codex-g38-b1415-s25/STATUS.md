1. HEAD febbc8e81 zawiera bazę a2b6e13f4. Próba bazowa PASS, Find zwraca A,B,C. Dalej po dodaniu logiki: dotnet run --project artifacts/codex-g38-b1415-s25/proba
2. .NET PASS, zapasy -1, 0, 15 s (WORKING_VALUE). Dalej po dodaniu NUnit: git diff --cached --check
3. Dodano trzy testy EditMode i raport. Unity UNVERIFIED do odbioru fali. Powtórzenie offline: dotnet run --project artifacts/codex-g38-b1415-s25/proba
