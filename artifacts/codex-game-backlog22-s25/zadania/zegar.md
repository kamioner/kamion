# g15-zegar-s25 · B-312 · Zegar kursu

Fala 15 · S (WORKING_VALUE). Bez zależności od innych kart i bez decyzji właściciela. Cel gracza — zachować porę dnia po pauzie i przejeździe przez północ.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Input/CabInstrumentModels.cs` (tylko odczyt).
Rozszerz wykorzystanie GameClock w osobnej klasie. Odróżnij korektę kotwicy od upływu doby.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Input/TripClock.cs`
- `game/Assets/_Project/Input/TripClock.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave15TripClockTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave15TripClockTests.cs.meta`

## Odbiór
Oprzyj licznik dni na GameClock. Podaj czas startu i upływ symulacji. Przejdź z 23.59 do 00.01 i sprawdź zmianę dnia. Pauza nie dodaje minut. Po serializacji ułamka minuty kontynuacja daje ten sam wynik co ciągły przebieg.

Użyj izolowanej próby EditMode. Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-zegar-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g15-zegar-s25`. Dołącz XML i przypadki graniczne.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-312 w docs/owner/BACKLOG-S22.md (jeśli brakuje, pobierz treść od lidera). Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g15-zegar-s25/WYNIKI.md. Bez push i scalania.
