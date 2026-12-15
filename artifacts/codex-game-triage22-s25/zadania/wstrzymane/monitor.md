# g22-monitor-s25 · B-542 · MonitorTransition

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Odczytać trasę po przeniesieniu gry na drugi monitor.
Zależności S24 — UI-01–02, 08–10. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Potwierdź odpowiedniki UI i odbierz GPS z M08. Sprawdź trafienie na krawędzi mapy po powrocie.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `UI/Layout/UiViewport.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D105. Model widoku oddziel od widoku. Użyj tokenów obu skórek, domyślnej Dyspozytorni i alternatywnej List przewozowy. Bez zmian rejestru.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Layout/MonitorTransition.cs`
- `game/Assets/_Project/UI/Layout/MonitorTransition.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22MonitorTransitionTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22MonitorTransitionTests.cs.meta`

## Odbiór
Unity. Podczas otwartego GPS przełącz 16:9 na 32:9 z inną skalą i wróć. Po zmianie DPI przelicz hit-test i strefę HUD w tej samej klatce. Sprawdź klik ikony oraz brak drugiej aktywacji.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-monitor-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-monitor-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-542 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-monitor-s25/WYNIKI.md. Bez push i scalania.
