# ADR 0291 — Direct3D 11 domyślnym API grafiki playera Windows, Direct3D 12 jako opcja (`-force-d3d12`)

Status: **Accepted** — decyzja właściciela (klik) 2026-11-18 po pomiarze A/B na GTX 1070 (D88 w `docs/11`); wdrożenie agent
`d3d11-default-s24` (gałąź `d3d11-default-s24`). Zastępuje szkic P24 `docs/adr/DRAFT-d3d11-default.md` (usunięty w tym
zadaniu; pełny tekst w historii git, commit `9fa6a763d`) — analiza kosztów D3D11 (§3 szkicu), opcje A/B/C i warunki
wycofania pochodzą stamtąd i nadal obowiązują.
Powiązane: ADR 0051 (crash `SaveCache` D3D12 w edytorze), 0260 (Windows platformą główną), 0261 (build Windows), 0266 + D76
(pomiar PC), 0270 (ustawienia PC), 0271 (paczka), `docs/reports/CRASH-2026-11-16-d3d12.md` (crash-diag-s23),
`docs/reports/RESEARCH-2026-11-16-d3d12-device-removed.md`.

## Kontekst
- 16.11.2026 player u właściciela (RTX 5070, sterownik 610.88, Unity 6000.3.28f1) padł na **D3D12** w jeździe:
  `D3D12SwapChain::Present` → `CheckDeviceStatus`, `swapchain present failed (887a0001)`, tryb pełnoekranowy wyłączny
  (raport crash-diag-s23, crash A; zgodny z publicznymi UUM-148214 / UUM-134743 — „DX12 only”). Jedno wystąpienie,
  nieodtworzone. Mitygacja już w `main`: na D3D12 tryb wyłączny → bez ramki (`ExclusiveFullscreenPolicy`, furtka
  `-allow-exclusive-d3d12`).
- Do tej zmiany `ProjectSettings.asset` nie miał wpisu Windows w `m_BuildTargetGraphicsAPIs` (lista automatyczna → player
  wybierał Direct3D 12).
- Crash przy wyjściu (crash B, `win::NewInput::Activate` w `CleanupEngine`) występuje na **obu** API — ta decyzja go nie
  dotyczy.

## Pomiar (podstawa decyzji)
Maszyna: i5-10400F (12 wątków), 64 GB, **GTX 1070 8 GB**, Windows 11 10.0.26300; exe
`kamion-0.1.0-4f5e98a16f-regions` (worktree win-build, `-dirty`; lista API automatyczna, API wymuszane `-force-d3d11` /
`-force-d3d12`, potwierdzone w `run.json` → `graphicsApi` i w `Player.log`). Scena `knyszyn` (`World_knyszyn_High`),
`-stream 1 -autopilot route -speed 50`, tier High, 1920×1080 bez ramki, VSync 0, 90 s, rozgrzewka 5 s; kolejność
przeplatana D3D12/D3D11, 2 powtórzenia; bez innych procesów Unity (`unity_before=0 unity_after=0`). Dane:
`artifacts/d3d-ab/<api>-<tryb>-r<n>/pc-report.md` (poza gitem; kopia na maszynie właściciela w katalogu main).

| przebieg | śr. FPS | czas klatki p50 / p95 / p99 [ms] | max [ms] | klatki > 100 ms | prywatna szczyt [MB] | VRAM [MB] |
|---|---|---|---|---|---|---|
| d3d11 uncapped r1 | 171,4 | 5,70 / 7,36 / 8,36 | 14,03 | 0 | 2891 | 1763 |
| d3d11 uncapped r2 | 189,8 | 5,15 / 6,54 / 7,33 | 27,09 | 0 | 2890 | 1763 |
| d3d12 uncapped r1 | 157,5 | 6,36 / 8,12 / 8,90 | 18,45 | 0 | 3266 | 1872 |
| d3d12 uncapped r2 | 153,3 | 6,47 / 8,30 / 9,45 | 29,16 | 0 | 3211 | 1872 |
| d3d11 High60 r1 | 59,9 | 16,67 / 16,67 / 16,67 | 77,15 | 0 | 2685 | 1763 |
| d3d11 High60 r2 | 60,0 | 16,67 / 16,67 / 16,68 | 18,77 | 0 | 2638 | 1763 |
| d3d12 High60 r1 | 58,6 | 16,67 / 16,67 / 26,08 | 155,97 | **4** | 3063 | 1871 |
| d3d12 High60 r2 | 60,0 | 16,67 / 16,67 / 16,67 | 17,03 | 0 | 3040 | 1871 |

