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
