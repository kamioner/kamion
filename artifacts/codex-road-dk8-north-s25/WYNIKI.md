# DK8 od Wasilkowa przez Korycin do Augustowa

## Dla właściciela

Od zachodniego wyjazdu z kafla `dk8-korycin-01` do zjazdu na DK16 na węźle **Augustów Borki** jest **76,21 km** po osi dróg z lokalnego OSM. Korycin wypada dopiero przy **km 25,83**. Rozszerzenie dałoby ciągłą trasę asfaltową przez lasy i wsie, dalej przez obwodnice Suchowoli i Sztabina, nad Biebrzą i przez Białobrzegi. W układzie obecnej siatki wymaga **44 nowych komórek 2,048 × 2,048 km**.

**Atrakcyjność jazdy ciężarówką: 4/5.** Wjazd do Korycina i zmiany przekroju drogi dają zadania kierowcy. Sześć rond na badanym torze, estakada w dolinie Biebrzy i trzy bliskie przeprawy przy Kanale Augustowskim wyróżniają trasę. Długie odcinki z oznaczeniem 90 km/h i obwodnice odsunięte od centrów miejscowości ograniczają liczbę sytuacji wymagających manewrowania.

**Pierwszy etap.** Dwie komórki do km 3,60 pozwolą sprawdzić ostry szew za Wasilkowem i wykorzystać część arkuszy już na dysku. Po przejeździe zestawem sensownym etapem użytkowym będzie Korycin z DW671, czyli 17 komórek od obecnej końcówki. Pełne 44 komórki to orientacyjnie **4 godz. 37 min pracy szeregowej** na gotowych danych, według mediany porównywalnych kafli. Większość trasy wymaga dostarczenia danych wysokościowych i ortofoto.

[Mapa PNG](mapa-dk8.png) · [Pomiar OSM, kilometraż, komórki i pokrycie](pomiar.json)

## Przebieg i parametry drogi

Kilometraż biegnie od szwu, w kierunku Augustowa. Przy miejscowościach podano rzut punktu `place` na oś, więc kilometraż określa położenie względem trasy. Czasy i odległości poniżej odnoszą się do wariantu zakończonego na węźle Borki, przy pierwszym wspólnym węźle z DK16, OSM `node/1827948499`.

| Km od szwu | Miejscowości i przebieg |
|---|---|
| 0,00–14,28 | Katrynka 0,30, Rybniki 4,10, rejon Krzemianki 5,95, Przewalanka 11,18, Krasne Stare 13,13, dolina Brzozówki 14,28 |
| 14,28–27,10 | Stok 17,66, Popiołówka 19,57, Korycin 25,83, wspólny fragment DK8/DW671, rozjazd na Sokółkę przy Mielnikach i Kumiałce |
| 27,10–44,72 | Zagórze 29,83, Skindzierz 32,52, Chodorówka Nowa 36,22, obwodnica Suchowoli, zjazd do miasta w ul. 3 Maja na 40,99 i DW670 na 43,28. Punkt centrum Suchowoli wypada na 41,20 i leży 1,10 km od osi |
| 44,72–55,68 | Grymiaczki 45,23, Ostrówek 46,97, okolice Horodnianki 49,68, Biebrza 52,29, obwodnica Sztabina. Punkt centrum Sztabina wypada na 53,23 i leży 470 m od osi |
| 55,68–76,21 | Kamień 57,43, Podcisówek 59,90, Cisów 61,55, Kolnica 66,90, Osowy Grąd 70,60, Białobrzegi 73,27, ul. Białostocka i węzeł Augustów Borki |

