# tools/pcperf — pomiar playera Windows (ADR 0266)

Odpowiednik `scripts/device-metrics.ps1` + `tools/perf` (perfgate) dla platformy głównej PC (D73). Tylko biblioteka
standardowa Pythona.

| element | ścieżka |
|---|---|
| nagrywanie w grze | `game/Assets/_Project/Telemetry/PcFrameMetricsRecorder.cs` (włącza się argumentem `-metrics <dir>`) |
| czysta logika (percentyle, argumenty) | `game/Assets/_Project/Telemetry/PcMetricsMath.cs` + test `Tests/EditMode/PcMetricsMathTests.cs` |
| uruchomienie playera + liczniki Windows | `scripts/pc-metrics.ps1` |
| parser / raport / budżet | `tools/pcperf/pc_metrics.py` |
| budżety klas (wszystko `WORKING_VALUE`) | `tools/pcperf/budgets/pc-budgets.json` (= tabela w `docs/03`) |
| maszyny referencyjne / emulujące klasy (D76) | `tools/pcperf/budgets/pc-machines.json` (`kamion/pc-machines/1`, parser czyta domyślnie; `--machines <plik>`) |

```powershell
# pełny pomiar (lider, Windows): build -> run -> raport
pwsh scripts/pc-metrics.ps1 -Exe artifacts/windows/<build>/Kamion.exe -Scene knyszyn -Tier High -Fps 60 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany
# sam parser na istniejącym katalogu
uv run --no-project python tools/pcperf/pc_metrics.py artifacts/pc/<maszyna>/<ts> --class zalecany
# testy
uv run --no-project --with pytest pytest tools/pcperf/tests -q
```

Każda próba wymaga nowego lub pustego katalogu `-OutDir`. Skrypt zakłada tam `.pc-metrics-run` przed startem playera
i zachowuje znacznik także po przerwanym starcie. Ponowny pomiar wymaga innej ścieżki. Przy przechwytywaniu stdout
zapisz go poza katalogiem próby. Ścieżki danych playera i jego logu ustawia `-OutDir`.

Argumenty playera (czyta `PcMetricsOptions.Parse`): `-metrics <dir>` (wymagany), `-metricsSeconds 90`, `-metricsWarmup 5`,
`-metricsStart boot|region` (domyślnie `region`, gdy podano `-scene`), `-metricsTimeout 300`, `-metricsVsync 0|1`,
`-metricsScreenshot 0|1`, `-metricsQuit 0|1` (domyślnie 1 — player sam się zamyka; kod wyjścia 0 = OK, 3 = brak regionu w czasie, 4 = błąd zapisu),
`-metricsMaxFps 1000` (rozmiar bufora), `-metricsLabel <tekst>`. Pozostałe argumenty gry jak dotąd (`-tier`, `-fps`,
`-scene`, standardowe Unity `-screen-width/-screen-height/-screen-fullscreen/-window-mode/-logFile`).

## Formaty (wersja 1)

| plik | źródło | kolumny / pola |
|---|---|---|
| `frames.csv` | gra | `frame,t_s,frame_ms,cpu_main_ms,gpu_ms,draw_calls,batches,setpass,tris,gc_count,scene`; `t_s` od początku okna; `cpu/gpu` 0 = sterownik nie raportuje; liczniki -1 = niedostępne w tym playerze; `scene` = numer sceny (0 = Boot) |
| `memory.csv` | gra, co 0,5 s | `t_s,allocated_mb,reserved_mb,mono_used_mb,mono_heap_mb,gfx_driver_mb,gc_count` (`gfx_driver_mb` -1 poza buildem development) |
| `run.json` | gra | `format: kamion/pc-metrics/1`, `system` (SystemInfo), `display` (rozdzielczość, VSync, limit, tier), `options`, `recording` (klatki, utrata fokusu, GC), `loads[]` (czas ładowania sceny: od klatki, która zleciła LoadScene, albo od `MarkRegionLoadStart()`, do końca pierwszej klatki nowej sceny), `inGame` (percentyle do kontroli krzyżowej) |
| `screen.png` | gra | zrzut ekranu na końcu okna (`ScreenCapture`, `-metricsScreenshot 0` wyłącza; zamknięcie playera 5 klatek później) |
| `Player.log`, `pc-metrics-meta.json` | skrypt | log playera (`-logFile`), ścieżka i SHA256 .exe, argumenty, `playerExitCode`, `playerTimedOut` (limit wrappera), git sha |
| `process.csv` | `pc-metrics.ps1` co 1 s | `t_s,working_set_mb,private_mb,gpu_dedicated_mb,gpu_shared_mb,gpu_temp_c,gpu_util_pct` (VRAM z licznika Windows „GPU Process Memory”; temp./obciążenie tylko z `nvidia-smi`, inaczej puste) |

