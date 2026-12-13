# B-092 · Barwa nieba naprzeciw niskiego słońca

M (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Porównaj barwę kopuły bez szyby i przez szybę przy stałej ekspozycji. Zlokalizuj źródło dominanty khaki po stronie przeciwnej do słońca. Skoryguj tylko potwierdzony błąd mieszania barw kopuły.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/Rendering/Runtime/Sky/SkyModel.cs`
- `game/Assets/_Project/Rendering/Shaders/Sky.shader`
- `game/Assets/_Project/Tests/EditMode/SkyModelTests.cs`

## Odbiór

Zestaw próbki RGB horyzontu z profilem referencyjnym przy przeciwnych azymutach. Odchylenie w problematycznej strefie maleje bez skoku na granicy zmierzchu. Sprawdź południe i pełne zachmurzenie. Bez zmiany presetów widzialności.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-092. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-niebo-pod-slonce-s25/WYNIKI.md.
