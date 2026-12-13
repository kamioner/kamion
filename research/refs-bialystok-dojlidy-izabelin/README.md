# Dojlidy / Izabelin — karta referencyjna

**Rekomendacja ESTIMATED** — kafel przejazdowy. Zachować dwa niezależne ciągi. Mickiewicza łączy północ ze wschodem. Z Olmont przez Sosnową jedzie się do Olmonckiej. Nie domykać między nimi trasy przez las ani pętlę autobusową.

## Jak czytać dane

SOURCED [regions.py, karta S25] — EPSG:2180 E/N, prostokąt 779019–781067 × 587007–589055, kotwica 780043/588031. [osm.csv](osm.csv) zawiera 175 wybranych obiektów z Data/raw/osm/podlaskie-261108.osm.pbf, w tym 11 ways tertiary. Geometria liniowa przycięta do prostokąta, dokładność zapisu 0,01 m nie oznacza dokładności pomiaru. Obrysy terenów są liniami. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Identyfikatory poniżej odnoszą się do tego wyciągu.

SOURCED [manifest.csv](manifest.csv) — źródło danych [GUGiK](https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/). G01–36 to wycinki 112 × 112 m, środki E/N, częściowo nachodzące na siebie. Pliki ID.jpg w Data/raw/refs/refs-bialystok-dojlidy-izabelin/. Nazwy TIFF odnoszą się do Data/raw/gugik/gugik-orto-2024-rgb-0p25-bialystok-dojlidy/. Dla pozostałych podano pełne żądanie WMS, rok nalotu UNVERIFIED. Wyłącznie pomiary i QA, bez kopiowania tekstur. Podgląd map.jpg pokazuje osie tertiary na żółto, pozostałe highway na turkusowo, w tym drogi planowane. Arkusz sheet.jpg ma kolejność wierszami od G01. Kopie Commons wyłącznie poglądowe, pomniejszone, autor i licencja przy każdym rekordzie ([BY](https://creativecommons.org/licenses/by/3.0/), [BY-SA](https://creativecommons.org/licenses/by-sa/3.0/)).

## Przekroje i szwy

| Ciąg | SOURCED [OSM] | Porównanie z ortofoto i decyzja |
|---|---|---|
| Mickiewicza N 780699,99/589055 → E 781067/588332,80 | 977514050 przez pierwsze 16,4 m od N ma 50 km/h, następnie 977514049 ma 70. Oba asfalt, 2 pasy, lit=yes, osobny chodnik, bicycle=use_sidepath | G19–24 jedna prosta jezdnia w cieniu koron. ESTIMATED 1+1. Nie rozszerzać o pasy skrętu. Zachować równoległy ciąg, sprawdzić rozdział pieszych i rowerów. |
| Olmonty W 779019/587946,30 | 1390698138 asfalt 47,2 m, 210218195 kostka 1079,0 m | G01–08 jasna jezdnia, gęste wjazdy przechodzą w otwarte pola. Granica materiałów przy 779066/587953 UNVERIFIED wizualnie. Leśna i Chabrowa mają po parze przystanków. |
| Sosnowa | 208413727 kostka 102,4 m, od 780182/588213 asfalt 623133913, 1363830115, 843987979, 843987981, 347902061 | G09–16 skraj lasu po północnej stronie, domy głównie od południa. G35 na 347902061 minimalny lokalny promień osi ESTIMATED 16,0 m w pobliżu 780900/588152, okrąg przez trzy kolejne wierzchołki PBF. Nie jest to promień krawężnika ani test zestawu. |
| Olmoncka E 781067/588000,10 | 208415200 asfalt, 30 km/h. Od 780978/587960 na południe 208415204 Sosnowa residential dirt | G17–18 łuk prowadzi na wschód. Zachować południową odnogę niższej klasy. |
| S 587007 | E 779454,65 bez nazwy 538823813, 779636,25 Leśna 450014333, 780485,69 Chabrowa 1390698155 | Wszystkie track. Nie wyznaczać tędy przejazdu zestawu bez dodatkowego odbioru. |

SOURCED [OSM, G03, G08, G14–15] — 7 bus_stop. Pętla od 780867/588145 przez 780846/588158 do 780820/588139 ma access=no, bus=yes, oneway:bus=yes na 759006733 i 843987980. Wyłączyć z grafu ciężarówek. Przy Leśnej i Chabrowej nie rozpoznano jednoznacznych wydzielonych zatok. Przy Wrzosowej zachować oddzielne punkty przy osi oraz przystanek na pętli.

ESTIMATED [G01–18] — poza Mickiewicza modelować pojedynczą jezdnię z ruchem w obu kierunkach, roboczo 1+1 bez wymuszania linii środkowej. UNVERIFIED liczba pasów, zatoki i pierwszeństwo. W wyciągu głównych osi brak lanes poza Mickiewicza, turn:lanes, oneway, ronda, sygnalizacji, oznaczonych przejść, B-16, B-18 i B-20. Skan relacji restriction z członkiem way z wyciągu bez trafień. Na ortofoto nie rozpoznano ronda, zebr ani dodatkowych pasów. Znaki pionowe i dopuszczenie HGV pozostają UNVERIFIED.

## Różnice wymagające kontroli

- G17–18 pokazują płynny łuk na przejściu 347902061 → 208415200. OSM łączy proste w jednym punkcie z drogą gruntową. ESTIMATED zaokrąglić tor jazdy bez przesuwania węzła topologicznego.
- G33 i map.jpg pokazują przerwę w ogrodzeniu i ślad w stronę podwórza przy Leśnej. W OSM brak osobnej osi wjazdu. G34 pokazuje dodatkowe jasne ślady na zachód od pojedynczego driveway 1390698171. UNVERIFIED trwałość i dostępność obu zjazdów.
- G28 pokazuje pole z pojedynczym budynkiem, w okolicy OSM ma construction Pozytywna 1447651657 i Spontaniczna 494769296. Nie traktować planów jako ukończonej sieci. Różne daty zdjęć mogą tłumaczyć różnice. Brak podstaw do korekty materiału nawierzchni wyłącznie na podstawie jasności rastra.

## Fikcyjne zlecenia — oba wstrzymane

1. **Skład Pod Jodłą** [G03, G36, G27, G33]. Od Olmont na południe w Leśną 208413718 (unpaved), potem na wschód przez potencjalną przerwę około 779480/587440 ESTIMATED. Równoległe wydłużone budynki, plac i okrągły obrys wewnątrz. Funkcja gospodarcza ESTIMATED. Sprawdzić możliwość wyjazdu przodem między obrysem a zabudową.
2. **Plac Łąkowy** [G08, G34]. Od Olmont przy 779954/588064 w gruntowy driveway 1390698171 na północny zachód, plac po zachodniej stronie. Widoczne pojazdy i odsłonięty grunt. Możliwe zaplecze budowy ESTIMATED. Nie zakładać stałej bazy.

UNVERIFIED dla obu — zgoda, światło bramy, nacisk, nośność, wysokość, promień wjazdu i obwiednia naczepy. Brak geometrii narożników do wiarygodnego pomiaru promienia. Oddzielne bramy OSM 2450357415 i 2450355240 przy Sosnowej (780793/588139 i 780842/588130) nie potwierdzają wjazdu na żaden z placów.

## Charakter miejsca i braki

SOURCED [G01–07, G25–32] — długie ogrody, dachy czerwone, brunatne i grafitowe, wielospadowe bryły obok prostych dwuspadowych, przejście od zwartej wsi do domów na odkrytym gruncie. Zachować przerwy między grupami domów. Na Mickiewicza zwarte korony i głęboki cień, przy polach pojedyncze drzewa i pasy zieleni. Commons 10340653–54 około 20 m na zachód od granicy pokazują ciemne drewno, kremową okładzinę, kapliczkę, płoty i przewody. 10603371 około 44 m na wschód pokazuje łukowe wysięgniki i równoległą utwardzoną drogę. To kontekst z 2010 r. Nie przenosić kapliczki na kafel.

UNVERIFIED kondygnacje, kolory ścian wewnątrz bbox, gatunki, modele lamp, oznakowanie i aktualne funkcje budynków. Brak potwierdzonego dużego zakładu, marketu lub kościoła. Lokalny drogi_osie.geojson obejmuje północniejszy obszar (od 53,149357° N). Mapillary zwróciło 7 pozycji w prostokącie WGS84, wszystkie poza wycinkiem 2180. Panoramax bez wyników, KartaView ograniczyło dostęp. Commons w promieniu 1600 m od 53,084 N 23,183 E bez pozycji wewnętrznych. Cel 30 zdjęć ulicznych pozostaje otwarty.

## Kamery ESTIMATED

E/N zaokrąglone do metra, azymut od północy siatki zgodnie z ruchem wskazówek zegara. Punkty na połowie długości przyciętych ways, kierunek cięciwy 45–55%. Przed renderem przesunąć na pas i pobrać Z z NMT.

| E | N | ° | Kontrola |
|---:|---:|---:|---|
|780704|589048|153|zmiana limitu od Dojlid|
|780887|588687|153|cień i pobocze Mickiewicza|
|779042|587950|262|zachodni szew|
|779601|587991|261|wjazdy Olmont|
|780146|588179|36|łuk pod lasem|
|780474|588189|96|skraj koron|
|780795|588143|99|Wrzosowa i bramy|
|780844|588138|87|pętla i ciasny zakręt|
|780937|588074|156|dojazd do Olmonckiej|
|781022|587980|246|wjazd od Dojlid Górnych|
