# Karakule · dw676-suprasl-03

Priorytetem jest przejazd DW676 z zachodu na północ. Karakule to osobna oś północ–południe. Nie łączyć obu dróg skrótem przez las i cmentarz. Zlecenie ciężarowe pozostaje **UNVERIFIED**.

## Podstawa i zakres

- SOURCED [regions.py, karta] EPSG:2180 E/N 783115–785163 / 597247–599295. Rejestr i region.yaml podają 2002 jako podstawowy, karta 2061. Zachować oba powiaty. ADR 0385 nie znaleziono w tej gałęzi.
- SOURCED [osm.csv](osm.csv) · © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. [Zapytanie map](https://api.openstreetmap.org/api/0.6/map.json?bbox=23.237,53.163,23.270,53.184) z 11.12.2026. Wybrano drogi, węzły transportowe, bariery i obiekty gospodarcze, przycięto do bbox. WKT zachowuje kierunek way. Nie jest to graf do routingu. Liczby z karty dotyczą innego wycinka i przypiętego PBF.
- SOURCED [GUGiK](https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/) · arkusze 2024 z gugik-orto-2024-rgb-0p25-d67-etap4. [A0](../../artifacts/research-dw676-suprasl-03-s25/A0.png) i [A1](../../artifacts/research-dw676-suprasl-03-s25/A1.png) z 81427_1393379_N-34-107-A-d-4-4, A2–A4 z 81427_1393408_N-34-107-B-c-3-3. Północ u góry, 0,25 m/px. Turkus oznacza linie OSM, żółte okręgi węzły. Przegląd całego pola dodatkowo w WMS StandardResolution Raster, 4096², rok nalotu WMS UNVERIFIED.
- [Manifest](manifest.csv) obejmuje miniatury Commons bez przeróbek. Współrzędne z geosearch przeliczono z WGS84. Powtarzające się GPS F24–27 nie identyfikują parceli. Brak potwierdzonego azymutu. 27 zdjęć z osi Karakule, F12 przy Kościelnej i F28–29 na DW676. Brak osobnego zdjęcia ulicznego Wasilkowskiej. Kadry są referencją, pozostawić poza zasobami gry. Nie kopiować szyldów, numerów ani reklam.

## Układ dróg i różnice

SOURCED [osm.csv, A0, F29] Rondo czterowlotowe o jednym pasie, ruch przeciwny do wskazówek zegara (m.in. 518601629). Zachować pierścień z kostki, wyspy rozdzielające i osobny przebieg Supraślskiej 518628309 po zachodniej stronie, z limitem 30 km/h. Nie tworzyć piątego wlotu. Prędkości niżej to tagi OSM w km/h.

| Oś | Geometria do odtworzenia |
|---|---|
| DW676 od zachodu | 518601635 → 674080040 → 674080041, 2 → 2 → 1 pas, 70. Na środkowym odcinku literalne turn:lanes „slight_right\|”. A0 pokazuje klin i zwężenie. Oddzielny prawoskręt omijający rondo UNVERIFIED. Powrót 672186802 → 674080046, 2 pasy, 70. Oświetlenie lit=yes na dojeździe. |
| DW676 ku północnemu wschodowi | Wyjazd 518601631 → 672186803, 1 → 2 pasy przy 50. Wjazd 640897811 → 1450032547 po jednym przy 50. Dalej 350968544, jedna jezdnia 2 pasy łącznie, 70, osobne ciągi rowerowe. Krótki drugi pas 672186803 nieczytelny na A0, nie przedłużać na szew. |
| Wasilkowska | Od ronda 217595686, do ronda 518601632, po jednym pasie, 40. Dalej 674080049 i 674080048, 60 → 90 ku północy. ESTIMATED [A0] 1+1 po połączeniu, brak lanes. |
| Kościelna | Wyjazd 672186801 → 759034476, powrót 759034477, po jednym pasie. Dalej 217595684 → 536019236 do bram. Przystanki przy cmentarzu, wiata według node 5193560916. |
| Karakule | Od południa 305071598 → 1455524940 → 1455524941 → 1455524942 → 81710297, odpowiednio 90/90/50/30/brak tagu. Nie przenosić 30 na całą wieś. ESTIMATED [F03, F10, F20, A2–4] jedna jezdnia 1+1 bez wydzielonych skrętów. |
| Boczne | Bagnowska 199912512 i 453387853 oraz Turowska 199912444 i 703422483 mają sand. Liliowa 1035755189 to living_street z kostką. 199912474 to asfaltowa droga serwisowa. |

SOURCED [OSM, relacje z odpowiedzi map] Zachować zakaz zawracania 19826926 z 672186803 na 640897811 oraz zakazy lewoskrętu 19826927 z 217595686 na 518601632 i 19826928 z 759034476 na 759034477.

- SOURCED [A0] Osiem węzłów crossing wokół ronda odpowiada czterem przekroczeniom przez wyspy. Nie generować ośmiu niezależnych zebr. Na północno-wschodnim ramieniu widoczne poszerzenie przy krawędzi, funkcja zatoki UNVERIFIED. Przystanek 6044555569 bez wiaty wg OSM.
- SOURCED [A2, 13019359730] Przy 784665/598582 OSM podaje wyniesioną zebrę bez sygnalizacji i azylu. Na ortofoto 2024 pasy nieczytelne. Zachować tagi do nowszej kontroli. A2 pokazuje też dojazd do sklepu poza liniami drogowymi. Nie dopisywać publicznej ulicy.
- SOURCED [A3–4] Trzy pary przystanków Karakule na N 597890/597916, 598362/598422 i 598886/598992. Na A3 i A4 przy skrajnych parach nie widać jednoznacznego wydzielenia zatok. Środkowa para UNVERIFIED. Nie tworzyć zatok automatycznie.
- UNVERIFIED [osm.csv] Brak węzłów traffic_signals i stop oraz potwierdzenia B-16, B-18, B-20 na badanych osiach. Z powietrza nie można rozstrzygnąć treści znaków. Brak tagów nie potwierdza dopuszczenia ciężarówek.

## Miejsca i wygląd

**ESTIMATED [A1] „Skład Pod Lasem”**. Od ronda Kościelną do E783421 N598573, następnie na wschód. SOURCED [805519552] bramy 12112564680 (783427/598572) i 12112564695 (783430/598612) leżą na tej samej pętli. Wjazd dolną i wyjazd górną to propozycja. Na A1 między nimi stoją pojazdy. Obrys przemysłowy 1307956365 leży na południe od pętli i pokrywa się z jasnym dachem. Linia OSM biegnie przy krawędzi placu, nie dokumentuje przejazdu do hali. Od osi Kościelnej do pierwszej bramy jest około 6 m wg różnicy E. Nie zakładać miejsca na wyprostowanie zestawu. Światło bram, promień skrętu, dostęp i połączenie hali z pętlą UNVERIFIED. Wymagany pomiar obwiedni przed aktywacją.

**ESTIMATED [F06, A2] „Punkt Wiejski”**. Krótki podjazd po zachodniej stronie Karakul przy 784667/598595. Schodki, rowery i samochody ograniczają front. Tylko sceneria dostaw lokalnych. Brama, możliwość zawrócenia i pozwolenie na rozładunek UNVERIFIED.

SOURCED [F00–04, F08–09, F13–25] Rozdzielać parterowe domy szczytem do drogi i wyższe domy z piętrem lub lukarnami. Jasna cegła z czerwonym detalem, drewno, tynk kremowy i szary. Dachy czerwone, brunatne i grafitowe. Zachować różne cofnięcia bram, skrzynki przy płocie, wąskie podjazdy i przewody na słupach. F12 wyróżnia biały kościół przy cmentarzu. F03 i F10 są historyczne, nie przesądzają aktualnego oznakowania. F05, F11, F20, F24–26 i F28 pokazują zmianę od łąk i luźnych zarośli po zacienione chodniki i szpalery iglaków. Gatunki botaniczne UNVERIFIED.

## Szwy i kamery

SOURCED [osm.csv] Na E=785163 zachować poniższe przecięcia (N w m). Ścieżki oddzielić od sieci ciężarowej.

| Klasa | way → N |
|---|---|
| residential | 305162238 → 599282,5 · 229267661 → 599192,1 · 199908934 → 599087,1 · 551256690 → 598901,4 |
| track | 380634592 → 599013,0 · 764460707 → 598387,3 · 199912500 → 598160,0 · 764592971 → 597701,4 |
| path | 764460714 → 598836,5 · 764460713 → 598753,4 · 764460708 → 598052,4 · 764460712 → 597826,1 |

ESTIMATED kierunki kamer w stopniach od północy siatki zgodnie z ruchem wskazówek. E/N ze szwów karty i punktów OSM. Wysokość ustalić z NMT.

| E | N | Azymut | Kontrola |
|---:|---:|---:|---|
|783115|598880.29|48|DW676 do ronda|
|783115|598895.08|48|druga jezdnia, widok pod prąd|
|783745.41|599295|245|powrót od Supraśla|
|783308.01|599295|165|Wasilkowska|
|783421|598573|90|brama południowa|
|784266.67|597247|40|wjazd do Karakul|
|784665|598582|345|sklep i przejście|
|784719.02|599295|173|ciągłość zabudowy|
