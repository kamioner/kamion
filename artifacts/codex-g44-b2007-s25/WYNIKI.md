# B-2007 · odbiór offline

Gałąź codex-g44-b2007-s25 startowała z fd50d375b3 (zawiera e2bbd0c2d4). Brak BACKLOG-S39.md, zakres według karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g44-b2007-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i ReceiptHoldScope.cs do obj przed kompilacją. Bez atrap silnika. Program.cs sprawdza wyniki własnymi asercjami. Logi [przed](przed.log) i [po](po.log).

## Scenariusz WORKING_VALUE

Manifest (karton, paleta, partia) obejmuje D/P3/L2, C/P2/L1, B/P1/L2, A/P1/L1. Blokady obejmują karton A (scan), paletę P1 (seal), partię L1 (quality) i paletę p1 (foreign).

Przed zmianą CargoFit podawał wyłącznie zgodność. Po zmianie null nadal daje Unknown, None daje Incompatible, a Pallets daje Compatible. Tylko ostatni wariant rozwija cele.

| Cel | Oczekiwano i uzyskano |
|---|---|
| A | quality, scan, seal |
| B | seal |
| C | quality |
| D | poza kontrolą |
| p1 | nierozpoznana paleta, foreign |

Wynik obejmuje 3 z 4 kartonów i 1 nierozpoznany cel. Przyjęto unikalne powody na karton i osobny wpis dla każdej nierozpoznanej blokady. Kolejność kartonów i powodów jest porządkowa (Ordinal), brakujące cele według rodzaju, ID i powodu. Powtórzony karton, puste pola i błędny rodzaj blokady powodują wyjątek. Sprawdzono int.MaxValue jako nieznaną flagę i rodzaj celu. Brak arytmetyki kwot, czasu lub liczników i brak odejmowania w porównaniach. Wejście opisuje aktywne blokady jednej dostawy.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptHoldScope.cs i .meta
- game/Assets/_Project/Tests/EditMode/B2007Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i budzet.log.

.NET PASS. Cztery zestawy GIS przez wgpy.cmd, [77 testów przeszło](budzet.log). Komenda w STATUS.md.
Unity UNVERIFIED zgodnie z D107. Lider uruchamia B2007Tests w zbiorczym EditMode. Bez zmian widoków, zapisu i scen, bez visual-qa i PNG.
