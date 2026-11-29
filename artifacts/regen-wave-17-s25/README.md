# Regeneracja świata w fali 17 i reimport przed buildem #11

Fala 17 przebudowuje [cztery kafle](queue.csv) po poprawkach berberysu, pasa dzielącego S8 oraz tablic i latarni Tykocina. Finał i reimport obejmują [54 kafle](queue-full.csv) z inwentarza fali 16.

## Kolejność dla lidera

1. Sprawdź, czy przygotowany commit obejmuje finał fali 16, skrypty `codex-wave17-extend-s25` oraz zmiany z `codex-berberis-glow-s25`, `codex-car-weathering-s25`, `codex-contact-shadow-r2-s25`, `codex-critic-p2-s25` i `codex-review-fix-gen-s25`. Wspólne GLB pod junctionem `Data/raw/derived` muszą odpowiadać manifestom fali 16. Przed reimportem przygotuj też importer i zestaw źródłowy impostorów Ultra, zmianę kolizji placów oraz dane z `ground_base_extend_m` z fal 15 i 16.
2. Utwórz worktree `regen-wave-17-s25` z przygotowanego commita. Sprawdź plan obu łańcuchów i wykonaj przygotowanie. Skrypt audytuje linie WN dla 54 kafli, importuje cztery kafle z istniejących GLB i zapisuje kadry bazowe.

   ```powershell
   pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-17-s25 -Base main
   Set-Location .claude/worktrees/regen-wave-17-s25
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain D -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain B -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1
   ```

3. Obejrzyj kadry bazowe. Uruchom poniższe komendy w dwóch terminalach w tym samym worktree, każdą na pierwszym planie.

   ```powershell
   # Terminal 1
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain D
   # Terminal 2
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain B
   ```

   | Łańcuch | Kolejność kafli | Suma build_s (s) | Suma total_s (s) |
   | --- | --- | ---: | ---: |
   | D | `bialystok-industrial-c` → `tykocin` | 1867 | 2622 |
   | B | `dk65-01` → `dk8-s8-jeroniki` | 1899 | 2615 |

   Sumy pochodzą z `artifacts/regen-wave-16-s25/queue-full.csv`. Blokady łańcuchów dopuszczają do dwóch przebiegów `build_world` tej fali jednocześnie. Importy Unity są serializowane. Skrypty pobierają slot heavy dla generowania i dla importu.

   Łańcuch używa `wgpy.cmd` i kolejno uruchamia `build_world --context`, daleki plan, eksport trasy, fidelity i import. Znacznik `.world` pozwala wznowić od importu, a `.done` od commita. Ponów ten sam łańcuch lub wybierz kafel przez `chain.ps1 -Tile <kafel>`. Po błędzie fidelity użyj `fidelity-resume.ps1 -Tile <kafel> -Chain <B|D>`. `redo-one.ps1 -Tile <kafel>` powtarza generowanie i import po naprawie wejść. `autocommit.ps1` zapisuje zaimportowane kafle.

4. Po zakończeniu obu łańcuchów uruchom finał. Finał przelicza linki tras, graf i katalog, sprawdza szwy, WN i przeszkody dla 54 kafli, uruchamia cztery zestawy budżetowe i pełny `tests/gis`.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/final.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/final.ps1
   ```

   W `C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-17-s25\` porównaj raporty WN i przeczytaj audyty szwów oraz przeszkód. Obejrzyj pary PNG z `vqa/before/<kafel>/High-{clear,overcast}/` i `vqa/after/<kafel>/High-{clear,overcast}/`. Zapisz ocenę w STATUS.

   | Kafel | Kamery PC High | Co sprawdzić |
   | --- | --- | --- |
   | `bialystok-industrial-c` | `stretch_04`, `g3a_rondo_bie_approach` | Berberys, cienie kontaktowe i nawierzchnia (ADR 0049) |
   | `dk65-01` | `s8_corner_eye` | Pas dzielący przy ekranach S8 (ADR 0293) |
   | `dk8-s8-jeroniki` | `route_s0159` | Pas dzielący z kamery na jezdni S8 w pobliżu szwu (ADR 0292) |
   | `tykocin` | `czarniecki_pedestal_0320b`, `look_tykocin_plaza_se` | Tablice i latarnie na Rynku (ADR 0320) |
5. Na tym samym worktree, po finale i zamknięciu Unity, uruchom reimport. Sceny i zasoby zostaną zebrane w tym projekcie, który następnie posłuży do buildu.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/reimport-all.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/reimport-all.ps1
   ```

