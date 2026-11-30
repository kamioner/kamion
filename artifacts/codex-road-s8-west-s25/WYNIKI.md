# S8 od Jeżewa do Zambrowa

## Wynik dla właściciela

Od zachodniej krawędzi planowanego `s8-12` do węzła Zambrów Wschód jest **32,43 km jazdy na zachód**. S8 mija pięć węzłów i cztery nazwane MOP-y. Przedłużenie to **22 pola po 2,048 × 2,048 km** w geometrii projektu. W tej gałęzi pliki `region.yaml` kończą się na `s8-05`. Od jego południowej krawędzi do przyjętego początku pomiaru jest jeszcze **12,08 km** i siedem zaplanowanych pól `s8-06…12`. Od aktualnego końca konfigurowanego świata cały zakres pomiaru to **44,51 km i 29 pól do przygotowania lub potwierdzenia**.

**Atrakcyjność 4/5 — ocena redakcyjna.** MOP-y dają powód do manewrowania zestawem. Węzły, doliny i przejazd nad linią kolejową urozmaicają jazdę, a zjazdy w kierunku Zambrowa i Wysokiego Mazowieckiego dają dwa różne cele. Na głównej jezdni większość czasu zajmie spokojna jazda po dwóch pasach. Jako pierwszy etap wybrałbym odcinek od szwu pod Jeżewem przez Kobylin i Sikory do obu MOP-ów Cibory, około 9 km od planowanego szwu. Na tym odcinku można sprawdzić szew, łącznice, rondo, wiadukty i obsługę postoju jednym przejazdem.

![S8 od Jeżewa do Zambrowa, mapa OSM z wariantami dojazdu do miast](mapa-s8-zachod.png)

## 1. Przebieg i parametry drogi

Kilometraż roboczy rośnie od zachodniej krawędzi `s8-12`, wzdłuż osi jezdni w kierunku Zambrowa. Dla obiektów obok drogi podano rzut na tę oś. Znaczniki `milestone` na węzłach OSM zapisano w danych pomiarowych osobno.

| Km roboczy | Miejsce lub odcinek |
|---|---|
| 0,00–2,33 | Jeżewo Nowe i Kolonia Nowe Jeżewo, okolice Kobylina-Pogorzałek i Kobylina-Cieszymów, następnie węzeł **Kobylin** (OSM `unsigned_ref=88`, rozgałęzienia 1,97 i 2,33) |
| 2,33–6,66 | Dolina Śliny, Kobylin-Kruszewo, Sikory-Piotrowięta i Sikory-Wojciechowięta, węzeł **Sikory** (87, km 5,87 i 6,66) |
| 6,66–14,87 | Stare Krzewo, Cibory-Kołaczki, Nowe i Stare Zambrzyce, Zambrzyce-Króle. MOP-y Cibory na km 8,70 i 8,87 |
| 14,87–20,40 | Węzeł **Mężenin** (86, km 14,87 i 15,43) z DW679, dalej okolice Mężenina, Rutek-Kossaków i Rutek-Nowin |
| 20,40–27,13 | Rutki-Tartak Nowy, Szlasy-Lipno, Kossaki Borowe, Wiśniówek-Wertyce, linia kolejowa 36 i węzeł **Kołaki** (85, km 26,19 i 27,13) |
| 27,13–32,43 | Gosie Małe-Kolonia, okolice Ćwikłów-Krajewa i Wiśniewa, węzeł **Zambrów Wschód** (84) |

S8/E67 w zrzucie ma na całym mierzonym odcinku `highway=motorway`, `highway:class:pl=S`, `surface=asphalt`, `oneway=yes`, `maxspeed=120`, `maxspeed:hgv=80` i `toll:hgv=yes`. To atrybuty OSM z 8 listopada 2026 r.

| Kierunek rzeczywisty | Długość osi | `lanes=2` | `lanes=3` |
|---|---:|---:|---:|
| Do Zambrowa | 32,431 km | 29,369 km | 3,062 km |
| Do Białegostoku | 32,473 km | 28,847 km | 3,626 km |

