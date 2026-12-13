# B-164 · Równy szum opon przy zmianie kamery

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Rozdziel miks wspólnego klipu TyreScrub i dwóch różnych nagrań. Dla wspólnego źródła interpoluj wzmocnienie bez sumowania skorelowanych kopii. Zachowaj tłumienie kabiny, zmianę banku i Rephase.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/Audio/PerspectiveLoop.cs`
- `tools/audio/b164_perspective_ab.py`

## Odbiór

Nagraj PCM w obu kamerach i pośrodku przejścia przy tym samym obciążeniu. RMS wspólnego WAV pozostaje między końcami po uwzględnieniu gain. Para nagrań i brak klipu kabiny zachowują poprzednie poziomy. Odsłuchaj przełączenia pod kątem trzasku.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-164. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-szum-opon-s25/WYNIKI.md.
