# g19-odnoga-s25 · B-417 · Powrót boczną drogą

Fala 19 · L (WORKING_VALUE). Cel gracza — Odbić w boczną drogę i wrócić na trasę przez wieś.
Zależności S23 — B-402–403. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Gameplay/NavStreamFollower.cs`. Poza listą zapisu tylko odczyt.
Dodaj osobny komponent współpracujący z NavStreamFollower na makiecie. Użyj BranchDemand i AxleResidency. Zestaw znaczniki czasu gotowości kolizji, odblokowania portalu i zejścia ostatniej osi. Przy anulowaniu zwolnij tylko zbędne żądania.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/BranchCrossing.cs`
- `game/Assets/_Project/Gameplay/BranchCrossing.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave19BranchCrossingTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19BranchCrossingTests.cs.meta`

## Odbiór
Zjedź z korytarza na boczny kafel bez celu GPS i wróć innym portalem. W obu kierunkach podłoże jest gotowe przed otwarciem przejazdu. Brak bocznej sceny zamyka tylko odnogę.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-odnoga-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-odnoga-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-417 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-odnoga-s25/WYNIKI.md. Bez push i scalania.
