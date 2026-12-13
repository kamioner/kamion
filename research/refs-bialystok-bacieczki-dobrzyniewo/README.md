# Królewska – Dobrzyniewska | referencje do generatora

**Decyzja robocza** — zachować obie przeprawy jako osobne obiekty. Na południowej zatrzymać automatyczny odbiór ruchu dwukierunkowego. Nie kierować zwykłych tras przez bramę oczyszczalni.

## Materiał i granice

SOURCED [tools/worldgen/regions.py, ADR 0379 przywołany w karcie, brak pliku ADR w gałęzi] EPSG:2180, E/N 770827–772875 / 597247–599295. [Osie](osie.csv) to przycięte WKT z tagami w kolejności OSM, w tym punkty i ogrodzenia. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, podlaskie-261108.osm.pbf. Wyciąg nie obejmuje relacji zakazów skrętu. Miejskie drogi_osie.geojson po transformacji z WGS84 dały 0 przecięć z polem.

[Manifest](manifest.csv) obejmuje 9 pomniejszonych fotografii Commons z lat 2008–2014 (licencje i autorzy per plik, GPS według metadanych, kierunki nieznane) oraz 24 wycinki lotnicze ze wspólnego nalotu. Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), 27.05.2024, 0,25 m/px, 120 × 120 m na wycinek, środki w metrach, część kadrów obejmuje sąsiedni teren. Adresy arkuszy oddziela spacja. Panoramax i KartaView w wykonanych zapytaniach nie dostarczyły zdjęć. Brakuje 21 ujęć do 30 niezależnych zdjęć naziemnych. Materiał do oglądania, bez przenoszenia zdjęć i marek do gry.

## Ruch i różnice źródeł

| Odcinek | SOURCED [OSM way, kadry] | Wniosek |
|---|---|---|
| Królewska 260806577 | O01–08, asfalt, 2 pasy. O05 pokazuje przesunięte wloty, O08 zebrę przy parkingu. | ESTIMATED 1+1. Zachować przesunięcie, nie łączyć w symetryczny krzyż. |
| Pogodna 99899791 | O18–21, O05, asfalt, 2 pasy, łuk na zachód przy wlocie na Królewską | ESTIMATED 1+1. Nie prostować narożnika. |
| Most 202116315 | O09, długość osi 26,2 m, OSM podaje kamień polny i brak linii. Dalej 903821417 asfalt 2 pasy. | UNVERIFIED liczba pasów na samym moście i materiał z obrazu. Jasne krawędzie nie przesądzają o liniach. |
| 202116317 | O10–15, asfalt 2 pasy, osobny ciąg pieszy, bez pobocza wg tagów. O11–14 pokazują przerywaną oś i zjazdy polne. | ESTIMATED 1+1. Zostawić otwarte łąki i przerwy w zieleni. |
| 903821416 → most 76084099 → Dobrzyniewska 903821418 | O15–17, asfalt, łącznie 143,6 m, z tego 45,5 m mostu. PBF podaje 1 pas i alternating. | O16 pokazuje zanik oznakowania osi na przeprawie, nie rozstrzyga sterowania. Nie kopiować linii z dojazdu. |
| Dobrzyniewska 1393121148 | O17, asfalt, osobny chodnik, brak lanes. Widoczna linia osi na dojeździe. | ESTIMATED 1+1 do zwężenia. |

