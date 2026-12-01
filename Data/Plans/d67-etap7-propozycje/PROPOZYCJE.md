# Kolejne korytarze ciężarowe po etapie 6

**Rekomendacja z 1.12.2026.** Etap 7 to łącznik S8–S19–DK65, pod warunkiem uaktualnienia grafów w Dobrzyniewie do stanu po otwarciu drogi. Dwa nowe kafle domykają krótkie połączenie między istniejącymi trasami. Jeśli utrzymujemy historyczny stan robót w Dobrzyniewie, pierwsza do kolejki wchodzi S8 od Jeżewa. Sokółka daje następny cel dostaw i może powstawać niezależnie od Zambrówa. Kierunek południowy zostaje w rezerwie.

| Priorytet | Korytarz i proponowany ładunek | Długość tam / powrót | Kafle 2048 m łącznie / nowe | Kotwice i koszt wejścia |
|---|---|---:|---:|---|
| **7** | **S19 Białystok Zachód – Dobrzyniewo – Krynice.** Przejazd z zachodniego zaplecza logistycznego na DK65 w stronę Knyszyna i Grajewa. | **13,42 / 12,79 km** | **9 / 2** | `s8-02`, `s8-01`, `dk65-01`, `dk8-s8-jeroniki`, `dk65-02`, `dk65-05`, `dk65-06`. Dwie północne kotwice do aktualizacji. |
| **8** | **S8 Jeżewo – Zambrów.** Kurs paletowy między zapleczem Białegostoku i terenami produkcyjno-usługowymi Zambrowa. Po drodze postój przy MOP. Szkic kończy się na S8 w rejonie wschodniego wjazdu do miasta. | **36,15 / 36,15 km** | **24 / 23** | `s8-12` z etapu 1. Obie jezdnie mają węzły na zachodnim boku. Zjazd do docelowej bramy wymaga osobnego sprawdzenia. |
| **9** | **DK19 Wasilków – Czarna Białostocka – Sokółka.** Dostawa do zakładu w Sokółce lub przeładunek z kolei na ciężarówkę. Szkic kończy się na Grodzieńskiej. | **32,28 / 32,27 km** | **22 / 21** | `dk8-wasilkow-03`, rozdział kierunków DK8 / DK19. Dostęp do bocznicy wymaga wyboru bramy. |
| **Rezerwa** | **DK19/S19 Dojlidy – Zabłudów – Deniski – Bielsk Podlaski Zachód.** Maszyny rolnicze lub wyroby z zakładu, z wyjazdem na DK66 przy obwodnicy Bielska. | **50,47 / 49,65 km** | **33 / 32** | `bialystok-dojlidy`. Pierwszy nowy kafel `bialystok-dojlidy-gorne` ma już definicję. Do przejazdu przez miasto potrzebna jest ciężarowa nitka przez Kuronia. |

