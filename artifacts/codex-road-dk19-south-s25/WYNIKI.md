# DK19 na południe od Białegostoku w kierunku Bielska Podlaskiego

## Dla właściciela

Od południowej krawędzi siatki Białegostoku DK19 ma **29,62 km** do wschodniego ronda przy węźle S19 pod Chrabołami. Żeby dojechać do tego km 0 z istniejących Dojlid, trzeba odtworzyć jeszcze **3,90 km** Kuronii, Suchowolca i Zabłudowskiej w dwóch nowych kaflach. Dalej do północnej części Bielska jest **10,87 km dawnym śladem** przez Chraboły, Haćki i Proniewicze albo **12,82 km przez S19 i zjazd na północnym wlocie do Bielska**. Punktem końcowym obu wariantów jest wlot na rondo ks. Jerzego Popiełuszki w Bielsku.

**Atrakcyjność jazdy ciężarówką 4/5 — ocena autorska.** Wyjazd miejski, tereny przemysłowe przy Kurianach, skręty i rondo w Zabłudowie, zabudowa Ryboł i most na Narwi dają kierowcy różne zadania na jednej trasie. Dawny ślad przedłuża jazdę przez wieś aż do miasta. Dłuższe proste między miejscowościami urozmaica przede wszystkim krajobraz. Wjazdy na place, promienie skrętów i widoczność z kabiny wymagają pomiarów przed projektowaniem zleceń transportowych.

**Pierwsza fala do decyzji lidera.** Trzy kafle pozwalają poprowadzić ok. **5,54 km** od współdzielonej granicy Dojlid przez Kuriany, do pierwszej wschodniej krawędzi po minięciu km 0. Na tym odcinku można zweryfikować szew, rozjazdy przy Kuronii i pierwsze cele przemysłowe. Pełne połączenie do Bielska dawnym śladem oznacza **26 nowych kafli**. Wąskim gardłem przed produkcją jest brak lokalnego NMT i ortofoto poza częścią dojazdu z Dojlid.

![Mapa DK19, dojazdu z Dojlid i dwóch wariantów do Bielska](mapa-dk19.png)

Mapa 960 × 960 px z geometrii lokalnego OSM. Obejrzano pierwszą wersję, poprawiono położenie etykiety Zabłudowa i obejrzano wersję końcową. © OpenStreetMap contributors, ODbL.

## 1. Przebieg i parametry

Stacje liczone po południowym kierunku jazdy w EPSG:2180. Km 0 leży na przecięciu osi Zabłudowskiej z linią siatki **y = 589 055**. Stacje ujemne opisują dojazd od istniejących Dojlid. Stacje miejscowości to rzuty punktów `place=*` na oś. Długości odnoszą się do wybranej jezdni zgodnie z `oneway`, z geometrią łącznic i rond przejeżdżanych w tym kierunku.

| Km | Przebieg z północy na południe | Co pokazuje OSM |
|---|---|---|
| −3,90 do 0 | Kuronia → Suchowolca → Zabłudowska, wylot miejski | `trunk`, na Kuronii rozdzielone jezdnie. Tagi 2, 3 i lokalnie 5 pasów. Wpisane 50 km/h na 2,96 km. |
| 0 do 5,29 | Szosa Zabłudowska, Kuriany (1,36), okolice Białostoczku (2,09, 789 m od osi) i Protas (3,42, 320 m od osi), do Zwierek | `trunk ref=19`. Tagi 50, 70 i 90 km/h, przeważnie 2 pasy tam, gdzie wpisano liczbę. |
| 5,29 do 11,04 | Zwierki → okolice Zagruszan i Kucharówki → Białostocka i rynek w Zabłudowie (10,96) | 50 we wsi i mieście, miejscami 70, 90 między zabudowaniami. Jednopasowe odnogi na rozdzielonej jezdni i rondo. |
| 11,04 do 21,98 | Bielska w Zabłudowie → Koźliki (16,28) → Laszki (18,33) → Ryboły | OSM 50/60/90. Odcinki `surface=paved` i `surface=asphalt`. |
| 21,98 do 29,62 | Ryboły → most na Narwi (26,20) → Koszarka (26,69) → wschodnie rondo przy S19 | OSM 50/70/90, pod Narwią tagi zależne od kierunku; na końcu jednopasowy wlot na rondo. |
| 29,62 do 40,49 | Dawny ślad: Chraboły (32,06) → Haćki (34,50, 328 m od osi) → Proniewicze (37,62) → Białostocka i północny wlot na rondo ks. Jerzego Popiełuszki | 84 m ronda `trunk ref=19`, dalej 10,78 km `tertiary` bez `ref`. Wpisane 50/70/90, miejscami 1–3 pasy. |
| 29,62 do 42,44 | Wariant S19: oba ronda węzła, łącznice, S19, zjazd do Białostockiej i ten sam wlot w Bielsku | 9,28 km `motorway ref=S19`, 1,63 km `motorway_link`, 1,63 km `tertiary`, 0,28 km `trunk`. Na głównej S19 asfalt, 2–3 pasy na jezdnię, 120 km/h i `maxspeed:hgv=80`. |

