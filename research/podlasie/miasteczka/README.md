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
