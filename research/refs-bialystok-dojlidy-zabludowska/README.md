# Dojlidy i Kuriany — Zabłudowska oraz Szosa Zabłudowska

**Rekomendacja** — do próby dostawy wybrać plac 264843214. Zachować połączenie za wschodnim szwem. Plac 1432555870 wymaga odtworzenia krótkiego wjazdu i sprawdzenia manewru między składowanymi materiałami. Oba zlecenia pozostają UNVERIFIED.

## Źródła i granice

- **SOURCED [O]** [PBF Podlaskie](https://download.geofabrik.de/europe/poland/podlaskie-261108.osm.pbf), © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright). SHA256 zgodny z docs/LICENSES.md, 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. [drogi.csv](drogi.csv) to osobna baza pochodna. 172 linie highway przecinające prostokąt, w tym piesze i polne, oraz 27 wybranych węzłów. Nie stosowano filtra 129 dróg z karty. E1/N1 i E2/N2 są końcami całego way w kierunku digitalizacji, mogą wypadać poza kaflem. Pominięto tagi source*. Identyfikatory n/w odpowiadają node/way.
- **SOURCED [G]** Źródło danych GUGiK (geoportal.gov.pl), [WMS HighResolution](https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolution), Raster, 1.1.1, EPSG:2180, JPEG. Pobrano 12.12.2026, daty nalotów UNVERIFIED. Wyłącznie pomiary i referencje. Bbox 783115,587007,785163,589055 z regions.py, 4096², o.jpg SHA256 9d91b4fa36e98994e9c30343260a3af88163520147ea634a9877bb947a6407ec. W dowodach o1.png północ, o2.png środek, o0.png wschód. Turkus oznacza OSM highway, żółty obrysy przemysłowe. Dodatkowe GetMap n.jpg 783960,588950,784080,589070 i e.jpg 784920,588045,785080,588205 po 960². Nazwy dwóch JPG 800² podają ich bbox.
- **SOURCED [F]** [manifest.csv](manifest.csv) — 32 obejrzane zdjęcia, Mapillary, strudel, 15.08.2024, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Tylko porównanie wizualne, bez pikseli i marek w grze. Arkusze 0–3 to pomniejszenia z numerami. Pliki w Data/raw/refs/refs-bialystok-dojlidy-zabludowska/. Pozycja computed_geometry po transformacji do metrów, compass_angle z API zaokrąglony do stopnia, odniesienie magnetyczne/geograficzne UNVERIFIED. Kadry F01–05 przy Zabłudowskiej, F06–32 na Szosie. Wszystkie ku SE. Panoramax zwrócił pustą listę, KartaView odmówił dostępu. Brak zdjęć powrotnych w pakiecie.
- **SOURCED [M]** Bbox drogi_osie.geojson z Data/raw/refs/bialystok-open-data/manifest.jsonl (10.11.2026) kończy się na 23.174022°E, poza kaflem. Nie potwierdza wjazdów. ADR 0372 nieobecny w sprawdzanej gałęzi.

## Oś od północy do wschodu

**SOURCED [O, G]** Jedna jezdnia, 1634 m po przycięciu. Sprawdzono zgodność końców kolejnych linii w obie strony, od 783980.97/589055 do 785163/587932.95 (różnica 0,01 m względem karty po zaokrągleniu wierzchołków). Bez ronda i węzłów traffic_signals. Nie wykryto relacji type=restriction z członem wśród badanych way. W przeciwnym kierunku czytać tabelę od dołu.

| Way w kolejności SE | Pasy i prędkość z O [km/h] | Kontrola geometrii |
|---|---|---|
|1279979837|50, SE prosto i w prawo, NW jeden|Logarytmiczna 701192313. Wyspa trawiasta przy łączniku, bez ruchu okrężnego.|
|1279979838, 1292600132|50, SE jeden, NW lewo i prosto|Zebra 5568874524 bez sygnalizacji. 2951393779 na bocznym wlocie. Zatoka 2951393777 przy jasnej kostce. 268377378 tylko zgodnie z kierunkiem do osi, access=no, psv=yes.|
|1279979842, 614216214, 70546087|90, dla HGV 70 na pierwszym i ostatnim. Środkowy bez limitu w danych.|ESTIMATED 1+1 [G,F05–17]. Nie przedłużać skrętów. Zmiana nazwy przy 784132/588920.|
|1279979846, 268373787, 984078934|50, ESTIMATED 1+1 [G,F18–27]|D-42 n11881883885, Słoneczna 179634037, most 268373787, plac i przystanek 9099035461. Serwis 1279979853 jednokierunkowy z 784947/588226 do 784923/588218.|
|70546013|50, dwa pasy|STOP n4075373481 na Kurianach 89796632 ku drodze głównej (odpowiednik B-20, wygląd tarczy UNVERIFIED). Przejście 11942903667 na bocznej, 9099035460 na osi. Zatoka 9099035456, dalej Polna i dojazd do hali.|

**SOURCED [O]** Na osi maxaxleload=11.5 t. W badanym wyciągu brak maxweight, maxheight i oznaczeń B-16/B-18. **UNVERIFIED** aktualne ograniczenia, dopuszczalność skrętu w lewo i dostęp prywatny. D-42 n11881883869 przy północy sprawdzić w widoku NW. Tablic miejscowości 841774290 i 841922482 nie używać do przełączania prędkości.

### Rozbieżności i braki do uwzględnienia

1. **SOURCED [G n.jpg, O]** Trzy pasy w tagach nie opisują skosów, kreskowania i zmiennej szerokości przy Logarytmicznej. Wygasić środkowy pas na polu wyłączonym. Pętli autobusowej nie udostępniać ciężarówkom.
2. **SOURCED [G e.jpg, O]** Przy 784996/588175 jest punkt crossing na bocznej, ale na rastrze nie widać wyraźnej zebry jak przy 785005/588141. Nie powielać malowania automatycznie. Przy wiacie po stronie NW i przystanku SE poszerzenia traktować jako zatoki, bez dodatkowego pasa tranzytowego.
3. **SOURCED [G o0, O]** Droga 268373782 omija plac od wschodu. Widoczne odgałęzienie między składowiskami nie ma osobnej osi. W 264843214 zachodnia część poligonu jest trawiasta. Nie wypełniać całego landuse nawierzchnią placu.
4. **SOURCED [O]** Na zachodzie zachować Wigierską N588736, Holowniczą N588231, Brzegową N587916, Wiejską N587045 i osobno 538815014 N587046 oraz 953424094 N587038. Na południu E783147, 783153, 783198, 783282, 783540, 783615, 783654, 784697, 785081 kolejno 953424094, Wiejska, 700400174, Pogodna, 1314551524, Topolowa, Leśna, 1305898174, 1305906498. Topolowa ubita, Lipowa piasek, Liniowa asfalt z chodnikami, Łąkowa nieutwardzona. Asfalt 1305898174 wychodzi też przez E przy N587644.

## Zlecenia fikcyjne i geometria

**SOURCED [O,G]** Powierzchnie po przycięciu. Dla obu wjazdów z NW skręt w prawo, z SE geometrycznie w lewo. Powrót na oś w stronę miasta wymaga przecięcia przeciwnego pasa. Najpierw testować wjazd z NW i wyjazd na SE.

- **Hala „Splot Pól”**, 264843214, 25 827 m². Z 70546013 w 785158.77/587938.54 na asfalt 1432555867 ku W, w 785115.83/587934.03 na 264843212 ku S, brama 11881883954 w 785119.58/587917.10. Za nią stoją naczepy, dalej hala i odnogi serwisowe. Nie prowadzić dalej na zachód przez gruntowy 1432555868. Wlot około 4 m od szwu, potrzebny bufor sąsiada.
- **Skład „Kamienny Zagon”**, 1432555870, 6690 m². Z 984078934 w 784937.90/588203.99 na 268373782 ku SW. **ESTIMATED [G]** wjazd na zachód około 784923/588186 przy przerwie w ogrodzeniu. Wewnątrz wąskie alejki między rzędami materiałów. Brak potwierdzenia ruchomej bramy. Nie kierować zestawu do centroidu.
- **ESTIMATED [G]** Promienie zaokrąglenia wewnętrznej krawędzi przy prawoskręcie z osi wynoszą około 6 m dla obu wlotów. Okrąg przez trzy ręcznie wskazane piksele od lewego górnego rogu, 0,125 m/px w odpowiedzi WMS. Hala (492,354) (536,340) (551,298) daje 6,4 m, skład (546,203) (562,231) (551,268) daje 5,6 m. Trawa i cień utrudniają wybór krawędzi. **UNVERIFIED** promień toru pojazdu, światło bram i przejezdność. Sprawdzić obwiednię ciągnika z naczepą, zapas przy ogrodzeniu i możliwość zawrócenia.

## Obraz z kabiny

**SOURCED [F01–04, F07–16]** Przy północy łukowe wysięgniki, krawężnik i kostka. Dalej kruszywo, słupki, koszone rowy, nierówny szpaler liściasty z lukami na pola i dojazdy. Od strony posesji grupy iglaków. F09 niska szara hala, F13–15 słupki pastwiska. Nie ciągnąć chodnika przez pola.

**SOURCED [F18–32,G]** Dwa odrębne miejsca z barierami F16 i F24. Tylko drugie potwierdzone tu jako most OSM. Przy Kurianach wiata, przewody, słupy, gęste żywopłoty, jasne domy z balkonami, strome dachy i niskie hale. **ESTIMATED** dom F30 dwie kondygnacje, jasna kora F27 sugeruje brzozę. **UNVERIFIED** dokładne gatunki i wysokości. Reklamy zastąpić fikcyjnymi.

### Kamery WORKING_VALUE

E/N w metrach, azymut od północy siatki zgodnie z zegarem. Punkty osi do odsunięcia na prawy pas w scenie. Wysokość z modelu kabiny.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|783981|589055|132|prawoskręt i zebra|
|784119|588932|312|zanik pobocza i lewoskręt|
|784455|588633|132|szpaler i zjazdy|
|784650|588461|312|granica zabudowy|
|784828|588302|132|most i skład|
|784963|588182|312|zjazd do składu od wschodu|
|784985|588162|139|Kuriany i zebra|
|785063|588065|323|zatoka i przejście od SE|
|785138|587966|143|wjazd przy szwie|
|785116|587934|168|brama hali|

## Runda 2

**SOURCED [manifest.csv](manifest.csv)** Pakiet wzrósł z 32 do 67 zdjęć. Wcześniejszy opis [F] dotyczy F01–32. Wszystkie nowe zdjęcia na [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), tylko do oceny wizualnej. Arkusze r0–r3 i rcheck zawierają pomniejszenia z numerami F. Autorzy, daty i linki do oryginałów w manifeście.

|Kadry|Autor i źródło|Zastosowanie|
|---|---|---|
|F33–35|malenki, Mapillary 2010|Dawne tablice miejscowości i granicy zabudowy. Azymut API −1 oznaczono UNVERIFIED.|
|F36–57|d3mol3k, Mapillary IV 2024|Wiosenny widok przez szpaler, przystanki, zabudowa i wloty. Na końcu kolejność przestrzenna F55 → F57 → F56.|
|F58–61, F62–65|richlv i zsolt, Mapillary VII 2017|Ogrodzenia i pobocza przy dojazdach w pochmurny i słoneczny dzień.|
|F66–67|Kedzio89r, Wikimedia Commons przez Openverse, VIII 2014|Bocianie gniazdo Kuriany oraz Bocianie gniazdo Kuriany2. Miniatury Commons 500 px, pozycje z Commons, czas EXIF bez strefy, kierunek nieznany.|

### Wskazówki do odbioru

- **SOURCED [F36–43]** Od wyspy i krawężnika przejść do pobocza z trawą. Zachować przerwy w iglakach na widok bramy F40 i otwarte pole F42. W F41 znak przystanku stoi przy trawie. Nie powielać wiaty z F54 przy każdym znaku.
- **SOURCED [F24–26, F50–52, F58–59, F62–63]** Przy dojeździe do składu sprawdzić w kolejności bariery mostu, wiatę po lewej i wysoki żywopłot na czerwonych słupkach po prawej. Z pozycji kierowcy zieleń zasłania plac. Wlot przy jasnej hali w F52 traktować jako osobny punkt orientacyjny. **UNVERIFIED** dokładne przypisanie wlotu do bramy składu.
- **SOURCED [F32, F55–57, F60–61, F64–65]** Przy wschodnim szwie odróżnić regały i biały dom od szerokiego zjazdu przy szarej hali. Do porównania wlotu użyć F32. **UNVERIFIED** widok w głąb serwisówki, szerokość otwartej bramy i manewr naczepy. Kamera 785116/587934, 168° nadal wymaga odbioru w scenie.
- **SOURCED [F66–67]** Dwa boczne widoki słupów z podporami, przewodów i gniazd. **UNVERIFIED** obecny stan. Nie umieszczać słupów w punktach wykonania zdjęć.
- **ESTIMATED [F24, F50]** Oba kadry pokazują bariery mostu, pozycje kamer różnią się o 41 m E i 37 m N (około 55 m). To odległość między zapisanymi punktami, bez pomiaru błędu GPS. Do osadzania geometrii użyć [O,G]. Zachować osobno bazę OSM i manifest zdjęć.

### Pokrycie i luki

Mapillary, bbox WGS84 23.228134,53.072120,23.260445,53.091575 po przycięciu do EPSG:2180 dał 286 rekordów, w tym 283 z azymutem po zaokrągleniu 126–151° oraz trzy bez kierunku. F33–35 nie potwierdzają przejazdu NW. Panoramax zwrócił zero obiektów, KartaView zwrócił Restricted access. Flickr CC dla Kurian bez potwierdzonego kadru w polu. Openverse z filtrem by, by-sa, cc0 zwrócił sześć wyników dla Kurian i zero dla Szosy Zabłudowskiej. Dwa przyjęto po sprawdzeniu pozycji w Commons.

**UNVERIFIED** powrót NW i ograniczenia widoczne od SE. Najpierw skontrolować kamerę 785063/588065, 323° i 784963/588182, 312° z tabeli powyżej. Nie wyprowadzać zakazów ani dopuszczalności lewoskrętu ze zdjęć w przeciwną stronę.
