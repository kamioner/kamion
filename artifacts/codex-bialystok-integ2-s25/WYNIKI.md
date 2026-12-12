# Białystok · integracja 2 · codex-bialystok-integ2-s25

Baza 85a82251a. Całe miasto nie jest gotowe do jazdy. W tej bazie nie było zmian rundy 1. Wykorzystano lokalnie różnicę 6de225885…0ea73e5d3 dla Data, game, scripts i tests bez scalenia. Dane regionów pozostały bez zmian. Raporty innych ekip nie zastępują produktów na tej gałęzi.

## Bilans

- 32 katalogi miejskie, 18 grafów z trasą, 15 manifestów świata, 14 samych pinów. Zero nowych aktywacji. Brak lokalnych scen miasta, w tym kompletu Low i Tile dla nowych regionów.
- Globalnie 81 → 81 aktywnych, 0 → 25 kandydatów poza wyborem runtime. Menu 121 → 143 wiersze danych. Etap 0 poza D67. Wariant PRG 41 pól jak w rundzie 1, 16 aktywnych (10 miasta i 6 drogowych), 25 niedostępnych (22 miasta i trzy DW676). Domyślny build bez zmian.
- 7 gotowych katalogowo, 8 z brakami szwów, 17 niedostępnych z powodu danych. Żaden nowy nie czeka wyłącznie na Win64. Gotowy oznacza istniejący wpis bez FAIL w zmierzonych parach. Nie potwierdza przejazdu, startu ani przyszłych połączeń. Dla aktywnych błędy z kandydatami blokują rozszerzenie. Zachowano bazową dostępność i noStart.
- W tabeli podano liczbę zmierzonych par, liczbę wierszy FAIL i liczbę planowanych styków bez obu grafów. Każda para występuje u obu sąsiadów miejskich. ADR z dopiskiem „raport” występuje tylko w dowodach ekip. Nazwy źródeł wskazują artifacts/<nazwa>/WYNIKI.md. Wspólne braki wszystkich kandydatów obejmują test w playerze, obie sceny i weryfikację tras łączących.

