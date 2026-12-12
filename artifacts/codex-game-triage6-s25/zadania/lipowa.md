# B-135 · Spójne wskazanie limitu po minięciu granicy zabudowy

lipowa · S (WORKING_VALUE) · Warunkowe · priorytet 3/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-135. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

Data/Plans/d67-etap2/PLAN.md i raport codex-maxspeed-etap-s25. Zestaw oba kierunki od węzła 12184867233 przez way 1316507807 z grafem i wskazaniem GPS. Uwzględnij trzy luki osi. Napraw utratę potwierdzonej informacji kierunkowej w edge_attrs, jeśli występuje. Nie zmieniaj limitu na podstawie samego sąsiedztwa.

## Pliki do edycji

- `tools/worldgen/roadgraph.py`
- `tests/gis/test_stage_maxspeed.py`
- `tools/worldgen/qa/lipowa_speed.py` (nowy)

## Odbiór

Tabela kilometr, kierunek, ID, źródło, wynik GPS przed i po. Test rozróżnia jawny limit, domyślny i brak danych oraz oba kierunki. Jeżeli sprzeczność jest w źródle, zachowaj wartości, dodaj wykrywający ją test i oznacz stan terenowy UNVERIFIED.

Najpierw odtwórz problem. Jeśli nie występuje, dostarcz test regresji i dowód bez zmiany zachowania gry.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
