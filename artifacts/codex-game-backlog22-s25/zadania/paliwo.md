# g15-paliwo-s25 · B-310 · Bilans tankowania

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — wiedzieć, ile paliwa faktycznie dolano na stacji.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Vehicle/Physics/VehicleModel.cs` (tylko odczyt).
Przyjmuj objętości w litrach. Stan zbiornika przekazuje wywołujący. Bez ingerencji w model silnika.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/RefuelVolume.cs`
- `game/Assets/_Project/Gameplay/RefuelVolume.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15RefuelVolumeTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15RefuelVolumeTests.cs.meta`

## Odbiór
Dla podanych pojemności, stanu i żądania zwróć dolaną objętość oraz stan końcowy. Przelew ogranicz do wolnego miejsca, pełny zbiornik daje zero. Ujemne żądanie nie zmienia stanu. Bez cennika.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-paliwo-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-paliwo-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-310 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-paliwo-s25/WYNIKI.md. Bez push i scalania.
