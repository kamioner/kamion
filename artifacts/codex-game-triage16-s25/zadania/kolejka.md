# g16-kolejka-s25 · B-335 · Zjazd z pasa

Fala 16 · L (WORKING_VALUE). Cel gracza — Bezpiecznie ominąć kolejkę AI wjeżdżającą na parking.
Zależności S22 — B-309, B-334. Start po scaleniu poprzedników przez lidera.

W tej karcie najpierw uzupełnij B-309 (brak w 2dce606d8). Jeśli już scalono, użyj istniejącej implementacji bez jej zmian. W obu przypadkach dodaj do własnego zestawu testów próbę B-309. Dla syntetycznego parkingu na wylocie z Białegostoku porównaj długość, szerokość i zadany zapas. Odrzuć zatokę za krótką lub za wąską, przyjmij dokładne minimum. Bez symulacji innych aut.

## Zakres
Punkty odniesienia w game/Assets/_Project — + `Gameplay/Traffic/BayQueue.cs`, + `Gameplay/Traffic/FollowingController.cs`. Poza listą zapisu tylko odczyt.
Na scenie testowej zbierz żądania z B-334, odfiltruj niedopasowane zestawy przez TruckBayFit i rozstrzygnij remis według ID. Odwróć kolejność zgłoszeń i sprawdź tego samego zwycięzcę oraz ponowne użycie zatoki.

D103 zastępuje D101 dla B-334 i B-335. Ruch AI wyłącznie na scenach testowych, bez importu świata. Kolumna i ruszanie po zatorze w B-334, kolejka do zatoki w B-335. Zaparkowane auta i piesi poza zakresem.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/BayQueue.cs`
- `game/Assets/_Project/Gameplay/Traffic/BayQueue.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16BayQueueTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16BayQueueTests.cs.meta`
- `game/Assets/_Project/Gameplay/TruckBayFit.cs`
- `game/Assets/_Project/Gameplay/TruckBayFit.cs.meta`

## Odbiór
Przydziel ostatnią wolną zatokę dwóm agentom w tym samym kroku. Wjazd dostaje tylko jeden, drugi pozostaje na trasie. Po wyjeździe rezerwacja znika.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-kolejka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-kolejka-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-335 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-kolejka-s25/WYNIKI.md. Bez push i scalania.
