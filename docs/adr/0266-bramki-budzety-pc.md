# ADR 0266 — Bramki i budżety PC + narzędzie pomiaru playera Windows (H4)

## Kontekst
D73 / ADR 0260: Windows jest platformą główną; telefon później i lżej. Bramki w `docs/03` i budżety w
`docs/PERFORMANCE_BUDGETS.md` były pisane pod Samsunga A (APK, adb, PSS, temperatura baterii). Referencyjny PC nie jest
ustalony, maszyna deweloperska (RTX 5070) nie jest referencją. Brakowało też narzędzia, które w playerze Windows mierzy to
samo co `scripts/device-metrics.ps1` na telefonie.

## Decyzja
1. **`docs/03` przepisany pod PC:** dowodem bramki jest build Windows (player) + liczby z `pc-metrics`. Trzy klasy sprzętu
   **min / zalecany / wysoki** (1080p30 Low / 1080p60 High / 1440p60 Ultra; min i zalecany wg D74 — patrz „Scalenie”) z budżetami: p50/p95/p99, % klatek > 2× budżetu,
   klatki > 100 ms, pamięć prywatna procesu, VRAM dedykowany procesu, czas ładowania regionu, draw calls i trójkąty (p95), GC
   w oknie. **Każda liczba to `WORKING_VALUE`** do decyzji właściciela; bez wyników benchmarków. Sprzęt klas min/zalecany
   to modele z D74 (sekcja „Scalenie” niżej, zastąpiła pierwotne kategorie/generacje; ADR 0276, recenzja #130 P2-2). Wymagania mobilne oznaczone 🔒 „zabezpieczenie mobilne (odroczone, D73)” — zostają (np. tris
   High 1,5 M / Ultra 2 M, ADR 0221 < 2 M), dane wspólne nie mogą ich przekroczyć bez ADR.
2. **Jedno źródło budżetu:** `tools/pcperf/budgets/pc-budgets.json` (`kamion/pc-budgets/1`); tabela w `docs/03` musi się zgadzać
   (test pytest). `referenceMachines: []` → każdy raport jest „informacyjny” (`gate_eligible: false`) dopóki właściciel nie
   wskaże sprzętu.
3. **Nagrywanie w grze:** `Game.Telemetry.PcFrameMetricsRecorder` — samostartujący (`RuntimeInitializeOnLoadMethod`) tylko
   z argumentem `-metrics <dir>`, więc bez zmian w scenach, `GameBootstrap` i asmdef. Bufory prealokowane
   (`PcMetricsMath.FrameCapacity` = sekundy × `-metricsMaxFps`), zero alokacji w `Update`, zapis na końcu: `frames.csv`
   (czas klatki z `Time.unscaledDeltaTime`, CPU/GPU z `FrameTimingManager`, liczniki `ProfilerRecorder` Render: Draw Calls /
   Batches / SetPass / Triangles, GC count, numer sceny), `memory.csv` (co 0,5 s `Profiler.GetTotalAllocated/Reserved`,
   Mono, sterownik grafiki), `run.json` (`SystemInfo`, ekran, tier, VSync, opcje, utrata fokusu, ładowania scen, percentyle
   z gry do kontroli krzyżowej), `screen.png`. Okno startuje po Boot albo (z `-scene`) od pierwszej klatki regionu; klatka
   z synchronicznym `LoadScene` nie wchodzi do okna, tylko do `loads[]`.
   Czas ładowania = od klatki, która zleciła `LoadScene` (błąd ≤ 1 klatka), albo od `PcFrameMetricsRecorder.MarkRegionLoadStart()`
   (hak do wpięcia przez lidera), do końca pierwszej klatki nowej sceny. `MarkDrivingReady()` — opcjonalny hak „ciężarówka gotowa”.
4. **Czysta logika** `PcMetricsMath` (nearest rank jak `FrameTimeStats` i `device-metrics.ps1`, liczenie > progu, parsowanie
   argumentów niezależne od kultury) + test EditMode `PcMetricsMathTests`; te same przypadki w pytest.
