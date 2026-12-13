# B-136 · Jedna tablica E-2 na wlocie DW669

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Rozpisz kandydatów way 598865197 według kierunku, węzła decyzji i treści. Scal emisję na sztucznym podziale jednego dojazdu. Nie filtruj po samej odległości.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/streetscape/signs_route.py`
- `tests/gis/test_e2_wiadukt.py` (nowy)

## Odbiór

Dla podzielonego wlotu jedna E-2 Warszawa / Ełk. Dwa różne wloty zachowują własne tablice. Sprawdź szew oraz dw669-wiadukt z obu stron. Jeżeli wloty są odrębne, zachowaj oba i udowodnij to grafem.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-136. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-tablice-wiadukt-s25/WYNIKI.md.