Trzeci pas obejmuje m.in. pasy przy rozgałęzieniach. Jest to odczyt `lanes` z geometrii OSM. Przykładowe jawne limity na łącznicach wynoszą 70 i 30 km/h przy Ciborach (ways `362621784`, `957627954`) oraz 70 i 40 km/h przy Kołakach (ways `288082601`, `288082574`). Dla pozostałych łącznic bez `maxspeed` obowiązuje w raporcie `UNVERIFIED`.

**Dojazdy do miast** są oddzielnymi wariantami i mają status `WORKING_VALUE`. Z węzła Zambrów Wschód do punktu sieci drogowej najbliżej środka Zambrowa wychodzi 4,72 km przy zjeździe z jezdni zachodniej, ulicami z odcinkami DK63 i DK66. Do Wysokiego Mazowieckiego z jezdni zachodniej znaleziono 24,65 km z Mężenina przez odcinki DW679 i DK66, 29,72 km z Sikor przez odcinki DK66 i 32,37 km z Kobylina przez odcinki DW678. Mapa pokazuje krótszy wariant przez Mężenin. Graf uwzględnia kierunkowość i jawne zakazy dostępu na odcinkach. Ograniczenia relacyjne, przejezdność zestawu i wymiary skrętów pozostają `UNVERIFIED`.

## 2. Węzły, MOP-y i obiekty

| Km | Obiekt i dowód OSM |
|---:|---|
| Przed 0 | **Jeżewo** (89), węzeł S8/DK64/DW671 w planie `s8-11/12`. Węzły OSM `1937517090` i `1937517091`. Trasa kontrolna ADR 0288 zawraca na DW671. |
| 1,07–3,75 | Przejście dla zwierząt `1155388180` z `bridge=yes`, pod nim S8 z `tunnel=yes`. **Kobylin**, wiadukt WD-31 `362621779`, `bridge=viaduct`, `layer=1`. Nad Śliną (`179606279`, `waterway=river`) S8 biegnie po wiaduktach `519307024` i `519307027`. |
| 5,97–5,98 | **Sikory**. Rondo `888490231` (`junction=roundabout`, `highway=tertiary`, asfalt), łącznice i para wiaduktów S8 `519307032/34`. |
| 8,70–9,01 | **MOP Cibory Południe** `1047661827` po stronie jezdni do Białegostoku i **MOP Cibory Północ** `1047661815` po stronie jezdni do Zambrowa. Oba `highway=rest_area`, północny z `toilets=yes`. Obok wiadukt drogi lokalnej `362621778` oraz przejście piesze `957627950`, oba `layer=1`. |
| 15,14–15,20 | **Mężenin**. Para jednopasowych rond `630342476`, `888490227`, `highway=secondary`, `ref=679`, `surface=asphalt`. Przecięcie DW679 z osiami S8 na km 15,20. |
| 19,30 | Nienazwany poligon `1253538509` po stronie jezdni do Zambrowa z `highway=services`. Funkcja i dostęp dla zestawu `UNVERIFIED`. |
| 23,04–23,90 | **MOP Kossaki** `461145072`, `highway=services`, po stronie jezdni do Białegostoku. Łącznica `702392271` ma `destination=MOP Kossaki`. Kołomyja `444968638`, `waterway=river`, przecina S8 w pobliżu wiaduktów `451776570/73`. |
| 25,41–25,43 | Linia kolejowa **36** `672037204`, `railway=rail`, `electrified=no`, przecina obie osie S8 pod wiaduktami `372723840/41` (`layer=1`). Punkt `3092777226`, `railway=level_crossing`, `crossing:barrier=no`, to lokalny przejazd w pobliżu. W badanym ciągu S8 jest przecięcie bezkolizyjne. |
| 26,59–27,13 | **MOP Kołaki** `461139234`, `highway=services`, `toilets=yes`, po stronie jezdni do Zambrowa. Węzeł **Kołaki** z rondami `688411441` i `888490219` oraz wiaduktem `296987199` drogi z `unsigned_ref=1984B`, `maxspeed=50`. |
| 28,82–32,43 | Drugie przejście dla zwierząt `653069266` (`man_made=wildlife_crossing`, `bridge=yes`, `layer=1`), S8 pod nim ma `tunnel=yes`, `layer=-1`. Most nad rzeką Dąb (`622645815`) ma dwie jezdnie `253656365/73` z `bridge=yes`. Przy węźle **Zambrów Wschód** droga lokalna `253712410` ma `maxheight=3`. Łącznice do miasta z węzłów końcowych to `97644164` i `184472565`. |

