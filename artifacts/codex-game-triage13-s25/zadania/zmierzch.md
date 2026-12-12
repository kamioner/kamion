# g13-zmierzch-s25 · B-086 · Ciągłość barwy przy horyzoncie

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-086. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/EditMode/SkyModelTests.cs`.
Próbkuj model nieba po obu stronach granic korekty zmierzchu dla stałego kierunku obserwacji. Porównaj zmiany kanałów liniowych przy malejącym kroku.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave13zmierzchTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave13zmierzchTests.cs.meta`

## Odbiór
Różnice przy granicy maleją do tolerancji numerycznej. Kontrolny skok barwy zostaje wykryty. Zapisz najgorszy kierunek i różnicę.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-zmierzch-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-zmierzch-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-086. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-zmierzch-s25/WYNIKI.md. Bez push i scalania.

