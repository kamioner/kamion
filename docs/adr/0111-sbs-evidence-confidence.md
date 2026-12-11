# ADR 0111 — dowody porównań zdjęcie | render bramki 3

## Zakres
Sesja 4, dziedzina sbs: narzędzie, pozy kamer, rejestr źródeł, adnotacje i artefakty. Bez zmian kodu świata, shaderów i runtime.

## r1 — wiarygodność i kompletność dowodów
Gałąź gpt-sbs-r1; renderowany i walidowany kod d0dca81e, baza świata main 4c9905b1. Pełny świeży import i zestaw z jednej epoki. Narzędzie i kompletność pakietu otrzymały PASS niezależnego recenzenta. Kalibracja pozostaje częściowa, a bramka jakości świata UNVERIFIED.

Klasy pozy: A — dobrze dopasowana, B — przybliżona, C — odrzucona lub niesprawdzona. Brak pola oznacza C; nieznane wartości są błędem. Domyślna kompozycja dopuszcza wyłącznie A/B. Sześć błędnych J1, osiem przesuniętych J2, 2948 i dwa nowe Commons pozostają C. Nie awansowano żadnej pozy na podstawie samej hipotezy lub histogramu.
Zestaw liczy 42 zdjęcia: 40 Mapillary oraz Commons cm109685822 (Rakoon, CC0, około 230 m G3-A) i cm92458760 (Rakoon, CC BY 3.0, około 249 m). Geotagi tych dwóch źródeł nie stanowią potwierdzonego pokrycia. Pierwsze 300 m nadal bez zaakceptowanej pary; 0–200 m bez kandydatów lokalnych. Pierwsza próba dodatkowego pobrania Mapillary zakończyła się błędem DNS.
Bieżący podział: 25 B, 17 C, brak A. Powstało 168 renderów w Low/High × clear/overcast, 100 arkuszy B i 68 jawnych wykluczeń w czterech stanach. 28 stron przeglądu obejmuje wszystkie B. Oddzielnie zachowano 144 diagnostyczne warianty i 16 galerii.

Horyzont 2948595898752384 wyznaczono z przecięcia dwóch wskazanych krawędzi jezdni: 0,5249381 wysokości kadru. Spadek jezdni, kierunek i roll nadal są WORKING_VALUE. Dla 326454 wariant z horyzontem około 0,891 i heading +5 stopni poprawia punkt zbiegu, lecz recenzent potwierdził potrzebę pozostawienia C. Próby XY, oryginalnego GPS, heading oraz FOV nie dały dostatecznej podstawy do zatwierdzenia pozostałych C.

## Integralność i adnotacje
Capture zapisuje po Acquire SHA kamer, referencji, świata i specyfikacji materiałów, commit gałęzi, bazę main, czas, tier, światło, wymiary i SHA każdego renderu. Po renderze ponownie sprawdzamy wejścia. Kompozycja odrzuca nieukończone, zmienione albo mieszane epoki, tiery, światło i obrazy. Dawne rekonstrukcje wymagają jawnego --historical; --inputs wskazuje migawkę. Archiwum inputs.zip zachowuje pierwotne bajty niezależnie od konwersji końców linii w gicie.
Sbs_landmarks.json jest osobnym rejestrem punktów, więc późniejsza adnotacja nie zmienia wejść renderu. Punkty wiążą się z poprawnymi SHA zdjęcia i renderu; zmiana obrazu daje STALE, brak SHA — UNBOUND_IMAGES, jeden punkt — INSUFFICIENT_ANCHORS. Obliczany błąd w pikselach pozostaje ręcznym WORKING_VALUE i nie awansuje klasy. Nadal potrzeba 2–3 potwierdzonych kotwic do kalibracji C.
Fotometria wszystkich obecnych kadrów pozostaje wyłączona do weryfikacji masek i zgodności oświetlenia. Histogramy mają charakter diagnostyczny, nie stanowią pomiaru albedo ani wyniku bramki. Licencje, autorzy, URL i SHA są rejestrowane osobno dla każdego zdjęcia. Zdjęcia nie trafiają do builda ani gita.

## Limity zasobów
Ciężkie generacje, fidelity, testy oraz duże kompozycje korzystają z puli heavy, maksymalnie 3, z właścicielem równym bieżącej gałęzi i Release w finally. Pełny GIS tylko na końcu rundy przez -EndOfRound. Unity ma osobną pulę maksymalnie 4 i właściciela gpt-sbs, z osobnym Acquire/Release przed każdym importem, testem i renderem. Korzystamy z aktualnego skryptu z main bez edycji wspólnej implementacji. Duży próg stale zapobiega automatycznemu usuwaniu cudzych slotów; sprawdzanie co 7 s, a po długim oczekiwaniu GIS co 1 s, nie zmienia limitów.