|Kafel|Dane|Trasa m|ADR|Aktywny|Pary / FAIL / bez pomiaru|Stan|Braki i źródła WYNIKI|
|---|---|---:|---|---|---|---|---|
|bialystok-antoniuk|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-bacieczki-dobrzyniewo|pin|—|brak|nie|0/0/2|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-bacieczki-lence|graf|542.89|0382|nie|0/0/1|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Porównaj pięć południowych przecięć z Bacieczkami Północ. bialystok-bacieczki-lence, tile-bialystok-bacieczki-lence-s25|
|bialystok-bacieczki-polnoc|pin|—|0374 (raport)|nie|0/0/4|niedostępny|Dołącz produkty ekipy. Sprawdź zapory i brak trafienia GLB dla w707108023 przy Kleeberga. bialystok-bacieczki-polnoc|
|bialystok-bagnowka|pin|—|0368 (raport)|nie|0/0/4|niedostępny|Dołącz produkty ekipy. Sprawdź wlot Brzechwy i oba przecięcia ronda na południu. bialystok-bagnowka, tile-bialystok-bagnowka-s25|
|bialystok-bagnowka-sowlany|graf|2353.39|0378|nie|0/0/3|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Sprawdź oba kierunki na osiach 81710303 i 305071598. bialystok-bagnowka-sowlany|
|bialystok-bema|pin|—|0365 (raport)|nie|0/0/4|niedostępny|Dołącz produkty ekipy. Zweryfikuj HGV i wybierz legalny plac. Odrzuć w210298223 (access=no). bialystok-bema, tile-bialystok-bema-s25|
|bialystok-bojary|graf + manifest|3266.63|0290|tak|3/5/1|brak szwów|Uzgodnij krawężniki i szerokość asfaltu z Pieczurkami. |
|bialystok-dojlidy|graf + manifest|2133.20|0166|tak|3/0/1|gotowy|— |
|bialystok-dojlidy-gorne|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-dojlidy-izabelin|pin|—|0377 (raport)|nie|0/0/3|niedostępny|Dołącz produkty ekipy. Sprawdź wysokość i pobocze w977514050 od strony Dojlid. bialystok-dojlidy-izabelin|
|bialystok-dojlidy-kolonia|graf + manifest|2775.84|0362|nie|1/0/3|brak szwów|Sprawdź połączenia i zapory po dołączeniu brakujących sąsiadów. bialystok-dojlidy-kolonia, tile-bialystok-dojlidy-kolonia-s25|
|bialystok-dojlidy-solniczki|pin|—|brak|nie|0/0/1|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-dojlidy-stoczni|pin|—|0371 (raport)|nie|0/0/2|niedostępny|Dołącz produkty ekipy. Porównaj GLB obu stron południowego szwu z Zabłudowską. bialystok-dojlidy-stoczni|
|bialystok-dojlidy-zabludowska|graf + manifest|1634.03|0372|nie|0/0/2|brak szwów|Sprawdź dwa zachodnie wyjścia oddalone o 0,453 m. bialystok-dojlidy-zabludowska, tile-bialystok-dojlidy-zabludowska-s25|
|bialystok-industrial-c|graf + manifest|2398.16|0146|tak|3/0/1|gotowy|— |
|bialystok-kleeberga|graf + manifest|2221.45|0206|tak|3/0/1|gotowy|— |
|bialystok-knyszynska|graf + manifest|2963.21|0208|tak|2/0/1|gotowy|— |
|bialystok-krywlany|graf + manifest|1233.36|0314|tak|3/0/1|gotowy|— |
|bialystok-krywlany-olmonty|graf + manifest|1760.86|0376|nie|2/0/1|brak szwów|Wyjaśnij kolizję dachu z jezdnią i powtórz obie trasy. bialystok-krywlany-olmonty, tile-bialystok-krywlany-olmonty-s25|
|bialystok-maczka|graf + manifest|2054.11|0203|tak|3/0/1|gotowy|— |
|bialystok-mickiewicza|graf + manifest|3720.26|0290|tak|2/0/2|gotowy|— |
|bialystok-piaski|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-pieczurki|graf|3271.68|0367|nie|1/5/3|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Uzgodnij przekrój z Bojarami po obu stronach pasa dzielącego. bialystok-pieczurki, tile-bialystok-pieczurki-s25|
|bialystok-pieczurki-grabowka|pin|—|0373 (raport)|nie|0/0/2|niedostępny|Dołącz produkty ekipy. Sprawdź zgodność z Pieczurkami po dołączeniu obu grafów. bialystok-pieczurki-grabowka, tile-bialystok-pieczurki-grabowka-s25|
|bialystok-porosly|graf + manifest|1590.68|0292|tak|3/1/0|brak szwów|Zweryfikuj filtr drogi serwisowej przy Starosielcach Zachód. |
|bialystok-sienkiewicza|pin|—|0364 (raport)|nie|0/0/4|niedostępny|Dołącz produkty ekipy. Wstrzymaj import do rozwiązania ostatniej pary zapór. bialystok-sienkiewicza, tile-bialystok-sienkiewicza-s25|
|bialystok-skorupy|pin|—|0361 (raport)|nie|0/0/3|niedostępny|Dołącz produkty ekipy. Powtórz kontrolę punktów granicznych po dołączeniu sąsiadów. bialystok-skorupy, tile-bialystok-skorupy-s25|
|bialystok-starosielce-klepacze|pin|—|brak|nie|0/0/2|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-starosielce-zachod|graf + manifest|804.98|0369|nie|2/2/1|brak szwów|Uzgodnij filtr Porosłów i różnicę NMT z DW669 zgodnie z ADR 0369. bialystok-starosielce-zachod|
|bialystok-wygoda|graf + manifest|91.10|0290|tak|3/2/1|brak szwów|Uzgodnij prawą krawędź asfaltu i pobocze z DW676-01. |
|bialystok-zawady-zachod|graf + manifest|2145.76|0375|nie|2/0/1|brak szwów|Wyjaśnij próbkę trasy bez podłoża po korekcie zapór. bialystok-zawady-zachod|

