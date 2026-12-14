# Świat w runtime — codex-swiat-runtime-s25

14–15.12.2026 • gałąź codex-swiat-runtime-s25 • prototyp techniczny, bez zgody na migrację produkcyjną

**Rekomendacja dla lidera. Najpierw wspólna biblioteka tekstur i kontrolny build trzech regionów. Równolegle poprawić przekrój jezdni i szwy. Zachować ścieżkę scen #12.** Wszystkie 338 plików tekstur z raportu knyszyn-w ma identyczny SHA-256 w katalogach Bojar i Wygody. W samym BuildReport przypisano z tej puli odpowiednio 338, 330 i 332 ścieżki (726,630, 725,143 i 725,056 MB przed kompresją). Sprawdzić jeszcze ustawienia importu, licencje i efekt w gotowym playerze. [Skróty](same.json) i [rekordy pakowania](packed.tsv).

## Próba A/B

Knyszyn-w, zachodni wylot DK65, pola i skraj miasta. Wybrany ze względu na dostępność kompletu GIS, sceny z #12 oraz kamer. Wygoda to miejski odcinek DK19 według ADR 0290. Dodatkowa próbka wiejska podlaskie-102-083 i Bagnówka–Sowlany pochodzą z produktów poza #12.

|Miara|Przed, scena High Tile|Po, KTL1|
|---|---:|---:|
|Lokalny koszt danych|499,850 MB za cztery sceny i przypisane zasoby w #12|0,820961 MB sam strumień, bez biblioteki|
|Ładowanie addytywne / generacja wraz z oczekiwaniem na klatki|378,981 ms|351,817 ms|
|Szczyt working set do zakończenia ładowania|401,846 MB|388,559 MB|
|Szczyt working set do końca próby|515,990 MB|441,303 MB|
|FPS z 1080 klatek|220,384|194,062|
|p50 / p95 / p99 ms|3,858 / 6,899 / 7,227|4,719 / 6,564 / 6,656|

Tylko pomiar techniczny. Jeden player Win64 laboratoryjny, dwa osobne procesy, GTX 1070, High 1920 × 1080, vSync wyłączony. Scena startowa obu zawiera materiały i prototypy. Przed wczytuje dodatkowo scenę High Tile skopiowaną z importu #12 i aktywuje Chunk oraz WorldInstances. Po czyta KTL1 z dysku. Timer startuje po załadowaniu sceny startowej. Rozmiary obejmują różną zawartość. Nie wyliczam współczynnika kompresji całej gry. Pamięć to maksimum rezydentne procesu według Windows GetProcessMemoryInfo, nie private bytes ani VRAM.

Każde ujęcie ma 45 klatek rozgrzewki, zrzut, 30 klatek przerwy i 180 próbek. Przed i po używają tej samej kolejności, bez przejazdu, ruchu i pojazdu. Pomiary w trakcie innych prac na komputerze. Średni FPS spadł o około 12%, mediana klatki wzrosła. Sprawdzić koszt komórek instancji, brak HLOD i LOD gruntu profilerem. Przyczyna UNVERIFIED.

Według docs/PERFORMANCE_BUDGETS.md i tools/pcperf/budgets/pc-budgets.json (zalecany, WORKING_VALUE) progi High 60 FPS, p50/95/99 16,7/18,5/25 ms i ładowanie do 20 s są spełnione w krótkiej próbie statycznej. Brak pełnego protokołu pc-metrics, pięciosekundowej rozgrzewki, ruchu, pomiaru GC, draw calls, trójkątów i VRAM. **Budżet generowania niespełniony.** 47 oddań sterowania, najdłuższy zmierzony fragment głównego wątku 24,800 ms wobec 3 ms WORKING_VALUE. Licznik fragmentów nie obejmuje samego odczytu, oczekiwania na Job ani całej klatki. FPS mierzone dopiero po utworzeniu świata.

## Kamery kontrolne

Lewo przedstawia stan przed, prawo po. Kolejne wiersze odpowiadają dk65_polna, dk65_fields_nw, goniadzka_above z Data/Regions/knyszyn-w/control_cameras_place.authored.json. Użyłem testu visual QA bezpośrednio w playerze przez QualityProfileApplier, EnvironmentLighting i ScreenCapture. Skrypt edytorowy scripts/visual-qa.ps1 nie uruchamia tej coroutine. Oba zestawienia obejrzałem. Pełne PNG obok raportu mają nazwy before/after-pogoda-kamera.png.

![High clear, scena i runtime](clear.png)

![High overcast, scena i runtime](overcast.png)

- Polna. Widać podobne rozmieszczenie drzew i słupów. Znikają rów, przewody, pobocze, linie i szczegóły elewacji. Brzeg asfaltu odstaje od terenu.
- Pola. Na prawo jednolity materiał z widocznymi pasami i pustym horyzontem. Brak podziału działek, oznakowania, śladów i poboczy. Zachmurzenie uwidacznia powtarzanie tekstury.
- Widok z góry. Zamiast wysp i łuków nakładające się wstęgi, miejscami przecinane przez grunt. Budynek bez detalu. Nie kwalifikuje się do jazdy ani bramki docs/06.
- Pierwszy przebieg odrzucony po inspekcji. Nieaktywne chunki sceny, niedopasowane nazwy drzew i zerowy odczyt pamięci. Po poprawce [log](after.log) potwierdza 12345 instancji i zero pominiętych. Użyto wyłącznie powtórnego pomiaru.

