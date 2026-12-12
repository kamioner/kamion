# B-178 · Powrót zestawu po przesunięciach świata

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Zastąp wielokrotne dodawanie przesunięcia do punktów trasy i SafePoseBuffer obliczeniem względem stabilnej bazy. Odnów bazę po wymianie trasy i wpisaniu nowej pozy.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/Input/PathFollowerDriverInput.cs`
- `game/Assets/_Project/World/Runtime/WorldExitMonitor.cs`
- `tools/spawn-runner/Tests/FloatingOriginLoopTests.cs`

## Odbiór

Powtórz 10 000 pętli z testu dla obu typów kotwic. Podaj maksymalny błąd względem kafla przed i po. Dla ułamkowych usuń narastanie błędu, dla całkowitych bez regresji. W PlayMode odtwórz powrót z naczepą i sprawdź kierunek.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-178. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-powrot-zestawu-s25/WYNIKI.md.
