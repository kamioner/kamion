# B-1210 — pierwszy powrót do regionu

Gałąź codex-g36-b1210-s25, start a0ccf72ae zawiera 630693abc. Brak BACKLOG-S31.md, zakres według karty.

Wywołanie `RegionReturnSpan.Find(receipt.Visits, regionId)` zakłada ślad zakończonego kursu dostarczony przez wywołującego. Porównuje identyfikatory z rozróżnieniem wielkości liter, pomija etykiety. Zwraca null przy braku powrotu. Obie skórki mogą użyć tego samego wyniku. Bez zmian UI, profilu i kontraktu źródłowego.

## Dowody offline

`dotnet run --project artifacts/codex-g36-b1210-s25/proba` (SDK 10.0.404)

MSBuild kopiuje do obj rzeczywiste DeliveryLedger, DeliveryReceipt, ReceiptRegionRuns i RegionReturnSpan. Bez atrap silnika. Próba tworzy w pamięci syntetyczny opłacony kurs. Wszystkie dane prób to WORKING_VALUE. Wybrano A, etykieta każdej wizyty to jej indeks.

W [przed.log](przed.log) model ReceiptRegionRuns zwracał tylko odcinki. W [po.log](po.log) odcinki są identyczne, dodatkowo przeszło 8/8 asercji przypadków.

| Ślad | Przed, odcinki A | Po, indeks / liczba różnych |
|---|---|---|
| AABCBA | 0–1, 5 | 5 / 2 |
| AA | 0–1 | brak |
| XABACDA | 1, 3, 6 | 3 / 1 |
| ABA | 0, 2 | 2 / 1 |
| ABBC | 0 | brak |
| BCB | brak | brak |
| AaA | 0, 2 | 2 / 1 |
| pusty | brak | brak |

[GIS](gis.log) przez wgpy.cmd, 77 zaliczonych w 171,43 s. Zestawy test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/RegionReturnSpan.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1210Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj.

Unity UNVERIFIED według D107. Bez uruchamiania edytora, buildu i visual-qa. Lider uruchamia NUnit B1210Tests w zbiorczym EditMode fali.