## Walidacja końcowa r1
SBS: 40/40. EditMode: 261/261. Końcowy GIS: 523 passed, 1 xfailed, 663,68 s. Generacja świata: kod 0, 918 s, brak fallback=True; SHA 64/64 GLB zgodne z manifestem. PBR: kod 0, 734 s oraz 1 s uzupełnienia brakującej lokalnie warstwy zdjęcia asfaltu. Import: 64 chunki, Low+High. Audyt końcowy: wszystkie 168 renderów i 100 arkuszy spójne, jeden HEAD d0dca81e.
W 42 identycznych kadrach Low overcast przed i po zmianach narzędzia estymacje draws geometrii, draws instancji i trójkątów nie zmieniły się. Pełne 168 wierszy zachowano osobno, bez ukrywania instancji. Są to estymacje CPU edytora przed batchingiem, nie liczniki GPU ani pomiar A16. Nie wykonywano testów telefonu. Produkty generatorów poza domeną sbs nie zostały zacommitowane; przywrócono ich wersje z HEAD po zapisaniu dowodów.

## Kolejne rundy
Ten sam worktree, gałęzie gpt-sbs-r2 i następne, merge main przed rundą, bez scalania do main i bez pushowania. R2: nowe metryki i raport HTML z trendem oraz odświeżanie wszystkich par około co 6 h. R3: ranking odstępstw dla sesji. Dalszy największy problem sbs: kalibracja C, w tym możliwy zły poziom jezdni przy mostach i brak początku trasy. Praca trwa do około 12.11.2026, 21:31 Europe/Warsaw.

## r2 — metryki obrazu i raport D51
Formalna recenzja świata po r1, REVIEW-2026-11-11-s11-sbs-r1-D51.md, zmieniła stan bramki z nieocenionego na FAIL: 12 kadrów rozpoznawalnych, 11 częściowych i 2 nierozpoznawalne. Raport zachowuje ten wynik i pełną kohortę 25 B, w tym cztery zastrzeżenia pozy. Nie ukrywa negatywnych ocen przez samo usunięcie kadru.

Metryki v2 dodają kontrast RMS, kontrast percentylowy, gradient przy szerokości do 640 px i maski próbek z wyłączeniami. Domyślne heurystyki nieba/asfaltu pozostają orientacyjne. Ręczna kwalifikacja wymaga obu SHA, notatki kontroli i zgodnego światła; nie zmienia klasy pozy ani D51. Małe próbki trzech Low-clear r1 sprawdzono na nakładkach. Różny kierunek słońca i cienie ograniczają interpretację; to diagnostyka obrazu, nie pomiar albedo.

Kwalifikacja B-360 wymaga co najmniej 32 pikseli nieba i 32 pikseli asfaltu osobno na zdjęciu i na renderze, po rasteryzacji masek w rozdzielczości analizy i odjęciu wykluczeń. Mniejsza liczność daje `INSUFFICIENT_SAMPLE_PIXELS` i wyłącza parę z trendu. Raport zachowuje zmierzone liczności do diagnostyki.

B-864 wymaga, aby `review_note` było tekstem zawierającym co najmniej jeden znak po usunięciu skrajnych białych znaków Unicode. Brak takiej notatki daje `MISSING_REVIEW_NOTE` i wyłącza parę z trendu. Kompozycja nadal publikuje planszę i pomiary diagnostyczne.

B-708 sprawdza pole każdego wielokąta w znormalizowanych współrzędnych wejściowych przed rasteryzacją. Wielokąt o zerowym polu jest pomijany w rastrze. Adnotacja powiązana z parą obrazów otrzymuje `INVALID_MASK_GEOMETRY` i pozostaje poza trendem. Pole `invalid_polygons` wskazuje panel, maskę i indeks wielokąta. Maski o dodatnim polu nadal podlegają warunkom pokrycia B-360.

Trend wymaga identycznego zdjęcia, pozy, masek, definicji metryk, tieru, światła oraz rozdzielczości źródła, analizy i gradientu. Próbki niesprawdzone lub C są wykluczone. Brak zgodnych danych jest jawnym brakiem trendu, a nie zerową różnicą. Ocenę D51 można przypisać bieżącej parze tylko po zgodności poprawnych SHA zdjęcia i renderu. Brak jawnie wskazanego pliku recenzji jest błędem; domyślnym źródłem jest repozytoryjny sbs_recognition.json.