Wyjście z gry (`-quit_t`, `artifacts/d3d-ab/d3d-ab.log`): D3D12 3/3 i D3D11 3/3 bez znacznika crasha.
Werdykt `pc-report` High60 (klasa `zalecany`, `WORKING_VALUE`, pomiar **informacyjny** — maszyna nie jest w
`pc-machines.json`): D3D11 PASS/PASS, D3D12 FAIL (r1: p99 26,08 ms, 0,76 % > 33,3 ms, 4 klatki > 100 ms) / PASS.
Ograniczenia: 2 powtórzenia (nie 3 jak w szkicu §4.2), jedna scena, jedna maszyna, bez klasy `min` i bez DrivingLab;
czy klatki > 100 ms w D3D12 r1 to cecha API, czy jednorazowe zakłócenie — `UNVERIFIED` (r2 ich nie ma).

## Decyzja
1. Lista API Standalone Windows x64 ustawiana kodem, nieautomatyczna: **[Direct3D11, Direct3D12]**
   (`Game.Editor.Setup.ProjectSetup.WindowsGraphicsApis` + `ApplyWindowsGraphicsApis()`, wołane z `ApplyPlayerSettings()`,
   czyli z `ApplyAll` / `scripts/setup-project.ps1`; idempotentne; test EditMode `WindowsGraphicsApiTests`).
2. Direct3D 12 zostaje w buildzie jako drugie API: `-force-d3d12` działa bez osobnego buildu.
3. Launchery postbuild (`scripts/postbuild-windows.py`): zamiast `Kamion-d3d11.cmd` / `Kamion-korytarz-d3d11.cmd` są
   `Kamion-d3d12.cmd` / `Kamion-korytarz-d3d12.cmd` (`-force-d3d12`, bez `-screen-*`), w paczce testera tak jak dotąd.
4. Mitygacja D3D12 zostaje bez zmian: `ExclusiveFullscreenPolicy` sprawdza `SystemInfo.graphicsDeviceType` w czasie
   działania, więc przy wymuszonym D3D12 tryb wyłączny nadal staje się „bez ramki”; `-allow-exclusive-d3d12` nadal go
   przywraca (test `ForcedD3D12_StillGetsExclusiveToBorderlessMitigation`).
5. Graphics jobs, filtr urządzeń D3D12, Vulkan — bez zmian. Opcja C szkicu (przełącznik API w menu) — odłożona.

## Konsekwencje i ryzyka
- **Baseline PC:** wcześniejsze liczby PC (ADR 0261, 0266/D76, pomiary s22–s24 bez `-force-d3d11`) są na D3D12. Nowe
  pomiary bramek PC i budżety D83 — na D3D11; stare raporty zostają jako historia z adnotacją API.
- **Kadry:** inny backend może różnić się w cieniach / SSAO / MSAA / sRGB. Zrzuty `screen.png` z A/B istnieją
  (`artifacts/d3d-ab/*/screen.png`), ale przegląd pętlą `visual-qa` par D3D11/D3D12 **nie był zrobiony** — `UNVERIFIED`,
  zadanie dla visual-critic.
- **Edytor:** wg dokumentacji Unity przy wyłączonym „Auto” edytor używa pierwszego API z listy → rendery VQA agentów
  przejdą na D3D11 (czy wymaga restartu edytora — `UNVERIFIED`); może to zmienić porównania z referencjami sprzed zmiany i
  przy okazji ominąć crash edytora z ADR 0051 (`UNVERIFIED`).
- **CPU wątku renderu:** D3D11 nie ma native/split graphics jobs. Na GTX 1070 przy ~1800–2100 draw calls D3D11 był
  szybszy, ale gęste kafle miejskie (D83) i słabsze CPU klasy `min` nie były mierzone — `UNVERIFIED`.
- **Crash `887a0001`:** na D3D11 dotąd nie widziany; crash D3D12 był jednorazowy, więc brak wystąpień nie jest dowodem.
- **Crash przy wyjściu (B):** bez zmian, oba API.
- Tracimy przyszły warm-up PSO przez Graphics State Collection na PC (dziś i tak tylko kolekcje Vulkan).

