# Regeneracja świata w fali 17 i reimport przed buildem #11

Fala 17 przebudowuje [kafel C](queue.csv) po poprawce berberysu. Finał i reimport obejmują [54 kafle](queue-full.csv) z inwentarza fali 16. Regeneracja C i reimport są osobnymi krokami uruchamianymi na pierwszym planie.

## Kolejność dla lidera

1. W worktree fali 16 uruchom jej finał. Zintegruj wyniki i commity fali 16 oraz pakiet skryptów fali 17. Upewnij się, że wspólne GLB odpowiadają manifestom commitów, ponieważ ścieżka `Data/raw/derived` jest junctionem.
2. Zintegruj `codex-berberis-glow-s25`, następnie `codex-car-weathering-s25` i `codex-contact-shadow-r2-s25`. Przed reimportem potrzebny jest też gotowy importer i zestaw źródłowy impostorów Ultra, zmiana kolizji placów oraz dane z `ground_base_extend_m` po falach 15 i 16. Sam reimport pobiera ustawienia i assety z checkoutu użytego do importu.
3. Utwórz worktree `regen-wave-17-s25` z przygotowanego commita. Uruchom plan, potem przygotowanie. Przygotowanie importuje C z istniejących GLB, audytuje linie WN dla 54 kafli i zapisuje bazowe kadry.

   ```powershell
   pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-17-s25 -Base main
   Set-Location .claude/worktrees/regen-wave-17-s25
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Tile bialystok-industrial-c -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1
   ```

4. Obejrzyj kadry bazowe, wykonaj falę 17 i uruchom finał.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Tile bialystok-industrial-c
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/final.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-17-s25/final.ps1
   ```

   Łańcuch używa `wgpy.cmd` i buduje C z `--context`, następnie uruchamia daleki plan, eksport trasy oraz fidelity z `--art artifacts/regen-wave-17-s25/fidelity/bialystok-industrial-c` we własnym worktree. `.world` wznawia od importu, a `.done` od commita. Po błędzie fidelity użyj `pwsh -NoProfile -File artifacts/regen-wave-17-s25/fidelity-resume.ps1 -Tile bialystok-industrial-c -Chain D`. `redo-one.ps1 -Tile bialystok-industrial-c` powtarza całą budowę po naprawie wejść. `autocommit.ps1` zapisuje zaimportowany kafel. Finał przelicza linki tras, graf i katalog, sprawdza szwy, WN i przeszkody dla wszystkich 54 kafli, uruchamia cztery zestawy budżetowe i pełny `tests/gis`.

   W katalogu `C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-17-s25\` porównaj raporty WN, przeczytaj audyty szwów i przeszkód oraz obejrzyj pary PNG z `vqa/before/bialystok-industrial-c/` i `vqa/after/bialystok-industrial-c/`. Obie fazy renderują PC High, clear i overcast, dla `stretch_04` i `g3a_rondo_bie_approach` (ADR 0049). Zapisz ocenę berberysu, cieni kontaktowych i wyglądu nawierzchni w STATUS.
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