Raport HTML jest lokalny, bez zasobów sieciowych; zawiera źródła, licencje, epokę, wybór rundy i stanu oraz osobny przełącznik diagnostyki C. Diagnostyka musi zgadzać się z epoką pomiarów i nie może awansować wykluczonego kadru. Końcowy raport r1/r2 sprawdzono przy 1280×960 i 390×844, łącznie z historią, przełącznikami i 42 kartami C. Naprawiono zawijanie długich opisów; szerokość dokumentu 390 px przy viewport 390 px. Konsola bez błędów i ostrzeżeń.

Walidacja r2: generator kod 0, 457 s, bez fallback=True; import 64 chunków Low+High; EditMode 261/261; testy SBS 78/78; pełny GIS 561 passed, 1 xfailed, 620,06 s. Audyt sprawdził rzeczywiste bajty 128 GLB, 168 raw, 100 B, 168 arkuszy diagnostycznych, ZIP wejść i 168 wierszy liczników. Własny przegląd objął 100 B; niezależny przegląd narzędzia/kompletności PASS, bez nowego zaliczenia świata. Kod GIS e386b929, render b9b5574e. Oba warianty siatek zgodne z r1; wszystkie delty liczników Low/High równe 0, bez pomiaru GPU/telefonu.

Trend r2 obejmuje trzy zgodne Low-clear, mediany zmiany błędu 0; pozostałe stany bez porównywalnych próbek. Ostatnia formalna ocena pozostaje r1 FAIL 12/11/2. Diagnostyka 182: 16 hipotez, nadal C; zapytanie początku trasy nie dostarczyło nowego kandydata do 300 m. Produkcyjne pozy nie zmieniły się. Osiem pochodnych generatora przywrócono po końcowym GIS; wejścia dowodów zachowano w migawce. Main otrzymał w trakcie walidacji nowe scalenia (w tym 0125), których obrazy r2 nie przedstawiają. R3 zaczyna od aktualnego main: świeży świat, ranking i diagnostyka wskazanych pozy G3-B.

## r3 — aktualna baza świata, ranking i historia ocen

Baza świata main 9874d98c zawiera 0125 i scalone domeny r1. Późniejszy merge main 14ccbaf1 zmienił wyłącznie obsługę integracji i slotów. PBR i świat wygenerowano ponownie bez fallback=True, import obejmuje 64 chunki Low+High, EditMode 317/317. Pełna nowa seria 168 raw pochodzi z jednego HEAD 62d45b92, z kamerami i zdjęciami takimi samymi jak w r2. Przerwa w wykonaniu 03:42–09:04 oznaczała pominięcie planowanego odświeżenia około 06:19; uzupełniono je pełną serią 09:06–09:09. Przyczyna przerwy nie została ustalona.

Niezależny pełny przegląd 25 B Low-overcast dał FAIL: 13 rozpoznawalnych, 11 częściowych, 1 nierozpoznawalny. Własny przegląd obejmuje pozostałe 75 B (Low-clear i oba High), z zapisanymi SHA. Ranking docs/refs/sbs-priorities.md odróżnia brakujące najbliższe podpory od istniejących dalszych, obecne tablice/ekrany od niewłaściwej projekcji oraz LOD portalu od błędu kamery. Nie przypisuje przyszłych poprawek innych domen do naszej bazy.

Przeprowadzono 18 pierwszych prób oraz drugą serię 30 zaplanowanych prób, z czego 28 wyrenderowano, a dwie odrzucono przed renderem z braku bezpiecznie ustalonej powierzchni. Dla dwóch kamer zastosowano połączoną oś jezdni i ciągłość wysokości rzeczywistego asfaltu GLB, zamiast cofania po kierunku spojrzenia na pobocze. Wszystkie próby nadal C: żadna nie ma dwóch jednoznacznych, niezależnych kotwic. Portal ma wymiary robocze modelu; jego skala nie jest pomiarem pozy. Konflikt pionowej projekcji dalszej drogi i portalu zapisano do minimalnej kolejnej próby pitch przy stałym XY.

