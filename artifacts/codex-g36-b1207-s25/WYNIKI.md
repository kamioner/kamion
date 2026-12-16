# B-1207 — gotówka przed wypłatą

**PASS offline** na gałęzi codex-g36-b1207-s25. Początkowy HEAD a0ccf72ae zawiera 630693abc. Zakres z karty w zleceniu, bo brak BACKLOG-S31.md.

## Próba

`dotnet run --project artifacts/codex-g36-b1207-s25/proba`

SDK 10.0.404, C# 9. Projekt przy kompilacji kopiuje OfferCashReserve, OfferMargin, FuelQuote i RefuelVolume do obj poza Assets. Brak atrap silnika, cały łańcuch jest czystym C#. Log bazowy [przed.log](przed.log) z 57d54f5ab, log asercji [po.log](po.log) z 6e075c833.

Wszystkie dane próbne to WORKING_VALUE. Dystans 100 km z ładunkiem i 0 km bez, cena 1 PLN/l, spalanie kolejno 8, 11 i null l/100 km. Koszty wyniosły 8, 11 i null PLN.

| Saldo PLN | Zapłata PLN | Przed, FuelShortfallPln względem zapłaty | Po, ShortfallsPln względem salda |
|---|---|---|---|
| 8 | 0 | 8 / 11 / null | 0 / 3 / null |
| 8 | 100 | 0 / 0 / null | 0 / 3 / null |

Dodatkowo dla salda 10,99 PLN obie zapłaty dały 0 / 0,01 / null. Każdy wariant korzysta z całego salda. Zero oznacza pokrycie kosztu, null oznacza brak wyceny. Model bazowy nie przyjmował salda.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/OfferCashReserve.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1207Tests.cs i .meta
- W katalogu raportu proba/Program.cs, proba/proba.csproj, przed.log, po.log, STATUS.md i WYNIKI.md.

Oba GUID występują po razie w game/Assets. Bez zmian źródła wyceny, profilu, scen i widoków. Wynik zachowuje kolejność ofert dla obu skórek. Testów GIS i visual-qa nie uruchamiano. Unity i NUnit EditMode **UNVERIFIED** zgodnie z D107. Lider uruchamia B1207Tests w zbiorczym odbiorze EditMode po zajęciu slotu.
