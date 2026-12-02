# ADR 0358 — Skrajnia projektowa i dostęp HGV w grafie

Status do odbioru przez lidera, 02.12.2026. B-009, uzupełnienie ADR 0150, 0164 i 0307.

## Decyzja

- `design_clearance_m` zapisuje 5,00 m dla A/S i 4,50 m dla pozostałych klas na podstawie § 80. Obejmuje jezdnię danej krawędzi. Klasa jest wnioskowana z `highway` oraz numeru S przy `trunk(_link)`, więc atrybut ma `src=default` i `conf=low`. Rzeczywista wysokość pod obiektem jest UNVERIFIED. [Dz.U. 2022 poz. 1518](https://eli.gov.pl/api/acts/DU/2022/1518/text.html)
- KRTG i znaki korzystają z liczbowego `maxheight` o pochodzeniu OSM lub `authored_override`. `maxheight=default` daje `0` w KRTG. B-16 na konstrukcjach powstaje według ADR 0307. W Tykocinie 3,70 m jest przypadkiem kontrolnym.
- Oficjalne korekty `truck_access.authored.json` mają pierwszeństwo. W obrębie jednego źródła `maxweight:hgv` ma pierwszeństwo przed `maxweight`. `hgv=no` zatrzymuje tranzyt również przy masie liczbowej. Para OSM `hgv=no` i `goods=delivery` zachowuje limit masy i korzysta z istniejącej flagi dojazdu do celu. W trybie zleceń planer wymaga celu dostawy. Ogólne zamknięcie lub urzędowy zakaz HGV wyłącza domniemany wyjątek OSM. Połączenia `hgv=no` z masą lub domniemanym wyjątkiem są wypisywane jako UNVERIFIED. Komunikat dla odcinka Mickiewicza potwierdza próg 8 t. Zakres dwóch krótkich nieotagowanych odnóg i data wdrożenia są UNVERIFIED. [Komunikat ZDM z 19.11.2025](https://www.bialystok.pl/pl/aktualnosci/zmiany-w-ruchu-wokol-ulicy-suchowolca.html)
- `toll:hgv` na zmapowanej jezdni głównej S8 pochodzi z listy e-TOLL od 01.02.2026. OSM trafia osobno do `toll:hgv:osm` do porównań. Ostatni ustawowy odcinek kończy się przy Choroszczy (DP 2287B). Przypisanie obu granic do węzłów OSM jest UNVERIFIED co do dokładności geodezyjnej. Poza 333 zmapowanymi ways stan należy ustalić ze źródła, zwłaszcza dla łącznic i po podziale way. [Lista KAS](https://etoll.gov.pl/system-e-toll/siec-drog-platnych/) · [Dz.U. 2026 poz. 33](https://eli.gov.pl/eli/DU/2026/33/ogl)

## Integracja

KRTG v2 i v3 zachowują pole `maxheight_cm` i flagę `F_HGV_DESTINATION`. V3 dodaje sekcję restrykcji via-way. Skrajnia projektowa i e-TOLL są metadanymi grafu drogowego. Zajęte bity flag KRTG nie pozwalają dopisać pola opłat bez rozszerzenia formatu.

Po scaleniu lider odświeża grafy i pliki KRTG dla wdrażanych kafli. Raport przed i po, lista redo oraz kontrola High clear/overcast są przekazane w `artifacts/codex-b009-clearance-s25/WYNIKI.md`.
