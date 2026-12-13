# B-031 · Płyta dotykowa przy przejściu Putry–Andersa

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Ogranicz B-031 do dojścia SSW. Sprawdź położenie chodnika i przejścia na dozwolonej referencji. Popraw generowanie styku płyty dotykowej z obniżonym krawężnikiem przy potwierdzonym braku. Zachowaj klasyfikację stref B-137.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/streetscape/pavements.py`
- `tests/gis/test_putry_tactile.py` (nowy)

## Odbiór

W rzucie i z kabiny pas dotykowy kończy dojście po stronie chodnika. Nie wchodzi na jezdnię ani w barierę. Zestaw przekrój, źródło i próbę kontrolną bez przejścia. Bez zmian osi, znaków i słupków.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-031. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-przejscie-putry-s25/WYNIKI.md.
