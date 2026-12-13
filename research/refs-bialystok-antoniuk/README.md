# Antoniuk | referencje dla ruchu ciężkiego

Najpierw odtworzyć rozdzielone jezdnie Hetmańskiej, następnie wloty przy al. Jana Pawła II i al. Solidarności oraz skrzyżowanie Zwycięstwa z Kolejową. Nie otwierać automatycznie placów dla ciężarówek. Wjazd od Hetmańskiej kończy się prywatną bramą.

## Jak czytać materiał

- SOURCED [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, podlaskie-261108.osm.pbf. Wyciąg OSM w drogi.csv obejmuje całe linie highway/railway przecinające kafel z buforem 100 m oraz dwa obrysy przemysłowe. Geometria zawiera kolejno ID węzła, E, N w metrach EPSG:2180. punkty.csv obejmuje wybrane tagowane węzły wewnątrz kafla. relacje.txt zawiera 58 relacji restriction dotykających wybranych dróg. Puste pole oznacza brak tagu. Dane pochodne OSM na ODbL 1.0.
- SOURCED [GUGiK, www.geoportal.gov.pl](../../Data/SourceManifests/wave-offline-orto-bialystok-antoniuk.json), otwarte ORTO RGB z 27.05.2024, 0,25 m/px. [Zdjęcia](foto.jpg) i [nakładka](osie.jpg) mają identyczne okna 120 × 120 m, północ u góry, napis podaje indeks i środek. Błękit oznacza wybrane klasy dróg OSM, żółć obrys landuse. Brak linii na planszy nie dowodzi braku drogi w PBF.
- SOURCED [Commons](manifest.csv). Numery na [stykówce](kontakt.jpg) odpowiadają F00–F47. Rakoon, F05 [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), pozostałe CC0. Miniatury zmniejszone i zestawione. Punkty geosearch przeliczone do 2180 leżą do 4,7 m od przypisanej osi w wyciągu. To odległość współrzędnych katalogowych, bez gwarancji dokładności GPS. Azymuty zdjęć UNVERIFIED. Wyłącznie referencje, bez kopiowania szyldów.
- SOURCED [miejski wyciąg drogi_osie.geojson, Data/raw/refs/bialystok-open-data]. Po transformacji z lon/lat tylko jeden obiekt przecina bbox, bez nazwy ulicy, cecha „łącznik”. Ten wyciąg nie potwierdza istniejących bram ani aktualnego statusu ruchu.

## Osie i rozbieżności

SOURCED [drogi.csv, punkty.csv]. Klasy trunk, primary, secondary, tertiary, residential, unclassified bez łącznic. Liczby way dotyczą przecięcia z prostokątem bez bufora. Pasy to zakres lanes na odcinku. P i S liczą unikalne węzły highway=crossing i traffic_signals na osi, również osobno dla obu jezdni. Ostatnia kolumna wskazuje przykład turn:lanes od lewej w kierunku geometrii.

|Okno i ulica|way|pasy|way z turn:lanes|P / S|way i manewry|
|---|---:|---:|---:|---:|---|
|3 Hetmańska|12|2–4|6|10 / 5|261464713 lewo lub prosto, prosto, prawo|
|4 Solidarności|15|2–4|4|16 / 4|26360551 prosto, prosto lub prawo|
|5 Zwycięstwa|15|1–4|4|11 / 4|25447135 prosto, prawo|
|6 Antoniuk Fabryczny|22|2–3|7|12 / 8|249732550 lewo, prosto, prosto lub prawo|
|7 Wierzbowa|14|2–3|6|12 / 2|264848219 lewo, prosto, prosto lub prawo|
|8 Antoniukowska|21|1–3|7|10 / 6|25461713 zawracanie, dwa pola puste|
|9 Świętokrzyska|19|2–3|5|7 / 3|450869921 lewo, prosto, prosto|
|10 Jana Pawła II|11|2–4|6|4 / 3|248096832 lewo lub prosto, prosto, prosto, prawo|

SOURCED [OSM]. Wszystkie powyższe odcinki poza 25447133, 1119807828 i 1131686360 na Zwycięstwa mają oneway=yes. Na tych trzech brak tagu. Nie przenosić kierunku sąsiedniej jezdni. Rondo 300803001 to service, kostka, 30 km/h przy 775464/593503. Nie zamieniać w rondo węzła z okna 5.

- **0 i 3**. Na 266053349 lanes=2, ale access:lanes=yes|yes|no oraz bus:lanes=yes|yes|designated i busway:right=lane. W oknie 0 widać dodatkowy pas przy zachodniej krawędzi i autobus. ESTIMATED dwa ogólne plus prawy autobusowy. Nie prowadzić ciężarówki tym pasem. W oknie 3 cień drzew częściowo zasłania pobocze.
- **1 i 2**. W oknie 1 poprzeczne osie między garażami urywają się przed wschodnim końcem utwardzenia. W oknie 2 południowa odnoga na placu kończy się przy składowisku. Nie przedłużać grafu po samym kolorze nawierzchni. Granica działki przecina alejki.
- **4 i 5**. ORTO potwierdza różne poziomy przy 623821165 i 623821170 (bridge=viaduct). Nie tworzyć węzła z jezdniami pod spodem. W oknie 5 zachować trójkątne wyspy oraz czerwone przejazdy obok zebr. Wlot 23982211 ma lewo i prosto.
- **6–8**. W 6 widoczne przejście przy cieniu wieży. W 7 poszerzenie przy północnej krawędzi i postój aut od południa, w 8 parking poprzeczny za chodnikiem. Nie zwiększać lanes o przestrzeń parkingową. F32 dokumentuje wiatę, F44 poszerzenie ze znakiem przystanku. Funkcja zatoki autobusowej w 7 UNVERIFIED.
- **9–10**. W 9 autobus stoi w osobnym poszerzeniu po wschodniej stronie, przy boisku widoczny jest lewoskręt. W 10 zachować rozchodzące się jezdnie, klin i przejście przy południowej krawędzi. Brak jawnego bus_bay na badanych osiach, zatoki modelować osobno. Poza wymienionymi różnicami próba nie rozstrzyga zmian od nalotu.

SOURCED [punkty.csv]. 10 węzłów stop, np. 2549418797 forward i 3041570157 backward. Odpowiednik B-20, wygląd tarcz UNVERIFIED. Prywatny przejazd pod budynkiem 1498795862 ma maxheight=2.2 m, wykluczyć z trasy. Oznakowanie B-16 i B-18 UNVERIFIED, brak maxweight w wyciągu dróg nie daje zgody na przejazd.

## Fikcyjne zlecenia i kolej

1. **Skład Promienny**, 226926361, okna 0 i 2. SOURCED [OSM, ORTO] z południowego kierunku jazdy 266053349 skręt w prawo na 300066175 przy 775461/593201. Brama 3041723604 private przy 775431/593202. Na alternatywie 226926354 szlaban 3041723598 customers, na odnodze 300066173 szlaban 3041723591 private. Od Promiennej 266053372 sprawdzić osobno 279615323 i 226926357 przy składowisku. Nie zakładać przejazdu przez cały zakład.
2. **Warsztat Pod Szeregiem**, 226927104, okno 1. SOURCED [OSM, ORTO] Marczukowska 311990098 od południa spoza kafla do 775062/593164, dalej 226926356 i 226926346 między garażami. W sąsiedztwie bramy 5647981566 i 5648019539. Nie utożsamiać ich z węzłem wjazdu. ESTIMATED preferować małą dostawę, zaparkowane auta ograniczają manewr.
3. **Serwis Torowy**, okno 11. SOURCED [OSM, ORTO] 274294098 łączy jezdnię Bohaterów Monte Cassino (274294095, 705401238) z 274294111. Przy 776758/593574 dojazd biegnie przy zabudowaniach równolegle do torów. Nakładka pokazuje oś przy drzewach, szerokość wolna UNVERIFIED. Nie łączyć przez tory z parkingiem 220675788/897234615 ani kierować przez 482226049 private lub 927806962 no.

ESTIMATED [geometria drogi.csv]. Dla pojedynczego załamania osi promień łuku stycznego mieszczącego się na obu sąsiednich odcinkach ogranicza min(d1,d2)/tan(zmiana kierunku/2). Na 300066175 w węźle 3041723606 odcinki 28,16 i 14,14 m, zmiana 88,31°, granica 14,56 m. Na 226926356 w 2356622680 odpowiednio 23,64 i 101,32 m, 96,12°, 21,24 m. To granice konstrukcji na łamanej. Rzeczywisty promień krawężnika, obwiednia naczepy, światło bram i dopuszczenie HGV UNVERIFIED dla wszystkich zleceń.

## Wygląd i kamery

SOURCED [manifest]. F00–05 niska zabudowa, spadziste dachy, siatki i kostka przy posesjach. F08–09 oraz F24–25 długie bloki z jasnym tynkiem i pionowymi pasami barw. F14 trzy widoczne poziomy usług, F17 zużyty tynk i lukarny. F21 zachować sylwetkę kopuł i wieży. F30–35 powtarzać lampy Y, czerwone wiaty i słupki tylko w odpowiednich przekrojach. F36–41 otwarcie widoku na boisko i współczesne bryły. F05, F28, F35, F45–46 pokazują kontrast iglastych przy domach, wysokich liściastych w szpalerach i młodych nasadzeń w pasie drogowym. Gatunki i pełne liczby kondygnacji wysokich bloków UNVERIFIED.

ESTIMATED kamery kontrolne, azymut od północy siatki zgodnie z ruchem wskazówek zegara. W szwy.csv dodatkowo 24 punkty z karty z azymutem stycznej OSM na odcinku ±5 m. Maksymalna różnica przecięć 0,007 m po zaokrągleniu danych, bez testu sąsiedniego grafu.

|E|N|°|kontrola|
|---:|---:|---:|---|
|775461|593201|270|brama i pas autobusowy|
|775062|593164|85|alejka garaży|
|775546|593620|10|podejście do węzła|
|776732|593728|120|wiadukt|
|776462|593485|90|wyspy przy Kolejowej|
|776803|593552|300|wjazd przy torach|
|775472|594837|110|wieża i przejście|
|775836|594153|65|poszerzenie|
|776378|594413|135|parking przy blokach|
|776533|594939|10|zatoka|
|775422|593740|100|klin rozdziału|
