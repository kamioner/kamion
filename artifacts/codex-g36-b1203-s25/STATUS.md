Baza a0ccf72ae zawiera 630693abc. Próba .NET potwierdza 4 pola null (WORKING_VALUE). Brak S31, zakres z karty.
Dalej po dodaniu ClosingCoverage i asercji: dotnet run --project artifacts/codex-g36-b1203-s25/proba
ClosingCoverage i 4 testy NUnit gotowe. Próba .NET 6/6 PASS, oba GUID unikalne w Assets.
Dalej: git diff --check a0ccf72ae HEAD
Kontrola diff bez uwag. Raport WYNIKI.md gotowy, Unity UNVERIFIED.
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