## Wycofanie
Warunki i kroki jak w szkicu §5.2: poprawka Unity/sterownika + 10/10 przebiegów bez crasha na D3D12, potrzeba funkcji
tylko-DX12 albo regresja D3D11. Technicznie: zamiana kolejności w `ProjectSetup.WindowsGraphicsApis` (albo powrót do listy
automatycznej) → `setup-project.ps1` → build → pomiar A/B → zamiana launcherów i docs (README paczki, `JAK-GRAC-PC.md` 1.6).

## Walidacja
- pytest `tests/dist` (launchery, paczka, README): wynik w STATUS gałęzi.
- EditMode Win64 (`pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`): wynik w STATUS gałęzi.
- Build Windows z nowymi ustawieniami + start playera bez `-force-*`: w `Player.log` `Version:  Direct3D 11.0 …` — STATUS.
- Zmiana `game/ProjectSettings/ProjectSettings.asset` (nowy wpis Windows w `m_BuildTargetGraphicsAPIs`) — **commit lidera**
  (agent zapisuje diff w `artifacts/d3d11-default-s24/projectsettings.diff`).

## Otwarte
1. VQA par D3D11/D3D12 (player High/Low) — visual-critic.
2. Pomiar klasy `min` (Low, 30 fps) i DrivingLab na D3D11; 3. powtórzenie A/B.
3. Pomiar gęstego kafla miejskiego (draw calls > 4000) D3D11 vs D3D12 — ryzyko CPU wątku renderu.

## Uzupełnienie s25 (B-381, B-431) — kompletność zestawienia offline

Uruchom `scripts/d3d-summary.py <katalog A/B>` dla katalogu zawierającego podkatalogi przebiegów z plikami
`pc-report.json`. Tabela pokazuje wszystkie przebiegi z ich werdyktami i liczbami. Pod tabelą skrypt podaje
liczbę ważnych pomiarów dla każdego API potwierdzonego przez `system.graphicsApi` z `run.json`. Raport
`INVALID` nie zwiększa licznika. Ważne raporty z werdyktem `FAIL`, `INCOMPLETE` lub `NO_BUDGET` liczą się
tak samo jak `PASS`. Kod 0 wymaga ważnego pomiaru na obu API. Przy braku ważnego pomiaru skrypt wymienia
każde brakujące API i zwraca kod 2.
Odbiór porównania wymaga także sprawdzenia warunków przebiegów oraz ich werdyktów zgodnie z ADR 0266.

Od B-466 błąd odczytu, dekodowania lub formatu `pc-report.json` daje osobny wiersz z nazwą przebiegu,
ścieżką pliku i przyczyną. Raport z błędem nie zwiększa licznika. Jeżeli pozostałe raporty pokrywają oba
API i spełniają warunek zgodności etykiet, skrypt kończy się kodem 0 i wyświetla ostrzeżenie.

Od B-472 tabela zawiera `run.buildLabel`. Skrypt porównuje etykiety wszystkich ważnych pomiarów D3D11
i D3D12 po usunięciu skrajnych białych znaków. Różne znane etykiety dają status `NIEZGODNE` i kod 2,
a pomiary nadal są widoczne. Brak etykiety daje status `UNVERIFIED` i zachowuje kod 0 przy pokryciu obu API
oraz braku sprzecznych etykiet. Wspólna etykieta potwierdza zgodność deklaracji buildu. Do odbioru porównania
należy użyć tego samego przypiętego playera i potwierdzić jego SHA-256.

Od B-477 skrypt pokazuje cel FPS z `display.targetFrameRate` obok każdego pomiaru i osobne liczniki
D3D11 i D3D12 dla każdej znanej wartości celu. Każdy znany tryb musi mieć ważny pomiar z obu API.
Brak pary daje kod 2 ze wskazaniem brakującego API w każdym niepełnym trybie. Brak lub nieprawidłowa
wartość celu daje ocenę trybu `UNVERIFIED`. Taki pomiar liczy się do ogólnego pokrycia API.
Archiwum bez celów FPS zachowuje kod 0 przy pokryciu obu API i braku sprzecznych etykiet buildu.
Taki sam kod jest możliwy przy komplecie wszystkich znanych trybów i dodatkowych pomiarach bez celu FPS.
Znany tryb nadal wymaga potwierdzonej pary. Zgodność pozostałych warunków pomiaru podlega ADR 0266.

