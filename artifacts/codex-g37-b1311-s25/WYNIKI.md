# B-1311 · Wypłaty według trasy

Gałąź codex-g37-b1311-s25 startowała z a2b6e13f4, potomka a0ccf72ae. DeliveryLedger.cs bez różnic względem wskazanej bazy.

## Odtworzenie

`dotnet run --project artifacts/codex-g37-b1311-s25/proba`

SDK 10.0.404. MSBuild kopiuje rzeczywiste pliki DeliveryLedger.cs i PayoutConcentration.cs do obj w projekcie próby. Brak atrap silnika i zależności Unity. Próba tworzy wpisy w pamięci. NUnit korzysta z refleksji ze względu na wewnętrzny konstruktor Delivery.

Model bazowy LINQ sumuje rozliczone wpisy osobno dla firmy i trasy. Log bazowy [przed.log](przed.log), porównanie [po.log](po.log). 6/6 PASS, w każdym przypadku zachowane te same obiekty w tej samej kolejności. Dane WORKING_VALUE, kwoty w PLN. Kolumny podają sumę A, sumę firmy i udział.

| Wejście | Przed (LINQ) | Po (Calculate) |
|---|---|---|
| A 30, B 70 | 30 / 100 / 0,3 | 30 / 100 / 0,3 |
| puste | 0 / 0 / null | 0 / 0 / null |
| A otwarty | 0 / 0 / null | 0 / 0 / null |
| A 0 | 0 / 0 / null | 0 / 0 / null |
| A otwarty, A 0,15, a 2, A 0,85 | 1 / 3 / ⅓ | 1 / 3 / ⅓ |
| B 70 | 0 / 70 / 0 | 0 / 70 / 0 |

Jeden profil wyznacza firmę. Identyfikatory porównywane są z uwzględnieniem wielkości liter. Udział to iloraz decimal bez zaokrąglania na potrzeby widoku. Zerowa suma firmy daje null. Brak zmian UI, profilu i danych.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/PayoutConcentration.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1311Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Unity UNVERIFIED według D107. Lider uruchamia B1311Tests w zbiorczym EditMode fali 37. Bez renderów, build_world i testów budżetowych GIS. Próba obejmuje tylko logikę C#.
