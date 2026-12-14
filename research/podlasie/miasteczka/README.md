# Podlasie z kabiny — pięć miast powiatu białostockiego

Stan wyciągu OSM podlaskie-261108.osm.pbf. SIMC z tagu teryt:simc węzła miasta, bez niezależnej kontroli w GUS. Łącza prowadzą do węzła, granicy i zakładu w OSM. Nazwy firm wyłącznie do identyfikacji źródła. Ładunki to propozycje gry (WORKING_VALUE), aktualna ekspedycja i dostępność bram UNVERIFIED.

| Miasto | SIMC | Obrysy OSM | Kandydat na nadawcę i ładunek | JPG + orto |
|---|---|---:|---|---:|
| Choroszcz | [0922811](https://www.openstreetmap.org/node/31577715) | [2531](https://www.openstreetmap.org/relation/3092528) | [ZM Kabo](https://www.openstreetmap.org/way/196779652) — chłodnia z wyrobami mięsnymi | 8 + 2 |
| Zabłudów | [0923578](https://www.openstreetmap.org/node/31569814) | [1564](https://www.openstreetmap.org/relation/1745177) | [SaMASZ](https://www.openstreetmap.org/way/633627128) — maszyny rolnicze na platformie | 8 + 2 |
| Wasilków | [0923526](https://www.openstreetmap.org/node/31570758) | [4421](https://www.openstreetmap.org/relation/3091200) | [Podlaskie zakłady spożywcze](https://www.openstreetmap.org/way/99899862) — żywność na paletach | 7 + 2 |
| Supraśl | [0923472](https://www.openstreetmap.org/node/31571305) | [2228](https://www.openstreetmap.org/relation/3091199) | [Tartak Supraśl](https://www.openstreetmap.org/way/200039686) — pakiety tarcicy | 8 + 2 |
| Czarna Białostocka | [0922886](https://www.openstreetmap.org/node/31577634) | [2790](https://www.openstreetmap.org/relation/3091197) | [Sakomet](https://www.openstreetmap.org/way/241707668) — elementy stalowe | 8 + 2 |

## Przejazd i charakter ulic

Numery wskazują JPG w katalogu miasta. W każdym katalogu zaklad.png pokazuje otoczenie nadawcy, paliwo.png jedną stację z osm.csv. WMS GUGiK i OSM mogą przedstawiać różne lata. Dla każdej stacji sprawdzić promienie skrętu przed dodaniem punktu tankowania.

| Miasto | Droga i punkty orientacyjne | Ograniczenia z wyciągu |
|---|---|---|
| Choroszcz | S8 (040) omija rynek 11 Listopada (003, 019) od północy. Z Dominikańskiej widać wieże ponad niskimi domami (052). Cerkiew 205 i ciepłownia 028 to osobne dominanty. S19 ma klasy proposed i service. | 10 t m.in. na odcinkach Mickiewicza, Żółtkowskiej i al. Niepodległości, także wpis 8 t. Siedem hgv=no, m.in. Kolonia Gaj. |
| Zabłudów | DK19 z Białegostoku przez Białostocką i Bielską na Bielsk Podlaski. Na rondzie dr. Zabłockiego DW685 odchodzi Mickiewicza na Hajnówkę (195, 197). Przy rynku porównać 072 z cerkwią 206. | W pobranych tagach tylko nacisk osi 11,5 t. |
| Wasilków | DK19 obchodzi centrum od zachodu i północy. S19 ma klasę construction. Kadr 102 traktować historycznie. Rynek Kilińskiego 075, cerkiew 204, bruk Dwornej 105, Przemysłowa 103 i stacja 169. | Pięć węzłów z wysokością 1,5 lub 2 m, 5 m na drodze track 760210891. Nie przypisywać tych limitów DK19. |
| Supraśl | DW676 od Białegostoku ulicami Białostocką i Piłsudskiego w kierunku Podsupraśla i Krynek. Porównać widok osi 097 z frontami 087 i 132. Zespół klasztorny 094 zachować za drzewami. | Dwa węzły po 1,70 m oraz osobne punkty 8 t i 2,5 t. Przypisanie do jezdni UNVERIFIED. |
| Czarna Białostocka | DK19 ulicą Białostocką w kierunku Sokółki, przy niej cerkiew 207. Rozróżnić miejskie przejście na Piłsudskiego (063) i otwarte pobocze Brzozowej (069–070). | W pobranych tagach tylko nacisk osi 11,5 t. |

## Jak korzystać z danych

- Odtworzenie pomiaru z korzenia repozytorium — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd research/podlasie/miasteczka/osm.py
- Budynki to zamknięte drogi OSM z building innym niż no, z punktem wewnętrznym w granicy miasta admin_level=8. Wliczono gospodarcze, pominięto budynki opisane wyłącznie relacją. To liczba obrysów, bez porównania z BDOT.
- osm.csv zawiera węzły i drogi, także odcinki przecinające granicę. Współrzędne WGS84 oznaczają punkt reprezentatywny budynku lub centroid geometrii. Filtr wstępny według pierwszego punktu obiektu. Ref pochodzi z drogi. Relacje tras i zakazów skrętu poza pomiarem. Liczyć się z brakami tagów warunkowych na izolowanych węzłach. Puste pole oznacza brak danych. Nacisk osi jest osobną wielkością od masy całkowitej. Zastosowanie wyłącznie do gry.
- typologia.csv nawiązuje do ../wies/README.md. H to wysokość do szczytu bez kominów, D to fronty na 100 m jednej strony ulicy, S to odsunięcie ściany od krawędzi jezdni. Zakresy i materiały to WORKING_VALUE do prób przy brakujących danych. Punkt wymaga wskazania konkretnego obiektu. Zachować rzeczywiste przerwy w pierzei i bramy. Nie kopiować szyldów.
- Źródła i prawa do zdjęć w lokalnych attribution.csv. Dane mapowe © OpenStreetMap contributors, https://www.openstreetmap.org/copyright (ODbL 1.0). Ortofotomapa GUGiK, geoportal.gov.pl.
# Podlasie • pięć miejscowości na trasie ciężarówki

| Miejscowość | SIMC z OSM | Punkt OSM | Obrysy w promieniu 2 km | JPG | Potencjalny nadawca i proponowany ładunek |
|---|---|---:|---:|---:|---|
| Lipsk | 0977717 | 1854936941 | 1091 | 8 | [Usługi Stolarskie](https://www.oferteo.pl/uslugi-stolarskie/firma/1643480) – drzwi i meble. Nie utożsamiać z halą 01. |
| Krynki | 0032655 | 31575223 | 1438 | 6 | [Rozlewnia Krynka](https://www.openstreetmap.org/way/356362438), Targowa 2 – palety napojów |
| Michałowo | 0034507 | 31574622 | 2044 | 9 | [Spółdzielnia Kółek Rolniczych](https://www.openstreetmap.org/way/399416408) – transport maszyn na platformie |
| Narew | 0036274 | 31603232 | 1229 | 8 | [Pronar](https://www.openstreetmap.org/way/206437001) – maszyny, [profile stalowe](https://www.openstreetmap.org/way/185785933), [tworzywa](https://www.openstreetmap.org/way/185785943) |
| Kleszczele | 0031727 | 464006425 | 1270 | 10 | [Ecowoodkd](https://katalog.l4t.pl/firma/ecowoodkd-spolka-z-ograniczona-odpowiedzialnoscia-kleszczele-krs-0000) – wyroby drewniane według profilu działalności. Miejsce załadunku UNVERIFIED. |

Nazwy firm służą wyłącznie identyfikacji źródeł. W grze stosować fikcyjne nazwy i oznakowanie. Ładunki są propozycjami. Bieżące wysyłki i dostępność bram dla zestawu pozostają UNVERIFIED.

## Przebieg dróg i zaplecze

Identyfikatory w oznaczają way, n oznacza node w OpenStreetMap. Zapis dotyczy wyłącznie wyciągu podlaskie-261108.osm.pbf. Numery zdjęć odnoszą się do katalogu danej miejscowości.

| Miejscowość | Przebieg według ref | maxweight w tonach | Stacja paliw i zaplecze |
|---|---|---|---|
| Lipsk | DW673 biegnie od północy Batorego ku płd. zachodowi, omija środek miejscowości od zachodu | Jermakowicza w226522688 i w632429687 po 15 t, Kościelna w229412702 14 t | w253730835 przy terenie przemysłowym w243729116 na płn. zachodzie |
| Krynki | DW676 przez Sokólską, plac Jagielloński, Legionową i Grodzieńską | brak wpisu | n9460003110, Targowa 6, niedaleko rozlewni |
| Michałowo | DW686 przecina centrum Białostocką z płn. zachodu na płd. wschód | brak wpisu | w1033826592 na płn. zachodzie, baza spółdzielni na płn. wschodzie |
| Narew | DW685 prowadzi po zachodniej i południowej stronie centrum przez Szlak Żubra. DW684 odchodzi na płd. zachód | brak wpisu | n1425719728 po stronie zachodniej, zakład maszynowy na płd. wschodzie |
| Kleszczele | DK66 od ronda z DW685 na północy przez 1 Maja, Kolejową i Brzeską. DW693 odchodzi Warszawską na zachód | 8 t na drewnianym moście drogi polnej w1334687239, poza DK66 | brak amenity=fuel w próbce. Tereny przemysłowe w188313977 i w188313978 na południu |

W próbce nie znaleziono maxheight ani hgv. Brak tagu nie potwierdza przejezdności. Nie rozszerzać ograniczenia z pojedynczego odcinka na całą ulicę. Nie używać do nawigacji.

## Tabela do generatora

| Katalog | Obserwacja ze zdjęć | Reguła do przetestowania |
|---|---|---|
| lipsk | 03 zielone deskowanie z białymi opaskami, 06 bloki z zabudowanymi balkonami, 07 dawny ratusz, 08 sylweta kościoła | Oddzielić osiedle od parterowych frontów. Przy wjeździe 04–05 zostawić trawiaste pobocze, przy hali 01 zestawić garaże typu 02. |
| krynki | 01–02 zadrzewiony środek ronda, 03–05 spadek ulicy i wieże ponad koronami, 06 drewniane budynki gospodarcze | Zachować promieniste wloty i prześwit w osi ulicy. Budynki gospodarcze cofnąć za pierwszy front. |
| michalowo | 01–02 zadaszone miejsce odpoczynku, 04–06 drewniane szczyty, 07 cerkiew, 09 ulica przy ratuszu | Różnicować ogrodzenia i odsunięcie domów od jezdni. Przy przeprawie zostawić pas roślinności jak na 03. |
| narew | 01–02 plac, 03–04 Bielska z niskimi domami przy chodniku, 05 gruntowa Kościelna, 06 Mickiewicza, 07 kościół, 08 zakład | Zmienić przekrój ulicy przy skręcie z Bielskiej. Przed halą zostawić otwarty plac zamiast gęstej pierzei. |
| kleszczele | 01–02 i 05 szeroki wlot DK66, 03–04 płoty przy niskiej zabudowie, 08 drewniany dworzec, 09–11 cerkiew | Rozdzielić przekrój wlotu i bocznych ulic. Dworzec i cerkiew traktować jako pojedyncze obiekty. Zimowe kadry służą do oceny brył. |

## Odtworzenie i ograniczenia

Z katalogu głównego uruchomić przez wgpy.cmd skrypt research/podlasie/miasteczka/pomiar.py. Źródło stanowią [dane © współtwórcy OpenStreetMap, ODbL](https://www.openstreetmap.org/copyright). SIMC z teryt:simc zachowuje zera początkowe. Nie sprawdzano aktualności w rejestrze GUS.

Promień 2000 m to WORKING_VALUE dla porównania otoczenia punktów place. Skrypt liczy zamknięte ways z building innym niż no według pierwszego wierzchołka, także garaże, dachy i budynki gospodarcze. Pomija relacje. Wynik nie wyznacza liczby adresów ani budynków w granicach administracyjnych. Odległość jest przybliżona na płaszczyźnie lokalnej. Dla dróg i POI wystarczy jeden wierzchołek w kole. Wstępny filtr pierwszego punktu i pomijanie relacji mogą pominąć długie odcinki i zakazy relacyjne.

Przed pracą w tej grupie było 0 zdjęć i 0 kart. Po przeglądzie jest 41 JPG, 5 plików attribution.csv i 5 wierszy typologii. Commons udostępniło strony HTML mimo limitu API. Miniatury pochodzą z serwerów Wikimedia. Bez NC/ND. Nie pozyskano zdjęć stacji paliw ani osobnych zdjęć baz w Krynkach i Michałowie. W Kleszczelach jest zdjęcie dworca, brakuje widoku placu przemysłowego i potwierdzonego kadru samego centrum. WMS GUGiK przekroczył czas oczekiwania. Nie przypisano zdjęć do numerów dróg na podstawie samego wyglądu.

Testy GIS z test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py dały 77 zaliczeń. Bez Unity, build_world i renderów High. Dowody w artifacts/research-podlasie-miasteczka3-s25 w tym worktree obejmują kontakt.jpg (katalogi alfabetycznie, pliki rosnąco), osm.txt, roads.txt, points.txt, testy.txt. Lider powinien sprawdzić wjazdy do baz i uzupełnić widoki stacji przed generowaniem punktów dostaw.
# Podlasie · grupa 4

| Miasto | SIMC z OSM | Obrysy OSM | Kadry | Potencjalny nadawca i ładunek |
|---|---|---:|---:|---|
| Drohiczyn | 0922998 | 1403 | 8 | [Piekarnia Cukiernia Podlaska](https://krs-pobierz.pl/piekarnia-cukiernia-podlaska-stopczynski-lukaszewicz-spolka-jawna-i0000069708), pieczywo |
| Ciechanowiec | 0957324 | 2864 | 8 | [Zakłady Mięsne Łuniewscy](https://www.cylex-polska.pl/firmy/zak%C5%82ady-mi%C4%99sne-%C5%82uniewscy-2-14391580.html), chłodnia |
| Brańsk | 0922745 | 2848 | 9 | [Zakład Mięsny Kliniccy](https://www.openstreetmap.org/way/221153591), chłodnia |
| Nowogród | 0957459 | 1498 | 10 | [AgroCentrum](https://www.openstreetmap.org/way/925229272), pasze |
| Stawiski | 0957548 | 884 | 9 | [Piekarnia Truszkowski](https://www.openstreetmap.org/node/3275277571), pieczywo |

Nazwy służą wyłącznie weryfikacji. W grze stosować fikcyjne nazwy i własne oznakowanie. Bieżące wysyłki, lokalizacja ramp i dostęp dla ciężarówek UNVERIFIED.

## Metoda

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, podlaskie-261108.osm.pbf. SIMC z teryt:simc węzłów place=town, w kolejności tabeli 1855026515, 1818704253, 599266728, 31573871, 31571553. Bez niezależnej kontroli GUS.

Łącznie 9497 zamkniętych ways z building poza no, których centroid leży w największym poligonie z linii relacji admin_level=8. Bez osobnego liczenia relacji wielopoligonowych. Wynik przybliża liczbę obrysów, zależy od kompletności OSM. Pliki osm.csv udostępnione na ODbL 1.0 zawierają wybrane obiekty przecinające poligon, w tym odcinki wychodzące za granicę. Prefiks w oznacza way, n node. Pozycja WGS84 to centroid. Badano bezpośrednie tagi maxweight, maxheight i hgv, bez relacji i wariantów warunkowych.

Numery kadrów odpowiadają nazwom JPG. Ortofotomapy GUGiK WMTS są zorientowane północą w górę, punkt OSM może leżeć przy krawędzi. Daty nalotu UNVERIFIED. Dane licencyjne i adresy źródeł w lokalnych attribution.csv. Materiały tylko do analizy.
