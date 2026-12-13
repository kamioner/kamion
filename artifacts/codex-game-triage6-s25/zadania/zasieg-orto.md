# B-196 · Właściwe podłoże po przesunięciu granicy regionu

zasieg-orto · S (WORKING_VALUE) · Generator · priorytet 13/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-196. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

W build_ortho rozszerz stamp_value o rzeczywisty bbox, układ odniesienia i wersję ustawień mozaiki. Zachowaj rozróżnienie trybu maski i manifestu. Stary znacznik wymusza odtworzenie w katalogu tymczasowym.

## Pliki do edycji

- `tools/worldgen/build_region.py`
- `tests/gis/test_ortho_cache_extent.py` (nowy)

## Odbiór

Dla jednego manifestu przesuń bbox o 1 m jak w raporcie codex-backlog-r9-s25. Sprawdź transformację i zasięg wyniku. Identyczne wejście korzysta z cache. Zmiana wersji lub trybu maski przelicza raster. Bez zapisu do wspólnych danych.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
