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

Powtórzone pole `options.warmupSeconds` lub powtórzone `options` z deklaracją rozgrzewki w dowolnym wystąpieniu
daje `INVALID`, kod 2 i `gate_eligible=false` także z `--warmup`. Raporty JSON i Markdown wskazują pole oraz
ścieżkę `run.json`. Dla poprawnego wejścia `--warmup` nadpisuje deklarację. Historyczny plik bez pola rozgrzewki
korzysta z `warmupSeconds` wybranego budżetu (5 s w bieżącym budżecie) lub domyślnych 5 s.

Pomiar jest **nieważny** (INVALID): edytor, < `minFramesAfterWarmup` klatek, utrata fokusu, przepełniony bufor, koniec
inny niż `duration`, warunki inne niż w klasie (rozdzielczość / tier / limit FPS; `--allow-context-mismatch` = tylko informacyjnie).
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

### Wznawianie pomiaru (B-397)

Raport JSON zapisuje `inputs_sha256` dla `run.json`, `frames.csv`, `memory.csv` i `pc-metrics-meta.json` oraz
`process.csv` i `Player.log` (wartość `null`, gdy opcjonalnego pliku zabrakło przy analizie).
Przy wznowieniu Sweep i procedura `artifacts/build11-s25/measure.ps1` sprawdzają zgodność zapisanych skrótów
oraz dotychczasowe warunki buildu, argumentów i werdyktu. Ukończony pomiar `FAIL` pozostaje wynikiem pomiaru
poza budżetem i jest używany ponownie, jeśli komplet wejść zgadza się z raportem.

Starsze raporty bez `inputs_sha256` pozostają czytelne w analizie archiwum. Automatyczne wznowienie nie może
potwierdzić ich pierwotnych wejść i kieruje próbę do ponownego pomiaru. Procedura używana przez #12 pokazuje
`UNVERIFIED_INPUTS` także w podsumowaniu. Potwierdzoną kopię pełnego archiwum można jawnie przeanalizować
aktualnym parserem, zachowując oryginalny raport. Nowy raport poświadcza pliki analizowane w tym przebiegu.

## Zakłócenia w serii pomiarów

`sweep/analyze.py` odczytuje opis zakłóceń z `contention.json` w katalogu serii. Opcja `--contention-file` wskazuje
plik spoza tego katalogu, np. przy analizie archiwum D83 z listopada 2026.

```powershell
uv run --no-project --with numpy python tools/pcperf/sweep/analyze.py <katalog-serii> --contention-file docs/reports/data/pc-budget-s23/contention.json
```

Plik zawiera obiekt z listą `windows`. Każde okno ma `start` i `end` w formacie ISO 8601 oraz `source`
ze wskazaniem dowodu. W nowych opisach podaj offset UTC na obu końcach. Opisy bez offsetu, takie jak D83,
analizuj w strefie czasowej maszyny pomiarowej. Przedziały są lewostronnie domknięte.
`contention_basis` wskazuje źródło czasu. `measurement_window` obejmuje zapis od końca rozgrzewki do ostatniej
klatki. Dla wcześniejszych playerów `process_bounds` obejmuje szerszy przedział od zlecenia startu do stwierdzenia
wyjścia procesu, więc może objąć obciążenie podczas rozruchu. `legacy_timestamp` pozwala oznaczyć historyczny start
wewnątrz znanego okna. Pozostałe historyczne starty mają stan nieznany.

`contended=1` oznacza przecięcie z udokumentowanym oknem, a `contention_sources` podaje jego źródła.
`0` oznacza brak przecięcia lub jawną pustą listę `windows`. Stan nieznany ma puste pole w CSV i `?` w tabeli.
Błędny opis lub brak jawnie wskazanego pliku kończy analizę kodem 2 przed zapisem wyników.
Powtórzenie `windows` w obiekcie głównym lub `start`, `end` albo `source` w oknie również daje kod 2,
także przy identycznych wartościach i przy zapisie nazwy pola z użyciem ucieczki JSON.
Komunikat wskazuje plik, powtórzone pole i numer okna liczony od 1, jeśli pole należy do okna.

