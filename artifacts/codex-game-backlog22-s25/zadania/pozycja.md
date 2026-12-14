# g15-pozycja-s25 · B-306 · Punkt wznowienia

Fala 15 · M (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — zachować miejsce zestawu mimo przesunięcia początku świata.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Core/FloatingOrigin.cs` (tylko odczyt).
Ogranicz się do danych i przeliczenia układu odniesienia. Bez Transform i zapisu do profilu użytkownika.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/DriveCheckpoint.cs`
- `game/Assets/_Project/Core/DriveCheckpoint.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15DriveCheckpointTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15DriveCheckpointTests.cs.meta`

## Odbiór
Zapisz wersję, region, drogę, pas, globalne pozycje double i kierunki obu członów oraz ID kursu. Po przejściu przez JSON odtwórz przy innym początku. Porównaj globalne dane i względny kąt. Odrzuć brak regionu i NaN i nieskończoności.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-pozycja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-pozycja-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-306 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-pozycja-s25/WYNIKI.md. Bez push i scalania.
