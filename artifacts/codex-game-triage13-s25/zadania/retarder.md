# g13-retarder-s25 · B-096 · Wybrzmienie retardera

rezerwa regresyjna · M (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-096. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/PlayMode/AudioLayersTests.cs`.
Na syntetycznym wejściu warstwy audio odtwórz narastanie, odpuszczenie i ponowne włączenie retardera przy stałych obrotach. Podaj przebieg napełnienia i mocy do RetarderToneGain i RetarderFlowGain w LayerMath.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave13retarderTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave13retarderTests.cs.meta`

## Odbiór
Po odpuszczeniu składowa wraca do poziomu spoczynkowego dla zerowego napełnienia i mocy. Drugie włączenie odtwarza początkowe wzmocnienia. Porównaj z przebiegiem bez retardera.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-retarder-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-retarder-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-096. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-retarder-s25/WYNIKI.md. Bez push i scalania.

