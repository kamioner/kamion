# Skorupy • referencje do kafla (2, −2)

**Do pierwszej próby wybrałbym wjazd od Dojnowskiej.** W O02 widać długie pojazdy na zapleczu i wjazd pomiędzy halami. Do bramy prowadzi ścieżka od zachodu. Nie znaleziono nazwy Przemysłowa wśród 624 odcinków zestawienia. Nie przypisywać tej nazwy żadnemu z trzech placów bez potwierdzenia lidera. Wszystkie zlecenia pozostają UNVERIFIED.

## Jak czytać dowody

- SOURCED [rejestr](../../tools/worldgen/regions.py) — EPSG:2180, E/N w metrach, prostokąt 781067/591103 – 783115/593151, kotwica 782091/592127. Uwzględniono także część poza miastem. [Karta](../../artifacts/codex-bialystok-plan-s25/zadania/bialystok-skorupy.md) wskazuje ADR 0361, którego pliku w tym checkout nie znaleziono.
- SOURCED [manifest.csv](manifest.csv) — 45 obejrzanych miniatur Wikimedia Commons (500 px na dłuższym boku lub mniej). ID zachowują numerację selekcji. Autorzy, daty według DateTimeOriginal i strony plików w tabeli. F09 ma jedynie datę przesłania. 43 zdjęcia [CC0](https://creativecommons.org/publicdomain/zero/1.0/), F02 Henryk Borawski i F09 Mirosław Wichowski [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Tylko do analizy. Geotagi Commons przeliczone z WGS84 i zaokrąglone do metra. Najbliższa nazwana oś oznacza odległość od geotagu, nie identyfikację fotografowanej ulicy. Kierunki zdjęć UNVERIFIED.
- SOURCED [orto.csv](orto.csv) — O01–O15, środki i opisy. Po lewej 100 × 100 m, północ u góry, po prawej ten sam wycinek z osiami (turkus), barierami (czerwony), przejściami, sygnałami i STOP (żółty). Przy szwach obraz obejmuje też sąsiada, graf tylko drogi przecinające kafel, punkty tylko wewnątrz. Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), [cztery arkusze ORTO RGB, 26–27 maja 2024, 0,25 m/px, URL i zasady udostępniania](../../Data/SourceManifests/wave-offline-orto-bialystok-skorupy.json). Sprawdzono cztery SHA-256.
- SOURCED © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/), dotyczy grafu, pomiarów i nakładek. [Pin PBF](../../Data/SourceManifests/osm-geofabrik-podlaskie.json) podlaskie-261108, SHA-256 zgodne. [Kontrola](kontrola.csv) przez [API OSM](https://api.openstreetmap.org/api/0.6/ways?ways=236012450,481556115,272150384,272150379,481600106,210488455,618622525,263787044,191950495,1120729062,263729776) 11.12.2026 UTC — 11/11 zgodnych tagów i list ID węzłów. Nie sprawdza przesunięć współrzędnych. Miejski drogi_osie.geojson ma według lokalnego manifestu wschodnią granicę 23,174022°E poza kaflem, licencja nieokreślona. Nie użyto do geometrii. Przed dystrybucją LEGAL_REVIEW_REQUIRED zgodnie z docs/LICENSES.md.

## Układ dróg

SOURCED [drogi.csv](drogi.csv) zawiera całe waye przecinające pole, także dojazdy, bez m.in. ścieżek, track i construction. Węzły zapisano jako ID@E/N w kolejności OSM. Dla oneway=yes ruch od E1/N1 do E2/N2, dla -1 odwrotnie. Puste pole oznacza brak tagu. Liczba pasów dotyczy pojedynczego way, na drodze dwukierunkowej łącznie. P/S to liczby węzłów highway=crossing / traffic_signals przypisanych do nazwanej osi, bez osobno nazwanych rond. Nie sumować ich jako skrzyżowań.

| Oś | waye | lanes | P/S | Wskazówki z tagów i obrazów |
|---|---:|---|---|---|
| Ciołkowskiego |32|2–3|6/2|Obie jezdnie jednokierunkowe. 279872872 lewo / prosto, 263729776 lewo / lewo+prosto / prawo+prosto. O07 wiadukt layer=1 nad połączeniem rond Sadowskiego i Świętego Serafina.|
| Sulika |11|1–4|4/0|Jednokierunkowe. 263787044 ku północy lewo / prosto / prosto / prawo, 191950495 od północy 3 pasy. O05 rondo Powstania Styczniowego, wydzielony łuk poza wyspą. F41–42.|
| Baranowicka |29|1–4|12/6|O06 rondo Kawelina, O04 skrzyżowanie z Plażową. 553327173 wstecz 3 pasy, skrajny dla autobusów, w przód 1. O09 i F30.|
| Szosa Baranowicka |7|1–2 lub brak|8/0|264115844 zanik lewego pasa w prawo. O12 wschodni szew 175716261 na wschód, 228098035 na zachód.|
| Plażowa |13|1–3 lub brak|9/2|253839998 i 618622521 lewo / prosto+prawo. Przy rondzie 482709613 na północ, 808951897 na południe. O04, O10, O15, F40.|
| Suchowolca |3|1–2|2/0|221207572 do ronda Hasbacha, 221207573 od ronda. O08, F43.|
| Dojlidy Fabryczne |7|1–2|2/0|221209017 do ronda Hasbacha, 221209010 od ronda. Most 221209016. F14, F45.|

SOURCED [punkty.csv](punkty.csv) — 456 wybranych obiektów punktowych, w tym 194 crossing (także poza głównymi osiami), 14 traffic_signals, 30 bus_stop i 4 mini_roundabout. [Relacje](relacje.csv) obejmują 21 no_left_turn i 7 no_u_turn powiązanych z wycinkiem. Sprawdzić również relacje na sąsiednim kaflu.

### Rozbieżności i braki do obsługi

- **O01** — 618622523 ma lanes=1 bez oneway. Widać po obu stronach wyspy osobne tory ruchu i zebrę. ESTIMATED zachować rozdzielenie przy azylu, sprawdzić oznakowanie przed zmianą liczby pasów. Dwie gałęzie OSM wychodzą z jednego węzła, zachodnia wpada w cień. Nie kopiować szerokości wschodniej bramy.
- **O10, O15** — 481600106 również ma lanes=1 bez oneway. Widać szeroką nawierzchnię bez czytelnej ciągłej segregacji pasów. UNVERIFIED liczba użytkowych pasów. Nie wymuszać ruchu w jedną stronę.
- **O09, O13–15** — zero tagów bus_bay na 624 wayach. O13 widać lokalne poszerzenie przy łącznicy, O14 klin i dojazd do placu, O15 brak wyraźnej osobnej kieszeni. ESTIMATED sprawdzić krawężnik przy 781998/592896, pozostałych przystanków nie zamieniać automatycznie w zatoki. F30 pokazuje bruk przy asfalcie.
- **O07, O11** — na O07 rzut osi przecina dolną drogę bez połączenia. Na O11 północne przejścia wychodzą poza zakres punktów. Wspólny węzeł 1875112776 (782411/593164 po zaokrągleniu) leży za szwem. Zachować go w kontekście Pieczurek. Nie domykać skrętu przycinając obie jezdnie do N=593151. O05 i O08 potwierdzają położenie wysp. Brak podstaw do przesuwania rond.
- **O03** — za południową krawędzią Pana Tadeusza widać wspólną utwardzoną przestrzeń. Dwa parking_aisle nie dowodzą dwóch fizycznych bram. Nie wstawiać ogrodzenia pomiędzy osiami bez dalszego zdjęcia.

### Ograniczenia

SOURCED [drogi i punkty OSM] — Suchowolca i Dojlidy Fabryczne mają hgv=no i maxweight=3.5. Na Plażowej 481600106 ma maxweight=8, node 13429238120 ma PL:B-5, hgv=no i maxweight=8. Nie przypisywać mu B-18 na podstawie samej masy. Węzły STOP 2694321781 (239035823), 3003475692 (Piaskowa), 11799492501 (Zbożowa). UNVERIFIED fizyczne B-20, B-18 i B-16. Wpisy maxheight=2 dotyczą prywatnych parkingów podziemnych. Brak odczytu znaku z góry nie potwierdza dostępności drogi.

## Zlecenia i kontrola przejazdu

SOURCED [trasy.csv](trasy.csv) — 18 ścieżek między węzłami. Dijkstra po długości osi EPSG:2180, odcinki z końcami w polu z tolerancją 1 m, kierunki i ronda, zakaz natychmiastowego zawracania i zakazane trójki from/via/to. Pominięto hgv=no na wayach, każdy maxweight, access=no/private, living_street i service poza trzema wjazdami. Test topologiczny pomija m.in. dostęp warunkowy, ograniczenia punktowe, szerokość i obrys pojazdu. Od zachodu (260019642) do wschodu (12620382336) 2153,8 m, ku północy (5994076171) 1557,4 m. Od Sulika (1875112761) do wschodu 843,7 m. Bezpośredni skręt Ciołkowskiego–Sulika wymaga sąsiada.

| Fikcyjne zlecenie / poligon | Wjazd E/N, way | Cel i droga od zachodu | ESTIMATED skręt / R* |
|---|---|---|---|
| Odbiór opakowań 235062026, O02 | Dojnowska 781785/591636, 481556115 | brama 4744745182, 1399,7 m. Uważać na postój przy wjeździe i przystanek 781797/591640 | 87,1° / 15,2 m |
| Dostawa profili 236012465, O01 | Baranowicka 781939/592483, 236012450 | brama 5846921101, 897,9 m. Z zachodu lewoskręt przy wyspie, preferować próbę od wschodu. Druga brama 5847049460 na 618622525 | 62,8° / 21,2 m |
| Skład płyt 760002114, O03 | Pana Tadeusza 782594/591888, 272150384 | załamanie 2770807958, 2217,1 m. Brak potwierdzonej bramy, następny ciasny skręt w stronę hali. Rezerwa | 89,1° / 14,5 m |

R* to promień teoretycznego łuku stycznego kończącego się na pierwszym punkcie zjazdu, przy przedłużonej osi ulicy. Długość pierwszego odcinka zjazdu (odpowiednio 14,40 / 12,94 / 14,27 m) podzielono przez tan(połowy zmiany kierunku). **UNVERIFIED** faktyczny promień krawężnika, otwarcie bram, zgoda na wjazd i przejście naczepy. W O01 po pierwszym odcinku jest kolejne załamanie przed bramą. Potrzebna próba obrysu zestawu w obu kierunkach.

## Wygląd i kamery

SOURCED F11, F16, F37–38 — zestawiać ciemne drewno i jasny tynk, strome dachy szare lub czerwone, płoty blisko chodnika. F18, F25, F47 — piętro, balkon lub lukarna. F08, F26, F32 — większe bryły z rytmem okien. F03, F06, F19, F29, F40 — płaskie hale, kolorowe panele, ogrodzenia z siatki, utwardzone place i hydrant. F09 — biała wieża i rozeta. Szyldy i identyfikacja wyłącznie fikcyjne.

SOURCED F05, F13, F31, F43–45 — niskie iglaste krzewy na wyspie, pojedyncze iglaki za płotem, wysokie drzewa liściaste przy parku. F02, F04 — trawa i trzciny przy wodzie. Gatunki i regularny rozstaw szpalerów UNVERIFIED. F33, F47 — spoiny płyt i zmiana koloru kostki na zjazdach. F40 — krótki wysięgnik, przewody, słupek i pęknięcia asfaltu. F41, F46 — wysokie lampy na szerokich wlotach.

Kamery ESTIMATED do QA, azymut od północy siatki zgodnie z ruchem wskazówek zegara. Wysokość z terenu po imporcie.

| E | N | ° | Cel |
|---:|---:|---:|---|
|781076|592332|55|Kawelina O06|
|781960|592487|285|bramy O01|
|782105|592470|0|przejścia O04|
|782328|593122|60|szew O11|
|782432|593131|145|Sulika O11|
|782955|592841|245|rondo O05|
|783077|592897|250|szew O12|
|782056|593004|145|pod wiaduktem O07|
|781785|591636|17|wjazd O02|
|782594|591888|184|plac O03|
|781138|591338|300|Hasbacha O08|