**DK19 km 0–29,62.** Wszystkie 74 przejeżdżane fragmenty mają `highway=trunk` i `ref=19`. Nawierzchnia w tagach: **21,47 km asfaltu, 4,45 km paved, 3,69 km bez surface**. `paved` mówi o utwardzeniu. Pasy: **19,80 km z 2 pasami**, 0,34 km z 3 i 0,57 km z 1 pasem, 8,92 km bez `lanes`. Jeden pas obejmuje m.in. jezdnie rozdzielone i rondo. Najczęstszy zmierzony przekrój opisany w tagach to jedna dwupasowa jezdnia.

| Limit wg tagów w kierunku Bielska | 50 | 60 | 70 | 90 | Brak tagu w kierunku jazdy |
|---|---:|---:|---:|---:|---:|
| Długość odcinków DK19 | 5,59 km | 0,70 km | 0,88 km | 22,06 km | 0,39 km |

W tabeli użyto `maxspeed:forward/backward` właściwego dla kierunku jazdy, jeśli występuje, i `maxspeed` w pozostałych przypadkach. `maxspeed:hgv=70` występuje na 17,55 km, a `maxaxleload=11.5` na 29,42 km. Zmiana ograniczeń dla ciężarówek na podstawie znaków w terenie i pełna kontrola relacji zakazów skrętu pozostają **UNVERIFIED**. Dawny ślad ma 1,71 km oznaczone jako asfalt, 9,16 km bez `surface` i 9,37 km bez `lanes`. Dane odcinkowe z zachowanymi tagami źródłowymi są w [odcinki-osm.csv](odcinki-osm.csv).

## 2. Skrzyżowania i obiekty

