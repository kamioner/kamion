# B-234 · Drzewa za drogą serwisową przy DK8

serwisowka · S (WORKING_VALUE) · Warunkowe · priorytet 9/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-234. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

docs/reports/visual/world-c/v34/README.md. Przygotuj powtarzalny przekrój z planu przez jezdnię główną, ekran, serwisówkę i linię drzew. Porównaj z photo_tysiaclecia_vs_dk8.jpg po ustaleniu strony obserwacji. Zapisz ewentualną korektę jako proponowany authored_override w raporcie dla lidera.

## Pliki do edycji

- `tools/worldgen/qa/dk8_service_section.py` (nowy)
- `tests/gis/test_dk8_service_section.py` (nowy)

## Odbiór

Test rozróżnia odwróconą oś od rzeczywiście zamienionej kolejności obiektów. Nakładka z ID i odległościami oraz zgodny kadr High. Brak lokalizacji oznacz UNVERIFIED. Bez przesuwania obiektów na podstawie perspektywy zdjęcia.

Najpierw odtwórz problem. Jeśli nie występuje, dostarcz test regresji i dowód bez zmiany zachowania gry.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
