# g19-uchwyty-s25 · B-444 · Zasoby po okrążeniu

Fala 19 · M (WORKING_VALUE). Cel gracza — Przejeżdżać kolejne okrążenia bez narastania liczby obiektów.
Zależności S23 — B-416–417. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Poza listą zapisu tylko odczyt.
Po scaleniu B-416 i B-417 uruchom wspólną próbę WorldStreamer i BranchCrossing. Policz pary rejestracji i wyrejestrowań oraz otwarć i zwolnień w atrapie ładowania. Dołącz tabelę różnic względem rozgrzewki dla pełnej pętli i anulowania. Raportuj wycieki bez edycji modułów poprzedników.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave19LapResourcesTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19LapResourcesTests.cs.meta`

## Odbiór
Po rozgrzewce porównaj na tej samej granicy kolejnych okrążeń liczbę aktywnych scen, subskrypcji i uchwytów ładowania. Po opróżnieniu kolejki wracają do poziomu odniesienia, również po anulowaniu odnogi.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-uchwyty-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-uchwyty-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-444 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-uchwyty-s25/WYNIKI.md. Bez push i scalania.
