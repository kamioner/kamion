# ADR 0374 — Białystok Bacieczki Północ

Status: proponowany. Kafel 14, fala miejska 2. Powiązane ADR 0203, 0206, 0209, 0219, 0275 i 0295.

## Dane i zasięg

Pole `(-2,1)`, EPSG:2180 `[772875, 597247, 774923, 599295]`, cała powierzchnia 2048 × 2048 m. W granicy miasta leży 2,344179 km² według PRG z planu. Powiat podstawowy 2061 oraz dodatkowy 2002. Kotwica `[773899, 598271, 113.97]`, wysokość PL-EVRF2007-NH z NMT.

Prywatny staging przyjmuje zaakceptowaną kolejkę z `0f320154d`. Źródła to NMT 2025, ortofoto GUGiK 2024 0,25 m, BDOT10k, LoD1 2024 i LoD2 2017 z obu powiatów oraz przypięty `podlaskie-261108.osm.pbf`, © OpenStreetMap contributors, ODbL 1.0. Ortofoto służy wyłącznie do porównania geometrii.

## Trasa kontrolna i szwy

Przebieg od wschodniego szwu na Lodowej `[774923.00, 597289.59]` przez węzeł `n2274001659` i dojazd do Osowicz do drugiego wschodniego szwu `[774923.00, 598256.14]`. Końce i punkty pośrednie są danymi autorskimi. **UNVERIFIED** pozostają aktualne znaki, dopuszczalny tonaż, przejezdność zestawem w Win64 i włączenie obu portali przy streamingu. Aktualny OSM potwierdza tertiary i asfalt na dziewięciu wayach przebiegu, bez jawnych tagów tonażu i zakazu HGV w odczytanych rekordach.

Graf ma 20 wyjść. Dwa z czterech wyjść E prowadzą po trasie kontrolnej do Zawad Zachód. N prowadzi 5 drogami lokalnymi do Leńc. W prowadzi Spacerową do Dobrzyniewa. S ma 10 przecięć dróg lokalnych z Kleeberga. Nominalne porównanie S przed generacją dało 0 FAIL, 0 uwag i jedno przejście profilu osi o 0,25 m dla 1328394164. Na całym szwie 2049 próbek surowego NMT różni się maksymalnie o 0,0004 m.

Model zapór wskazał na S jedną parę rzędów zapór ulic Zawady i Świętego Łukasza (552414357 i 707108023) o odstępie 0 m przed `ResolveClosures`. Model klasyfikuje je jako przycinane w resolverze. Kafel zachowuje oba przebiegi. Odbiór rzeczywistych zapór wymaga importu oraz przejazdu po odpowiednich połączeniach.

## Kandydat na zlecenie

Way 207645613 obejmuje 269 927,18 m² w kaflu. Ortofoto pokazuje teren instalacji oczyszczalni. Obrys OSM ma `barrier=fence`, a droga 222579337 jest oznaczona `access=private`. W kaflu graf nie dochodzi na 16 m do granicy obrysu. Kadr i graf nie potwierdzają legalnego wjazdu ani miejsca manewru. Wjazd, promień skrętu i ograniczenia pozostają **UNVERIFIED**. Kandydat pozostaje poza zleceniami gry. [Odczyt OSM](https://www.openstreetmap.org/way/207645613) · [Adres instalacji](https://www.wobi.pl/kontakt.html)

## Odtworzenie i odbiór

Skrypty oraz wyniki są pod `artifacts/bialystok-bacieczki-polnoc/`. Generator pracuje w izolowanej kopii pod `offline/`. Dane do integracji rejestru, katalogu, portali, zamknięć i playera przejmuje lider.


## Korekta po generacji

Połączone n2178985542 i n5421180740 powodowały brak nawierzchni w 8 próbkach wewnątrz pola. Przyjęto lokalny curb_radius 4 m (WORKING_VALUE) na n2178985542. Przy 6 m węzły nadal się scalały. Po regeneracji brak luk wewnątrz pola, trzy próbki poza E wymagają testu z sąsiadem. Szczegóły odbioru warunkowego w artifacts/bialystok-bacieczki-polnoc/WYNIKI.md.
