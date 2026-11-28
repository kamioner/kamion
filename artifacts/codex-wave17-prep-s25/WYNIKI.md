# Wyniki codex-wave17-prep-s25

Gałąź `codex-wave17-prep-s25`. Przygotowano skrypty oraz instrukcję integracji fali 17 i buildu #11.

| Zakres | Wynik |
| --- | --- |
| Przebudowa, audyt, reimport | 1 kafel C, 54 kafle w audycie, 54 kafle w reimporcie. Podział 11/11/11/11/10. |
| Biblioteka wspólna przed | 175/348 wymaganych prototypów ulicznych, w tym `lamp_heritage_4m`. 60 pozostałych ID obsługują inne biblioteki. |
| Biblioteka wspólna po | Przebieg sprawdza 348/348 lub komplet ustalony z aktualnych danych. Wynik pełnej regeneracji UNVERIFIED. Test przeniesienia `board_E-1_18311` zachował bajty osadzonego PNG i prototyp latarni. |
| Dane bazowe | 54 kafle, 3 456 chunków, 46 623 instancje przedłużonych podstaw w 14 kaflach. W migawce z trwającej fali 16 liczba instancji odbiegała od manifestu w 21 chunkach. Po finale fali 16 trzeba ponownie sprawdzić spójność. |
| Testy | 62/62 budżetowe, 13 plików PowerShell bez błędów składni, 4 przebiegi `-WhatIf` bez zapisów stanu. |

Zmieniono wyłącznie `artifacts/regen-wave-17-s25/`, `artifacts/codex-wave17-prep-s25/WYNIKI.md` i `STATUS.md`. Do dowodów dołączono `dry-run.log`, `props-inventory.log`, `glb-roundtrip.log` oraz `pytest-budgets.log` w katalogu zadania pod głównym `artifacts`.

Do wykonania po integracji pozostają pełna regeneracja biblioteki, przebudowa C, pełny GIS, audyty, oględziny PNG, importy Unity i build #11. Wynik pokrycia, wygląd Ultra i zawartość scen są UNVERIFIED.

Następny krok lidera po finale fali 16 i scaleniu zmian to `pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1 -WhatIf` w docelowym worktree, zgodnie z README.
