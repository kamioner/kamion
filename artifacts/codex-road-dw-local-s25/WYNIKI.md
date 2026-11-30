# Drogi wojewódzkie wokół obecnej trasy

**Do pierwszej fali proponuję DW676 z Wygody do mostu w Supraślu.** Odcinek daje 11,2 km nowej jazdy, kilka rond, długi wiadukt i wjazd do Supraśla. Wymaga 8 nowych kafli po osi drogi albo 11 przy pasie krajobrazowym ±300 m. Dane BDOT10k i LoD2 dla tego pilota są już lokalnie. Największe braki to rastry poza Białymstokiem i NMPT na całym nowym odcinku.

| Ranking | Wariant | Jazda zestawem | Co dostaje gracz |
|---:|---|---:|---|
| 1 | **DW676 Wygoda → Supraśl → Krynki** | **5/5** | Przejście z miasta w las, zakręty, rzeki i rozpoznawalny plac na końcu. Supraśl jest naturalnym celem krótszej fali. |
| 2 | **DW669 Szosa Ełcka → Kleosin** | **4/5** | Krótki miejski odcinek z pasami do wyboru, rondami i przejazdami wielopoziomowymi. Może spiąć zachodni odcinek obecnej trasy z DW678 po sprawdzeniu łącznic. |
| 3 | **DW670 Osowiec → Dąbrowa Białostocka → Chworościany** | **4/5** | Biebrza, przejazd ze szlabanami, dłuższa jazda przez wsie. Wymaga dojazdu z Moniek i największej pracy przy danych. |
| 4 | **DW678 Krywlany → Wysokie Mazowieckie** | **3/5** | Narwiański most, przejazd kolejowy i zróżnicowane ronda. W OSM na części trasy jest limit 10 t, więc przejazd załadowanym zestawem wymaga rozstrzygnięcia przed rozszerzeniem mapy. |

![Cztery przebiegi z lokalnego OSM, istniejące kafle i dojazd z Moniek](korytarze.png)

## Przebieg i ryzyka

### DW676 · Wygoda → Supraśl → Krynki

- **Przebieg.** Z północnej krawędzi `bialystok-wygoda` ulicą Raginisa, przez okolice Ogrodniczek, Supraśl, Sokołdę i Stare Trzciano do Krynek. OSM prowadzi przez Plac Jagielloński i dalej drogą z numerem 676 na Grodzieńskiej. Przyjęty przejazd ma **43,0 km od szwu**, w tym **11,2 km do zjazdu z mostu w Supraślu**.
- **Droga.** Kategoria wojewódzka w tagu `highway:category:pl=2`. Nowy przebieg to 41,9 km `secondary` i 1,1 km `residential` przy końcu w Krynkach. Asfalt 42,8 km i 0,2 km bez tagu. Najczęstsza zapisana liczba pasów to 2 (19,5 km). Tagi 1, 3 i 4 pojawiają się miejscowo, a 22,8 km nie ma wpisu `lanes`. `maxspeed` w km/h według długości: 50 (3,9 km), 70 (4,4), 90 (12,8), brak (22,0).
- **Obiekty.** Rondo Janusza Kochana (`junction=roundabout`, m.in. way 1316349874), rondo turbinowe w kierunku Ogrodniczek (`roundabout=turbo`, 513377576), wiadukt nad doliną Pilnicy (`bridge=viaduct`, 542977574, 621 m), mosty na Supraśli (61216958), Sokołdzie (202116365) i Słoi (365986201), rondo na Placu Jagiellońskim (41552897). Na osiach oznaczonych `ref=676` brak węzła `railway=level_crossing`. W miejskiej części numeru są wiadukty nad torami, m.in. Dąbrowskiego.
- **Styk i ryzyko.** Szew **N Wygody**, y = 597247, x = 780989,2 i 781007,6 na obu jezdniach (ways 249686131 i 1225165147). Cały numer dotyka także Bojar i Porosł. W danych samego numeru są luki, a przejazd do Krynek wykorzystuje 54 m dwóch krótkich ways bez numeru przy Supraślu. Na pierwszym etapie sprawdzić wysokość i podpory długiego wiaduktu, pasy i oznakowanie ronda turbinowego oraz zabudowę i brzegi rzeki w Supraślu. Sam tag `bridge=viaduct` nie opisuje podpór i prześwitów.

