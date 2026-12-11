# Zawady Zachód · rozpoznanie do generatora

**Rozdzielić przejazdy.** Lodowa ścina narożnik SW. Nie prowadzić stamtąd automatycznie do łącznic na E. Oś Osowicze – Sielachowskie przecina kafel niezależnie od Lodowej.

## Materiał i dokładność

EPSG:2180, E/N w metrach, bbox [774923,597247,776971,599295], kotwica [775947,598271]. Karta nr 15 i regions.py są zgodne. ADR 0375 nie znaleziono w tej bazie.

- [osie.csv](osie.csv) — SOURCED © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, podlaskie-261108.osm.pbf. 174 rekordy dróg, węzłów i barier przycięte do bbox, WKT do 0,01 m (zapis, nie dokładność). Liczba oznacza way, prefiks n oznacza node. Bez relacji zakazów skrętu.
- [manifest.csv](manifest.csv) — O01–O30 mają bok 112 m, O31–O38 po 88 m. Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), otwarte dane, art. 40a ust. 2 pkt 1 PGiK. Kadry JPEG z jednej ortofotomapy RGB 0,25 m z 27.05.2024, północ u góry. E/N środka, przy granicy widoczny też sąsiad. SHA-256 trzech TIFF zgodne z Data/SourceManifests/wave-offline-orto-bialystok-zawady-zachod.json. W strefie nakładania arkuszy podano oba adresy.
- C01–C05 — miniatury Commons 500 px, pozycje z geotagów, kierunek UNVERIFIED. Krzysztof Kundzicz (C01) i Kedzio89r (C02–03) na [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), Kedzio89r (C04–05) na [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Tylko referencje. Zdjęcia z lat 2010–14 nie potwierdzają dzisiejszych znaków.
- Luka do 30 niezależnych zdjęć naziemnych wynosi 25. Wyszukiwanie Commons w promieniu 1600 m od 53.178,23.131, pięć zapytań KartaView wzdłuż osi, Panoramax i Mapillary w prostokącie WGS84. Po sprawdzeniu E/N odrzucono sąsiednie trasy, w tym 423 rekordy Mapillary. Lokalny drogi_osie.geojson kończy się na 53.166329° N, poza kaflem.

## Drogi i różnice

| Odcinek | Obserwacja i decyzja |
|---|---|
| W → Osowicze | SOURCED O01–09, 1363868385 → 1363868384 → 1363868380 przez krótsze odcinki. Asfalt, wloty gruntowe, zachować podwójny łuk przy 775640/598564. O35 przy n13428602766 pokazuje dojście, brak czytelnej zebry. Sam crossing nie rozstrzyga malowania. |
| Osowicze → Sielachowskie | SOURCED O10–20, 1363868379 → 1363868377 → 1363868375 → 1363868374, dalej do 1363868392. Pojedyncza jezdnia, chodniki z przerwami przy wjazdach. ESTIMATED 1+1 na osi W–E, bez wyraźnych wydzielonych skrętów. Nie wymuszać ciągłej linii osiowej. |
| Węzeł E | SOURCED O21–22, O37. Skrzyżowanie, bez wyspy ronda. 1220009817 na E przy N 598660,95. Dodatkowy asfalt 268470353 wychodzi na E przy 598704,44. 99900627 schodzi na południe, brak jawnego oneway. 99899724 wjeżdża z E przy 598546,27, 204927487 wyjeżdża na E przy 598539,44. Nie scalać ramion. ESTIMATED po jednym pasie na rozdzielonych ramionach. Minimalny promień okręgu przez trzy kolejne wierzchołki osi 99900627 wynosi 44,37 m przy 776945,72/598556,41. To pomiar polilinii, nie promień skrętu zestawu. |
| Lodowa | SOURCED O23/O38, 145631564 asfalt, lit=yes, maxspeed=40, W 774923/597289,59 → S 774949,16/597247 przez wlot Sopelkowej 707112751 z kostki. ESTIMATED 1+1. O24 pokazuje roboty, nie rozciągać kostki na 1463923638 (sand). |
| Drogi lokalne | SOURCED 562326338 i 562326330 sand, O25–26/O34. Na południu 562326330 zwęża się wizualnie do śladu. 562326328 sand pod koronami O33, 562326331 service/sand przy żywopłocie O32. Ciągłej szerokości dla auta nie potwierdzono. O29 przy 562327324 pokazuje gruntowe rozwidlenie. Nie poszerzać do standardu asfaltu. |
| Północ | SOURCED na N 599295 droga trawiasta 616266879 przy E 774960,10 oraz ścieżki 761284580 i 761268696 przy E 775080,69 i 776394,83. Bez tranzytu. |

SOURCED Próba spójności na wspólnych wierzchołkach WKT bez kierunkowości dla tertiary, trunk_link, unclassified, residential, service i living_street. Z zachodniego końca Lodowej osiągalnych 17 wierzchołków, maks. N 597289,59. Brak dojścia do 1363868385 w polu. To test geometrii, bez routingu po sąsiadach.

SOURCED Dziesięć bus_stop w pięciu parach przy O03, O08, O13, O16 i O19–20. Wszystkie mają lit=yes, shelter/bench/bin=no i rozkład. O36 widać poszerzenie przy południowej krawędzi. Funkcja zatoki UNVERIFIED, nie powielać na wszystkich przystankach. Brak tagów lanes, turn:lanes, junction, hgv, maxweight, maxheight, maxwidth oraz węzłów sygnalizacji w wyciągu. UNVERIFIED sygnalizacja terenowa, B-16/B-18/B-20, STOP, warunki czasowe i pasy skrętne. Nie traktować braku tagów jako zgody na przejazd.

## Sceneria i dostawy

SOURCED C01–04, O05–12, O16–20. Przeplatać zieloną siatkę, murowane słupki i pełne segmenty. Jasne i żółte ściany, czerwone dachy spadziste obok grafitowych wielospadowych. C05 pokazuje jasny szczyt i okno poddasza. ESTIMATED parter z poddaszem jako wariant, bez przypisywania kondygnacji całemu osiedlu. Duże korony liściaste, rzędy stożkowych iglaków, trawiaste i piaszczyste pobocza. Gatunki UNVERIFIED. Przewody nad drogą i oprawy na wysięgnikach C01. Wyróżnik Osowicz to platforma gniazda na słupie C04, n3004967957 przy 775238/598571.

- **Fikcyjny „Bieżnik Północ”** — SOURCED serwis 314141327, O17/O31. Od 1363868374 wjazd na północny zachód 776539,33/598593,78 przez 1226453950, kostka, parking_aisle do 776514,45/598675,49. Samochody zwężają plac. UNVERIFIED światło bramy, łuk wjazdu, cofanie, nośność i prawo dostępu. Wyłączyć z losowania dla naczepy.
- **Fikcyjny „Skład nad Łąką”** — ESTIMATED jedynie scenariusz budowy przy O04/O35. Otwarty jasny teren po SE osi przy 775183/598511, konflikt z przejściem. Brak potwierdzonej bramy i funkcji magazynowej. Pozostawić jako tło. Nie ma zatwierdzonego zlecenia.

## Kamery ESTIMATED

Azymuty robocze od północy siatki zgodnie z ruchem zegara. Wysokość z przyszłej sceny.

| E | N | ° | Cel |
|---:|---:|---:|---|
|774940|597263|148|Lodowa, szew S O38|
|775098|598428|45|przystanki i przejście O03–04|
|775520|598599|99|łuk O08–09|
|776412|598607|96|przystanki i dojazd O16–17|
|776539|598594|340|parking O31|
|776913|598645|165|łącznica O21–22|
|776958|598547|92|rozjazd na granicy O22|
