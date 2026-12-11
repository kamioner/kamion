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

## Zlecenia fikcyjne

1. **Piec nad Stawem — odbiór pieczywa.** SOURCED [O,G g0/z0,M,F509–511]. Obrys 389182333 po przecięciu z polem ma 12 477,36 m² (WKT zaokrąglone do cm), część zachodnia leży za szwem. Z Pogodnej 55805648 na 777075,73/591556,24 w stronę NW po kostce 42993684. Węzeł leży 0,27 m od miejskiej osi 130534 (odległość punkt–linia). Przecięcie ciągu rowerowego 3884486199, potem poprzeczny ruch parkingu i brama 3923391801 na 777056,17/591586,37. Dalej prywatne 389107264 i 389107253. Na z0 widać samochody przy zjeździe i zwężenie między halami. F510 pokazuje otwartą bramę przy pawilonie, ale przypisanie zdjęcia konkretnie do tego węzła jest UNVERIFIED.
   
   ESTIMATED [O] — kąt między osią Pogodnej od wschodu i pierwszym odcinkiem wjazdu około 92° (zmiana kursu). Okręgi przez trzy kolejne punkty osi 389107264 przy 777023,40/591639,32 i 777009,95/591639,77 mają promienie 27,7 i 21,2 m. Na pętli 389107253 przy 776990,76/591698,97 tylko 4,0 m. Liczone jako abc/(4 × pole trójkąta). Są to miary załamań polilinii. Przy samym skręcie z Pogodnej graf ma wspólny punkt, bez łuku. Rzeczywisty promień wjazdu, światło bramy i obwiednia naczepy UNVERIFIED. Sprawdzić cofanie na placu przed pętlą. Nie wyznaczać automatycznego zawracania.
2. **Kort i Siatka — dostawa sprzętu.** SOURCED [O,G z2/g4]. Od Wiejskiej naprzeciw Pogodnej do parkingu obok kortów. Szlaban 6491498336 (777412,35/591632,65) na 691705364, drugi 6491498335 (777394,88/591675,21) na prywatnym 692954663. Wspólny węzeł 2422801973 i prywatny 233973548, tagi 30 km/h. Nie trasować przez sąsiednie furtki na footway. ESTIMATED — rozważyć mały samochód dostawczy. Zgoda, wolna powierzchnia między autami i przejazd ciężarówki UNVERIFIED.

## Wskazówki wizualne

- SOURCED [F23,27,28,36,315,336,509–511] — zestawić niskie hale o długich okapach i dwukondygnacyjne usługi z wysokimi płytami. Przy blokach garaże, żywopłoty, żółte i kremowe szczyty. Na zakładzie biały tynk, ciemny cokół, komin. ESTIMATED [F526] około pięciu kondygnacji w widocznym szeregu. Nie rozciągać tej wartości na całą ulicę.
- SOURCED [F70,72,77,259,432,494] — zachować różnicę między drewnianym domem ze stromym czerwonym dachem, ozdobnym murem ceglanym i nową fasadą z zaokrąglonymi balkonami. Wieża kościelna jako punkt orientacyjny. F462 przedstawia stan przejściowy.
- SOURCED [F66,402,411,420,471,477,489,538] — przy lesie zwarty podszyt i białe pnie, w parku prześwity i ławki, na ulicy młode drzewa między kostką a asfaltem. ESTIMATED brzozy w F471, świerk w F23. Dokładne gatunki UNVERIFIED.
- SOURCED [F72,429,480,516,615,619,621] — dwuramienne słupy, żółte podstawy znaków na wysepkach, czerwone wygrodzenia i wiaty, włazy w kostce. Odtwarzać geometrię bez logotypów.

## Kamery kontrolne

ESTIMATED [O,G], E/N w metrach, azymut od północy siatki zgodnie z ruchem wskazówek zegara. Punkty do ustawienia po próbkowaniu NMT. Kierunki jazdy na szwach według kolejności współrzędnych OSM.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|776971|592255.31|128|Kopernika 249649182 do miasta|
|777320|591935|0|wyspa Nowakowskiego i pasy BUS|
|777400|592345|90|Wyszyńskiego, przejazdy rowerowe|
|777901|592916|270|Legionowa, przystanki|
|778412|592520|315|Skłodowskiej-Curie, pierzeja|
|778240|591850|20|11 Listopada, rozdział wlotu|
|777926.88|591103|22|11 Listopada, skraj lasu|
|777451.30|591103|334|Wiejska 86040772 na północ|
|777218|591540|0|zatoka i buspas|
|777075.73|591556.24|329|zjazd do zakładu|
|778900|591687|109|Zwierzyniecka, szew i limit masy|

Na przeciwnych jezdniach skontrolować wyjazdy 1447105901 na zachód i 303977282 na południe. Brak odbioru Unity.
