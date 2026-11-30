# Przegląd scaleń z 30 listopada 2026

Stan kodu `ee4fb1023`. Pierwszy rodzic `main` od 00:00 czasu lokalnego zawierał `9b600f672` (NaN DDR), `7dcba2cd9` (wyniki fali 18), `ddd4637d5` (limit skarpy DDR, QA terenu, test map aut) oraz `1c4ef3449` (reimport). Przegląd objął wskazane zmiany kodu i zgodność wersjonowanych wyników fali z testami budżetowymi.

## P1 · Kontrola miejsca może zablokować wznowienie zachowanego reimportu

[reimport-all.ps1:25](artifacts/regen-wave-18-s25/reimport-all.ps1#L25), [reimport-all.ps1:31](artifacts/regen-wave-18-s25/reimport-all.ps1#L31), [reimport-all.ps1:151](artifacts/regen-wave-18-s25/reimport-all.ps1#L151), [reimport-all.ps1:188](artifacts/regen-wave-18-s25/reimport-all.ps1#L188). Scalenie `1c4ef3449`.

Zwykły błąd robotnika kończy jego skrypt i zwalnia blokady przez `finally`. Koordynator czeka na pozostałe kolejki, a przy błędzie lub przerwaniu publikacji zostawia checkouty do wznowienia. Sprzątanie checkoutów działa po sukcesie bieżącego planu, domyślnie. README każe wznowić na tym samym HEAD z tą samą liczbą kolejek. Tymczasem obie początkowe bramki żądają pełnych budżetów wszystkich robotników, gdy istniejące checkouty już obniżyły wolne miejsce. Odliczanie na linii 137 zaczyna się dopiero po przejściu tych bramek. Zmiana podziału lub seeda tworzy kolejne checkouty i nawet po sukcesie sprzątanie obejmuje tylko nowy plan.

Reprodukcja bez Unity: `pwsh -NoProfile -File artifacts/codex-review-morning-s25/repro-reimport.ps1`. Model dwóch kolejek z budżetem 13 GiB każda startuje przy 70 GiB wolnego. Po błędzie zostają dwa checkouty po 10 GiB i 50 GiB wolnego. Wznowienie żąda 66 GiB i odpada. Z tymi samymi checkoutami zweryfikowanymi przed bramką potrzebowałoby jeszcze 46 GiB. [Wynik fixture](artifacts/codex-review-morning-s25/repro-reimport.txt)

## P1 · Specyfikacja wiaduktu Bieżeństwa rozjechała się z metadanymi modelu

[viaduct_biezenstwa.spec.json:592](Data/Regions/bialystok-industrial-c/generated/landmarks/viaduct_biezenstwa.spec.json#L592), [viaduct_biezenstwa_meta.json:117](art-source/world/landmarks/viaduct_biezenstwa/viaduct_biezenstwa_meta.json#L117), [test_hero_bridge.py:49](tests/gis/test_hero_bridge.py#L49). Scalenie `7dcba2cd9`.

W jednej stacji `zc`, `zl` i `zr` zmieniły się z 139,668 na 139,667 m. Wersjonowany model nadal deklaruje hash poprzedniej specyfikacji. To łamie bramkę `test_asset_matches_spec`. Przy kolejnej regeneracji z taką specyfikacją loader uzna asset za nieaktualny. Jeżeli Blender będzie niedostępny lub jego przebieg nie da zgodnego modelu, generator może pozostawić wariant generyczny. Wygląd już zaimportowanej sceny pozostaje `UNVERIFIED`. [Walidacja generatora](tools/worldgen/streetscape/hero_bridge.py#L345)

Reprodukcja: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-morning-s25/repro-viaduct.py`. Hash specyfikacji i meta są zgodne na `7dcba2cd9^1` (`5abc8899…`). Od `7dcba2cd9` spec ma hash `8f498313…`, a meta nadal `5abc8899…`. [Porównanie obiektów Git](artifacts/codex-review-morning-s25/repro-viaduct.txt)

## P2 · Pod licem DDR może zostać otwór pomiędzy stacjami

[paved.py:575](tools/worldgen/streetscape/paved.py#L575), [paved.py:585](tools/worldgen/streetscape/paved.py#L585), [paved.py:677](tools/worldgen/streetscape/paved.py#L677), [conform.py:383](tools/worldgen/terrain_mesh/conform.py#L383). Scalenie `ddd4637d5`.

Uproszczenie krawędzi opiera się na przebiegu i niwelecie DDR. Pozostawia długi prosty odcinek, choć pod nim teren może opaść. Stopę lica kod wyznacza z próbek gruntu tylko w końcowych stacjach, więc jej dolna krawędź przebiega po prostej nad zagłębieniem. Zapas 0,06 m tego nie pokrywa. QA `cycle_retaining` liczy trójkąty i maksymalną rozpiętość wysokości, bez pomiaru styku stopy z gruntem. Test równoległego sąsiada korzysta z płaskiego terenu.

Reprodukcja: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-morning-s25/repro-ddr.py`. Płaska DDR i równoległy sąsiad wymuszają lico. Na siatce z zagłębieniem przy x=8 m produkcyjne `_edges` wyprowadza lico między x=4 a x=12 m. W środku spód lica jest na 0,660 m, a grunt na 0,200 m. Otwór ma 0,460 m. Występowanie na konkretnym kaflu pozostaje `UNVERIFIED`. [Przekrój liczbowy](artifacts/codex-review-morning-s25/repro-ddr.txt)

## P2 · Budżet miejsca pomija koszt publikacji

[reimport-worktrees.ps1:27](artifacts/regen-wave-18-s25/reimport-worktrees.ps1#L27), [reimport-all.ps1:170](artifacts/regen-wave-18-s25/reimport-all.ps1#L170), [reimport-files.ps1:108](artifacts/regen-wave-18-s25/reimport-files.ps1#L108). Scalenie `1c4ef3449`.

Plan szacuje checkouty i ich wyniki jako `WORKING_VALUE`. Na etapie publikacji wszystkie checkouty nadal zajmują dysk. Publikacja kopiuje pliki do docelowego Assets, a ewentualne stare pliki przenosi do kwarantanny na tym samym woluminie. Bramka dopuszcza publikację przy co najmniej 40 GiB wolnego, z kosztem kolejnego zapisu równym zero. Przy nowym kaflu lub wzroście istniejącego wyniku może zejść poniżej rezerwy, a następna bramka zatrzyma już częściowo opublikowany przebieg. Plan nie ma też oddzielnej pozycji na wspólny staging biblioteki. Rzeczywisty szczyt dyskowy na pełnym reimporcie pozostaje `UNVERIFIED`.

Reprodukcja: `pwsh -NoProfile -File artifacts/codex-review-morning-s25/repro-reimport.ps1`. Przy 41 GiB wolnego bramka przechodzi. Symulowany dodatkowy zapis 2 GiB pozostawia 39 GiB, więc następna publikacja jest blokowana. Fixture odtwarza warunek programu bez zapisu dużych plików. [Wynik fixture](artifacts/codex-review-morning-s25/repro-reimport.txt)

## Przekazanie

Najpierw odtworzyć zieloną bramkę wiaduktu. Dla reimportu objąć testem błąd robotnika, ponowienie z zachowanymi checkoutami i szczyt miejsca przy publikacji. Dla DDR zweryfikować numerycznie odcinek z zagłębieniem oraz obejrzeć High clear i overcast po kolejnej autoryzowanej regeneracji. Przegląd był statyczny z reprodukcjami Python/PowerShell.

## Wynik testów

`wgpy.cmd -m pytest -q -p no:cacheprovider` dla `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`, `test_pavements_0237.py`, `test_terrain_walls.py` i `test_car_map_fields.py` pod `tests/gis/` zakończył się wynikiem **105 PASS / 2 FAIL** w 161,32 s. Cztery obowiązkowe pliki dały **61 PASS / 1 FAIL**. Oprócz hasha wiaduktu pada `test_no_vertical_terrain_walls`, który czyta zapisany raport kafla C. Przed falą 18 raport zawierał 2 punkty (maks. 0,313 m). Od `7dcba2cd9` zawiera 191 punktów (maks. 2,161 m), w tym 114 `skirt:verge_grass` i 76 `steep_grass:verge_grass`. Ten plik pozostał identyczny po `ddd4637d5` i nie zawiera `cycle_retaining`. Wynik testu opisuje zapisane dane sprzed limitu. Wynik nowej regeneracji pozostaje `UNVERIFIED`. [Zapis weryfikacji](artifacts/codex-review-morning-s25/pytest-gis.txt)

---

# Przegląd scaleń z 29 listopada 2026 od 19:30 CET

Migawka `1cee5dfd5`, 11 scaleń z pierwszego rodzica `main`. Wynik **0 × P0, 0 × P1, 1 × P2 odziedziczony, 3 × P3 w zakresie scaleń**. Przy P2 scenariusz dotyczy powrotu do starszej wersji gry. Cienie sprawdzono statycznie oraz na archiwalnych kadrach sprzęgniętego zestawu.

## P2 — zapis przez starszą wersję usuwa ustawienia nowszego schematu

- `game/Assets/_Project/Core/Settings/PcSettingsStore.cs:65`, `:82`, `:163` i `:177`; `game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs:69` i `:93`. Odczyt przez `FromJsonOverwrite` zachowuje pola znane temu wydaniu, a informacja o nowszym schemacie trafia do logu. Model gubi obce pola jeszcze przed serializacją. „Zastosuj” lub zmiana jakości w Boot zapisuje model bieżącego schematu. Po dwóch zapisach oryginalne pola znikają również z rotowanej kopii `.bak`. To zachowanie istniało przed `dc67ea4c4` i jest zapowiedziane w komentarzu do `FromNewerVersion`.
- Test EditMode do odtworzenia w katalogu tymczasowym. Zapisz `{"schemaVersion":9,"fpsCap":75,"volumes":{"master":0.4,"futureChannel":0.25}}`. Wczytaj i sprawdź `FromNewerVersion == true`, `fpsCap == 75` i `master == 0.4`. Zmień `fpsCap` i zapisz, po czym zmień go i zapisz ponownie. `futureChannel` jest obecny w 1 z 1 plików na wejściu, w 1 z 2 po pierwszym zapisie i w 0 z 2 po drugim. To oczekiwany wynik z analizy kodu. Testu Unity w tym przeglądzie nie uruchamiano.

## P3 — odpięta naczepa ma kontaktowe plamy tylko pod osiami

- `game/Assets/_Project/Editor/Setup/TrailerAssetBuilder.cs:389` i `:405`; `game/Assets/_Project/Vehicle/Runtime/TrailerVisuals.cs:77`; `game/Assets/_Project/Vehicle/Physics/Definitions/Data/curtainsider_tridem_13_6.trailer.json:199`. Generator rejestruje w casterze sześć opon i jeden płat pod osiami. Dwie wysuwane podpory, na których stoi odpięta naczepa, nie są wejściem do cienia kontaktowego. Na płaskim przy nominalnej pozie przednia krawędź siatki płata kończy się przy z = −4,257 m, stopy stoją przy z = −2,200 m. Dzieli je **2,057 m** w układzie naczepy. Zwykłe cienie URP działają osobno.
- Reprodukcja do odbioru. DrivingLab, High, overcast, kamera z boku. Opuść podpory, rozepnij siodło, odjedź ciągnikiem. Sprawdź osobno styk stóp i styk opon. W teście PlayMode można pobrać siatkę castera po ustaleniu pozycji, sprawdzić pokrycie punktów stóp i powtórzyć po ponownym sprzęgnięciu. Brak pokrycia w nominalnej pozie wynika z geometrii. Wygląd podczas przejścia jest `UNVERIFIED`.

## P3 — brak trafienia raycastu tworzy sztuczną płaszczyznę cienia naczepy w PlayMode

- `game/Assets/_Project/Rendering/Runtime/Truck/ContactShadowCaster.cs:204`, `:225`, `:270` i `:289`; `game/Assets/_Project/Rendering/Shaders/ContactShadow.shader:22`. `Ground()` używa płaszczyzny zastępczej także podczas gry. Warunek `Application.isPlaying` ogranicza jedynie wyszukiwanie rendererów do obliczenia rzędnej. Brak trafienia w akceptowaną warstwę w promieniu 3 m może więc dać `ok == true` i pełną skonfigurowaną siłę cienia na płaszczyźnie opon. Shader mnoży kolor tła pod geometrią plamy, również gdy płaszczyzna leży nad widocznym gruntem. Dotychczasowa ścieżka ciągnika teraz zasila także naczepę.
- Test PlayMode do odtworzenia. Ustaw naczepę poziomo nad widoczną płaszczyzną położoną poniżej dolnej krawędzi opon. Odśwież z koliderem, następnie go wyłącz i odśwież ponownie. Sprawdź `LastHits == 0` oraz UV1 siatki. Niezerowa siła plamy po wyłączeniu kolidera wynika z kodu. Sprawdź obraz w High overcast z boku. Wpływ na rzeczywiste kafle i klatkę przejścia `UNVERIFIED`.

## P3 — instrukcja odbioru używa etykiet sprzed polonizacji

- `docs/owner/ODBIOR-11.md:10–12` i `:28`; aktualne etykiety w `game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:79` i `game/Assets/_Project/UI/ControlSettingsPanel.cs:236`. Tester ma szukać „Dolne szkła (klasa IV)” oraz „Zestaw dźwięków → ElevenLabs”. Interfejs pokazuje „Dolne okienka (klasa IV)” oraz „Dźwięki → nagrania”. Stare nazwy utrudniają wykonanie kroków i identyfikację zestawu dźwięków w zgłoszeniu.
- Reprodukcja. Porównaj instrukcję po `8de6b3eb9` z etykietami po `aaa76d0c4`. W grze otwórz ustawienia PC → Lusterka i osobno Panel → Ustawienia podczas jazdy. Przy aktualizacji instrukcji sprawdź też `docs/owner/CO-NOWEGO-11.md:41`. Naprawa odczytu przypisań i GPS stosuje wartości zastępcze w bieżącym przepływie. Sam błąd odczytu nie przełącza sceny na menu.

## Sprawdzone ścieżki

- **Startup.** Dla poprawnych zapisów bieżącego i wcześniejszego schematu analiza zachowania `PcSettingsStore` i `InputBindingsStore` nie wykazała nowej utraty zapisanych, obsługiwanych wartości. Brakujące pola PC zaczynają od wartości domyślnych. Przy niedającym się odczytać JSON kolejność to plik, `.bak`, PlayerPrefs, domyślne. Strojenie wejścia przeżywa błędny wewnętrzny JSON nadpisań, jeśli dokument zewnętrzny pozostaje poprawny. Prześledzono zapisany schemat 0 z `bindings`, bieżącą kopertę i odczyt w Boot oraz w jeździe. Przypisania gracza w Input System identyfikuje zachowany identyfikator wiązania. Zapisany GPS zachowuje poprawny identyfikator i jawne `-`, a współrzędne NaN/Infinity są odrzucane. Dla profilu z polami przyszłej wersji patrz P2.
- **Cienie podczas sprzęgania.** Caster jest komponentem głównego obiektu naczepy, a punkty zawieszenia aktualizują się w `TrailerVisuals` przed nim (kolejność 61 → 950). Oba pojazdy używają tej samej warstwy `Vehicle`, wykluczonej z maski cienia naczepy. Przypisanie naczepy do modelu w `VehicleBody.ConnectTrailer` wyłącza pary koliderów PhysX. Samo sprzęgnięcie i odpięcie przez siodło zmienia stan solvera bez przełączania tych par. Kontakt obu pojazdów w obu stanach obsługuje `FifthWheel`. Sześć plam dalej podąża za własnymi kołami. W tym przeglądzie efekt w ruchu, przy ponownym sprzęganiu i przy odpięciu pozostaje `UNVERIFIED`.
- **GC.** Własny kod zmiany filmu w `DrivingHud.cs:1100` używa typów wartości i istniejących komponentów. Klakson zmienia lico po zmianie stanu. Tabele tekstów powstają raz, diagnostyka odświeża się co 0,5 s, a widoczna telemetria i opis sprzęgu zachowują dotychczasowy rytm 0,2 s i 0,1 s. Pętla cienia w PlayMode używa buforów ponownie, a ścieżka naczepy pomija publikację brudu. Po rozgrzaniu autorzy odnotowali 0 próbek GC.Alloc w 500 wywołaniach castera i 0 B w 300 aktualizacjach testu klaksonu. Wynik pełnej klatki na migawce `1cee5dfd5` ma status `UNVERIFIED`.
- **DDR i fizyka.** Próba dwóch kolejnych odcinków z sąsiadami o różnych prześwitach potwierdziła mniejsze ograniczenie na wspólnej stacji (0,020 m w obu wariantach) i 0 m² nakładania betonu. Zmierzony z JSON promień maksymalnego przedniego narożnika brył sprzęgu wynosi 2,029001 → 2,024834 m. Cztery bramki GIS, nawierzchnie i zgodność wymiarów są zielone. Wyniku dynamicznego testu jackknife z xUnit ani Unity nie mierzono w tym przeglądzie.
- **DrivingLab, lusterka, dokumentacja.** Prześledzono odzyskiwanie referencji po generacji prefabów, ustawianie zestawu w podglądzie oraz przypinanie kamer A7 po spawnie. Obejrzano dostępne pary High clear i overcast dla DrivingLab, naczepy i lusterek oraz parę nocnych lusterek. W nocy osad przygasł i zarys naczepy da się odróżnić, choć obraz nadal jest ciemny. W dzień nie zaobserwowano istotnej różnicy w okienkach. Raport weryfikacyjny `3f96885c0` opisuje wcześniejszy stan `aaa76d0c4`. Krytyka kabiny `ff8dbb045` i poprzedni przegląd `eaba4f86a` wniosły dokumenty odbiorowe.

Scalenia w oknie, od najstarszego: `eaba4f86a`, `0d53b08e3` (DDR), `ff8dbb045` (krytyka kabiny), `dc67ea4c4` (start), `9f450c7dc` (fizyka), `aaa76d0c4` (polonizacja), `d3bc41e2b` (lusterka), `8fcab596a` (cienie), `064f53a64` (DrivingLab), `3f96885c0` (weryfikacja), `8de6b3eb9` (changelog). Przegląd nie wprowadza zmian produktu.

---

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
