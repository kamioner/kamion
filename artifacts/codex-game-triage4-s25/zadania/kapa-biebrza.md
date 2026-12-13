# B-153 · Zachodni najazd DK65 nad Biebrzą

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Zmierz szczelinę pod lewą kapą na zachodzie. Dopasuj styk z bryłą najazdu w lokalnym przekroju. Odtwórz potwierdzony osprzęt przy przyczółkach przez istniejące parametry obiektu 09. Oś szwu pozostaw B-207.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/streetscape/beam_bridge.py`
- `Data/Regions/dk65-grajewo-09/overrides.yaml`
- `tests/gis/test_biebrza_cap.py` (nowy)

## Odbiór

Pokaż profil wysokości i ukośny widok spod kapy bez prześwitu i migotania powierzchni. Zachowaj grodzice, słupki i przejazd. Policz elementy osprzętu i wskaż ich źródło. Regresja DW678 bez zmian.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-153. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-kapa-biebrza-s25/WYNIKI.md.
