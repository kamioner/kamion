# B-1506 · codex-g39-b1506-s25

Baza febbc8e81 nie zawiera BACKLOG-S34. Zakres według karty w zleceniu. Odbiór offline PASS 15/15.

## Próba

`dotnet run --project artifacts/codex-g39-b1506-s25/proba`

SDK 10.0.404. MSBuild kopiuje TruckBayFit.cs i BayShortfall.cs do proba przed kompilacją. Sprawdzono zgodność skrótów obu kopii. Brak atrap silnika i zależności Unity. Log bazowy [przed.log](przed.log), porównanie [po.log](po.log).

`PASS 6 comparisons, zero margin, 8 invalid inputs`

Wszystkie wymiary prób to WORKING_VALUE w metrach, kolejno długość i szerokość. Zestaw 12 × 2,5, zapas 1 na każdej osi. Model bazowy podawał tylko Fits. Nowe minimum wynosi 13 × 3,5.

| Stanowisko | Fits przed | Fits po | Brak długości | Brak szerokości |
|---|---|---|---|---|
| 13 × 3 | false | false | 0 | 0,5 |
| 13 × 3,5 | true | true | 0 | 0 |
| 12 × 4 | false | false | 1 | 0 |
| 11 × 3 | false | false | 2 | 0,5 |
| 3,5 × 13 | false | false | 9,5 | 0 |
| 14 × 4 | true | true | 0 | 0 |

BayShortfall.Calculate zwraca niemutowalny wynik dla obu skórek. Fits pochodzi z TruckBayFit.Fits bez obrotu i tolerancji. Przyjęto ArgumentNullException dla braku wartości oraz ArgumentOutOfRangeException dla niedodatnich wymiarów, ujemnego zapasu, wartości niefinitywnych i przepełnienia sumy. Zapas zerowy jest poprawny.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BayShortfall.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1506Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj

Unity UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B1506Tests przy odbiorze fali 39. Bez zmian UI, scen, profilu i danych. Bez visual-qa, build_world i testów GIS.
