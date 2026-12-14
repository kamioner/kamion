# ADR 0546 — Kafel semantyczny i wspólna biblioteka

Propozycja 14.12.2026, do decyzji lidera. Zgoda właściciela na eksperyment. #12 pozostaje bez zmian. Wszystkie budżety, skale docelowe i progi niżej to WORKING_VALUE.

## Kontrakt docelowy KTL2

Little endian. Nagłówek magic, wersje schematu, generatora i biblioteki (u32), ID siatki i początek EPSG:2180 w cm (i64), baza EVRF w cm (i32), seed u64, hash źródeł i authored_overrides SHA256. Katalog sekcji (typ, wersja, offset, długość skompresowana i surowa, liczność, CRC32). Niezależne bloki LZ4, sprawdzenie limitów i zakresów przed alokacją. Niezgodny hash biblioteki lub błędna sekcja krytyczna blokuje wjazd. Lokalnie E,N po 4 cm u16 od SW, wysokość w cm u16 ponad bazę, wyjątki i32 dla obiektów poza zakresem. Świat Unity E,U,N.

|Sekcja|Dane|MB/kafel, scenariusz|
|---|---|---:|
|Graf|ID węzłów granicznych, krawędzie skierowane, łamane delta, niweleta, spadek poprzeczny, przekrój, łuki, klasa, nawierzchnia, most, pasy i zakazy|0,20|
|Zabudowa|ID, pierścienie z otworami, rzędna, wysokość, typ, okap, kalenica, dach, fasada, wyjątki hero|0,25|
|Pokrycie|pierścienie pól, lasu, wody, podwórek, priorytet, wariant materiału|0,15|
|NMT|bloki 64 m, krok 2 m przy grafie, 8 m dalej, poprawki 0,5 m pod stykiem koła, współdzielone krawędzie|0,85|
|Punkty|komórki 64 m, słownik prototypów, pozycja, yaw, skala, wariant, flaga fizyki|0,30|
|Kolor opcjonalny|512² BC1 bez mipów, tylko z prawem redystrybucji|0,131072|
|Indeks i wyjątki|ID zapisów, zależności, granice|0,10|

Razem 1,981072 MB × 5065 = 10,034 GB przed wspólną biblioteką. Przy limicie 20 GB zostaje 9,966 GB. Bez koloru 9,37025 GB. To hipoteza alokacji, nie prognoza rozkładu miast. Dla Polski limit liczby kafli = (100–200 GB minus biblioteka) / średnia ważona. Wymaga spisu kafli, deduplikacji i pomiaru p95 osobno dla miast. Brak gwarancji dolnego celu.

## Powtarzalność i zapis

Offline posortować po trwałym ID źródła i indeksie części. Jeden właściciel granicy (półotwarte bbox), sąsiad dostaje identyczne próbki i pas kontekstu. Na styku rozbić gruby bok w węzłach drobnego. Stałe przekątne i kolejność indeksów. Fizykę wyprowadzać z punktów całkowitych i tabel przekrojów, zaokrąglać do najbliższej z remisami do parzystej. PCG32 z klucza SHA256(seed, ID, typ detalu), osobny strumień per obiekt. Wynik Jobs składać po ID, bez zależności od kolejności zakończenia. LOD i pogoda nie zmieniają kontaktu. Zapis zawiera wersje, hash, ID segmentu, kilometraż i różnice obiektów. Zachować poprzedni pakiet do migracji ID, brak mapowania wymaga bezpiecznego punktu startu. Testować hash buforów kolizji Windows x64 na dwóch CPU, przy różnej liczbie workerów i po powrocie do kafla. PhysX nie gwarantuje identycznej symulacji.

## Zakres KTL1

tools/tilelab/pack.py zapisuje surowy wycinek, bez kompresji i biblioteki. Knyszyn-w, 47 krawędzi z próbkami wysokości NMT, 348 prostokątów obróconych zamiast pierścieni, 12345 punktów, trzy kamery. 820961 B w tym teren 616480 B. Typ dachu zastępczy według wysokości, inspiracja research/podlasie/wies i miasteczka. Brak pokrycia, koloru, detalu skrzyżowań, pełnej skali propsów i pochylenia drzew. Bez losowania. Eksperyment nie kwalifikuje formatu do zapisów.

## Migracja

1. Zostawić w tools/worldgen ingest OSM i GUGiK, uzgodnienie szwów, graf, profile, korekty NMT z build_world, ekstrakcję BDOT/LoD, typologię i dobór punktów. Eksporter równoległy przed GLB. Zachować GLB jako wzorzec. Deduplikować art-source według hasha i licencji.
2. Przenieść teselację, UV, LOD, składanie instancji i uproszczone collidery do runtime. Najpierw porównać kontakt kół i kamery na jednym kaflu. Następnie para sąsiadów i test anulowania przy nawrocie.
3. WorldStreamer wybiera dostawcę z manifestu per kafel. Adapter scen zachowuje LoadSceneAsync i UnloadSceneAsync. Adapter KTL czyta asynchronicznie, sprawdza hash, planuje Jobs, publikuje root na głównym wątku. StreamingPolicy zachowuje wybór sąsiadów, rezerwuje też scratch, kolizje i obie strony szwu. Najpierw pas jazdy, potem widok, potem detale. Przy braku gotowości zatrzymać pojazd na dotychczasowej granicy. Anulowanie unieważnia generację, kończy uchwyty Jobs i zwalnia bufory oraz referencje biblioteki po odpięciu fizyki.
4. Osobny player A/B z tą samą trasą i pogodą. Przejazd pełnej pętli #12 z fallbackiem tylko na granicy kafla po sprawdzeniu wersji. Bramka docs/PERFORMANCE_BUDGETS.md i tools/pcperf/budgets, test zapisów i licencji przed wycięciem scen. Nie dodawać obu reprezentacji do dystrybucji.

