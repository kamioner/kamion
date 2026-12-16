Baza febbc8e81, brak BACKLOG-S34. Zakres z karty. Fits dla zamknięcia L (WORKING_VALUE) long 1→0, short 2→1, wide 0→0.
Dalej po dodaniu BayClosureImpact i asercji: dotnet run --project artifacts/codex-g39-b1509-s25/proba
BayClosureImpact i próba .NET PASS. Utrata tylko dla long. Walidacja odrzuca błędne wejścia.
Dalej po dodaniu NUnit: git diff --cached --check
