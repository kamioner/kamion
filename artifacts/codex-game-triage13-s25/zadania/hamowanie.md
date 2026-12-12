# g13-hamowanie-s25 · B-074 · Pomiar drogi przy przekroczeniu progu

rezerwa regresyjna · M (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-074. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/PlayMode/VehicleLabTests.cs`.
Sprawdź metodę pomiaru drogi dla scenariuszy PV z docs/PHYSICS_VALIDATION.md na śladzie liniowego spadku prędkości. Przesuń fazę próbkowania względem progu rozpoczęcia.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave13hamowanieTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave13hamowanieTests.cs.meta`

## Odbiór
Odległość porównaj z całką analityczną w granicach błędu kroku. Ślad bez zatrzymania nie może zaliczyć próby. Bez strojenia fizyki.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-hamowanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-hamowanie-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-074. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-hamowanie-s25/WYNIKI.md. Bez push i scalania.