| Km | Obiekt lub manewr | Dowód z OSM |
|---|---|---|
| −3,16 / −2,90 / −0,92 | Kuronia i Św. Proroka Eliasza, następnie układ wlotów Suchowolca/Plażowa, potem Stoczni Gdańskiej | Węzły 1563729049, 14072611199 i 2075991238. Sygnalizacja na 12620351937 i 2075991238. Przedłużenie Suchowolca od strony centrum ma `hgv=no; maxweight=3.5`, m.in. way 279864415. Pomiar dojazdu biegnie Kuronią. |
| 1,21 i 2,14–2,75 | Przeprawa nad Białą oraz skupisko terenów przemysłowych przy wlocie od Kurian | Way 268373787, `bridge=yes; layer=1`, **12,1 m**. Ciek 766250914 w OSM oznaczony również `tunnel=culvert` — do kontroli na przekroju. M.in. 264842823 i 1432555862 mają `landuse=industrial`. Przy 2,66 km wlot `tertiary` na 610285284. |
| 5,07 / 6,82 | Obiekt sakralny w Zwierkach i most na Rudni | Way 179634018 `amenity=place_of_worship` ok. 142 m od osi. Most 405331574 `bridge=yes; layer=1`, **9,5 m**. Rzeka 174277005. |
| 10,39–11,11 | Świętego Rocha, Rynek/Białostocka, ul. Chodkiewicza, rondo dr. Macieja Zabłockiego, wyjazd Bielską. Straż i dwa obiekty sakralne przy trasie | Węzły 1270455344, 13165047274, 13165047268. Rondo 56040522 `junction=roundabout; lanes=1`. Obiekty 263420444, 246296592, 246296173. |
| 16,10 | Most na cieku przed Koźlikami | Way 353228848 `bridge=yes; layer=1; maxspeed=60`, **22,0 m**, ciek 346004721 `waterway=stream`. |
| 21,60–22,94 | Zabudowa Ryboł, straż pożarna i obiekty sakralne przy jezdni | Ways 789812928, 1266275882, 291811011, `amenity=fire_station/place_of_worship`. |
| 26,02 / 26,20 | Wlot lokalny tuż przed Narwią i główna przeprawa | Węzeł 610439708 z drogą `tertiary` 672959430. Most 56142130 `bridge=yes; layer=1; lanes=2`, **144,3 m**. Oś rzeki 87430478 przecina jezdnię przy 26,17 km. Most ma wpisy `maxspeed=50`, `maxspeed:forward=90`, `maxspeed:backward=70` i `maxspeed:hgv=70`. Przed oznakowaniem w grze trzeba sprawdzić zgodność kierunków i znaków. |
| 28,54 / 29,62 | Wlot lokalny i wschodnie rondo przy S19 | Węzeł 610443896 i droga `tertiary` 807876210. Węzeł 12176011716 jest wlotem na rondo 1315450132 `junction=roundabout; highway=trunk; lanes=1`. Na zachodzie rondo 1315516340 i wiadukt 1529372175 `bridge=viaduct; layer=1`, **47,3 m** w wariancie S19. |
| 29,84 / 31,89 / 38,83 | Dawny ślad: przeprawy na Plosce i Orlance oraz jednopasowe rondo przy zjeździe z S19 | Mosty 1029688428 (**25,2 m**) i 87430496 (**49,9 m**) z `bridge=yes; layer=1`. Rondo 1030007028 `junction=roundabout; lanes=1`. |
| 36,46 / 39,73, wariant S19 | Krótki tagowany tunel/przykrycie i wiadukt łącznicy przy zjeździe | Ways 1417912183 `tunnel=yes; layer=-1`, **32,4 m** oraz 1425280271 `bridge=viaduct; layer=1`, **42,5 m**. Rzeczywisty przekrój obiektów UNVERIFIED. |

Na km 0–29,62 przejeżdżany jest jeden krąg ronda przed węzłem S19, są cztery mosty oznaczone `bridge=yes` i 14 węzłów `highway=crossing`. Dwa ronda przy Chrabołach i wlot do ronda końcowego są policzone osobno. **0 przejazdów kolejowych `railway=level_crossing`** we wspólnych węzłach i **0 przecięć osi z geometrią torów** dla każdej z czterech części przebiegu. Tory widoczne w otoczeniu mają pozostać w tle. Skrzyżowania, obiekty i pełniejsze zestawienie tagów są w [pomiary-osm.json](pomiary-osm.json).

## 3. Styk z istniejącą mapą

