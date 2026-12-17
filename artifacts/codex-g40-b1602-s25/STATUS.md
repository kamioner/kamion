Baza 56bd151e3, brak S35. CargoFit zwrócił Unknown, Incompatible i Compatible bez oceny wymiarów.
Następnie po dodaniu modelu i asercji: dotnet run --project artifacts/codex-g40-b1602-s25/proba
Model i próba .NET PASS. A przechodzi bokiem, B za wysoka. Sprawdzono skrajne int i błędne wejścia.
Następnie po dopisaniu NUnit: git diff --cached --check
GIS 77/77, dodano 3 testy EditMode i raport. GUID unikalne. Unity UNVERIFIED (D107).
Następnie kontrola lidera przed zbiorczym EditMode: git diff --stat 56bd151e3..HEAD
