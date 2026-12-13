# ADR 0370 — Kafel Białystok Dojlidy Górne

Status: do odbioru lidera. Kafel nr 10, fala miejska 2.

## Pole i źródła

Pole (2, −4) obejmuje pełny prostokąt 2048 × 2048 m. Bbox EPSG:2180 to [781067, 587007, 783115, 589055]. Kotwica ma współrzędne 782091 E, 588031 N i 152,66 m w PL-EVRF2007-NH. RDZEŃ czyta powiat 2061 i dodatkowy powiat 2002. Połączenia poza granicą miasta zostają w grafie.

Przypięto NMT GUGiK 2025 i ortofoto GUGiK 2024 z planu ingest `9fe5a40fd`. OSM pochodzi z `podlaskie-261108.osm.pbf`, © OpenStreetMap contributors, ODbL 1.0. Źródło rastrów, BDOT10k i LoD — Główny Urząd Geodezji i Kartografii. Orto jest materiałem porównawczym. Maski 8192² orto i 2049² NMT mają po 0 braków. Graf ma 376 węzłów i 395 krawędzi, a warstwa budynków 1581 obiektów.

## Trasa kontrolna

Początek w zachodnim cięciu Adama Mickiewicza `977514049` (781067, 588332,800). Dalej `553340156` i `47999634`. Koniec na Białostockiej `256316807` (781711,546 E, 587007 N). W grafie 1476,22 m, 21 węzłów, odcinki dwukierunkowe z OSM `surface=asphalt`. Brzoskwiniową, ulicę Dojlidy Górne i Olmoncką objęto odrębnymi punktami QA. Bez korekt przebiegu. Jedyna reguła w `overrides.yaml` włącza ślady zużycia dachów P2.5.

Wykaz przystanków powiatowych potwierdza ciąg 1484B przez Stanisławowo i Solniczki. Komunikat miasta o 8 t na Mickiewicza dotyczy odcinka Kuronia–Ciołkowskiego. Miejscowy plan oznacza Brzoskwiniową i Dojlidy Górne jako drogi lokalne na wskazanym obszarze. Aktualność oznakowania na wlotach badanego odcinka, ograniczenia masy, wysokości i nacisku, promień dostępny dla zestawu oraz działka pod zlecenie pozostają UNVERIFIED. [Wykaz powiatu](https://edziennik.bialystok.uw.gov.pl/WDU_B/2025/515/oryginal/akt.pdf#page=17), [komunikat miasta o organizacji ruchu](https://www.bialystok.pl/pl/aktualnosci/zmiany-w-ruchu-wokol-ulicy-suchowolca.html), [MPZP](https://www.bip.bialystok.pl/resource/94030/124210/LXXXI-1105-24.pdf#page=6).

## Szwy

| Bok | Sąsiad | Wlot główny | Węzły na brzegu |
| --- | --- | --- | ---: |
| N | bialystok-dojlidy-kolonia | Dojlidy Górne 349660706 | 7 |
| E | bialystok-dojlidy-zabludowska | Drogi niższych klas, w tym Wiejska 461131659 | 5 |
| S | bialystok-dojlidy-solniczki | Białostocka 256316807 | 13 |
| W | bialystok-dojlidy-izabelin | Olmoncka 208415200, Adama Mickiewicza 977514049 | 5 |

Współrzędne, kierunki i wysokości węzłów zawiera `graph-audit.json`. Odbiór geometrii po stronie obu kafli i przejazd w playerze pozostają otwarte. Menu, katalog, zestawy buildów, linki tras i graf streamingu integruje lider.

W planie ingest czterech sąsiadów pin NMT to 2025. Na każdym boku zgadza się SHA dwóch wspólnych arkuszy NMT i dwóch ORTO. Różnice przetworzonej niwelety i wpływ klipowania jezdni pozostają do pomiaru na produktach sąsiadów.

## Aktualizacja odbioru offline

Po scaleniu main ponownie zmierzono wszystkie cztery pary. Dla 30 dróg stwierdzono 0 FAIL, 0 UWAGA i 3 przejścia przekroju (538815014, 208415200, 926385511). Na Białostockiej różnica XY wynosi 0 m. Weryfikacja osi nie rozstrzyga o wysokości powierzchni GLB. Dla Izabelina i Solniczek brakuje raportów roads_qa drugiej strony. [Pomiary](../../artifacts/bialystok-dojlidy-gorne/pairs.md) i [warunki odbioru](../../artifacts/bialystok-dojlidy-gorne/WYNIKI.md).