**Rozbieżność czasowa.** SOURCED [API OSM](https://api.openstreetmap.org/api/0.6/ways.json?ways=76084099,903821416,903821418,222579338,1184606626,202116315) — 20.11.2026 wersje 5/17/5 w kolejności przejazdu usuwają alternating i informację o budowie, zachowują lanes=1. Data otwarcia 01.08.2026 w PBF nie dowodzi oddania drugiego pasa. ORTO jest starsze od obu zapisów. UNVERIFIED obecne pierwszeństwo i sygnalizacja. Nie znaleziono jednoznacznego przesunięcia osi względem zdjęć w oglądanych kadrach, sprawdzenie wizualne bez pomiaru błędu.

SOURCED [osie.csv, O05/O08/O20] STOP na Pogodnej od strony północno-wschodniej (14067837829) i obu wlotach Spacerowej (14067837830 od zachodu, 9831303783 od wschodu). ESTIMATED odpowiednik B-20. Przejścia Pogodna 771386/598820, Królewska 771375/598795 i 771489/598477. Tylko ostatnie ma tag zebra. Przystanki 1683/1682 przy O02, 1685 na północ od O05, 1684 przy O06, 1687 przy O08. Nie generować zatok z samego punktu przystanku.

UNVERIFIED zatoki, B-16, B-18 i legalność przejazdu zestawu. Na 76084099 maxweight:signed=no nie określa nośności. W wyciągu głównych osi brak potwierdzenia rond, sygnalizatorów, stałej jednokierunkowości i wydzielonych skrętów. O04–08 i O20 nie pokazują wysp ronda ani wyraźnych kieszeni skrętnych.

## Zlecenia i wygląd

* SOURCED [207645613, O22–23] „Obieg” — 3132,3 m² przecięcia poligonu z polem. Od południa beton 1184606626, w prawo przy 772843/597326 na prywatny 222579338, brama 2178992741 na 772862/597320, dalej wschodni szew. Odległość bramy od osi betonu 18,9 m. Od północy 1070643124 ma słabą nawierzchnię zagęszczoną. API potwierdza private. Korony zasłaniają bramę. UNVERIFIED światło, promień i miejsce zawracania. Wymaga zgody na wjazd w scenariuszu oraz sprawdzenia obwiedni zestawu na sąsiednim kaflu.
* ESTIMATED [O06, 34608273] „Trzy Wrota” — plac na wschód od Królewskiej, dojazd od zachodu przy północnej krawędzi placu. Zdjęcie warsztatu jako wzór ażurowej bramy i płyt, tożsamość obiektów UNVERIFIED. Sprawdzić zaparkowane pojazdy i cofanie. [O08] „Spiżarnia” — alternatywny rozładunek od północy parkingu, na zachód od osi przy zebrze. UNVERIFIED dostęp, ograniczenia i geometria dla ciężarówki w obu miejscach.
* SOURCED [11392342, 11392345, 7451024, 34608321, 34608392] jasny tynk, beż i szarość, dachy czerwone i grafitowe, sztachety i siatki, chodniki z kostki, pojedyncze oprawy na wysięgnikach i przewody. ESTIMATED parter z poddaszem lub dwie kondygnacje, dachy dwu- i wielospadowe. Mieszać drzewa liściaste z rzędami iglaków przy ogrodzeniach, gatunki UNVERIFIED. [5343902, 8405936, 21353997] jaz z zielonymi zastawkami, zakole z łąkami i odległa wieża. Nie lokować wieży w punkcie fotografa.

## Kamery kontrolne

ESTIMATED kierunki w stopniach od północy siatki zgodnie z ruchem zegara. Punkty SOURCED [osie.csv], do ustawienia po odczycie NMT.

| E | N | ° | Cel |
|---:|---:|---:|---|
|771117.57|599295|150|Królewska od N|
|771543.14|599295|180|Pogodna od N|
|771508|598950|90|STOP na Spacerowej|
|771386|598820|249|wlot Pogodnej|
|771489|598477|165|zebra i parking|
|771531|598335|180|północna przeprawa|
|771513|597430|181|zwężenie|
|771509.03|597247|1|szew Knyszyńskiej|
|772843|597326|107|brama prywatna|
|772875|598963.82|270|Spacerowa do Bacieczek Północ|
|770827|599213.43|9|Turkusowa przy DK65-02|

SOURCED [osie.csv] Dodatkowo na W drogi polne na N 598919,58 / 598061,20 / 597864,42. Na E drogi polne 598350,48 / 598282,18 i dwukrotne przecięcie 793394396 na 597469,57 oraz 597571,60. Nie scalać tych dwóch węzłów.
