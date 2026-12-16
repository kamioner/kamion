## 1. Baza
Próba .NET PASS. WORKING_VALUE przerwy 3,1,3 oraz pusta historia. HEAD 630693abc zawiera c250c424d.
Po dodaniu selektora i asercji uruchom `dotnet run --project artifacts/g35-b1105-s25/proba`.

## 2. Selekcja i testy
.NET PASS dla remisu, pustej historii i powtórzenia ID. Dodano NUnit do odbioru.
Następnie `git diff --check 630693abc HEAD` i kontrola GUID.

## 3. Odbiór offline
Kontrola różnic i unikalności GUID PASS. Raport zapisany. Unity UNVERIFIED.
Lider po zajęciu slotu w odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