Od B-488 pole `verdict` przyjmuje dokładnie `PASS`, `FAIL`, `INCOMPLETE`, `NO_BUDGET` lub `INVALID`.
Nieznana wartość daje wiersz błędu z przebiegiem, nazwą pola i wartością. Taki raport jest pomijany
przy liczeniu pokrycia API i trybów FPS oraz przy sprawdzaniu zgodności etykiet buildu.

Od B-508 skrypt porównuje `contentHash` ważnych pomiarów D3D11 i D3D12 z plików
`pc-metrics-meta.json` obok raportów. Obowiązuje format ADR 0276 (12 małych znaków
szesnastkowych). Różne skróty dają status `NIEZGODNE`, listę skrótów z przebiegami i kod 2.
Brak pliku lub pola w archiwalnym przebiegu daje `UNVERIFIED` i pozwala potwierdzić pokrycie API.
Błąd odczytu, JSON-u lub wartości pola daje diagnostykę ze ścieżką i kod 2. Tabela i liczniki
API oraz FPS nadal pokazują ważne pomiary.

Od B-535 podsumowanie niezależnie porównuje `exeSha256` z tych samych metadanych.
Pole przyjmuje 64 znaki szesnastkowe i jest porównywane bez rozróżniania wielkości liter.
Rozbieżność wskazuje skróty i odpowiadające im przebiegi. Rozbieżność i wadliwa wartość
dają kod 2, zachowując tabelę i liczniki. Gdy pole lub plik jest nieobecny, zgodność EXE ma
status `UNVERIFIED`. Przy kompletnym pokryciu i zgodnych znanych metadanych kod pozostaje 0.

Od B-544 wywołujący może podać plan powtórzeń, np.
`scripts/d3d-summary.py <katalog A/B> --expect 60=2 --expect 1000=2`.
Każda opcja określa minimalną liczbę ważnych pomiarów na każde API dla podanego celu
`display.targetFrameRate`. Podsumowanie pokazuje licznik wykonanych i oczekiwanych prób dla obu API,
także gdy żaden raport dla zadeklarowanego celu nie dotarł. Niedobór daje kod 2.
Dla dodatkowego znanego trybu wystarczy po jednej ważnej próbie na API.

Od B-547 w trybie `--expect` liczniki pokrycia uwzględniają identyczną treść `pc-report.json`
tylko raz, także po zmianie nazwy katalogu, kolejności kluczy lub białych znaków JSON.
Komunikat wymienia wszystkie katalogi w każdej grupie kopii. Tabela pokazuje wszystkie
raporty, a kontrola skrótów danych i EXE obejmuje metadane z każdego ważnego katalogu,
również z kopii. Przy komplecie odrębnych prób i zgodnych metadanych dodatkowa kopia
daje ostrzeżenie i zachowuje kod 0.

Od B-588 w trybie `--expect` raport liczy się do pokrycia, gdy `metrics.frame_ms.p99` jest
dodatnią, skończoną liczbą JSON. Raport z brakującym lub wadliwym p99 pozostaje w tabeli.
Ostrzeżenie wskazuje plik raportu, pole i jego wartość lub brak. Niedobór ważnych prób
daje kod 2. Tryb diagnostyczny bez `--expect` zachowuje dotychczasowy odczyt archiwów.

Od B-622 plan `--expect` wymaga pojedynczego wystąpienia każdego klucza na ścieżce
`metrics.frame_ms.p99`. Powtórzenie daje wiersz błędu z nazwą przebiegu, ścieżką raportu i nazwą
powielonego pola, także przy równych wartościach. Skrypt pomija ten przebieg w pokryciu i ostrzega
o błędnym raporcie. Jeżeli pozostałe pomiary spełniają plan i warunki zgodności, kod wyjścia to 0.

Od B-647 tabela w trybie `--expect` pokazuje `display.width`, `display.height` i
`display.qualityName`. Dla każdego zadeklarowanego celu FPS skrypt porównuje osobno te pola
w pomiarach kwalifikujących się do pokrycia. Gdy oba API mają znane wartości pola, rozbieżność
daje kod 2 i wskazuje przebiegi oraz wartości. Braki dają `UNVERIFIED` przy danym polu i zachowują
kod 0, jeśli pozostałe warunki są spełnione. Liczniki nadal pokazują pokrycie prób, także dla
ważnych pomiarów z werdyktem `FAIL`.

