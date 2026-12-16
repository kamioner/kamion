1. Baza a0ccf72ae zawiera 630693abc. Brak S31, zakres z karty. Próba bazowa zwróciła Profit [2,4,1] i [2,null,5] (WORKING_VALUE).
Dalej po dodaniu BreakEvenSequence i asercji uruchom `dotnet run --project artifacts/codex-g36-b1214-s25/proba`.
2. BreakEvenSequence i próba .NET PASS dla siedmiu zestawów, w tym koszt paliwa i brak płatności.
Dalej po dodaniu NUnit sprawdź `git diff --cached --check`.
3. Dodano 7 testów EditMode (UNVERIFIED), sprawdzono GUID, .NET PASS 7/7 i GIS PASS 77/77. Raport WYNIKI.md.
Dalej lider po zajęciu slotu w odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
