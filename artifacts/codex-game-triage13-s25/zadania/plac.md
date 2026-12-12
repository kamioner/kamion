# g13-plac-s25 · B-068 · Stabilność powiązań placu

rezerwa regresyjna · M (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-068. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/EditMode/DrivingScenesFullTruckTests.cs`.
Na tymczasowym grafie obiektów placu porównaj powiązania siatek po dwóch identycznych przebiegach zapisu. Użyj mechanizmu z DrivingLabSceneBuilder bez nadpisywania sceny projektu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave13placTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave13placTests.cs.meta`

## Odbiór
Zgodność nazw przy przestawionych referencjach nie wystarcza do zaliczenia. Sprawdź lokalne ID i obiekty docelowe. Nie wywołuj build-lab.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-plac-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-plac-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-068. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-plac-s25/WYNIKI.md. Bez push i scalania.

