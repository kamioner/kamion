Baza 56bd151e3, brak S35. CargoFit zwrócił Unknown, Incompatible i Compatible bez oceny wymiarów.
Następnie po dodaniu modelu i asercji: dotnet run --project artifacts/codex-g40-b1602-s25/proba
Model i próba .NET PASS. A przechodzi bokiem, B za wysoka. Sprawdzono skrajne int i błędne wejścia.
Następnie po dopisaniu NUnit: git diff --cached --check
