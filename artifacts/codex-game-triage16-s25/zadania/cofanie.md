# g16-cofanie-s25 · B-327 · Ćwiczenie cofania

Fala 16 · M (WORKING_VALUE). Cel gracza — Po manewrze sprawdzić, gdzie naczepa ścięła łuk.
Zależności S22 — B-303. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DrivingLabLayout.cs`, `Vehicle/Physics/TrailerModel.cs`. Poza listą zapisu tylko odczyt.
Próbkuj narożnik z geometrii TrailerModel w układzie placu. Zaznacz pierwsze przecięcie odcinka śladu z linią, także między próbkami. Po zatrzymaniu pokaż stronę i miejsce. Wyczyść ślad przy ponowieniu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ReverseTrace.cs`
- `game/Assets/_Project/Gameplay/ReverseTrace.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16ReverseTraceTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16ReverseTraceTests.cs.meta`

## Odbiór
Zapamiętaj ślad wewnętrznego tylnego narożnika i pokaż pierwsze przekroczenie linii po zatrzymaniu. Dla lustrzanej próby strona zmienia się, dla czystego przejazdu brak naruszeń.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-cofanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-cofanie-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-327 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-cofanie-s25/WYNIKI.md. Bez push i scalania.