Raport obsługuje wersjonowany rejestr ocen D51. Dokładne przypisanie wymaga obu SHA zdjęcia i renderu; w przeciwnym razie wolno pokazać tylko ocenę ze snapshotu danej rundy z jawnym zastrzeżeniem. Przy braku snapshotu lub kamery pokazuje brak oceny. Starsze piksele nie dziedziczą przyszłego uzasadnienia. Niezależny przegląd kodu bafa7544 PASS. Podgląd z nową oceną sprawdzono na 12 kombinacjach runda/stan i szerokościach 1280/390 px, bez przepełnienia; konsola bez błędów/ostrzeżeń, C=42. Po pojedynczym teście raportu (34/34 PASS) wprowadzono rejestr z historią do Data. Własny latest ma dane i szablon zgodne ze sprawdzonym podglądem, poza czasem generacji i niewyświetlaną notatką.

Nowe rendery unieważniły wcześniejsze maski: r3 ma zero kwalifikowanych próbek fotometrycznych. Trend r2→r3 jest NO_COMPARABLE_SAMPLES, nie zerową zmianą. Estymacje wszystkich 168 kamer zapisano osobno od pomiarów telefonu, których nie wykonywano. Maksimum Low wynosi 810 draws (445 statycznych + 365 instancji), High 1376 (945 + 431). Delty versus r2 obejmują zintegrowane zmiany świata, nie izolowany koszt narzędzia SBS: Low −17…+29, High −33…+49.

Walidacja r3 zakończona. Pojedynczy pytest raportu: 34/34 PASS. Audyt główny zakończony exit0: 168 raw, ZIP wejść, 128 rzeczywistych GLB i 168 liczników. Uzupełniający audyt 268 dekodowanych arkuszy i unikalności rosterów zakończony poprawnie; fidelity exit0, pełne wyniki zachowano. Końcowy pełny GIS na zamrożonym kodzie produkcyjnym bcc65bbb: 665 passed, 1 xfailed, 726,22 s, exit0. Slot heavy zwolniony. Wykonano jeden faktyczny pełny przebieg; wcześniejsze zatrzymanie dotyczyło tylko zweryfikowanego oczekiwania Acquire przed testami i przełączenia na oficjalną rezerwację następnego slotu po około 45 minutach kolejki. Wspólna baza ma 38/84 wierszy Low ze wzrostem draws i 22/84 ze wzrostem tris ponad 2% względem r2, więc nie deklarujemy PASS budżetu zintegrowanego świata. Wcześniejsze dostawy robocze są oznaczone PRESTAGE_NOT_FINAL_DELIVERY. Końcowy REPORT.md i skrypt dostawy są gotowe; wynik kopiowania zapisuje delivery-receipt.json. Przywrócono osiem znanych pochodnych generatorów do HEAD; dane capture pozostają w ZIP wejść. Nie wykonano merge do main ani push. Następna runda od bieżącego main, z nową serią i małymi próbami C.




## Spójność rewizji raportu offline (B-236)

Raport kwalifikuje rewizję rundy jako `CONSISTENT`, gdy wszystkie przechwycenia dostępnych stanów mają ten sam pełny SHA commitu renderu i tę samą bazę main. Dwa różne SHA dla któregokolwiek pola dają `MIXED_REVISIONS` i listę stanów, numerów przechwyceń w metrykach oraz identyfikatorów kamer. Brak pełnych metadanych przy braku konfliktu daje `UNVERIFIED`. Status dotyczy rewizji dostępnych stanów.

Rundy mieszane lub niezweryfikowane pozostają dostępne do przeglądu arkuszy. Zapisane oceny D51 zachowują przypisanie do pary według SHA obrazu lub do migawki z zastrzeżeniem. Trendy z udziałem takiej rundy mają status `UNQUALIFIED_REVISIONS`. Dwie wewnętrznie spójne rundy mogą pochodzić z różnych rewizji i podlegają dotychczasowym testom zgodności próbek.

## Kolizje identyfikatorów publikacji (B-417)

Raport sprawdza wynikowe identyfikatory wszystkich przebiegów przed utworzeniem katalogu docelowego, kopiowaniem lub usuwaniem plansz. Porównanie pomija wielkość liter, aby katalogi plansz pozostały rozłączne także na Windows. Komunikat o kolizji wskazuje obie ścieżki wejściowe, a istniejąca publikacja zachowuje dotychczasowe pliki.

## Zgodność etykiety stanu SBS (B-728)

Raport porównuje `tier` i `lighting` każdej pary i każdego przechwycenia z katalogiem stanu, również w diagnostyce C. Konflikt w dowolnym przebiegu przerywa eksport przed zapisem raportu lub zmianą plansz. Komunikat wskazuje przebieg, plik metryk, pozycję rekordu i rozbieżną wartość.

