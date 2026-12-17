# B-2011 — próba bazowa
HEAD b887c95397 zawiera e2bbd0c2d4. Model bazowy CargoFit.Check(Pallets, declared) zwraca jedynie zgodność.
WORKING_VALUE w sekundach symulacji. Odbiór 86390, limit 20, próby F 86399 (porażka), A 86410 i B 86411 (sukcesy).
Dla teraz 86400, 86410 i 86412 baza daje za każdym razem null → Unknown, None → Incompatible, Pallets → Compatible, bez terminu.
Oczekiwane dla Pallets odpowiednio zapas 10 s, A w terminie, A w terminie. Po usunięciu sukcesów na 86412 opóźnienie 2 s.
Następnie uruchomić `dotnet run --project artifacts/codex-g44-b2011-s25/proba` po dodaniu logiki i asercji.
Próba .NET PASS. Sprawdzono 13 wyników, walidację, przepełnienie i kolejność wejścia. Następnie dodać NUnit i wykonać `git diff --cached --check`.
Dodano 5 testów NUnit i WYNIKI.md. Unity UNVERIFIED. Następna komenda dla lidera przy odbiorze fali po zajęciu slotu to `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
