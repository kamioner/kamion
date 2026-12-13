# B-042 · Właściwa wiata przy przystanku z rozpoznanym typem

typ-wiaty · M (WORKING_VALUE) · Świat · priorytet 6/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-042. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

ADR 0162. shelter_variant wybiera model według pozycji. Dodaj w bus_stop_rules możliwość przypisania istniejącego wariantu po ID węzła. Wprowadź authored_overrides wyłącznie dla typów potwierdzonych na lokalnych kadrach P11. Nie zgaduj rocznika ani modelu.

## Pliki do edycji

- `tools/worldgen/streetscape/furniture.py`
- `Data/Regions/bialystok-dojlidy/overrides.yaml`
- `tests/gis/test_shelter_variant_override.py` (nowy)

## Odbiór

Test obejmuje znany typ, brak wpisu, nieznany model i shelter=no. Węzeł 3000011324 zachowuje samo D-15. Poza wskazanymi ID wybór jest identyczny. Zestaw potwierdzone ID z kadrami, przy braku dowodu zostaw mechanizm przetestowany na danych syntetycznych.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
