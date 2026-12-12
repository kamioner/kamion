# B-207 · Ciągłość torów przy dojeździe do mostu

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Wyznacz w jednym układzie oś OSM 1529391757 na 07→08 oraz koniec podejścia 08→09. Przy potwierdzonej przerwie popraw docięcie podejścia po stronie 08. Sylweta i osprzęt 09 należą do B-153.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/streetscape/rail_approach.py`
- `tests/gis/test_rail_approach_0268.py`

## Odbiór

Podaj way, kierunek, odchylenie boczne, wysokość i odległość końców przed i po. Widok wzdłuż toru bez przerwy ani podwójnego odcinka. Odwrócenie osi wejściowej zachowuje styk.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-207. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-tory-osowiec-s25/WYNIKI.md.
