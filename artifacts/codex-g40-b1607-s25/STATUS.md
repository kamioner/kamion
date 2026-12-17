1. HEAD d3589a9100 zawiera bazę 56bd151e3. CargoFit zwraca jedynie zgodność i brakujące cechy. Próba w przed.txt.
Dalej po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g40-b1607-s25/proba
2. Dodano PalletBalancePoint. Próba .NET przeszła 14 przypadków i kontrolę niezmienności. Odchylenie -175 / +175 mm (WORKING_VALUE).
Dalej po napisaniu NUnit: git diff --cached --check
3. NUnit gotowy do odbioru. GUID unikalne, obie kopie zgodne, pytest 77/77. Raport WYNIKI.md. Unity UNVERIFIED.
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode
