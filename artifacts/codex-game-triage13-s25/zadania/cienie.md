# g13-cienie-s25 · B-088 · Powrót cieni po zmianie jakości

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-088. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/EditMode/ThinShadowCasterTests.cs`.
Utwórz w pamięci cienki wysięgnik i zwykły obiekt. Zastosuj politykę cieni kolejno dla High, Low i High bez zapisu ustawień.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave13cienieTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave13cienieTests.cs.meta`

## Odbiór
Stan końcowy obu obiektów odpowiada świeżemu High. Ponowienie Low nie kumuluje modyfikacji. Sprawdź również kolejność odwrotną.

Użyj izolowanej próby bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g13-cienie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g13-cienie-s25`. Dołącz XML.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-088. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-cienie-s25/WYNIKI.md. Bez push i scalania.