5. **Skrypt** `scripts/pc-metrics.ps1` przyjmuje ścieżkę do gotowego `.exe` (nie buduje — to ADR 0261), uruchamia z
   `-metrics`, `-logFile`, rozdzielczością, `-tier/-fps/-scene`, próbkuje co 1 s pamięć procesu, VRAM z klasy WMI
   `Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory` (nazwy nielokalizowane — polski Windows) i opcjonalnie
   `nvidia-smi` (temperatura/obciążenie GPU), zapisuje SHA256 .exe, woła parser i zwraca jego kod wyjścia.
6. **Parser** `tools/pcperf/pc_metrics.py` (stdlib): raport JSON + MD po polsku, werdykt PASS / FAIL / INCOMPLETE (brak danych,
   np. liczniki niedostępne) / INVALID (edytor, < 600 klatek, utrata fokusu, przepełniony bufor, inny koniec niż `duration`,
   rozdzielczość/tier/limit FPS inne niż klasa). Exit 0/1/2.

## Konsekwencje
- Bramki etapów mówią „player Windows”; telefon wraca przy wersji mobilnej (Etap 9+). Gate 3 (D57) pozostaje zaliczona.
- `tools/perf` (perfgate, format telefonu) bez zmian; `tools/pcperf` jest osobnym narzędziem, bo formaty wejścia są inne.
- Propozycje dla lidera (poza moim zakresem — nie zmieniałem): (a) w `GameBootstrap` przed każdym `SceneManager.LoadScene`
  regionu wywołać `PcFrameMetricsRecorder.MarkRegionLoadStart()`, a w bootstrapie sceny jazdy po spawnie
  `MarkDrivingReady()` (Gameplay już referencjonuje Telemetry); (b) w `scripts/build-windows.ps1` (0261) po buildzie opcjonalny
  `-Measure` wołający `pc-metrics.ps1`; (c) `enableFrameTimingStats: 1` jest już w ProjectSettings — sprawdzić, czy D3D12 na
  Windows zwraca `gpuFrameTime` (inaczej kolumna `gpu_ms` = 0).
- `DiagnosticsSampler` (overlay, `persistentDataPath/diag`) działa dalej także na PC; pomiar bramki = `pc-metrics`.

## Budżet
Recorder poza `-metrics`: zero kosztu (nie tworzy obiektu). Z `-metrics`: ~49 B/klatkę prealokowane (91 s × 1000 FPS ≈ 4,5 MB),
per klatka 4 odczyty `ProfilerRecorder.LastValue` + `FrameTimingManager` + `GC.CollectionCount` — bez alokacji (UNVERIFIED
pomiarowo — nie uruchomione). Próbkowanie w skrypcie (CIM + nvidia-smi co 1 s) kosztuje trochę CPU na tej samej maszynie —
identyczne w przed/po.

## Walidacja
- Uruchomione: `uv run --no-project --with pytest pytest tools/pcperf/tests -q` → 27 passed (parser, budżet, zgodność z `docs/03`).
- **Nieuruchomione** (agent chmurowy bez Unity/pwsh/Windows): kompilacja C#, test EditMode `PcMetricsMathTests`,
  `scripts/pc-metrics.ps1`, pomiar na jakimkolwiek PC. `UNVERIFIED`: dostępność liczników Render w playerze release Unity
  6000.3 (kolumny -1 → INCOMPLETE, nie FAIL), `gpuFrameTime` na D3D12, licznik VRAM per proces przez CIM, margines 5 klatek
  na zapis `screen.png`.
- Pierwszy pomiar dla lidera (po buildzie 0261):
  `pwsh scripts/pc-metrics.ps1 -Exe <build>/<nazwa>.exe -Scene knyszyn -Tier High -Fps 60 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany`.

## Otwarte (pytania do właściciela)
Referencyjny PC dla każdej klasy (albo zgoda, że RTX 5070 + limit rozdzielczości/tieru emuluje klasę), docelowy FPS
(30/60/bez limitu), rozdzielczość i proporcje (16:9, ultrawide), budżet VRAM/RAM i minimalny SSD/HDD, wymóg kierownicy FFB na
premierę, kanał dystrybucji PC i model DLC (`docs/10` §3a), czy wersja telefonowa ma tę samą mapę.