- **Kategoria i klasa OSM.** 75,961 km `highway=trunk` oraz 0,249 km `trunk_link` na zjeździe końcowym. `highway:category:pl=1` na przeważającej części, `1;2` na wspólnym przebiegu DK8/DW671. Jawny tag klasy technicznej `highway:class:pl=GP` pokrywa 19,835 km. Klasa techniczna na pozostałej długości jest `UNVERIFIED`.
- **Nawierzchnia.** `surface=asphalt` na 76,210 km. Liczba pasów według `lanes`: 56,259 km ma 2 pasy, 2,235 km ma 1, 0,429 km ma 3, a dla 17,288 km brakuje tagu. Suma zaokrągleń może odbiegać o 1 m. `oneway=yes` obejmuje 2,627 km, głównie odnogi przy skrzyżowaniach i rondach. `lanes` dotyczy konkretnego way, także na rozdzielonych jezdniach. Odcinki 3-pasowe występują m.in. w Korycinie, przy Kolnicy i przed Kanałem Augustowskim.
- **Prędkość z `maxspeed`.** 90 km/h na 67,997 km, 70 na 1,828 km, 60 na 3,032 km, 50 na 2,832 km, 30 na 0,204 km. Odcinki bez tagu mają łącznie 0,317 km. Przykłady: 70 przy Katrynce i Rybnikach, 60 koło Przewalanki przy 10,595–10,999, 30 na moście i dojazdach koło Popiołówki przy 19,696–19,901, 50 w Korycinie przy 25,020–26,093, 50 przy przeprawach w Białobrzegach przy 72,682–73,508. Dwa way przed Białobrzegami mają też `maxspeed:forward=90` i `maxspeed:backward=60`, według kierunku zapisu way. To inwentaryzacja oznaczeń w migawce OSM. Limity dla ciężarówek i aktualne oznakowanie pozostają `UNVERIFIED`.

## Skrzyżowania, mosty, tunele i obiekty

| Km | Obiekt | Dowód OSM |
|---|---|---|
| 5,68–5,95 | Kładki Krzemianka i ciek pod DK8 | `node/12951633566` z `tourism=information`; `way/612026513` z `waterway=stream`, `tunnel=culvert` |
| 14,28 i 19,80 | Most nad Brzozówką i most koło Popiołówki | `way/269734472` i `way/1134603972`, `bridge=yes`, `layer=1`; przy drugim odcinku `maxspeed=30` |
| 25,48–27,10 | Korycin, przejścia pod jezdnią i DW671 | Przejścia `251128056` i `251145514` z `tunnel=yes`. Browarna `250616272` przy km 25,984 i odnogi DW671 `250634870` / `250634875` przy km 27,09–27,10. Most nad Kumiałką `319031289` z `bridge=yes` przy km 26,89 |
| 29,24, 34,31, 40,97, 43,25 | Cztery ronda na obwodnicy Suchowoli. Dojazd 3 Maja na trzecim, DW670 na czwartym | `junction=roundabout` na `1387351287`, `1442015626`, `1442034084`, `614503155`. DW670 `1212036786` / `1212036787` |
| 32,47, 37,28, 40,52, 41,60 | Drogi lokalne i ciąg pieszo-rowerowy nad DK8 na obwodnicy Suchowoli | Way `1442022044`, `1442034046`, `1366079926` (Kupiecka), `1506884933` (ciąg), `1384179540`, wszystkie z `bridge=yes`, `layer=1`. Na `1442022044` tag `maxweight=10` dotyczy drogi górą |
| 42,42 i 43,64–43,70 | Olszanka i odcinek DK8 w tunelu wg OSM | `waterway=stream` na `189263826`, most DK8 `1384179536`; tunel DK8 `1446534149` z `tunnel=yes`, `layer=-1` |
| 51,89, 52,21–52,88, 53,53, 55,51 | Ronda obwodnicy Sztabina, estakada i wiadukt drogi lokalnej | Ronda `1212988330` i `1212984947`. Estakada `1211334550` ma 666,7 m po osi OSM i przechodzi nad Biebrzą (`189110497`, km 52,288) oraz rowem. Droga i ciąg pieszo-rowerowy górą `1212989393` / `1446482143` mają `bridge=viaduct` |
| 55,88–55,92, 56,62, 61,91 | Skrzyżowania w różnych poziomach | DK8 `1446963175` z `tunnel=yes`, `layer=-1`; droga lokalna `676088775` pod DK8 i `223595138` nad DK8 |
| 73,04–73,24 | Trzy osobne przeprawy w Białobrzegach | `539915330`, `539915331`, `178988706` z `bridge=yes`, `layer=1`; przecinają kanał boczny, Sajownicę i Kanał Augustowski. W pobliżu są węzły `waterway=weir` oraz `lock_gate` |
| 75,96–76,21 | Węzeł Augustów Borki, łącznica i rondo DK16 | `node/2247056710` z `highway=motorway_junction`, `unsigned_name=Augustów Borki`; łącznica `215302426`; rondo `306213673` / `995322515` z `roundabout=dogbone`. Pierwszy z way ronda ma `maxheight=3.5`. Do sprawdzenia przed wyznaczeniem trasy zestawu przez węzeł |