- Aktualny `bialystok-dojlidy` ma bbox **779019, 589055 – 781067, 591103**. Realny styk dojazdu jest na **wschodniej**, nie południowej krawędzi tego kafla: **(781067, 590359,68)**, południowa jezdnia Kuronii w kierunku wschodnim, OSM way **236885860**, 2 pasy, 50 km/h. Jezdnia w kierunku zachodnim to way **275244659**, y = **590371,99**. Grabowa, way **171563407**, przecina tę samą granicę przy y = **589100,77**. ADR 0278 odnotował dla tego styku historyczne **3/3 dopasowania, 0,0 m** do grafu Dojlid. Aktualny pomiar to geometria źródłowa OSM.
- `bialystok-krywlany` leży na zachód od Dojlid i łączy się z nimi przez Dywizjonu 303 oraz narożnik Ciołkowskiego w korytarzu opisanym w ADR 0314. `bialystok-dojlidy-gorne` **figuruje w planie** ADR 0278 jako komórka **(2, −3)**, ale w tej gałęzi brak jego `region.yaml`. Po **2,77 km** dojazdu DK19 wychodzi z tej komórki wschodnią krawędzią w **(783115, 589778,49)**. Następne **1,13 km** biegnie przez komórkę **(3, −3)**.
- Km 0 to szew południowy komórek **(3, −3) → (3, −4)**, **(783980,97, 589055,00)**, lon/lat **23,242837 / 53,091115**, OSM way **1279979837** (Zabłudowska, 3 pasy, 50 km/h). Do wschodniej krawędzi pierwszego nowego kafla za km 0 jest **1,634 km** trasy DK19. Odcinki rozcięto geometrycznie na tej samej siatce. Zgodność wysokości, przekroju, poboczy, oznakowania i portali po wygenerowaniu pozostaje **UNVERIFIED**.

## 4. Lokalne dane i lista do pozyskania

| Dane | Co jest na dysku | Co trzeba pozyskać po zatwierdzeniu fali |
|---|---|---|
| OSM | `Data/raw/osm/podlaskie-261108.osm.pbf`. Graf ze wspólnych węzłów obejmuje pełną badaną trasę, obie kontynuacje i drogi boczne. Powiaty po przecięciach granic OSM: **2061** do km **0,20**, **2002** do km **26,32**, dalej **2003**. | Do pomiaru obecnego wariantu wystarczył przypięty plik. Gdy plan ma odwzorować późniejszy stan oznakowania lub przebieg S19, potrzebne będzie nowsze porównanie źródeł. |
| BDOT10k | Archiwa **2061** i **2002**, odpowiednio 63 i 70 plików GPKG w ZIP. | Pakiet **2003** (pow. bielski), w pierwszej kolejności drogi, budynki, cieki, pokrycie terenu i obiekty inżynierskie przy Narwi. |
| NMT | Zasięg footprintów obejmuje **1 835 m** dojazdu z Dojlid i **63,84%** proponowanego kafla (2, −3). Są dwa unikalne arkusze 2025 z grup `N-34-107-C-b-4-1/-4-3`, które przecinają dojazd. Oś od km 0 ma **0 m** pokrycia. | Brakujące arkusze **NMT 1 m w EPSG:2180**, najpierw brakujące fragmenty (2, −3) oraz (3, −3) i (3, −4). Zachować zgodność pionową EVRF2007 i zgodny materiał na obu stronach szwu. |
| NMPT | 25 lokalnych plików `dsm_1m.npz` z innych rejonów. **0 m** osi i **0%** badanych kafli w zapisanych bbox. | NMPT 1 m nad lasem, zabudową i doliną Narwi. Dobrać zakres razem z NMT dla modelu wysokości roślinności i kontroli obiektów. |
| LoD2 budynków | Paczki 2017 dla **2061 i 2002**, odpowiednio 33 i 733 człony GML. Pokrycie konkretnych budynków **UNVERIFIED**. Na dysku jest też LoD1 2024 obu powiatów. | Pakiet **LoD2 2003** i inwentaryzacja braków na podstawie obrysów BDOT. Rozważyć LoD1 dla brakujących obiektów i nowszych budynków. |
| Ortofoto | Dwa unikalne arkusze RGB **2024, 0,25 m**, odpowiadające ww. arkuszom NMT. Obejmują **1 836 m** dojazdu i **63,85%** komórki (2, −3). Oś od km 0 ma **0 m** pokrycia. | Brakujące ortofoto RGB dla wybranych kafli, w pierwszej kolejności wlot z Dojlid, rynek w Zabłudowie, Narew i węzły S19. Konieczne porównanie dat zobrazowania z przebiegiem dróg w wyciągu. |

