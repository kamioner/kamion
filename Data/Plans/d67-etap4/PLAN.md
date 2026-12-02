# Etap 4 · DW676 z Wygody do Supraśla

Decyzja właściciela z 30.11.2026. Plan obejmuje 8 kolejnych komórek siatki ADR 0203 (2048 m, EPSG:2180). Od szwu na północy Wygody do zjazdu z mostu na Supraśli lokalny pomiar daje 11 159 m nowej jazdy. Źródłem końca i osi jest wariant `676_suprasl` z `artifacts/codex-road-dw-local-s25/korytarze-pomiar.json`, OSM 08.11.2026, © OpenStreetMap contributors, ODbL 1.0. Wcześniejsza synteza kończy przejazd przy wjeździe do Supraśla (10,46 km). Pas krajobrazowy ±300 m obejmowałby 11 komórek.

## Kolejka i szwy

[queue.csv](queue.csv) prowadzi od Wygody przez Jaroszówkę i Ogrodniczki do Supraśla. [szwy.csv](szwy.csv) jako pierwszy punkt podaje przecięcie osi wyjazdowej z granicą, interpolowane z polilinii zaokrąglonej do 0,1 m. Na szwach Wygoda→01, 01→02 i 02→03 po ` / ` podano przecięcie osi jezdni powrotnej (OSM ways 249686131, 249686131 i 674080046, interpolacja w EPSG:2180 z lokalnego PBF). Na zachodzie kafel 01 styka się również z `dk8-wasilkow-01` na x=779019, y=597247…599295. DW676 nie przecina tej krawędzi. Porównanie bboxów z definicjami etapów 1–3 (etap 2 przy 9c51e480b, etap 3 przy c8062c387) nie wykazało dodatkowych wspólnych boków. Powtórzyć kontrolę po integracji równoległych gałęzi.

Kafle 01 i 06 przecinają oś tylko przy narożnikach i mają `no_standalone_start` zgodnie z konwencją ADR 0231. Przejazd odbierać z załadowanymi oboma sąsiadami. Spawn zestawu umieścić na dłuższym dojeździe po sprawdzeniu odstępu od zapór. Przed wpisem do route_links sprawdzić kierunek pasa, graf obu jezdni, rzędne, zapory przy odłączaniu sąsiada i zakazy skrętu. Droga wykorzystuje też ways 815069899 i 307726269 bez ref. Ostatni punkt (789548,7 E, 603273,3 N) leży za mostem wewnątrz kafla 08.

Pomiar szwów offline z PBF 08.11.2026 i grafu kotwicy:

- Wygoda–01, N 597247. Audyt dopasował 18 z 18 przecięć. Utrzymać oba wpisy Czerwonego Kapturka w319619514 z ADR 0319 (skośne cięcie przy E 780345,81). Wygoda ma też uzgodniony profil wewnętrznych krawędzi Wysockiego przy E 779902,14 i 779920,06 (WORKING_VALUE). Po wygenerowaniu grafu i kontekstu 01 ponownie wygenerować geometrię obu stron. W High clear i overcast obejrzeć te trzy miejsca oraz krótkie ramiona Obłoków, Rycerskiej, Rumcajsa i drugiego przecięcia Czerwonego Kapturka. Na Raginisa przejechać każdą jezdnią z obiema scenami oraz sprawdzić zapory po odłączeniu sąsiada.
- 01–02. Oś ronda Janusza Kochana jest co najmniej 13,337 m od szwu E 781067, a wstęgi jezdni z poboczem i kolizja w pomiarze offline pozostają 10,363 m od szwu. Odbierać rondo z kierunku Wygody w kadrze kierowcy i z góry, z obiema jezdniami załadowanymi. Oś w1225165150 w rejonie N 597363 pozostaje 0,143 m od szwu po stronie 02. Audyt zgłasza UWAGA, bo wyrównany koniec łańcucha wchodzi w tolerancję szwu. Obejrzeć krawędź tej drogi bocznej w kadrze z góry.
- 05–06–07. Odbierać trzy kafle wspólnie z kabiny i nad narożnikiem E 787211 N 601343. Pomiar planarny wskazał ciągły przekrój jezdni i kolizji na obu szwach oraz brak wejścia siatki w czwartą komórkę. Sprawdzić jeszcze rów, rzędne, oznakowanie i ślad zestawu.