### DW669 · Szosa Ełcka → Kleosin

- **Przebieg.** Od ronda Pamięci Męczeństwa Kresowian, przez ul. Narodowych Sił Zbrojnych, rondo przy al. Jana Pawła II (DW676), al. Niepodległości i al. Paderewskiego do węzła przy ul. Wiadukt w kierunku Kleosina. **7,17 km od ronda**, w tym **6,45 km poza obecnymi kaflami**. Nowa oś 6,11 km `primary` i 0,35 km `secondary`. Wszystko z `surface=asphalt`, 2 pasy na 5,44 km i 3 na 1,01 km przypadają na jedną jezdnię. `maxspeed`: 40 (0,22 km), 50 (0,41), 70 (5,83).
- **Obiekty.** Rondo przy Szosie Ełckiej (`junction=roundabout`, 242989861), rondo przy DW676 (`junction=circular`, m.in. 557733130) i 6 węzłów z sygnalizacją na całym numerze. Na trasie są odcinki `tunnel=yes` i `layer=-1` (m.in. 318134425 i 318134424) oraz dwie jezdnie mostu nad torami przy końcu (644922567 i 659750151). Brak tagu przejazdu kolejowego w poziomie na osi. Wysokość `maxheight=default` wymaga sprawdzenia dla modelu zestawu.
- **Styk i ryzyko.** Odgałęzienie z obecnej trasy przy **rondzie w `bialystok-knyszynska`**. Zjazd przechodzi do `bialystok-porosly` na y = 595199, x = 772590,3 i 772604,7, a następnie wychodzi przez **E Porosł**, x = 772875, y = 594700,5 i 594672,8. Na południu korytarz dochodzi do wielopoziomowego węzła z DW678 obok Krywlan. Do zamknięcia pętli trzeba potwierdzić kierunki i dostępność właściwych łącznic. Duży koszt ulic poprzecznych, zabudowy osiedlowej, wykopów i odtworzenia różnych poziomów drogi.

### DW670 · Osowiec → Chworościany

- **Przebieg.** Od DK65 w okolicy stacji Osowiec przez obwodnicę Goniądza, okolice Karpowicz i Suchowoli, Dąbrowę Białostocką oraz Jaczno i Bieniowce do okolic Chworościan, gdzie kończy się lokalny tag `ref=670`. **70,62 km samej DW670**, a z zachodniego szwu Moniek przez DK65 **79,24 km nowej jazdy**.
- **Droga.** OSM oznacza większą część jako wojewódzką, a po klasach sieci przejazd obejmuje 51,44 km `secondary`, 15,09 km `tertiary`, 4,03 km `unclassified` i 58 m `trunk` na rondzie z DK8. Asfalt 54,98 km, brak tagu 15,64 km. `lanes=2` na 1,51 km, pozostałe jawne 1 lub 3. Brak liczby pasów na 68,75 km. Jawne `maxspeed=50` na 0,33 km i 60 na 0,20 km, a 70,09 km bez tagu.
- **Obiekty.** Węzeł z DK65 i przejazd Osowiec (node 2296357504, `railway=level_crossing`, `crossing:barrier=double_half`), rondo z DK8 (614503155), dwa ronda z DW673 w Dąbrowie (173216521, 475464755), mosty nad Brzozówką (407755676), Sidrą (238087705) i Biebrzą (232276020). Przy przejeździe sprawdzić długość miejsca do zatrzymania zestawu, a przy końcowych odcinkach nośność, szerokość i miejsce do zawrócenia. Na osiach bez tagu o dopuszczalnym tonażu wynik pozostaje `UNVERIFIED`.
- **Styk i ryzyko.** DW670 omija wszystkie istniejące kafle. Najmniejsza odległość w linii prostej do `monki` to **7,01 km**. Dojazd po DK65 wychodzi przez **W `monki`** (750347, 623684) i ma **8,62 km od szwu** do węzła z DW670 (node 1134812140). Wariant DK8 wychodzi przez **W `dk8-korycin-01`** (776971, 604291,6), ma **43,36 km od szwu** do ronda i wymaga 25 kafli po osi / 32 przy ±300 m na dojeździe. DK65 jest krótszym wejściem na zachodni koniec. Ryzyka to obiekty nad wodą, rozległy krajobraz mokradeł, sygnalizacja kolejowa i słabe tagowanie drogi na wschodnim odcinku.

