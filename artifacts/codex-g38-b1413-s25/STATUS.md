1. Próba bazowa .NET przeszła. Find zwraca Z,A,z dla obu czasów, pusta trasa daje 0. HEAD febbc8e81, BackhaulIndex identyczny z a2b6e13f4.
Następnie po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g38-b1413-s25/proba
2. Evaluate i próba .NET PASS. Koniec 120 dozwolony, 121 za późno, przejście przez północ poprawne.
Następnie po dopisaniu NUnit: git diff --cached --check
3. NUnit 3.14.0 skompilowany offline bez ostrzeżeń i błędów. Testów Unity nie uruchamiano.
Następnie: dotnet run --project artifacts/codex-g38-b1413-s25/proba
