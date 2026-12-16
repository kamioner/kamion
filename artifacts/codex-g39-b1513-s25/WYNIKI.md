# B-1513 | PASS offline

Gałąź codex-g39-b1513-s25 rozpoczęła się na 7a4b1b4cf, potomku febbc8e81. Oba kontrakty wejściowe są identyczne w tych rewizjach. Brak BACKLOG-S34.md, zastosowano zakres ze zlecenia.

## Odtworzenie

`dotnet run --project artifacts/codex-g39-b1513-s25/proba`

SDK 10.0.404. Projekt kopiuje do obj źródła GateStopRuns, GateWaypoint, CompanyDirectory, DeliveryReceipt i DeliveryLedger. Bez atrap silnika i bez odczytu profilu. Logi [przed](przed.log) i [po](po.log) mają identyczne wiersze TryCreate. Próba bazowa z commitu c88ea123a rozpoznawała każdą dostawę oddzielnie. Usunięto końcową spację w wierszu pustego planu.

## Wyniki WORKING_VALUE

| Plan | Pozycje przed | Serie po | Indeks od zera / liczba |
|---|---:|---:|---|
| AABA | 4 | 3 | 0/2, 2/1, 3/1 |
| A?A | 3 | 3 | 0/1, 1/1 brak, 2/1 |
| ?! | 2 | 2 | 0/1 brak, 1/1 brak |
| pusty | 0 | 0 | — |
| AAA | 3 | 1 | 0/3 |
| ArAcAa | 6 | 6 | 0/1 do 5/1 |

A oznacza R/C/A. B zmienia bramę, r, c i a zmieniają wielkość liter kolejno w regionie, firmie i bramie. ? oznacza nieznaną bramę, ! identyfikator z samą spacją. TryCreate zwraca dla obu null. Build zachowuje każdy taki wpis jako osobny Run z IsResolved równym false. Przyjęto ArgumentNullException dla null zamiast całego planu. Sprawdzono indeksy, długości, pierwszy punkt każdej serii i niezmienność wejścia.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/GateStopRuns.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1513Tests.cs i .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Oba GUID występują pojedynczo w indeksie Git. git diff --check bez błędów. Bez zmian UI, scen, danych i zapisu. Testów GIS i visual-qa nie wykonywano. Unity UNVERIFIED zgodnie z D107. Lider uruchamia B1513Tests w zbiorczym EditMode fali 39.