## Metoda audytu

MB = 10⁶ B. #12 c4ba86cd50, content 326a5ef9fd32. E:/kamion-wt/build12-s25/artifacts/build12-s25/etap2/win, data.unity3d 44387730725 B. LastBuild.buildreport wskazuje ten sam exe i 44602039733 B całego buildu. Indeks UnityFS rozliczony po blokach. Wspólny blok graniczny przypisany proporcjonalnie do zakresu bajtów, więc wyniki per plik są przybliżone. [Numery scen](levels.txt) wiążą level i sharedassets z czterema scenami regionu. Łącznie 44235549638 B przypisane do 81 regionów, średnio 546,118 MB. Zależności wspólne mogą obciążać pierwszy region. High i Low współdzielą dane, usunięcie jednej sceny nie daje oszczędności równej jej grupie.

[Indeks](blocks.json), [koszty](player.json), [produkty](audit.json). BuildReport grupuje zasoby źródłowe przed kompresją. Mesh chunk zawiera wiele warstw. Nie można z tych rekordów jednoznacznie przypisać skompresowanych bajtów do asfaltu, domów, propsów i roślinności. Rozbicie semantyczne w tabeli GIS liczy bufferViews według nazw siatek, wspólny widok tylko przy pierwszym użyciu. Other obejmuje nierozpoznane siatki, overhead pozostałe bajty GLB, w tym obrazy i opis. Instances zawiera roślinność i inne punkty, props to katalog dodatkowych produktów, ortho to pliki źródłowe. Suma GIS obejmuje również pliki pomocnicze. Produkty robocze z Data/raw/derived mogą pochodzić z innej regeneracji niż #12. Dwa dodatkowe źródła to artifacts/produkty-podlasie i artifacts/codex-bialystok-produkty2-s25/produkty. WORLD_MEMORY to liczby z tile_graph.json oznaczone tam ESTIMATED, nie pomiar pamięci playera.

### Player po kompresji, MB

|Miara|bialystok-bojary|bialystok-wygoda|knyszyn-w|
|---|---:|---:|---:|
|Sceny łącznie|2.547|1.143|0.685|
|sharedassets łącznie|886.316|800.827|499.165|
|Suma|888.863|801.970|499.850|

### BuildReport przed kompresją, MB

|Miara|bialystok-bojary|bialystok-wygoda|knyszyn-w|
|---|---:|---:|---:|
|Tekstury|744.236|741.697|726.630|
|GI|27.962|27.962|27.962|
|Instancje i prototypy|22.928|28.392|12.453|
|High|658.901|508.792|131.167|
|Low|238.129|165.308|43.184|
|Inne siatki|1.070|1.026|0.699|
|Kolizje|24.049|23.789|8.324|
|Materiały|0.603|0.493|0.346|
|Razem bez scen|1717.877|1497.460|950.767|

### Produkty GIS, MB

|Miara|bialystok-bojary|bialystok-wygoda|knyszyn-w|podlaskie-102-083|bialystok-bagnowka-sowlany|
|---|---:|---:|---:|---:|---:|
|High terrain|321.429|317.064|305.824|304.251|306.030|
|High roads|51.064|35.393|5.422|3.117|9.296|
|High buildings|410.291|256.392|14.114|8.267|22.135|
|High vegetation|0.382|2.315|0.408|1.724|4.818|
|High collision|17.042|16.806|1.453|0.888|2.754|
|High other|132.763|175.842|25.001|17.797|26.873|
|High overhead|247.575|267.503|62.096|38.932|133.867|
|Low terrain|51.518|50.292|47.170|46.727|47.221|
|Low roads|42.366|29.372|4.366|2.584|7.710|
|Low buildings|20.309|25.389|1.413|0.737|2.316|
|Low vegetation|0.299|1.822|0.320|1.358|3.802|
|Low collision|17.042|16.806|1.453|0.888|2.754|
|Low other|80.491|107.018|8.538|4.186|14.408|
|Low overhead|245.772|265.973|61.574|38.488|133.123|
|instances|2.657|15.196|2.007|11.225|36.099|
|props|14.393|13.155|13.229|13.153|12.768|
|signs|1.713|0.418|0.262|0.222|0.174|
|textures|12.504|12.504|12.504|12.504|8.840|
|ortho|18.377|19.338|16.134|14.290|15.752|
|heightmap|12.576|12.693|12.083|12.556|12.548|
|total|1723.588|1662.033|612.981|551.045|821.464|

### Import Unity bez meta, MB