Brak przechwyceń lub deklaracji (brak pola albo `null` w metrykach historycznych) daje status zgodności `UNVERIFIED` dla danego stanu. Plansze pozostają dostępne do przeglądu, a raport HTML wskazuje stany z niepełnymi deklaracjami. Pokrycie katalogów i spójność rewizji mają własne statusy.

## Wykluczenia przed resamplingiem (B-418)

Metryka `srgb-luma-v3-width1280-gradient640-mask-aware` rasteruje `exclude` w obrazie źródłowym przed zmianą skali do analizy. Przy skalowaniu z wykluczeniami filtr biliniowy uśrednia wyłącznie ważne piksele i normalizuje ich wagi. W rozdzielczości analizy ponownie obowiązuje raster maski i wymagane jest wsparcie ważnych pikseli źródłowych. Przy skalowaniu do gradientu używana jest ta sama metoda z maską analizy. Gradient liczy tylko pary sąsiadujących ważnych pikseli. Obrazy w całości ważne na danym etapie zachowują filtr Lanczosa.

Próg 32 pikseli dla każdej próbki nadal obowiązuje w rozdzielczości analizy. Trend v2 → v3 otrzymuje `METRIC_DEFINITION_CHANGED`. Wspólną kohortę można odtworzyć, przeliczając źródłowe PNG oraz zapisane maski obu przebiegów metodą v3.

B-964 zapisuje w `gradient_pair_count` liczbę par sąsiednich ważnych pikseli po przeskalowaniu do rozdzielczości gradientu. Przy braku par `mean_gradient_srgb_640` ma wartość `null`. Gradient jednolitej próbki z co najmniej jedną parą nadal wynosi 0. Próbki nieba i asfaltu są mierzone w rozdzielczości analizy. Definicja v3 pozostaje zgodna dla trendu, który wykorzystuje histogram, kontrast RMS i luminancję asfaltu.

## Powiązanie atrybucji z planszą (B-806)

Raport porównuje SHA bajtów migawki referencji z zapisem capture dla kamery. Porównuje też osobno SHA oryginalnego i porównawczego zdjęcia w metrykach pary z rekordem referencji. Rozbieżność wstrzymuje planszę dla danej kamery i stanu, usuwa jej wcześniejszą kopię przy ponownym eksporcie oraz ukrywa podpis i odnośnik w raporcie. Reguła obowiązuje również w diagnostyce C.

Kompletna atrybucja z niepełnym powiązaniem SHA pozostaje dostępna jako `UNVERIFIED`, także dla przebiegów historycznych. Stan atrybucji jest niezależny od zgodności pogody, spójności rewizji, oceny pozy i werdyktu D51.

## Krycie renderu w kompozycji SBS (B-812)

Kompozytor wymaga pełnego krycia każdego piksela renderu przed konwersją RGB i kwalifikacją adnotacji. Wspólny walidator sprawdza natywną głębię alfa i użycie klucza przezroczystości. Błąd wskazuje kamerę i ścieżkę renderu. Odrzucona para nie otrzymuje nowej planszy ani wpisu w metrykach. Reguła obowiązuje również w trybie historycznym.

B-951. Po kontroli krycia kompozytor zaokrągla próbki szarego PNG L16 do RGB8 przez `(v + 128) // 257` w arytmetyce 32-bitowej. Plansza i fotometria korzystają z tych samych pikseli RGB8. Capture i adnotacje nadal wiążą się z SHA-256 bajtów pliku źródłowego.

## Publikacja kompozycji SBS (B-856)

`compose` przygotowuje wszystkie plansze PNG i `metrics.json` w katalogu tymczasowym na tym samym woluminie co wynik. Dopiero po przygotowaniu całego zestawu podmienia plansze, usuwa stare plansze odrzuconych póz i podmienia metryki. Błąd pary na etapie przygotowania pozostawia wcześniej opublikowane pliki z tymi samymi SHA-256. Pełne wykluczenie pikseli daje kod 1 i wskazuje kamerę oraz panel `photo` lub `render`.

Próbki o zbyt małym pokryciu nadal mogą otrzymać status `INSUFFICIENT_SAMPLE_PIXELS`. Brak pliku renderu zachowuje dotychczasową publikację diagnostyczną i kod 2 w trybie ścisłym.

## Integralność gotowej planszy SBS (B-904)

