# Pieczurki | referencje do widoku z kabiny

Najpierw odtworzyć dwa różne węzły na Sulika. Przy Dolistowskiej jest skrzyżowanie z azylami, na południowym szwie wielopasowe rondo z sygnalizacją. Najważniejsza korekta względem podkładu z 2024 r. dotyczy wschodu ul. 42 Pułku Piechoty.

![Cały kafel](all.jpg)

## Jak czytać dowody

- SOURCED [rejestr tools/worldgen/regions.py, karta w artifacts/codex-bialystok-plan-s25/zadania] EPSG:2180, E/N w metrach, prostokąt 781067–783115 × 593151–595199. Północ siatki u góry. Na zdjęciach lotniczych fuksja oznacza główne osie, turkus drogi service, żółty granice trzech terenów przemysłowych, czerwone punkty wszystkie barrier, również krawężniki. Brak kolorowej linii na ulicy lokalnej nie oznacza braku drogi.
- SOURCED [© OpenStreetMap contributors, ODbL 1.0](https://www.openstreetmap.org/copyright) [PBF 2026-11-08](https://download.geofabrik.de/europe/poland/podlaskie-261108.osm.pbf), sprawdzony SHA256 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. [Drogi](drogi.csv) zawierają 491 wayów, w tym 105 klas trunk–tertiary z łącznicami. WKT przycięte do kafla i uproszczone z tolerancją 0,05 m. Start i azymut dotyczą oryginalnego początku way, również poza polem. Puste pole = brak tagu. [Punkty](punkty.csv) obejmują 527 węzłów. [Relacje](restrictions.json) obejmują 13 ograniczeń z co najmniej jednym way przecinającym kafel, także z via poza nim. Format to ID, tagi i lista trójek rola/typ/ID. Zachować via przy łączeniu szwów.
- SOURCED [Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl)](../../Data/SourceManifests/wave-offline-orto-bialystok-pieczurki.json). Otwarte ORTO RGB 26–27 maja 2024, piksel 0,25 m. Manifest zawiera URL, daty i licencję czterech arkuszy. all ma 2 m/px, gate 0,5 m/px, mid, south, east i small 0,25 m/px. A/B/C to powiększenia 2×.
- SOURCED [lokalny wyciąg Białystok open data, Data/raw/refs/bialystok-open-data] po transformacji WGS84 → 2180 kafel przecina 0 z 41 geometrii drogi_osie, 0 z 14 sciezki_rowerowe i 0 z 12 lasy. Wyciąg nie potwierdza stanu bram. Nie ekstrapolować zasięgu próby na miasto.
- SOURCED [manifest zdjęć](manifest.csv) 36 różnych miniatur CC0, Rakoon, Commons, lata 2018–2024. Pozycja z geotagu zaokrąglona do metra dotyczy aparatu. Azymut oryginału UNVERIFIED. Opisy po oględzinach. Wyłącznie referencje, pominąć napisy handlowe i logotypy.

## Jezdnie i różnice między rocznikami

| Oś | SOURCED [way / obraz] | Wniosek do generatora |
|---|---|---|
| Sulika | 175054472 i 223704943 po 2 pasy w przeciwnych kierunkach, 606396451 pojedynczy wjazd od zachodu. 253839995 ma lewo, prosto, prosto, prawo. [mid](mid.jpg), [P23](P23.jpg) | Rozdzielić obie jezdnie i łącznice. Przy Dolistowskiej odtworzyć zebry na czterech ramionach, wyspy, wysięgniki i 4 węzły sygnalizacji 4793166447–450. Nie prowadzić service równoległego do osi jako dodatkowego pasa. |
| Łapko i Ciołkowskiego | [south](south.jpg), 191950498, 191950499, 223704946, 249640404 mają junction=circular, oneway=yes, 3–4 pasy. 263787044 z południa L/P/P/R (P = prosto), 263729776 lewo, lewo/prosto, prawo/prosto. 614216220 na wschodzie 2 pasy. | Zachować cztery węzły świateł przy wyspie, zebry i czerwone przejazdy. Prawy pas 191950498 ma bus:lanes kończące się designated. [P30](P30.jpg) potwierdza napis BUS w okolicy historycznie. Nie przenosić na całą oś. |
| 42 Pułku Piechoty | 183259035 i 264215505 po 2 pasy, 659513363 ma 2 na wschód z lewoskrętem i 1 przeciwny, 1193147968 ma 1+3 z lewoskrętem i scaleniem w kierunku backward. Światła 4231686293 przy 782426,9 / 594600,9. | Zachować zmiany przekroju. Na [gate](gate.jpg) widać poszerzenie przy przystanku 3248012024 na zachód od ronda Tarasiewicza i po stronie południowej na wschód przy 6174823722. ESTIMATED zatoki, sprawdzić krawędź przed modelowaniem. |
| Brzechwy | 302577584 ma 2 pasy, pary 29315390/91 i 542953704/05 po jednym jednokierunkowym. [gate](gate.jpg) potwierdza okrąg Tarasiewicza i wydzielone wloty, [P06](P06.jpg) oznakowanie. | Nie scalać rozdzielonych wlotów. Zachować fragment ronda Pasławskiego na szwie N. Liczba pasów na samym rondzie Tarasiewicza UNVERIFIED. |
| Ofiar Zbrodni Wołyńskiej | [east](east.jpg) przy 782819 / 594573 pokazuje prostą drogę i przecinkę od północy, [P13](P13.jpg) pokazuje stan robót. OSM 1308415747, 1354446168–170 i 1426355318/19 należą do jednokierunkowego ronda bez oznakowania pasów. 1453402568 ma 2 pasy przy szwie E. | Konflikt dat. Przyjąć nowszy obrys OSM, zamaskować stare oznaczenia na rastrze. Na północ od ronda turkusowe alejki wchodzą w stary skraj lasu. Nie obsadzać ich drzewami z ORTO. Docelowe krawężniki i liczba pasów ronda UNVERIFIED. |

