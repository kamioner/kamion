# DW676 od Wygody • pole (1,1)

**Priorytet dla generatora** — rozdziel węzeł Wysockiego–Krzywoustego od krótkiego odcinka Raginisa w narożniku SE. Nie łącz ich przez las. Zachowaj pary jezdni na szwach, trójkąt ze zbiornikiem przy węźle i przerwy w lesie po stronie zakładów. Rondo turbinowe należy do kontroli za szwem E. Zlecenia na placu wymagają sprawdzenia dostępu.

## Jak czytać pakiet

- SOURCED [karta, tools/worldgen/regions.py] EPSG:2180, E/N [779019,597247]–[781067,599295], środek 780043/598271. Cały prostokąt, w tym teren poza miastem.
- [Manifest](manifest.csv) łączy [miniatury](kadry/) po ID z URL, autorem i licencją. 35 Mapillary (M), 12 Commons (C). M podaje surowy compass_angle w stopniach, odniesienie magnetyczne/geograficzne UNVERIFIED. Lokalizacje to metadane, nie pomiar osi. C bez pewnego azymutu. Miniatury tylko przeskalowane, na licencjach oryginałów [BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), [BY-SA 3.0 PL](https://creativecommons.org/licenses/by-sa/3.0/pl/) lub [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Tylko do porównania, bez pikseli i marek w grze.
- Źródło danych [GUGiK](https://mapy.geoportal.gov.pl/) WMS HighResolution. K, P, B, R i T to kwadraty 240 m wokół podanych środków, 1200 px, północ u góry. all obejmuje kafel na 4096 px. Data nalotu UNVERIFIED. URL GetMap w CSV, SHA256 dotyczy lokalnych plików w Data/raw/refs/refs-dw676-suprasl-01/ (dla C pomniejszone kopie). Surowe WMS poza Git. Parametr skali wyjścia nie określa dokładności nalotu.
- SOURCED [© OpenStreetMap contributors, ODbL](https://www.openstreetmap.org/copyright) podlaskie-261108.osm.pbf SHA256 0FF26CD42F175A5711C69B6D3087A9DCD3BB93367EDA16809C75A11CE6C3869D. [OSM](osm.csv) zawiera wybrane punkty i końce całych ways, także poza polem. Węzły zaokrąglono do metra. [Dojazdy](dojazdy.csv) zawierają przebiegi w kolejności OSM. Identyfikatory poniżej oznaczają ways, chyba że podano węzeł lub relację.
- SOURCED [lokalne bialystok-open-data] po transformacji WGS84 → 2180 przecinają pole 2 z 12 obiektów lasy.geojson i 0 z 41 drogi_osie.geojson. To wycinek, bez potwierdzenia aktualnej organizacji ruchu. Panoramax w prostokącie i KartaView w trzech próbach wokół osi nie dały kadrów.

## Układ i szwy

SOURCED [PBF, karta, K, M02–M12]. Wysockiego od S na E 779723.97 wchodzi dwoma pasami 634965587 → 216250475 (lewo | prawo). Powrót 672184936 ma jeden pas na E 779715.22. Od północy 137540630 → 249686135 rozszerza się z dwóch do trzech (prosto | prosto | prawo). Wyjazd na północ 672184935 → 194922746 → 614205250 ma dwa pasy, lewy zanika w prawy. Nie kopiować jednokierunkowości na łącznik 216250476, tagu brak. Na Krzywoustego S wjazd 1174569458 E 779920.06 → 249686130 (dwa, potem lewo | prosto | prosto), wyjazd 194922741 → 264218019 E 779902.31 dwoma pasami. Ekrany i latarnie z dwoma ramionami wzdłuż rozdziału. Limity z PBF 50 na południowej odnodze Wysockiego, 70 na obu szwach Krzywoustego.

**Zachować relacje przez węzeł 1681714496** [PBF]. 3549822 zabrania lewego 216250476 → 194922741, 3549823 lewego 249686135 → 216250476, 3549824 zawracania 216250475 → 672184936. Sygnalizatory 4327763794, 4327763795, 4327763799, sześć węzłów crossing=traffic_signals przy węźle. K pokazuje zebry przez rozdzielone jezdnie. Nie mnożyć przejść przez liczbę węzłów. W całym wyciągu 21 węzłów crossing, w tym unmarked.

SOURCED [PBF, all, P, M12–M23]. Od N 597701.59 jedna asfaltowa jezdnia 628350881, jeden pas ku N i dwa ku S, 50. Układ trwa na 939408529. Przejście przy N 597874, przystanki po przeciwnych stronach N 597851 i 597897. Pętla po wschodniej stronie przy N 598342–598361 [C12, 553620456 → 362255594]. Węzeł STOP 5343647182 (odpowiednik B-20) na 362256106 w kierunku Wysockiego, nie na głównej. Przejście z azylem przy N 598440 [M22]. Granica nazw przy 779670.40/598517.74.

SOURCED [B, M23–M32, PBF]. Białostocka ma odcinki z pasem rowerowym po prawej w kierunku N. 628350885 ma 70, 628350883 ma 50. Przy dojeździe do zachodniego wlotu 696329824 → 628350906 → 628350878 lewo | prosto ku N, jeden ku S. Zebra N 598802. Zatoki po obu stronach przesunięte względem siebie [B, M27, węzły 11942903643 i 11942903653]. Następny lewy pas 1307003089 → 628350876 przed przejściem N 599067. Dalej 1307003088 z 70 i zwężenie do dwóch pasów 1307003087 → 41532612, szew N na E 779768.78.

SOURCED [R, PBF, karta]. Raginisa ma dwa pasy na kierunek, 50. Ku E od S E 781007.58 przez 1225165147 → 1328547583 do N 597297.56 na E, pasy prosto/lewo | prosto/prawo. Ku S od E N 597313.22 przez 249686131 do E 780989.18. Zachować zatokę i wiatę po stronie jazdy ku S [6044556329, M33–34]. R pokazuje małe rondo już za granicą E. **To osobny obiekt**. Odcinek 513377576 zaczyna się na 781470.19/597611.53, 403.19 m za E. T i PBF potwierdzają przesunięty pierścień, OSM podaje turbo, dwa pasy prosto | prawo na tym wycinku. Nie przenosić tej reguły na cały obwód.

SOURCED [przecięcie polilinii PBF z E 779019]. Zachód od południa, N w m

| N | way | klasa |
|---:|---:|---|
|597785.48|677465626|track|
|597927.76|99899609|track|
|598428.27|230745384|track|
|598514.68|677465630|path|
|598803.47|1470075624|track|
|599109.69|207984398|residential|
|599131.41|542744313|track|
|599241.87|542744311|track|

## Różnice i pułapki interpretacji

- SOURCED [all, B, M22–25, M30, PBF] na 696332849, 696329825, 628350885, 628350883, 1307003090, 1537590577 i 1307003088 lanes=3 przy sumie kierunków 1+1. W obrazie są azyle, kliny i wygaszenia. ESTIMATED generować lokalne wyłączenia, bez trzeciego ciągłego pasa. Granice każdego klina UNVERIFIED.
- SOURCED [R, 249686131, 6044556329] zatoka leży poza dwoma pasami ruchu. Punkt przystankowy nie daje obrysu zatoki. M35 z 2020 pokazuje strzałki i przejście, układ dojazdu porównać z rondem w R. Daty przebudowy i zgodności kursu kamery z osią nie ustalono.
- SOURCED [P, 690716739, 266102519] jasna nawierzchnia przy placu obejmuje więcej miejsca niż osie dojazdów. Nie scalać ramion przez zielony klin ani interpolować dostępności pomiędzy placami. Brak potwierdzonego odwrócenia kierunku lub brakującej głównej jezdni w oglądanych wycinkach. Orto nie rozstrzyga treści znaków.
- UNVERIFIED B-16, B-18 i bieżące ograniczenia ciężarowe na osiach. Węzeł 8173672478 ma maxheight=1.5, maxwidth=2 i access=private przy 779284/599121. To brama poza osią, nie dowód B-16. Nie mapować ES:r6 z 3045881219 na polski znak.

## Kandydaci na zlecenia

Nazwy robocze fikcyjne. SOURCED [PBF, all, P] poligon 236399421 ma po przycięciu około 186940 m² (geometria do 0,01 m). Punkt karty 779823/597943 jest orientacyjny. Nie wyznacza rampy.

1. **Skład Jasny Żwir** — priorytet oględzin. W P widać jasne hałdy, pojazdy i otwarty plac. 690716739 od 779682.03/598181.62 przez bramę 6480782875 przy 779714/598172, dalej 690716731 z access=private. Drugie ramię 266102519 od 779683.28/598146.57 zbiega się przed bramą. ESTIMATED promień osi 28,9 m z okręgu przez kolejne punkty 779694.81/598176.05, 779705.23/598172.07 i 779714.36/598171.96 (abc/4A). To łuk wewnątrz dojazdu. Promień skrętu z głównej, szerokość otwarcia, obwiednia naczepy i zgoda UNVERIFIED. Północne ramię 690716737 też prywatne, z bramą 6480782878.
2. **Hale Nad Lasem** — zjazd 275335215 przy 779692/597855 [C10, all], w głąb w kierunku przeciwnym do zapisu way, brak oneway. Odgałęzienie 690716730 prowadzi do prywatnej 275335220. SOURCED jasne dachy i place pomiędzy halami. UNVERIFIED wysokość instalacji [C09], brama i zawracanie. Nie trasować tranzytu.
3. **Serwis Pod Wieżą** — 690716732 od 779695/597772 do bramy 2378951388 przy 779763/597774. Odgałęzienie 905615478 prywatne. Sąsiedztwo domu i wieży [C06–08]. UNVERIFIED szerokość i plac manewrowy. Do czasu pomiaru pominąć w zleceniach na zestaw.

## Obraz z kabiny

SOURCED [C01–02, C06–09, M16–19] biała wieża ciśnień na smukłych podporach z ciemnym wielobocznym dachem i okrągłymi oknami. Z południowego kierunku jazdy widać ją ponad zakładem, potem znika za drzewami. Przy niej jasny dom z czerwonym dachem, ESTIMATED parter i poddasze. Dalej niskie hale z jasnymi ścianami, kominem, rurami na podporach i odcinkami pełnego muru. [K, B, M28–31] przy węźle domy o spadzistych dachach, na północy jasne podłużne bloki o płaskich dachach i parkingi, naprzeciwko drobne altany. Dokładna liczba kondygnacji bloków UNVERIFIED.

SOURCED [M09–13, M18–28, C04–05] bariera na skarpie, żółte poręcze, łaty asfaltu, słupy z krótkimi wysięgnikami, wysokie iglaste i gęste liściaste podszycie. ESTIMATED sosny i brzozy, bez potwierdzonego składu gatunkowego. Utrzymać nierówną linię koron i pas cienia po zachodniej stronie. Na zjazdach przerywać szpaler. Pylony i reklamy zastąpić fikcyjnymi.

### Kamery WORKING_VALUE

E/N w metrach, azymut od północy siatki zgodnie z zegarem, zaokrąglony z kierunku osi lub wybrany na obiekt. Z i odsunięcie od krawężnika do ustalenia w scenie.

| E | N | ° | kontrola |
|---:|---:|---:|---|
|779749|597302|40|wlot z Wygody i wybór pasa|
|779761|597386|135|sygnalizacja M08|
|779863|597287|134|ekrany M04|
|779684|597996|178|wieża M16|
|779682|598182|110|brama P|
|779669|598455|178|azyl M22|
|779676|598939|193|zatoki B|
|779760|599274|194|szew N|
|781025|597261|50|jezdnia na wschód R|
|781038|597293|230|powrót w stronę S, zatoka R|
|781445|597570|50|poza polem, kontrola T u sąsiada|
