# g19-wizyty-s25 · B-437 · Lista wizyt na mapie

Fala 19 · M (WORKING_VALUE). Cel gracza — Widzieć kolejność miejscowości i postęp pętli na mapie.
Zależności S23 — B-401, B-404. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `UI/Navigation/FullMapView.cs`. Poza listą zapisu tylko odczyt.
Oddziel indeks przewijania od bieżącej wizyty TownPassage i kursora LapCursor. Przekaż indeks z LapCursor przez test, bez referencji Game.UI do Game.World. Podaj stan zwinięcia i sposób jego ustawienia dla B-442 bez zapisu na dysk. Sprawdź powrót fokusu po zamknięciu mapy.
Stosuj ADR 0283 i docs/design/HUD-MENU-PC-0283.md. Sprawdź fokus, kontrast i czytelność na 16:9 oraz 32:9.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Navigation/FullMapView.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19MapVisitsTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19MapVisitsTests.cs.meta`

## Odbiór
Zaznacz bieżącą wizytę w powtarzającym się mieście. Przewijanie listy padem nie przesuwa kursora jazdy. Po zawróceniu pokaż nową kolejność i zachowaj cel.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-wizyty-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-wizyty-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-437 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-wizyty-s25/WYNIKI.md. Bez push i scalania.