SOURCED [punkty.csv, drogi.csv] 218 crossing, 31 bus_stop i 9 traffic_signals to liczby węzłów, również na drogach pomocniczych. Nie tworzyć automatycznie 31 zatok. Na Bogusławskiego 3024659180/81 mają highway=stop (odpowiednik funkcji B-20, tarcze UNVERIFIED). B-21 i B-22 przy 781235 / 594810 sąsiadują z B-1. Brak jawnych B-16/B-18 w badanych punktach. OSM podaje maxheight=2 na parkingu 1300618836 koło 782894 / 594489. Wykluczyć ten odcinek dla wysokiego zestawu. maxaxleload=11.5 na 253839995 dotyczy osi. Nie wywodzić z tego limitu masy całkowitej. Aktualne znaki i legalność przejazdu UNVERIFIED.

## Trzy fikcyjne zlecenia

[Zestawienie A i B](gate.jpg) · [plac C](small.jpg). SOURCED [OSM landuse=industrial i ORTO]. Punkty poniżej są wjazdami, nie centroidami. Wszystkie manewry zestawu UNVERIFIED.

1. **B „Północna Hala” — pierwszy do próby**, 236098700. Od ronda Tarasiewicza na południe Dolistowską 208050455, skręt w lewo przy 781631,9 / 594557,1 na 418922806, brama 4191376836 przy 781647,5 / 594555,5, dalej 654995163 wzdłuż hali. [B](B.jpg) pokazuje auta po obu stronach wlotu. ESTIMATED promień północnego narożnika zielonej wyspy przy parkingu ok. 5,6 m z okręgu przez piksele (303,166), (316,194), (350,207) od lewego górnego rogu przy 0,125 m/px. To łuk obrzeża, promień toru ciągnika pozostaje UNVERIFIED. Sprawdzić tylny zwis przy autach i miejsce na wyprostowanie przed bramą.
2. **A „Skład Zachodni”**, 236098696. Z 42 Pułku przy 781458,9 / 594679,9 na 228040087 → 418922807 → szlaban 4191376881 przy 781454,1 / 594611,5. Za nim 418922808 ma access=private. [A](A.jpg) pokazuje pojazdy przy krawędzi i przecięcie ciągu pieszego. Cień zasłania narożnik, promień UNVERIFIED. Wyłącznie scenariusz z dostępem do zakładu.
3. **C „Magazyn pod Lasem”**, 759184241. Z Dolistowskiej przy 781601,4 / 594144,8 na 408646145 → utwardzony kruszywem 408646148 → przy 781436,7 / 594125,2 na północ 408646138. [C](C.jpg) pokazuje parkowanie i ścianę hali tuż przy torze. Brama 13135185217 leży na sąsiedniej odnodze. Brak rozdzielnego łuku na płycie, promień UNVERIFIED. Nie tworzyć zjazdu bezpośrednio z Sulika.

## Materiały i sylweta

SOURCED [P01–05, P15–18, P31–36] na ulicach lokalnych rozróżnić asfalt z łatami i kostkę z czerwonym pasem chodnika. Krótkie ogrodzenia, przewody napowietrzne, spadziste czerwone i grafitowe dachy z lukarnami. ESTIMATED domy 1–2 kondygnacje plus poddasze. [P10](P10.jpg) ma jasną elewację z pomarańczowymi pasami i balkonami, około 5 poziomów z cofniętą górą. P11 i east pokazują parkingi, płaskie dachy bloków i dziedzińce. P20–22 pokazują niską halę, betonowe panele i zielone wejście. P07, P12 i P29 rozróżniają dojrzałe iglaki, jasne pnie na skraju przecinki i palikowane szpalery. ESTIMATED brzozy i sosny. P14 i P33 pokazują różnicę między dwuramienną latarnią drogową a pojedynczym wysięgnikiem. Nie powtarzać jednego modelu na obu klasach ulic.

## Kamery kontrolne

SOURCED [geometria OSM] azymut zgodnie z ruchem wskazówek zegara od północy siatki do punktu 15 m dalej na przyciętej osi lub do jej końca. To punkty inspekcji, wysokość i przejezdność UNVERIFIED.

| way | E | N | ° | kontrola |
|---|---:|---:|---:|---|
|606396451|781067,0|594272,7|97,7|łącznica W|
|183259035|781067,0|594737,2|101,6|42 Pułku od W|
|542953705|781573,6|595186,8|343,6|szew N|
|263787044|782459,8|593151,0|342,2|Łapko|
|614216220|783115,0|593655,3|236,7|Ciołkowskiego|
|659513363|782119,1|594627,7|95,4|lewoskręt|
|1453402568|783106,9|594543,0|94,7|szew E|
|208050455|781633,1|594628,2|176,3|wjazd B|
|253839995|781756,3|594234,6|276,8|światła Sulika|

