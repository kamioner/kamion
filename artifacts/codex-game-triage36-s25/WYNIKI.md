# Fala 36 · wynik zlecenia

S30 miało 16 pozycji i 16 kart fali 35. WIP 005cbffb5 dodaje docs/owner/BACKLOG-S31.md, WIP 65b1b756e dodaje zadania/b1201.md–b1215.md. Zmieniono też STATUS.md i niniejszy raport.

## Kolejność i zależności

1. Do wspólnego artifacts/lead-s25/queue.txt dopisano codex-g36-b1201-s25 do codex-g36-b1215-s25 w kolejności numerów. Karty są niezależne, mogą pracować równolegle. Każda zawiera własny zakres również przed integracją S31. Źródła tylko do odczytu z 630693abc wymieniono w [indeksie](../../docs/owner/BACKLOG-S31.md). B-1201–1203 korzystają z CompanyDaySeries, B-1204–1206 z FuelLedger, B-1207–1208 z OfferMargin, a B-1209–1215 kolejno z EmptyMileage, DeliveryReceipt, GateWaypoint, ClientUnlockEvidence, DeliveryLedger, TripNetSummary i DepartureOffers. Żadna nie wymaga kodu fali 35.
2. codex-odbior-g34-g35-s25 obejmuje dwie poprzednie fale z uwzględnieniem osobnego odbioru g34. W historii bazy znaleziono 0 wpisów merge: codex-g35-*. Lider powinien sprawdzić pokrycie g35 po integracji i powtórzyć odbiór brakujących kart. Kolejność w kolejce nie gwarantuje kolejności scaleń.
3. codex-game-triage37-s25 otrzymał kopię instrukcji z przesunięciem numerów i informacją o zajętym S31.

## Kontrola

Od 0 do 15 kart, od 0 do 17 nowych task.md. Odczyt wszystkich plików po zapisie zgodny z przygotowaną treścią. Potwierdzono 17 kolejnych nazw na końcu kolejki bezpośrednio po dopisaniu. Dowody we wspólnym katalogu artifacts w podkatalogach o nazwach zleceń oraz w codex-game-triage36-s25/zadania.

PowerShell sprawdził ID zadania, D107, dotnet run, NUnit, STATUS.md i UNVERIFIED w każdej karcie. 60 ścieżek C# i .meta, 60 unikalnych, 0 istniejących. Select-String dla nazw typów i testów w 3293 dokumentach zadania/*.md i task.md oraz rg w kodzie _Project nie wykazały kolizji. Każde zadanie zapisuje raport i dziennik we własnym katalogu. Kontrola nie obejmuje przyszłych zmian.

Tylko dokumenty i zlecenia. Bez zmian gry, Unity, visual-qa, build_world, GIS, push i scalania. Wyniki funkcji i wykonanie zleceń pozostają UNVERIFIED. Lider po integracji powinien objąć g36 następnym zbiorczym odbiorem D107.
