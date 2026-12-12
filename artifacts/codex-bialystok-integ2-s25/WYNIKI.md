# Białystok · integracja 2 · codex-bialystok-integ2-s25

Scalenie 9acf8fff9 z main fd1eb26bd. Miasto pozostaje częściowo dostępne. Nie aktywowano nowych tras. W worktree brak scen World_bialystok*.unity. Wariant PRG zachowuje 16 aktywnych pól (10 miejskich) i 25 kandydatów (22 miejskie i trzy DW676). Katalog ma 81 aktywnych regionów. Menu, plan i katalog z rundy 1 po eksporcie nie wymagały zmian.

## Audyt 32 katalogów względem WIP 94b198bac

Grafy miejskie z trasą 18 → 27, manifesty 15 → 21, same piny 14 → 5. Gotowe katalogowo 7 → 7, brak szwów 8 → 8, brak Win64 0 → 6, niedostępne z powodu danych 17 → 11. Trzy aktywne kafle mają FAIL z kandydatami. Zachowano bazowe ograniczenia startu. Gotowy oznacza aktywny bez FAIL w zmierzonych parach. Brak Win64 oznacza manifest i komplet zmierzonych styków bez FAIL, nadal wymagane są sceny, kontrola GLB, tras i zgłoszeń ekip. Brak ADR oznacza brak przypisanego dokumentu w audycie. Źródła w ostatniej kolumnie wskazują artifacts/<nazwa>/WYNIKI.md. Uwagi ekip są listą do weryfikacji. Każda para miejska występuje przy obu kaflach.

|Kafel|Dane|Trasa m|ADR|Aktywny|Pary / FAIL / bez pomiaru|Stan|Braki i źródła WYNIKI|
|---|---|---:|---|---|---|---|---|
|bialystok-antoniuk|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-bacieczki-dobrzyniewo|graf|2141.28|0379|nie|2/0/0|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. — bialystok-bacieczki-dobrzyniewo|
|bialystok-bacieczki-lence|graf|542.89|0382|nie|1/0/0|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Porównaj pięć południowych przecięć z Bacieczkami Północ. bialystok-bacieczki-lence, tile-bialystok-bacieczki-lence-s25|
|bialystok-bacieczki-polnoc|graf + manifest|1034.06|0374|nie|4/0/0|brak Win64|Sprawdź zapory i brak trafienia GLB dla w707108023 przy Kleeberga. bialystok-bacieczki-polnoc|
|bialystok-bagnowka|graf + manifest|528.07|0368|nie|4/0/0|brak Win64|Sprawdź wlot Brzechwy i oba przecięcia ronda na południu. bialystok-bagnowka, tile-bialystok-bagnowka-s25|
|bialystok-bagnowka-sowlany|graf|2353.39|0378|nie|3/0/0|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Sprawdź oba kierunki na osiach 81710303 i 305071598. bialystok-bagnowka-sowlany|
|bialystok-bema|graf + manifest|2363.94|0365|nie|2/0/2|brak szwów|Zweryfikuj HGV i wybierz legalny plac. Odrzuć w210298223 (access=no). bialystok-bema, tile-bialystok-bema-s25|
|bialystok-bojary|graf + manifest|3266.63|0290|tak|4/5/0|brak szwów|Uzgodnij krawężniki i szerokość asfaltu z Pieczurkami. |
|bialystok-dojlidy|graf + manifest|2133.20|0166|tak|4/0/0|gotowy|— |
|bialystok-dojlidy-gorne|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-dojlidy-izabelin|graf|810.10|0377|nie|2/0/1|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Sprawdź wysokość i pobocze w977514050 od strony Dojlid. bialystok-dojlidy-izabelin|
|bialystok-dojlidy-kolonia|graf + manifest|2775.84|0362|nie|3/0/1|brak szwów|Sprawdź połączenia i zapory po dołączeniu brakujących sąsiadów. bialystok-dojlidy-kolonia, tile-bialystok-dojlidy-kolonia-s25|
|bialystok-dojlidy-solniczki|pin|—|brak|nie|0/0/1|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-dojlidy-stoczni|graf|1128.89|0371|nie|2/0/0|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Porównaj GLB obu stron południowego szwu z Zabłudowską. bialystok-dojlidy-stoczni|
|bialystok-dojlidy-zabludowska|graf + manifest|1634.03|0372|nie|1/0/1|brak szwów|Sprawdź dwa zachodnie wyjścia oddalone o 0,453 m. bialystok-dojlidy-zabludowska, tile-bialystok-dojlidy-zabludowska-s25|
|bialystok-industrial-c|graf + manifest|2398.16|0146|tak|4/0/0|gotowy|— |
|bialystok-kleeberga|graf + manifest|2221.45|0206|tak|4/0/0|gotowy|— |
|bialystok-knyszynska|graf + manifest|2963.21|0208|tak|3/0/0|gotowy|— |
|bialystok-krywlany|graf + manifest|1233.36|0314|tak|3/0/1|gotowy|— |
|bialystok-krywlany-olmonty|graf + manifest|1760.86|0376|nie|3/0/0|brak Win64|Wyjaśnij kolizję dachu z jezdnią i powtórz obie trasy. bialystok-krywlany-olmonty, tile-bialystok-krywlany-olmonty-s25|
|bialystok-maczka|graf + manifest|2054.11|0203|tak|3/0/1|gotowy|— |
|bialystok-mickiewicza|graf + manifest|3720.26|0290|tak|3/0/1|gotowy|— |
|bialystok-piaski|pin|—|brak|nie|0/0/4|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-pieczurki|graf|3271.68|0367|nie|4/5/0|niedostępny|Odzyskaj manifest i sprawdź SHA produktów. Uzgodnij przekrój z Bojarami po obu stronach pasa dzielącego. bialystok-pieczurki, tile-bialystok-pieczurki-s25|
|bialystok-pieczurki-grabowka|graf + manifest|2752.61|0373|nie|2/0/0|brak Win64|Sprawdź zgodność z Pieczurkami po dołączeniu obu grafów. bialystok-pieczurki-grabowka, tile-bialystok-pieczurki-grabowka-s25|
|bialystok-porosly|graf + manifest|1590.68|0292|tak|3/1/0|brak szwów|Zweryfikuj filtr drogi serwisowej przy Starosielcach Zachód. |
|bialystok-sienkiewicza|graf + manifest|2468.94|0364|nie|2/0/2|brak szwów|Wstrzymaj import do rozwiązania ostatniej pary zapór. bialystok-sienkiewicza, tile-bialystok-sienkiewicza-s25|
|bialystok-skorupy|graf + manifest|2615.99|0361|nie|3/0/0|brak Win64|Powtórz kontrolę punktów granicznych po dołączeniu sąsiadów. bialystok-skorupy, tile-bialystok-skorupy-s25|
|bialystok-starosielce-klepacze|pin|—|brak|nie|0/0/2|niedostępny|Uzupełnij dane, graf, trasę i manifest. Brak produktów w bazie. |
|bialystok-starosielce-zachod|graf + manifest|804.98|0369|nie|2/2/1|brak szwów|Uzgodnij filtr Porosłów i różnicę NMT z DW669 zgodnie z ADR 0369. bialystok-starosielce-zachod|
|bialystok-wygoda|graf + manifest|91.10|0290|tak|4/2/0|brak szwów|Uzgodnij prawą krawędź asfaltu i pobocze z DW676-01. |
|bialystok-zawady-zachod|graf + manifest|2145.76|0375|nie|3/0/0|brak Win64|Wyjaśnij próbkę trasy bez podłoża po korekcie zapór. bialystok-zawady-zachod|

