# Starosielce Zachód i Krupniki

**Najpierw sprawdzić w symulatorze skręt z Elewatorskiej w Techniczną.** Z trzech wskazanych terenów tylko dla 215126997 widać długi dojazd ulicą wewnątrz poligonu bez jawnego zakazu w wyciągu. Przejezdność zestawu i dostęp do konkretnych bram pozostają UNVERIFIED.

## Jak czytać pakiet

SOURCED [tools/worldgen/regions.py, karta S25] E/N w metrach EPSG:2180, pole 770827–772875 × 591103–593151. ADR 0369 nieodnaleziony w tej rewizji. Poniższe numery dróg i węzłów odnoszą się do [OSM](https://www.openstreetmap.org/copyright), © OpenStreetMap contributors, ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf.

- [drogi.csv](drogi.csv) zawiera 371 przecinających pole linii highway poza footway, path, cycleway, steps i crossing. Obejmuje też np. tory ruchu parkingowego i inne klasy bez gwarancji przejazdu. Długość przycięta, końce całego way w kierunku digitalizacji. Brak wartości oznacza brak tagu. [relacje.csv](relacje.csv) obejmuje 8 zakazów lewoskrętu, 5 zawracania i 4 nakazy jazdy prosto powiązane z tymi liniami. Zachować from/via/to.
- [punkty.csv](punkty.csv) zawiera 165 węzłów, w tym 62 highway=crossing (także podzielone przejścia i przecięcia dróg rowerowych), 4 traffic_signals, 16 bus_stop i 24 street_lamp. Nie mnożyć zebr przez liczbę węzłów. Brak maxweight, maxheight, maxwidth, maxaxleload i hgv w wyciągu. B-16, B-18 i lokalne tablice wyjątków UNVERIFIED. Trzy węzły stop to przesłanki dla B-20, wygląd tarcz UNVERIFIED.
- [manifest.csv](manifest.csv) to osobny katalog zdjęć. M01–32 © picturehoover, Mapillary, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), 28.06.2020, pliki poza Git w Data/raw/refs/refs-bialystok-starosielce-zachod pod numerem pKey.jpg. Surowe compass_angle ma niepotwierdzony układ odniesienia. Kurs ESTIMATED z różnic E/N sąsiadów w sekwencji, na końcach jednostronny. Np. M20 ma 163° z czujnika i 277° z toru. Nie kopiować kompasu do kamery. Nie łączyć bazy zdjęć z OSM.
- O01–20 to obejrzane wycinki lotnicze, po 160 × 160 m, północ siatkowa u góry, środek w manifeście. Źródło danych GUGiK (geoportal.gov.pl), [WMS](https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/StandardResolution) 1.1.1 GetMap Raster, EPSG:2180, image/jpeg, 4096² na ćwiartkę 1024 m, pobrano 11–12.12.2026, data nalotu UNVERIFIED. Surowe 1–4.jpg kolejno NE, NW, SW, SE w tym samym katalogu poza Git. Tylko referencja, bez tekstur, marek i logotypów. LEGAL_REVIEW_REQUIRED według docs/LICENSES.md.
- Lokalna kopia bialystok-open-data dała 0 przecięć w 11 GeoJSON po transformacji z WGS84. KartaView i Panoramax nie zwróciły zdjęć w sprawdzonym oknie. Mapillary dało 32 z 42 punktów wewnątrz pola, tylko jeden przejazd Lipowa–Kruszewska. Pozostałe osie mają pokrycie lotnicze. Aktualność znaków i elewacji poza przejazdem UNVERIFIED.

## Ulice i różnice do uwzględnienia

SOURCED [OSM według wskazanych way, Oxx z manifestu]. Pasy szacowane ze zdjęcia oznaczono ESTIMATED. Kierunki według północy siatkowej.

| Oś | Geometria i reguły | Odczyt zdjęć i konsekwencje |
|---|---|---|
| Lipowa | 815561371 dwa pasy, 50 km/h. 1442323685 bez lanes. 1075027146 do ronda, 969813861 z ronda. | O12 i M01–15 pokazują wąski przekrój bez osi na części ulicy, słupy z wysięgnikiem, zjazdy gruntowe i zebrę M09. Przy O12 widoczny obiekt przy krawędzi, funkcja wiaty UNVERIFIED. |
| Kruszewska | 195984793 dwa pasy, rondo 30 km/h m.in. 1236410008. Wloty rozdzielone, od zachodu 1075027142, od wschodu 1075027145. | O01 potwierdza jedno pasmo wokół zielonej wyspy z azylami. M17–18 sprzed przebudowy, nie odtwarzać dawnego wlotu. 815561369 bez lanes, O14 ESTIMATED 1+1 z wyniesionym przejściem 13684306646. O19 i M29–32 pokazują przeprawę i bariery. |
| Szmaragdowa | 1178787077 do ronda, 1075027143 od ronda. 37783568, 656703127 i 656703129 asfalt, lit=yes, 50, brak lanes. | O01/O13/O10 ESTIMATED 1+1. Cień drzew utrudnia potwierdzenie ciągłości obu chodników przy 37783568. STOP 6151355484 i 6151356185 na drogach poprzecznych 815561368 i 378302110. |
| Popiełuszki | 345701669 od szwu E bez lanes. Na światłach od E 188199670 i od W 188199673 po dwa pasy, lewo oraz prosto/prawo. Wyjazd na W 691832458 jeden, na E 285141716 dwa. | O02 potwierdza wyspy, zebry i asymetrię. O15 zachować poszerzenie przy 772405/592620, od W 1469301926 lewo i prosto, od E 1469301927 prosto i prawo. O04 nie mylić sąsiedniego wlotu Nowosielskiej z bramą. |
| Elewatorska | 793201202 bez lanes, O06/O08 ESTIMATED 1+1. 215126866 na N, 215126863 i 263565974 na S, ostatni dwa pasy lewo oraz prosto/prawo. | O06 i O08 pokazują boczne poszerzenia z postojem aut i ciężarówek. Nie generować dodatkowego pasa ruchu. O07 pętla przy boiskach, 248110007 i 671319899 access=no z wyjątkami foot i psv. |
| Nowosielska | 217516549 na N lewo/prosto oraz prawo, 217516547 na S. 1368144924 trzy pasy. 236641644 dwa pasy do szwu E. | O03 rondo Obłockiego ma jasny środek, OSM mini z przejezdną wyspą. Zachować cztery wyloty z only_straight_on, także Francuską. O09 wiaty według 6041535188 i 6041535252, kształt zatok UNVERIFIED. O20 kontrola łuku. |
| Wodociągowa | 196782691 asfalt bez liczby pasów i limitu. Brak jawnego oneway. | O11 ESTIMATED 1+1 bez wyraźnej osi. Przystanki 13513001671 i 13513001673 bez wiat, brak podstaw do automatycznego poszerzenia. |