Nieznane kolumny → błąd (exit 2), bez cichego pomijania. Kody wyjścia parsera: 0 PASS/INCOMPLETE/NO_BUDGET, 1 FAIL, 2 INVALID.

### Szczyty pamięci (B-250)

`metrics.memory_peaks` w JSON i tabela „Pamięć i ładowanie” w Markdown pokazują oddzielnie szczyt z całego
pliku oraz z przedziału od końca rozgrzewki do ostatniej zapisanej klatki (obie granice włącznie). Każdy szczyt
to największa z dostępnych próbek danego licznika w MiB. Remis wygrywa pierwszy wiersz w pliku. Zapis obejmuje
źródło, czas próbki na osi CSV, czas względem początku okna klatek i fazę. Faza ładowania i nazwa sceny wynikają
z przedziału `[loadStart_s, firstFrameEnd_s)` w `run.json.loads`. Granice faz są przybliżone przez częstotliwość
próbkowania, czas odczytu liczników oraz dokładność znaczników rozpoczęcia ładowania.

Nowy player Windows zapisuje `recording.windowStartQpcTicks` oraz `recording.qpcFrequency`. Launcher zapisuje
`processSampleOriginQpcTicks` i `qpcFrequency` w `pc-metrics-meta.json`. Różnica znaczników podzielona przez
wspólną częstotliwość daje początek okna klatek na osi `process.csv`. Czas w wierszu procesu oznacza koniec
odczytu jego liczników. `memory.csv` już korzysta z osi klatek. Bez zgodnej pary znaczników raport podaje
pełne maksimum procesu z czasem źródłowym i nieustaloną fazą. Okno po rozgrzewce ma wówczas wartość `null`.
Tak samo raportowany jest brak próbki danego licznika w oknie.

Werdykt ADR 0266 nadal używa `metrics.process.private_mb.peak` i `metrics.process.gpu_dedicated_mb.peak`
z całego zapisu.

### Ważność i rodzaj pomiaru

Pomiar jest **nieważny** (INVALID): edytor, < `minFramesAfterWarmup` klatek, utrata fokusu, przepełniony bufor, koniec
inny niż `duration`, warunki inne niż w klasie (rozdzielczość / tier / limit FPS; `--allow-context-mismatch` = tylko informacyjnie).

Kontrola krzyżowa B-249 porównuje `inGame.samples` i p50/p95/p99 z CSV w oknie zapisanym przez playera w
`options.warmupSeconds`. Rozbieżność liczby próbek lub percentyla powyżej dotychczasowej tolerancji 0,01 ms
daje `INVALID`, exit 2 i `gate_eligible=false`. Powody trafiają do raportu JSON i Markdown.
Przy granicy rozgrzewki zapis CSV z czterema miejscami po przecinku może przesunąć klatkę między oknami.
Liczba z rejestratora może wyznaczyć granicę tylko w obrębie pół kroku zapisu (0,00005 s).
W JSON `cross_check.samples_parser` to liczba z zaokrąglonym czasem, a `samples_compared` to liczba użyta w porównaniu.

`--warmup` wybiera okno statystyk i budżetu. Kontrola krzyżowa nadal używa okna rejestratora i może unieważnić
próbę. Historyczne zapisy bez podsumowania, z pustym podsumowaniem lub bez zadeklarowanego czasu rozgrzewki zachowują
dotychczasową kwalifikację. Raport wskazuje pominięcie kontroli (`cross_check.ok=null`) i jego powód.

Rodzaj pomiaru (`measurement_kind`, ADR 0266 „Uzupełnienie s23 (D76)”): `reference` (prawdziwy sprzęt klasy — `reference`
w `pc-machines.json` albo stare `referenceMachines` w budżecie; dziś obie listy puste), `emulation` (maszyna deweloperska
RTX 5070 dla klas min/zalecany przy zgodnej konfiguracji: 1920×1080 pełny ekran, tier Low/High, limit 30/60 FPS, VSync 0),
`informational` (wszystko inne; powód w `measurement.reasons`). `gate_eligible` wymaga PASS, kodu procesu 0 oraz
rodzaju `reference` lub `emulation`.
Raport emulacji ma adnotację „EMULACJA (D76) — nie zastępuje pomiaru na sprzęcie klasy X przed obietnicą wymagań”.

