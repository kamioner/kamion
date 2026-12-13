# B-030 · Płynny wjazd i wyjazd z zatoki Andersa

koncowki-zatoki · M (WORKING_VALUE) · Droga · priorytet 5/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-030. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

ADR 0093 i 0100. Nałóż obrysy paved_apron oraz profil andersa-nw-xsec-bay-s1040-1080 na lokalne ORTO. Skoryguj tylko potwierdzone odchylenia obu końców przez authored_overrides z ID i źródłem. Bez przebudowy kafla, nosa Putry i separatora.

## Pliki do edycji

- `Data/Regions/bialystok-industrial-c/overrides.yaml`
- `tests/gis/test_andersa_bay_ends.py` (nowy)

## Odbiór

Dwa przekroje końcowe i kontrola środka. Pokaż błąd obrysu w metrach przed i po oraz ciągłość wysokości i kolizji. Test wyklucza szczeliny, podwójne pokrycie i zmianę poza zatoką. Sprawdź z kabiny w obu kierunkach.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