Od B-661 ta sama kontrola obejmuje `display.vSyncCount`. Tabela pokazuje wartość
dla każdego przebiegu. Poprawna wartość to nieujemna liczba całkowita JSON. Brak
pola lub wartość spoza tego kontraktu ma status `UNVERIFIED`. Rozbieżność zachowuje
wiersze i pokrycie prób, wskazuje wartości wraz z nazwami przebiegów i daje kod 2.
Wszystkie odrębne pomiary w ramach danego celu FPS muszą mieć zgodne znane wartości,
gdy oba API dostarczyły wartość. Poszczególne cele FPS są sprawdzane niezależnie.

Od B-675 plan `--expect` dodatkowo wymaga jednej flagi `-scene` z niepustą wartością w tablicy
`arguments` pliku `pc-metrics-meta.json`. Dla każdego zadeklarowanego celu FPS sceny są porównywane
bez rozróżniania wielkości liter. Kontrola obejmuje ważne przebiegi i ich kopie ujęte w tabeli.
Rozbieżność wskazuje wartości i przebiegi, a wadliwa deklaracja wskazuje plik oraz przyczynę.
W obu przypadkach skrypt zachowuje wiersze pomiarów i liczniki pokrycia oraz zwraca kod 2.
Bez `--expect` można podsumować archiwum bez deklaracji sceny. Załadowaną scenę potwierdza się osobno
zgodnie z ADR 0266.

Od B-689 w trybie `--expect` każde używane pole głównego obiektu `pc-metrics-meta.json`
może wystąpić tylko raz. Dotyczy to `arguments` dla zadeklarowanego celu FPS oraz skrótów
`contentHash` i `exeSha256` we wszystkich ważnych przebiegach A/B. Powtórzenie daje kod 2
i wskazuje plik, przebieg oraz pole, także przy równych wartościach i kluczach zapisanych
z ucieczkami JSON. Tabela i liczniki pokrycia nadal pokazują pomiary.

Od B-705 w trybie `--expect` ta sama kontrola raportu `pc-report.json` co dla p99
obejmuje `verdict`, `system.graphicsApi` i `display.targetFrameRate`, w tym klucze
`system` i `display`. Powielenie daje wiersz błędu ze ścieżką i polem oraz wyklucza
pomiar z pokrycia. Brak wymaganej próby daje kod 2. Jeśli pozostałe próby spełniają
plan i warunki zgodności, podsumowanie zwraca kod 0 z ostrzeżeniem.

Od B-714 plan `--expect` porównuje `system.cpu` i `system.gpu` w całym zbiorze ważnych
przebiegów, także w powtórzeniach, kopiach i dodatkowych trybach FPS. Nazwy są porównywane
po usunięciu skrajnych białych znaków. Różne wartości dają kod 2 i listę wartości z przebiegami.
Powtórzony klucz lub wartość innego typu niż tekst daje kod 2 z nazwą pliku i pola. Tabela
p99 i liczniki pokrycia pozostają widoczne. Brak pola lub pusta nazwa dają `UNVERIFIED`
i pozwalają potwierdzić pokrycie z kodem 0, gdy pozostałe warunki są spełnione.
Tryb bez planu pozostaje dostępny do odczytu archiwów. Odbiór wymaga potwierdzenia, że pomiary
wykonano na tym samym komputerze.

Od B-729 tabela w trybie `--expect` pokazuje `display.fullScreenMode`. W każdym celu FPS
objętym planem wszystkie znane tryby okna w pomiarach kwalifikujących się do pokrycia muszą
być zgodne, także między powtórzeniami. Rozbieżność wskazuje pole, wartości i przebiegi,
zachowuje liczniki prób i daje kod 2. Skrypt rozpoznaje wartości Unity
`ExclusiveFullScreen`, `FullScreenWindow`, `MaximizedWindow` i `Windowed`. Brak pola lub
inna wartość daje `UNVERIFIED` i pozwala potwierdzić pokrycie. Powielony klucz w raporcie
podlega tej samej kontroli co `display.targetFrameRate`. Tryb bez planu zachowuje odczyt archiwów.

Od B-733 ta sama kontrola w trybie `--expect` obejmuje `display.width`, `display.height`,
`display.qualityName` i `display.vSyncCount`. Powtórzenie klucza wyklucza pomiar z pokrycia
i wskazuje ścieżkę raportu oraz nazwę pola, także przy identycznych wartościach i kluczach
zapisanych z ucieczkami JSON. Tryb bez planu zachowuje odczyt archiwów.

