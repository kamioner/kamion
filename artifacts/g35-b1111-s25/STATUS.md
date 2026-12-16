# B-1111
1. Baza 630693abc zawiera c250c424d. Próba WORKING_VALUE 2→4, próg 3, Remaining 1→0, ID 3. Próg 0 bez ID.
Dalej po dodaniu porównania: dotnet run --project artifacts/g35-b1111-s25/proba

2. Compare i próba .NET przeszły 8 przypadków WORKING_VALUE. Zmiana profilu albo progu daje pusty wynik.
Dalej po dodaniu NUnit: git diff --cached --check
