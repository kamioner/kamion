# g13-siatka-s25 · B-082 · Pokrycie siatki przy zmianie skali

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-082. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/EditMode/FenceMeshCoverageTests.cs`.
Dodaj próbę dla syntetycznej maski ogrodzenia przy przesuwaniu wzoru o ułamek okresu. Sprawdź kolejne poziomy mip z użyciem polityki Fade.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave13siatkaTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave13siatkaTests.cs.meta`

## Odbiór
Pełny okres przesunięcia odtwarza pokrycie. Raportuj minimum dla każdej skali. Pusta maska kontrolna musi zostać wykryta.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-siatka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-siatka-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-082. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-siatka-s25/WYNIKI.md. Bez push i scalania.

