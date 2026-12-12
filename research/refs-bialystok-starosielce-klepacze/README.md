# Klepacze | przejazd i kontekst

**Rekomendacja ESTIMATED** — utrzymać ciąg Niewodnickiej, a odbiór ciężkiego przejazdu uzależnić od weryfikacji limitu masy i minironda. Nie aktywować zlecenia. Kafel (−3,−3), EPSG:2180 E/N [770827,589055]–[772875,591103], kotwica [771851,590079]. SOURCED [tools/worldgen/regions.py, karta S25]. W tej gałęzi brak osobnego ADR 0381.

## Materiał i dokładność

- **SOURCED [OSM]** © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright), Data/raw/osm/podlaskie-261108.osm.pbf. [osie.csv](osie.csv) zawiera przycięte linie WKT w kierunku zapisu OSM. Puste pole oznacza brak tagu. Wybrano 23 odcinki nazwanych osi i łącznic, 4 dojazdy i 11 fragmentów zachodnich. Ograniczenia z tagów dróg i węzłów, bez analizy relacji skrętów. Miejskie drogi_osie.geojson z bialystok-open-data dały 0 przecięć po transformacji z WGS84.
- **SOURCED [O01–O30]** Źródło danych: GUGiK (geoportal.gov.pl). [Manifest](manifest.csv) podaje środek okna, URL arkusza i SHA-256 lokalnego PNG. 30 okien po 120 × 120 m z 3 ortofotomap RGB 0,25 m z maja i czerwca 2024. Daty akt_data z [indeksu](../../Data/SourceManifests/bialystok-starosielce-klepacze.gugik-availability.json). Okna przy brzegu obejmują też sąsiada. Oryginały okien w Data/raw/refs/refs-bialystok-starosielce-klepacze/<id>.png. W artifacts/research-bialystok-starosielce-klepacze-s25 atlas.png pokazuje czyste okna, a osobne PNG mają turkusowe osie OSM. Tylko analiza, bez pikseli w grze. LEGAL_REVIEW_REQUIRED wg docs/LICENSES.md.
- **UNVERIFIED** — brak 30 samodzielnych zdjęć z poziomu ulicy. Mapillary i Panoramax dla prostokąta WGS84, KartaView wokół 9 punktów (500 m) oraz Commons geosearch (53.1066, 23.063 ± 1500 m) nie dostarczyły kadrów w polu. Zdjęcia stacji z Commons poza wschodnim szwem odrzucono. Nie ustalono treści znaków B-16, B-18 i B-20, wyjątków, sygnalizacji w terenie, modeli lamp, kolorów elewacji ani gatunków drzew.

## Drogi i różnice do kontroli

| Odcinek | SOURCED [OSM, ortofoto] | Wniosek dla generatora |
|---|---|---|
| Niewodnicka O01–14 | asfalt, maxspeed=50, maxweight=15, hgv=designated. Most 378302101 layer=1 przy O09 | Zachować 15 t jako atrybut grafu. Wyznaczenie dla ciężarówek nie rozstrzyga wyjątków. Nie wyprowadzać słupka B-18 z samego tagu. |
| Węzeł O11 | 708115137 mini_roundabout przy 772601.76 / 590250.98. OSM 956315234 od Kolejowej na NE w Niewodnicką, 956315235 od Wodociągowej na SW w Niewodnicką, obie oneway=yes | W nalocie wspólna tarcza bez czytelnej wyspy i osobnych krawędzi łącznic. Zachować kierunki w grafie, nie budować trzech oddzielnych jezdni ani wysokiej wyspy. Sprawdzić nowsze oznakowanie. |
| Wodociągowa O15–20 | 196782691 asfalt, 1236410012 oneway=no. Jasna powierzchnia i liczne boczne dojazdy. Osobno 1299944899 service | Jasność nawierzchni nie rozstrzyga materiału. Zachować klasę service bocznej drogi. |
| Kolejowa O21–23, O30 | 322857121 asfalt access=yes, 1442577507 dochodzi do minironda. Łuk i wąskie parcele | Nie przenosić access=yes na bramy. Nie przedłużać limitu Niewodnickiej bez danych. |
| O24–29 | Polna compacted, ground i sand zależnie od odcinka, Myśliwska ground oraz compacted, Piaskowa i Cicha unpaved | Zachować zróżnicowanie jasnych śladów i poboczy. O26 częściowo pod koronami. |

