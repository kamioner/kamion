# Podlasie 01–08 • odbiór DK19 w kierunku S19

**DO POPRAWY.** Z ośmiu kafli dwa przechodzą odbiór pojedynczego regionu. Cały łańcuch przechodzi test szwów offline. Przejazd w playerze pozostaje UNVERIFIED. Gałąź codex-podlasie-odbior1-s25.

## Wyniki w kolejności trasy

BDOT oznacza liczbę punktów sprawdzonych i pokrytych w obu wariantach. MB to WORLD_MEMORY Low / High z logu importera. PNG to pliki / rendery na każdą z czterech kombinacji. W kolumnie p95 podano tysiące trójkątów Low / High, w zaokrągleniu, clear.

| Kafel | Wynik | BDOT | MB | PNG | p95 tys. | Obserwacja i działanie |
|---|---|---:|---:|---:|---:|---|
| 104-096 | PASS | 275 | 74,0 / 170,6 | 53/53 | 254 / 1125 | Na route-s0152 sprawdzić jeszcze przejazd od Dojlid po włączeniu streamingu. |
| 104-095 | DO POPRAWY | 402 | 76,5 / 171,6 | 61/61 | 298 / 1456 | Na gałęzi tylko sources.authored.json. Do integracji 22 pliki. Na route-s1998 sprawdzić biały prostokąt na prawym pasie w obu tierach. |
| 105-095 | DO POPRAWY | 173 | 70,9 / 150,7 | 53/53 | 287 / 1029 | route-s0056, zapora na dole kadru i druga na bocznym wlocie. Sprawdzić stan zapór przy aktywnych sąsiadach oraz skok koloru asfaltu przez całą jezdnię. |
| 105-094 | DO POPRAWY | 298 | 69,3 / 159,3 | 58/58 | 292 / 1278 | route-s2119, biały prostokąt na pasie i zapora na końcu odcinka. Ustalić pochodzenie oznaczenia, sprawdzić z sąsiadem. |
| 105-093 | DO POPRAWY | 150 | 66,6 / 151,3 | 68/68 | 303 / 1448 | Brak 10 JSON generated na gałęzi. Włączyć komplet z archiwum po kontroli SHA. |
| 106-093 | DO POPRAWY | 798 | 103,8 / 210,2 | 57/57 | 279 / 1382 | route-s1021, po lewej biała bryła bez detalu, sprawdzić materiał i funkcję obiektu. Wspólnie z 106-092 zweryfikować profil prawego krawężnika. |
| 106-092 | PASS | 496 | 81,4 / 179,3 | 57/57 | 458 / 1810 | Uwaga nieblokująca na styku z 106-093. Sprawdzić płaski krawężnik przy węźle na odcinku 13,2 m. |
| 106-091 | DO POPRAWY | 61 | 63,2 / 133,9 | 58/59 | 391 / 1886 | W control_cameras_place.authored.json dwie kamery way-129260235-1 mają pozycje (-875,65 m, -1004,07 m) i (-757,75 m, -841,34 m). Nadać drugiej unikalny ID np. way-129260235-2, odtworzyć kamery, import i cztery przebiegi. |

## Zakres i dowody

