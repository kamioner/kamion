Baza 3bc9261c3 zawiera 36f0a0379. Brak S37, zakres z karty. Próba .NET zapisała 6 wyników CargoFit w przed.log.
Po dodaniu planera i asercji uruchom `dotnet run --project artifacts/codex-g42-b1808-s25/proba`.
Planer i 17 przypadków NUnit gotowe. .NET PASS 17, oba GUID unikalne w Assets.
Następnie `git diff --check 3bc9261c3 HEAD` i raport.
Budżety 77/77, git diff --check bez błędów. Raport WYNIKI.md gotowy.
Lider przy odbiorze fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
