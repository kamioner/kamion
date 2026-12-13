# Bacieczki Północ • research s25

**Decyzja dla generatora** — zachować oba przecięcia wschodnie i osobną drogę pieszo-rowerową. Nie otwierać przejazdu przez oczyszczalnię. Przed zmianą oznakowania na Szronowej ustalić datę malowania zebry.

## Zakres i dowody

SOURCED [tools/worldgen/regions.py, karta 0374] EPSG:2180, E/N w metrach, prostokąt 772875–774923 × 597247–599295. Nie znaleziono osobnego pliku ADR 0374 w tej gałęzi. Wykonano research, bez budowy regionu.

- [osm.csv](osm.csv) zawiera 535 rekordów wybranych przez [check.py](check.py) z Data/raw/osm/podlaskie-261108.osm.pbf. Prefiksy w/n oznaczają way/node. Geometria liniowa przycięta do pola, również dla obrysów. Filtr pierwszego punktu i pominięcie relacji ograniczają kompletność. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Źródło lokalne Data/raw/refs/bialystok-open-data/drogi_osie.geojson dało 0 przecinających geometrii po transformacji z WGS84. Nie potwierdza wjazdu.
- [manifest.csv](manifest.csv) odsyła do Data/raw/refs/refs-bialystok-bacieczki-polnoc/ oraz do źródeł. O01–O35 to obejrzane wycinki czterech rastrów, nie 35 niezależnych fotografii ulicznych. E/N wskazuje punkt zainteresowania, okno ±72 m przycięte na granicy rastra. WMS JPEG 0,25 m/px na SE, 0,5 m/px na pozostałych ćwiartkach. G1 i G2 obejmują dojazd poza polem. Źródło danych GUGiK (geoportal.gov.pl), tylko referencja i pomiar, bez tekstur. Data nalotu UNVERIFIED, WMS może się zmienić.
- Commons [34607545](https://commons.wikimedia.org/?curid=34607545) Kedzio89r i [98628238](https://commons.wikimedia.org/?curid=98628238) Mariagat1959, miniatury [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Punkty odpowiednio 33,47 m za E i 14,75 m za S. Nie przesuwać obiektów na kafel. Brak zdjęć naziemnych w polu w wynikach Mapillary, Panoramax, Commons i próbach KartaView v1/v2 (promień 500 m przy czterech punktach). Openverse dla Osowicz bez potwierdzonego kadru w polu. Cel 30 zdjęć naziemnych pozostaje otwarty.

## Oś od Lodowej do Osowicz

SOURCED [osm.csv, O01–10] Kolejność od południa wzdłuż jednej jezdni asfaltowej. Numery w tabeli to way OSM.

|Odcinek|Co zachować|
|---|---|
|145631564 → 552414355|Lodowa, 40 km/h, lit=yes i bicycle=use_sidepath. Na Świętego Krzysztofa ustąp n4034543373 i zebra n4034543372. Na Lodowej przejście z przejazdem n5477868627, czerwony pas w O01.|
|552414355 przy Szronowej|STOP n4053306693 na wlocie 402931642 w kierunku rosnącej kolejności węzłów. B-20 ESTIMATED z highway=stop, wygląd tarczy UNVERIFIED. Dalej na zachód 1457985645 gruntowy.|
|218115064 → 1363868390 → 1363868389|Łuk przy krótkim asfaltowym 400969371, następnie pola i pojedyncze zjazdy. Nie dziedziczyć nazwy, oświetlenia i limitu Lodowej bez danych.|
|1363868388 → 1363868387 → 1363868386|Para przystanków n12001609355/356 (pełny drugi ID 12001609356), lit=yes, tabliczki rozkładu, bez ławki, kosza i wiaty według OSM z kontrolą 2024-06-22. Zatoki UNVERIFIED, w O07 brak wyraźnej wnęki.|
|1363868385|Asfalt wygina się na NE. Droga 207642282 na zachód jest nieutwardzona. Zachować rozdzielony ciąg 320734394 z asfaltem dla rowerów i kostką dla pieszych.|

ESTIMATED [O01–10] Po jednym pasie w każdym kierunku, bez rozpoznawalnych wydzielonych skrętów. Na odcinku polnym nie wymuszać osi malowanej. SOURCED [osm.csv] Brak tagów lanes, turn:lanes, oneway na tej osi, brak oznaczeń ronda, sygnalizacji, maxheight, maxweight i hgv w wyciągu. UNVERIFIED rzeczywiste kierunki, B-16, B-18 i lokalne zakazy. Brak tagu nie potwierdza dopuszczenia ciężarówki.

### Różnice i punkty wątpliwe

1. **Szronowa 774849,42 / 597392,89** — SOURCED [n4034543377, w1309014242] unmarked i markings=no. SOURCED [O02, dowód 774859.jpg] białe pasy przez wlot przed linią zatrzymania. Zachować konflikt do weryfikacji dat, bez automatycznej zmiany grafu.
2. **Chmielowa 774088 / 597377** — SOURCED [n2178985554, O22] turning_circle przy przejściu w Dolną 272534987. Widać nieregularne poszerzenie i ukośny ślad. Nie modelować ronda ani gwarantowanego nawrotu zestawu.
3. **Osowicze** — SOURCED [O06–09, 562324297, 562324296, 562324294] jasne wloty do asfaltu, po przeciwnej stronie rozjeżdżony grunt. Nie łączyć automatycznie śladów z drogą publiczną. O11–14 pokazują zmianę jasnej ulicy 207642282 w koleiny 881764152. O32–33 odróżniają pętlę piaskową 272709636 od ślepej drogi 562324275.
4. **Południe** — SOURCED [O16–21] Świętego Krzysztofa 207644819, zebry n4860603705 i n5477868622, przystanek n5477868625 przy parkowaniu poprzecznym. Nie utożsamiać parkingu z zatoką. Przy Zawadach ustąp n7360309972 i przejazd n5477868631. Chmielowa 207644808 paved, Szyszkowa 1328387309 kostka, Tatarakowa 207644827 strefa zamieszkania. O18 nie rozstrzyga oznakowania poziomego.

## Szwy i krajobraz

SOURCED [szwy.csv](szwy.csv) — 41 przecięć wraz ze ścieżkami i drogami prywatnymi. E 9, S 18, W 6, N 8. Na E zachować N 597289,59 i 598256,14 oraz osobno ścieżkę N 597302,31 i 598245,34. Na S sprawdzić w szczególności Szyszkową, Trzcinową, Świętego Łukasza i Zawady. Na W Spacerowa 260806576 prowadzi do 208195563 na N, obie asfaltowe bez oznaczeń pasów [O29–31]. Drugi wylot N 208704164 żwirowy. Nie spinać tej grupy sztucznym mostem przez dolinę [O34]. Zamknięcia poza kaflem UNVERIFIED. Respektować access=no na 899957905.

SOURCED [osm.csv] 320 obrysów z building, w tym 42 z jedną, 21 z dwiema i 2 z trzema kondygnacjami, 255 bez liczby. Nie ekstrapolować proporcji na nieopisane domy. [O02–03, O11–12, O16, O20–21, O32] ciemnoszare i ceglaste dachy spadziste, powtarzalne segmenty i panele, luźniejsze ogrody na południu. [O15, O27, O35] kępy przy oczkach i pas drzew przy zakładzie. Gatunki, kolory elewacji w polu, modele latarni i znaki pionowe UNVERIFIED. Jasną blaszaną bryłę z wieżyczką [C98628238] traktować jako punkt orientacyjny po stronie Kleeberga.

## Fikcyjne zlecenie „Rozlewisko” — wstrzymane

SOURCED [207645613, O25–28, O35] oczyszczalnia z ogrodzeniem siatkowym. Punkt karty 773255/597526 nie określa bramy. Kandydat na dostawę części przy 773156/597325 (skrzyżowanie z 222579339), odbiór serwisowy przy 773198/597457 [O26]. To propozycje, nie potwierdzone rampy. Nie znaleziono drugiego zweryfikowanego placu dla zestawu.

SOURCED [PBF, wezly.txt, dojazd.txt, G1–2] Od Produkcyjnej 76084085 (2 pasy, 50 km/h) przez węzeł 2315344425 na 371961699. Brama prywatna 2356703626 przy 773016/596763 → 372021078 → szlaban 3755598920 przy 773039/596836 → węzeł 2315344464 → 222579342 → węzeł 2315344469 → 222579337. Oba przecięcia S przy E 773131,40 i 773354,92 leżą już wewnątrz zakładu. Nie stawiać tam bram.

ESTIMATED [G2] Promień wschodniej krawędzi wlotu z Produkcyjnej około 6,6 m. Z G1 wycięto piksele (220,1770)–(430,1950) i powiększono ×3. Okrąg przez ręcznie wskazane piksele G2 (336,178), (348,228), (388,260) przy 12 px/m, R = abc/(4 × pole trójkąta). Pomiar wrażliwy na wybór krawędzi. UNVERIFIED promień toru zestawu, prześwit, szerokość otwarcia, tonaż, zgoda i miejsce cofania. Wymagany test obwiedni także przy szlabanie. Nie aktywować zlecenia.

## Kamery kontrolne

ESTIMATED pozycje robocze EPSG:2180, azymut od północy siatki zgodnie z ruchem wskazówek. Wysokość z NMT po imporcie.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|774915|597303|329|Lodowa i przejazd|
|774807|597386|82|Szronowa, zebra i STOP|
|774780|597545|7|wyjście w pola|
|774834|597990|7|oba przystanki|
|774854|598171|44|łuk na szew E|
|774748|598195|273|zachodni wlot gruntowy|
|774229|597376|90|Chmielowa|
|773325|599167|55|wylot północny|
|773156|597325|18|pętla, kamera techniczna|
|772948|596650|34|wjazd od Produkcyjnej poza polem|

## Runda 2

**W polu nadal 0 potwierdzonych zdjęć ulicznych.** Manifest wzrósł z 39 do 69 pozycji. Wszystkie 30 nowych zdjęć to kontekst poza granicą. Nie przenosić ich geometrii na Lodową.

### Co da się wykorzystać

- SOURCED [C7516419, C7516587] W 2009 r. nad łąką widać jasne cylindry spięte pomostami, niższą halę i osobno komin w pasy przy ceglastych bryłach. Oba zdjęcia mają ten sam geotag 773046/596606, około 107 m od kamery wlotu 772948/596650. To punkt obserwacji. Nie ustawiać tam zbiorników ani przypisywać komina oczyszczalni. ESTIMATED do kontroli sylwety z południa. UNVERIFIED stan obecny i widok bramy 773016/596763.
- SOURCED [C9924771, C128963490] Na Produkcyjnej widać spadek, serię smukłych lamp i przewody. Głazy i ażurowe ogrodzenie na drugim zdjęciu należą do otoczenia cmentarza. Nie używać tej furtki jako wzorca wjazdu przemysłowego.
- SOURCED [C34607405] W Osowiczach za wschodnim szwem widać nierówną krawędź asfaltu, gruntowe pobocze, przewody i gniazdo na słupie. UNVERIFIED rodzaj i położenie ostrzeżenia na samej osi kafla. Geotag z extmetadata różni się od punktu geosearch (53.180811, 23.120546). Oba leżą za E.
- SOURCED [M315711376615069, M111496044347413, M297681221901696, M765819660793649, PBF 305889466 i 29093583] Seria M pokazuje dolny ciąg Kleeberga–Maczka w obu kierunkach. Na dojeździe rosną ściany oporowe z zieloną krawędzią, pod stropem biegną rzędy ciepłych lamp. Do porównania wlotów użyć M111496044347413 i M751537372178886. To przejazd pod poprzeczną ulicą. Nie łączyć poziomów w grafie na podstawie przecięcia w planie. Kadry nie dokumentują skrętu na Produkcyjną. Zlecenie pozostaje wyłączone.

### Zakres wyszukiwania i odtworzenie

Mapillary Graph API, bbox WGS84 23.084,53.169–23.117,53.189 oraz pas południowy 23.080,53.162–23.120,53.1691 dały po 0 wyników. [Panoramax](https://api.panoramax.xyz/api/search?bbox=23.08,53.162,23.12,53.19&limit=100) również 0. KartaView v2 w promieniu 500 m przy 774830/597980, 774920/598650, 773150/597400, 774200/597380, 773040/596840 oraz 53.165/23.085 i 53.172/23.114 zwróciło puste listy. Flickr CC (4,5,9) dla Bacieczki, Osowicze i Lodowa Bialystok nie udostępnił w pobranym HTML weryfikowalnych kadrów. To ograniczenie metody. Openverse CC0/BY/BY-SA dla tych haseł i „oczyszczalnia Bialystok” doprowadził do materiałów Commons. Zdjęcia zweryfikowano w Commons przez geosearch wokół 53.175,23.1 i metadane plików.

C oznacza miniatury Commons, nowe E/N z GPS extmetadata. M oznacza podglądy Mapillary 2048, computed_geometry w EPSG:2180, data UTC, compass_angle w stopniach bez korekty do północy siatki (odniesienie geograficzne lub magnetyczne UNVERIFIED). Do kalibracji sprawdzić GPS i kierunek. Licencje [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) i [4.0](https://creativecommons.org/licenses/by-sa/4.0/), autorzy i linki w manifeście. Tylko porównanie wizualne, bez pikseli i marek w grze. Arkusze commons.jpg i sheet.jpg w artifacts/research2-bialystok-bacieczki-polnoc-s25 odpowiadają kolejno ostatnim 5 rekordom C i 25 rekordom M, numeracja od zera.