## Sweep D83 i dopasowanie kosztu klatki (B-287)

`sweep/run.ps1 -Exe <Kamion.exe> -OutDir <katalog-serii>` wznawia pomiary na podstawie raportu JSON,
metadanych procesu i zgodności buildu, klasy, pełnej listy argumentów oraz skrótów wejść. Zgodny ślad,
w tym ważny wynik ponad budżetem, jest oceniany aktualnym parserem i jego regułami bez uruchamiania playera.
Plan `-DryRun` pokazuje `reuse` przy zgodnej ocenie i `reassess` przy zmianie, bez zapisu do katalogu serii.
Wznowienie zapisuje zmienioną ocenę jako `pc-report-current.json` i `pc-report-current.md` obok pierwotnego
raportu. Błąd parsera bez kompletnego raportu przerywa wznowienie. Katalog odrzucony przy weryfikacji
pomiaru trafia do `previous-attempts/` przed uruchomieniem nowej próby.

`sweep/analyze.py <katalog-serii>` używa `pc-report-current.json`, gdy jego `inputs_sha256` zgadzają się
z plikami w `runs/<punkt>__<cfg>/`. Przy odrzuceniu aktualnego raportu podaje ścieżkę i przyczynę,
a punkt bierze ze zweryfikowanego `pc-report.json`. Bez takiego raportu oznacza punkt jako
`invalid_report`. Archiwa zawierające tylko pierwotne raporty bez skrótów nadal są czytelne.
Powtórzenie pola `metrics`, `metrics.frame_ms` lub `metrics.frame_ms.p50` dyskwalifikuje raport (B-911).
Diagnostyka podaje plik, katalog przebiegu i ścieżkę pola. Gdy brakuje poprawnego raportu do wyboru,
wiersz `invalid_report` zostaje w CSV, a oba modele pomijają go przy dopasowaniu.
Katalog przebiegu z raportem musi mieć nazwę `<punkt>__<cfg>` z dwoma niepustymi członami.
Przy wadliwej nazwie analizator podaje pełną ścieżkę katalogu na stderr, zapisuje `summary.csv`
i `fit.json` dla pozostałych przebiegów i zwraca kod 2. Katalog bez raportu jest pomijany po cichu.
Na każdej maszynie, dla jednego buildu, API grafiki, rozdzielczości i procedury pomiaru przechowuj osobną serię.
Analizator porównuje `exeSha256`, `contentHash` i `buildGitSha` z `pc-metrics-meta.json` we wszystkich wierszach
serii, również poza konfiguracjami uncapped. `summary.csv` zachowuje wiersze i tożsamość każdego przebiegu.
Stdout wymienia grupy przebiegów, pola z konfliktami i przebiegi z niepełną tożsamością. Puste, brakujące
i wadliwe wartości mają oznaczenie `UNVERIFIED`. Dwie różne znane wartości w dowolnym polu dają
`identity_status: MIXED`, blokują oba warianty dopasowania i kończą analizę kodem 2. Przy braku konfliktu
pełna zgodność daje `CONSISTENT`. Seria z niepełną tożsamością zachowuje opisowy model z `UNVERIFIED`.
`fit_exclusion` w CSV podaje pierwszą przyczynę dotyczącą przebiegu. Blokada całej serii pojawia się
w `fit.json` jako `reason: mixed_player_identity`.

B-616 weryfikuje także `pc-metrics-meta.json.machine` we wszystkich wierszach serii, łącznie
z konfiguracjami z limitem FPS. Kolumna `machine` w `summary.csv` zachowuje pisownię nazwy bez
skrajnych spacji. Grupy i przebiegi są wypisywane na stdout, a porównanie nazw pomija wielkość
liter. Brak wartości, pusta nazwa lub wadliwa wartość dają `UNVERIFIED`. Dwie różne znane nazwy
dają `machine_status: MIXED`, blokują oba warianty dopasowania z powodem
`mixed_machine_identity` i kończą analizę kodem 2 po zapisaniu wszystkich wierszy CSV.
Przy jednorodnej potwierdzonej serii status maszyny to `CONSISTENT`. Przy niepełnych danych i braku
znanego konfliktu dopasowanie pozostaje opisowe i ma `machine_status: UNVERIFIED`.
Przy jednoczesnym konflikcie maszyny i playera oba statusy mają wartość `MIXED`, a powód
dopasowania wskazuje konflikt maszyny. Diagnostyka wypisuje obie grupy konfliktów.

