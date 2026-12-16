# B-1203 · codex-g36-b1203-s25

Odbiór offline PASS. Start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres z wiadomości.

## Próba .NET SDK 10.0.404

`dotnet run --project artifacts/codex-g36-b1203-s25/proba`

Projekt kopiuje do obj rzeczywiste pliki CashReconciliation.cs, CompanyDaySeries.cs i ClosingCoverage.cs przed kompilacją. Brak atrap silnika i zależności Unity. Dane próbne WORKING_VALUE.

- [Przed](przed.log) — od dnia 1 do północy rozpoczynającej dzień 5, otwarcie 0 PLN, brak zdarzeń. Model zwrócił cztery dni z null. Zewnętrzna obserwacja dnia 3 wynosiła 0 PLN. Project nie przyjmuje obserwacji.
- [Po](po.log) — na tych samych danych MissingRanges zwróciło dwa zakresy domknięte 1–2 i 4–4, łącznie trzy dni. Bez słownika wynik to 1–4. Sześć sprawdzeń PASS, w tym nieciągłe dane, pusty zbiór, pełne pokrycie i odwrócona kolejność.

Wejściem jest rosnąca seria jednej firmy bez powtórzeń. Opcjonalny słownik podaje rzeczywiste obserwacje w PLN według dnia. Kod sprawdza tylko dni wejściowe. Obecne Day.ObservedClosingPln zawsze zwraca null, więc wywołujący musi dostarczyć znane obserwacje osobno.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ClosingCoverage.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1203Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

GUID sprawdzone w Assets. git diff --check bez uwag. Bez zmian UI, API źródła, profilu i scen. Testów GIS nie uruchamiano. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia cztery testy NUnit w zbiorczym odbiorze EditMode po zajęciu slotu.