**ESTIMATED [O01–23]** Po jednej jezdni i roboczo 1+1 na trzech głównych ulicach poza węzłem. Brak lanes na wybranych osiach. Nie widać pewnych wydzielonych pasów skrętu. W O11 i O14 węzły crossing 8850450479 i 13007066155 nie mają jednoznacznego potwierdzenia w postaci czytelnej zebry na nalocie. To różnice w czytelności lub dacie, nie dowód usunięcia. **SOURCED [OSM]** 13482976600 przy 772844 / 590998 jest unmarked. Brak węzłów traffic_signals i stop w ekstrakcie.

**SOURCED [OSM, O07, O12–13, O18–19]** Pętla 233 z wiatą przy 772203 / 590073 ma półkolistą jezdnię. Nie zamieniać jej na rondo ani plac składowy. Remiza 234 ma shelter=yes, Sklep 232 bez potwierdzenia wiaty, Spokojna 1139 i 1109 shelter=no. Geometria wydzielonych zatok UNVERIFIED.

**SOURCED [OSM]** Szwy N Wodociągowa E 772177.44, E Kolejowa N 589968.54 i Niewodnicka N 590550.55, S Niewodnicka E 771772.40. Na W jest 10 przecięć track i 1 path, w tym dwukrotne przecięcie 783634643. Odcinki 396269921, 783634644 i 783634650 mają motor_vehicle=no. Nie wyznaczać zachodniego tranzytu.

## Zabudowa i potencjalne dostawy

**SOURCED [OSM]** Wśród 749 obiektów building z przecięciem w polu 61 ma jedną kondygnację, 28 dwie, 1 trzy, 659 bez building:levels. **ESTIMATED [O01–06, O10, O15–23, O29]** Stosować domy wolnostojące, spadziste dachy grafitowe, szare i ceglaste, czasem długie powtarzalne szeregi. Od południa przeplatać otwarte pola i zwarte korony. W centrum grupować zieleń na granicach ogrodów. Regularny szpaler UNVERIFIED.

- **„Skład Nad Łąką”** (fikcja, O21/O30). SOURCED [OSM] Od Kolejowej 772855.45 / 589989.70 drogą 635995551 ok. 101 m do bramy 5998136282 przy 772763.49 / 589948.15. Drugi wlot 772869.23 / 589974.78 prowadzi drogą 635995552 ok. 139 m. Oba access=destination. Kierunek jazdy od minironda ok. 137° siatki, pierwsze odcinki zjazdów 238° i 244° (pomiar WKT). Brama 2618873181 dalej na południe graniczy z private 636121746. Obiekt industrial 1120671059 leży przy samym szwie, bez potwierdzonego związku z tymi bramami. Nie scalać działek.
- **„Spiżarnia przy Zakręcie”** (fikcja, O12). SOURCED [OSM] Parterowy sklep 539287948 przy 772695 / 590329, ok. 9 m od osi Niewodnickiej. ESTIMATED kandydat na małą dostawę od strony poszerzenia. UNVERIFIED brama, rozładunek i możliwość zawracania.
- **UNVERIFIED dla obu** — brak wymiarów prześwitu i potwierdzonego promienia. Załamanie polilinii nie mierzy promienia krawężnika. Przed aktywacją zmierzyć bramę, sprawdzić oznakowanie i obwiednię zestawu wraz z wyjazdem.

## Kamery kontrolne

WORKING_VALUE kierunki w stopniach zgodnie z ruchem wskazówek zegara od północy siatki. E/N ze środka okna lub węzła OSM. Przed renderem dopasować do pasa i NMT.

