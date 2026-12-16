# B-1305 — wynik offline PASS

Gałąź codex-g37-b1305-s25, start 54b617500 zawiera a0ccf72ae. Wobec braku BACKLOG-S32.md zastosowano zakres z karty. Wszystkie dane prób to WORKING_VALUE, kwoty w PLN.

## Porównanie

W przed.log i po.log zapisano te same wejścia. Przed zmianą FuelLedger.Snapshot.TotalCost wynosi 21 dla wszystkich paragonów. Po zmianie suma bazowa nadal wynosi 21. FuelExposureOpen zwraca osobny podział.

| Kurs (początek GUID) | Payment | Cost | Wynik |
|---|---|---|---|
| 00000001 | null | 4 + 6 | otwarty 10 |
| 00000002 | 0 | 9 | rozliczony, pominięty |
| 00000003 | null | brak | otwarty 0 |
| 00000004 | brak kursu | 2 | bez dopasowania 2 |

OpenCost = 10, UnmatchedCost = 2. PASS także dla pustego wejścia, niezmienionych tablic i remisu 0,1 + 0,2 = 0,3 w kolejności kursów. Wejście zakłada rejestry jednej firmy z unikalnymi GUID kursów zgodnie z DeliveryLedger. Logika czyta Cost z paragonów.

## Powtórzenie z katalogu worktree

    dotnet run --project artifacts/codex-g37-b1305-s25/proba

SDK 10.0.404, kod wyjścia 0. proba/proba.csproj kopiuje do obj źródła FuelExposureOpen, FuelLedger, DeliveryLedger, DeliveryReceipt i RefuelVolume. proba/Program.cs wykonuje asercje. proba/UnityStubs.cs zawiera atrybut SerializeField i nieużywane Application, Resources, TextAsset, JsonUtility, które zgłoszą wyjątek przy próbie odczytu. Ostrzeżenia CS0649 dotyczą pól EconomySettings w środowisku bez deserializacji Unity.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/FuelExposureOpen.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1305Tests.cs i .meta
- artifacts/codex-g37-b1305-s25/ zawiera powyższy projekt próby, przed.log, po.log, STATUS.md i WYNIKI.md.

Unity UNVERIFIED (D107). Lider uruchamia Game.Tests.B1305Tests w EditMode przy odbiorze fali. Testy tworzą rekordy przez refleksję z uwagi na wewnętrzne konstruktory. Bez zmian UI, profilu i danych świata. Nie uruchamiano Unity, visual-qa, build_world ani testów GIS.
