## 1. Baza
HEAD 3a5619350 zawiera a0ccf72ae. Brak S32, zakres z karty. Próba .NET zapisała 8 zestawów zmian dziennych w przed.log (WORKING_VALUE).
Następnie po dodaniu CompanyLossRun i asercji uruchom `dotnet run --project artifacts/codex-g37-b1304-s25/proba`.

## 2. Obliczenia
CompanyLossRun i próba .NET przeszły 8 przypadków wraz z kontrolą kolejności i referencji. Wynik główny 2 dni, 6 PLN, Zero.
Po dodaniu NUnit sprawdź `git diff --cached --check`.
