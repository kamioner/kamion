# g15-zatoka-s25 · B-309 · Miejsce na odpoczynek

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — wybrać pustą zatokę, która mieści cały zestaw.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Gameplay/DrivingLabLayout.cs` (tylko odczyt).
Oddziel ocenę wymiarów miejsca od manewru i zajętości. Obowiązuje D101.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/TruckBayFit.cs`
- `game/Assets/_Project/Gameplay/TruckBayFit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15TruckBayFitTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15TruckBayFitTests.cs.meta`

## Odbiór
Dla syntetycznego parkingu na wylocie z Białegostoku porównaj długość, szerokość i zadany zapas. Odrzuć zatokę za krótką lub za wąską, przyjmij dokładne minimum. Bez symulacji innych aut.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-zatoka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-zatoka-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-309 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-zatoka-s25/WYNIKI.md. Bez push i scalania.
