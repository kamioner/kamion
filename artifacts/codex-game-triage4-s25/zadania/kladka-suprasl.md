# B-152 · Zakończenie kładki w Supraślu

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Domknij końcówkę wschodniej balustrady i połącz przyczółek ze skarpą stożkiem w generatorze. Parametry obiektu zapisz w jawnym nadpisaniu. Zachowaj istniejące linie i profil jezdni.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/streetscape/truss_bridge.py`
- `Data/Regions/dw676-suprasl-08/overrides.yaml`
- `tests/gis/test_truss_bridge_0320.py`

## Odbiór

Przekrój i widoki boczne DW676 pokazują ciągłe dojście bez ostrego występu i pionowej odsłoniętej ściany ziemi. Sprawdź skrajnię kładki, kolizje i niezmienność pozostałych przęseł bez nadpisania.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-152. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-kladka-suprasl-s25/WYNIKI.md.