## Scalenie z main (ADR 0261) i dopasowanie do D74 — agent H6, s22
- **D74** (właściciel: wymagania jak ETS2/ATS) zastąpił kategorie sprzętu z pkt 1: klasa **min** = i5-6400 / Ryzen 3 1200,
  GTX 660 / RX 460 / HD 630 (2 GB VRAM), 8 GB RAM → **tier Low** (było Medium), 1080p, 30 fps; klasa **zalecany** =
  i5-9600 / Ryzen 5 3600, GTX 1660 / RX 590, 12 GB RAM → High, 1080p, 60 fps; dysk ≤ 25 GB (`diskGB` w JSON). Progi pamięci
  przeliczone pod RAM/VRAM z D74 (min: prywatna ≤ 4 GB, VRAM ≤ 1,75 GB, draw calls ≤ 2 000, trójkąty ≤ 2 M; zalecany:
  prywatna ≤ 7 GB, VRAM ≤ 5 GB). Klasa **wysoki** zostaje jako propozycja spoza D74. Wszystko `WORKING_VALUE`.
  **Trójkąty ≤ 2 M dla min/Low to sufit bezpieczeństwa, nie cel** (ten sam rząd co cały budżet kamer C na High; wartość
  bez źródła) — pierwszy pomiar Low na buildzie Windows ustawi właściwą wartość (ADR 0276, recenzja #130 P2-3).
- **`pc-metrics.ps1` vs `build-windows.ps1`:** przyjmuje exe z `artifacts/win/kamion-<ver>-<sha>[-low][-regions][-dev]/Kamion.exe`
  (przykłady poprawione; region `knyszyn-w` z korytarza 0261). Argumenty `-metrics*` nie kolidują z `DesktopAutoShot`
  (`-shot`, `-shot_t`, `-quit_t`) — nie łączyć ich w jednym przebiegu (oba kończą player). Desktop bez `-tier`/`-fps` startuje
  High/60 (0261), więc pomiar klasy min wymaga `-Tier Low -Fps 30`.
- Propozycja (b) z „Konsekwencji” (`-Measure` w `build-windows.ps1`) nadal otwarta — `build-windows.ps1` nie zmieniany.
- Weryfikacja po scaleniu: `uv run --with pytest pytest tools/pcperf -q` → 27 passed (Linux, chmura). C# i pwsh nieuruchomione.

## Uzupełnienie s23 (D76) — emulacja klas min / zalecany na maszynie deweloperskiej
**Decyzja właściciela D76** (`docs/11`): klasy „min” i „zalecany” z D74 mierzymy teraz emulacją na RTX 5070 (ograniczenie
rozdzielczości, tieru i limitu FPS); raporty mogą zaliczać bramki z adnotacją „emulacja”; przed publiczną obietnicą wymagań
— pomiar na prawdziwym słabszym sprzęcie (HD 630 / GTX 660, GTX 1660). Zmienia skutek pkt 2 („`referenceMachines: []` → każdy
raport informacyjny”) i odpowiada na pierwsze pytanie z „Otwarte” (rozbieżność R1 w `docs/reports/GATES-STATUS-2026-11-16.md`).

- **Osobny plik maszyn** `tools/pcperf/budgets/pc-machines.json` (format `kamion/pc-machines/1`) — nie w `pc-budgets.json`,
  bo budżety per tier zmienia równolegle pomiar D83. Schemat:
  `{format, adr, decision, note, reference: [wpis], emulation: [wpis]}`; wpis = `{id, label, decision, match, classes, method}`.
  `match` dopasowuje pola `run.json → system` (to, co zapisuje `PcFrameMetricsRecorder` z `SystemInfo`): `gpuContains` /
  `gpuExcludes` (`graphicsDeviceName`), `gpuVendorContains`, `cpuContains` / `cpuExcludes` (`processorType`),
  `deviceModelContains` — podciągi bez wielkości liter; nieznany klucz = błąd formatu (exit 2). `classes` dla `reference` =
  lista nazw klas; dla `emulation` = obiekt klasa → `{resolution, tier, targetFps, vSyncCount, fullScreenModes, realHardware}`.
- **Wpis `dev-rtx5070`** (emulation, D76): `gpuContains ["RTX 5070"]`, `gpuExcludes ["Ti"]`, `gpuVendorContains ["NVIDIA"]`
  (nazwa w logach Unity: „NVIDIA GeForce RTX 5070”; dokładny ciąg `SystemInfo.graphicsDeviceName` w playerze `UNVERIFIED` —
  dlatego podciąg); klasy **min** = 1920×1080, Low, 30 FPS, VSync 0; **zalecany** = 1920×1080, High, 60 FPS, VSync 0; obie
  w trybie `FullScreenWindow` (domyślne `-WindowMode borderless` skryptu) albo `ExclusiveFullScreen`; okno = niezgodne.
  Klasa „wysoki” bez emulacji (poza D76) → informacyjna. `reference: []` — gotowe na prawdziwy sprzęt.
- **Reguła parsera:** `measurement_kind` = `reference` (wpis `reference` z tą klasą pasuje do `system`, albo stary
  `referenceMachines` z budżetu — zgodność wstecz) → `emulation` (wpis `emulation` pasuje i ma tę klasę, a `display` w
  `run.json` spełnia jego konfigurację: rozdzielczość, `qualityName`, `targetFrameRate`, `vSyncCount`, `fullScreenMode`;
  brak pola = niepotwierdzone = niezgodne) → w przeciwnym razie `informational` z powodami w `measurement.reasons`.
  **`gate_eligible` = werdykt `PASS` i `measurement_kind` ∈ {reference, emulation}.** `--allow-context-mismatch` nadal
  daje tylko wynik informacyjny. Raport JSON: `measurement_kind`, `measurement {kind, machine, decision, reasons, annotation}`;
  MD i JSON emulacji: „EMULACJA (D76) — nie zastępuje pomiaru na sprzęcie klasy X (…) przed obietnicą wymagań sprzętowych”.
  Werdykt i kody wyjścia 0/1/2 bez zmian (rodzaj pomiaru nie zmienia exit code); CLI: nowy opcjonalny `--machines <plik>`
  (domyślnie `budgets/pc-machines.json`), linia stdout dopisuje na końcu `kind=… gate_eligible=…`. `scripts/pc-metrics.ps1`
  bez zmian w parametrach (parser bierze plik domyślny); poprawiony tylko opis.
- **Komendy (lider, Windows, RTX 5070):**
  `pwsh scripts/pc-metrics.ps1 -Exe artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe -Scene knyszyn-w -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 90 -Class min`
  i `… -Tier High -Fps 60 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany`. `-VSync 0` jest wymagane
  (domyślne `-1` zostawia ustawienie gry, które może mieć VSync włączony → `informational`).
- **Ograniczenie metody:** emulacja ogranicza rozdzielczość, tier i limit FPS, ale RTX 5070 / Ultra 7 270K Plus / 64 GB nie
  odtwarzają przepustowości GTX 660 / HD 630 / GTX 1660 ani 8–12 GB RAM; progi pamięci procesu i VRAM są mierzone, ale
  słabsza karta może zachowywać się inaczej (sterownik, kompresja tekstur, streaming). Dlatego adnotacja w każdym raporcie.
- Walidacja: `uv run --no-project --with pytest pytest tools/pcperf -q` → 51 passed (było 27; nowe: emulacja zgodna/niezgodna
  — rozdzielczość, tier, FPS, VSync, tryb ekranu; GPU niepasujące, w tym „RTX 5070 Ti”; wpis `reference`; stary
  `referenceMachines`; niepełny `run.json`; CLI z `--machines`; schemat i spójność `pc-machines.json` z `pc-budgets.json`).
  `pc-budgets.json` niezmieniony. pwsh / player nieuruchomione (chmura, Linux).

## Uzupełnienie s25 (B-223) — pomiar od uruchomienia do jazdy

Próba zaczyna się na skrócie Windows i prowadzi przez menu Boot do opcji **Plac testowy**. Przebieg jest osobny od
macierzy pomiarów klatek z BUILD-12 §Pomiary. Flaga `-scene` omija interakcję z menu i wyklucza przebieg z B-223.

| Zdarzenie | Moment zapisu na wspólnym zegarze monotonicznym |
|---|---|
| `shortcut_start` | Zatwierdzenie uruchomienia skrótu. Zewnętrzny rejestrator ustala tu zero osi próby. |
| `process_start` | Zdarzenie utworzenia procesu playera Windows przypisanego do próby na podstawie PID i ścieżki EXE. |
| `menu_ready` | Pierwsza pokazana klatka menu Boot, w której widać reakcję na zmianę fokusu klawiaturą przy aktywnym oknie. |
| `driving_lab_selected` | Zatwierdzenie podświetlonej opcji „Plac testowy”. |
| `driving_ready` | Pierwsza pokazana klatka placu z odpowiedzią pojazdu na próbne wejście kierowania, np. z widocznym ruchem kierownicy w kabinie, po ustąpieniu blokady wejścia i przy wyłączonym autopilocie. |

Przy odbiorze live przypnij zapis zdarzeń procesu, wejścia i klatek do wspólnego zegara rejestracji, np. QPC. Zapisz sposób
synchronizacji, częstotliwość rejestracji obrazu i sposób podawania wejścia testowego. Użyj w obu startach tej samej procedury
podawania wejścia od pierwszej możliwości interakcji. Czas do widocznej reakcji obejmuje zwłokę próby wejścia i kwantyzację obrazu.
Zachowaj nagranie lub klatki potwierdzające oba zdarzenia. Logi `[CONTROLS] menu shown` (`GameBootstrap`) i
`[LAB] DrivingLab ready` (`DrivingLabBootstrap.Awake`) identyfikują etapy inicjalizacji. Obecny hak
`PcFrameMetricsRecorder.MarkDrivingReady` korzysta z zegara Unity i nie ma wywołania w bootstrapie. Pierwsza klatka sceny w
`loads[]` potwierdza render sceny. Do zapisu obu zdarzeń gotowości wymagany jest dowód widocznej odpowiedzi na wejście.

`startup.csv` ma nagłówek `run_id,start_kind,event,t_ms`, kodowanie UTF-8 i przecinki jako separatory. W każdej próbie
`run_id` jest stały i unikalny w pliku, `start_kind` to `cold` albo `restart`, a `t_ms` to całkowite milisekundy od
zatwierdzenia skrótu. Zdarzenia próby występują co najwyżej raz, w kolejności z tabeli, z niemalejącym czasem. Tę samą wartość
czasu można przypisać zdarzeniom mieszczącym się w jednej milisekundzie. Dla każdej próby dołącz identyfikator buildu,
hash EXE, sprzęt, ustawienia, identyfikator sesji systemowej, PID i odniesienia do źródłowych dowodów. Zimny start oznacza
pierwsze uruchomienie tej paczki po ponownym uruchomieniu Windows. Ponowny start oznacza nowy proces tej samej paczki po
zamknięciu poprzedniego w tej samej sesji systemowej. Zachowaj te same ustawienia i wejście testowe w obu próbach.

`tools/pcperf/startup_trace.py` oblicza trzy różnice: skrót → proces, skrót → aktywne menu, wybór placu → sterowalny
obraz. Brak dowolnego zdarzenia daje `INCOMPLETE` z nazwą brakującego zdarzenia i `null` dla różnicy wymagającej tego
zdarzenia. Wadliwy ślad daje `INVALID`. CLI zwraca 0 dla pliku z kompletnymi próbami, 2 dla niepełnych lub wadliwych.
Odbiór wymaga osobnej kompletnej próby `cold` i `restart`. `COMPLETE` oznacza komplet danych czasowych.
W trybie odbioru B-666/B-737 uruchom `startup_trace.py startup.csv --require-cold-and-restart`. Kod 0
wymaga co najmniej jednej niezależnej pary kompletnych prób `cold` i `restart`. Parser porównuje czasy
wszystkich pięciu zdarzeń w kolejności z tabeli. W historycznym odczycie pary bez flagi
`--process-evidence` parser wymaga różnych wektorów zdarzeń.

Opcjonalny argument `--process-evidence processes.csv` wymaga flagi `--require-cold-and-restart`.
Bez niej CLI zwraca kod 2, wskazuje obie flagi na stderr i kończy przed odczytem plików oraz wypisaniem JSON (B-927).
W trybie pary argument wczytuje UTF-8 CSV o nagłówku
`run_id,session_id,pid,process_start_filetime`. Przypisz najwyżej jeden wiersz do znanego `run_id`.
`session_id` pochodzi z zapisu sesji systemowej, `pid` jest dodatnią liczbą dziesiętną, a
`process_start_filetime` to dodatni dziesiętny znacznik utworzenia procesu w Windows FILETIME (UTC,
jednostki 100 ns). Uzupełnij je z zapisu źródłowego utworzenia procesu powiązanego ze zdarzeniem
`process_start`. Po podaniu pliku parser wymaga wpisu dla obu prób wybranej pary (B-837).
Brak wpisu odrzuca tę parę i wskazuje brakujące `run_id` w diagnozie. Parser może
zaliczyć inną parę z oboma wpisami. Kompletność dowodów pozostawia statusy i czasy prób w JSON bez zmian.
Przy dwóch dowodach parser wymaga zgodności `session_id` oraz ściśle późniejszego FILETIME
restartu (B-754). B-795 porównuje także odstęp między utworzeniem procesów z czasem cold od
`process_start` do `driving_ready`. Para odpada, gdy odstęp FILETIME w taktach jest mniejszy
lub równy `(driving_ready_ms - process_start_ms - 1) × 10 000`. Przy spójnej kwantyzacji obu
zdarzeń do pełnych milisekund różnica czasów CSV może zawyżać odstęp o mniej niż 1 ms.
Po tej kontroli B-945 odejmuje od odstępu FILETIME `restart process_start_ms × 10 000`,
ponieważ `restart shortcut_start` wyznacza zero próby. Wynik to nominalny moment zatwierdzenia
skrótu restartu względem utworzenia procesu cold. Para odpada, gdy wynik jest mniejszy lub
równy `(cold driving_ready_ms - cold process_start_ms - 2) × 10 000`. Dwa odcinki CSV mogą
łącznie przesunąć porównanie o mniej niż 2 ms. Obliczenie w całkowitych taktach FILETIME zachowuje
rozróżnienie na granicy. Diagnoza podaje oba `run_id`, odstęp FILETIME i oba odcinki CSV.
Reguły obowiązują dla równych i różnych wektorów zdarzeń. Weryfikacja pochodzenia dowodów
i zakończenia procesu cold przed uruchomieniem restartu należy do odbioru B-223.

Brak niezależnej pary daje `INCOMPLETE` i kod 2. Stderr wskazuje brakujący rodzaj próby albo identyfikatory
kompletnych prób wraz z powodem odrzucenia pierwszej pary. Dodatkowe próby pozostają w JSON z własnymi czasami i statusem. Wadliwy ślad lub plik
dowodów w trybie pary daje `INVALID` i kod 2. Bez flagi CLI stosuje dotychczasową kontrolę kompletności
wszystkich prób w pliku.
Wyniki syntetyczne sprawdzają kontrakt i arytmetykę. Progi wydajności dla tych odcinków pozostają `UNVERIFIED`.

Próba offline zawiera dwa kompletne przebiegi i trzeci urwany po wyborze placu.

```powershell
cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -m pytest -q tools/pcperf/tests/test_startup_trace.py
cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/pcperf/startup_trace.py tools/pcperf/tests/fixtures/b223-startup.csv
```

W drugim poleceniu oczekiwany jest kod 2 ze względu na celowo urwany przebieg. Dla kompletnych prób oczekiwane czasy
skrót → menu wynoszą syntetycznie 2870 i 1730 ms, a wybór → jazda 1230 i 830 ms. Trzecia próba zwraca
`INCOMPLETE`, `missing=["driving_ready"]` i `selection_to_driving_ms=null`.

## Uzupełnienie s25 — pokrycie czasowe `frames.csv` (B-224)

- Przy `endReason=duration` parser wymaga liczbowego `options.seconds` większego od rozgrzewki. Ostatnie `t_s` musi dojść do deklarowanego końca z tolerancją 0,0001 s wynikającą z zapisu F4. Raport MD podaje deklarowaną długość okna obok zmierzonej rozpiętości próbek po rozgrzewce.
- Od końca rozgrzewki znikający lub powtarzający się numer klatki oznacza `INVALID`. Skok o dwa jest dopuszczalny przy zmianie sceny potwierdzonej w `loads[]` przez `firstFrameEnd_s` przeliczone względem `windowStartRealtime_s`. Recorder celowo opuszcza pierwszy Update nowej sceny.
- Jeśli odstęp od poprzedniego `t_s` lub końca rozgrzewki, po odjęciu czasu zarejestrowanej klatki, przekracza 1 s (`WORKING_VALUE`), zapis również dostaje `INVALID` i kod 2. Czas zapisanej wolnej klatki dalej wchodzi do budżetu. Próg kompensuje możliwe różnice zegara Update i `frame_ms`. Pomiar progu w playerze jest `UNVERIFIED`.

## Uzupełnienie s25 — zakończenie procesu playera (B-284)

Wrapper zapisuje `playerExitCode` i `playerTimedOut` w `pc-metrics-meta.json`. Dowolny niezerowy kod procesu lub
timeout wrappera unieważnia nawet kompletny ślad. Parser zapisuje powód w raporcie i zwraca 2. Historyczny kod −1
bez jawnej flagi oznacza timeout wrappera. Archiwum bez pliku metadanych zachowuje diagnostykę budżetu, a bramka
wymaga dodatkowo udokumentowanego kodu 0. Istniejący plik z wadliwymi metadanymi jest błędem formatu (exit 2).
Wrapper w trybie `-NoParse` stosuje tę samą regułę procesu i wymaga `run.json`, jak przy tworzeniu raportu.

B-920. W głównym obiekcie `pc-metrics-meta.json` każde pole wyniku procesu może wystąpić najwyżej raz.
Parser porównuje zdekodowane nazwy `playerExitCode` i `playerTimedOut`. Powtórzenie pola daje kod 2 także
przy identycznych wartościach. CLI podaje plik i pole na stderr i zastępuje raporty JSON oraz Markdown
werdyktem `INVALID` i `gate_eligible=false`. Raport błędu zapisuje skróty danych wejściowych i nie oblicza metryk.

## Uzupełnienie s25 (B-251) — potwierdzenie sceny w oknie pomiaru

`pc-metrics-meta.json.arguments` przechowuje zadeklarowany cel jako pojedynczą parę `-scene <cel>`.
Dla archiwum bez tej pary cel można podać parserowi przez `--expect-scene <cel>`. Wartość jest nazwą sceny
Unity albo identyfikatorem lub aliasem z katalogu regionów (ADR 0229). Dla identyfikatora regionu parser
akceptuje nazwę Low lub High według `RegionScenes`. Jawna nazwa sceny, z wyjątkiem przełączanego przez Boot
`WorldC`, identyfikuje konkretny wariant treści. Przebiegi bez deklaracji zachowują dotychczasowe kryteria
budżetu. Ich pole `scene_window.status` ma wartość `UNDECLARED`.

Kolumna `scene` w `frames.csv` jest licznikiem załadowań w trybie Single. Indeks 0 oznacza
`run.json.initialScene` (pole dodane w B-251), a indeks 1 pierwszy wpis `loads[]`. Pozycje `loads[]`
liczą się także wtedy, gdy ich czas ładowania jest niepełny. Brak identyfikacji, np. dla indeksu 0 w starym
pliku albo indeksu poza limitem rekordów rejestratora, jest widoczny jako nieznana scena.
JSON i Markdown raportują po rozgrzewce liczbę i udział klatek, udział sumy `frame_ms` oraz kolejność
odcinków scen z czasami pierwszej i ostatniej próbki. Percentyle obejmują całe okno.

Cel musi mieć co najmniej 90% klatek i 90% sumy `frame_ms` w oknie (`WORKING_VALUE`). Pozostałe
klatki mogą pochodzić z jawnie zadeklarowanych scen przejściowych (`-TransitionScenes` w PowerShell
lub powtarzalne `--transition-scene` w parserze, wartości to nazwy scen Unity). Scena nieznana,
obca scena albo zbyt mały udział celu daje `INVALID`, exit 2 i `gate_eligible=false`, także
przy `--allow-context-mismatch`.

Streaming addytywny (ADR 0235) zachowuje indeks sceny głównej. Raport przytacza wpisy
`[STREAM] route continued …` z całego `Player.log`, jeżeli zapis je zawiera. Potwierdzenie faktycznego
przekroczenia zadanego szwu wymaga osobnego dowodu podczas odbioru macierzy BUILD-12, z logiem
streamingu i śladem pojazdu lub nagraniem. Wynik sceny dotyczy tożsamości okna pomiarowego.

## Uzupełnienie s25 (B-560) — liczniki integralności zapisu

Ocena klasy wymaga obu pól `run.json.recording.focusLost` i `run.json.recording.droppedFrames` jako
nieujemnych liczb całkowitych JSON. Dodatnia wartość, brak pola albo błędny typ lub zakres
dają `INVALID`, kod 2 i `gate_eligible=false`. Jawne zero w obu polach spełnia warunek
integralności zapisu. Diagnostyka bez `--class` podaje brakujące liczniki jako niepotwierdzone
w Markdown i w polu `recording_warnings` raportu JSON.

## Uzupełnienie s25 (B-594) — spójność czasu ładowania regionu

Rejestrator wylicza `seconds = firstFrameEnd_s - loadStart_s`. Serializuje wszystkie trzy pola jako
`double` w JSON przez `JsonUtility`. Dla ukończonego wpisu z dwoma znacznikami parser sprawdza,
czy wartości są skończonymi, nieujemnymi liczbami i czy czasy są zgodne. Tolerancja to suma ULP
trzech pól i obliczonej różnicy, co uwzględnia ostatnie miejsce reprezentacji binarnej przy
serializacji, odczycie i odejmowaniu. Precyzja F4 dotyczy `frames.csv`.

Sprzeczny rekord daje kod 2 oraz komunikat z `run.json`, indeksem, sceną i wartościami.
Budżet korzysta z `seconds` dla spójnego wpisu oraz dla historycznego wpisu z samym czasem lub
niepełną parą znaczników. Sentinel `seconds=-1` z brakiem pary lub `firstFrameEnd_s=-1` pomija
pomiar w budżecie i zachowuje pozycję wpisu przy identyfikacji sceny.

## Uzupełnienie s25 (B-734) — rozdzielczość serii D83

Runner D83 w `tools/pcperf/sweep/run.ps1` żąda 1920 × 1080. Agregator dla konfiguracji `unc-*` sprawdza
`display.width` i `display.height` w raporcie wybranym przez istniejącą kontrolę pochodzenia. Każdy zadeklarowany
wymiar musi być liczbą całkowitą i mieć oczekiwaną wartość. Konflikt dowolnego wymiaru zachowuje wiersz w `summary.csv`,
wyklucza obserwację z obu wariantów modelu (`resolution_mismatch`) i daje kod wyjścia 2. Diagnostyka podaje punkt
oraz zastane i oczekiwane wymiary. Brak lub `null` bez sprzecznej deklaracji oznacza `UNVERIFIED` i dopuszcza próbę
do analizy opisowej zgodnie z pozostałymi filtrami. `fit.json` podaje liczbę takich obserwacji w każdej próbie modelu
w `unverified_resolution`.

## Uzupełnienie s25 (B-785) — jednoznaczność hosta serii D83

Agregator sprawdza powtórzenia zdekodowanej nazwy `machine` na głównym poziomie
`pc-metrics-meta.json` przed grupowaniem hostów. Powtórzenie pola daje kod 2 także wtedy,
gdy wartości są identyczne. Diagnostyka podaje ścieżkę i nazwę pola. Wiersz próby pozostaje
w `summary.csv` z hostem `UNVERIFIED` i powodem `ambiguous_machine_identity`.
Status hosta serii w `fit.json` to `INVALID`. Oba warianty modelu wykluczają całą serię,
również gdy powtórzenie wystąpiło w próbie z limitem FPS. Jawnie różne hosty nadal dają
`MIXED`. Archiwa bez nazwy hosta zachowują `UNVERIFIED` i mogą zasilać analizę opisową.

## Uzupełnienie s25 (B-910) — metadane pochodzenia pomiaru PC

Parser wymaga w głównym obiekcie `run.json` dokładnie jednego pola `isEditor`
z wartością logiczną JSON `false` i dokładnie jednego pola `platform` z wartością
`"WindowsPlayer"`. Są to pola zapisywane przez `PcFrameMetricsRecorder`.
Brak, powtórzenie lub inna wartość któregokolwiek pola daje `INVALID`,
kod 2 i `gate_eligible=false`. Raporty JSON i Markdown podają pole oraz przyczynę,
zachowują statystyki okna i zastępują wcześniejszy raport po ponownej ocenie.
