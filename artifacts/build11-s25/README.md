# Plan i procedura pomiarowa buildu #11 (`build11-s25`)

Uruchom build #11 po zakończeniu fal 16–17, scaleniu ich wyników z kodem wydania i reimporcie 54 regionów Win64 według [instrukcji fali 17](../regen-wave-17-s25/README.md). Przed pomiarami potwierdź dostępność scen Low i High oraz ich odpowiedników Tile w checkoucie budującym.
Wszystkie wartości progowe klas D74/D83 w `tools/pcperf/budgets/pc-budgets.json` mają status `WORKING_VALUE`.

---

## 1. Stan wstępny i weryfikacja artefaktów przed buildem

- **`art-source/truck/interior/export/SM_CabInterior_LOD0.fbx`:** plik poza gitem (`art-source/truck/interior/.gitignore`), **zweryfikowany na dysku** (`17 644 652 B`, `2026-11-27 17:47`).
- Weryfikacja automatyczna przed buildem:
  - `pwsh scripts/cab-lod0.ps1 -Require` (exit `0` = FBX obecny; gdyby zaginął na świeżym checkoucie: `pwsh scripts/cab-lod0.ps1 -Build`, ok. 9 min Blender 4.2).
  - `uv run --no-project python scripts/check-build-scenes.py --regions d67-full --require-tiles --require-high` (54 regiony zestawu `d67-full`, Low + High + kafelki streamingowe).
- **Ważna uwaga sprzętowa:** pomiary `pc-metrics` w buildzie #10 (`artifacts/full-build-10-s24/`) wykonano na **GTX 1070 + i5-10400F (D3D11, `informational`)**, natomiast maszyna deweloperska **RTX 5070 + Core Ultra 7 270K** jest wpisana w `tools/pcperf/budgets/pc-machines.json` jako `emulation` (D76, wymaga `1920x1080`, `WindowMode borderless|exclusive`, `VSync 0`, `Low/30` lub `High/60`). Skrypt `measure.ps1` wymusza te parametry w każdym przebiegu klasy.

---

## 2. Kolejność wykonania przez lidera

Wszystkie kroki można podejrzeć bez uruchamiania Unity ani playera:
```powershell
pwsh artifacts/build11-s25/measure.ps1 -WhatIf
# lub na już zbudowanym exe:
pwsh artifacts/build11-s25/measure.ps1 -DryRun -Steps Measure,Summary -Exe 'artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe'
```

### Krok (1) — Preflight i `TruckAssetBuilder`
```powershell
pwsh artifacts/build11-s25/measure.ps1 -Steps Preflight,TruckBuild
# Dodaj -InstallWorldC tylko w razie aktualizacji TRAKT w istniejących scenach WorldC.
```
Po wyjściu z Unity sprawdź `git status --porcelain -- game/ProjectSettings/` i w razie zmian cofnij `git checkout -- game/ProjectSettings/QualitySettings.asset`.

### Krok (2) — Build Windows x64 (`d67-full`)
```powershell
pwsh scripts/build-windows.ps1 -Slot -SlotOwner build11-s25 -Regions d67-full
# Dry-run weryfikacji paczki (wspiera --dry-run):
$buildDir = 'artifacts/win/kamion-<ver>-<sha>-regions' # Wstaw katalog wypisany przez build-windows.ps1.
uv run --no-project python scripts/package-windows.py $buildDir --dry-run
```

### Krok (3) — Pomiary `scripts/pc-metrics.ps1`
Pełna seria uruchamiana przez:
```powershell
$exe = Join-Path $buildDir 'Kamion.exe'
pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe $exe
# Z opcjonalnymi parami A/B bez limitu FPS (-Fps 1000) dla rozdzielenia kosztu GPU/CPU:
pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe $exe -IncludeUncappedAB
# Wznowienie po przerwaniu:
pwsh artifacts/build11-s25/measure.ps1 -Steps Measure,Summary -Exe $exe -Resume
```

Przed serią włącz okienka lusterek i dolne szkła klasy IV. Przebiegi kabinowe wymuszają widok `cam=cab`. Używaj tych samych ustawień w obu przebiegach pary A/B. `-Resume` pomija przebiegi z użytecznym werdyktem, gdy SHA pliku EXE, rewizja i hash treści z `build-id.json` oraz argumenty i klasa pomiaru zgadzają się z metadanymi przebiegu. `INVALID` jest ponawiany. Samodzielny `Summary` wymaga tego samego `-Exe` i opcji matrycy. Zapisuje metryki tylko z dopasowanych przebiegów i podaje ich tożsamość. Osobny `-OutDir` pozwala zachować poprzednią serię.

