# Dojlidy Górne | referencje do przejazdu

**Wylot południowy jest ciągły geometrycznie. Przejazd zestawu pozostaje UNVERIFIED.** Najpierw sprawdzić W → S. SOURCED [PBF, O01–02, O24–32] Mickiewicza 977514049 → krótki 553340156 → bezimienny 47999634 → Białostocka 256316807. Wspólne końce dwóch ostatnich odcinków mają E/N 781694,24 / 587079,30. Zachować łuk do południowej krawędzi. Nie nadawać całemu ciągowi nazwy Białostocka. Z północy dojechać Dojlidami Górnymi do O08 i skręcić na zachód w Brzoskwiniową do O02. Jazda prosto na O08 prowadzi do Halickiej.

## Materiał i granice rozpoznania

- SOURCED [karta, tools/worldgen/regions.py] EPSG:2180 E/N [781067,587007]–[783115,589055]. Data kwerendy 2026-12-12. [Manifest](manifest.csv) podaje środki 32 okien WMS po 128 m, 768 px, północ u góry. To wycinki ortofotomapy, miejscami zachodzące na siebie i poza szew, bez daty nalotu. Sumy dotyczą odpowiedzi JPEG sprzed pomniejszenia. Plansze kadry-1…4 odczytywać wierszami po cztery. Źródło plansz GUGiK, Geoportal ORTO HighResolution, dane otwarte art. 40a Pgik.
- C01 to jedyne potwierdzone zdjęcie uliczne w tym zestawie. [Krzysztof Kundzicz, 2010](https://commons.wikimedia.org/?curid=10603371), [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), tylko referencja. Panoramax w bbox oraz KartaView w sprawdzonych okolicach zachodu, środka i wschodu bez trafień. Pozostałe zlokalizowane wyniki Commons/Openverse poza granicami. Nie osiągnięto 30 zdjęć ulicznych.
- [PBF](osm.csv) © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, osobny wyciąg z Data/raw/osm/podlaskie-261108.osm.pbf. 388 rekordów highway lub barrier, wybrane tagi, końce po przycięciu w kolejności way, bez relacji. Nie łączyć końców prostą jako geometrii. Węzły crossing 36, bus_stop 26, give_way 13, stop 3. Są to obiekty OSM, nie liczba fizycznych znaków.
- [UM Białystok, Drogi_osie](https://services6.arcgis.com/jN5LJsqeW33UjdlH/arcgis/rest/services/Drogi_osie/FeatureServer/0) lokalny wyciąg 41 obiektów poza kaflem. Zapytanie query, geometryType=esriGeometryEnvelope, geometry=bbox powyżej, inSR=outSR=2180, esriSpatialRelIntersects zwróciło 107 obiektów. OID 130589 kończy zasięg Mickiewicza przy 781117/588235, blisko początku 47999634. OID 131304 potwierdza wschodni fragment Brzoskwiniowej do 782820/588473. Brak podstaw do rozszerzania nazw na sąsiednie odcinki. Licencja miejska nieokreślona, tylko porównanie.

## Układ i różnice do uwzględnienia

SOURCED [PBF] wartości prędkości w km/h są tagami. ESTIMATED [O01–32] na głównych osiach modelować jedną jezdnię 1+1. Na oglądanych wlotach nie rozpoznano osobnych pasów skrętu, ronda ani sygnalizacji. Brak turn:lanes i węzłów traffic_signals. Nie rozstrzyga to organizacji poza kadrami.

| Odcinek | OSM i kontrola na zdjęciach |
|---|---|
| Mickiewicza | 977514049 ma 2 pasy, 70 i lit=yes. 553340156 ma 2, 50 i oneway=no. O02 pokazuje ciągłą nawierzchnię mimo krótkiego podziału way. Nie generować wyspy w miejscu podziału. |
| Brzoskwiniowa | 41526812 ma 2 pasy i 50. 614216216 i 1017091076 bez liczby pasów. O05–12 pokazują kontynuację linii osiowej mimo przejścia tertiary → residential. O13 łuk, nie rondo. O07 STOP 9098055453 na bocznym wlocie. |
| Dojlidy Górne | 349660706 → 335052158 bez lanes i surface. O08, O14–20 pokazują utwardzoną jezdnię. Na O08 zebry N, E, S, napis STOP na E. OSM stop 4566751625 backward i 4566751626 forward po przeciwnych stronach osi N–S. Zachodni napis nieczytelny, sprawdzić w terenie. |
| Olmoncka | 208415200 asfalt 30. O23–24 wlot z zachodu oraz oddzielny dojazd do hali. Nie poszerzać do przekroju trasy głównej bez pomiaru. |
| 47999634 i Białostocka | Asfalt 50 bez lanes. O25–32 widoczna oś, pas zieleni i czerwone przecięcia bocznych ciągów. O28 pokazuje osobny ciemny dojazd na północ od 759006726 bez odpowiadającego service w wyciągu. Nie łączyć go z utwardzonym placem przez szpaler. |
| Halicka i Wiejska | O20–22. Pętla na O22 to 538815013 → 553271184, jednokierunkowa od SE ku NW, access=no, bus=yes. Nie prowadzić tam ciężarówki. Na E zachować Wiejską 461131659 przy N 587045, sprawdzić krótki 538815014 oraz residential 208233682, 197348494, 210287381 przy N 587916, 588231, 588736. |

SOURCED [PBF] pozostałe oneway=yes to alejki parkingowe 548913543 na północ i 847730867 na wschód. Brak bus_bay w wyciągu. O03, O16, O18, O30 nie dają pewnego obrysu zatok. Nie tworzyć zatoki automatycznie z bus_stop. B-20 traktować jako kandydatury z highway=stop. B-16, B-18, skrajnia, dopuszczalny tonaż, zakazy relacyjne i aktualne tarcze UNVERIFIED. Brak maxheight, maxweight i hgv w sprawdzonych węzłach i drogach nie potwierdza legalności.

## Otoczenie i dostawy

SOURCED [C01, O01–04] Na zachodzie zwarty las, trawiaste obrzeże, jasna kostka obok asfaltowej ścieżki z białą linią, łukowe wysięgniki i ażurowy słup betonowy. C01 pokazuje stan historyczny. [O05–09, O14–18] Przeplatać dachy kopertowe rude i grafitowe z drobnymi budynkami w głębi ogrodów. Zwarty szereg ograniczyć do O07. Płaskie dachy z parkingami przy O05 i O08 są punktami orientacyjnymi. [O10–13, O27–32] Zachować otwarte pola, szpaler O28 i przerwy w zabudowie. UNVERIFIED gatunki, kondygnacje, kolory ścian, funkcje obiektów, ławki i wiaty. Nie wyprowadzać barwy elewacji z dachu.

| Fikcyjny cel ESTIMATED | Wjazd E/N SOURCED [PBF] | Decyzja |
|---|---|---|
| Skład Ogrodowy | 781416/587643 na E, 759006726, O28 | Pierwszy do pomiaru. Plac ze składowanymi elementami i autami. access=destination, przecięcie drogi rowerowej, bez tranzytu. |
| Serwis Polny | 781261/587952 i 781277/587919 na W, 1536459523/24, O26 | Parking przy budynku. Sprawdzić zajętość i możliwość wyjazdu przodem przed wyznaczeniem kierunku obiegu. |
| Hala Zachodnia | 781152/588037 z Olmonckiej na S, 759006725 i 759006724, O23–24 | Oba private. Wyłączyć z publicznego routingu. |

UNVERIFIED dla wszystkich bram szerokość światła, promień skrętu i miejsce na nawrót. Nie zatwierdzać punktu dostawy przed sprawdzeniem obwiedni konkretnego zestawu i dostępu. Priorytet ma przejazd.

## Kamery kontrolne

E/N SOURCED [PBF, karta], azymut od północy siatki zgodnie z ruchem wskazówek ESTIMATED, w stopniach. Pozycje robocze na osiach, wysokość z NMT po stronie lidera.

| E | N | Azymut | Kontrola |
|---:|---:|---:|---|
|781854.48|589055|178|północ i rytm działek|
|781826.78|588444.56|184|STOP i przejścia O08|
|781495.15|588414.78|267|parking O05–06|
|781067|588332.80|153|las i wlot O02|
|781067|588000.10|66|Olmoncka|
|781416.08|587643.26|78|plac O28|
|781694.24|587079.30|167|wylot O32|
|781711.55|587007|347|szew w odwrotnym kierunku|
|783115|587045|312|Wiejska i pętla|
