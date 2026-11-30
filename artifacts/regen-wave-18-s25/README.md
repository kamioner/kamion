# Fala 18 przed buildem Windows #11

Decyzja właściciela z 29 listopada obejmuje 47 kafli z odsłoniętym klinem trawnika przy ogrodzeniu. Pierwsza tura obejmuje 18 kafli z wynikiem co najmniej 1000, druga pozostałe 29. W kolejce są wszystkie cztery kafle zastąpionej fali 17. Finał i reimport obejmują komplet 54 kafli. [Kolejka regeneracji](queue.csv) · [Inwentarz builda](queue-full.csv)

## Uruchomienie przez lidera

1. Po integracji pakietu sprawdź, czy baza zawiera poprawkę `88672fa4f`, zmiany zaplanowane dla fali 17 oraz importer obsługujący impostory Ultra i kolizje placów. Manifesty i współdzielone GLB z fal 15–16 są wejściem do audytu bazowego. Utwórz osobny worktree z junctionem `Data/raw/derived` do wspólnego katalogu.

   ```powershell
   pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-18-s25 -Base main
   Set-Location .claude/worktrees/regen-wave-18-s25
   $wave = 'artifacts/regen-wave-18-s25'
   pwsh -NoProfile -File "$wave/prepare.ps1" -WhatIf
   foreach ($chain in 'A','B','C','D','E') {
       pwsh -NoProfile -File "$wave/chain.ps1" -Chain $chain -WhatIf
   }
   pwsh -NoProfile -File "$wave/final.ps1" -WhatIf
   pwsh -NoProfile -File "$wave/reimport-all.ps1" -WhatIf
   ```

2. Zamknij Unity dla tego projektu. Przygotowanie audytuje WN dla 54 kafli, importuje istniejące GLB sześciu kafli kontrolnych i renderuje bazę w Win64 High, clear oraz overcast. Obejrzyj PNG przed pierwszą turą.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/prepare.ps1
   ```

3. Uruchom po jednym poleceniu na terminal w tym samym worktree. Każde polecenie pracuje na pierwszym planie. Kiedy wszystkie pięć poleceń fazy `Priority` zakończy się sukcesem, powtórz je z `-Phase Remaining`.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/chain.ps1 -Chain A -Phase Priority
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/chain.ps1 -Chain B -Phase Priority
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/chain.ps1 -Chain C -Phase Priority
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/chain.ps1 -Chain D -Phase Priority
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/chain.ps1 -Chain E -Phase Priority
   ```

   Kolejność w turze wynika z historycznego `total_s` malejąco, przy remisie z `build_s`. Kafel trafiał do łańcucha z najmniejszą skumulowaną sumą `total_s`, potem `build_s`. Pomiar pochodzi z inwentarza fali 16 (przebiegi fal 13–14). Nie obejmuje importów, kolejek slotów ani nowego kroku KNAV.

   | Łańcuch | Priorytetowe | Pozostałe | `build_s` [s] | `total_s` [s] |
   | --- | ---: | ---: | ---: | ---: |
   | A | 3 | 5 | 13 479 | 15 840 |
   | B | 3 | 2 | 13 967 | 15 650 |
   | C | 4 | 4 | 13 516 | 15 828 |
   | D | 4 | 9 | 12 756 | 15 782 |
   | E | 4 | 9 | 12 224 | 15 841 |
   | Razem | 18 | 29 | 65 942 | 78 941 |

   Maksymalnie pięć procesów `build_world` tej fali może działać równocześnie, po jednym na łańcuch. Limit obejmuje też powtórkę pojedynczego kafla. Każdy przebieg korzysta z `wgpy.cmd` i slotu heavy. Po `build_world --context` następują daleki plan, eksport trasy, KNAV v2 z bieżącej trasy i fidelity. Importy Low i High są serializowane w obrębie projektu Unity. Ukończony kafel jest commitowany z automatycznymi ponowieniami zapisu. Znaczniki i plik `STOP` opisano niżej.