**Zakres przebiegów w `measure.ps1`:**
1. **Porównanie z buildem #10 (`RefDurationSeconds = 90 s`):** `knyszyn-w` i `dk65-07` w klasach `zalecany` (`High/60`) oraz `min` (`Low/30`).
2. **8 kafli miejskich > 2,0 M `frame_estimate` + `bialystok-industrial-c` (`DurationSeconds = 45 s`, > 600 klatek także przy 30 FPS):**
   - W trybie `qacam=<id>` (dokładna pozycja najgorszej kamery z `artifacts/codex-city-budget-s25/WYNIKI.md` — zweryfikowana w `control_cameras.json`):
     - `bialystok-wygoda`: `qacam=roundabout_01_above` (High & Low — **`route_start.json` ma tylko 91 m w rogu SW, 2643 m od ronda, więc działa wyłącznie `qacam`**)
     - `bialystok-bojary`: `qacam=route_s0612` (High & Low)
     - `bialystok-maczka`: `qacam=route_s0440` (High & Low)
     - `bialystok-mickiewicza`: High `qacam=dw678_ciolkowskiego`, Low `qacam=roundabout_03_above` (**Low 425 m od trasy → wymaga `qacam`**)
     - `bialystok-kleeberga`: `qacam=route_s0159` (High & Low)
     - `knyszyn`: `qacam=gardens_tykocka_eye` (High & Low)
     - `bialystok-krywlany`: `qacam=route_s0461` (High & Low)
     - `monki`: `qacam=route_s0170` (High & Low)
     - `bialystok-industrial-c` (REF): `qacam=stretch_04` (High & Low)
   - W trybie `Cab` (`route_s=<m>`, widoczna kabina + lusterka klasy II/IV na kluczowych gęstych kaflach):
     - `bialystok-bojary` (`route_s=612`, High/60 i Low/30), `bialystok-maczka` (`route_s=440`, High/60), `bialystok-mickiewicza` (`route_s=2038`, High/60), `bialystok-industrial-c` (`route_s=360`, High/60 i Low/30).
     - *Uwaga metodologiczna:* `DrivingLabBootstrap.ActivateControlCamera` (`-qacam`) wyłącza `mainCamera` i HUD (lusterka w oknach nie renderują się), dlatego testy z `route_s` są potrzebne do uchwycenia pełnego budżetu z kabiną i lusterkami.
3. **Izolacje A/B (`High/60`, opcjonalnie z `-IncludeUncappedAB`):**
   - **Minimalna rozdzielczość lusterek klasy II:** `bialystok-bojary` `route_s=612` (Cab). Porównaj próg rozdzielczości z tieru z `rq_mirror_main=0`, który usuwa próg, zachowując render obu lusterek.
   - **Karty liści `rq_cardedge=0` (`VegCardEdge`):** `bialystok-maczka` `qacam=route_s0440` (kafel z największym udziałem drzew w `frame_estimate`) — bazowo vs `rq_cardedge=0`.
   - **Far ring `-farRing off` na `edge-north` z `-stream 1`:** `knyszyn-w` `qacam=edge-north,stream=1` vs `qacam=edge-north,stream=1,farRing=off` (`FarRing.cs` obsługuje zarówno `-farRing off`, jak i `KAMION_FAR_RING=off`; skrypt zeruje zmienną środowiskową przed każdym przebiegiem).

### Odbiór wizualny — Tykocin, Knyszyn-W i Kozince

W fali 15 `vqa.ps1` ograniczył Tykocin do trzech kadrów pomnika Czarnieckiego oraz pominął `knyszyn-w` i `dk65-07`. Macierz fali 16 obejmuje `dk65-07` z kamerami `drive_wood,owner02_seam_n_cab` i pomija oba pozostałe kafle. Wszystkie sześć kamer odbioru istnieje w `control_cameras_place.authored.json` swoich kafli. Generator zapisuje je w `generated/control_cameras.json`, a importer dodaje je do sceny. `scripts/visual-qa.ps1 -Cameras` przekazuje listę do filtra Unity, który uznaje łączniki i podkreślenia za równoważne.

| Kafel | Kamera | Co ocenić w obu pogodach |
|---|---|---|
| `tykocin` | `look-narew-portal-s` | Oparcie obu chodników przy południowym przyczółku mostu DW671 |
| `tykocin` | `water-oblique-bridge` | Bryła kościoła Trójcy i styk chodnika z przyczółkiem |
| `tykocin` | `look-tykocin-plaza-se` | Fasada kościoła od placu |
| `knyszyn-w` | `dk65-polna`, `dk65-goniadzka` | Brzeg łanu kukurydzy bez jednolitej pionowej ściany i szachownicy |
| `dk65-07` | `drive-kozince` | Osadzenie najbliższych pni i kęp przy drodze |

