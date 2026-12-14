# g16-kolumna-s25 · B-334 · Kolumna AI

Fala 16 · L (WORKING_VALUE). Cel gracza — Jechać obok ruchu, który płynnie rusza po zatorze.
Zależności S22 — —. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — + `Gameplay/Traffic/FollowingController.cs`, `Gameplay/DrivingLabLayout.cs`. Poza listą zapisu tylko odczyt.
Zbuduj prostą w pamięci na podstawie DrivingLabLayout. W stałym kroku steruj odstępem i hamowaniem według obrysów. Zapisz minimalny odstęp oraz kolejność zatrzymań i ruszeń. Udostępnij stabilne ID, pozycję i zamiar zjazdu dla B-335.

D103 zastępuje D101 dla B-334 i B-335. Ruch AI wyłącznie na scenach testowych, bez importu świata. Kolumna i ruszanie po zatorze w B-334, kolejka do zatoki w B-335. Zaparkowane auta i piesi poza zakresem.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/FollowingController.cs`
- `game/Assets/_Project/Gameplay/Traffic/FollowingController.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16FollowingControllerTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16FollowingControllerTests.cs.meta`
- `game/Assets/_Project/Gameplay/Traffic.meta`

## Odbiór
Na prostej ustaw kolumnę agentów bez gracza. Zatrzymaj prowadzącego, potem rusz. Kolejność pozostaje stała, obrysy nie zachodzą na siebie, ostatni agent wznawia jazdę.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-kolumna-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-kolumna-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-334 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-kolumna-s25/WYNIKI.md. Bez push i scalania.
