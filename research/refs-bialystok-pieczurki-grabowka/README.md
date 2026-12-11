# Pieczurki – Grabówka | referencje do kafla (3, −1)

Najlepszy kandydat na dostawę to zachodnia strona Przemysłowej. Zachować dwa oddzielne zjazdy. Plac przy kościele zostawić autobusom. Nie trasować przez Wiśniową dla zestawu cięższego niż 8 t.

## Materiał i granice wiarygodności

EPSG:2180, kolejność E/N w metrach, prostokąt 783115/593151 – 785163/595199 według tools/worldgen/regions.py. Zachować oba powiaty 2061 i 2002. Granica PRG nie wyznacza końca jezdni.

* SOURCED [osm.csv](osm.csv) zawiera geometrie WKT i tagi wybranych węzłów i dróg oraz budynki i trzy obrysy. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf, SHA-256 0FF26CD42F175A5711C69B6D3087A9DCD3BB93367EDA16809C75A11CE6C3869D. [drogi.csv](drogi.csv) zawiera 261 odcinków wraz z service. E1/N1 → E2/N2 oznacza kolejność geometrii, obowiązującą przy oneway=yes. Puste pole oznacza brak tagu. Końce mogą leżeć poza polem. Wyciąg nie zawiera relacji zakazów skrętu.
* SOURCED [manifest.csv](manifest.csv) zawiera 14 obejrzanych zdjęć naziemnych oraz osobno 20 okien po 130 m z jednej mozaiki. Brakuje 16 zdjęć naziemnych do celu. Pliki naziemne w Data/raw/refs/refs-bialystok-pieczurki-grabowka/<id>.jpg, tylko do porównania, bez przenoszenia do gry ani bazy OSM. Autorzy i wersje licencji w wierszach, [BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), [BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Azymut z compass_angle lub view:azimuth w stopniach, odniesienie magnetyczne/geograficzne UNVERIFIED. Lokalizacja aparatu nie jest lokalizacją obiektu. Dwie pozycje Mapillary leżą poniżej metra od granicy, możliwy błąd geolokalizacji.
* Źródło danych lotniczych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl). [Cztery arkusze i sumy](../../Data/SourceManifests/wave-offline-orto-bialystok-pieczurki-grabowka.json), 26.05.2024, 0,25 m/piksel. O01–O20 to wycinki JPEG, północ siatki u góry. Dwa arkusze bez identyfikacji EPSG przez rasterio odczytano według PL-1992 z manifestu.
* SOURCED [miasto.wkt](miasto.wkt) jest pusty celowo. Lokalna kopia Data/raw/refs/bialystok-open-data/drogi_osie.geojson dała zero przecięć. Inne warstwy GeoJSON z tego katalogu również nie przecinają pola. Stan bieżący UNVERIFIED. Nie usuwać osi na tej podstawie.

## Sieć i różnice względem ORTO

SOURCED [drogi.csv, osm.csv, O01–O10, O17–O19]. Prędkości w km/h. Główne proste są asfaltowe, zasadniczo dwukierunkowe z dwoma pasami łącznie. Nie znaleziono turn:lanes ani węzłów highway=traffic_signals. Na O04–05 widać poszerzenie i wyspy, osobne pasy skrętu UNVERIFIED. Nie dodawać sygnalizacji z samej klasy drogi.

| Odcinek | Odczyt i decyzja |
|---|---|
| Ciołkowskiego od W | 614216220 i 27317992 mają 40. Za przejściem 4341045493 odcinek 436230904 ma 90 i noname. O02–04 pokazują zmianę zabudowy w las i skośny wlot. STOP 4341045494 na dojeździe od SW, kierunek backward. |
| Leśna oś W–E | 1453402568 ma 50 przy szwie, 1137812798 i 939390995 mają 90. Przy Przemysłowej zachować kierunkowe 70/90 na 1453402569 i 623094994 oraz 90/70 na 1032956045. Dalej ku rondu 198290336 i 41527558 mają 60 forward, 198290335 ma 40 forward. |
| Przemysłowa | 820382927 i 81710303 po dwa pasy, 90 w PBF. O11–13 pokazują zjazdy do hal. Nie obniżać limitu na podstawie wyglądu. 10 dotyczy wewnętrznych dróg z kostki. |
| Rondo Zielona | Jeden pas przeciwnie do ruchu zegara. Kolejność 1033208597 → 1032955553 → 1033208599 → 1033208598. Wjazd/wyjazd zachodni 937416468/1032955554, południowy 1032955551/162942192, północny 1032955552/1032955550. O05 pokazuje jasny pierścień szerszy niż linia grafu. Nie budować drugiego pasa. 41529017 to asfalt na N. |
| Białostocka ku S | 1032955555 → 986449130 → 986449129 → 198290332 kolejno 40/60/90/50. Na 348401717 i 1364266893 brak liczby pasów, ESTIMATED 1+1 z O07 i sąsiadów. 168650478 ma 2 i 50. 430998458 ma 2 i 30, obustronne chodniki z kostki i oświetlenie. |
| Ulice lokalne | Jodłowa 168650479 dwa pasy, kostka. Wiśniowa 163054273 kostka bez linii, maxweight=8, odpowiednik B-18 do weryfikacji. Oliwkowa 348401720 → 208288485 na zachód, Młodzieżowa 228098033 na południe, 20. STOP 13629593130 i 13629593131 w rejonie O19. |