Zasięgi policzono z sum bbox arkuszy ASC, GeoTIFF i metadanych NPZ, z usunięciem nakładania. Dziury NoData i zawartość poszczególnych GML pozostają **UNVERIFIED**. [kafle-i-pokrycie.csv](kafle-i-pokrycie.csv) · [zrodla-i-czasy.json](zrodla-i-czasy.json)

## 5. Kafle, czas fali i budżet

Wszystkie **54** lokalne `region.yaml` definiują kafle **2048 × 2048 m**. Zastosowano siatkę ADR 0203 z bazą **(776971, 595199)** i policzono komórki zawierające odcinek osi o dodatniej długości. Są to minima dla przejazdu. Dodatkowe komórki dla dojazdów do celów, pełnych węzłów i widoku przy narożnikach pozostają **UNVERIFIED**.

| Zakres | Długość od wskazanego początku | Nowe komórki | Czas przebiegów szeregowo, WORKING_VALUE |
|---|---:|---:|---:|
| Pilotaż od wschodniego szwu Dojlid do końca komórki (3, −4) | 5,54 km | 3 | 1 h 08 min – 2 h 01 min |
| Sama DK19 od km 0 do wschodniego ronda pod Chrabołami | 29,62 km | 19 | 2 h 58 min – 5 h 28 min |
| Od szwu Dojlid do ronda pod Chrabołami | 33,52 km | 21 | 3 h 43 min – 6 h 49 min |
| Od szwu Dojlid do Bielska dawnym śladem | 44,39 km | 26 | 4 h 29 min – 8 h 14 min |
| Od szwu Dojlid do Bielska przez S19 | 46,34 km | 28 | 4 h 41 min – 8 h 36 min |

Źródło czasu: lokalny `artifacts/regen-wave-18-s25/queue-full.csv`, 54 wiersze z fal **13–14**, użyte do planowania fali 18. Dla 38 analogów o prefiksach `dk65-`, `dk8-`, `dw671-`, `s8-` mediana `build_s` wynosi **388,5 s**, mediana `total_s` **494,5 s**, kwartyle **348–665 s**, zakres **227–1331 s**. W powyższych widełkach komórkom z co najmniej **550** obrysami OSM (roboczy próg, **WORKING_VALUE**) przypisano zakres `total_s` Knyszyn–Porosły **1363–2425 s**, reszcie kwartyle analogów. Udział gęstych komórek wynosi kolejno **3/3, 4/19, 6/21, 7/26 i 7/28**. Dla porównania Mickiewicza zajął **12 288 s (3 h 25 min)** jako jeden ciężki kafel. Widełki dotyczą etapów w `total_s`, poza nimi pozostają pobranie/ingest nowych źródeł, oczekiwanie na sloty, KNAV, import, build gracza i kamery QA.

**Budżet geometrii.** Obowiązujący test ADR 0221 ma limit **2 000 000 trójkątów High w kadrze regionu C** oraz **200 trójkątów na znak P-23**. Jako orientacja dla etapu planowania, ADR 0290 raportuje w miejskich kadrach High **0,55–1,54 mln** (w tym 0,55 mln na rondzie Meyera), a wcześniejszy estymator z ADR 0278 daje dla Dojlid Górnych **2,29 mln**, czyli **0,29 mln** ponad liczbą z bramki regionu C. To analogi z różnych metod, a wynik nowych kadrów ma status **UNVERIFIED**. Największe skupiska na rozpatrywanych kaflach OSM to Dojlidy Górne **1418** obrysów, Zabłudów **909** i wlot Bielska **870**. Zliczono zamknięte ways `building=*` przecinające komórkę. Liczba nie uwzględnia modeli z BDOT, kompletności relacji budynków ani kosztu w kadrze. Przy pierwszej generacji ustawić kamery oceniające koszt w Dojlidach Górnych, Zabłudowie i przy Narwi.

## 6. Ryzyka przed wdrożeniem

