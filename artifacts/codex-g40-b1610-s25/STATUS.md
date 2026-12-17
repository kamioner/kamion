1. Odczyt zasad i B-1610. HEAD d3589a9100 zawiera 56bd151e3. CargoFit zwraca jedynie zgodność i brakujące cechy. Próba bazowa w przed.log.
Następnie po dodaniu obliczeń: dotnet run --project artifacts/codex-g40-b1610-s25/proba
2. Obliczenia i próba .NET PASS. WORKING_VALUE A 0 mm zapasu, B -10 mm, bez przekładki +10 mm.
Następnie po dopisaniu NUnit: git diff --cached --check
