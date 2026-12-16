Baza a0ccf72ae zawiera 630693abc. Brak S31, zakres z karty. Próba bazowa .NET zapisana w przed.log (WORKING_VALUE, 3 i 0 wpisów).
Następnie po dodaniu grupowania i asercji: dotnet run --project artifacts/codex-g36-b1213-s25/proba
Próba .NET PASS dla A/B/A, pustej księgi i A/a/A. Dodano testy NUnit do odbioru fali.
Następnie: git diff --check a0ccf72ae HEAD
Potwierdzono zgodność wejść i unikalność GUID. Usunięto pusty wiersz na końcu csproj. Raport gotowy, Unity UNVERIFIED.
Następnie przy odbiorze offline: dotnet run --project artifacts/codex-g36-b1213-s25/proba
