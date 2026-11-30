# Etap 6 · Mońki – Goniądz – okolice Suchowoli

Od Moniek jedziemy DK65 do węzła przy Osowcu (węzeł OSM 1134812140), dalej DW670 obok Goniądza w stronę Karpowicz, następnie w kierunku Suchowoli po DK8. Koniec osi to (772773,19 E, 642498,34 N), około 1,095 km od punktu miejscowości z syntezy. Przebieg 47,80 km pochodzi z polilinii DW670 w [syntezie](../../../artifacts/codex-road-synthesis-s25/pomiary.json). Dłuższy wariant do Chworościan opisuje [audyt lokalny](../../../artifacts/codex-road-dw-local-s25/WYNIKI.md). Dane OSM z lokalnego PBF 08.11.2026, © OpenStreetMap contributors, ODbL 1.0.

## Kolejność budowy i jazdy

Siatka ADR 0203 ma bok 2048 m. Spośród 29 komórek osi wykorzystujemy monki i siedem definicji dk65-grajewo z etapu 3. Zestaw regionów dodaje do d67-full te siedem zależności oraz 21 nowych kafli. [Kolejka](queue.csv) obejmuje tylko nowe definicje. Czasy budowy pozostają do pomiaru.

[Przejazd](przejazd.csv) prowadzi przez wszystkie 31 wizyt od Moniek. [Szwy](szwy.csv) podają miejsca przekroczenia granic w kolejności jazdy, a [styki](styki.csv) także wspólne boki z wcześniejszymi regionami poza osią. Na DK65 przygotować odgałęzienie w 07, powrót do 06 i północny wyjazd na dw670-01. Na wschodzie po dw670-21 trasa wraca do dw670-20 i skręca na Suchowolę. Domyślne route_endpoints opisują pierwszą wizytę w nowej komórce. Do eksportu pełnego przejazdu wykorzystać kolejne odcinki z przejazd.csv i sprawdzić graf pasów w obu kierunkach.

## Dane do pozyskania przed generacją

- [Arkusze](arkusze.csv) obejmują rdzeń i margines 32 m (WORKING_VALUE). Godła 1:5000 wyliczono geometrycznie. Zweryfikować rocznik, NoData i godło w skorowidzu GUGiK. Brakuje 40 z 44 godeł NMT oraz 40 z 44 godeł ortofoto. Pobrać NMT PL-EVRF2007-NH i ortofoto RGB o zgodnych rocznikach na szwach. [Podsumowanie cache](cache.csv)
- NMPT pobrać z WCS dla brakujących bboxów z marginesem. Wiersze SPRAWDZ_WCS wskazują zasięg zamówienia. Procent powierzchni rdzenia pokrytej lokalnym produktem podaje [pokrycie](pokrycie.csv).
- [Paczki powiatowe](paczki-powiatowe.csv) obejmują rdzeń i otoczenie ±4200 m. Brak BDOT10k, LoD1 2024 i LoD2 2017 dla 2011 (sokólski) oraz 2001 (augustowski, tylko otoczenie). Poza zasięgiem lokalnego PRG użyto granic administracyjnych OSM level 6 z kodami TERYT. Przed buildem poszerzyć PRG według ADR 0219 i powtórzyć selekcję. Poszerzyć również okno osm_extract.py (obecna północna granica 53,50°N) o pełne bboxy i margines, po czym odtworzyć ekstrakt z lokalnego PBF.
- Kafle DK65 z etapu 3 mają własny wykaz braków. Przed integracją zapewnić dostępność ich scen i danych.

## Zlecenia i odbiór

[zlecenia.csv](zlecenia.csv) wskazuje wewnętrzne punkty obrysów gospodarstw i terenów przemysłowych do 500 m od osi (WORKING_VALUE). Proponowane zlecenie rolnicze to odbiór zboża w gospodarstwie i dostawa do placu po potwierdzeniu funkcji odbiorcy. Dobór bramy, miejsca rozładunku i promienia zawracania wymaga przejazdu zestawem. [hgv.csv](hgv.csv) identyfikuje tagi dostępu i gabarytów węzłów i dróg highway do 100 m od osi, w tym dróg bocznych. Odległość zero może oznaczać skrzyżowanie. Przed aktywacją oferty zweryfikować kierunek, relacje zakazów skrętu, oznakowanie i ograniczenia obu dojazdów. Dopuszczalność przejazdu HGV pozostaje UNVERIFIED.

Po pomiarach buildu #11 i uzupełnieniu danych lider zajmuje slot heavy. Sprawdzić przejazd w obu kierunkach przez powtórzone kafle, przejazd kolejowy i dojazdy do placów. Porównać ujęcia High clear i overcast na szwie DK65/DW670, na podejściu do Goniądza oraz przy włączeniu w DK8. Ocenić ciągłość nawierzchni, teren i wodę, obejrzeć PNG i zmierzyć budżet klatki przed rejestracją scen.

### Wyniki audytu przy wyborze pierwszego zlecenia

Na DK65 lokalny PBF oznacza odcinki m.in. 98072434 i 272699574 wartością maxaxleload=10 (ton na oś). Droga 282801635 ma maxaxleload=11.5. Ways 1442034068 i 1442034069 z access=no przecinają oś w rzucie. Sprawdzić topologię przed trasowaniem. W pasie audytu nie znaleziono tagów maxweight, maxheight ani hgv. Kandydat na próbne zlecenie powrotne to gospodarstwo 1506884917 przy końcu trasy → teren przemysłowy 514024605. Typ ładunku i profil odbiorcy pozostają do potwierdzenia. Krótki dw670-12 (100,87 m osi) służy wyłącznie do streamingu.

## Odtworzenie pomiarów offline

W katalogu worktree uruchomić przez wgpy.cmd kolejno skrypty powiaty_osm.py, plan.py, hgv.py i zlecenia.py z artifacts/codex-etap6-plan-s25. Pierwszy zapisuje tymczasowy granice.json z lokalnego PBF. Generator planu odczytuje także cache GUGiK i polilinię syntezy. Zmiana migawki OSM lub zawartości cache wymaga ponownego pomiaru.
