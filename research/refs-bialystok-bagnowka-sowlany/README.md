# Bagnówka – Sowlany | referencje kafla 18

Priorytet do próby w symulatorze ma zachodni plac przy Przemysłowej. Żadna brama nie ma potwierdzonego legalnego wjazdu dla zestawu. Nie wyznaczać celu w środku poligonu przemysłowego.

## Materiał i granice

SOURCED [tools/worldgen/regions.py, karta s25] EPSG:2180 E/N w metrach, prostokąt 783115/595199 – 785163/597247, kotwica 784139/596223. W tej gałęzi brak pliku ADR 0378.

- [OSM] osm.jsonl zawiera 236 rekordów [ID, tagi, lista E/N]. Jeden punkt oznacza node, pozostałe rekordy to way. Pełne geometrie dróg przecinających pole i obu działek oraz wybrane węzły. Wstępny filtr wymaga co najmniej jednego wierzchołka w rozszerzonym prostokącie 23.23–23.28 E, 53.14–53.17 N. Bez relacji, współrzędne zaokrąglone do 0,01 m. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf. Do routingu użyć oryginalnych identyfikatorów węzłów.
- [API] kontrola OSM /api/0.6/map w trzech oknach wokół placu, Objazdowej i Karakule/Las, parametry w current.py w dowodach. Tagi dróg 81710303, 986449116, 1306805778, 1455524938 i 305071598 oraz bramy 12102323497 zgodne z wyciągiem. Lokalne drogi_osie.geojson miasta nie dały przecięć z polem po transformacji z WGS84.
- [O00–O15] GUGiK, geoportal.gov.pl, ortofotomapa StandardResolution, osobne wycinki 256 × 256 m co 128 m w N, 0,25 m na piksel zapytania. Środki wewnątrz kafla. Wycinki zachodzą na siebie, data nalotu UNVERIFIED. URL w manifest.csv. Nie są to niezależne zdjęcia uliczne.
- [numery] Wikimedia Commons, 16 zdjęć wewnątrz i 4 za szwem S. [CC0](https://creativecommons.org/publicdomain/zero/1.0/) Rakoon i [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) Athantor. Pozycje z geosearch, możliwe powtórzenia i przesunięcia GPS. Azymuty zdjęć UNVERIFIED. Wszystkie JPG poza repo w Data/raw/refs/refs-bialystok-bagnowka-sowlany/. Tylko wzorce, bez pikseli i nazw handlowych w grze. Panoramax, KartaView i Mapillary zwróciły puste wyniki, Openverse nie dodał potwierdzonych ujęć w polu. Brakuje 14 do 30 naziemnych.

## Oś od południa na północ

SOURCED [OSM, O01–O15]. Jedna asfaltowa jezdnia. Granice według N, prędkości w km/h są wartościami tagów. Brak lanes oznacza UNVERIFIED. ESTIMATED dla tych odcinków przyjąć 1+1 do kontroli, zachować ciągłość bez poszerzania.

| Ulica | Way w kolejności jazdy | N końca w polu | lanes | maxspeed |
|---|---|---:|---|---|
| Przemysłowa | 81710303 | 595419 | 2 | 90 |
| Przemysłowa | 1453402570 | 595515 | 2 | 50 |
| Świętego Marka | 1455524935 | 595593 | 2 | 50 |
| Świętego Marka | 1455524936 | 595633 | 2 | 30 |
| Świętego Marka | 305071609 | 596306 | 2 | 50 |
| Świętego Marka | 1275559886, 1455524937 | 596392 | brak | 50 |
| Świętego Marka | 1455524938 | 596452 | brak | 30 |
| Świętego Marka | 305159214 | 596797 | brak | 50 |
| Świętego Marka | 1455524939 | 596813 | brak | 90 |
| Karakule | 305071598 | 597247 | brak | 90 |

SOURCED [OSM] oba odcinki 30 mają source:maxspeed=sign. Na głównej osi nie znaleziono tagów turn:lanes, oneway, ronda, sygnalizacji ani potwierdzonych B-16, B-18 i B-20. O01–O15 nie pokazują wyraźnego osobnego pasa skrętu. Znaki, ograniczenia warunkowe, zakazy relacyjne i dopuszczenie HGV pozostają UNVERIFIED. Nie wstawiać STOP z samego kształtu skrzyżowania.

SOURCED [OSM] zebry na osi 783742/595445, 783659/595706 i 783581/595890, dodatkowa na bocznej 783456/595884. Przejazdy z przejściem na bocznych 783739/595465 i 783712/595265. Trzy nieoznaczone 783633/595758, 783760/595461, 783421/595879. Nie malować tam zebr.

SOURCED [OSM] 8 platform w czterech parach. Ładna bez wiat i oświetlenia, Wiatrakowa obie oświetlone, tylko 9118392080 z wiatą, koszem i ławką. Św. Marka 11843650947/948 bez potwierdzonego wyposażenia. Karakule/Las obie z ławką, koszem i rozkładem, bez wiat. ESTIMATED [O01–02, O05, O08–09, O15] przy Ładnej widoczne lokalne poszerzenie, przy lesie krótka utwardzona powierzchnia. Pełne zatoki UNVERIFIED, nie powielać jednego profilu dla ośmiu platform.

## Różnice i pułapki geometrii

- SOURCED [O09, O10, OSM 217586500] Objazdowa na wschód od 783577/596432 wygląda jak ciemny jednolity pas, w PBF sand. ESTIMATED możliwe utwardzenie wlotu. Sprawdzić przed zmianą materiału całej drogi.
- SOURCED [O00–02, OSM 865610268, 986449125, 986449127] boczna Świętego Marka przechodzi z asfaltu w płyty i piasek. Jasny ślad biegnie dalej przy ogrodzeniu także na południe od granicy tagu przy 783821/595309. Koniec płyt UNVERIFIED. Na O02 widać dodatkowe koleiny przez trójkąt gruntu, nie dodawać skrótu do grafu.
- SOURCED [O09–10, OSM 199912487, 1307239885] trójkąt przy Ambrożego z łukowym łącznikiem service. Układ zgodny, nie generować ronda. [6496477, O01–02] przekrój bez oznakowania w 2009 r. nie jest wzorcem dzisiejszego wlotu z zebrą.
- SOURCED [OSM] S 783711,11/595199, N 784266,67/597247. Na W kolejne N od południa 595496 (1413587657), 595783 (Afrodyty), 595879 (Artemidy), 595941 (Ewy), 596435 (1563643226), 596956 (Bagnówka-Kolonia). Na E 595732 (674246605 service), 595810 (41529017 unclassified), 596008, 596151, 596824 i 597154 (track). Nie urywać na granicy miasta.

## Fikcyjne zlecenia

1. **Plac Pod Lasem** — odbiór naczepy, zachodni teren 764576064. SOURCED [OSM, API, O01, gate.png] z 81710303 przy 783736,75/595402,42 na zachód przez 1306805778 do bramy 12102323497 przy 783720,45/595404,68, dalej 1306805777 po kostce. Na zdjęciu lotniczym dwa rzędy naczep. Zjazd przecina ciąg pieszo-rowerowy. ESTIMATED około 5–6 m przewężenia na obrazie (około 40–48 px na powiększeniu ×2, 0,125 m/px), nie jest to pomiar światła otwartej bramy. Od osi do bramy 16,46 m z E/N. Skręt z północy w prawo bliski 90°. Dla ćwiartki okręgu kończącej się najpóźniej w bramie teoretyczny promień toru od osi maksymalnie około 16,5 m, przed uwzględnieniem pasa, ogrodzenia, zwisu i ścinania naczepy. Faktyczny promień i przejezdność UNVERIFIED. Sprawdzić też łamanie toru wewnątrz placu przy 783707/595406.
2. **Hala Srebrna** — dostawa pod halę na tym samym terenie. SOURCED [986449116, 12102323461, 148498764, O01] z osi 783724/595309 przez bramę 783713/595310, około 11 m do bramy. Zdjęcie w okolicy pokazuje zamknięte ogrodzenie. Nie utożsamiać bramy z sąsiednią furtką 12102323460. ESTIMATED mniej miejsca na wyprostowanie zestawu. Wstrzymać.
3. **Skład Płyt** — 686846915, 783940/595239. SOURCED [O00, OSM] jasny plac i składowane elementy za ogrodzeniem. Brak potwierdzonego łącznika service w polu. UNVERIFIED brama, promień i ograniczenia. Szukać wjazdu dalej na południe na sąsiednim kaflu. Bez punktu dostawy do odbioru.

## Wygląd i kamery

SOURCED [148498764, 148498750, 148498712, 148498724, 148498734, 148498713, 148485173] od południa przejść od hal z metalowymi bramami do luźnych domów, następnie pól i lasu. Łączyć starszą dwukondygnacyjną cegłę i drewniane szczyty z jasnymi domami o ciemnych dachach dwuspadowych. Zachować przerwy na łąki, siatki, przewody, szpalery wąskich iglaków i szerokie korony na skraju lasu. Gatunki, modele opraw i szczegóły tarcz znaków UNVERIFIED.

ESTIMATED kamery kontrolne, azymut od północy siatki zgodnie z ruchem wskazówek zegara. Wysokość z terenu i kamery kabiny.

| E | N | ° | cel |
|---:|---:|---:|---|
|783711|595199|7|szew S i hale|
|783724|595309|277|brama hali|
|783737|595402|278|przewężenie placu|
|783742|595445|6|zebra i Ładna|
|783821|595309|162|granica płyt|
|783712|595593|334|pierwsze 30|
|783581|595890|180|Wiatrakowa|
|783574|596166|0|pierzeja i pola|
|783576|596392|4|drugie 30 i Objazdowa|
|783580|596463|345|łącznik Ambrożego|
|783821|596813|43|wejście w las|
|784134|597127|48|przystanki i szew N|

## Runda 2

**16 zdjęć w kaflu, 14 poza nim.** Dodano 7 za północnym szwem i 3 za południowym. Do progu 30 w polu brakuje 14. Daty w manifeście dotyczą zdjęć. Współrzędne Commons przeliczono z WGS84 na E/N, bez korekty GPS. Rakoon [CC0](https://creativecommons.org/publicdomain/zero/1.0/) — osiem podglądów szerokości 960 px. Athantor [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) — dwa oryginały. SHA-256 dotyczy zapisanej wersji. Pliki w tym samym katalogu lokalnym co w rundzie 1.

### Co widać przy wjazdach

Odległości w linii prostej policzono z pozycji zdjęć do punktów z sekcji zleceń. Azymuty poniżej to ustawienia kamer kontrolnych ESTIMATED, nie odczyt EXIF.

| Cel i kamera E/N, azymut | Najbliższe zdjęcie i interpretacja |
|---|---|
| Hala Srebrna 783724/595309, 277° | SOURCED [148498764] 4,7 m od punktu bramy. Pionowe pręty, szeroki pas kostki, czerwony hydrant po prawej stronie kadru. Przy kontroli skrętu uwzględnić słupek i hydrant. |
| Plac Pod Lasem 783737/595402, 278° | Najbliższy kadr [148498764] dzieli od tej bramy 90,4 m. Pokazuje inną halę. UNVERIFIED szerokość, tablice i sposób otwierania. |
| Skład Płyt 783821/595309, 162° | Najbliższy kadr [148498764] jest 239,7 m od punktu placu. [148498767, 148498772] pokazują za szwem bramy z poziomymi profilami i ukośnymi stężeniami. Żadnej nie przypisano do składu. |

SOURCED [148485167, 148485166, 148485169, 148485161] na północnym dojeździe szeroki brukowany podjazd sąsiaduje w sekwencji z otwartą łąką, dalej pojawiają się sztachety i dekoracyjna cegła. [10197656] pokazuje chodnik w zabudowie Karakul w 2010 r. Nie przedłużać go automatycznie do szwu. Na południu [148541793, 148541792] wykorzystać jako wzorzec podszytu i kontrastu oznakowania na tle lasu. Znak przejścia leży poza zakresem kontroli tego kafla. [5343774] to historyczny widok skarp z 2008 r.

### Zasięg kwerendy

Panoramax (api.panoramax.xyz) i Mapillary zwróciły po 0 zdjęć w prostokącie 23.235–23.268 E, 53.145–53.166 N. KartaView /2.0/photo/ zwróciło Restricted access, starsza ścieżka nearby-photos HTTP 404. Flickr CC (4, 5, 9) nie dostarczył w HTML weryfikowalnych pozycji dla Sowlany, Karakule i Bagnowka. Openverse dla Sowlan wskazało dwa pliki Commons, w tym już znane [6496477]. Wynik dla drogi w Karakulach [10197656] również pochodzi z Commons. Bez podwójnego liczenia. Sprawdzono kategorie miejscowości i Commons geosearch (53.15531, 23.25155, 2200 m, także współrzędne dodatkowe). Brak nowego potwierdzenia ograniczeń na Świętego Marka ani legalności wjazdu na place.