|Miara|bialystok-bojary|bialystok-wygoda|knyszyn-w|
|---|---:|---:|---:|
|total|2634.547|2172.782|1092.901|
|Instances.asset|50.021|65.187|26.999|
|WorldGI_1m.asset|44.740|44.740|44.740|
|WorldGI_2m.asset|11.186|11.186|11.186|
|scene/Low|21.022|6.979|5.598|
|scene/High|21.791|7.882|6.054|
|Collision|49.593|48.936|17.356|
|Materials|2.221|2.149|2.127|
|Meshes/Meshes|8.284|7.467|2.808|
|Textures|625.323|624.632|624.542|
|Meshes/High|1321.238|1020.635|263.850|
|Meshes/Low|479.128|332.989|87.640|

### WORLD_MEMORY, wartości z tile_graph

|Miara|bialystok-bojary|bialystok-wygoda|knyszyn-w|
|---|---:|---:|---:|
|worldMemoryMB|252.400|189.000|54.000|
|worldMemoryHighMB|622.400|491.600|129.200|

### Player High 1920 × 1080

|Miara|FPS|p50 ms|p95 ms|p99 ms|max ms|>33,3 ms (%)|
|---|---:|---:|---:|---:|---:|---:|
|before clear|218.235|3.849|7.099|7.304|26.764|0.000|
|before overcast|222.576|3.878|5.711|5.883|44.009|0.370|
|before razem|220.384|3.858|6.899|7.227|44.009|0.185|
|after clear|194.032|4.702|6.538|6.627|24.544|0.000|
|after overcast|194.092|4.724|6.604|6.687|6.852|0.000|
|after razem|194.062|4.719|6.564|6.656|24.544|0.000|

## Format i migracja

KTL1 820961 B. Graf z nagłówkiem 18498 B, teren 616480 B, domy 5224 B, punkty 180687 B, kamery 72 B. Dwukrotny eksport dał SHA-256 42AC6D6CB19CF47029CC07DC0DC831B795E6984F9B2AA85CA8E945B5C0B936AA. 47 krawędzi i 348 uproszczonych brył. Bez losowania. Weryfikacja zgodności generowanych buforów między CPU oraz zapisów pozostaje otwarta. Burst i Jobs obsługują wysokości. Budowa indeksów, geometrii dróg i brył, publikacja oraz gotowanie colliderów jezdni i ścian pozostają na głównym wątku. Brak kolizji poboczy i propsów. Dach płaski lub dwuspadowy według progu wysokości. Materiały importowane i gotowe prototypy, bez pełnej typologii, landuse, orto, dokładnych obrysów, rekonstrukcji skrzyżowań i pełnego profilu.

Powielenie samego przykładu 5065 razy dałoby 4,158 GB. Nie reprezentuje miast. Docelowy scenariusz KTL2 z ADR 0546 wynosi 1,981072 MB/kafel, 10,034 GB przed biblioteką, WORKING_VALUE. Budżet biblioteki i koszt Polski pozostają UNVERIFIED. Sprawdzić na próbie warstwowej po deduplikacji. Dla 100–200 GB Polski wykonać spis klas, policzyć sumę liczność × średnia danej klasy i dodać bibliotekę raz.

W ADR 0546 opisano kontrakt, zapis, deterministyczność i migrację. Offline pozostają ingest, korekty GIS, graf, typologia i dobór punktów. Runtime przejmuje teselację, LOD, instancje i pas fizyczny. Po próbie biblioteki przetestować parę sąsiadów i kontrakt anulowania, następnie adapter per kafel w WorldStreamer oraz budżet scratch w StreamingPolicy. Dopiero po próbie trasy, szwów, zapisów i wydajności dopuścić zmianę dystrybucji. [20 rozłącznych kart](zadania/). Najpierw 01–02, następnie 03–08, 09–15, 16–19 i na końcu 20.

## Odtworzenie i zmienione pliki

- docs/adr/0546-kafel-runtime.md, STATUS.md, tools/tilelab/ oraz game/Assets/_Project/World/Runtime/Procedural/ wraz z nowym asmdef i meta. Scena generowana przez LabBuild do game/Assets/_Generated/World/TileLab.unity. Bez zmian w pakietach, istniejących asmdef, ProjectSettings i ścieżce #12. Unity utworzyło dodatkowy nieśledzony bialystok-antoniuk_route.bytes.meta poza prototypem, pozostawiony bez commitu zgodnie z zakazem kasowania meta.
- W świeżym worktree z danymi uruchomić pwsh tools/tilelab/prepare.ps1 tylko raz. W tym worktree kopia jest już gotowa. Potem przez cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd kolejno tools/tilelab/audit.py i tools/tilelab/pack.py. Uruchomić pwsh tools/tilelab/build.ps1. Po zakończeniu przez ten sam wgpy.cmd wykonać tools/tilelab/player.py i tools/tilelab/compare.py. prepare i player zakładają wskazany snapshot #12.
- [Testy](tests.log) 77 passed w czterech wskazanych modułach. [Build](build.log), [przed](before.txt), [po](after.txt), [klatki przed](before.csv), [klatki po](after.csv). Próbka KTL i pełne logi lokalnie w katalogu dowodów. Nie dystrybuować danych ani builda bez przeglądu licencji.