Strony MOP-ów przypisano z położenia poligonów przy jezdniach. Szczegóły parkingów, oznakowanie i wyposażenie wymagają odrębnej weryfikacji. Na mapie zaznaczono cztery nazwane MOP-y.

## 3. Szew i zgodność z istniejącym światem

`s8-12` jest skrajny na zachód w planie ADR 0288 i w katalogu `tools/worldgen/regions.py`. Jego bbox w EPSG:2180 to `(748299, 591103, 750347, 593151)`. Sąsiad na zachód w tej samej siatce miałby bbox `(746251, 591103, 748299, 593151)`. Od niego S8 wchodzi następnie w rząd położony o 2048 m na południe.

| Krawędź | Do Zambrowa, X/Y i way | Do Białegostoku, X/Y i way |
|---|---|---|
| `s8-05` / `s8-06`, Y = 595199 | `759784,93 / 595199,00`, `536211834` | `759826,61 / 595199,00`, `251431118` |
| `s8-11` / `s8-12`, X = 750347 | `750347,00 / 592117,51`, `251431130` | `750347,00 / 592105,18`, `536432130` |
| `s8-12` / przedłużenie, X = 748299 | `748299,00 / 591452,11`, `957612911` | `748299,00 / 591439,66`, `536436347` |

Na zachodniej krawędzi `s8-12` odległość punktów przecięcia wzdłuż granicy wynosi 12,45 m. Każda jezdnia ma tam dwa pasy; obie osie OSM przecinają granicę wewnątrz boku. Podane współrzędne pozwalają zaplanować dwa przejścia w grafie. Po wznowieniu produkcji trzeba sprawdzić zgodność położenia prawego pasa, szerokości, przekroju, nachylenia i wysokości jezdni po obu stronach. Wysokość może się różnić przy zmianie rocznika NMT. Szew w świecie jest `UNVERIFIED`.

Kierunek na Zambrów wymaga przejazdu po głównej jezdni przez `s8-11/12`. Punkty `route_endpoints.json` dla `s8-12` leżą na jego **wschodniej** krawędzi i prowadzą zawrotką z łącznicy na DW671. Przy integracji potrzebny będzie przejazd łączący obie konfiguracje zgodnie z ADR 0285. Dolne granice `BBOX_WGS84` ekstraktora to dziś 22,60°E i 53,05°N. Obwiednia nowych pól w WGS84 sięga 22,27355°E i 52,98027°N przed dodaniem otuliny. Raport korzystał bezpośrednio z PBF.

## 4. Dostępność danych lokalnych

| Warstwa | Wynik dla 22 nowych pól |
|---|---|
| **OSM** | `Data/raw/osm/podlaskie-261108.osm.pbf`, 77 939 164 B, znacznik replikacji `2026-11-08T21:21:00Z`. Geometria obu jezdni ma ciągłość na całym mierzonym odcinku. W pasie do 500 m od osi naliczono 1063 linie z `building=*` według centroidu, bez budynków reprezentowanych wyłącznie relacjami. Potwierdzono także łącznice, cieki i kolej. Kompletność detali `UNVERIFIED`. |
| **BDOT10k** | Lokalnie są paczki 2002, 2008 i 2061. Paczka 2002 ma m.in. warstwy dróg `OT_SKJZ_L` i budynków `OT_BUBD_A`. Według granic powiatów OSM trasa biegnie przez białostocki (2002) na km 0–0,852 i 7,080–10,445 (4,22 km łącznie), wysokomazowiecki (2013) na km 0,852–7,080 (6,23 km) i zambrowski (2014) od km 10,445 (21,99 km). Paczek 2013 i 2014 brak. Zasięg administracyjny 2002 obejmuje 13% osi i 12,48% powierzchni pól. Kompletność obiektów w paczce `UNVERIFIED`. |
| **NMT** | Sprawdzono zasięgi 211 plików ASC. Nowe pola mają 0% pokrycia zasięgami. Na starszej luce `s8-05 → s8-12` zasięgi lokalnych danych `s8-04/05` przecinają pierwsze łącznie 3,11 km osi zachodniej. |
| **NMPT** | Sprawdzono bbox 25 paczek `dsm_1m.npz`. Pokrycie pola badania i osi starszej luki wynosi 0%. |
| **LoD2** | Są archiwa 2017 dla 2002, 2008 i 2061. W `2002_lod2_gml.zip` 9 kopert plików GML przecina nowe pola, w 2008 i 2061 przecięć brak. Koperta oznacza możliwe pokrycie fragmentu, a liczba budynków i ich aktualność są `UNVERIFIED`. Brak lokalnych archiwów dla 2013 i 2014. |
| **Ortofoto** | Sprawdzono zasięgi 227 plików TIFF. Nowe pola mają 0% pokrycia. W starszej luce zasięgi `s8-04/05` przecinają 3,11 km osi zachodniej. |