### DW678 · Krywlany → Wysokie Mazowieckie

- **Przebieg.** Z Krywlan przez Wiadukt i Zambrowską obok Kleosina, dalej Księżyno, Niewodnica Korycka, rejon Tołcz, Baciuty, most na Narwi, Łupianka Stara, Roszki-Bieńki, Kruszewo, Stara Ruś i wjazd Warszawską do DK66 w Wysokiem Mazowieckiem. **50,87 km nowego przejazdu.** Drugi kierunek miejskiej DW678 łączy Krywlany, Dojlidy i Mickiewicza i wychodzi od Skorup ku DK65/Zaściankom przez szew E Mickiewicza (x = 781067, y = 592328,8 i 592342,6). Ranking dotyczy kierunku zachodniego.
- **Droga.** Wojewódzka, 50,31 km `secondary` i 0,56 km `primary` na nowym odcinku. Asfalt ma tag na 40,42 km, a 10,45 km nie ma wpisanej nawierzchni. 2 pasy na 33,72 km, 1 lub 3 na 2,24 km, brak na 14,91 km. `maxspeed`: 50 (4,41 km), 70 (1,66), 80 (1,82), 90 (21,72), 100 (3,25), brak (18,02).
- **Obiekty.** Wiadukt nad torami przy Kleosinie (234836254/255), ronda w rejonie Niewodnicy i Tołcz, most przez Narew (87573970, 213 m), połączenia z DW682 (Tołcze), DW681 (Roszki) i DW671 (rejon Idźk), przejazd kolejowy w rejonie Kruszewa-Brodowa (node 1841361279, `railway=level_crossing`), Rondo Honorowych Dawców Krwi (893055323) i DK66 na końcu.
- **Styk i ryzyko.** **W `bialystok-krywlany`**, x = 776971, y = 589744,4 i 589730,2 (ways 251388401 i 315431672). Przy Roszkach i Kruszewie w OSM są `traffic_sign=PL:B-18` i `maxweight=10` w obu kierunkach (nodes 2980832313/314 i sześć ways z tagiem, razem ok. 4,31 km wpisów). Dla przejazdu cięższym zestawem przed wyborem tej trasy trzeba potwierdzić oznakowanie i ewentualny objazd. Podpory, dojazdy do mostu na Narwi i węzeł kolejowy to osobne punkty odbioru.

## Lokalne dane i brakujące materiały

| Korytarz | OSM w lokalnym PBF | BDOT10k i LoD2 na dysku | NMT / ortofoto dostępne na nowej osi | NMPT dostępny na nowej osi |
|---|---|---|---:|---:|
| DW676 Wygoda–Krynki | Przejazd spięty po węzłach, dwa łączące ways bez numeru | 2061 Białystok, 2002 białostocki. **Brak 2011 sokólskiego** w rejonie Krynek. Pilot do Supraśla mieści się w 2061/2002. | 1,14 / 1,14 km z 42,99 km | 0 km |
| DW669 | Ciągły przejazd po `ref=669`, a łącznice do DW678 do sprawdzenia | 2061 Białystok. Sąsiadujący 2002 również jest w cache. | 2,95 / 2,96 km z 6,45 km | 0 km |
| DW670 | Ciągła oś w tym zrzucie, z ubogimi tagami. Dojazd DK65 także w PBF. | 2008 moniecki. **Brak 2011 sokólskiego** na wschodzie. | DW670: 0 / 0 km z 70,62 km. Dojazd DK65: 1,81 / 1,81 km z 8,62 km. | 0 km |
| DW678 zachód | Ciągła oś w tym zrzucie, lokalny limit 10 t | 2061 Białystok, 2002 białostocki. **Brak 2013 wysokomazowieckiego** na zachodzie. | 1,14 / 1,14 km z 50,87 km | 0 km |