- **Szew na Kuronii i dwa następne cięcia.** Na granicy Dojlidy–Dojlidy Górne są dwie jezdnie Kuronii oraz Grabowa. Dla obu kierunków zachować wspólne przecięcie osi, identyczną próbkę NMT brzegowego i jawny przekrój, z kontrolą taperów i ciągłości oznakowania jak w ADR 0224/0275. Szew km 0 wypada na **3-pasowym** odcinku.
- **Wlot do Zabłudowa i rynek.** Rozdzielone odcinki i wąskie wloty ronda wymagają próby przejazdu z naczepą w obie strony. Upewnić się, że krótkie jezdnie przejściowe nie urywają geometrii na granicy kafla. Bielsk i Dojlidy Górne wymagają wczesnego pomiaru kosztu zabudowy.
- **Narew, Rudnia i węzeł S19.** Największe ryzyko różnic wysokości dotyczy dojazdów, podpór i wody. Sprawdzić most na Narwi w obu kierunkach, relację Biała–przepust, skrajnie wiaduktów i obydwa jednopasowe ronda. Jezdnię i wodę należy odtworzyć z zgodnych datowo źródeł. Południowa S19 występuje w PBF jako odcinki `motorway`, a północna kontynuacja przy tym węźle jako `proposed`. Plan nie używa odcinków `proposed` do poprowadzenia jazdy.
- **Braki w tagach i dostęp dla ciężarówek.** Na dawnym śladzie większość osi nie ma tagów nawierzchni i pasów. Zmierzyć przekrój oraz zweryfikować ograniczenia masy, skrajnię i znaki wlotowe. PBF nie pokazuje przejazdu w poziomie torów na trasie. Każdą dodaną trasę do bocznego celu trzeba skontrolować osobno.

## 7. Odtworzenie i granice pracy

Z worktree, w PowerShellu:

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$audit = 'artifacts/codex-road-dk19-south-s25'
cmd /c $wgpy "$audit/osm_extract.py"
cmd /c $wgpy "$audit/audit_dk19.py"
cmd /c $wgpy "$audit/coverage.py"
cmd /c $wgpy "$audit/draw_map.py"
```

Wyciąg PBF ma **77 939 164 B**, SHA-256 `0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d`. SHA-256 kolejki `326b8925f9578145cdf605631309d6ec7671437ec20c7eed7a420d69abce8860`. Metoda: graf skierowany z węzłów OSM, wybór ciągu Kuronia/DK19 do wschodniego ronda węzła. Kontynuacje wyznaczono od tego samego węzła z wyłączeniem klas motorway/motorway_link dla dawnego śladu lub przez ustalone wlot i wylot S19. Filtr pomija ways `hgv=no/private` oraz dosłowne `maxweight=3.5`. Graf służy do pomiaru przebiegu, bez pełnego modelu warunków dostępu. Źródła projektu: ADR 0166, 0203, 0221, 0224, 0275, 0278, 0290, 0314 oraz zapis limitu w teście 0221.

**Przed → po:** 54 → 54 istniejące definicje regionów, **0** nowych kafli, **0** wygenerowanych światów, **0** importów. Praca offline. Zgodnie z zakresem zadania bez uruchomienia Unity i bez renderów High clear/overcast. Weryfikacja wizualna objęła mapę PNG. Testy GIS: **61 zaliczonych, 1 niezaliczony**. Cztery wskazane pliki uruchomiono razem. `test_hero_bridge.py::test_asset_matches_spec` wykrywa rozbieżność między hashem specyfikacji istniejącego wiaduktu Bieżeństwa a metadanymi modelu. Odczyt obu plików z bazowego commita `ee4fb1023` potwierdził identyczną rozbieżność. Naprawa wymagałaby osobnej regeneracji zasobu. [testy-budzetu.txt](testy-budzetu.txt)

**Następny krok dla lidera:** zatwierdzić wariant i zakres pilotażu. Użyć komórek **(2, −3), (3, −3), (3, −4)** z tabeli pokrycia jako wejścia do przygotowania listy brakujących arkuszy i zaplanować wspólny pomiar szwów po wygenerowaniu świata.

