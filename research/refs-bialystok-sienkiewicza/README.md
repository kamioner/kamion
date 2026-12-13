# Białystok · Sienkiewicza | referencje do kafla (0,−1)

**Od C prowadź próbę przez al. Tysiąclecia PP.** Na północnym szwie Bitwy Białostockiej way 178208423 ma hgv=no i goods=delivery. Nie traktować tego drugiego tagu jako pozwolenia dla zestawu. Żaden z trzech placów nie ma potwierdzonego publicznego wjazdu dla ciężarówki.

## Przejazd kontrolny

SOURCED [przejazd.csv, relacje.csv, O1–O3, O0]. Od (777757.52,595199) jedź na południe po 999223604, przez skrzyżowanie z Bitwy, pod koleją, przez rondo św. Faustyny Kowalskiej na Jurowiecką. Z 211650003 i 813157021 oba pasy w prawo na Sienkiewicza. Na dojeździe 333792440 piąty pas od lewej ma right, czwarty i szósty mają access=no w access:lanes. Skręt na zachód w Piłsudskiego (182884311). Powrót przez szew N ma osobną jezdnię 999223599 przy E 777772.07.

Pomiar po osiach w EPSG:2180 po przycięciu do bbox daje 1857,75 m. Wyszukiwanie po skierowanych krawędziach nazwanych osi, rond i łączników bez nazwy z pominięciem hgv=no. Wszystkie 31 styków kolejnych wayów mają wspólny identyfikator końca i początku. W badanych relacjach restriction żaden z 32 wayów nie jest członkiem from. W szczególności 7379202 dotyczy wjazdu z 364618263 na 505665645. W CSV zachowano całe waye, również przed szwem. UNVERIFIED — skrajnia kolejowa, ciągłość między pasami, symulacja zestawu i legalność całej trasy. Nie trasować przez pasy zastrzeżone.

## Inwentarz drogowy

SOURCED [osie.csv, punkty.csv]. Liczby dotyczą odcinków o dokładnej nazwie, w tym dwóch service (413351076 i 983045502). Pasy to zakres jawnych lanes na way, łącznie dla obu kierunków na drodze dwukierunkowej. Kolumna → liczy oneway=yes zgodnie z kolejnością E,N w CSV. Z i S to unikalne węzły highway=crossing i traffic_signals na osi, nie liczba skrzyżowań. Węzeł wspólny może wystąpić przy dwóch nazwach.

|Oś|waye|→|pasy|Z|S|Przykład w kierunku way, od lewej|
|---|---:|---:|---|---:|---:|---|
|Piłsudskiego|39|39|3–5|21|12|211649990 zawracanie/lewo, lewo, prosto, prosto, prawo BUS|
|Poleska|37|20|1–4|13|6|100933423 lewo/prosto, prosto/prawo|
|Sienkiewicza|57|41|2–6|17|15|35414799 lewo, prosto, prosto/prawo|
|Tysiąclecia PP|25|25|2–4|6|2|261468656 lewo, prosto, BUS/taxi, prawo|
|Jurowiecka|27|27|2–4|12|5|385142717 lewo, dwa prosto, prawo|
|Radzymińska|12|4|1–3|11|3|178769315 lewo, prosto/prawo|
|Bohaterów Getta|11|9|2–4|10|2|244996465 lewo, prosto, prosto/prawo|
|Bitwy Białostockiej|14|4|1–4|5|1|591358169 lewo, prosto/prawo|

Czytać również turn:lanes:forward i :backward. Brak lanes na 9 wayach pozostawić jako UNVERIFIED. Na 385736965 jest hgv=no. W uzupelnienia.csv są ronda, bramy, dojazdy i 18 węzłów highway=stop w polu. Nie stwierdzono dosłownych B-16/B-18/B-20 w wybranych tagach węzłów. STOP na jezdni [foto 8] nie potwierdza pionowego znaku. Węzeł 10076855202 maxheight=2.8 dotyczy lokalnego przejazdu przy prywatnym 1101061489. Nie przenosić na arterię. Brak potwierdzenia wartości B-16/B-18 na trasie.

## OSM i ortofoto

SOURCED [ortho.csv]. O0–O8 to obrazy północą w górę, 180 × 180 m, próbka WMS 0,2 m/px. G0–G8 to podglądy tych samych okien z osiami turkusowymi, rondami i lokalnymi dojazdami przemysłowymi w kolorze magenta, granicami żółtymi i bramami czerwonymi. Warstwa pokazuje wybór, pominięte ulice boczne nie są automatycznie lukami OSM. Data nalotu UNVERIFIED.