O02 światła 4362091170/71/72/75 na czterech ramionach jednego skrzyżowania. Fazy UNVERIFIED. Najważniejsze luki względem rastra dotyczą liczby pasów, poszerzeń i geometrii placów. Nie stwierdzono pewnej sprzeczności kierunków OSM z ortofoto. Pojedynczy nalot nie potwierdza kierunku prawnego.

## Zlecenia i promienie

Nazwy robocze fikcyjne. SOURCED [PBF, geometria przecięcia linii z poligonami, O04–08, O16–18]. Promienie ESTIMATED dotyczą widocznej krawędzi. Dla każdego podano trzy piksele od lewego górnego rogu wycinka, R = abc/(4 × pole trójkąta) × 0,25 m/px. Rozmycie i cienie ograniczają dokładność. Promień toru osi pojazdu, skrajnia, zgoda na wjazd oraz możliwość zawracania UNVERIFIED dla wszystkich trzech.

1. **Skład Północny, 215126997.** Z Elewatorskiej 793201202 na zachód w Techniczną 208193919 przy 772593/592883. O06, narożnik NW około 5 m [(310,313),(308,325),(296,335)]. Około 424 m osi w poligonie. STOP 10771309674 przy wyjeździe na wschód. Do próby rozładunku zbadać boczny 248109981 od 772230/592840, parking_aisle. O18 pokazuje place i składowanie dalej na wschód. Prywatne wjazdy 1158220309 i 1158220310 z Popiełuszki mają bramy 772324/592642 i 772354/592639, leżą poza tym poligonem. Nie prowadzić nimi skrótu.
2. **Plac Pod Torami, 196784131.** O04 od Popiełuszki 772118/592649 na N po 196784107, dirt, około 84 m wewnątrz. Zachodnia krawędź około 5 m [(304,420),(300,430),(287,437)]. Widoczny skład i zwężenie. Ślepy koniec przy 772123/592742, brak węzła gate na way. Wstrzymać zlecenie do sprawdzenia manewru cofania i bramy.
3. **Silosy Wschodnie, 339398420.** O08/O17 widać ciężarówki i utwardzony plac. Od ulicy oddziela go pas zieleni. 188197157 przy 772556/593021 prowadzi na zachód. 248109974 kończy się przed poligonem. Tylko 248109985 przecina wnętrze z analizowanych dróg, od północnego szwu, bez potwierdzenia połączenia z placem. O16 bramy 3148881299/300 i 3465808562 bez przypisania do linii w wyciągu. Wewnętrzny łuk O17 około 11 m [(185,541),(190,510),(207,494)]. Promień wlotu z ulicy nie do ustalenia. Zablokować ofertę do weryfikacji od Porosłów.

## Zabudowa i roślinność

SOURCED [GUGiK BDOT10k OT_BUBD_A, powiaty 2002 i 2061, lokalne GPKG w Data/raw/gugik/bdot10k-*, [budynki.csv](budynki.csv)]. Wybór według środka obwiedni RTree w polu, identyfikator lokalny z powiatem. Spośród 1740 obiektów 1284 mieszkalne, z nich 975 dwukondygnacyjnych, 167 jednokondygnacyjnych, 124 trzykondygnacyjne. Zachować dominantę mieszkalną 2061/25430 o 12 kondygnacjach przy 772685/592503. W grupie magazynów, silosów i zbiorników wszystkie 46 bez kondygnacji. Nie podstawiać zera.

SOURCED [O01/O12/O13/M01–16] domy z połaciami grafitowymi i ceglastymi, jasne ściany, ciemne płoty, skrzynki i pojemniki przy wjazdach. M19–20 różowy tynk i żółta barierka to akcenty lokalne. M02/M03/M13 ESTIMATED brzoza i świerk, gatunki UNVERIFIED. Zmieniać rytm od strzyżonych iglaków i zwartych koron przy posesjach po otwarte wysokie trawy M25–28. O05/O15/O17 hale o szerokich jasnych dachach, ciemniejsze przybudówki, panele i silosy. Nie kopiować szyldów.

## Kamery

[kamery.csv](kamery.csv) zawiera punkty kontrolne na podstawie karty i OSM. Azymuty ESTIMATED od północy siatkowej zgodnie z ruchem wskazówek zegara. Punkty osi wymagają przesunięcia na właściwy pas i wyznaczenia Z przed renderem.
