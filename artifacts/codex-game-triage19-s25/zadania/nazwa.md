# g19-nazwa-s25 · B-436 · Nazwa wsi na GPS

Fala 19 · M (WORKING_VALUE). Cel gracza — Odczytać nazwę mijanej wsi z kabiny.
Zależności S23 — B-404, ADR 0283. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `UI/Navigation/MiniMapView.cs`. Poza listą zapisu tylko odczyt.
Wiąż etykietę z aktywną wizytą TownPassage. Porównaj prostokąty tekstu i manewru, również po zmianie skali HUD i ponownym wjeździe. Zachowaj strefę lusterek oraz wolny widok drogi.
Stosuj ADR 0283 i docs/design/HUD-MENU-PC-0283.md. Sprawdź fokus, kontrast i czytelność na 16:9 oraz 32:9.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Navigation/MiniMapView.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19VillageLabelTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19VillageLabelTests.cs.meta`

## Odbiór
Pokaż nazwę z B-404 w trybie rozszerzonym. Na makietach 16:9 i 32:9 długa polska nazwa nie przykrywa polecenia skrętu. Po wyjeździe znika. Tryb minimalny bez zmian.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-nazwa-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-nazwa-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-436 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-nazwa-s25/WYNIKI.md. Bez push i scalania.
