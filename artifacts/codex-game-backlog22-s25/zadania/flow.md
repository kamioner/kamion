# g15-flow-s25 · B-301 · Kolejność czynności

Fala 15 · M (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — przejść od przyjęcia przez sprzęgnięcie i dojazd do rozładunku bez pominięcia etapu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Gameplay/DeliveryLedger.cs` (tylko odczyt).
Rozdziel GUID przyjęcia od ID definicji. Przyjmuj zdarzenia jako dane bez zapisu salda.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DeliveryFlow.cs`
- `game/Assets/_Project/Gameplay/DeliveryFlow.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryFlowTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15DeliveryFlowTests.cs.meta`

## Odbiór
Odtwórz sekwencję przyjęcie, sprzęg, rampa, potwierdzenie. Przed sprzęgiem rampa niczego nie odblokowuje. Odpięcie przed rozładunkiem cofa do sprzęgania. Powtórzenie zdarzenia nie przesuwa dalej.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-flow-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-flow-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-301 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-flow-s25/WYNIKI.md. Bez push i scalania.
