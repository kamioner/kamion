# B-134 · Ciągły pomost DK19 na granicy eksportu

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

W build_bridge_supports rozróżnij cięcie ciągłego przęsła od rzeczywistego końca mostu na podstawie topologii. Zachowaj podpory końcowe i ciągłość przekroju.

## Wyłączny zakres zapisu w projekcie

- `tools/worldgen/roads/meshing.py`
- `tests/gis/test_bridge_cut_supports.py` (nowy)

## Odbiór

Porównaj jeden pomost i jego dwa fragmenty. Brak przyczółka wewnętrznego, zgodna wysokość i szerokość styku oraz zachowane oba końce. Skontroluj DK19 02→03 way 269075493 i narożnik S8 etapu 8.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-134. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-podpory-na-szwie-s25/WYNIKI.md.
