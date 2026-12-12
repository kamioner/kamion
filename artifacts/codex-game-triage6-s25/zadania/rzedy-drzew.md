# B-028 · Młode drzewa i odstęp od jezdni

rzedy-drzew · M (WORKING_VALUE) · Warunkowe · priorytet 7/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-028. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

Raport codex-b028-trees-s25 i ADR 0352. Na Andersa i Maczka odróżnij rzędy OT_OIPR_L od nasadzeń punktowych i odcinków przejętych przez tree_rows. Popraw potwierdzone przypadki, gdy losowe przesunięcie wprowadza pień na jezdnię lub przywraca dojrzałe drzewo w strefie młodych nasadzeń. Zachowaj D68.

## Pliki do edycji

- `tools/worldgen/streetscape/vegetation.py`
- `tests/gis/test_bdot_row_clearance.py` (nowy)

## Odbiór

Test na granicy strefy i zakręcie. Pokaż ID, minimalny odstęp od krawędzi, udział klonu w parze z lipą i wiek przed oraz po. Powtórzenie z tym samym ziarnem daje identyczne pozycje. Nie wymuszaj proporcji R5 na wszystkich drogach.

Najpierw odtwórz problem. Jeśli nie występuje, dostarcz test regresji i dowód bez zmiany zachowania gry.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
