# g15-plac-s25 · B-313 · Ostatni odcinek do rampy

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — rozróżnić dotarcie pod bramę od zakończenia dostawy.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/UI/Navigation/NavTrip.cs` (tylko odczyt).
Zwracaj kod wskazówki i ID stanowiska. Dane z NavTrip przekaże później adapter. Core nie może zależeć od UI.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/YardGuidance.cs`
- `game/Assets/_Project/Core/YardGuidance.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15YardGuidanceTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15YardGuidanceTests.cs.meta`

## Odbiór
Dla pozycji poza placem, za bramą i pod rampą zwróć kolejno cel drogowy, identyfikator stanowiska i instrukcję postoju. Wyjazd bez dostawy przywraca cel drogowy. Żaden stan nie ogłasza wypłaty.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-plac-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-plac-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-313 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-plac-s25/WYNIKI.md. Bez push i scalania.