Od B-768 plan `--expect` porównuje także deklaracje `-stream`, `-autopilot` i `-speed` z
tablicy `arguments` w metadanych każdej ważnej próby, w tym kopii, osobno dla każdego
zadeklarowanego celu FPS. Sprzeczne wartości, zestawienie jawnej wartości z brakiem flagi
i powtórzenie flagi dają kod 2 ze wskazaniem pola i przebiegów. Tabela i liczniki pokrycia
nadal pokazują pomiary. Zgodność pola pominiętego w całej parze ma status `UNVERIFIED`.
Prędkość jest porównywana liczbowo w przebiegach z autopilotem. W przejazdach ręcznych jej
wartość nie bierze udziału w porównaniu. Rzeczywiste uruchomienie streamingu i autopilota
potwierdza się w logach playera przy odbiorze.

Od B-784 kontrola powielonych kluczy w trybie `--expect` obejmuje również
`run` i `run.buildLabel`. Raport z powtórzeniem wskazuje ścieżkę i pole
oraz wypada z pokrycia, także przy identycznych wartościach i kluczach
zapisanych z ucieczkami JSON. Brak etykiety zachowuje status `UNVERIFIED`.
Tryb bez planu zachowuje dotychczasowy odczyt archiwów.

Od B-800 wymaganie zgodności znanych wartości z B-729 obejmuje wszystkie pięć pól
obrazu. W każdym zadeklarowanym celu FPS skrypt porównuje odrębne pomiary
kwalifikujące się do pokrycia, także powtórzenia jednego API przy braku pola we
wszystkich próbach drugiego API. Rozbieżność daje kod 2 i `NIEZGODNE` z wartościami
i nazwami przebiegów. Próby z brakami nadal otrzymują `UNVERIFIED`, także przy
rozbieżności tego samego pola. Same braki pozwalają potwierdzić pokrycie z kodem 0
przy spełnieniu pozostałych warunków.

Od B-809 plan `--expect` dodatkowo wymaga dodatniej liczby całkowitej JSON w
`metrics.frames_window`. Brak lub wadliwa wartość zachowuje wiersz pomiaru, daje
ostrzeżenie ze ścieżką i przyczyną oraz wyklucza próbę z pokrycia. Powielony klucz
podlega tej samej kontroli co `metrics.frame_ms.p99` i daje wiersz błędu.
Niedobór prób daje kod 2. Tryb bez planu zachowuje odczyt archiwów.

Od B-827 plan `--expect` wymaga niemalejącej kolejności dostępnych statystyk
`metrics.frame_ms` w kolejności p50, p95, p99, max. p99 jest nadal wymagane i dodatnie.
Brak opcjonalnego pola pomija je w porównaniu. Każde obecne pole musi być pojedynczą,
skończoną liczbą JSON. Sprzeczność wskazuje raport oraz oba pola i ich wartości.
Sprzeczny raport wypada z pokrycia. Poprawne powtórzenie może uzupełnić plan,
a tryb bez planu zachowuje odczyt archiwów.

Od B-838 w trybie `--expect` każda podana wartość p50, p95, p99 i max musi być
większa od zera. Niedodatnia wartość pozostaje widoczna w tabeli, a ostrzeżenie
wskazuje ścieżkę raportu, pole i wartość. Pomiar wypada z pokrycia. p99 pozostaje
wymagane, a p50, p95 i max można pominąć w raportach historycznych.

Od B-848 tabela planu `--expect` pokazuje odświeżanie monitora z
`display.refreshRateHz` w Hz i osobno cel FPS z `display.targetFrameRate`.
Dla każdego zadeklarowanego celu FPS skrypt porównuje dokładnie znane wartości Hz
w odrębnych próbach, także w powtórzeniach tego samego API. Wartość musi być dodatnią,
skończoną liczbą JSON i może być ułamkowa. Brak lub nieprawidłowa wartość daje
`UNVERIFIED` i zachowuje pokrycie. Rozbieżność wskazuje wartości i przebiegi,
daje kod 2 i pozostaje widoczna przy brakach w pozostałych próbach. Powielony klucz
podlega tej samej kontroli co `display.targetFrameRate`. Tryb bez planu zachowuje
odczyt archiwów.