| E | N | ° | Cel |
|---:|---:|---:|---|
|771797|589142|15|O01 skraj lasu|
|772232|590051|315|O07 pętla|
|772425|590168|65|O09 most|
|772589|590242|55|O11 minirondo|
|772657|590307|45|O12 sklep|
|772416|590607|155|O18 Spokojna|
|772747|590114|137|O22 łuk Kolejowej|
|772855.45|589989.70|238|O30 brama|

## Runda 2

**W polu nadal 0 zdjęć ulicznych z wymaganych 30.** Wiersze O01–O30 to okna ortofotomapy. K01–K03 to kontekst za wschodnim szwem. Współrzędne kamer przeliczono z WGS84 na EPSG:2180 (pyproj, always_xy). Odległości poniżej to różnice E względem 772875 m. Azymuty zdjęć są UNVERIFIED. Pole sha256_png dotyczy tylko ortofoto.

| Miniatura | SOURCED · położenie i prawa | ESTIMATED · zastosowanie |
|---|---|---|
| [K01](K01.jpg) | [Kolejowa](https://commons.wikimedia.org/wiki/File:Podlaskie_-_Choroszcz_-_Klepacze_-_Kolejowa.JPG), 794 m dalej, 2010. Krzysztof Kundzicz, [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Miniatura zmniejszona i ponownie zapisana na tej samej licencji. | Wariant zabudowy z cofniętym domem, niskim płotem i iglakami w ogrodzie. Zachować asfalt O21–23. Kadr historyczny nie rozstrzyga dzisiejszej nawierzchni ani lokalizacji lamp. |
| [K02](K02.jpg) i [K03](K03.jpg) | 282 i 312 m dalej, 2022. Rakoon, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), źródła w manifeście. | Jedna posesja w dwóch ujęciach z podwyższenia. Wariant jasnego domu z dwuspadowym dachem i niższą przybudówką. Nie liczyć dwukrotnie przy ocenie typologii. |

Wyłącznie do porównania wizualnego. Nie przenosić fotografii do tekstur ani buildu.

### Zasięg kwerendy

- Mapillary Graph API i [Panoramax](https://api.panoramax.xyz/api/search?bbox=23.04685,53.09690,23.07912,53.11633) zwróciły po 0 rekordów dla bbox W,S,E,N 23.04685,53.09690,23.07912,53.11633.
- KartaView 2.0/photo/ zwróciło 0 zdjęć w każdym promieniu 500 m. Środki E/N to 771797/589142, 772203/590073, 772416/590607, 772177/591103, 772695/590329, 772763/589948 i 772869/589975. To próby punktowe.
- [Flickr](https://www.flickr.com/search/?text=Klepacze&license=4,5,9) dla Klepacz z filtrami BY, BY-SA i CC0 zwrócił 0. [Openverse](https://api.openverse.org/v1/images/?q=Klepacze&license=by,by-sa,cc0) zwrócił 38 wyników, w tym nazwiska i stację. „Niewodnicka” i „Wodociągowa Klepacze” po 0, „Kolejowa Klepacze” 3, w tym K01. K02–03 znaleziono w [kategorii Commons](https://commons.wikimedia.org/wiki/Category:Klepacze,_powiat_bia%C5%82ostocki). Wyniki opisują odpowiedzi serwisów w tej rundzie.

### Brakujące kadry do odbioru

WORKING_VALUE · użyć kamer z tabeli powyżej. Na O09 i O11 sprawdzić oznakowanie masy i przejezdność minironda, na O12 krawędź poszerzenia przy sklepie, na O18 pobocza Wodociągowej. Dla O30 rozdzielić oba wloty. Druga kamera 772869.23 / 589974.78, azymut 244° siatki według osi zjazdu z rundy 1. Potrzebny widok obu słupków, krawędzi jezdni i tablic ograniczeń. **UNVERIFIED** pozostają prześwit, promień i zgoda na wjazd. Oba zlecenia pozostawić nieaktywne.