## Szwy i trasy

ADR 0224, domyślny drugi przebieg z przejściami, tools.worldgen.qa.seams na 25 grafach wariantu. W rundzie 1 było 49 styków kandydatów bez odbioru. Teraz 10 z nich zmierzono, 39 czeka na grafy wymienione w missing_graphs. Razem z 17 szwami bazowymi zmierzono 27 par, 345 przecięć, 127 przejść, 3 ostrzeżenia, 9 FAIL w 4 parach. Szczegóły w seams.md, seams.json i seams.log. Brak FAIL nie rozstrzyga pól N/D ani ciągłości w GLB. Wszystkie 49 potencjalnych połączeń autopilota pozostaje UNVERIFIED.

|Para|FAIL|Do uzgodnienia|
|---|---:|---|
|Bojary i Pieczurki|5|w175054472 i w223704943, krawędzie asfaltu różnią się o 0,5 m, różne pobocza|
|Porosły i Starosielce Zachód|1|w248109972 po jednej stronie, filtr ADR 0292|
|Wygoda i DW676-01|2|w264218019 prawa krawędź różni się o 0,5 m i inne pobocze|
|DW669 Starosielce i Starosielce Zachód|1|w37732639 różnica Z terenu 0,12 m|

## Testy i ograniczenia

- pytest.log, wybrane moduły GIS, 340 PASS i 3 FAIL. Po poprawce eksportera pytest-final.log 267/267 łącznie z czterema budżetami. Po zmianie CSV city-final.log 2/2. Łącznie w ostatnich wynikach poszczególnych testów 341/343. Nie uruchamiano pełnego tests/gis.
- Dwa błędy test_route_links_s23 jak w poprzednim WYNIKI. DW678-01 → DW669-Wiadukt skok boczny 0,213 m przy limicie 0,1 m. DW678-06-to-krywlany pięć próbek poza nawierzchnią. Nie zmieniano tych tras, progów, aktywnego route_links.yaml, runtime JSON ani tile_graph. Nie dopisano połączeń na podstawie samego sąsiedztwa.
- export-region-catalog.py --check OK. EditMode Win64 RegionSelect 25/26 → 26/26 po kontroli niedostępności kandydatów z trasą. edit-final.log i editmode-20261212-101032.xml.
- Boot High clear i overcast, foldery przed-* i po-*, obejrzano zestawienia przed.jpg i po.jpg. 8/8 par PNG identycznych SHA-256, również brak widocznej różnicy pogody na Boot. To kontrola sceny testowej. Bez oceny miasta i menu w playerze. Bez build_world i importu regionów, wymagających produktów poza zakresem zapisu. Brak nowych pomiarów FPS.

## Pliki i następny krok

Data/Plans/region_menu.authored.csv, Data/build_regions.bialystok-full.json, Data/Streaming/route_links.bialystok-candidates.csv, game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json, game/Assets/_Project/Tests/EditMode/RegionSelectTests.cs, scripts/export-region-catalog.py, scripts/export-bialystok-seams.py, tests/gis/test_bialystok_full.py, STATUS.md i niniejsze dowody. Generator audit.py uruchamiać z worktree przez wgpy.cmd z argumentem katalogu dowodów zawierającego seams.json.

Lider rozdziela 25 kart zadania/*.md. Najpierw skoordynować cztery pary z FAIL i odebrać produkty ekip z sumami SHA. Następnie odświeżyć CSV i pomiary po uzupełnieniu grafów, sprawdzić nawierzchnię, zapory, przejazd i obie sceny pod slotem. Dopiero po odbiorze konkretnego ID użyć --register-city, odświeżyć CSV, sprawdzić katalog i wprowadzić zweryfikowane polilinie do streamingu. Osobno naprawić DW678 przed odbiorem całego korytarza.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts/export-bialystok-seams.py
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts/export-region-catalog.py --check
```
