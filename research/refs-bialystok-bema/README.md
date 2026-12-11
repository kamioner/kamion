# Białystok – Bema | referencje do generatora

Najpierw sprawdzić wjazd od Składowej na plac 228404366. Dwa pozostałe dojazdy od Kopernika wyłączyć z propozycji zleceń. Żaden przejazd ciężarówki nie jest potwierdzony.

## Jak odczytać pakiet

- SOURCED [tools/worldgen/regions.py, karta bialystok-bema] E/N w metrach, EPSG:2180, prostokąt 774923–776971 × 591103–593151. ADR 0365 podano na karcie, brak osobnego pliku w tej gałęzi.
- SOURCED [OSM] © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright), Geofabrik Data/raw/osm/podlaskie-261108.osm.pbf, 08.11.2026. drogi.csv obejmuje 1764 ways z highway przecinających pole, także piesze. E/N to środek długości w polu, xy to pełna geometria w kolejności nodes, zaokrąglona do 0,1 m. Zachować odcinki za szwem. punkty.csv obejmuje 782 węzły z wybranymi tagami drogowymi. Łączyć po ID węzła. Puste pole = brak tagu. Brak analizy relacji restriction i warunków czasowych.
- SOURCED [UM] [Drogi_osie](https://services6.arcgis.com/jN5LJsqeW33UjdlH/arcgis/rest/services/Drogi_osie/FeatureServer/0), zapytanie 12.12.2026, envelope jak wyżej, inSR 2180, outSR 4326, wynik city.json w katalogu surowym. Lokalny manifest bialystok-open-data wskazuje inny bbox. Nowy odczyt dał 105 obiektów. Wszystkie siedem nazw obecne, objectid w tabeli. Osie nie określają dopuszczenia HGV. Licencja miejska UNSPECIFIED / LEGAL_REVIEW_REQUIRED, wyłącznie kontrola, bez importu do gry.
- SOURCED [O,D] Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl). Otwarte ORTO RGB 27.05.2024, 0,25 m, 4/4 SHA zgodne z Data/SourceManifests/wave-offline-orto-bialystok-bema.json. Arkusz b-3-1 bez rozpoznanego EPSG w Rasterio, przyjęto PL-1992 z manifestu i transformację pliku. orto.png (O) i detal.png (D) po 12 pól 120 × 120 m, północ u góry. porownanie.png nakłada osie OSM na D1,4,10,5,7,11. Żółte drogi, turkusowe service, czerwone gate lub bus_stop. Różne roczniki, nie korygować automatycznie.
- SOURCED [M,C] manifest.csv stanowi osobny katalog zdjęć bez geometrii OSM. 34 Mapillary [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), 19 Commons CC0 i 2 Commons [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Autorzy i linki w wierszach. Pliki Data/raw/refs/refs-bialystok-bema/<id>.jpg. M = foto.jpg od 1, C = commons.jpg od 0, miniatury z numeracją. Pominąć M20 (powtórzenie pozycji), C2 i C3 (wnętrza). Azymut Mapillary z compass_angle, Commons UNVERIFIED. Wyłącznie referencje, pominąć reklamy i nazwy handlowe. Dowody w artifacts/research-bialystok-bema-s25/.

## Przekroje i sterowanie

SOURCED [OSM, UM]. Nazwane odcinki trunk/primary/secondary/tertiary/residential/unclassified bez łącznic. Rozkład podaje liczby ways według lanes od 1 do 4 oraz bez tagu. Dla dwukierunkowej drogi lanes obejmuje oba kierunki. X/S liczy węzły crossing i traffic_signals na tych ways, także oddzielne węzły obu jezdni.

| Oś i UM objectid | 1/2/3/4/? | oneway=yes / razem | X/S | Wskazówka z tagów i obrazu |
|---|---|---|---|---|
| Kopernika 130803 | 0/13/4/1/0 | 18/18 | 14/4 | O9, 385764658 prosto/prosto/prawo, 385764660 dwa lewe. Zachować rozdział wyspą. |
| Składowa 131255 | 1/16/9/2/1 | 28/29 | 17/5 | 263565380 lewy i dwa bez opisu. 385764558 bez liczby pasów. D10 autobus na przeciwnej jezdni. |
| Hetmańska 130855,131975 | 0/13/6/0/1 | 19/20 | 11/4 | 266053344 lewo/prosto/prosto+prawy. Nie przenosić na boczny residential 227906687. O5 dwie jezdnie. |
| Octowa 131125 | 0/4/2/1/0 | 2/7 | 4/0 | 850628356 dwa pasy. O4 rozdzielenie na 56938798 i 56938799, C11 trójkąty ustąpienia. |
| Popiełuszki 130555 | 0/3/4/2/0 | 9/9 | 8/3 | 247957541 lewo+prosto/prosto/prosto/prawo, O8. |
| Pogodna 130534 | 1/5/1/1/0 | 3/8 | 5/1 | 396570187 w kolejności way ku SW lewo/prosto/prawo oraz pas przeciwny, O7. |
| Bohaterów Monte Cassino 130594 | 0/6/6/0/1 | 12/13 | 4/2 | 28585930 lewo/prosto/prosto, M23–24. 525216724 jawnie dwukierunkowy. |

SOURCED [D9, M17–18, OSM] Plac Fieldorfa ma cztery odcinki junction=circular wokół trawiastej wyspy, sterowanie światłami. Nie wymuszać domyślnego pierwszeństwa ronda. W całym zbiorze brak junction=roundabout. Na wschód zachować przejazd pod koleją [M15–16].

SOURCED [OSM] W polu 192 crossing, 26 traffic_signals, 34 bus_stop, 183 street_lamp. Węzły stop 2998392823 i 8340185850 sprawdzić pod B-20. PL:B-1 na 2935760972 przy Octowej. Grunwaldzka 226923584 hgv=no przy granicy E. 17 punktów z maxheight i service 62126506 z limitem 2 m. Uwaga na zapis 1,5 na 13173982730. UNVERIFIED fizyczne tarcze B-16/B-18/B-20, brak maxweight w eksporcie nie potwierdza swobody wjazdu.

## Rozbieżności i luki

- ESTIMATED [D1, C5, C9, 355151584] Octowa ma lanes=4. W przekroju 775614/591847 przy obu krawędziach stoją pojazdy, w tym naczepy. Nie da się potwierdzić czterech wolnych pasów na całej długości. Zachować strefy postoju, nie wymuszać zwężenia bez nowszego obrazu.
- ESTIMATED [D5, D7, D10, D4] Brak bus_bay na ways. Przy 5948372107 i 3458961857 widać poszerzenie po stronie przystanku, przy 5948467619 autobus obok pasa ruchu. Kandydaci na zatoki. Przy 5948372087 na Pogodnej brak jednoznacznego obrysu zatoki. Czerwone punkty leżą także na chodniku, nie wyznaczają osi zatrzymania.
- ESTIMATED [D11, O11] Pętla 1308643960 na otwartym placu nie ma wyraźnie wydzielonej jezdni na całym obwodzie. Użyć jako śladu manewru, nie stawiać krawężników po obu stronach. D10 dojazd 174137024 przy drzewach częściowo przesłonięty. UNVERIFIED ciągłość. Brak pewnej podstawy do przesunięcia osi głównych.

## Zlecenia fikcyjne

1. **Skład Jasny, 228404366**. SOURCED [OSM, D2, D11] Składowa 237039090 na SE → odnogi 1308643958/59 → brama 12118894815 (775955,01 / 591614,97) → 1308643960. Dwie prostokątne hale, utwardzony plac z samochodami. ESTIMATED odstęp sąsiednich włączeń na jezdni ok. 14,6 m, od bramy do zachodniego węzła placu po osi ok. 37 m. Brak tagu dostępu na bramie. UNVERIFIED zgoda, światło bramy, tor naczepy i wyjazd. Alternatywa 309692927 private odpada.
2. **Magazyn Łuk, 1192582191**. SOURCED [OSM, D12, O12] Kopernika 985226451 → 220673717 → 242878126. Brama 13311585711 na 776235,86 / 592483,38 ma access=no i maxheight=2. 210298223 również access=no. Punkt z karty wypada przy torach. Odrzucić dla ciężarówki.
3. **Hala Północna, 1167321217**. SOURCED [OSM, O3] Kopernika 985226451 → 426427883 → brama 4257392692 (775917,27 / 592306,11) → 249634279 access=no. Na obrazie ciasny wjazd między zabudową i parkingiem. Odrzucić.

ESTIMATED [drogi.csv] Najmniejsze promienie okręgów przez kolejne trójki punktów xy na 1308643959, 242878126 i 249634279 wynoszą odpowiednio 25,4 / 38,6 / 4,8 m (iloczyn boków podzielony przez czterokrotność pola trójkąta). Pomiar osi wewnątrz way silnie zależy od próbkowania. Rzeczywiste promienie wlotów, skrajnia i obwiednia zestawu UNVERIFIED.

## Wygląd i kamery

SOURCED [C4–12] Octowa i Składowa mają niskie hale o płaskich dachach, dwukondygnacyjne fronty z powtarzalnymi oknami, biel z niebieskim detalem, szarą blachę, żółty tynk, siatkę i przesuwne bramy. Zestawić asfalt z betonowymi płytami i czerwonym brukiem. Zostawić przerwy w zieleni na wjazdy. [C14–22] Pogodna łączy drewniany dom ze spadzistym dachem, jasne bloki, cztery kondygnacje czerwonej elewacji, żółte poręcze i słupki. [M1–7, M12–16] Na Kopernika podwójne oprawy w pasie rozdziału, na Hetmańskiej łukowe pojedyncze, pod torami ciepłe światło. [C5,7,10,22, M9] Kolumnowe iglaki, wysokie wąskie drzewa, rzędy liściastych i stożkowe iglaki. ESTIMATED pokrój żywotników, topól i świerków. Gatunki i obecny stan budowy z C13 UNVERIFIED.

Kamery E/N/azymut w stopniach od północy zgodnie z ruchem wskazówek. SOURCED [M] po zaokrągleniu, ESTIMATED [C] kierunek roboczy. Wysokość pobrać z terenu podczas odbioru.

| cel | E | N | azymut |
|---|---:|---:|---:|
| M1 Kopernika |776533|592457|91|
| M14 Hetmańska |775357|592641|193|
| M17 plac przy Popiełuszki |775230|592284|221|
| M24 Monte Cassino |776576|592984|6|
| M28 węzeł Składowej |775733|592169|77|
| C9 Octowa |775591|591850|59|
| C16 Pogodna |776805|591402|62|
| D11 wjazd Składowa ESTIMATED |775962|591630|205|
