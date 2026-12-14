# Wyniki • research-podlasie-monki-s25

Nowy katalog research/podlasie/monki na gałęzi research-podlasie-monki-s25. Od zera do 25 JPG, 25 wpisów attribution.csv (6 CC BY 3.0, 10 CC BY-SA 3.0, 9 CC BY-SA 4.0), 11 wierszy typologia.csv, 4 adresów zleceń i mapy PNG. README.md dokumentuje ruch i źródła. STATUS.md uzupełniony. Obejrzano zdjęcia i mapę, sprawdzono 25 sum SHA-256. Testy budżetowe 77/77 (testy.txt). Brak pomiaru bazowego wydajności, brak zmian gry.

Bez Unity, visual-qa i generacji. Bez potwierdzenia ramp, parkingu TIR, bazy przewoźnika, ronda ani wiaduktu w centrum. Lider powinien najpierw sprawdzić w ortofoto GUGiK wjazdy A/B oraz plac C i dopiero wtedy przypisać punkty cofania. Wysokości zastępcze do zamiany na LoD2.


![Mońki, DK65 i cztery adresy](mapa.png)

## Przejazd przez miasto

Od Grajewa prowadź tranzyt DK65 ulicą Ełcką, za Szkolną przez przejazd kolejowy Białostocką, dalej w stronę Knyszyna i Białegostoku. Na przejeździe [n1778182520](https://www.openstreetmap.org/node/1778182520) zachowaj miejsce na kolejkę przed torami. Magazynowa przecina kolej osobno (n3051121062, n1778182518). Zdjęcie 34 pokazuje typ przejazdu, przypisanie do konkretnego węzła UNVERIFIED. Na Mickiewicza odtwórz wyspę i malowanie rozdzielające z 21 po sprawdzeniu aktualności. Szkolna i Kolejowa obsługują kierunki poprzeczne, Słowackiego prowadzi do urzędu i al. Wojska Polskiego.

W badanym wyciągu nie stwierdzono numerowanej DW przez centrum, czynnej obwodnicy DK65 ani junction=roundabout. Most w514573306 na wschodzie ma bridge=yes, brak podstaw do modelowania wiaduktu nad DK65. Nie ustalono planowanych inwestycji. [GDDKiA, odcinek Mońki–Białystok](https://drogi.gddkia.gov.pl/informacje-drogowe/komunikaty/3178106).

## Ograniczenia do grafu gry

| Ulica | Obiekt OSM | Tag | Interpretacja |
|---|---|---|---|
| Jagodowa | w176533925 i n3051015654 | maxweight=8 | 8 t na odcinku i w punkcie |
| Jagodowa | n3051022462 | hgv=no | blokada punktowa |
| Gajowa | n3051015656 | hgv=no | blokada punktowa |
| Bez nazwy, w300992379 | n3051041051 | hgv=no | blokada punktowa |
| Mikołaja Reja | n3051090960 | maxweight=8 | 8 t tylko w punkcie |
| Przejazd 038 046 292 | n2335174678 | maxheight:signed=no | brak wskazanej wartości liczbowej |

Nie znaleziono liczbowego maxheight. Brak tagu nie potwierdza przejezdności. Nie rozszerzać zakazu na całą ulicę. Dane do symulacji, bez weryfikacji aktualnych znaków.

## Zlecenia

Nazwy w grze opisowe. Źródła identyfikują zakłady. Punkty A–D na mapie to pierwsze wierzchołki obrysów adresowych OSM. Położenie bram, obsługiwane zestawy, przepływy i wyposażenie ramp UNVERIFIED. Scenariusze do projektu placów poniżej.

| Punkt i źródło adresu | Dojazd od DK65 | Ładunek i manewr w grze | Zdjęcia |
|---|---|---|---|
| A [Zakład drzewny](https://www.yellowpages.pl/monrol/), Ełcka 41, w189343845 | zachodni wlot | rozładunek boczny drewna przy stosach, odbiór zrębków pod wiatą | 42, 48 |
| B [Wytwórnia pasz](https://www.cylex-polska.pl/firmy/eko-pasz--wytw%C3%B3rnia-pasz-zbigniew-kropiewnicki-11060498.html), Ełcka 43, w189343850 | zachodni wlot | dostawa zboża do kosza, odbiór paszy spod silosu | 37 |
| C [Mleczarnia](https://msm-monki.pl/kontakt/), Mickiewicza 62, w286990417 | Białostocka → Mickiewicza | cysterna przy zbiornikach, osobne cofanie chłodni do rampy | 06, 21 |
| D [Piekarnia](https://www.sobieski-piekarnie.pl/), Białostocka 69B, w188177958 | południowy wlot | dostawa mąki, ekspedycja w skrzynkach z rampy na placu | 33 |

Stacje do sprawdzenia pod kątem promienia skrętu i prześwitu wiaty są przy Białostockiej 85b (n1868880759, fot. 29) i Ełckiej (w301457765, fot. 44). Parking przy al. Niepodległości 2A (97) traktować jako miejski. Brak potwierdzonego parkingu TIR i samodzielnej bazy przewoźnika. Nie przypisywać im funkcji na podstawie samego placu.

## Budynki i ulica

Tabela typologia.csv rozwija klasy z docs/WORLD_GENERATION.md. Wysokości w metrach, kondygnacje i uproszczone dachy są WORKING_VALUE dla brył zastępczych. Pierwszeństwo mają LoD2 i funkcja BDOT10k. W próbce OSM 8 obrysów apartments ma 5 kondygnacji, 91 house ma 2, a 41 house ma 1. Nie wyprowadzać proporcji losowania z tych zliczeń. Brakuje liczby pięter dla 3399 obrysów building=yes. Urząd przy Słowackiego 5a (w176357501, 116) i kościół (00) traktować indywidualnie. Zdjęcia 03, 26, 67 pokazują szpalery i skwer, 16 i 30 układ kierunkowskazów, 23 pierzeję handlową, 35 obrzeże drogi. Nie kopiować szyldów, logotypów ani dawnych znaków jako bieżących przepisów.

## Pochodzenie

Zdjęcia archiwalne Wikimedia Commons. Plik attribution.csv podaje autora, stronę pliku, licencję i sumę SHA-256 każdej kopii. Metadane przez tools/refs/open_sources.py, dla 116 bezpośrednio ze strony Commons. Daty z metadanych mogą mieć dokładność roku. Przy adaptacji respektować BY i SA według wiersza.

Mapa i analiza © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL. Lokalny podlaskie-261108.osm.pbf. Okno 22.77–22.85 E, 53.38–53.43 N. Węzły wewnątrz lub drogi i obrysy z co najmniej jednym końcem wewnątrz, bez relacji. Obiekty przecinające całe okno mogą być pominięte. Mapa pokazuje ciaśniejszy kadr, czarne linie oznaczają tory, niebieskie klasę tertiary. Punkty blisko siebie nakładają się. Tabela zachowuje identyfikatory.
