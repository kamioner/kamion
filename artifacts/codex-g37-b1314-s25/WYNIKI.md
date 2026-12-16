# B-1314 — zysk na złotówkę paliwa

Gałąź codex-g37-b1314-s25, start a2b6e13f4 zawiera a0ccf72ae. Kontrakt OfferMargin i zależności bez zmian.

## Odtworzenie

`dotnet run --project artifacts/codex-g37-b1314-s25/proba`

SDK 10.0.404, kod wyjścia 0, 6/6 PASS. [Przed](przed.log) z commitu 34862d525 i [po](po.log). Projekt kopiuje OfferMargin, FuelQuote, RefuelVolume i OfferReturnRatio do obj przed kompilacją. Brak atrap silnika. Wszystkie dane prób to WORKING_VALUE. Dystans 100 km z ładunkiem, 0 km bez, spalanie 1 l/100 km dają litr, więc cena testowa odpowiada kosztowi.

| Wypłata/koszt PLN | Przed, ResultPln | Po, indeksy liderów od 0 | Zero | Brak |
|---|---|---|---|---|
| 100/50, 60/30, 10/0, 4/? | 50, 30, 10, ? | 0, 1 | 2 | 3 |
| 7/?, 5/? | ?, ? | — | — | 0, 1 |
| puste | — | — | — | — |
| 1/2, 80/100, 0/0, 8/10 | −1, −20, 0, −2 | 1, 3 | 2 | — |
| 1,05/1, 0,11/0,10 | 0,05, 0,01 | 1 | — | — |

Dodatkowa próba graniczna w po.log przy koszcie decimal.MaxValue rozróżnia stratę 1 PLN i wynik 0 PLN. Wygrał indeks 1. Wszystkie próby potwierdziły brak mutacji.

Kwoty pozostają decimal. Ponieważ zwrot to wypłata/koszt − 1, do porównania wystarczą iloczyny krzyżowe po sprowadzeniu kwot do wspólnej skali. BigInteger chroni przed przepełnieniem i fałszywym remisem. OfferMargin wyklucza ujemne koszty.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/OfferReturnRatio.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1314Tests.cs oraz .meta
- W tym katalogu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Oba GUID unikalne w game/Assets. Bez zmian UI, scen, danych i zapisu. Unity i EditMode UNVERIFIED według D107. Lider uruchamia przy odbiorze fali `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. Bez visual-qa i testów GIS w tej próbie czystego C#.
