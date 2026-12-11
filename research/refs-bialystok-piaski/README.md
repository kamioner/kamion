# Piaski — referencje do generatora

**Decyzja dla lidera.** Do próby geometrii wybrać Kopernika → węzeł Nowakowskiego → Wiejska → Pogodna. Nie zatwierdzać trasy ciężkiej na wschodni szew ani dostawy przez prywatną bramę. OSM podaje na wschodzie 8 t. Brakuje odbioru znaków, zezwoleń i obwiedni manewru.

## Materiał i zakres

Pole (0,−2), EPSG:2180 E/N [776971,591103,779019,593151], środek 777995/592127 [tools/worldgen/regions.py, 1608–1611]. Karta w artifacts/codex-bialystok-plan-s25/zadania. Pliku ADR 0366 nie znaleziono w tej rewizji.

- SOURCED [O] © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Wyciąg OSM w drogi.csv, punkty.csv i relacje.csv podlega ODbL. Data/raw/osm/podlaskie-261108.osm.pbf, SHA-256 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. WKT w metrach, kolejność zgodna z way, pełne odcinki przecinające pole, także za szwem. 3623 highway i obrys 389182333. 1413 wybranych punktów w polu, 61 relacji restriction dotykających wybranych ways. Tagi JSON zachowują wyjątki i kierunki. Identyfikatory prowadzą do https://www.openstreetmap.org/way/355159744 (analogicznie node i relation).
- SOURCED [G] GUGiK, [WMS ORTO](https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolution), GetMap 1.1.1 Raster, EPSG:2180, JPEG. Dowody w artifacts/research-bialystok-piaski-s25. orto.jpg 4096² na bbox, 0,5 m/piksel zamówienia. z0–z3.jpg po 800² na 100 × 100 m, środki kolejno 777060/591580, 778900/591687, 777380/591640, 777218/591540. Data lotu i rozdzielczość natywna UNVERIFIED. orto.png to matryca 3 × 3. g0–g8.png w kolejności czytania pokazują osie samochodowe na turkusowo, obrys na żółto.
- SOURCED [M] UM Białystok, [Drogi_osie](https://services6.arcgis.com/jN5LJsqeW33UjdlH/arcgis/rest/services/Drogi_osie/FeatureServer/0). Lokalny drogi_osie.geojson obejmuje inne pole (41 obiektów, 0 przecięć). Zapytanie przestrzenne dla bbox w 2180 dało 138 osi po przycięciu, w tym po jednej dla każdej z ośmiu ulic. Nazwy miejskie obejmują „Marii Curie - Skłodowskiej”. Nie używać jednej osi miejskiej jako liczby jezdni. city.json i miasto.csv tylko lokalnie, licenseInfo puste, LEGAL_REVIEW_REQUIRED.
- SOURCED [F] manifest.csv zawiera 56 obejrzanych zdjęć Commons. Lokalnie Data/raw/refs/refs-bialystok-piaski, identyfikator strony w nazwie pliku. 41 CC0, 12 CC BY-SA 3.0, 3 CC BY-SA 4.0. Linki, autorzy, licencje i daty według extmetadata. GPS przeliczony z WGS84 i zaokrąglony do metra, dokładność geotagu UNVERIFIED. Brak potwierdzonego azymutu aparatu. Kadry historyczne służą do porównania, bez przenoszenia zdjęć, szyldów i znaków firmowych do gry.

## Ruch

SOURCED [O]. N to liczba way na osi bez path, cycleway i footway. Kolejne kolumny podają liczbę odcinków z oneway=yes, zakres jawnego lanes na way (wraz z buspasami), liczbę braków lanes, liczbę turn:lanes, węzły highway=crossing i traffic_signals. Wspólny node może należeć do dwóch ulic. To nie są liczby skrzyżowań. W ostatniej kolumnie L, P, W oznaczają lewo, prawo, wprost, + dopuszcza dwa manewry, ? oznacza puste pole.

|Ulica|N|→|pasy|brak|skręty|zebry*|światła|way i pasy od lewej|
|---|---:|---:|---|---:|---:|---:|---:|---|
|Kopernika|5|5|2–4|0|1|6|4|305352273 L W W P|
|Zwierzyniecka|32|27|2–4|4|12|20|10|249649184 L W W+P|
|Wiejska|19|17|2–5|1|8|8|6|247956990 L+W W P|
|Kaczorowskiego|21|21|3–5|0|10|12|6|247954115 L W W ? P|
|11 Listopada|14|9|1–2|3|2|10|2|707452269 L+W P|
|Wyszyńskiego|16|15|2–4|0|4|14|4|270490212 L W W+P|
|Legionowa|16|16|1–4|0|7|8|4|261468666 L ? W|
|Skłodowskiej-Curie|16|8|1–4|0|2|10|4|207923563 L W P|

*Przejścia w OSM nie zawsze mają oznakowanie poziome. Odcinki jednokierunkowe prowadzić od pierwszego do ostatniego node w drogi.csv. Brak oneway wymaga sprawdzenia. Na Wiejskiej 247956991 czwarty z pięciu pasów ma bus:lanes=designated i access:lanes=no w tej pozycji. Na 257253663 to trzeci z trzech. Nie wypełniać pustych kierunków automatycznie.

### Porównanie obrazu z grafem

|Miejsce|Obserwacja SOURCED [O,G]|Wniosek ESTIMATED|
|---|---|---|
|Nowakowskiego g1, F13, F140|217740752 oraz 257253669–71 mają junction=circular. Na obrazie zaokrąglona kwadratowa wyspa, cztery poprzeczne ciągi przejść, wydzielone łuki poza obwodem.|Zachować przebieg pasów i sygnalizację. Nie zamieniać na małe rondo z domyślnym pierwszeństwem.|
|Jastrzębskiego g6|213237467 roundabout, sett, bez linii. Na orto jednolita jasna tarcza z punktem pośrodku, bez wyraźnej wysokiej wyspy wielkości wnętrza osi.|Nie wyciągać pełnego krawężnika z okręgu OSM. Przejezdność środka UNVERIFIED.|
|Wiejska/Pogodna g4, z3, F516/521|49 bus_stop w polu, brak tagów bay w wyciągu. Przy 5948362184 i 5948362181 widać autobus w poszerzeniu przy peronie, obok pas BUS.|Dodać lokalny obrys zatoki w osobnej korekcie. Nie powielać na wszystkich przystankach.|
|Zwierzyniecka/Białowieska g5, z1|355159744 bez lanes. Widoczna jedna jezdnia z linią osiową i zebrą, pas zieleni oddziela ciąg pieszo-rowerowy 327730869.|Dwa pasy łącznie ESTIMATED w tym przekroju. Nie dublować jezdni na szwie.|
|11 Listopada g2, F480|Rozdzielenie wlotu w obrębie wysp, przejścia odsunięte od środka, północno-zachodni narożnik przy bieżni.|Zachować lokalne wyspy. Na południu osobno sprawdzić 1019693866, lanes=2, maxspeed=50.|
|Wyszyńskiego/Kaczorowskiego g3|Czerwone przejazdy obok zebr i trójkątne powierzchnie między torami jazdy.|Budować przejazdy osobno od pasów samochodowych.|

Rozbieżności dotyczą szczegółów przekroju i brakujących tagów. W sprawdzonych wycinkach nie potwierdzono brakującego połączenia drogowego. Orto nie rozstrzyga treści tabliczek.

### Ograniczenia

SOURCED [O]. Maxweight=8 na Zwierzynieckiej 192240485, 236769918, 261469444, 268172018, 355159744, 599065732, 1322713309. Także na Branickiego 572651593 i 1123136546. Maxweight=10 na dojazdach 259475770, 1385591260, 1385591262. Hgv=no na 225781704 i Grunwaldzkiej 226923584. Maxheight=4.2 na 248543491 (motor_vehicle=private) i 822325203 (access=no). Dziewięć highway=stop, m.in. 316700290 i 2998203332 w rejonie węzła Nowakowskiego. Zachować direction i side. Relacja 3185863 wyklucza lewy skręt z 274888427 przez 260019498 na 268172018.

UNVERIFIED — fizyczne B-16, B-18 i B-20, wyjątki oraz aktualność znaków. Tagi wysokości, masy i STOP są wskazówkami do kontroli, nie dowodem wyglądu znaku. Nie przenosić STOP na sąsiednią jezdnię.
