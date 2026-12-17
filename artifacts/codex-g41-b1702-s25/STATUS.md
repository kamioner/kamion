1. HEAD 36f0a0379 zawiera 56bd151e3. CargoFit zwrócił same werdykty dla 14 przypadków WORKING_VALUE (przed.log).
Następnie po dodaniu selektora i asercji uruchom `dotnet run --project artifacts/codex-g41-b1702-s25/proba`.
2. Selektor i próba .NET z kopiami kodu przeszły 14/14 przypadków WORKING_VALUE, w tym obie skrajne delty.
Następnie po dopisaniu NUnit sprawdź `git diff --cached --check`.
3. Dodano 4 testy NUnit (Unity UNVERIFIED), GIS 77/77, raport WYNIKI.md.
Lider przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