Uruchom `before` na zaimportowanych scenach High stanu bazowego, a `after` na scenach High po regeneracji i imporcie stanu buildu #11. Domyślna sekwencja `measure.ps1` wykonuje etap `VisualQA` w fazie `after`. Każda faza daje 12 PNG w High PC (Win64, 1920×1080, clear i overcast). Skrypt zajmuje i zwalnia slot `heavy`.

```powershell
pwsh artifacts/build11-s25/measure.ps1 -Steps VisualQA -VisualPhase before
pwsh artifacts/build11-s25/measure.ps1 -Steps VisualQA -VisualPhase after
# Alternatywne wejście dla tej samej fazy
pwsh artifacts/build11-s25/vqa-accept.ps1 -Phase after
```

Otwórz pary PNG z `artifacts/build11-s25/results/vqa-accept/<before|after>/<kafel>/High-<clear|overcast>/` i zapisz werdykt dla każdego wiersza. Przy odbiorze zieleni sprawdź również przejścia LOD w jeździe na `dk65-07`.

---

## 3. Lista kontrolna odbioru w playerze Windows

1. Uruchom `Kamion-okno.cmd`. Zapisz `gitSha` i `contentHash` z `build-id.json` oraz sprzęt i sterownik użyte do odbioru.
2. W Boot otwórz **Ustawienia → Sterowanie → Przypisania klawiszy i pada…** przed wejściem do jazdy. Zmień jedno przypisanie klawiatury na wolny klawisz. Jeśli masz pad, zmień też jedno jego przypisanie.
3. Zamknij panel, uruchom ponownie player, wróć do przypisań i potwierdź zapis. Wejdź na **DrivingLab — plac testowy**, sprawdź zmienione akcje w jeździe i przywróć wcześniejsze przypisania.
4. W High, w widoku Cab, otwórz **Ustawienia → Lusterka**. Na świeżym profilu sprawdź domyślnie włączone **Dolne szkła (klasa IV)**. Przy włączonych okienkach (`L`) obejrzyj oba dolne szkła i oba główne.
5. Wyłącz **Dolne szkła (klasa IV)**. Sprawdź podgląd, kliknij **Zastosuj** i wróć do kabiny. Oba dolne okienka znikają, a przy spojrzeniu na dolne szkła 3D pozostaje materiał bazowy. Sprawdź, że główne lusterka i kamera cofania (`V`) nadal działają.
6. Uruchom player ponownie i sprawdź, że wyłączenie się zapisało. Włącz dolne szkła i kliknij **Zastosuj**. Oba dolne obrazy powinny wrócić.
7. Na placu krótko naciśnij i przytrzymaj `K`, potem powtórz myszą na przycisku klaksonu HUD PC (jeśli potrzeba, przełącz na kamerę zewnętrzną `C`). Zwolnij przycisk także po przeciągnięciu kursora poza niego. Potwierdź minimum krótkiego sygnału, ciągły ton przy przytrzymaniu i wyciszenie po puszczeniu. Po powrocie z pauzy klakson ma być cichy, dopóki nie wciśniesz go ponownie.
8. Porównaj ten sam zalesiony kadr w dwóch startach playera `-scene dk65-07 -qacam drive-kozince -lighting clear -tier High` oraz `-scene dk65-07 -qacam drive-kozince -lighting clear -tier Ultra`, z tą samą rozdzielczością. Obejrzyj dalekie korony oraz zapisz VRAM i ustawienia obu prób. Oczekiwany największy mip albedo atlasów źródłowych 4096 × 1024 na PC to 2048 × 512 w High i 4096 × 1024 w Ultra. Rozdzielczość mipu potwierdź danymi z audytu tekstur, jeśli dostępne. Oględziny służą ocenie obrazu.
9. Przejedź odcinek z lasem na `dk65-07` w High i Ultra. Obserwuj przeskoki LOD, migotanie koron i zacięcia przy doczytywaniu.
10. Na placu odsłuchaj wycieraczki na sucho i z `-rq_wet 1`. Sprawdź szuranie w rytmie ramion i dźwięk parkowania.
11. Powtórz kilka lekkich dohamowań i przejazd z naczepą po nierównej nawierzchni. Zapisz wynik odsłuchu według tabeli poniżej.
12. Otwórz pary High clear i overcast z odbioru Tykocina, Knyszyna-W i Kozinców. Zapisz `PASS`/`FAIL` z nazwą kadru, a dla błędu w jeździe dołącz zrzut i log playera.

### Kryteria odsłuchu

Użyj widoku kabiny i kamery zewnętrznej (`C` / `Tab`). Plac testowy jest dostępny w Boot lub przez `Kamion.exe -scene DrivingLab`.

