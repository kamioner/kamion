# Przegląd scaleń z 29 listopada 2026 od 14:30 CET

**Wynik: 2 × P2, 1 × P3, 0 × P0/P1.** Migawka kodu `a9f793765` obejmuje dziewięć scaleń `main` od `3dc96c248` do `1582bc7a0`. Punktem odniesienia jest `aea1ed63d`. Późniejszy `65571824a`, widoczny podczas przeglądu, zmienia tylko `HANDOVER.md`. Weryfikacja objęła zmiany każdego obszaru oraz ich końcowe ścieżki wykonania. Unity pozostawało wyłączone.

## P2 — skarpka DDR kończy się nad gruntem przy sąsiedniej nawierzchni

- `tools/worldgen/streetscape/paved.py:480`, `:506`, `:508`, `:554`, `:595`; `tools/worldgen/streetscape/stage.py:249`. Przy równoległym chodniku lub placu promień skraca szerokość skarpki. `np.maximum` podnosi wtedy jej koniec do rzędnej wynikającej z nominalnego nachylenia. Na odcinku z małą odległością do sąsiada koniec zostaje w powietrzu. Skrócone betonowe lico już nie schodzi do gruntu, a skarpka kończy się przed obrysem sąsiada. Z boku pozostaje otwarta szczelina pod krawędzią.
- Reprodukcja `geometry()` w `artifacts/codex-review-eve-s25/repro.py`. DDR 2 × 12 m, grunt płaski na 0,72 m, nawierzchnia DDR na 1,00 m, równoległy plac 0,30 m od DDR. Szacowana z rzędnych siatki szczelina w wewnętrznym przekroju wzrosła z **0 do 0,160 m** dla `cycle_asphalt`, `cycle_asphalt_red` i `cycle_red`. Test regresji powinien sprawdzić ciągłość przekroju od lica do gruntu lub do powierzchni sąsiedniej przy ograniczonej szerokości.

## P2 — skarpka DDR wchodzi w obrys nawierzchni między stacjami

- `tools/worldgen/streetscape/paved.py:480`, `:574`, `:595`, `:598`. `_edge_keep` upraszcza prostą krawędź według planu, wysokości, normalnych i istniejącej maski `skip`. Ograniczenie skarpki działa później i bada wyłącznie promienie z zachowanych wierzchołków. Wąski zjazd, chodnik albo plac może znaleźć się w całości między promieniami. Połączenie końców skarpki pokrywa wtedy część sąsiedniej nawierzchni. Nad niższym zjazdem trawa może zasłonić nawierzchnię. Dla zbliżonych rzędnych możliwy jest z-fighting. Pokrycie w planie potwierdzono, efekt na ekranie jest `UNVERIFIED`.
- Reprodukcja `geometry()` dla tej samej DDR z sąsiadem szerokości 1 m pośrodku prostego boku. Pole przecięcia trójkątów obrzeża/skarpki z obrysem sąsiada wzrosło z **0 do 0,430 m²** dla każdego z trzech materiałów DDR. Test regresji powinien sprawdzić przecięcie całych trójkątów z obrysem nawierzchni, także gdy promienie z zachowanych stacji go omijają.

## P3 — walidacja eksportu KRTG przyjmuje krawędź odrzucaną przez playera

- `scripts/export-odbl-derivative.py:186`; `tools/worldgen/navgraph/build_route_graph.py:741`; `game/Assets/_Project/Core/Navigation/RouteGraph.cs:157`. Nowa kontrola wykrywa obcięcie pliku, ale parser Pythona akceptuje indeksy końców krawędzi poza zakresem listy węzłów. Jeśli build zawiera taką binarkę, jego prawidłowy hash weryfikuje integralność bajtów, a eksport ODbL pakuje graf. Reader playera zgłasza `edge node out of range`. To pozostała luka w dodanej walidacji. Uszkodzony graf mógł przejść eksport również przed zmianą. Występowanie takiego grafu w bieżących kaflach jest `UNVERIFIED`.
- Reprodukcja `graph_export()` ustawia początek poprawnie sformatowanej krawędzi na 99 w dwuwęzłowym KRTG v2. Eksporter zwraca sukces i zapisuje plik w ZIP. Test regresji powinien sprawdzić kryteria playera dla wersji 1 i 2, w tym zakres końców krawędzi, indeks nazwy i minimum dwóch punktów.

