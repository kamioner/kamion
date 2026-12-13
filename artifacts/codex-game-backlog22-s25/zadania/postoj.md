# g15-postoj-s25 · B-304 · Bezpieczny rozładunek

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — uniknąć oddania towaru przy przejeździe przez stanowisko.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Vehicle/Physics/VehicleModel.cs` (tylko odczyt).
Zwracaj kod powodu dla UI. Nie wywołuj ConfirmUnload.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/UnloadGate.cs`
- `game/Assets/_Project/Gameplay/UnloadGate.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15UnloadGateTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15UnloadGateTests.cs.meta`

## Odbiór
Podaj zgodność rampy, obrys, postój i hamulec postojowy jako niezależne sygnały. Zmień każdy z prawdziwego na fałszywy osobno. Każda próba blokuje potwierdzenie i zwraca właściwy powód.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-postoj-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-postoj-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-304 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-postoj-s25/WYNIKI.md. Bez push i scalania.