| Element | Sterowanie / warunek wywołania (z kodu C#) | Gdzie najlepiej sprawdzić | Co dokładnie usłyszeć / kryterium PASS | Wynik (`PASS`/`FAIL` + uwagi) |
|---|---|---|---|---|
| **1. Wycieraczki** | Klawisz **`U`** (`CycleWipers`): przełącza `Off → Intermittent → Slow → Fast → Off`. Warstwa sucha/mokra zależy od `_KamionWet >= 0.25` (zwykła pogoda = `wiper_dry`; z `-rq_wet 1` = `wiper_wet`). | Dowolna scena (`DrivingLab` lub `knyszyn-w`), na postoju lub w ruchu. Dodatkowe uruchomienie z `-rq_wet 1` dla wariantu mokrego. | - Wyraźne szurnięcie gumy w synchronizacji z ruchem ramion (`pitch = clip.length / CycleSeconds`, szybsze na `Fast`).<br>- Przy przełączeniu z `Fast → Off` słyszalne cichsze kliknięcie/dobiegnięcie `wiper_park`.<br>- Wyraźna różnica barwy kabina vs zewnątrz i `dry` vs `wet`. | `[ ]` |
| **2. Pisk hamulca roboczego** | Klawisz **`S` / `↓`** (`Brake`). Warunki `BrakeSquealGate`: prędkość **`1–15 km/h`**, ciśnienie **`0.22–0.65`**, żądanie **`0.12–0.75`** przez `>= 0.10 s`, bez hamulca postojowego (`Space`) i bez `HillHold`. Prawdopodobieństwo **`28 %`** na jedno naciśnięcie, cooldown **`3 s`**. | `DrivingLab` (prosta lub plac) albo dowolna ulica w `knyszyn-w` / `bialystok-bojary`. | - Rozpędź zestaw do ~20 km/h (`W`), puść gaz i przy `12 → 2 km/h` wykonaj 4–6 lekkich/średnich dohamowań (nie wciskaj do oporu na dłużej).<br>- W kabinie (tłumiony) i na zewnątrz (wyraźniejszy od przedniej osi) słyszalny krótki, naturalny pisk `brake_service_squeal` z lekką zmianą wysokości (`pitch 0.90–1.10`), bez zapętlenia ani „piszczenia na postoju”. | `[ ]` |
| **3. Klakson** | Klawisz **`K`** (przytrzymanie lub krótkie muśnięcie, min. czas `0.22 s`) oraz **przycisk klaksonu na HUD PC** (lewa strona dolnego bloku HUD). | Dowolna scena jazdy (`knyszyn-w` / `DrivingLab`), także podgląd w Ustawieniach → Sterowanie. | - Natychmiastowy atak przy wciśnięciu `K`, ciągłe brzmienie bez słyszalnego szwu pętli przy przytrzymaniu 2–3 s, płynny spadek i lekkie obniżenie tonu (`1.0 → 0.95`) po puszczeniu.<br>- Przycisk HUD reaguje identycznie jak `K`.<br>- W kabinie ciszej/cieplej (`cabHornFactor = 0.7`) niż na zewnątrz (`C`). | `[ ]` |
| **4. Grzechot naczepy i siodła** | Wymaga **sprzężonej naczepy** (domyślny start `Cargo24t`). Wyzwala się od `> 1.5 km/h` przy: przyspieszeniu pionowym `> 1.6 m/s²`, szybkości zawieszenia `> 0.28 m/s`, szarpnięciu siodła (`kingpinImpulse`), jeździe po nawierzchni `cobbles`/`gravel`/`grass`, lub tuż po sprzęgnięciu (`< 0.25 s`). | **`DrivingLab`**: pas przeszkód (`Obstacle lane`: progi 8/15 cm, próg zwalniający, koleiny) oraz pasy nawierzchni (`cobbles`, `gravel`, `grass`) przy `10–35 km/h`.<br>**Świat**: zjazd kołami naczepy na pobocze / bruk; odpięcie i podpięcie (`T` / `G`). | - Losowe, niemiarowe metaliczne stuknięcia łańcuchów, klamer plandeki i luzu siodła (`chain_a/b`, `tarp_a`, `kingpin`), proporcjonalne do nierówności.<br>- Brak grzechotu na gładkim asfalcie przy stałej jeździe i na postoju.<br>- W kabinie wyraźnie ściszony (`cabTrailerRattleFactor = 0.35`), na zewnątrz (`C`) dobrze słyszalny z okolic siodła/naczepy. | `[ ]` |

---

## 4. Tabela pomiarów do wypełnienia (Build #11)

### 4A. Porównanie z buildem #10 (`knyszyn-w`, `dk65-07`)

*Baza Build #10: `0.1.0-8511a411d8`, GTX 1070 + i5-10400F, 1920×1080, High/60 (`artifacts/full-build-10-s24/evidence/`).*

| Przebieg | Klasa / tryb | Build #10 tris p95 | Build #10 DC p95 | Build #10 GPU p50/p95 [ms] | Build #10 CPU p50/p95 [ms] | **#11 tris p50 / p95** | **#11 DC p50 / p95** | **#11 GPU p50 / p95 [ms]** | **#11 CPU p50 / p95 [ms]** | **#11 frame p50 / p95 [ms]** | Werdykt |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `ref-knyszyn-w-high60` | `zalecany` (High/60) | 3 303 909 | 1 377 | 6,48 / 8,39 | 4,09 / 5,29 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `ref-knyszyn-w-low30` | `min` (Low/30) | *(brak w #10)* | — | — | — | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `ref-dk65-07-high60` | `zalecany` (High/60) | 2 253 633 | 1 034 | 7,55 / 8,21 | 3,67 / 4,48 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `ref-dk65-07-low30` | `min` (Low/30) | *(brak w #10)* | — | — | — | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |

### 4B. 8 kafli miejskich + C (`zalecany` High/60 i `min` Low/30)

*Kolumna `frame_est` / `rt_pc` pochodzi z `artifacts/codex-city-budget-s25/WYNIKI.md` (fala 14 `bb3e5eccc`, główna kamera bez cieni i lusterek; `pc-metrics` sumuje wszystkie passy).*

| ID przebiegu | Kafel (`kamera` / `route_s`) | Klasa | `frame_est` [M] | `rt_pc` [M] | **#11 tris p50 / p95** | **#11 DC p50 / p95** | **#11 GPU p50 / p95 [ms]** | **#11 CPU p50 / p95 [ms]** | **#11 frame p50 / p95 [ms]** | Werdykt |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| `city-bialystok-wygoda-high60` | `wygoda` (`qacam=roundabout_01_above`) | High/60 | 3,45 | 3,00 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-wygoda-low30` | `wygoda` (`qacam=roundabout_01_above`) | Low/30 | 1,33 | 1,31 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-bojary-high60` | `bojary` (`qacam=route_s0612`) | High/60 | 3,28 | 2,35 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-bojary-low30` | `bojary` (`qacam=route_s0612`) | Low/30 | 1,46 | 1,04 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-bojary-high60` | `bojary` (`route_s=612`, Cab+lusterka) | High/60 | 3,28 | 2,35 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-bojary-low30` | `bojary` (`route_s=612`, Cab+lusterka) | Low/30 | 1,46 | 1,04 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-maczka-high60` | `maczka` (`qacam=route_s0440`) | High/60 | 3,25 | 1,85 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-maczka-low30` | `maczka` (`qacam=route_s0440`) | Low/30 | 1,26 | 0,86 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-maczka-high60` | `maczka` (`route_s=440`, Cab+lusterka) | High/60 | 3,25 | 1,85 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-mickiewicza-high60` | `mickiewicza` (`qacam=dw678_ciolkowskiego`) | High/60 | 3,19 | 1,82 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-mickiewicza-low30` | `mickiewicza` (`qacam=roundabout_03_above`) | Low/30 | 1,42 | 0,95 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-mickiewicza-high60` | `mickiewicza` (`route_s=2038`, Cab+lusterka) | High/60 | 3,19 | 1,82 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-kleeberga-high60` | `kleeberga` (`qacam=route_s0159`) | High/60 | 2,64 | 1,79 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-kleeberga-low30` | `kleeberga` (`qacam=route_s0159`) | Low/30 | 1,10 | 0,79 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-knyszyn-high60` | `knyszyn` (`qacam=gardens_tykocka_eye`) | High/60 | 2,30 | 1,59 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-knyszyn-low30` | `knyszyn` (`qacam=gardens_tykocka_eye`) | Low/30 | 0,77 | 0,61 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-krywlany-high60` | `krywlany` (`qacam=route_s0461`) | High/60 | 2,30 | 1,51 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-krywlany-low30` | `krywlany` (`qacam=route_s0461`) | Low/30 | 0,91 | 0,57 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-monki-high60` | `monki` (`qacam=route_s0170`) | High/60 | 2,11 | 1,65 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-monki-low30` | `monki` (`qacam=route_s0170`) | Low/30 | 0,69 | 0,73 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-industrial-c-high60` | `industrial-c` (`qacam=stretch_04`, REF) | High/60 | 1,97 | 1,69 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `city-bialystok-industrial-c-low30` | `industrial-c` (`qacam=stretch_04`, REF) | Low/30 | 0,95 | 0,76 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-c-high60` | `industrial-c` (`route_s=360`, Cab+lusterka) | High/60 | 1,97 | 1,69 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `cab-c-low30` | `industrial-c` (`route_s=360`, Cab+lusterka) | Low/30 | 0,95 | 0,76 | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |

### 4C. Izolacje A/B (próg rozdzielczości lusterek klasy II, `VegCardEdge`, `farRing`)

| Test A/B | Wariant A (baza) vs Wariant B | **A tris p95 / DC p95** | **B tris p95 / DC p95** | **A GPU/CPU p95 [ms]** | **B GPU/CPU p95 [ms]** | **Δ (B − A)** |
|---|---|---:|---:|---:|---:|---|
| Próg rozdzielczości lusterek klasy II (`bojary`, `route_s=612`, Cab) | `ab-mirror-floor-on` vs `ab-mirror-floor-off` (`rq_mirror_main=0`) | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| `VegCardEdge` (`maczka`, `qacam=route_s0440`) | `ab-cardedge-on` vs `ab-cardedge-off` (`rq_cardedge=0`) | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |
| FarRing (`knyszyn-w`, `edge-north`, `stream=1`) | `ab-farring-on` vs `ab-farring-off` (`-farRing off`) | ___ / ___ | ___ / ___ | ___ / ___ | ___ / ___ | ___ |

---

## 5. Progi decyzji po pomiarach buildu #11

### 5A. Budżet miast — warianty A / B / C (`artifacts/codex-city-budget-s25/WYNIKI.md`)

Punkty odniesienia z `tools/pcperf/budgets/pc-budgets.json` (`WORKING_VALUE`):
- Klasa `zalecany` (D74): `frame_ms.p95 <= 18,5 ms`, `tris.p95 <= 6,0 M`, `draw_calls.p95 <= 4 000`; budżet D83 `High` na kamerę: `tris.p95 <= 4,0 M`, `DC.p95 <= 2 500`.
- Klasa `min` (D74): `frame_ms.p95 <= 36,0 ms`, `tris.p95 <= 2,0 M`, `draw_calls.p95 <= 2 000`; budżet D83 `Low`: `tris.p95 <= 1,5 M`, `DC.p95 <= 1 600`.
- Uwaga skalowania z `PC-BUDGET-2026-11-16.md`: na RTX 5070 przy High/60 najgorszy punkt z D83 (`maczka`) miał `3,28 ms` (zapas ~5× do `16,7 ms` na słabszym GTX 1660 / i5-9600), a na Low miał `1,85 ms` (zapas ~18× do `33,3 ms`). Jeśli pomiar #11 idzie na **RTX 5070**, próg `frame_ms <= 16,7 ms` sam nie wystarczy — trzeba patrzeć na `cpu_main_ms` / `gpu_ms` / `DC` / `tris`!

| Zmierzony wynik buildu #11 na 8 kaflach miejskich | Decyzja | Uzasadnienie i następny krok |
|---|---|---|
| **Wszystkie 9 kafli (w tym `wygoda`, `bojary` w `Cab`):**<br>• `zalecany`: `tris.p95 <= 6,0 M`, `DC.p95 <= 2 500` (lub `<= 3 000` na `bojary`/`wygoda`), na RTX 5070 `cpu_main_ms.p95 + gpu_ms.p95 <= 4,0 ms` (albo na GTX 1070/1660 `frame_ms.p95 <= 16,7 ms` i `gpu_ms.p95 <= 12,5 ms`)<br>• `min`: `tris.p95 <= 2,0 M`, `DC.p95 <= 1 600` (a dla Low `frame_ms.p50 <= 33,4 ms` — pamiętaj o błędzie progu `33,3` przy limicie 30 FPS!) | **Wariant C** *(rozszerzyć `test_budget_0221` na 54 kafle per typ)* **+ zostawić obecny stan miast (Wariant A jako baza)** | Geometria mieści się z zapasem w obu klasach PC. Wdrożyć Wariant C (progi ratchet per typ: `city_dense <= 3,60 M / 1,55 M`, `city_outer <= 2,40 M / 1,05 M`, `town <= 2,40 M / 0,85 M`, `rural <= 2,00 M / 0,70 M`, przy utrzymaniu `<= 2,00 M` na C) + poprawić estymator `frame_estimate` (frustum + pas terenu + `treeCardLodScale`) w kolejnym kroku. |
| **Graniczny zapas lub przekroczenie w `Cab` / `qacam`:**<br>• `tris.p95 > 6,0 M` **lub** `DC.p95 > 2 800` na `wygoda`/`bojary` **lub** na RTX 5070 `(cpu_main_ms + gpu_ms).p95 > 4,5 ms` (na GTX 1070 `gpu_ms.p95 > 13,5 ms` / spadki `< 60 FPS`) **lub** w `min` `tris.p95 > 2,0 M` / `DC.p95 > 2 000` | **Wariant B** *(redukcje w fali 15)* **+ Wariant C z zacieśnionymi progami** | Wdrożyć dźwignie o najmniejszym ryzyku wizualnym z `codex-city-budget-s25`:<br>1. **`B3` (`plots <= 200 m`, `furniture <= 300 m`)** — zbija 202–747 k tris i cienie;<br>2. **`B1` (`HLOD` kwartałów od 700 m + `LOD0 <= 200 m`)** — zbija draw calls;<br>3. **`B0` (`treeCardLodScale` 1,5 → 0,5–1,0 na High)** jeśli `ab-cardedge` / `maczka` pokazuje wysoki koszt GPU na liściach;<br>4. Na PC Low (`PcTierTable`): `lodBias` 1,0 → 0,75–0,80 jeśli `min` przekracza 2,0 M / 2 000 DC.<br>*(Dodatkowo, jeśli A/B `rq_mirror_main=0` daje `> 1,5 ms` na GTX 1070 lub `> 25 %` czasu CPU/GPU w `Cab`, rozważyć osobny ticket na rozdzielczość/harmonogram lusterek przy gęstych miastach.)* |
| **Jednoznaczny FAIL w `zalecany` lub `min`** przed uzyskaniem wyników z fali 15, brak czasu na przebudowę | **Wariant A (tymczasowo)** wyłącznie jako obejście do pomiaru + pilny ticket na Wariant B | Nie zamykać bramki; uruchomić B3+B1 w fali 15 i ponowić `measure.ps1` dla kafli z FAIL. |

### 5B. Daleki plan (`far_field`) — warianty A / B1 / B2 / C (`artifacts/agy-farfield-budget-s25/WYNIKI.md`)

Kontekst fali 14 (`HEAD`): `fields4` (ADR 0334 r4) dodał `forest_edge_mixed_far_atlas` (+4,3k .. +19,2k tris/kafel na High, **+0 DC**), a `neon-hvfar-s24` (ADR 0351) obniżył WN/SN (tak że w `knyszyn-w` całość `far_field` High spada z 63,9k do **53,3k**, a `dk65-07` jest na +3,6 % względem fali 12). Największe przyrosty leśne to `dw671-tykocin-04` (+20,9 %), `dk65-09` (+19,0 %), `dk65-08` (+16,6 %).

| Zmierzony wynik buildu #11 (`ref-*` vs #10 oraz A/B `ab-farring-on` vs `ab-farring-off`) | Decyzja | Uzasadnienie i następny krok |
|---|---|---|
| • Na `knyszyn-w` i `dk65-07`: brak regresji `tris.p95` / `DC.p95` / `gpu_ms` względem #10 (albo przyrost GPU `<= 0,3 ms` na GTX 1070 / `<= 0,1 ms` na RTX 5070), **oraz**<br>• A/B `-farRing on` vs `off` na `edge-north` (`-stream 1`): różnica `gpu_ms.p95 <= 0,4 ms` i brak ostrzeżeń / przekroczeń budżetu | **Wariant A / C** *(zostawić `HEAD` fali 14 bez zmian)* | Przyrost geometryczny `fields4` mieści się w marginesie błędu przy +0 DC, a `neon-hvfar-s24` kompensuje WN/SN. Opcjonalnie dla pewności dorzucić jeden przebieg `dw671-tykocin-04` lub `dk65-08` (`qacam=edge-north`). |
| • A/B `ab-farring-on` vs `off` albo porównanie `dk65-07` vs #10 pokazuje **zauważalny koszt GPU/overdraw** (`Δ gpu_ms.p95 > 0,5 ms` na GTX 1070 lub `> 0,2 ms` na RTX 5070) w `forest_edge_mixed_far_atlas` (`_HLOD_EDGE`), **ale** efekt kwater wieku i pojedynczych sosen/świerków nad okapem ma zostać | **Wariant B2** *(w fali 15)* | Przyciąć w `far_field.py`: `q == 0` i `total_s >= 24.0` w `end step-down` (`1` drzewo zamiast `3` na długich biegach) oraz `FAR_EMERGENT_STEP_M = (80, 130)`. Znika **~67–68 %** przyrostu tris przy zachowaniu sylwety ADR 0334 r4. |
| • Wyraźna regresja GPU/frame time na zalesionych kaflach lub odrzucenie wizualne „kępek” na skrętach BDOT | **Wariant B1** *(w fali 15)* | Usunąć pętlę `end_*` w `far_field.py` (zostaje `FAR_END_FLOOR = 0.30` i `overstorey`). Znika **78–79 %** przyrostu tris. |
| **Uwaga:** jeśli `ab-farring-on` vs `ab-farring-off` wykaże duży koszt samego mechanizmu `_FAR_RING_CLIP` (`discard` na `edge-north`), niezależnie od `fields4` | Osobna optymalizacja shadera `KamionFarRing.hlsl` | Sprawdzić czy `SectorVisible` wycina pełne sektory i czy clone materiału `_FAR_RING_CLIP` powoduje wzrost `batches`/`SetPass`. |

### 5C. Test A/B wariantów PC Low (`lodBias` / `cameraFarClip`, `artifacts/agy-pc-low-tier-s25/WYNIKI.md`)

`measure.ps1` **nie posiada parametru przełączającego wariant Low** (wszystkie przebiegi `*-low30` z sekcji 4 uruchamiają domyślny wariant **A** z `PcTierTable`: `lodBias = 1.0`, `cameraFarClip = 1500 m`). Ponieważ `PcGraphicsTiers` nadpisuje `QualitySettings.asset` w runtime, a `RenderOverrides` pozwala nadpisać oba pola w playerze na aktywnym `URP_PC_Low` bez zmiany kodu i `ProjectSettings`, porównanie **A / B / C** na najcięższych punktach wykonuje się ręcznie przez `scripts/pc-metrics.ps1 -Extra ...`:

- **Wariant A (baza buildu #11, `1.0 / 1500 m`):** bez flag `-rq_*` (wyniki już z `measure.ps1`, np. `city-bialystok-wygoda-low30`, `cab-bojary-low30`).
- **Wariant B (`0.75 / 1200 m`, szac. `rt_pc` `−25,5..−36,8 %` tris):** `-Extra rq_lod=0.75,rq_far=1200`
- **Wariant C (`0.5 / 900 m`, geometria/LOD jak mobilny Low na `URP_PC_Low`, szac. `rt_pc` `−53,0..−67,3 %`):** `-Extra rq_lod=0.5,rq_far=900`
  *(Opcjonalnie: `-Extra pc_tiers=0` cofa cały profil do mobilnego `QualityProfile` Low łącznie z `URP_Low`, brakiem HDR/post, 35 m cieni i `renderScale = 0.75` — nie mieszać tego w A/B samego `lodBias`/`farClip`.)*

```powershell
# Przykład na najcięższym mieście i widoku Cab z lusterkami (klasa min, 1920x1080 Low/30, VSync 0):
$exe = 'artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe'
pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene bialystok-wygoda -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 45 -WarmupSeconds 5 -Class min -Extra 'qacam=roundabout_01_above,rq_lod=0.75,rq_far=1200' -OutDir 'artifacts/build11-s25/results/ab-low/wygoda-B'
pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene bialystok-wygoda -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 45 -WarmupSeconds 5 -Class min -Extra 'qacam=roundabout_01_above,rq_lod=0.5,rq_far=900'  -OutDir 'artifacts/build11-s25/results/ab-low/wygoda-C'
pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene bialystok-bojary -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 45 -WarmupSeconds 5 -Class min -Extra 'route_s=612,cam=cab,rq_lod=0.75,rq_far=1200' -OutDir 'artifacts/build11-s25/results/ab-low/bojary-cab-B'
pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene bialystok-bojary -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -DurationSeconds 45 -WarmupSeconds 5 -Class min -Extra 'route_s=612,cam=cab,rq_lod=0.5,rq_far=900'  -OutDir 'artifacts/build11-s25/results/ab-low/bojary-cab-C'
# Opcjonalnie bez limitu FPS (rozdzielenie kosztu CPU/GPU na RTX 5070 — pominąć -Class): -Fps 1000
```

| Wynik w Build #11 (`wygoda`, `bojary` `Cab`, `mickiewicza` Low/30) | Decyzja dla `PcTierTable` Low | Próg przejścia i akcja |
|---|---|---|
| **A (`1.0 / 1500 m`):** `tris.p95 <= 1,5 M` (`<= 2,0 M` w `Cab`), `DC.p95 <= 1 600` (max `<= 2 000`), na RTX 5070 `(cpu_main_ms + gpu_ms).p95 <= 3,0 ms` | **Zostawić Wariant A** | Zapas mieści się w klasie `min` i `tileBudgetsD83`; odłożyć kalibrację do pomiaru na HD 630 / GTX 660. |
| **A przekracza** (`tris.p95 > 1,5 M` w miastach lub **`> 2,0 M` / `DC.p95 > 2 000`** na `wygoda`/`bojary` `Cab`), a **B (`0.75 / 1200 m`)** mieści `tris.p95 <= 1,5 M` i `DC.p95 <= 1 600` bez dokuczliwego pop-inu drogi | **Wdrożyć Wariant B (`0.75 / 1200 m`)** | Zmiana wyłącznie `lodBias = 0.75f`, `cameraFarClip = 1200f` (i `forestHlodCullM = 1200f`) w `PcTierTable.cs`; zachowuje `_KamionImpostorBlend = 1` i znaki do `187,5 m`. |
| **B nadal przekracza** `2,0 M` tris / `2 000` DC (lub test na iGPU HD 630 / GTX 660 nie trzyma 30 FPS) | **Wariant C (`0.5 / 900 m`)** lub **B + fala 15 (`B3`+`B1`)** | Ocenić na screenach `Cab` z `bojary`/`maczka` pop-in `markings` (`197 m` przy 70°) i `road` (`362 m`) w C; przy odrzuceniu wizualnym C zostawić **B** + redukcje geometrii z §5A. |
