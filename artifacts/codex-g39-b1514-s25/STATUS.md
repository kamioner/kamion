Przeczytano zasady i D102–D107. Brak S34, zakres z karty. HEAD 79f9822c2. TryCreate zwraca null dla braku.
Dalej uruchomić model bazowy po przygotowaniu projektu poleceniem dotnet run --project artifacts/codex-g39-b1514-s25/proba
Model porównawczy po CompanyId wskazał indeks 1 w obcym regionie i 2 za luką. WORKING_VALUE, 10 prób w przed.log.
Dalej po dodaniu GateReturnLookup uruchomić dotnet run --project artifacts/codex-g39-b1514-s25/proba
GateReturnLookup i kopia .NET, 10/10 PASS (WORKING_VALUE), po.log.
Dalej po dodaniu NUnit sprawdzić git diff --cached --check
NUnit 10 przypadków WORKING_VALUE, Unity UNVERIFIED. GUID unikalne, GIS 77 PASS.
Dalej sprawdzić git diff 79f9822c2 --check
Raport gotowy, git diff --check bez błędów. Odbiór Unity po stronie lidera (D107).
Powtórka offline poleceniem dotnet run --project artifacts/codex-g39-b1514-s25/proba
