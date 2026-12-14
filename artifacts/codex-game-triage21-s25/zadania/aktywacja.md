# g21-aktywacja-s25 · B-520 · ActivationQueue

Fala 21 · M (WORKING_VALUE). Cel gracza — Uniknąć przycięcia przy równoczesnej aktywacji sąsiadów.
Zależności — scalenie B-516. Start po scaleniu poprzedników przez lidera. Przeczytaj ADR 0235. D104 pozostawia obecny format kafli do decyzji po prototypie.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Poza listą zapisu tylko odczyt. Podłącz kolejkę do punktu aktywacji RoutePrefetch. Utrzymaj kolejność w obrębie priorytetu i pozostaw zamknięte portale do Ready.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/ActivationQueue.cs`
- `game/Assets/_Project/World/Runtime/Streaming/ActivationQueue.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21ActivationQueueTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21ActivationQueueTests.cs.meta`

## Odbiór
Unity. Podaj gotowe grupy o znanym koszcie pracy. Rozłóż je na klatki według limitu z danych, najpierw droga. Grupa większa niż limit idzie osobno i zgłasza przekroczenie. Porównaj szczyt pracy z kolejką bez limitu.
Zestaw koszt i kolejność grup w każdej klatce. Wykaż brak zagłodzenia detali przy skończonym wejściu. Odróżnij koszt syntetyczny od czasu klatki.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-aktywacja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-aktywacja-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-520 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-aktywacja-s25/WYNIKI.md. Bez push i scalania.