B-929 sprawdza rodzinę API grafiki z `system.graphicsApi` w wybranym raporcie i źródłowym
`run.json`. `summary.csv` pokazuje wartość z raportu (lub z `run.json`, gdy raport jej nie podaje)
w kolumnie `graphics_api`, a w `graphics_api_run` pokazuje wartość ze źródła. Stdout wymienia grupy
API i odpowiadające im przebiegi. Wersja i poziom funkcji Direct3D w zapisie Unity należą do
tej samej rodziny, np. `Direct3D 11.0 [level 11.1]` i `Direct3D 11` to D3D11.
Różne rodziny w serii dają `graphics_api_status: MIXED` i `reason: mixed_graphics_api`.
Sprzeczne rodziny w raporcie i `run.json` danego przebiegu dają status `MISMATCH` i powód
`graphics_api_metadata_mismatch`. W obu przypadkach analizator zachowuje wiersze CSV, blokuje
oba dopasowania i zwraca kod 2. Jeśli co najmniej jednego przebiegu nie można przypisać do rodziny,
a pozostałe są zgodne, status to `UNVERIFIED`, a dopasowanie pozostaje opisowe.

B-552 rozpoznaje kopie na podstawie SHA-256 źródłowego `frames.csv` i tego samego czasu startu
okna `run.json → recording.windowStartUtc` albo, przy jego braku, czasu startu procesu
`pc-metrics-meta.json → playerLaunchUtc`. Znaczniki czasu z offsetem są porównywane w UTC,
z uwzględnieniem maszyny, gdy wpisano jej nazwę. Same statystyki, nazwa katalogu i znacznik
wrappera o rozdzielczości sekundy nie wystarczają do potwierdzenia kopii. Starsze raporty bez
skrótów można sprawdzić, gdy zachował się ślad i czas startu. Bez tych dowodów wiersz pozostaje
na dotychczasowych zasadach.

CSV zachowuje wszystkie wiersze z raportem i wskazuje reprezentanta kopii w `duplicate_of`.
Analizator wybiera najpierw przebieg dopuszczony do głównego modelu, potem przebieg dopuszczony
do porównania bez filtra obciążenia. Remis rozstrzyga kolejność nazw katalogów. Kwalifikujące się
kopie mają `fit_exclusion: duplicate_measurement` w obu dopasowaniach. Każda potwierdzona kopia
daje komunikat na stderr z nazwą reprezentanta i kod 2 po zapisaniu `summary.csv` i `fit.json`.

Do modelu danego tieru wchodzą kandydaci `unc-<tier>` z rzeczywistym `qualityName` zgodnym z nazwą,
`targetFrameRate=1000` i `vSyncCount=0`, dodatnim skończonym p50 klatki i skończonymi,
nieujemnymi p50 trójkątów i draw calls. Przebiegi `NO_BUDGET`, `PASS` i `FAIL` bez
`invalid_reasons` są poprawnymi obserwacjami. `FAIL` oznacza przekroczony budżet, więc jego usunięcie
preferowałoby szybsze przebiegi. Brak opcjonalnego pomiaru CPU lub GPU pozwala użyć p50 klatki i liczników renderu.
Bez opisu obciążenia analizator używa wszystkich kwalifikujących się prób, z obciążeniem nieznanym.
Gdy jest opis, główne dopasowanie pomija obciążone i nieznane próby. `without_contention_filter` zawiera
porównawcze dopasowanie dla wszystkich kwalifikujących się prób, a `coefficient_delta` różnicę między modelami
(główny minus porównawczy), jeśli oba mają pełną rangę.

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
