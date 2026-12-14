# Wyniki — research-podlasie-bielsk-podlaski-s25

Nowy katalog research/podlasie/bielsk-podlaski. Od zera do 18 unikalnych JPEG (Pillow verify, SHA-256, 18 wpisów, CC0/BY/BY-SA), 1 mapy, 7 wpisów ograniczeń, 5 celów i 7 wierszy typologii. Commons przez tools/refs/open_sources.py, miniatury po rekompresji. Obejrzano stykówkę sheet.jpg (również kandydaci odrzuceni) i mapę. Potwierdzono przecięcie w1394165335 z torem w1078262331 w rzucie. Cztery wymagane moduły pytest przez wgpy.cmd, 77 passed w 150,33 s, log tests.txt. Zmienione też STATUS.md i docs/LICENSES.md.

Bez Unity i renderów. Brak zdjęć nowych rond, wiaduktów, DW z potwierdzonym numerem, współczesnych ramp, baz i stacji TIR. Nie potwierdzono skrajni ani geometrii bram. Lider powinien zacząć od B i C, porównać place z ortofoto i pozyskać otwarte kadry wjazdów przed wyznaczeniem manewrów.
# Bielsk Podlaski — kafle centrum i przemysłu

![Układ dróg i cele A–E](mapa.png)

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. [Geofabrik, wydanie 261213](https://download.geofabrik.de/europe/poland/podlaskie/podlaskie-261213.osm.pbf). Pyosmium, WGS84, długość 23.085–23.265 E, szerokość 52.718–52.823 N, otwarte granice. Węzły i drogi według pierwszego punktu, bez relacji. Kadr mapy jest węższy. Czerwień oznacza S19, pomarańcz odcinki z ref=66 i część łącznic, niebieski pozostałe główne ulice. Punkty A–E to pierwsze wierzchołki obiektów. Pozycje bram i ramp UNVERIFIED.

## Graf gry

- Północ–południe przez S19 po zachodniej stronie miasta, węzły Północ (15) i Zachód (16). Z kierunku Brańska na Kleszczele prowadzić DK66 przez Zachód i południowe obejście do Kleszczelowskiej koło Lewek. Zachować rozdzielenie poziomów z koleją przy w1394165335. [GDDKiA o wiadukcie](https://www.gov.pl/web/gddkia/obwodnica-bielska-podlaskiego-w-ciagu-dk66). Zdjęcia 01–03 z lat 2009–2011 dokumentują dawny przebieg. Brańska w wyciągu nie ma ref=66.
- Dostawy lokalne od południa przez Kleszczelowską do ronda Rzeczypospolitej Obojga Narodów (w862181828). Na wschód DW689 Białowieską ku Hajnówce, na północny wschód DW684 Mickiewicza w stronę Narwi. Od zachodu DW659 przez 11 Listopada ma ograniczenia. Na północnym wlocie odtworzyć rondo ks. Jerzego Popiełuszki w60105334. Białostocka 65 i Żwirki i Wigury 83 są oznaczone jako stacje paliw, obsługa zestawów i postój TIR UNVERIFIED.
- [Pełne tagi i współrzędne](limits.csv). 10 t na w285326536 (11 Listopada) i w242536735 (Zamkowa, też hgv=no). Dodatkowo hgv=no na Prusa w obu kierunkach w osobnych punktach, na Żwirki i Wigury, na jednokierunkowym dojeździe w242420953 i na 11 Listopada. W ostatnim punkcie n3057439811 wyjątek delivery zapisano przy maxgvweightrating:hgv=3.5, pozostaje hgv=no. Kierunki względem kolejności OSM. Nie rozciągać na całe ulice. Brak maxheight w próbie, skrajnia UNVERIFIED. Dane wyłącznie do symulacji.

## Zlecenia bez marek

|Mapa i OSM|Adres i źródło|Scenariusz gry (WORKING_VALUE)|
|---|---|---|
|A w239791078|[Brańska 132](https://www.danwood.pl/kontakt), adres firmy domów prefabrykowanych, w OSM biuro|dostawa stolarki, boczny rozładunek na placu po potwierdzeniu produkcji pod tym adresem|
|B w1103592550|[magazyn, Mickiewicza 200](https://arhelan.pl/o-nas/kontakt/)|palety spożywcze, cofanie pod dok od placu, oddzielić sklep 200B|
|C w226446618|[elewator, Kleszczelowska 84a](https://elewarr.pl/magazyn-bielsk-podlaski/), bocznica|zboże, przejazd przez wagę do kosza zasypowego|
|D w226446630|[wytwórnia mas w Lewkach](https://unibep.pl/en/contact/infrastructure-branch.html), poza miastem, numer UNVERIFIED|dostawa kruszywa na odkryty plac, odbiór masy|
|E w1422477875|[obwód utrzymania przy węźle Zachód](https://www.openstreetmap.org/way/1422477875), adres pocztowy UNVERIFIED|zimowa dostawa soli pod wiatę|

Zdjęcia są referencjami poza buildem. [Autorzy i licencje](attribution.csv). Nie przenosić szyldów. Kadr 17 z 1991 r. ilustruje relację torów i silosów, tożsamość z C UNVERIFIED.

## Tabela do generatora

Funkcja BDOT10k i geometria LoD2 mają pierwszeństwo zgodnie z docs/WORLD_GENERATION.md. Wszystkie zakresy wysokości do okapu lub attyki w metrach, dachy i palety zastępcze to WORKING_VALUE. Kolory opisowe, bez kalibracji albedo. Liczby obiektów dotyczą całego wycinka, także okolicznych wsi. Liczono drogi OSM po building i building:levels, bez uzupełniania braków.

|Typ|Kondygnacje w OSM|m|Dach|Elewacja i detal|Kadr|
|---|---|---|---|---|---|
|dom drewniany|house 483 × 1, 553 × 2, materiał nierozróżniony|3–6|dwuspadowy, szara blacha lub czerwona dachówka|ochra i brąz, jasne opaski, szczyt przy ulicy|07, 10, 18, 25|
|blok|apartments 31 × 5, 8 × 4, 61 bez danych|12–16|płaski|łososiowy, kremowy lub jasnoszary, piony balkonów, drzewa i parking od ulicy|04–06|
|biuro|UNVERIFIED|7–13|niski spadzisty|jasny tynk, pasy okien, przeszklone wejście|08, 20|
|hala produkcyjna|industrial 25 × 1, 25 bez danych|6–11|niski dwuspadowy|szara okładzina, ciemny cokół, brama od dziedzińca|brak, wzorzec projektu|
|magazyn|warehouse 13 × 1, 1 bez danych|8–12|płaski z attyką|jasnoszary, doki tylko od strony utwardzonego placu|brak, wzorzec projektu|
|ratusz, obiekt indywidualny|UNVERIFIED|7–9|czerwony, wielospadowy z wieżą|kremowy tynk, osiowe otwory, zegar|22–23|
|świątynie, indywidualne|church 18 bez danych|6–15|kopuły lub strome połacie|błękitne deski i biel dla cerkwi, cegła dla kościoła|11–12|

Wieże poza zakresem wysokości. Przed generacją porównać obrysy z ortofoto GUGiK i ustalić bramy. Ewentualne korekty zapisać jako authored_overrides.