|Para|Wniosek z porównania|
|---|---|
|[O0](O0.jpg) / [G0](G0.jpg)|Piłsudskiego × Sienkiewicza. Cztery rozdzielone ramiona zgodne. Po stronie NW oddzielny plac ze stanowiskami autobusów i wyspą. Nie rozszerzać do niego obrysu jezdni głównej.|
|[O1](O1.jpg) / [G1](G1.jpg)|Poleska pod koleją przy rondzie św. Faustyny. OSM lanes=2 na pierścieniu, na obrazie nie widać ciągłego podziału na dwa pasy. Zachować topologię, malowanie UNVERIFIED. Wlot od północy pod torami, przejścia odsunięte od wyspy.|
|[O2](O2.jpg) / [G2](G2.jpg)|Tysiąclecia × Bitwy. Wyspy i rozdzielenie jezdni zgodne. Czerwone przejazdy obok zebr na czterech ramionach. Pojedyncza oś południowego wlotu nie oddaje rozszerzenia do czterech pasów 261468656.|
|[O3](O3.jpg) / [G3](G3.jpg)|Jurowiecka. Widoczne zwężenie po skrzyżowaniu i plac po NE. Wygasić pasy skrętu przy zmianie 505665645 → 673906199. Autobus na jezdni nie dowodzi zatoki.|
|[O4](O4.jpg) / [G4](G4.jpg)|Radzymińska, rondo ks. Krupskiego. Dwa pasy dolotu, czerwone przejazdy, zielony środek. OSM 450854812 ma jeden pas, inne łuki po dwa. Brak czytelnej granicy zmiany na ortofoto, nie powielać jednego przekroju dookoła.|
|[O5](O5.jpg) / [G5](G5.jpg)|Bohaterów Getta × Piłsudskiego. Dwie zebry przez aleję i skośna krawędź placu po NE. Oś nie wyznacza granicy utwardzenia. Budowa NW to stan zdjęcia.|
|[O6](O6.jpg) / [G6](G6.jpg)|Widoczny zjazd do hali zgadza się z osią. Droga wewnętrzna za bramą ma zakaz.|
|[O7](O7.jpg) / [G7](G7.jpg)|Dwa zjazdy zgodne, dolny plac częściowo zajęty przez auta i składowanie. Górna droga ma lokalne poszerzenie niewyrażone linią.|
|[O8](O8.jpg) / [G8](G8.jpg)|Wschodni dziedziniec łączy się wizualnie z drogą wewnętrzną. Brak potwierdzonego przecięcia granicy 392226374 przez service w badanym wycinku. Nie łączyć przez pas drzew.|

Nie potwierdzono przesunięcia wymagającego zmiany osi. Rozbieżności dotyczą głównie czytelności podziałów i obrysów. Nie ma bus_bay na badanych osiach. Zatoki UNVERIFIED poza obserwacją oddzielnych stanowisk O0. Przystanki sprawdzać przez highway=bus_stop w punkty.csv, wiatę z [9](foto0.jpg) oraz poszerzenie [38](foto36.jpg).

## Fikcyjne zlecenia · bez odblokowania ruchu

SOURCED [uzupelnienia.csv, G6–G8, osie.csv]. Punkty E/N w metrach.

* **Ciepłoserwis**, 392226308. Od Bitwy 178208423 przez 392226358 do bramy 3954799571 (778385/595165), dalej 392226352 access=no. Odrzucić. Alternatywa od 25447144 przez 392226361 do 3954799499 (778328/594839) kończy się na 264234906 private.
* **Skład Północny**, 392226375. Od 25447144 w 392226334, brama 3954799505 (778190/594851), następnie 264234910 private. Drugi wariant z 392226361 przez krótki 392226331 do 3954799509 (778272/594877), dalej 392226356 private. Najpierw zbadać tor naczepy i warunki dostawy.
* **Magazyn Łuk**, 392226374. Dojazdy 227397915, 227397930 i 1463981181 private. Nie ma węzła gate do 12 m od obwodu w polu. Dojazd 394581915 od wschodu nie potwierdza wjazdu do zakładu. Sprawdzić sąsiada za E 779019.

ESTIMATED [O7]. Promienie łuków krawędzi przy wlocie 392226361 około 11 i 9 m, przy 392226334 około 8 m. Okręgi przez trzy ręcznie wskazane piksele od lewego górnego rogu O7 odpowiednio (424,251)/(426,293)/(451,318), (349,346)/(377,330)/(404,334), (232,491)/(237,522)/(269,541). To przybliżenie krawężnika. Promienie manewru ciężarówki, światło bram i zgoda na wjazd UNVERIFIED.

## Referencje wizualne i kamery