Długości zmierzono po osiach dróg OSM w EPSG:2180. Ślad obejmuje łącznice między punktami wyboru i obie strony dróg dwujezdniowych. Liczba kafli to suma unikalnych komórek przeciętych którymkolwiek kierunkiem, bez zapasu na cele dostaw poza śladem. Punkty początku i końca to węzły planistyczne na drodze. Siatka ma początek (776971, 595199), krok 2048 m. Stan gry do porównania to `d67-full` uzupełniony o kolejki etapów 1–6. Pomiary pokazują topologię na poziomie dróg OSM. Odbiór wymaga osobnego sprawdzenia relacji zakazów skrętu, rzeczywistych przejazdów po pasach i bram dostaw. [ADR 0203](../../../docs/adr/0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md) · [Manifesty OSM](../../SourceManifests/) · [Oferta inwestycyjna Zambrowa](https://archiwum.zambrow.pl/inwestor/oferta-inwestycyjna/) · [Program środowiskowy Sokółki i bocznice](https://sokolka.pl/pliki/2025/11/pos-sokolka-projekt.pdf#page=30)

## Ograniczenia, obiekty i szwy

### 7 · S19 Białystok Zachód – Krynice

- GDDKiA potwierdza otwarcie 20.10.2026. Jej 10,2 km dotyczy inwestycji S19, a ślad planu dolicza połączenia z S8 i końcówkę po DK65. Na S19 GDDKiA podaje 11,5 t/oś, co zgadza się z OSM. Na końcowym ok. 0,95 km DK65 OSM podaje **10 t/oś** (m.in. way `208187096`). Na śladzie brak tagów `hgv=no` i ograniczeń masy całkowitej `maxweight`. Nośność poszczególnych obiektów i obciążenie osi załadowanego zestawu mają status `UNVERIFIED`. [GDDKiA, otwarcie i parametry](https://www.gov.pl/web/gddkia-bialystok/dwie-eski-polaczone-kolo-bialegostoku) · [OSM, odcinek DK65](https://www.openstreetmap.org/way/208187096)
- Pomiar osi tam wykazał **10 odcinków OSM z tagiem mostu/wiaduktu**, w tym 82 m nad Białą (way `241580474`), 83 m nad Supraślą (`241580472`) i 42 m nad koleją (`1151531620`). Na pomierzonym śladzie żaden tagowany obiekt nie przecina szwu. Mosty rzeczne wpadają w istniejący `dk65-02`. Pierwszy odbiór powinien pokazać oba brzegi, filary, skrajnię kolejową i oba kierunki przejazdu.
- Oś przecina `dk8-s8-jeroniki` na łącznicy way `310634007`. Dwa przecięcia tej samej krawędzi dzieli ok. 86 m, a w kaflu jest ok. 120 m tej wizyty. Na pierwszym przecięciu węzeł OSM leży **0,73 m** od krawędzi. Ślad z zachodu wykorzystuje nawrotną łącznicę po wschodniej stronie węzła. Do sprawdzenia na obu kierunkach, łącznie z `access:lanes` i geometrią wysp. Wymaga osobnych wejść i wyjść w `route_links.yaml`.
- **Bloker północnej kotwicy.** Oba punkty S19 przy granicy `dk65-02` pasują do węzłów tego samego way z dokładnością poniżej 0,001 m. W `dk65-05` i `dk65-06` analizowane punkty obu jezdni nie mają odpowiadających węzłów brzegowych. `graph_filter.authored.json` jawnie wycina m.in. ways `1151531612`, `1151531613`, `1151531608`, `1557884361` i `1557884362`, bo w stanie przyjętym na podstawie D65 była tu budowa. Otwarcie inwestycji jest potwierdzone. Decyzji wymaga aktualizacja czasu odwzorowania tej części gry i ponowny odbiór starej trasy przez Fasty. [Filtr dk65-05](../../Regions/dk65-05/graph_filter.authored.json) · [Filtr dk65-06](../../Regions/dk65-06/graph_filter.authored.json)

### 8 · S8 Jeżewo – Zambrów

- Na obu osiach OSM jest **11,5 t/oś**. Na śladzie brak `hgv=no` i `maxweight`. Osobne limity zjazdów i dojazdu do placu oraz nośność poszczególnych obiektów pozostają `UNVERIFIED`. W projekcie dostawy uwzględnić e-TOLL na S8. [GDDKiA, Mężenin–Jeżewo](https://www.gov.pl/web/gddkia/s8-mezenin---jezewo) · [GDDKiA, Wiśniewo–Mężenin](https://www.gov.pl/web/gddkia/s8-wisniewo---mezenin) · [Wykaz odcinków płatnych e-TOLL](https://e-toll.mf.gov.pl/media/pmlhwkrm/pe%C5%82na-lista-odcink%C3%B3w-dr%C3%B3g-p%C5%82atnych-od-1022026-r.pdf)
- W jednym kierunku **24 odcinki z tagiem mostu/wiaduktu**. Most nad Śliną (`519307027`) ma 50 m, nad Kołomyją (`451776573`) 93 m. Obiekt `372723840` ma 171 m i zajmuje dwie krawędzie na narożniku komórki **(−26,−7)**. W niej ślad ma zaledwie **72 m tam i 33 m z powrotem**. Obie jezdnie mostu nad Dębem (`253656373` / `253656365`) przecina szew na **y = 576767**. Odbiór obu konstrukcji w sąsiednich kaflach jednocześnie, z wodą i ciągłością pomostu. W narożniku wyłączyć samodzielny start.
- Kotwica `s8-12` ma oba węzły dla tych samych ways w odchyłce <0,001 m w punktach **(748299, 591452,11)** i **(748299, 591439,66)**. Rozstaw >8 m również na licznych dalszych szwach. Na **y = 587007** kąt powrotnej osi od normalnej wynosi 70,9°. Porównać przekrój, jezdnię i pobocze po obu stronach jeszcze przed pełnym łańcuchem.

### 9 · DK19 Wasilków – Sokółka

- Na śladzie OSM oba kierunki mają **11,5 t/oś**, bez tagów `hgv=no` i `maxweight`. Na liście GDDKiA są roboty na DK19 przy budowie S19 w rejonie Czarnej Białostockiej. Organizacja ruchu wokół placów, bramy dostawy i nośność poszczególnych mostów mają status `UNVERIFIED`. Oś kończy się w Sokółce. [GDDKiA, budowa S19](https://www.gov.pl/web/gddkia/s19-czarna-bialostocka---bialystok-polnoc) · [GDDKiA, wykaz utrudnień DK19](https://drogi.gddkia.gov.pl/informacje-drogowe/lista-utrudnien?nr=DK19)
- **7 odcinków z tagiem mostu/wiaduktu** w kierunku Sokółki. Mosty nad Czarną (23 m), Sokołdą (110 m) i Kamionką (26 m) mają czytelne cieki w OSM. Obiekt `269075493` przechodzi przez **y = 603391** przy **x = 781308,71**, 5,25 m od wierzchołka OSM. Zmiana z 2 do 3 pasów jest ok. 6 m przed przecięciem w kierunku Sokółki. Sprawdzić przekrój i pas powrotny przed budową reszty. 
- OSM zaznacza **3 przejazdy kolejowe w poziomie** (węzły `2139391688`, `60038665`, `3310608852`). Komórka **(9,14)** ma ok. 99 m osi w obu kierunkach. Ustawić `no_standalone_start`. Na kotwicy `dk8-wasilkow-03` znaleziono węzeł badanego way w odchyłce <0,001 m.

### Rezerwa · DK19 S i zakaz HGV

**Stary przebieg przez Dojlidy jest wykluczony dla tranzytu ponad 3,5 t.** W PBF `hgv=no` występuje na 22 odcinkach Nowowarszawskiej, Dojlid Fabrycznych i Suchowolca. 20 z nich ma też `maxweight=3.5`. Miasto opublikowało przekierowanie tranzytu powyżej 3,5 t na Ciołkowskiego, Dywizjonu 303 i Kuronia. W zadaniu dostawy do gry nie zakładać wyjątków od znaku. [Oficjalny komunikat miasta](https://www.bialystok.pl/pl/aktualnosci/zmiany-w-ruchu-wokol-ulicy-suchowolca.html) · [OSM, przykład starego przebiegu](https://www.openstreetmap.org/way/279864415)

**Wariant przez Kuronia jest kandydatem warunkowym dla zestawu ciężarowego.** Ślad z Dojlid biegnie Kuronia, wjeżdża na Suchowolca na południe od skrzyżowania z Plażową, następnie Zabłudowską i DK19 przez Zabłudów. Za mostem na Narwi wjeżdża na otwartą S19 w Deniskach. Na obu śladach brak `hgv=no` i limitu `maxweight` poniżej 40 t, a oznaczone drogi mają do 11,5 t/oś. W wykazie utrudnień DK19 GDDKiA nie znalazłem zakazu obejmującego cały odcinek Zabłudów–Deniski. Wykaz dotyczy utrudnień i sam nie rozstrzyga stałego oznakowania. GDDKiA potwierdza otwarcie Deniski–Haćki i dalszej obwodnicy Bielska. Południowa obwodnica Białegostoku do Denisków jest na etapie decyzji, więc w planie dojazd z miasta prowadzi istniejącą DK19. Dokładne wyjątki miejskie, aktualne znaki na odcinku DK19 i nośność mostu w Ploskach nadal `UNVERIFIED`. Przed nadaniem zadania 40 t lider powinien potwierdzić je u zarządcy drogi. [GDDKiA, DK19 utrudnienia](https://drogi.gddkia.gov.pl/informacje-drogowe/lista-utrudnien?nr=DK19) · [GDDKiA, otwarte odcinki S19](https://www.gov.pl/web/gddkia-bialystok/dluzsza-via-carpatia-w-wojewodztwie-podlaskim) · [GDDKiA, południowa obwodnica](https://www.gov.pl/web/gddkia-bialystok/dwie-eski-polaczone-kolo-bialegostoku)

- **12 odcinków z tagiem mostu/wiaduktu** w kierunku Bielska, w tym Narew w Ploskach (way `56142130`, **144 m**, km 31,07), Ploska (44 m) i Orlanka (111 m) na S19. Włączyć wodę w komórkach mostów, zweryfikować niweletę i rzędne obu brzegów Narwi. 
- Kotwica `bialystok-dojlidy` ma oba węzły Kuronia na **x = 781067** (odchyłka <0,001 m, rozstaw **12,31 m**). Komórka **(2,−17)** na S19 ma odcinki **88 m / 149 m**. Dalej na **x = 781067** powrotny ślad ścina krawędź pod kątem do 75,8° od normalnej. Różne położenia szwów obu jezdni i krótkie komórki trzeba uwzględnić też przy dojeździe DK66.

## Metadane GUGiK

Sprawdzenie z 1.12.2026 obejmuje całe komórki przecinane przez wybrane osie w obu kierunkach. Skorowidze WFS NMT EVRF2007 i ORTO zwróciły arkusze z **2025 r.** pokrywające każdy kafel w badanych wariantach. Warstwy 2026 zwróciły 0 rekordów w badanych prostokątach. Powiaty oszacowano z obrysów w tym samym PBF i sprawdzono ich paczki w oficjalnych odpowiedziach WMS `GetFeatureInfo`. Poniższe powierzchnie znaczą dostępność arkuszy w indeksie. Wypełnienie rastrów, wysokości i datę stanu każdego obiektu trzeba sprawdzić przy pobieraniu danych na etapie budowy.

| Korytarz | NMT i ortofoto według indeksu | BDOT10k GPKG / LoD1 2024 / LoD2 2017 według indeksu |
|---|---|---|
| S19 | 9/9 dla każdej warstwy, 25.05.2025. Opracowanie pochodzi sprzed oddania drogi. | 2002 |
| S8 | 24/24 dla każdej warstwy, 26.04–27.05.2025. | 2002, 2013, 2014 |
| DK19 N | 22/22 dla każdej warstwy, 12.05–09.08.2025. | 2002, 2011 |
| DK19 S/S19 | 33/33 dla każdej warstwy, 18.04–27.05.2025. Opracowanie poprzedza otwarcie kolejnych odcinków S19. | 2061, 2002, 2003 |

Arkusze, daty i powierzchnie przecięć są w `arkusze.csv`, odpowiedzi warstw w `zapytania-wfs.csv`, linki paczek w `paczki-powiatowe.csv` w katalogu dowodów. Pobrano wyłącznie odpowiedzi metadanych. [NMT, skorowidz WFS](https://mapy.geoportal.gov.pl/wss/service/PZGIK/NumerycznyModelTerenuEVRF2007/WFS/Skorowidze?SERVICE=WFS&REQUEST=GetCapabilities) · [ORTO, skorowidz WFS](https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WFS/Skorowidze?SERVICE=WFS&REQUEST=GetCapabilities) · [GUGiK, BDOT10k](https://www.geoportal.gov.pl/pl/dane/baza-danych-obiektow-topograficznych-bdot10k/) · [GUGiK, modele budynków 3D](https://www.geoportal.gov.pl/pl/dane/inne-dane/modele-3d-budynkow/)

## Szkic wejścia etapu 7 do preflight

| Szew | Dwie osie OSM EPSG:2180, tam / powrót | Co sprawdzić |
|---|---|---|
| `dk65-02` ↔ `s19-krynice-01` (−4,2) | `769159.06 599295 / 769144.60 599295` | 2 pasy na każdej jezdni. Wysokości węzłów po stronie kotwicy 118,78 / 118,88 m, nowa strona po ingest. |
| `s19-krynice-01` ↔ `s19-krynice-02` (−4,3) | `769515.03 601343 / 769500.58 601343` | OSM 3 pasy na każdej jezdni. Sprawdzić dokładne końce pasów w grafie i zmiany w rejonie węzła Dobrzyniewo. |
| `s19-krynice-02` ↔ `dk65-05` | `768779 602684.59 / 768779 602664.81` | Potrzebne odblokowane ways i drugi punkt szwu. |
| `dk65-05` ↔ `dk65-06` | `767741.98 603391 / 767720.44 603391` | Uzgodnić odblokowanie obu stron z D65 i zachować przejazd starej trasy. |

Rozstaw na tych szwach to **14,45–21,54 m**. Przy tolerancji 8 m z walidatora ciągłości wpisać obie osie rozdzielone przez ` / `. Na północnych kotwicach i `dk65-02` istniejące pliki `terrain.json` wykazują po 0 brakujących próbek. Rzędne po stronie nowych kafli, pasy z nadpisań i niweleta po otwarciu obwodnicy pozostają do odbioru.

1. Zdecydować o aktualizacji stanu w Dobrzyniewie. Przed `prepare` sprawdzić relacje skrętu i kompletność łącznic, w tym tor najazdu od zachodu. Szkic `queue.csv` obejmuje **2 nowe definicje**, a odbiór obejmuje również **2 istniejące grafy** na północy.
2. Przed budową sprawdzić wspólne daty NMT i niweletę przy krawędziach. Obejrzeć w High clear i overcast oba kierunki na węźle S8, mostach i w Dobrzyniewie oraz przejechać starą trasę DK65.
3. Dla S8 zachód oraz DK19 w obu kierunkach poszerzyć okno `osm_extract.BBOX_WGS84`: S8 wychodzi na zachód i południe od okna, Sokółka na wschód, Bielsk na południe. Potwierdzić pełne komórki i marginesy przed zamrożeniem klucza cache. Do S19 obecne okno wystarcza.

## Odtworzenie

Z katalogu worktree, w PowerShell. Ślad, arkusze i porównania grafów zapisano w `artifacts/codex-roads-etap7-s25/`. Mapa jest w `docs/owner/kolejne-drogi.png`. Geometria pochodzi z lokalnego `podlaskie-261108.osm.pbf`, z kontrolą SHA-256. © OpenStreetMap contributors, ODbL 1.0.

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy Data/Plans/d67-etap7-propozycje/pomiar.py
& $wgpy Data/Plans/d67-etap7-propozycje/metadane.py
& $wgpy Data/Plans/d67-etap7-propozycje/mapa.py
```