Lista brakujących danych do pozyskania w przyszłym zadaniu:

- BDOT10k 2013 i 2014, w szczególności sieć drogową i kolejową, obrysy budynków, hydrografię i pokrycie terenu. Do styków użyć też lokalnego 2002.
- NMT i NMPT dla nowych pól i braków w `s8-06…12`, z buforem generatora i uzgodnionym układem wysokościowym PL-EVRF2007-NH.
- Ortofoto obejmujące te same pola, z zapasem przy portalach i węzłach. Do pomiaru układu pasów i klinów potrzebne zdjęcia o rozdzielczości pozwalającej rozróżnić oznakowanie.
- LoD2 dla 2013 i 2014, jeśli będzie dostępne. Zweryfikować obrysy i daty LoD2 na arkuszach 2002. W punktach bez modeli można użyć obrysów budynków i wysokości z NMT/NMPT.

## 5. Wielkość fali i budżet

Pola siatki odtworzono z bbox i wymiaru 2048 m istniejących `region.yaml` oraz położenia `s8-12` w katalogu. Obie główne jezdnie przecinają 22 pola (92,27 km²). Cztery nazwane MOP-y i pobliskie łącznice z analizy w pasie 500 m mieszczą się w tym samym zestawie pól. Ciągły pas do 500 m od osi przecina 34 pola, gdyby lider wybrał pełniejsze otoczenie. Badany dojazd do Zambrowa dodaje trzy pola poza S8, a wariant przez Mężenin do Wysokiego Mazowieckiego jedenaście. Osobne warianty wymagają walidacji zasięgu całego węzła i potrzebnej otuliny.

W `artifacts/regen-wave-18-s25/queue-full.csv` pięć analogów `s8-01…05` ma historyczne czasy z fal 13–14. `build_s` to 352–850 s na pole, mediana 436 s. `total_s` to 512–1200 s, mediana 668 s. Z nich wynikają scenariusze `WORKING_VALUE`:

| Zakres | Suma czasów `total_s` | Punkty odniesienia |
|---|---:|---|
| 22 pola za `s8-12` | 3 h 08 min – 7 h 20 min | 4 h 05 min przy medianie, w tym ok. 2 h 40 min samego `build_s` |
| 29 pól od `s8-05` | 4 h 07 min – 9 h 40 min | 5 h 23 min przy medianie |
| 34 pola dla pełnego pasa | 4 h 50 min – 11 h 20 min | 6 h 19 min przy medianie |

To suma czasów roboczych bez pobierania, ręcznego opracowania i przeglądu. Gdyby pięć równych, niezależnych łańcuchów było dostępnych od razu, 22 pola dałyby około 56 min przy medianie (5 pól w najdłuższym łańcuchu). Czas zegarowy `UNVERIFIED` zależy od dostępności slotów, importu, współdzielonego dysku i trudności pól węzłowych.