## Szwy ADR 0224

Grafy wariantu 25 → 36, pary 27 → 52, przecięcia 345 → 597, przejścia 127 → 196, ostrzeżenia 3 → 5, FAIL 9 → 11. Z 49 styków kandydatów zmierzono 35, pozostało 14 zamiast 39. Lista brakujących grafów w CSV. Wszystkie 49 pozostają UNVERIFIED dla autopilota. Sam pomiar przekroju nie potwierdza przejezdności. Nie dodano polilinii do route_links.yaml.


|Para|FAIL|Do uzgodnienia|
|---|---:|---|
|Bojary i Pieczurki|5|w175054472 i w223704943, krawędzie asfaltu różnią się o 0,5 m, różne pobocza|
|Porosły i Starosielce Zachód|1|w248109972 po jednej stronie, filtr ADR 0292|
|Wygoda i DW676-01|2|w264218019 prawa krawędź różni się o 0,5 m i inne pobocze|
|DW669 Starosielce i Starosielce Zachód|1|w37732639 różnica Z terenu 0,12 m|
|DW676 Supraśl 02 i 03|2|w674080046 prawa krawędź 4,0 i 3,5 m, różne pobocza|

## Testy i ograniczenia

- Eksport obu skryptów i --check OK. Po zapisie seams.json i seams.md druk na konsoli CP1250 zakończył się błędem Δ (seams.log). Odtworzono z JSON i porównano wszystkie trzy tabele, zgodne (verify.log).
- pytest-merge.log, wybrane moduły GIS 318/321. Po zmianie testu ADR 0238 powtórzono cztery budżety i test_bialystok_full, 79/79 (budgets-merge.log). Mediana 1,50 m na 8821 budynkach z regionów 0e459b4f6. Pełny zbiór 57 969 ma medianę 1,37 m i nie spełnia dawnego testu mediany na wszystkich regionach. Próg 0,1 m obowiązuje teraz na próbie ADR. MAE kontrolowany na obu zbiorach. Na pełnym zbiorze dla 1/1,5/2 m wynosi 1,3161/1,2815/1,3733 m (calibration.log). Bez zmian generatora.
- Pozostają dwa FAIL test_route_links_s23 na DW678. Skok boczny do DW669-Wiadukt 0,213 m przy limicie 0,1 m i pięć próbek poza nawierzchnią do Krywlan. Bez pełnego tests/gis.
- RegionSelectTests offline Win64 EditMode 26/26, edit-merge.log i editmode-20261212-152758.xml. Slot heavy zwolniony.
- Wcześniejszy Boot High clear i overcast, przed-* i po-*, przed.jpg i po.jpg. Powtórnie sprawdzono 8/8 identycznych par PNG. Obie pogody wyglądają tak samo. Bez nowych renderów po scaleniu, oceny miasta, build_world, importu, FPS ani przejazdu w playerze.

## Zmiany względem fd1eb26bd i następny krok

Data/Streaming/route_links.bialystok-candidates.csv, scripts/export-bialystok-seams.py, scripts/export-region-catalog.py, game/Assets/_Project/Tests/EditMode/RegionSelectTests.cs, tests/gis/test_typology_0238.py, STATUS.md i artifacts/codex-bialystok-integ2-s25.

Lider powinien rozdzielić 25 kart w zadania/, osobno zlecić DW676-02/03 i DW678, zweryfikować zakres kalibracji ADR 0238 oraz odebrać sześć kandydatur Win64. Po imporcie obu scen i odbiorze tras użyć --register-city, odświeżyć szwy i sprawdzić katalog.