Lista pobrań dla przyszłej fali:

- NMT, NMPT i ortofoto dla brakujących części kafli danego wariantu. Powierzchniowe pokrycie minimalnych nowych kafli przez lokalne NMT i ortofoto wynosi odpowiednio ok. 5,4% na DW676 (17,5% dla pilota), 33,7% na DW669, 2,4% na DW678 i 0% na DW670. Dla samego dojazdu DK65 wynosi 17,9%. Dociąć listę arkuszy do zamrożonego wariantu z marginesem na szew.
- BDOT10k i LoD2 dla powiatu 2011, gdy fala obejmie sokólską część DW676 lub DW670, oraz 2013 dla DW678. Sprawdzić granice powiatów dla całych nowych kafli. Lokalne archiwa LoD2 są z 2017 r. i wymagają oceny aktualności przy nowszej zabudowie.
- Lokalny PBF wystarcza do tej analizy. Aktualność oznakowania, remontów, prześwitów i przejezdności ciężarówką pozostaje `UNVERIFIED`.

Zasięg rastrów policzono z georeferencji 211 lokalnych plików NMT i 227 ortofoto oraz bbox 25 plików NMPT. Wynik oznacza zasięg pliku na osi lub w kaflu, bez badania pikseli NoData. Dostępność BDOT10k i LoD2 oznacza obecność paczki powiatowej, bez audytu kompletności obiektów i dat dla każdej miejscowości.

## Kafle, czas i budżet

| Wariant | Nowa oś | Nowe kafle po osi / z pasem ±300 m | Szeregowy czas fali po osi |
|---|---:|---:|---:|
| DW676 do mostu w Supraślu | 11,16 km | **8 / 11** | **0,8–1,6 h** |
| DW676 do Krynek | 42,99 km | 26 / 33 | 2,5–4,8 h |
| DW669 do węzła z DW678 | 6,45 km | 4 / 5 | 2,2–5,6 h |
| DW670 z dojazdem DK65 | 79,24 km | 50 / 60 | 4,8–8,9 h |
| DW678 do DK66 | 50,87 km | 33 / 41 | 3,2–6,3 h |

