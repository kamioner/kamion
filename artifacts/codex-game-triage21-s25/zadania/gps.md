# g21-gps-s25 · B-545 · RouteWorkQueue

Fala 21 · L (WORKING_VALUE). Cel gracza — Uniknąć pauzy GPS podczas jazdy przez całe Podlasie.
Zależności — RoutePlanner i scalenie B-518. Start po scaleniu poprzedników przez lidera. Przeczytaj ADR 0235. D104 pozostawia obecny format kafli do decyzji po prototypie.

## Zakres
Punkt odniesienia w game/Assets/_Project — `UI/Navigation/NavigationService.cs`. Poza listą zapisu tylko odczyt. Utrzymuj stan wyszukiwania między klatkami. Oznacz żądania rewizją celu, odrzuć spóźnione wyniki także po ponownym odczycie strony. Zachowaj kontrakt ViewModel i skórek D105.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Navigation/RouteWorkQueue.cs`
- `game/Assets/_Project/UI/Navigation/RouteWorkQueue.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21RouteWorkQueueTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21RouteWorkQueueTests.cs.meta`
- `game/Assets/_Project/UI/Navigation/NavigationService.cs`

## Odbiór
Unity. Przy porcjowaniu wyszukiwania według limitu rozwinięć porównaj wynik z pełnym przebiegiem. Zmień cel w połowie. Publikuje się tylko nowa droga, w żadnej klatce licznik nie przekracza limitu.
Porównaj koszt i ciąg krawędzi z RoutePlanner. Zapisz rozwinięcia na klatkę i opublikowane rewizje. Sprawdź również brak strony oraz cel nieosiągalny.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-gps-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-gps-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-545 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-gps-s25/WYNIKI.md. Bez push i scalania.
