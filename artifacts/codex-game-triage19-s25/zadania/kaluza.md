# g19-kaluza-s25 · B-433 · Mokry ślad pod kołem

Fala 19 · M (WORKING_VALUE). Cel gracza — Przejechać zestawem przez lokalną kałużę.
Zależności S23 — B-311, mapa testowa. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Vehicle/Runtime/UnityGroundQuery.cs`. Poza listą zapisu tylko odczyt.
Wygeneruj mapę testową w pamięci z odrębnymi powierzchniami GroundSurface. Użyj RainTransition z B-311 do zmiany zwilżenia lokalnego. Porównaj z przejazdem po suchym torze i sprawdź stan po opuszczeniu plamy. Nie zmieniaj globalnej pogody.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Runtime/UnityGroundQuery.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19WetPatchTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19WetPatchTests.cs.meta`

## Odbiór
Zadaj mokry fragment tylko pod prawym kołem naczepy. Rejestruj współczynnik kontaktu każdego koła przy wjeździe i wyjeździe. Koła ciągnika pozostają na suchej charakterystyce.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-kaluza-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-kaluza-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-433 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-kaluza-s25/WYNIKI.md. Bez push i scalania.