- **Siatka.** Użyto 54 prostokątów z `Data/Regions/*/region.yaml` i siatki 2048 × 2048 m zakotwiczonej w (776971, 595199) EPSG:2180, według ADR 0203. Licznik obejmuje komórki przecięte osią przejazdu lub jej buforem ±300 m, z odjęciem istniejących kafli. Dla samej DW670 wychodzi 45 / 53, a dla samego dojazdu DK65 7 / 9. W sumie wspólne komórki policzono raz. Wariant ±300 m to `WORKING_VALUE` do planowania krajobrazu.
- **Kilometry.** Długość w EPSG:2180 po jednej znalezionej jezdni, z preferencją numeru DW i uwzględnieniem `oneway`. Szczegółowy rozkład tagów dotyczy odcinków poza kaflami. Surowe sumy geometryczne wszystkich ways z numerem mogą zliczać równoległe jezdnie i części rond. Dla kontroli są to 73,10 km (DW676), 74,49 km (DW678), 14,63 km (DW669) i 71,49 km (DW670). W modelu kierunkowym nie analizowano relacji zakazów skrętu, tonażu i bieżącego oznakowania.
- **Czas `WORKING_VALUE`.** Użyto pola `total_s` w 54 wierszach `artifacts/regen-wave-18-s25/queue-full.csv`, pochodzących z fal 13–14. Wiejskie DK65/DW671, IQR 330–551 s/kafel (n=28). Małomiasteczkowe Tykocin/Knyszyn/Mońki 549–2007 s (n=6). Dla DW669 analogi Knyszyńska/Porosły/Maczka/Kleeberga 2012–4995 s. Założony rozkład wieś/miasto to 7/1 dla pilota, 24/2 dla DW676, 47/3 dla DW670 z DK65 oraz 30/3 dla DW678. Dla DW669 cztery miejskie kafle. W danych trzy gęste kafle Białegostoku trwały 10 186–12 288 s każdy, więc miejski wariant może przekroczyć podany przedział. Szacunek dotyczy kolejki, a pozyskanie danych, ręczny odbiór, QA, ewentualne ponowienia i build gracza liczy się oddzielnie.
- **Budżet.** `test_budget_0221.py` stosuje **≤2 000 000 trójkątów w najcięższej estymowanej klatce High kafla C**, zgodnie z ADR 0327. Piktogram P-23 ma limit 200 trójkątów i tolerancję obrysu koła poniżej 4 mm. Przy przyszłym pilocie zastosować tę samą bramkę 2 mln jako `WORKING_VALUE`, sprawdzając obie strony szwu i kamery przy wiadukcie/Supraślu. Dla DW669 najpierw mierzyć na rondach i w węźle obok Krywlan, dla DW678 przy Narwi i w Wysokiem Mazowieckiem, dla DW670 przy dolinach rzek i w Dąbrowie. Liczba kafli i tagi OSM nie wyznaczają liczby trójkątów w kadrze. Wartości High nowych tras są `UNVERIFIED`.

## Weryfikacja i przekazanie

- Na początku i na końcu są **54 regiony, 0 dodanych kafli, 0 nowych scen**. Powyższe liczby dotyczą możliwej rozbudowy. Zgodność szwu zweryfikowano na geometrii osi i prostokątach regionów. Po przyszłym imporcie porównać na szwie rzędne obu jezdni, przekrój i oznakowanie, kolizję oraz otwieranie krawędzi po załadowaniu sąsiada (ADR 0273, 0319, 0353).
- Cztery pliki testów GIS: **61 zaliczonych, 1 niezaliczony** (83,22 s). `test_hero_bridge.py::test_asset_matches_spec` wykrywa istniejącą niezgodność `spec_sha256` wiaduktu przy Rondzie Bieżeństwa. Pliki testu, specyfikacji i meta mają identyczne bloby jak w bazie zadania. Trzy pozostałe zestawy i pozostałe testy wiaduktu są zielone. [Log testów](gis-tests.txt)
- Dowody: obejrzany PNG z czterema panelami, [pomiary osi i pokrycia](korytarze-pomiar.json), `osm-pomiar.json` z tagami i identyfikatorami w katalogu dowodów, skrypty [pomiar OSM](pomiar.py) i [korytarze i mapa](korytarze.py). Wejście `Data/raw/osm/podlaskie-261108.osm.pbf`, SHA-256 `0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d`. © OpenStreetMap contributors, ODbL 1.0.
- Zadanie zakończono na analizie lokalnej. Unity, build_world, visual-qa High clear/overcast i pobieranie danych pozostają poza zakresem tej fali. Nie mierzono przejazdu w grze.
- **Następny krok dla lidera.** Otworzyć tabelę komórek pilota, zatwierdzić wariant 8 lub 11 kafli i dopiero wtedy zlecić listę brakujących arkuszy oraz odbiór wiaduktu. Równolegle ustalić źródło rozbieżności metadanych wiaduktu Bieżeństwa przed następną falą buildów.

```powershell
$p = Get-Content artifacts/codex-road-dw-local-s25/korytarze-pomiar.json -Raw | ConvertFrom-Json
$p.'676_suprasl' | Select-Object new_m,n,n300,cells,cells300
```
