# B-1515 · codex-g39-b1515-s25

Start 56bd151e3 zawiera febbc8e81. Zmiany w game/Assets/_Project obejmują Gameplay/GatePositionRevision.cs i Tests/EditMode/B1515Tests.cs wraz z dwoma unikalnymi .meta.

## Próba offline

`dotnet run --project artifacts/codex-g39-b1515-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje do obj rzeczywiste GateWaypoint, CompanyDirectory, DeliveryReceipt, DeliveryLedger i GatePositionRevision. Bez atrap silnika. proba/Program.cs tworzy katalogi i odczytuje każdy punkt przez TryCreate. Odtworzenie samej bazy w commicie 42ef4610e.

Dane WORKING_VALUE w metrach, region r, firma c. baza.log zawiera odczyty obu wersji bez porównania. po.log powtarza wejścia i potwierdza 12 kontroli. Wynik obejmuje 2 wspólne, 1 usunięty i 1 dodany punkt.

| Brama | Przed (E,N,H) | Po (E,N,H) | Wynik |
|---|---|---|---|
| A | 10,20,7 | 7,24,6 | ΔE −3, ΔN +4, poziomo 5, ΔH −1 |
| B | 1,2,3 | 1,2,5 | poziomo 0, ΔH +2 |
| C | 0,0,0 | brak | usunięta |
| c | brak | 0,0,0 | dodana |

CompanyDirectory nie wylicza kluczy. Wywołujący dostarcza kompletne listy GateWaypoint. Pominiętego klucza nie da się odróżnić od usunięcia. Puste listy są poprawne. Brak listy lub punktu, duplikat i przepełnienie zgłaszają wyjątek. Wynik tylko do odczytu dla obu widoków.

## Odbiór

Budżety GIS z komendy w STATUS.md przeszły, 77 testów w 153,31 s (gis.log). Bez zmian widoków, profili, scen ani danych. Unity i cztery testy NUnit UNVERIFIED według D107. Bez renderów. Lider uruchamia EditMode zbiorczo przy odbiorze fali 39.