Inwentaryzacja osi dała **21 way z `bridge=yes` (1,287 km razem)**, **2 way DK8 z `tunnel=yes`** i **6 rond przejechanych torem**, plus rondo DK16 na końcu. To liczba tagowanych odcinków, nie liczba odrębnych konstrukcji. Na osi ani w geometrycznych przecięciach z zebranymi liniami nie znaleziono `railway=level_crossing`, `railway=crossing` ani toru kolejowego. Odnotowane w OSM warianty przyszłych dróg, w tym obwodnica Korycina `424142811`, mają `highway=proposed` i pozostają poza przebiegiem.

## Styk i plan komórek

- Wyjazd DK8 z istniejącego `dk8-korycin-01` leży na zachodnim brzegu w **E 776 971,000, N 604 291,586 m (EPSG:2180)**, `way/808947563`, `trunk`, `lanes=2`, asfalt, 70 km/h. Proponowana pierwsza komórka **(−1,4)** siatki ADR 0203 ma bbox **[774923, 603391, 776971, 605439]**. Odcinek wspólnej krawędzi ma 2048 m. Z `dk8-wasilkow-03` wypada wyłącznie kontakt narożnikiem. Żaden z pozostałych istniejących `region.yaml` nie pokrywa tych komórek powierzchniowo.
- Oś na styku tworzy **67,85° względem normalnej do szwu**. To blisko progu ADR 0319, przy którym generator rezygnuje ze skośnego cięcia. W przyszłym buildzie sprawdzić parowanie way, wysokości i szerokość jezdni, obie linie krawędziowe, pobocze, kolizję i ślad zestawu podczas jazdy w obu kierunkach. Porównać przejście zwężenia na danych z obu kafli zgodnie z ADR 0224, 0275 i 0319. Pomiar dotyczy osi z PBF. Położenie renderowanej jezdni i zgodność wysokości szwu są `UNVERIFIED`.
- **44 unikalne komórki, 45 odcinków po cięciu siatką.** W rejonie km 58,58–58,94 tor wchodzi na krótko do sąsiedniej komórki i wraca. Utrzymać jedną własność komórki w streamingu, a obie krawędzie przetestować. Najkrótszy fragment po cięciu mierzy ok. 18 m. W JSON współrzędna `j` jest względna wobec kafla startowego, więc do `j` z JSON należy dodać 4, aby uzyskać indeks z ADR 0203. Liczba 44 obejmuje komórki przecinane osią. Dodatkowy teren dla widoku z estakady, zaplecza węzłów i połączeń bocznych jest `UNVERIFIED`.
- DW671 w Korycinie daje włączenie przyszłej trasy poprzecznej. Istniejący `dw671-jasionowka-01` nie styka się z proponowaną siatką DK8. Łącznik wymaga osobnego rozpoznania.

## Dane lokalne i lista uzupełnień

