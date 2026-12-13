# Krywlany – Olmonty | referencje do kafla 16

**Rekomendacja: przejazd N–E do odbioru, bez aktywnego zlecenia.** Wiosenna przechodzi w Ordynacką, dalej Nadrzeczna prowadzi do ronda. Wylot na wschód nosi tę samą nazwę co lokalne ramię zachodnie. Szwy W i S należą do osobnego łuku. Nie łączyć ich na skróty z Wiosenną.

## Jak czytać pakiet

- SOURCED [O] © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Plik źródłowy Data/raw/osm/podlaskie-261108.osm.pbf. [osm.json](osm.json) zawiera 189 obiektów z wybranymi kluczami drogowymi, w tym bariery i przystanki. Klucz w oznacza way, n oznacza node. Wartość to tagi oraz kolejne pary E,N w EPSG:2180 zaokrąglone do 0,01 m. Zachowano całe geometrie przecinające prostokąt, także ich końce poza nim. Relacje odczytano osobno z PBF. To wyciąg referencyjny, topologii nie należy odtwarzać przez łączenie bliskich współrzędnych.
- SOURCED [A01–A36] Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl). ORTO RGB, aktualność 27.05.2024, 0,25 m/px. [Cztery arkusze, URL i SHA](../../Data/SourceManifests/wave-offline-orto-bialystok-krywlany-olmonty.json). Wycinki 128 × 128 m, 512 × 512 px, północ siatki u góry. Punkt oznacza środek, kadry szwów wychodzą poza bbox. Współrzędne PL-1992 wg manifestu, także dla arkusza b-3-3 bez rozpoznanego kodu EPSG w odczycie rastra. Niektóre kadry zachodzą na siebie.
- SOURCED [B] GUGiK BDOT10k, lokalne Data/raw/gugik/bdot10k-{2002,2061}/gpkg/*OT_BUBD_A.gpkg, filtr przestrzenny bbox [776971,587007,779019,589055], bez przycinania obrysów. Data pomiaru budynków UNVERIFIED. Dane GUGiK wg art. 40a ust. 2 pkt 1 Pgik, przed wykorzystaniem w grze LEGAL_REVIEW_REQUIRED.
- SOURCED [C] Krzysztof Kundzicz, [kapliczka](https://commons.wikimedia.org/?curid=10340653) i [droga](https://commons.wikimedia.org/?curid=10340654), Wikimedia Commons, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), miniatury 800 px. To dwie historyczne fotografie z 24.04.2010 z niemal identycznym geotagiem. Orientacja i dokładna pozycja obiektów UNVERIFIED. [Manifest](manifest.csv) opisuje wszystkie obejrzane obrazy. Wyłącznie referencje, bez wklejania do gry.
- Zapytania przestrzenne Mapillary, KartaView i Panoramax zwróciły puste listy. Miejski wyciąg drogi_osie.geojson ma południową granicę 53,149357°N, poza kaflem. Nie potwierdza stanu oznakowania. Brakuje aktualnego objazdu fotograficznego.

## Przekroje i manewry

SOURCED [O] W wyciągu brak lanes, turn:lanes, bus_bay i węzłów traffic_signals. ESTIMATED [A01–A28] roboczo po jednym pasie na kierunek na głównych prostych, jeden na obwiedni i każdym rozdzielonym ramieniu. Na lokalnej drodze zachodniej pojedyncza jezdnia bez pewnego podziału pasów. Brak czytelnych osobnych lewoskrętów i prawoskrętów. Sygnalizacja, dokładne linie i zatoki poza opisanymi poszerzeniami UNVERIFIED.

| Odcinek | SOURCED [O] | Interpretacja ortofoto i kontrola |
|---|---|---|
| Wiosenna 425374106 → 1387367261 | asfalt, lit=yes, 60 km/h, bicycle=no tylko na pierwszym | A01–06 las przylega do drogi, asymetryczne pobocza. A02 jasny zjazd wschodni bez potwierdzonego połączenia drogowego. Nie tworzyć węzła z samej przerwy w koronach. |
| Ordynacka 256760223 | koniec Wiosennej 778090,19 / 588595,92. Izabelin/Dworska 803 i 801 | A07–11 przejście od lasu do luźnych domów, boczny wlot przy łuku. A10 nie potwierdza dwóch pełnych zatok. |
| Nadrzeczna 538821233 | początek przy 778395,40 / 588129,41. Olmonty/Jaworowa 802 i 966 | A12–14 jasna ciągła jezdnia, boczne wloty i ogrodzenia. Na obu ulicach brak surface w O, rodzaj utwardzenia ESTIMATED. |
| Olmonty E 1390698138 | asfalt, Olmonty/Miła 967 i 974 | A16–18 gęsto rozmieszczone zjazdy. Oszczędzić miejsce na ciągi piesze. |
| Olmonty W 1519767164 → 347902060 | asfalt, na drugim osobny chodnik i droga rowerowa. Przejścia 13622377473 i 13622377474 i 13867652637 | A19–24 lokalna zabudowa, dalej pola. A23–24 roboty na miejscu późniejszego asfaltu, brak czytelnego pełnego przekroju i zebr z O. Zachować nowszy graf, unikać odtwarzania robót jako stałego materiału. |
| 210218198 W–S | asfalt, smoothness=excellent z 01.08.2025. Węzeł 9117847442 speed_camera ma 50, brak maxspeed całego way. Przystanek 811 | A25 przejście z azylem 3008786716. STOP forward 3008786715 na dojeździe 237874917 (20), nie na głównej. A27–28 zachodnie poszerzenie ESTIMATED zatoka, geometria końców UNVERIFIED. |

### Rondo przy 778663 / 587902

SOURCED [O, A15] Trzy ramiona, cztery fragmenty jednokierunkowej obwiedni 527365342 → 623133915 → 623133914 → 623133916 → 527365342. Widać okrągłą wyspę i malowane kliny. Rozdzielenie osi w O nie uzasadnia wysokich betonowych wysp na całej długości. Sześć węzłów crossing: NW 5214864899 i 5214864902, E 5214864909 i 13282596451, W 5214864905 i 13282596453. To pary na kierunkach, nie sześć pełnych zebr przez całą drogę.

| Ramię | Do ronda | Od ronda | Relacja zakazująca powrotu z wyjazdu na wjazd |
|---|---:|---:|---|
| NW | 538821232 | 208413721 | 19795535 no_left_turn przez 2203166251 |
| E | 538821237 | 538821236 | 19795534 no_left_turn przez 833297786 |
| W | 538821234 | 278260370 | 19795533 no_u_turn przez 2203166243 |

## Krajobraz i obiekty

SOURCED [A01–06, A33, A35–36] Na północnym odcinku Wiosennej korony po obu stronach, także w próbkach oddalonych od osi. Nie przedłużać otwartej płyty lotniska automatycznie na południe przez szew N. Ciągłość po północnej stronie szwu UNVERIFIED. A22–24 zachować otwarty widok na pole po południowej stronie drogi. A20 i A34 pokazują równe nasadzenia przy posesjach, w lesie zróżnicowana jasność i rozmiar koron. Gatunki UNVERIFIED.

SOURCED [B] Z 688 rekordów (2002, w 2061 zero) 413 ma dwie kondygnacje, 273 jedną, 2 trzy. Funkcje: 468 mieszkalnych, 217 w kategorii produkcyjnej, usługowej i gospodarczej dla rolnictwa, 2 transportu i łączności, 1 handlowo-usługowy. A07–21 i A31–32 pokazują ciemne dachy wielospadowe na nowych działkach, czerwienie i szarości w starszej zabudowie oraz długie jasne dachy zaplecza. Nie kopiować rytmu A19 na całą wieś. [C] Punktowo jasna okładzina i ciemne drewno, betonowe słupy z otworami, przewody nad ulicą, oprawa na wysięgniku, płoty sztachetowe i ceglane słupki. Przy kapliczce zielony daszek i metalowa furtka. Nie przenosić wyglądu z 2010 na dzisiejsze rondo.

## Zlecenia wyłącznie warunkowe

- **Fikcyjna „Stodoła nad Łąką”** [O, A20–21, B]. Od Olmont przy 778401,27 / 587868,00 na północny zachód w gruntową 208413692. Koniec 778354,36 / 588001,27. Budynek gospodarczy ok. 465 m² przy 778350 / 587971. ESTIMATED wąski wjazd między posesjami. Nie widać pewnej pętli. Prawo wjazdu, szerokość bramy i promień UNVERIFIED.
- **Fikcyjny „Skład pod Borem”** [A30, B]. Hala ok. 983 m² przy 777191 / 587887, wspólny plac na zachodzie. Sprawdzić dojazd od Międzyleśnej 208413716. Na zdjęciu kontrolnym detail0 ciąg utwardzony urywa się przed drogą wśród drzew. Brak potwierdzonego wjazdu z północy. Nie łączyć automatycznie z 282737505 na zachodzie.
- SOURCED [O] Nie prowadzić dostaw przez prywatny 766701756 z bramą 13282596448, leśny 1156142226 ze szlabanem 10751656607 ani blok 9689693005 (maxwidth=2). Bramy 12149444705 i 12149444718 mają odpowiednio wysokość/szerokość 2/3 m i 1/2 m. Droga gruntowa 214454245 ma maxweight=10 t. B-16 i B-18 jako fizyczne tarcze UNVERIFIED. Węzeł stop odpowiada funkcji B-20, wygląd tarczy UNVERIFIED. Nie przenosić ograniczeń bocznych na osie główne.

## Kamery kontrolne

E/N EPSG:2180 z karty i O. Azymuty ESTIMATED w stopniach od północy siatki zgodnie z ruchem wskazówek, punkt na osi do przesunięcia na właściwy pas po imporcie.

| E | N | ° | Cel |
|---:|---:|---:|---|
|777935.36|589055.00|161|Wiosenna w las|
|778090.19|588595.92|341|widok ku północnemu szwowi|
|778267.62|588254.71|134|Dworska i przystanki|
|778607.56|587954.99|126|rozdział przed rondem|
|778707.10|587901.41|82|wylot wschodni|
|779019.00|587946.30|262|powrót od szwu E|
|778401.27|587868.00|341|wjazd gospodarczy|
|776971.00|587312.41|138|azyl na łuku|
|777039.24|587007.00|357|zatoka od S|
