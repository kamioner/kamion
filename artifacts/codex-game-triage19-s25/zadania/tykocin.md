# g19-tykocin-s25 · B-416 · Pętla przez most

Fala 19 · L (WORKING_VALUE). Cel gracza — Przejechać pętlę Tykocina bez ekranu startu.
Zależności S23 — B-401–403, D98. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `World/Runtime/Streaming/WorldStreamer.cs`. Poza listą zapisu tylko odczyt.
Zbuduj graf w pamięci według ADR 0288. Połącz LapCursor, AxleResidency i BranchDemand z cyklem ładowania. Zapisz ID ciągnika, kursu, dystans i ostrzeżenie D98 po obu stronach mostu oraz po ponownym wjeździe. Nie zmieniaj trasy domyślnej.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19LapContinuityTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19LapContinuityTests.cs.meta`

## Odbiór
W Unity zainicjuj WorldStreamer.Init na atrapach regionów z B-401. Przejedź przez domknięcie i kolejny wyjazd. Zachowaj instancję pojazdu, aktywny kurs i ciągłość drogomierza. Most D98 daje ostrzeżenie bez przymusowego objazdu.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-tykocin-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-tykocin-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-416 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-tykocin-s25/WYNIKI.md. Bez push i scalania.