| Warstwa | Stan lokalny | Do pobrania na etapie realizacji |
|---|---|---|
| OSM | `Data/raw/osm/podlaskie-261108.osm.pbf` zapewnia ciągłą geometrię 76,21 km, punkty miejscowości i przecięcia warstw. Są luki w `lanes` i `maxspeed` | Do odtworzenia pomiaru wystarcza lokalna migawka. Nowszy wyciąg dopiero po decyzji o aktualizacji, zwłaszcza dla budów i oznakowania |
| BDOT10k | W `Data/raw/gugik` są paczki `2002_GPKG.zip` i `2008_GPKG.zip`, odpowiednio 70 i 66 wpisów archiwum. To powiaty na pierwszych 14,274 km osi. Pakiety 2061 są poza przebiegiem | Paczki powiatowe **2011 sokólski** i **2001 augustowski**. Przed ingestem potwierdzić pokrycie całych bboxów oraz warstwy zwłaszcza dróg, budynków, wody i pokrycia terenu |
| NMT | Zasięgi arkuszy 2025 z katalogów `dk8-korycin-01` i `dk8-wasilkow-03` pokrywają 2,158 km osi. Pokrycie powierzchni pierwszych dwóch komórek wynosi 90,72% i 42,10% | Arkusze NMT ze spójnym rocznikiem i układem wysokościowym PL-EVRF2007-NH. Domknąć obie komórki pilota, potem zapewnić ciągłe pokrycie pozostałych. Około 74,05 km osi bez lokalnego pokrycia |
| NMPT | Żaden lokalny `dsm_1m.npz` nie pokrywa komórek ani osi nowej trasy | NMPT 1 m na etapowane bboxy, w pierwszej kolejności las i otoczenie obiektów inżynieryjnych |
| Budynki LoD2 | `2002_lod2_gml.zip` i `2008_lod2_gml.zip` z rocznika 2017 mają 734 i 353 wpisy (także katalogi). Jest też LoD1 2024 dla obu powiatów. Obecność archiwum potwierdzona, kompletność i aktualność brył w korytarzu `UNVERIFIED` | LoD2 2011 i 2001 w dostępnych wydaniach. LoD1 lub obrysy BDOT jako dane uzupełniające dla luk po sprawdzeniu katalogów |
| Ortofoto | Zasięgi arkuszy RGB 2024 o deklarowanym 0,25 m pokrywają 2,159 km osi i 90,68% / 42,09% dwóch pierwszych komórek | Arkusze referencyjne RGB dla brakujących obszarów, w tym świeże ujęcia obwodnic i węzła Borki do weryfikacji pochodzenia i przekroju dróg. Około 74,05 km osi bez lokalnego pokrycia |

Granice na osi zweryfikowano na relacjach OSM `admin_level=6`. Kolejność kodów `teryt:terc` to **2002** do km **11,557**, **2008** do km **14,274**, **2011** do km **52,276** i **2001** do końca. Granica 2011/2001 przebiega na estakadzie w rejonie Biebrzy. Zakres powiatów dla pełnych bboxów trzeba potwierdzić przed ingestem. Pokrycie rastrów to suma georeferencjonowanych obrysów, bez próbkowania masek NoData.

## Czas fali, budżet i ryzyka

Próbka to 17 wierszy `queue-full.csv` z fali 18, obejmujących `dk65-monki-01…07`, `dw671-tykocin-01…09` i `dk8-korycin-01`. `total_s` wynosi od 227 do 630 s na kafel, mediana **378 s**. Sam `dk8-korycin-01` ma **422 s** `build_s` i **536 s** `total_s`. Wiersze kolejki pochodzą z wcześniejszych fal wskazanych w `source_wave`.

| Etap | Komórki od szwu | Szacunek szeregowy `WORKING_VALUE` na gotowych danych |
|---|---:|---:|
| Pierwsze dwa kafle, do km 3,60 | 2 | 12 min 36 s według mediany, rozrzut analogów ok. 8–21 min |
| Do wylotu DW671 za Korycinem, km 27,10 | 17 | 1 godz. 47 min, ok. 1 godz. 04 min – 2 godz. 59 min |
| Do ronda DK16, km 76,21 | 44 | 4 godz. 37 min, ok. 2 godz. 46 min – 7 godz. 42 min |

Wzór to liczba komórek × mediana lub skrajny czas `total_s` próbki. Rozrzut nie jest przedziałem ufności. Szacunek obejmuje koszt czynności reprezentowanych w kolejce. Pozyskanie danych, projektowanie obiektów, poprawki, kontrola szwów i visual-QA wymagają osobnego czasu. Nierówny koszt komórek z estakadą i węzłem może wyjść poza rozrzut analogów.

