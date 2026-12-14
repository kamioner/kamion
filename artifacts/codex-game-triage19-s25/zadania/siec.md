# g19-siec-s25 · B-418 · Sieć połączeń wiejskich

Fala 19 · L (WORKING_VALUE). Cel gracza — Zaplanować długi przejazd przez całe Podlasie.
Zależności S23 — B-404, katalog regionów. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Core/Navigation/RoutePlanner.cs`. Poza listą zapisu tylko odczyt.
Oprzyj identyfikatory o Gameplay/RegionCatalog bez zależności Core od Gameplay. W teście połącz Zambrów, Grajewo, Bielsk Podlaski, Siemiatycze, Sokółkę i Hajnówkę z Białymstokiem. Użyj TownPassage do rozróżnienia wizyt. Dołącz macierz osiągalności w obu kierunkach.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/Navigation/RoutePlanner.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19VillageNetworkTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19VillageNetworkTests.cs.meta`

## Odbiór
Połącz syntetyczne podgrafy sześciu miast z researchu przez węzły wiejskie i Białystok. Dla każdej pary miast sprawdź ciągłość końców krawędzi. Odłącz jeden podgraf i zwróć brak połączenia zamiast skoku.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-siec-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-siec-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-418 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-siec-s25/WYNIKI.md. Bez push i scalania.
