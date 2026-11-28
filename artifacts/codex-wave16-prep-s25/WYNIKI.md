# Przygotowanie fali 16 (sesja 25)

Gałąź i worktree `codex-wave16-prep-s25`. Skrypty są gotowe do przeglądu i integracji przez lidera.

| Zakres | Fala 15 | Fala 16 |
| --- | ---: | ---: |
| Kafle przebudowy | 27 | 27 |
| Audyty szwów i WN w finale | 54 | 54 |
| Audyt przeszkód w finale | 27 | 54 |
| Migracja źródeł w prepare | 54 | 0 |

Kolejki mają 0 wspólnych kafli. Suma obejmuje 54 unikalne kafle i zgadza się z inwentarzem `codex-floating-plant-s25/REBUILD.csv`. Liczba 27 dla fali 15 pochodzi z jej bieżącego CSV w worktree i katalogu dowodów.

| Łańcuch | Kafle | Budowa [s] | Wszystkie etapy Python [s] |
| --- | ---: | ---: | ---: |
| A | 5 | 2 933 | 3 880 |
| B | 5 | 3 018 | 3 663 |
| C | 6 | 2 856 | 3 744 |
| D | 6 | 3 183 | 3 915 |
| E | 5 | 2 820 | 3 688 |
| Razem | 27 | 14 810 | 18 890 |

Czasy pochodzą z udanych etapów w `regen-wave-14-s24/logs/tile-<id>.log`. Przydział wg sumy etapów Python daje rozpiętość 252 s. Uwzględniono spóźniony względem tabeli fali 14 pomiar `dw671-tykocin-05` (172 s budowy i 222 s łącznie).

## Pliki

- `artifacts/regen-wave-16-s25/queue.csv`, `queue-full.csv` i `README.md` zawierają zakres, inwentarz oraz instrukcję do buildu #11.
- `prepare.ps1`, `vqa.ps1` i `final.ps1` planują audyty dla całej mapy, pełny GIS oraz porównanie pięciu kafli High PC w clear i overcast.
- `chain.ps1`, `common.ps1`, `commit.ps1`, `autocommit.ps1`, `redo-one.ps1`, `fidelity-resume.ps1` i `shim/{uv.cmd,uv-shim.ps1}` obsługują przebieg i wznowienie z poprawkami s25, w tym `wgpy.cmd`, `$unityWork`, `--art` w worktree i sześć prób Git co 10 s.
- `artifacts/regen-wave-16-s25/dry-run.log`, ten raport i `STATUS.md` zapisują weryfikację i przekazanie.

## Weryfikacja i przekazanie

- `chain.ps1 -Tile dk65-07 -WhatIf` zakończył się kodem 0, wybrał łańcuch D i podał zmierzone 398/498 s. Katalog `run/` nie powstał.
- Parser PowerShell przeszedł dla 10 skryptów. Sprawdzono sześć identyfikatorów kamer w danych bazowych pięciu kafli.
- Cztery zestawy budżetowe uruchomione przez `wgpy.cmd` na bieżących danych dały **62 passed w 66,73 s** (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`).
- Dowody są w `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-wave16-prep-s25\` (`WYNIKI.md`, `dry-run.log`, `gis-budgets.log`).
- Unity, generator kafli, audyty końcowe, pełny GIS, build #11 i wykonanie oraz ocena PNG pozostają do przebiegu fali. Czasy i wyniki świata po fali 16 mają status `UNVERIFIED`.
- Lider może zacząć od `git log --oneline --reverse 3045c6565^..codex-wave16-prep-s25`. Po zakończeniu i scaleniu fali 15 oraz integracji skryptów fali 16 utworzy worktree z aktualnego `main` i przejdzie przez `prepare.ps1` → A–E → `final.ps1` → build #11 zgodnie z README.
