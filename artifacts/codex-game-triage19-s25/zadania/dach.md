# g19-dach-s25 · B-440 · Deszcz i opony

Fala 19 · M (WORKING_VALUE). Cel gracza — Rozróżnić deszcz na dachu i szum mokrej jezdni.
Zależności S23 — B-413. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Gameplay/TruckAudioController.cs`. Poza listą zapisu tylko odczyt.
Rozdziel sterowanie warstwą opadu od SprayTail. Na tym samym śladzie prędkości i opadu zapisz amplitudę obu warstw w czasie i moment przełączenia kamery. Sprawdź wygaszenie po wyschnięciu oraz brak zdublowanych źródeł.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/TruckAudioController.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19RainLayersTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19RainLayersTests.cs.meta`

## Odbiór
Na postoju w deszczu słychać dach, po ruszeniu dochodzą opony. Po ustaniu opadu pozostają opony. Zmiana kamery nie restartuje obwiedni. Dołącz rozdzielone przebiegi.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-dach-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-dach-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-440 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-dach-s25/WYNIKI.md. Bez push i scalania.
