# g15-wersja-s25 · B-307 · Ochrona nowszej kariery

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — nie utracić postępu po otwarciu zapisu starszym buildem.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Core/Settings/UserJson.cs` (tylko odczyt).
Przyjmuj obsługiwane wersje jako dane. Sprawdź odmowę przed wywołaniem funkcji zapisu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/SaveVersionGate.cs`
- `game/Assets/_Project/Core/SaveVersionGate.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15SaveVersionGateTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15SaveVersionGateTests.cs.meta`

## Odbiór
Wczytaj nagłówki znanej, przyszłej i brakującej wersji. Tylko obsługiwana wersja dopuszcza zapis. Po próbie autozapisu porównaj bajty obu chronionych plików i powód odmowy.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-wersja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-wersja-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-307 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-wersja-s25/WYNIKI.md. Bez push i scalania.
