# g21-maczka-s25 · B-516 · RoutePrefetch

Fala 21 · L (WORKING_VALUE). Cel gracza — Wczytać odcinek Maczka wcześniej po ustaleniu trasy.
Zależności — B-501–504 i B-415. Start po scaleniu poprzedników przez lidera. Przeczytaj ADR 0235. D104 pozostawia obecny format kafli do decyzji po prototypie.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Poza listą zapisu tylko odczyt. Połącz PrefetchWindow, RouteHorizon, LoadCommitments i TileRetryGate. Udostępnij osobne punkty rozszerzenia dla promocji operacji i dawkowania aktywacji. Zachowaj domyślne zachowanie bez rozszerzeń.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/RoutePrefetch.cs`
- `game/Assets/_Project/World/Runtime/Streaming/RoutePrefetch.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21RoutePrefetchTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21RoutePrefetchTests.cs.meta`
- `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`

## Odbiór
Unity. Na grafie S8 i DW671 do tego samego celu porównaj tryb odległościowy i prefetch. Przy wolnej próbie P1 z dostępnym budżetem żądanie wybranej sceny pada wcześniej, zapas rośnie. Druga odnoga nie startuje spekulacyjnie. Bez Ready zapora pozostaje zamknięta.
Porównaj znaczniki żądania i Ready względem dojazdu dla obu śladów P1 z S24. Zapisz ID odnogi, rezerwacje i stan zapory. Odtworzenie śladu nie jest pomiarem dysku.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-maczka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-maczka-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-516 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-maczka-s25/WYNIKI.md. Bez push i scalania.