4. Po ukończeniu obu tur uruchom finał. Odtworzy linki tras, graf i katalog, zapisze audyty 54 kafli, uruchomi cztery bramki budżetowe i pełne `tests/gis` oraz wyrenderuje kadry „po”.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/final.ps1
   ```

   Obejrzyj 18 par PNG High 1920×1080 w `C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-18-s25\vqa\{before,after}\<kafel>\High-{clear,overcast}\`. Definicje wybranych kamer są obok, w `cameras.json`. Sprawdź pozycję, kierunek i FOV w obu fazach oraz porównaj raporty WN, szwów i przeszkód na trasie. Zapisz odbiór w STATUS. Tryb `-Neighbours none` utrzymuje te same warunki niezależnie od dostępności scen sąsiadów.

   | Kafel | Kamery | Odbiór |
   | --- | --- | --- |
   | `monki-e` | `route_s0146` | Pobocze przy ogrodzeniu, usunięcie klina trawnika |
   | `s8-01` | `roundabout_01_above` | Styk ścieżki z gruntem i pas dzielący |
   | `tykocin` | `czarniecki_pedestal_0320b`, `look_tykocin_plaza_se` | Tablice, kostka i latarnie Rynku |
   | `bialystok-industrial-c` | `stretch_04`, `g3a_rondo_bie_approach` | Zieleń przy drodze, berberys, nawierzchnia |
   | `dk65-07` | `drive_wood`, `owner02_seam_n_cab` | Pobocze i okolica szwu |
   | `dw671-tykocin-03` | `route_s2035` | Pobocze i daleki plan DW671 |

5. Po odbiorze finału zamknij Unity i uruchom pełny reimport na czystym snapshotcie Git. Importy z przygotowania i obu tur korzystają z prefabów TRAKT i naczepy w `game/Assets/_Generated`. Reimport wymaga obu prefabów z ich `.meta` do skopiowania pracownikom. Jeśli ich brakuje, sprawdź wynik ich automatycznego przygotowania w logach importu świata.

   ```powershell
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -WhatIf
   pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1
   ```

   Domyślnie skrypt wybiera największą liczbę kolejek od 1 do 5, która mieści się na dysku. `-WhatIf` wypisuje kafle i szacunki bez tworzenia checkoutów. Stały podział ustaw przez `-Lanes 2` w obu poleceniach. Budżet startowy obejmuje największy szacowany rozmiar robotnika razy liczba kolejek, staging wspólnej biblioteki i rezerwę 40 GiB. Szacunki dla robotnika i stagingu to `WORKING_VALUE`. Obie bramki startowe odejmują zajęte już bajty checkoutów zgodnych z rewizją i seedem planu, z limitem budżetu każdego robotnika. Gotowy staging z poprawnym podpisem wejścia i wyjścia ma zerowy koszt nowego zapisu.

6. Po potwierdzeniu `reimport.complete` uruchom procedurę #11 w tym samym worktree. Preflight wymaga scen streamingowych Low i High dla pełnego zestawu regionów.

   ```powershell
   pwsh -NoProfile -File artifacts/build11-s25/measure.ps1 -Worktree (Get-Location).Path -Steps Preflight,TruckBuild,Build,Measure,Summary
   ```

## Wznowienie

- Zachowaj `run/` i logi. Po przerwaniu ponów tę samą turę lub wybierz kafel przez `chain.ps1 -Tile <id>`. Znacznik `.world` pozwala wznowić od importu, a `.done` od commita. `STOP` obok skryptów zatrzymuje kolejne kafle.
- Po błędzie KNAV lub fidelity użyj `pwsh -NoProfile -File artifacts/regen-wave-18-s25/fidelity-resume.ps1 -Tile dk65-07 -Chain D`. Skrypt wymaga udanej budowy, dalekiego planu i eksportu trasy w ostatniej próbie, po czym odtwarza KNAV i fidelity oraz wraca do łańcucha.
- Gdy zmieniły się wejścia generatora, użyj `pwsh -NoProfile -File artifacts/regen-wave-18-s25/redo-one.ps1 -Tile dk65-07`, po czym powtórz finał. `autocommit.ps1` zapisuje ukończone kafle.
- Reimport przygotowuje bibliotekę propsów dla 54 kafli i odrębny sparse checkout `w18-<SHA8>-<litera>-<hash>` na kolejkę. Każdy ma własne Assets, `Library` od zera i wyniki swoich kafli. Junctiony udostępniają źródłowe `world`, `signs`, `Data/photos` i `art-source/world/megascans` do odczytu przez importer. Cache CC0, materiały i nakładki propsów i tekstur robotnika są prywatne. Worker bierze slot heavy na każdy import gotowych GLB i respektuje `PHONE_RUN`. Logi trafiają do `logs/reimport-<kafel>.log` i `reimport/<litera>/logs/` we wspólnych dowodach.
- Przy przerwaniu reimportu zachowaj checkouty i `run/reimport/<SHA>/`. Ponów komendę na tym samym HEAD z `-Lanes` ustawionym na liczbę kolejek z poprzedniego przebiegu. Inny podział tworzy inne checkouty. Znacznik kafla wiąże hash wejścia z wynikiem workera i logiem. Przed pierwszą publikacją skrypt waliduje cały zestaw i wymaga 40 GiB rezerwy oraz sumy bajtów pełnych kopii dla kafli o zmienionych wynikach i brakujących nadrzędnych `.meta`. Przed każdym zapisem sprawdza budżet pozostałych kopii. Zbędne pliki i katalogi trafiają do `run/reimport/<SHA>/quarantine/` na tym samym woluminie. Po walidacji 54 publikacji skrypt zapisuje `reimport.complete`, odpina junctiony i usuwa checkouty tego przebiegu. `-KeepWorkers` zachowuje checkouty po sukcesie.
