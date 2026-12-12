# B-242 · Pas wspólny bez fikcyjnego pasa na wprost

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Wykorzystaj przypadek way 42 z artifacts/codex-b242-s25. Oddziel lanes:both_ways od liczby pasów kierunkowych, zachowaj fizyczną szerokość i wpisy skrętów. Nie przypisuj wspólnego skrętu arbitralnie.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/roads/network.py`
- `tests/gis/test_shared_lane_network.py` (nowy)

## Odbiór

Na przekroju 1+1+1 oba kierunki mają po jednym własnym pasie i wejście dla własnej P-8. Sprawdź brak tagu i sprzeczne sumy. W PBF 261108 audyt nie znalazł przykładów w C ani Dojlidach, więc pokaż też realny way spoza nich lub oznacz brak danych.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-242. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-pas-wspolny-s25/WYNIKI.md.
