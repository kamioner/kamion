# g13-hud-s25 · B-098 · Koszt odświeżenia diagnostyki

rezerwa regresyjna · M (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-098. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/PlayMode/DrivingLabSceneTests.cs`.
Dodaj pomiar alokacji podczas kolejnych zmian wartości telemetrii z włączonym panelem i po jego ukryciu. Odizoluj aktualizację etykiet od kosztu klatki i rozgrzej bufory.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave13hudTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave13hudTests.cs.meta`

## Odbiór
Porównaj stałe i zmienne wartości. Kontrola z celową alokacją musi wykazać różnicę. Podaj bajty i liczbę odświeżeń, bez deklarowania wyniku playera.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-hud-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-hud-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-098. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-hud-s25/WYNIKI.md. Bez push i scalania.

