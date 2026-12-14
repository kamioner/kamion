# g19-plan-s25 · B-441 · Odzyskanie planu

Fala 19 · M (WORKING_VALUE). Cel gracza — Odzyskać trasę po przerwanym zapisie planu.
Zależności S23 — B-414. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Core/DriveCheckpoint.cs`. Poza listą zapisu tylko odczyt.
Użyj RouteBookmark w tymczasowym katalogu testu. Wstrzyknij awarię przed podmianą i po niej. Porównaj identyfikatory wizyt i profilu z ostatnią kompletną wersją. Sprawdź brak wcześniejszego pliku i odczyt starego formatu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/DriveCheckpoint.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19PlanRecoveryTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19PlanRecoveryTests.cs.meta`

## Odbiór
Przerwij zapis między przygotowaniem pliku a podmianą. Po restarcie odczytaj ostatni kompletny plan właściwego profilu. Nie dołączaj osieroconych fragmentów do nowej trasy.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-plan-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-plan-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-441 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-plan-s25/WYNIKI.md. Bez push i scalania.
