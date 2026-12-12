# B-158 · Jednoznaczne cele przewozów

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Przy wczytywaniu katalogu odrzuć puste i powielone ID oraz nieznane strony wjazdu. Rozróżnij jawne W od błędu SideDir i podaj przyczynę z ID przed budową listy ofert.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/UI/Navigation/NavTrip.cs`
- `game/Assets/_Project/Tests/PlayMode/NavTripTests.cs`

## Odbiór

Na kopii cargo_trips.authored.json sprawdź duplikat, pusty klucz i błędną stronę. Żadna wadliwa oferta nie prowadzi na zachód ani nie przesłania poprawnej. Sprawdź cztery strony, listę i wybór poprawnego kursu. Nie aktywuj nowych tras.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-158. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-katalog-przewozow-s25/WYNIKI.md.