SOURCED [manifest.csv](manifest.csv). 38 obejrzanych miniatur Wikimedia Commons, Rakoon, [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Plansze [0–11](foto0.jpg), [12–23](foto12.jpg), [24–35](foto24.jpg), [36–38](foto36.jpg). Pominięto wnętrze 4. E/N przeliczone z GPS Commons i zaokrąglone do metra, dokładność GPS UNVERIFIED. Najbliższa oś to odległość od aparatu do linii z zestawu ośmiu ulic. Nie przesądza o adresie ani kierunku zdjęcia. 32 kadry w odległości do 10 m. Marki, reklamy i mural wyłącznie do analizy skali. Bez przenoszenia grafik i nazw.

* Centrum [0, 12, 14, 15, 21–24] — przeplatać niski dom pod blachą i tynkowane pierzeje z usługami, lukarnami i metalowymi balkonami. ESTIMATED 3–4 poziomy w pierzei z kadrów 14–15. Przy narożniku zachować ochrowy tynk i ciemniejszy cokół. Nie powtarzać szczytów na każdej parceli.
* Poleska [5–10] — odsunięte od ulicy żółto-szare bloki, parking za trawnikiem, odsłonięte rury na skarpie, chodnik płytowy. Rozróżnić czerwone ramy wiaty, oprawy na wysięgnikach i łuk sygnalizatora.
* Osiedla [26–37] — trawa, odsunięta alejka i drzewa w nieregularnym rytmie. ESTIMATED brzozy [33], iglaste [28], pozostałe gatunki UNVERIFIED. Zostawić prześwity na numery bloków. Stosować naprzemiennie pełny płot i ażurowe barierki według funkcji miejsca.
* Bitwy [38, O6–O8] — hale o rozległych jasnych i szarych dachach, wąskie pasy trawy, place z autami, zbiorniki. Nie utrwalać robót z 2021 [17,25] jako stanu docelowego. Brak pewnego kadru kościoła w tej próbie.

Kamery ESTIMATED — pozycje z OSM, azymut siatkowy od +N zgodnie z ruchem wskazówek, zaokrąglony z cięciwy way. To propozycje do QA, nie azymuty zdjęć.

|E|N|°|Cel|
|---:|---:|---:|---|
|777758|595199|153|999223604 wjazd C|
|777882|594878|172|999223592 światła Bitwy|
|777945|594423|172|946729190 pod koleją|
|778023|594351|265|100933423 rondo od Poleskiej|
|778273|593897|133|673906201 rozszerzenie Jurowieckiej|
|778407|593661|221|333792437 pasy do Piłsudskiego|
|777338|594365|221|178769315 rondo Krupskiego|
|777612|593776|182|244996465 Bohaterów Getta|
|778063|594799|41|25447144 dojazdy do hal|

## Pochodzenie i ograniczenia

* EPSG:2180 [776971,593151,779019,595199], powiat 2061, rejestr tools/worldgen/regions.py. Karta wskazuje ADR 0364, brak odrębnego pliku w tej gałęzi.
* © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, baza pochodna OSM w CSV i nakładkach G. Geofabrik podlaskie-261108.osm.pbf, 2026-11-08, SHA256 0FF26CD42F175A5711C69B6D3087A9DCD3BB93367EDA16809C75A11CE6C3869D. Wybrano drogi przecinające pole, punkty wewnątrz. na_osi wskazuje wspólny node. Filtr dotyczy nazwanych wayów, relacje nie stanowią pełnego zbioru ograniczeń miasta.
* GUGiK, Państwowy Zasób Geodezyjny i Kartograficzny, ortofotomapa Geoportal WMS HighResolution, pobrano 2026-12-12, adresy w ortho.csv. Tylko dokumentacja referencyjna.
* UM Białystok, Drogi_osie, 2026-12-12. Lokalny manifest obejmuje rejon C, dlatego ponowiono zapytanie dla większej koperty. [Zapytanie UM](https://services6.arcgis.com/jN5LJsqeW33UjdlH/arcgis/rest/services/Drogi_osie/FeatureServer/0/query?where=1%3D1&geometry=23.140%2C53.129%2C23.180%2C53.151&geometryType=esriGeometryEnvelope&inSR=4326&outSR=4326&outFields=%2A&f=geojson). 267 obiektów w odpowiedzi. Warunki ponownego użycia nieokreślone według lokalnego manifestu, bez kopiowania geometrii do gry. W miasto.csv odległość każdego wierzchołka osi OSM w polu do najbliższej linii UM o odpowiadającej nazwie, z powtórzeniami końców i górną medianą. ESTIMATED — różnice do 67,3 m na Bitwy i 62,3 m na Tysiąclecia wymagają kontroli końców i dróg serwisowych. Pojedyncza oś UM nie rozróżnia obu jezdni. Nie przesuwać automatycznie geometrii.