## Pozostałe sprawdzenia

- **Zwykłe nawierzchnie.** Dla `yard_asphalt`, `yard_concrete`, `yard_gravel`, `sidewalk_paving` i `sidewalk_slabs` porównanie syntetycznych krawędzi wykazało identyczne wierzchołki i indeksy przed i po. Zmiana `plot_lawn` sprowadza skarpę do pionowej ścianki. W tej próbce zmniejsza powierzchnię skarpy poza obrysem z 12,197 do 0 m². Części `stage.py` odpowiedzialne za wysokości i obrysy powierzchni korzystają z tych samych wejść co przed scaleniem. Budowa siatek została przesunięta za formowanie terenu, żeby DDR mogła czytać `zc`.
- **Materiały regionów.** `RegionImporter.cs:164–195` tworzy materiały z manifestu i zwraca je przed odczytem katalogu. Dotyczy to m.in. `mixed_sidewalks`, `town_kerb` i tintu `verge_grass`. Katalog działa przy kluczu nieobecnym w manifeście, np. `monument_notice`, i zapisuje materiał w katalogu bieżącego regionu (`RegionImporter.cs:430`). Plik `.mat` pozostały na dysku po imporcie starszej wersji może zostać zaktualizowany, jeśli jego ID wypada z manifestu, lecz GLB nadal go używa. Test katalogu potwierdza zgodność definicji z Pythonem. Proponowany test Unity dla lidera powinien zaimportować dwa regiony z różnymi definicjami tego samego ID i trzeci z brakującym `monument_notice`, a następnie porównać właściwości i GUID-y po drugim imporcie.
- **Shader kostki.** `WorldPbrMaterials.cs:269–285` ogranicza `_PavingAverage` do `sidewalk_paving` z zestawem `paving_20x10_grey`. `WorldPBR.shader:446–461` stosuje wygaszenie w wariancie `_KAMION_WORLD_DETAIL` z `_GRIME` i omija typy 2–3 mieszanego chodnika. Wspólny zestaw tekstur placów zachowuje pliki źródłowe. Kompilacja wariantów i wygląd `UNVERIFIED`.
- **Fala 18.** Sprawdzono przygotowanie, kolejkę 18 + 29, KNAV przed znacznikiem `.world`, finał i publikację 54 importów. Odczyt kodu potwierdza pełne porównanie ścieżek i hashy w `Publish-TileImport`, włącznie z `.meta`. Przejrzano również dokumenty odbioru #11, skrypt `decisions.py` i wcześniejszą recenzję włączoną do tej migawki.
- **Windows.** Kolejność C# oparta na szesnastkowym zapisie bajtów ścieżki jest równoważna sortowaniu UTF-8 w Pythonie. Próba dwóch plików potwierdziła ten sam hash. `postbuild` zapisuje powiązanie migawki przy zgodnych danych i odrzuca je po podmianie pliku playera. Testy `tests/dist` objęły też weryfikację pomiaru po podmianie `Kamion_Data`.

**Testy:** 163/163, w tym 62/62 czterech bramek GIS. Wykonano `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`, `test_pavements_0237.py`, `test_unity_streetscape_materials.py` i `tests/dist` przez `wgpy.cmd`. Logi i reprodukcja są w `artifacts/codex-review-eve-s25/`. Wyniki geometryczne dotyczą danych syntetycznych. Render High clear/overcast, kompilacja Unity i pomiary wydajności pozostają `UNVERIFIED`.

---

# Przegląd wcześniejszych scaleń z 29 listopada 2026

Migawka `620d15cfb` obejmuje 19 scaleń z pierwszego rodzica `main` od 09:30 CET (od `ee79f71c1` do `620d15cfb`). Sprawdzono różnice każdego scalenia oraz końcowe ścieżki wykonania w migawce. Porównanie sumaryczne zaczyna się od `9b6847804`. Nowszy wówczas commit `aea1ed63d` zmieniał wyłącznie `HANDOVER.md`.