- Na wejściu 6/8 pełnych katalogów regionów na gałęzi. Po zabezpieczeniu 8/8 w zewnętrznym produkty/Data, bez uzupełniania checkoutu. Kafel 105-093 pochodzi ze stage, pozostałe z katalogów Data worktree kafli. Pliki podlaskie-*.csv zawierają SHA-256, rozmiar i porównanie bajtowe. 2218 plików, 6 558 066 434 B, w tym 2032 derived oraz 186 regionalnych. 32 brakujące, 117 identycznych i 37 różniących się tylko końcem linii. 1040/1040 GLB zgodnych z manifestami, nagłówkami glTF 2 i rozmiarem. Na kafel 64 pary oraz 2 far_field. Wstępny archive.log wskazuje puste opcjonalne ortho_lanes i CRLF overrides. verify.log potwierdza brak opcjonalnego pliku i zgodność SHA po LF, R16 i buildings.geojson. Orto sprawdzone przy kopiowaniu.
- [Szwy](seams.md) i seams.json obejmują Dojlidy i osiem regionów. 8 szwów, 51 dróg, 8 dróg na trasie, 0 FAIL, 1 UWAGA, 8 PRZEJŚCIE. check.py używa danych gałęzi z prywatnym uzupełnieniem 104-095. Pierwszy przebieg zapisał oba raporty, przy wypisywaniu znaku delta do konsoli wystąpił błąd cp1250. Skrypt ma już wymuszone UTF-8.
- 77/77 PASS w tests.log dla test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge. Import Win64 8/8, po 64 fragmenty Low i High, cityBudget B. unity.ps1 tymczasowo przekierował odczyt danych importera na kopie i pominął BuildScenes.Apply. Przywrócono kod, materiały śledzone i QualitySettings. Generator High pominął opcjonalną fotografię asphalt_detail_photo. Unity utworzyło nieśledzone bialystok-antoniuk_route.bytes.meta w CabDisplay/Nav, pozostawione poza commitem.
- PC VQA 1920 × 1080. 32/32 komunikaty Unity OK, walidator PNG 28/32 PASS. 1864 rendery, 1860 PNG, cztery nadpisania 106-091. Foldery np. 105-094/High-clear i Low-overcast w katalogu kafla. Obejrzano wybrane kadry trasy w obu pogodach i tierach, zestawienia 104-096.jpg itd., zbliżenia white.jpg i barrier.jpg. Bez zmian świata w tym odbiorze, jeden stan kontrolny. Brak osobnego „po”, brak potwierdzenia kolizji i zanikania barier w połączonym świecie.
- stats.csv dodaje drawsEst i trisExact do statystyk instancji, bez dodatkowych przebiegów cieni. Maksima ze wszystkich kamer i obu pogód Low 554 767 trójkątów i 402 wywołania, High 2 170 864 i 919. Poniżej progów D83 WORKING_VALUE Low 1,5 mln / 1600 oraz High 4 mln / 2500. To szacunki edytora przed batchingiem. FPS, p95 czasu klatki, RAM i VRAM playera oraz klasy sprzętowe z PERFORMANCE_BUDGETS pozostają UNVERIFIED.
- GUGiK BDOT10k 2002 OT_BUBD_A, EPSG 2180. audit.py porównuje punkty wewnętrzne obiektów leżące w granicach kafla z rzutem trójkątów buildings High i buildings_lod1 Low na siatkę orto 0,25 m. Wynik 2653/2653 w każdym tierze. W podlaskie-*-bdot.csv współrzędne i wyniki, w podlaskie-*.jpg od lewej orto, obrysy BDOT na żółto, jasna maska High na orto. Dwa wycinki 256 m na kafel, najgęstsza i słabo zabudowana komórka. review3.jpg i review7.jpg zestawiają próbki z VQA. Punkty potwierdzają obecność brył. Zgodność całych dachów, detali i obiektów spoza BDOT na całej ortofotomapie pozostaje UNVERIFIED.

## Dla lidera

Najpierw porównać brakujące pliki z aktualnym stanem integracji. W katalogu dowodów uruchomić:

    Get-ChildItem podlaskie-???-???.csv | Import-Csv | Where-Object checkout -eq missing

Po integracji 104-095 i 105-093 oraz korekcie nazw kamer 106-091 ponowić VQA i przejazd łączony z Dojlid. Sprawdzić zapory, białe oznaczenia, krawężnik i obiekty przy drodze. Osobno zmierzyć player Win64 przez scripts/pc-metrics.ps1 dla min i zalecany. Nie usunięto żadnego produktu źródłowego.
