# B-1308
1. Sprawdzono zasady, D102–107 i kontrakt Receipt. HEAD a2b6e13f4 zawiera a0ccf72ae. Cena wejściowa z aktualnego EconomySettings.FuelPricePerLitre.
Następnie przygotować próbę i uruchomić `dotnet run --project artifacts/codex-g37-b1308-s25/proba`.
2. Model bazowy PASS, koszty 0 / 12 / 12 / 23,2375 PLN (WORKING_VALUE), przed.log.
Po dodaniu obliczeń ponowić `dotnet run --project artifacts/codex-g37-b1308-s25/proba`.
3. PASS .NET, sumy różnic 0 / +2 / 0 / +1,9875 PLN (WORKING_VALUE). Kolejność i wejście zachowane.
Po dodaniu NUnit sprawdzić `git diff --cached --check`.
4. Dodano NUnit i WYNIKI.md. Oba GUID unikalne w game/Assets, diff --check PASS. Unity UNVERIFIED.
Lider po zajęciu slotu przy odbiorze fali 37 — `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