Kompozytor zapisuje `sheet_sha256` w rekordzie pary po zakodowaniu planszy PNG w katalogu tymczasowym. Eksporter sprawdza SHA-256 kopii przygotowanej do publikacji. Niezgodny lub niepoprawny zapis blokuje planszę standardową lub diagnostyczną C. Raport wskazuje przebieg, stan, kamerę i przyczynę, a przy rozbieżności podaje oba skróty. Ponowny eksport usuwa wcześniejszą publiczną kopię zablokowanego PNG.

Archiwalne metryki bez pola `sheet_sha256` zachowują dostęp do planszy z `sheet_binding_status: UNVERIFIED`, jeśli przejdą kontrolę źródeł z B-806. Raport zachowuje zapisany werdykt D51 i treść recenzji. Potwierdzenie dopasowania recenzji do pikseli wymaga opublikowanej planszy ze zweryfikowanym SHA-256 oraz zgodności zdjęcia i renderu z recenzją.

## Chronologia trendu SBS (B-938)

Datą rundy jest najpóźniejsze przechwycenie z dostępnych stanów. Raport porównuje chwile UTC z dokładnością do siedmiu cyfr ułamka sekundy, zgodnie z zapisem producenta. Obsługuje pełne sekundy i ułamki oraz zapisy UTC `Z` i `+00:00`.

Trend sąsiednich rund wymaga jednoznacznej kolejności całego zestawu. Brak przechwycenia w dostępnym stanie, brak lub błąd jego czasu albo remis dat rund daje status `chronology.status: UNDETERMINED` i wstrzymuje mediany zmian. Raport wskazuje rundy objęte problemem oraz stan i indeks przechwycenia, gdy są dostępne. Plansze, metryki, kwalifikacja rewizji i oceny D51 pozostają dostępne według swoich reguł.

## Unikalność metryk kamery w raporcie SBS (B-973)

Raport wymaga unikalnych ID kamer osobno w liście `pairs` pliku metryk kwalifikowanych i w liście `pairs` pliku diagnostycznego tego samego stanu. Jeden wpis A/B w każdej liście jest dozwolony. Powtórzenie ID w dowolnej liście, również przy identycznych rekordach, przerywa eksport przed publikacją i zachowuje wcześniejszy raport. Komunikat wskazuje przebieg, stan, ścieżkę, ID kamery i obie pozycje liczone od 1.

## Unikalność ocen D51 w raporcie SBS (B-980)

Każda lista `assessments` może zawierać tylko jeden wpis na kamerę. Walidacja obejmuje bieżącą recenzję, każdą wersję w `history` oraz recenzję i historię w każdej migawce `inputs/sbs_recognition.json`. Ta sama kamera może mieć osobne oceny w różnych wersjach.

Powtórzenie ID, także w identycznym rekordzie, przerywa eksport kodem 1 przed zmianą publikacji. Komunikat wskazuje plik, bieżącą wersję lub indeks `history` od 0, ID kamery oraz obie pozycje w `assessments` od 1. Dobór oceny według SHA, użycie migawki jako oceny zastępczej i zapisany werdykt D51 zachowują dotychczasowe reguły.

## Wycofywanie plansz przy ponownym eksporcie SBS (B-984)

Odsyłacze PNG z poprzedniego `data.json` w schemacie `kamion/sbs-report/2` określają plansze należące do publikacji. Po walidacji wszystkich przebiegów raport wycofuje plansze bez odsyłacza w nowym eksporcie. Dotyczy to pominiętych przebiegów i stanów, C bez planszy oraz blokad B-806 i B-904. Poprawna plansza diagnostyczna C korzysta ze ścieżki tej samej kamery i stanu.

Eksport zachowuje pliki bez wpisu w poprzednim raporcie. Gdy taki plik zajmuje ścieżkę nowej planszy, eksport zgłasza kolizję. Stary PNG osierocony już przed poprawką ma nieustalone pochodzenie. Dla wcześniejszych publikacji z takim przypadkiem można użyć świeżego katalogu albo ponowić eksport na kopii ostatniej publikacji, która jeszcze zawierała odsyłacz.

Blokada katalogu wyjściowego chroni etap odczytu poprzedniej publikacji i podmiany plików przed równoległym eksportem. Błąd zapisu obsłużony przez proces uruchamia przywracanie plików z katalogu tymczasowego. Po wymuszonym zakończeniu procesu należy sprawdzić zawartość publikacji i stan eksportera przed usunięciem osieroconego pliku `.sbs-report.lock`.