6. W projekcie fali 17 uruchom procedurę buildu #11. Preflight sprawdza również sceny streamingowe High i Low.

   ```powershell
   pwsh -NoProfile -File artifacts/build11-s25/measure.ps1 -Worktree (Get-Location).Path -Steps Preflight,TruckBuild,Build,Measure,Summary
   ```

## Reimport i wznowienie

- Przed pierwszym importerem `props-library.py` weryfikuje pary Low/High GLB, trasy i pliki instancji z manifestów 54 kafli. `PR.export` odtwarza standardowe prototypy ze wszystkimi kodami z katalogu znaków i wariantami kodów użytymi w świecie. Tablice i zespoły rejestrowane w czasie wcześniejszej generacji zachowują wymiary, osadzone lica, LOD i extras. Gdy nazwy się powtarzają, wspólna geometria preferuje C, a biblioteka regionalna zachowuje własną geometrię i tekstury zgodnie z ADR 0174. Importer korzysta z osobnych bibliotek drzew, landmarków i dopuszczonych Fab. Inwentarz sprawdza ich nazwy wraz z indeksami wariantów drzew.
- Powstałe `street_props.glb` i `props_meta.json` muszą zawierać `lamp_heritage_4m` oraz komplet używanych ID ulicznych. Nowe mapy atlasu pojazdów omijają starszy regionalny plik przez fallback do świeżej biblioteki wspólnej. Koordynator kopiuje sprawdzony komplet do `art-source/world` każdego checkoutu przed importem. `run/reimport/<SHA>/library.ready` wskazuje aktualny katalog biblioteki i zapisuje hashe jej wejścia oraz wyjścia.
- Pięć kolejek A–E (11/11/11/11/10) korzysta z osobnych checkoutów `w17-<SHA8>-<litera>-<hash wejścia>` i lokalnych `Library`. Zmiana kopiowanego wejścia tworzy świeży checkout danej kolejki. Zapewnij miejsce na kopie projektu i wyników oraz pliki LFS. Worker dostaje slot heavy dla każdego importu i respektuje `PHONE_RUN`. Nakładki prywatne tylko odczytują GLB z głównego `Data/raw/derived`. Import Win64 obejmuje Low i High z materiałami High. Reimport używa `scripts/import-region.ps1` bez `-Build`, a shim blokuje awaryjne wywołanie `build_world.py` i `export-route.py`.
- Log każdego kafla zapisuje się w `logs/reimport-<kafel>.log`, a log Unity w `reimport/<litera>/logs/` we wspólnych artefaktach fali. Bramki sprawdzają potwierdzenie importu obu tierów, cztery sceny, brak ostrzeżeń o pominiętych prototypach lub brakujących wypiekach impostorów, `col_yard_asphalt` w scenie streamingowej C i dodatnie `groundBaseDepth` tam, gdzie wejście ma przedłużenia podstaw. High zasila również Ultra, więc sprawdź w playerze #11 wygląd i wybór atlasów Ultra zgodnie z odbiorem gałęzi impostorów.
- Po przerwaniu ponów tę samą komendę przy tym samym HEAD. Zachowaj `run/reimport/<SHA>/` i checkouty workerów do potwierdzenia `reimport.complete`. `STOP` obok skryptu zatrzymuje kolejne importy. Zapis ukończonego kafla wiąże hash wejścia z hashem plików powstałych w Unity i ścieżką logu. Koordynator sprawdza również bajty publikacji, w tym `.meta`. Zmiana pliku w projekcie builda powoduje ponowne skopiowanie sprawdzonych wyników workera. Świeża rewizja Git rozpoczyna osobny reimport.