Kod procesu różny od zera lub timeout wrappera daje `INVALID` i exit 2. Historyczne metadane z kodem −1 bez
`playerTimedOut` oznaczają timeout wrappera. Archiwum bez pliku metadanych zachowuje werdykt budżetu i ma
`gate_eligible=false` z adnotacją o braku potwierdzenia zakończenia procesu. Wadliwe metadane dają błąd formatu
i exit 2. Tryb `-NoParse` zapisuje metadane i zwraca 0 przy kodzie procesu 0 i obecnym `run.json`. Błąd procesu,
timeout lub brak `run.json` daje exit 2.

## Zakłócenia w serii pomiarów

`sweep/analyze.py` odczytuje opis zakłóceń z `contention.json` w katalogu serii. Opcja `--contention-file` wskazuje
plik spoza tego katalogu, np. przy analizie archiwum D83 z listopada 2026.

```powershell
uv run --no-project --with numpy python tools/pcperf/sweep/analyze.py <katalog-serii> --contention-file docs/reports/data/pc-budget-s23/contention.json
```

Plik zawiera obiekt z listą `windows`. Każde okno ma `start` i `end` w formacie `YYYY-MM-DDTHH:MM:SS` oraz pole
`source` ze wskazaniem dowodu dla tego okna w danej serii. Używaj lokalnego czasu maszyny pomiarowej, tego samego
co `timestamp` w `pc-metrics-meta.json`. Klasyfikacja uwzględnia start przebiegu, wlicza lewą granicę przedziału
i pomija prawą. Dane bez pliku opisu mają puste `contended` w CSV i `?` w tabeli. Przy dostępnym opisie `0` oznacza
brak dopasowania do udokumentowanych okien, również przy jawnej pustej liście `windows`. Dla `1` kolumna
`contention_sources` podaje źródła wszystkich dopasowanych okien. Błędny opis lub brak jawnie wskazanego pliku
kończy analizę kodem 2 przed zapisem wyników.

## Sweep D83 i dopasowanie kosztu klatki (B-287)

`sweep/analyze.py <katalog-serii>` czyta raporty z `runs/<punkt>__<cfg>/`. Na każdej maszynie, dla jednego
buildu, API grafiki, rozdzielczości i procedury pomiaru przechowuj osobną serię. `summary.csv` zawiera
wszystkie wczytane raporty i kolumnę `fit_exclusion` z pierwszą przyczyną pominięcia w regresji.
Do modelu danego tieru wchodzą kandydaci `unc-<tier>` z rzeczywistym `qualityName` zgodnym z nazwą,
`targetFrameRate=1000` i `vSyncCount=0`, dodatnim skończonym p50 klatki i skończonymi,
nieujemnymi p50 trójkątów i draw calls. Przebiegi `NO_BUDGET`, `PASS` i `FAIL` bez
`invalid_reasons` są poprawnymi obserwacjami. `FAIL` oznacza przekroczony budżet, więc jego usunięcie
preferowałoby szybsze przebiegi. Flaga historyczna `contended` pozostaje adnotacją D83 (okno zakłóceń jest
zadaniem B-286). Brak opcjonalnego pomiaru CPU lub GPU pozwala użyć p50 klatki i liczników renderu.

`fit.json` zawiera dla każdego tieru liczby kandydatów, użytych i wykluczonych prób (według powodu), rangę
oraz liczbę parametrów. Macierz MNK ma kolumny `[1, mln trójkątów, tys. draw calls]`. Ranga pochodzi z
`numpy.linalg.lstsq` z `rcond=None`, z tą samą tolerancją numeryczną co wyznaczanie współczynników.
Brak kandydatów, mniej niż trzy użyte próbki lub ranga poniżej trzech daje `status: not_fitted`,
jawny `reason` i `null` w polach dopasowania. Przy trzech niezależnych próbkach istnieje punktowe
dopasowanie, ale bez resztowych stopni swobody `ci90` pozostaje `null`. Przy większej próbie przedział
bootstrapowy jest warunkowy i liczy się z losowań o pełnej randze. Raport podaje liczbę tych losowań i
wszystkich prób, a przy mniej niż dwóch pełnych losowaniach zostawia `ci90: null`.
Pełna ranga potwierdza identyfikowalność numeryczną w danej próbce. Silna korelacja predyktorów wciąż
ogranicza interpretację współczynników, zgodnie z raportem D83.

Źródła projektu: `docs/adr/0266-bramki-budzety-pc.md`, `docs/adr/0291-d3d11-domyslne-windows.md` oraz
`docs/reports/PC-BUDGET-2026-11-16.md`.