**Różnice wymagające decyzji.** O06 pokazuje autobus na szerokim placu. OSM rozbija ruch na ciąg 213797469 → 1421923975 → 213797468 lub 348401735 i powrót Oliwkową. Zachować powierzchnię między osiami, nie wstawiać tam parceli. O12 pokazuje pas zieleni między dojazdami, którego nie oddaje samo buforowanie osi. O16 pokazuje zabudowę i pojazdy bez odpowiadającego wjazdu service w obrysie 686846911. Nie dopinać automatycznie. Brak potwierdzonej sprzeczności liczby pasów. Cień na O03 i O18 uniemożliwia wiarygodne odczytanie malowania.

SOURCED [osm.csv] 88 węzłów crossing, w tym 32 unmarked, 17 uncontrolled i 39 bez podtypu. Nie generować 88 zebr. Sprawdzić oznakowanie przy rondzie 9519006627/29, kościele 4844608990 i Klubowej 5245399047. Jest 11 bus_stop, w tym para Alejkowa bez ławek i koszy. Brak tagów bus_bay, układ zatok UNVERIFIED. B-16 na głównych drogach UNVERIFIED, maxheight=1.5 na bramach 10093163341/42 nie dotyczy całej ulicy. B-20 wynika z highway=stop, stan tarcz UNVERIFIED.

## Fikcyjne dostawy

SOURCED [pomiar.py, osm.csv, O11–16, bramy.png w dowodach]. Powierzchnie przycięte po zaokrągleniu geometrii do centymetra. Żaden promień przejazdu zestawu nie został potwierdzony.

* **Skład Północny** 764576064, ok. 72 330 m². Z 81710303 w zachodni zjazd 806066937 przy 783700,92/594996,59 lub 986449121 przy 783700,12/594985,91. Odstęp osi ok. 10,7 m. ESTIMATED na siatce 5 m pierwsze gardło ma ok. 6–7 m, naroża przy zieleni ostre. Nie utożsamiać szerokości z promieniem. Alternatywa 986449123 przy 783694,28/594927,77. Bramy widać na 148498772 i 148498767 dalej na północ. Dostęp przez konkretną bramę UNVERIFIED.
* **Baza Podsypki** 686846915, ok. 58 953 m². Ze Świętego Marka 200036609 (płyty) przy 784024,78/594943,84 na NE asfaltowym 1012348101. Przy 784124,70/595037,37 zaczyna się gruntowy 1559862408. Na zdjęciu lotniczym ciężkie pojazdy stoją obok wlotu. Dostęp i miejsce na zawracanie UNVERIFIED. Nie przedłużać płyt na piaszczysty 986449127 ani nie używać 764576078 z access=no.
* **Warsztat Pod Lasem** 686846911, ok. 2244 m². Punkt 784173/594771 użyć tylko do inspekcji. Brak service lub tertiary w promieniu 10 m od poligonu. Cień i postój pojazdów utrudniają wyznaczenie bramy. Odrzucić jako cel trasy do potwierdzenia połączenia.

## Wygląd i kamery

SOURCED [148498778, 148498776, 148498772, 148498767] Hale mają niskie połacie lub attykę, pasy okien, pojedyncze kontrastowe pola grafitu, żółci i czerwieni. Przed nimi zostawić bruk, siatkę i bębny. Bez logotypów. [1666576493542215, 2568625773442985, 566240754360474] Przy południowym szwie zestawić domy z czerwonym dachem i lukarnami z jasnymi bryłami o płaskim zwieńczeniu. ESTIMATED parter z poddaszem lub dwie kondygnacje. [15952271, 15952281] Biała świątynia z wieżyczką, mur, zebra i lampy na wysięgnikach to stan z 2011 r. Nie kopiować historycznych reklam. [148541792, 148541793, oba Panoramax] Zwarty las mieszany, gęsty podszyt, polana przy krzyżu. Przy posesjach szpaler iglastych. Gatunki UNVERIFIED. Nie używać skarpy z 5343774 jako wysokości terenu, zdjęcie pochodzi z 2008 r.

ESTIMATED azymuty kamer zgodnie z ruchem wskazówek od północy siatki. Wysokość ustalić po imporcie.

| E/N | ° | Kontrola |
|---|---:|---|
| 783711,11/595199 | 186 | N Przemysłowa, wjazdy |
| 783115/593655,29 | 56 | W Ciołkowskiego |
| 783115/594542,33 | 95 | W oś leśna |
| 784741,35/593151 | 347 | S Białostocka |
| 784274,79/594446,34 | 236 | wlot STOP |
| 784487,64/594507,57 | 78 | rozdzielenie jezdni ronda |
| 784668,5/594103,8 | 290 | kościół |
| 783700,92/594996,59 | 277 | pierwszy zjazd |
| 784024,78/594943,84 | 47 | plac przy płytach |
| 785163/593626,94 | 260 | E Leśna Polana |

SOURCED [drogi.csv] Na E także piasek 208288502 przy N 593660,13, Szosa Supraska 197637148 przy 593220,66 i Mahoniowa 706811150 przy 593210,98. Nie scalać dwóch ostatnich. Szwy i przejazd UNVERIFIED w grze.

## Odtwarzanie

Z katalogu worktree przez wgpy.cmd -B uruchamiać kolejno teren.py i pomiar.py z tego katalogu pakietu. Do odtworzenia plansz potrzebne są surowe JPEG oraz foto.json z katalogu dowodów. foto.py korzysta z zapisanych odpowiedzi wiki.json i px.json oraz narzędzia repozytorium. Kwerenda kadry.py dla KartaView nie dała użytecznych zdjęć. manifest.py sprawdza kolejność ID przed przypisaniem opisów. Po zmianie wyników API powtórzyć oględziny.
