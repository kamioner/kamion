# Podlasie – pięć miast między ośrodkami powiatowymi

Gałąź research-podlasie-miasteczka2-s25. W pięciu nowych katalogach przybyło 37 zdjęć (0 → 37), 37 wpisów licencyjnych, 25 wierszy typologii i 5 wyciągów drogowych. Stan świata gry bez zmian.

| Miasto | TERYT SIMC | Obrysy OSM | Zdjęcia | Firma i proponowany ładunek |
|---|---|---:|---:|---|
| Łapy | 0923271 | 4824 | 8 | [Spółdzielnia Mleczarska w Łapach](https://8581-pl.all.biz/goods) – twaróg w chłodni, teren [OSM](https://www.openstreetmap.org/way/107871323) |
| Goniądz | 0957360 | 1279 | 8 | Poza miastem, Dawidowizna 28 – [tartak Kramkowski & Konaszewski, poz. 394](https://pit.lukasiewicz.gov.pl/wp-content/uploads/2022/05/krajowy_wykaz_kodow_ippc_29_04_2022.pdf) – opakowania drewniane. Nadawca w granicach miasta UNVERIFIED |
| Jedwabne | 0957382 | 940 | 6 | [Sonarol](https://sonarol.pl/kontakt-strona-glowna), Polna 27 – okna na stojakach, [teren](https://www.openstreetmap.org/way/311042931) |
| Szczuczyn | 0957560 | 1520 | 7 | [Zakłady Mięsne Zakrzewscy, poz. 45](https://www.gov.pl/attachment/f40df91c-dc22-4fe9-b2ce-afcac86b2d2b#page=21), Przemysłowa 1 – mięso w chłodni |
| Rajgród | 0957465 | 1839 | 8 | [Gospodarstwo Rybackie w Rajgrodzie](https://mazury.travel/wp-content/uploads/2021/02/Przewodnik-wedkarsko-rybacki.pdf#page=32) – ryby w skrzynkach, punkt załadunku UNVERIFIED |

Nazwy służą wyłącznie weryfikacji. W grze stosować anonimowe zakłady. Ładunki to propozycje, aktualna działalność, zlecenia i bramy UNVERIFIED.

## Przejazdy i ograniczenia w wyciągu OSM

| Miasto | Przebieg | Uwagi dla generatora |
|---|---|---|
| Łapy | DW681 – Brańska i Płonkowska. DW682 – Płonkowska, gen. Sikorskiego i Mostowa | Na fragmentach Szwarce i Sosnowej 3,5 t. hgv=no m.in. na fragmentach Głównej, Przechodniej, 11 Listopada, Pankiewicza i pl. Niepodległości. Zachować ograniczenia punktowe z osm.csv. |
| Goniądz | DW670 – Szosa Obwodowa | 10 t na węźle 3057167520 i drogach 201016587, 631014852, 1165436284 bez nazw. Nie rozszerzać na DW670. |
| Jedwabne | DW668 – Łomżyńska i Przytulska | Nie znaleziono badanych ograniczeń. Wjazd na Polną wymaga osobnego sprawdzenia. |
| Szczuczyn | S61 omija centrum, węzeł 11 Szczuczyn przy DK58 | maxheight=default na S61 nie daje liczbowej skrajni. maxweight:signed=no i maxheight:signed=no dotyczą oznakowania. |
| Rajgród | DW665 – Warszawska i Podchoinki | Nie znaleziono badanych ograniczeń. Zdjęcia 01, 02 i 08 pokazują zmiany odległości domów od jezdni. |

## Jak odtworzyć wynik

Źródło © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf. SIMC z teryt:simc węzłów place=town, bez osobnego potwierdzenia w GUS. Granice admin_level=8 według nazw. Zliczono 10 402 powierzchnie building inne niż no z punktem wewnętrznym w granicach. Jednostką jest obrys OSM, także gospodarczy. Możliwe nakładanie relacji i dróg zamkniętych. W dowodach pliki JSON z identyfikatorami, b.json z granicami oraz skrypty cat1.py, geo.py, scan.py i sites.py. Uruchamiać przez wgpy.cmd z katalogu worktree w kolejności geo.py, scan.py, sites.py.

W research/podlasie/miasteczka/ każdy katalog zawiera typologia.csv (obserwacje ze zdjęć, bez ekstrapolacji udziałów), attribution.csv, osm.csv i bazy.csv. W osm.csv są węzły i linie przecinające granice, z numerami dróg oraz tagami maxweight, maxheight, hgv i ich wariantami. Numer węzła drogowego w ref może oznaczać zjazd. Brak tagu nie potwierdza przejezdności. Relacje zakazów skrętu poza analizą.

W bazy.csv punkty fuel i tereny industrial w WGS84. Dla linii podano średnią współrzędnych wierzchołków. To punkty wyszukiwania, bramy UNVERIFIED. Liczba obiektów fuel w kolejności tabeli wynosi 5, 1, 2, 1, 0. Brak wpisu w Rajgrodzie nie przesądza o braku stacji.

## Dowody i braki

Obejrzano zestawienie zdjęć. Zweryfikowano dekodowanie i SHA-256 wszystkich 37 plików. proof.png jest indeksem do lokalnych attribution.csv. Brakuje zdjęć stacji oraz części baz i przelotów. W Jedwabnem trzy ujęcia dotyczą jednego kościoła. WMS GUGiK przekroczył czas oczekiwania w dwóch wersjach zapytania. Nie wykorzystano ortofoto. Zdjęcia Commons służą za referencje historyczne i przestrzenne, bez gwarancji stanu obecnego.

pytest.log – 77 zaliczonych testów w 133,87 s (test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge). Bez Unity, visual-qa i zmian generatora. Lider przed ustawieniem punktów dostaw powinien potwierdzić bramy na ortofoto i uzupełnić widoki stacji. Pierwszy kandydat to Jedwabne, gdzie znany jest teren fabryki i pobliskie punkty paliwowe.