Obowiązujący limit z `test_budget_0221.py` to **2 000 000 trójkątów High w najcięższej klatce estymowanej dla kafla C**. Wersjonowane dane wejściowe testu dla kamery `stretch_04` wskazują **1 966 296 → 1 966 296** przed i po zadaniu, z zapasem 33 704. Limit P-23 to 200 trójkątów na symbol, a testy krawędzi kontrolują redukcję zbędnych próbek. Dla przyszłego korytarza `WORKING_VALUE` przyjmuje tę samą granicę High do porównania w kamerach węzłów, MOP-ów i szwów. Przyszły wynik trójkątów, pamięć, liczba wywołań rysowania i FPS pozostają `UNVERIFIED`.

Cztery wymagane pliki testów dały **61 passed, 1 failed**. Testy limitu trójkątów przeszły. `test_hero_bridge.py::test_asset_matches_spec` wykrył odziedziczoną rozbieżność metadanych wiaduktu Bieżeństwa. Metadane wskazują SHA `5abc8899…`, specyfikacja ma `8f498313…`. Dane wejściowe testu są identyczne z bazą `ee4fb1023`. Pełna bramka pozostaje czerwona do zsynchronizowania zasobu przez lidera. [Log testów](testy-gis.log)

## 6. Ryzyka produkcyjne

| Ryzyko | Co skontrolować |
|---|---|
| Szwy oraz brak NMT na dalszej trasie | Obie jezdnie przez wspólną krawędź, niweletę, pozycję linii pasa, ciągłość jazdy w obu kierunkach i braki na etapach `s8-06…12`. |
| Wiadukty, przejścia dla zwierząt i przepusty | Topologię i wysokości osobno dla jezdni S8, dróg obsługowych i kolei. Samo przecięcie w rzucie 2D nie tworzy połączenia. Dla dróg lokalnych, w tym odcinka z `maxheight=3`, obliczyć dopuszczenie zestawu. |
| Łącznice i MOP-y | Geometrię włączeń oraz wyłączeń, szerokości, pola odkładcze, manewrowanie i kurs w obu kierunkach. OSM dokumentuje położenie, a nie promienie skrętów zestawu. |
| Zabudowa i obiekty w kadrze | W zestawie 22 pól maksymalnie 690 linii z `building=*` według centroidu w polu `(-9,-3)` względem `s8-12`, w rejonie Rutek-Kossaków. Priorytet pomiarowy mają to pole, rozbudowane węzły i ewentualne dojazdy do centrów miast. |

## 7. Dowody, zakres i przekazanie

- [Mapa PNG](mapa-s8-zachod.png) i [podgląd](mapa-podglad.png). Matplotlib, EPSG:2180, geometria i nazwy z lokalnego OSM, bez podkładu. Sprawdzono czytelność przebiegu, węzłów, MOP-ów, kolei i obu wariantów miejskich.
- [Pomiary JSON](POMIARY.json) zawierają identyfikatory obiektów, czasy z CSV, współrzędne i pola siatki. Indeksy pól są względem południowo-zachodniego rogu `s8-12`. [Ekstrakcja](research_s8.py) i [pomiar oraz mapa](measure.py) zapisują pliki wyłącznie w katalogu dowodów.
- Zmiany w gicie obejmują `STATUS.md` i dowody w `artifacts/codex-road-s8-west-s25/`. Liczba dodanych regionów, kafli i paczek źródeł wynosi 0. Nie uruchamiano Unity, `build_world`, importu ani visual QA High clear/overcast. Brak pomiaru przed/po w silniku wynika z zakresu researchu.
- Dla lidera: wybrać pilotaż Jeżewo–Kobylin–Sikory–Cibory, uzgodnić kompletność `s8-06…12`, przygotować manifest brakujących danych z pól w JSON i zsynchronizować metadane wiaduktu Bieżeństwa przed kolejną pełną bramką.

Odtworzenie z katalogu worktree:

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$dowody = 'artifacts/codex-road-s8-west-s25'
$env:MPLCONFIGDIR = (Resolve-Path $dowody).Path
$env:PYTHONIOENCODING = 'utf-8'
cmd /c $wgpy "$dowody/research_s8.py" --inventory
cmd /c $wgpy "$dowody/research_s8.py" --boundaries
cmd /c $wgpy "$dowody/measure.py"
```
