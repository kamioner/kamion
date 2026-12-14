# g21-katalog-s25 · B-518 · RegionPageCache

Fala 21 · L (WORKING_VALUE). Cel gracza — Przejechać przez kilka paczek Podlasia z małym katalogiem w pamięci.
Zależności — B-418 i ADR 0235. Start po scaleniu poprzedników przez lidera. Przeczytaj ADR 0235. D104 pozostawia obecny format kafli do decyzji po prototypie.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/TileGraph.cs`. Poza listą zapisu tylko odczyt. Oprzyj próbę na Wave19VillageNetworkTests. Oddziel strony grafu od scen i ich dzierżaw. Zachowaj globalne współrzędne double i identyfikatory portali.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/RegionPageCache.cs`
- `game/Assets/_Project/World/Runtime/Streaming/RegionPageCache.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave21RegionPageCacheTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave21RegionPageCacheTests.cs.meta`

## Odbiór
Na grafie Białystok–wieś–miasteczko–Suwałki wymieniaj strony metadanych przy limicie mniejszym od całości. Po nawrocie odtwórz te same globalne portale i kierunki. Brak strony nie może utworzyć skrótu.
Porównaj pełny graf i ograniczony cache w obu kierunkach. Pokaż szczyt zajętości, usunięcia i ponowne odczyty. Odróżnij brak strony od końca drogi.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-katalog-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-katalog-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-518 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-katalog-s25/WYNIKI.md. Bez push i scalania.
