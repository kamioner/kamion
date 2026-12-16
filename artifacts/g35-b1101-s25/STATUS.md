Baza 630693abc zawiera c250c424d. Próba .NET odczytała A,B,C oraz C,D,A (WORKING_VALUE).
Następnie dodanie porównania i kontrola przez `dotnet run --project artifacts/g35-b1101-s25/proba`.

TryFind i NUnit gotowe. .NET 8/8 PASS (WORKING_VALUE), w tym zmiana każdej firmy.
Następnie kontrola zakresu przez `git diff --stat 630693abc HEAD` i raport.

Budżety 77 PASS. Raport gotowy, Unity UNVERIFIED do odbioru fali.
Następnie kontrola końcowa przez `git diff --check 630693abc HEAD`.
