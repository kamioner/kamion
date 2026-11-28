# Regeneracja świata — fala 16, sesja 25

Fala 16 przebudowuje 27 kafli z [kolejki](queue.csv). To dopełnienie `queue.csv` fali 15 do [inwentarza 54 kafli](queue-full.csv). Obie fale obejmują w sumie 54 kafle po integracji osadzania roślin na siatce 1 m (`codex-floating-plant-s25/REBUILD.csv`), berberysu i cieni kontaktowych.

## Kolejność dla lidera

1. Zakończ falę 15 i scal ją oraz skrypty fali 16 do `main`. Potwierdź, że 27 wyników fali 15 pochodzi z przebiegów po integracji trzech zmian wymienionych wyżej. Jeśli część kafli fali 15 powstała wcześniej, uzupełnij je w jej zakresie przed startem fali 16. Obie fale korzystają ze współdzielonych danych `Data/raw/derived`.
2. Utwórz worktree z aktualnego `main`. Skrypty wykonawcze sprawdzają gałąź `regen-wave-16-s25` i junction `Data/raw/derived` do wspólnego katalogu.

   ```powershell
   pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-16-s25 -Base main
   Set-Location .claude/worktrees/regen-wave-16-s25
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Tile dk65-07 -WhatIf
   ```

3. Uruchom przygotowanie. Audyt WN obejmuje 54 kafle. Visual-QA importuje pięć kafli kontrolnych i zapisuje bazę High PC dla clear i overcast. Źródła OSM po migracji w fali 15 są wejściem do przebiegu.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/prepare.ps1
   ```

4. Uruchom jeden łańcuch na konsolę w tym samym worktree, na pierwszym planie. Każdy łańcuch zajmuje slot heavy do pracy generatora. Importy Win64 High są serializowane w worktree i też zajmują slot heavy. Każdy udany import kończy się próbą zapisu commita.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Chain A
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Chain B
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Chain C
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Chain D
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/chain.ps1 -Chain E
   ```

   Zachowaj `run/` do finału. Ponów polecenie łańcucha po przerwaniu. Znacznik `.world` pozwala wznowić od importu, a `.done` od zapisu commita. Po błędzie fidelity polecenie poniżej wymaga wpisów `END … exit=0` dla budowy, dalekiego planu i eksportu trasy z ostatniej próby, a po powtórzeniu fidelity wznawia łańcuch.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/fidelity-resume.ps1 -Tile dk65-07 -Chain D
   ```

   Po naprawie generatora pełną powtórkę kafla wykonuje `redo-one.ps1 -Tile <id>`. Do zapisu już zaimportowanych kafli służy `autocommit.ps1`.

5. Po zakończeniu A–E uruchom finał. Aktualizuje linki tras, graf kafli i katalog regionów. Sprawdza szwy, WN i przeszkody dla wszystkich 54 kafli, cztery testy budżetowe oraz cały `tests/gis`. Generuje też odpowiadające bazie PNG „po”.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-16-s25/final.ps1
   ```

   Obejrzyj pary PNG clear i overcast, porównaj oba audyty WN oraz przeczytaj raporty szwów i przeszkód. Zapisz ocenę w STATUS przed przekazaniem do buildu.
6. Przygotuj build #11 po integracji fali 16. Sceny i assety w `game/Assets/_Generated/World` są poza Gitem. W worktree buildu zapewnij aktualne importy Low i High wraz ze scenami streamingowymi dla wszystkich 54 kafli. Dla brakujących lub starszych importów użyj gotowych GLB obu fal i importu bez `-Build`. Następnie uruchom procedurę buildu.

   ```powershell
   pwsh -NoProfile -File artifacts/build11-s25/measure.ps1 -Steps Preflight,TruckBuild,Build,Measure,Summary
   ```

## Łańcuchy według pomiaru fali 14

Przydział malejąco według `total_s`, zawsze do łańcucha z najmniejszą sumą i alfabetycznie przy remisie. `total_s` sumuje udane etapy `build_world`, `far_field`, `export-route` i `fidelity` z logów `regen-wave-14-s24/logs/tile-<id>.log`. Czasy importów, oczekiwania na sloty i audytów są poza sumą.

| Łańcuch | Kafle | `build_s` [s] | `total_s` [s] |
| --- | ---: | ---: | ---: |
| A | 5 | 2 933 | 3 880 |
| B | 5 | 3 018 | 3 663 |
| C | 6 | 2 856 | 3 744 |
| D | 6 | 3 183 | 3 915 |
| E | 5 | 2 820 | 3 688 |
| Razem | 27 | 14 810 | 18 890 |

## Kontrola obrazu

| Kafel | Kamery |
| --- | --- |
| `knyszyn-s` | `dk65_forest` |
| `dk65-07` | `drive_wood`, `owner02_seam_n_cab` |
| `dw671-tykocin-03` | `route_s2035` |
| `monki-e` | `route_s0146` |
| `s8-01` | `roundabout_01_above` |

Porównaj osadzenie roślin i cienie przy gruncie, wygląd berberysu tam, gdzie występuje, oraz daleki plan i przewody. Stały tryb `-Neighbours none` pozwala porównać przebiegi niezależnie od scen dostępnych w sąsiedztwie. Do oceny geometrii szwów użyj pełnego audytu. Logi i raporty trafiają do `C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-16-s25\`, obrazy do `vqa/before/` oraz `vqa/after/` w tym katalogu. Surowe raporty fidelity zapisują się w worktree pod `artifacts/regen-wave-16-s25/fidelity/`.