Od B-874 plan `--expect` porównuje `options.seconds` i efektywną rozgrzewkę
`metrics.warmup_s` z raportów PC. Zgodność jest oceniana osobno dla każdego znanego
celu FPS, także między powtórzeniami. Czas całkowity musi być dodatni, a rozgrzewka
nieujemna i krótsza od czasu całkowitego. Obie wartości muszą być skończonymi liczbami
JSON. Brak deklaracji w archiwum daje `UNVERIFIED`. Rozbieżne lub wadliwe wartości
i powielone klucze deklaracji dają kod 2 z diagnostyką przebiegu, zachowując pokrycie
ważnych prób i ich werdykty. Odczyt bez planu pomija tę kontrolę.

Od B-915 plan `--expect` porównuje także deklarację `-trailer` dla każdego znanego celu
FPS, również dla dodatkowych celów, powtórzeń i kopii. Porównanie uwzględnia aliasy
playera `empty`/`pusta`, `24`/`24t` oraz `40`/`40t`. Różne deklaracje lub brak
flagi obok jawnej wartości dają kod 2 ze wskazaniem przebiegów i wartości. Powtórzenie
flagi lub brak wartości po niej daje kod 2 ze wskazaniem pliku metadanych. Brak
deklaracji w całej parze daje `UNVERIFIED`. Tabela i pokrycie nadal pokazują ważne
próby. Bez planu ta kontrola jest pomijana. Faktycznie uruchomiony zestaw potwierdza
się w logu playera.

Od B-925 plan `--expect` liczy raz raporty z tą samą parą skrótów SHA-256
`run.json` i `frames.csv` z `inputs_sha256`, także po ponownej analizie z innym
budżetem. Skrypt porównuje skróty bez rozróżniania wielkości liter. Gdy para jest
niepełna, niepoprawna lub niejednoznaczna, stosuje porównanie treści raportu
według B-547. Ostrzeżenie wymienia katalogi grupy, a tabela i kontrole zgodności
konfiguracji oraz metadanych obejmują każdy ważny katalog.

Od B-934 plan `--expect` sprawdza metrykę `metrics.frames_over["100"]`.
Licznik musi być liczbą całkowitą JSON z zakresu od zera do `metrics.frames_window`.
Gdy raport zawiera maksimum, dodatni licznik wymaga maksimum powyżej 100 ms,
a zerowy maksimum najwyżej 100 ms. Podany udział procentowy musi odpowiadać
licznikowi i liczbie klatek w oknie. Wadliwy wpis lub powielony klucz na jego
ścieżce wyklucza próbę z pokrycia. Diagnostyka wskazuje plik raportu i przyczynę.
Brak metryki w archiwalnym raporcie daje `UNVERIFIED` w kolumnie `>100ms`.

Od B-943 przy dostępnym liczniku plan `--expect` sprawdza także zgodność z każdym
obecnym percentylem p50, p95 i p99. Dla `n` klatek i `k` klatek powyżej 100 ms
wartość percentyla przekracza 100 ms dokładnie wtedy, gdy jego całkowita ranga
nearest-rank przekracza `n - k`. Sprzeczność wyklucza próbę z pokrycia i wskazuje
plik, percentyl, jego wartość oraz licznik. Odczyt bez planu pomija tę kontrolę.

Od B-989 plan `--expect` porównuje podstawę werdyktu dla każdego znanego celu FPS,
także w powtórzeniach i ponownych analizach tego samego śladu. Porównanie obejmuje
`class.name` oraz zbiór identyfikatorów `checks[].metric` z efektywnymi limitami
`max_effective` (gdy pole występuje) lub `max`. Kolejność metryk i ich werdykty
nie wpływają na zgodność. Różne deklaracje, mieszanie jawnego trybu budżetowego
z `NO_BUDGET` oraz wadliwe deklaracje dają kod 2. Diagnostyka wskazuje cel FPS,
przebiegi i rozbieżne pola, a tabela i liczniki nadal pokazują ważne pomiary.
Brak deklaracji w archiwalnym raporcie daje `UNVERIFIED`, przy zachowaniu kodu 0
gdy reszta warunków planu jest spełniona. Para `NO_BUDGET` jest zgodna także
w osobnym trybie bez limitu FPS. Odczyt bez planu pomija tę kontrolę.
