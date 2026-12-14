# g21-nawrot-s25 · B-517 · LoadPromotion

Fala 21 · M (WORKING_VALUE). Cel gracza — Nie utknąć podczas szybkiego zawracania pod Tykocinem.
Zależności — B-402–403 oraz scalenie B-516. Start po scaleniu poprzedników przez lidera. Przeczytaj ADR 0235. D104 pozostawia obecny format kafli do decyzji po prototypie.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Poza listą zapisu tylko odczyt. Użyj punktu promocji RoutePrefetch, BranchDemand i AxleResidency. Zmieniaj priorytet po ID i wariancie, bez ponownego nabywania sceny.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/LoadPromotion.cs`
- `game/Assets/_Project/World/Runtime/Streaming/LoadPromotion.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave21LoadPromotionTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave21LoadPromotionTests.cs.meta`

## Odbiór
Unity. Przed zakończeniem odczytu zmień trasę i wróć na pierwotną. Przejmij trwającą operację jako pilną. Jedno LoadSceneAsync i jedna dzierżawa, zwrot dopiero po opuszczeniu przez zestaw.
Zapisz kolejność rewizji A–B–A, liczbę wywołań ładowania, Acquire i Release. Sprawdź osobno zjazd ciągnika i ostatniej osi.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-nawrot-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-nawrot-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-517 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-nawrot-s25/WYNIKI.md. Bez push i scalania.
