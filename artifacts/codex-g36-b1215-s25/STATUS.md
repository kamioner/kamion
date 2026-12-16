1. Model bazowy sprawdza tylko C. Brak wskazania we wszystkich przypadkach (przed.log).
Następnie po dodaniu selektora uruchomić `dotnet run --project artifacts/codex-g36-b1215-s25/proba`.
2. Selektor i próba .NET przeszły 6/6 przypadków WORKING_VALUE (po.log).
Następnie po dopisaniu NUnit sprawdzić `git diff --cached --check`.
3. Dodano 6 przypadków NUnit WORKING_VALUE i raport. Unity UNVERIFIED (D107).
Następnie lider w slocie odbioru fali — `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