**Wynik:** 5 znalezisk, w tym 1 P1, 3 P2 i 1 P3. Cztery bramki GIS przeszły 62/62. Symulacje poniżej używają danych testowych lub plików odczytanych z worktree. Każda reprodukcja zapisuje wyłącznie w lokalnym `artifacts/`.

## P1 · Postbuild może przypisać migawkę nawigacji z poprzedniego buildu do nowego playera

- Miejsca: `game/Assets/_Project/Editor/Build/BuildCommands.cs:247`, `:252`, `:258`, `scripts/postbuild-windows.py:156`, `scripts/package-windows.py:432`.
- Scenariusz: bezpośredni batchmode `BuildWindowsPlayer` zapisuje Windows do używanego wcześniej katalogu. Gdy bieżący BuildReport pominie wymagany zasób, metoda wraca z ostrzeżeniem, zostawiając poprzednie `odbl-assets`. Gdy bieżący raport zawiera mniej par regionalnych, nadpisywane są tylko ścieżki wymienione w raporcie. Postbuild liczy hash zastanego katalogu i zapisuje go obok hasha nowego `Kamion_Data`. Pakowanie potrafi zaakceptować taką parę z oświadczeniem odbioru dla nowych hashy. Standardowe `build-windows.ps1:124` usuwa katalog wyjściowy przed buildem, co ogranicza ten scenariusz do ścieżki z ponownym użyciem katalogu.
- Reprodukcja: `repro.py` tworzy poprawną strukturalnie kopię KRTG i ofertę, podmienia dane playera, pozostawia migawkę i ponownie wywołuje postbuild. Identyfikator treści zmienia się z `f0c320e34483` na `2fe17590604b`, ZIP pozostaje identyczny, a `--release --dry-run` zwraca 0. Test integracyjny dla lidera powinien wykonać dwa buildy do tego samego wyjścia, w drugim pominąć jedno wejście raportu i wymagać bieżącej migawki albo odrzucenia paczki. Ścieżkę Unity zweryfikowano statycznie.

## P2 · Reimport potwierdza publikację katalogu z nadmiarowymi plikami

- Miejsca: `artifacts/regen-wave-17-s25/reimport-all.ps1:179`, `:183`, `artifacts/regen-wave-17-s25/reimport-files.ps1:2`, `:84`, `game/Assets/_Project/World/Import/RegionImporter.cs:154`.
- Scenariusz: po ponownym imporcie worker może mieć mniej plików w `Chunks`, ponieważ importer odtwarza ten folder. Koordynator bierze listę z workera i używa jej do hashowania katalogu docelowego. Nadmiarowe zasoby i ich `.meta` nie wpływają na hash. Przy różnych bajtach plików wspólnych kopiowanie `robocopy /E` również zachowuje pliki występujące wyłącznie w celu. Koordynator może zapisać `reimport.complete` dla katalogu zawierającego pozostałości wcześniejszej generacji.
- Reprodukcja: `repro.ps1` podaje identyczne bajty dla 11 oczekiwanych plików. Cel ma dodatkowo `Chunks/old.asset` i `.meta`. `Publish-TileImport` kończy się sukcesem, a cel dalej ma 13 plików. Test regresji powinien wymagać równości listy ścieżek i hashy przed potwierdzeniem publikacji.

## P2 · Wznowienie #11 ufa staremu build-id po podmianie Kamion_Data

- Miejsca: `scripts/pc-metrics-run.ps1:30`, `artifacts/build11-s25/measure.ps1:81`, `:318`.
- Scenariusz: część `Kamion_Data` zostaje nadpisana w używanym katalogu bez odtworzenia `build-id.json`, na przykład przy kopiowaniu danych do lokalnej paczki pomiarowej. Helper hashuje EXE i pobiera zapisany `contentHash`, który pozostaje z poprzedniego playera. `Measure -Resume` pomija job, a `Summary` przypisuje dawny wynik aktualnemu katalogowi. Pakowanie ma niezależną kontrolę bajtów `Kamion_Data` w `scripts/package-windows.py:344`.
- Reprodukcja: `repro.ps1` podmienia `Kamion_Data/level0` przy tym samym EXE i build-id. SHA-256 danych się zmienia, a oryginalny `Read-Measurement` nadal zwraca poprzedni `PASS`. Test regresji powinien odrzucać zmianę treści przed użyciem raportu.