**Budżet.** Aktualny limit testu `test_budget_0221.py` to **2 000 000 szacowanych trójkątów High w najbardziej obciążonej kamerze referencyjnego kafla C**, a historyczny pomiar ADR 0315 dla `dk8-korycin-01` to **148,7 MB High / 61,2 MB Low**. Używać limitu jako punktu kontrolnego dla nowych kamer i sprawdzić okna streamingu na Biebrzy, w Białobrzegach i przy Augustowie. Trójkąty, draw calle, pamięć i FPS nowych komórek są `UNVERIFIED`. Z odległości ani liczby budynków nie da się ich wyliczyć.

| Ryzyko | Sprawdzenie przy realizacji |
|---|---|
| Zabudowa Korycina i Białobrzegów | OSM daje odpowiednio 57 obrysów budynków w km 25–26 oraz 40 i 38 w km 72–73 i 73–74 w pasie 100 m po obu stronach osi. Są to ways z `building`, bez osobnego liczenia relacji. Sprawdzić sylwety przy drodze, odsłonięte zaplecze i koszt kamer |
| Estakada, woda i mokradła Biebrzy | Rozdzielić nawierzchnię i konstrukcję od terenu, sprawdzić podpory i prześwity. Estakada na osi leży w jednej komórce siatki, a przecina granicę dwóch paczek powiatowych |
| Wiadukty na obwodnicach, tunelowe tagi i węzeł końcowy | Sprawdzić, co znajduje się górą, oraz prześwity i ograniczenia dla naczepy. Tag 3,5 m na DK16 wymaga weryfikacji przed dopuszczeniem przejazdu przez rondo. Na nowym torze brak wykrytych przejazdów kolejowych, więc priorytetem są obiekty drogowe |
| Krótkie przecięcia siatki i styki | Sprawdzić, czy streamer aktywuje komórki przed wjazdem. Skontrolować obie krawędzie w rejonie km 58,6, przycięcie drogowych elementów bocznych i ciągłość widoku |

## Dowody i zakres wykonania

Pomiar zorientowano w kierunku Augustowa po połączeniach węzłów OSM, z uwzględnieniem `oneway`. Użyto dróg z tokenem `8` w `ref` i dopuszczono łącznice `trunk_link` oraz przejezdne ronda wyższych klas. Budowy i drogi projektowane wyłączono. Łączna długość jest 2D w EPSG:2180. Aby odtworzyć wynik, uruchomić kolejno `analiza.py` i `mapa.py` przez `wgpy.cmd -B` z katalogu worktree. Drugi skrypt sprawdza geometrię granic powiatów po ID i rysuje końcową wersję mapy. Mapa 800 × 960 została obejrzana po korekcie strzałki północy, legendy i etykiety mety. Podkład stanowi tylko geometria z lokalnego OSM. © OpenStreetMap contributors, ODbL 1.0.

Stan przed → po: **0 → 0 wygenerowanych regionów** i **0 → 44 rozpoznane komórki**. Zmiany w gałęzi obejmują `STATUS.md` oraz raport, mapę, skrypty, dane pomiaru i log testów w katalogu zadania. Pobieranie danych, budowa świata, import i porównanie renderów High clear/overcast pozostają do etapu produkcyjnego zgodnie z zakresem researchu. **Testy GIS: 61 zaliczonych, 1 niezaliczony.** Trzy pozostałe zestawy przeszły w całości. W `test_hero_bridge.py::test_asset_matches_spec` hash specyfikacji wiaduktu Bieżeństwa różni się od hasha w metadanych. To samo porównanie na plikach z commita bazowego `ee4fb1023` daje identyczną rozbieżność. [Log pytest](gis-tests.txt) · [Porównanie na bazie](gis-baseline.txt)

**Następny krok dla lidera.** Zatwierdzić pilotaż dwóch komórek `(−1,4)` i `(−1,5)` oraz zlecić uzupełnienie ich pokrycia GUGiK. Sprawdzić mapę przed wyborem punktu końcowego etapu w Korycinie.
