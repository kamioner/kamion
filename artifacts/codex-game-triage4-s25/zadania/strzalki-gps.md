# B-243 · Strzałki na pasach zgodne z GPS

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Dodaj porównanie kolejności P-8 i masek KRTG w kierunku jazdy. Przy rozbieżności popraw odczyt strony lub kolejność w wadliwym produkcie bez ponownego odwracania geometrii.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/roads/markings.py`
- `tools/worldgen/navgraph/build_route_graph.py`
- `tools/worldgen/navgraph/tests/test_route_graph.py`

## Odbiór

Asymetryczne skręty lewo, prosto, prawo na oneway=-1 z turn:lanes:backward oraz równoważny odcinek dodatni dają identyczne pary pas–maska. Zamiana skrajnych strzałek łamie test. Podaj pokrycie C i Dojlid osobno.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-243. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-strzalki-gps-s25/WYNIKI.md.