## P2 · Fala 17 odświeża trasę sceny, podczas gdy KNAV zachowuje trasę sprzed regeneracji

- Miejsca: `artifacts/regen-wave-17-s25/common.ps1:154`, `:161`, `artifacts/regen-wave-17-s25/commit.ps1:27`, `tools/ui/build_nav_map.py:235`, `game/Assets/_Project/UI/CabDisplays/NavLayout.cs:320`.
- Scenariusz: po regeneracji trasa startowa w `route_start.json` może zmienić przebieg. Import sceny czyta ten JSON, ale łańcuch pomija generator KNAV. Krok commita uwzględnia ścieżki `.bytes` tylko wtedy, gdy ich bajty są zmienione na dysku. Kabina może rysować starszą linię w widoku używającym `NavMapData.Route`, choć scena ma nową trasę. Migawka ODbL może poprawnie skopiować te same starsze bajty z playera.
- Reprodukcja: uruchomić `wgpy.cmd -u tools/ui/build_nav_map.py --region tykocin --out-dir artifacts/codex-review-day29-s25/knav-current`, następnie `repro.py`. W migawce Tykocin z biblioteki ma 1271 punktów trasy, generator daje 1280. Obie wersje mają identyczne 166 dróg i 931 obrysów. Porównanie wykrywa też znany skutek zachowania tras v1 podczas migracji. Test regresji powinien sprawdzić świeżość KNAV po zmianie `route_start.json` w normalnym przebiegu fali.

## P3 · Eksporter przyjmuje ucięty KRTG z poprawnym nagłówkiem

- Miejsca: `scripts/export-odbl-derivative.py:173`, `:179`, `:207`, `game/Assets/_Project/Core/Navigation/RouteGraph.cs:137`.
- Scenariusz: gdy plik grafu kończy się bezpośrednio po magic i wersji, eksporter uznaje parę KNAV/KRTG za kompletną i publikuje graf jako poprawną pozycję manifestu. Odbiorca napotyka koniec pliku przy próbie odczytania liczby nazw. Ryzyko dotyczy wejścia z uciętym zasobem. Nie stwierdzono takiego pliku w użytej do porównania parze Tykocina.
- Reprodukcja: `repro.py` zastępuje testowy KRTG sześcioma bajtami nagłówka. `--release --dry-run` zwraca 0. Obecny test eksportu sam używa atrapowego payloadu KRTG (`tests/dist/test_export_odbl_derivative.py:38`). Test regresji powinien odrzucać brak wymaganych sekcji grafu i zachować odczyt poprawnych v1/v2.

## Pokrycie i ograniczenia

Przejrzano zgodność układu czytnika i generatora KNAV v1/v2, cache indeksów cienia kontaktowego i danych kamery URP, konfigurację Visual QA klasy IV, rebind skrętu, przeliczenia audio, bramki GIS, reimport, pakowanie, generatory oznakowania, zieleni pasa dzielącego, oświetlenia, pojazdów i wypieku zasłonięcia nieba. Scalania z raportami oraz generatami uwzględniono przez ich zmiany danych i powiązania ze ścieżkami importu. W sprawdzonych ścieżkach C# runtime/GC nie potwierdzono dodatkowego błędu. Czas i alokacje playera, zgodność rzeczywistego BuildReport z ofertą i odbiór wizualny pozostają `UNVERIFIED`.

- Cztery pliki bramek GIS i `tests/dist` dały 122 passed w 83,72 s, w tym 62 GIS i 60 dist.
- Dodatkowe testy znaków, czytników grafu, banków/poboczy, mostu, cieni pojazdów, atlasu oraz szwu service-road dały 92 passed w 35,69 s.
- Polecenia diagnostyczne: `pwsh -NoProfile -File artifacts/codex-review-day29-s25/repro.ps1` oraz `wgpy.cmd artifacts/codex-review-day29-s25/repro.py` po regeneracji KNAV do katalogu dowodów.
- Nie uruchamiano Unity, buildu, reimportu ani pełnego GIS. Nie wykonano i nie oceniano nowych PNG High clear/overcast zgodnie z ograniczeniem do przeglądu statycznego.

Pełne logi i pliki reprodukcji są w `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-review-day29-s25`.
