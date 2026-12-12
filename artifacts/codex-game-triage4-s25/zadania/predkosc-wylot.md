# B-080 · Wskazanie prędkości na wzniesieniu wylotu

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Przejedź odcinek ADR 0082 w zaimportowanym WorldC. Zsynchronizuj odczyt HUD, prędkość fizyczną i stan limitera. Jeżeli rozjazd wynika z prezentacji, popraw próbkowanie lub przeliczenie w HUD. Zachowaj nastawy 90/94 km/h.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/UI/Driving/DrivingHud.cs`
- `game/Assets/_Project/Vehicle/Runtime/VehicleTelemetryRecorder.cs`
- `game/Assets/_Project/Tests/PlayMode/WorldEdgeRecoveryTests.cs`

## Odbiór

Porównaj klatkę i CSV na podjeździe, zjeździe oraz po powrocie z krawędzi. Wskazanie zgadza się z zaokrągleniem tej samej próbki. Rzeczywiste rozpędzanie na spadku pozostaje widoczne. Przy braku reprodukcji dołącz ślad bez zmiany fizyki.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-080. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-predkosc-wylot-s25/WYNIKI.md.