## Dane do pozyskania

[Arkusze 1:5000](arkusze.csv) obejmują rdzeń i margines 32 m (WORKING_VALUE). Lokalnie dostępne są wszystkie 18 godeł każdego produktu. Ze skorowidza GUGiK pobrano 14 arkuszy NMT 1 m PL-EVRF2007-NH z 2025 r. i 14 arkuszy ortofoto RGB 0,25 m z 2024 r. Zasięgi rastrów pokrywają 100% bbox każdego z ośmiu kafli. Wybrać zgodne roczniki po obu stronach szwu. [Pokrycie](pokrycie.csv) mierzy zasięg plików, a maski NoData wymagają kontroli. Wszystkie potrzebne paczki BDOT10k, LoD1 2024 i LoD2 2017 dla rdzeni i dalszego otoczenia (2002, 2061) są lokalnie. [Inwentarz paczek](paczki-powiatowe.csv)

## Zlecenia i odbiór

Zaproponowane punkty pochodzą z pola poi w `artifacts/codex-road-synthesis-s25/pomiary.json`. Załadunek palet przy magazynach OSM 1470061759 / 1470061760 w kaflu 02 (781354 E, 597575 N / 781334 E, 597577 N). Rozładunek dostawy zaopatrzeniowej na zapleczu punktu paliwowego przystosowanego do HGV przy wjeździe do Supraśla, way 658427542, kafel 07 (789099 E, 602484 N). Punkty wskazują obiekty. Położenie bram, zgoda na dojazd, dostęp do zaplecza i miejsce zawracania zestawu są UNVERIFIED. Przed aktywacją oferty sprawdzić obie relacje wjazdu i drogę powrotną z konkretną wysokością i masą zestawu. Most pozostaje celem przejazdu kontrolnego.

Po uzupełnieniu danych i zakończeniu pomiarów #11 lider zajmuje slot heavy, generuje kafle kolejno, eksportuje trasę i importuje Win64. Odbiór High clear i overcast przed/po z tej samej kamery kierowcy: obie jezdnie na Wygodzie, rondo turbinowe 513377576, wiadukt nad Pilnicą 542977574 (621 m według pomiaru), wjazd na plac i most 61216958. Obejrzeć PNG, sprawdzić podpory i brzegi rzeki, przejechać szwy w obie strony i zmierzyć budżet. Po odbiorze scen podłączyć katalog i użyć `-RegionsFile Data/build_regions.d67-etap4.json`. Czas generacji z analogów we wcześniejszym raporcie to 0,8–1,6 h (WORKING_VALUE).

## Ograniczenia HGV

Przegląd lokalnego `podlaskie-261108.osm.pbf` objął węzły i drogi `highway` w odległości do 300 m od osi pilota, łącznie z drogami bocznymi. Szukano kluczy maxweight, maxheight i hgv oraz ich wariantów kierunkowych i warunkowych. [Wynik dla obiektów OSM](hgv.csv) zawiera jeden wpis: węzeł 3039326453 ma hgv=no, 45,1 m od osi. Wykluczyć przejazd zestawu przez ten węzeł przy doborze dojazdu i objazdu. W badanym pasie nie znaleziono wartości maxweight ani maxheight na sprawdzonych obiektach. Dopuszczalna masa i wysokość pozostają UNVERIFIED. Przed uruchomieniem zlecenia sprawdzić relacje ograniczeń skrętu, znaki na obu dojazdach i dostęp do bram.

## Warunek integracji OSM

Wschodnia granica ekstrakcji w `tools/worldgen/osm_extract.py` wynosi 23,37°E i obejmuje wszystkie osiem kafli. Osobno przygotować łącznik w obrębie Wygody. Jej dotychczasowe route_endpoints obsługują kierunek C–Bojary, a nowy przejazd zaczyna się na północnym szwie.
