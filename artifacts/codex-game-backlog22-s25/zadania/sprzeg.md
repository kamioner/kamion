# g15-sprzeg-s25 · B-302 · Właściwa naczepa

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — rozpoznać, czy podpięto naczepę przypisaną do kursu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Vehicle/Physics/Components/FifthWheel.cs` (tylko odczyt).
Przekazuj stan siodła jako wejście, bez tworzenia drugiego modelu sprzęgu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/TrailerMatch.cs`
- `game/Assets/_Project/Gameplay/TrailerMatch.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15TrailerMatchTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15TrailerMatchTests.cs.meta`

## Odbiór
Podaj wymagane ID i obserwowane ID oraz Coupled. Tylko zgodna para przy zamkniętym siodle daje gotowość. Zmiana ID podczas postoju i brak ID ją odbierają.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-sprzeg-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-sprzeg-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-302 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-sprzeg-s25/WYNIKI.md. Bez push i scalania.
