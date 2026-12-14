# g19-palety-s25 · B-432 · Rozkład nacisków

Fala 19 · M (WORKING_VALUE). Cel gracza — Poczuć różnicę między paletami przy siodle i przy drzwiach.
Zależności S23 — B-318, dane środka masy. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Vehicle/Physics/TrailerModel.cs`. Poza listą zapisu tylko odczyt.
Odtwórz załadunek według ManifestLoad i TrailerModel.SetCargo. Zmieniaj wyłącznie położenie środka masy. Zapisz reakcje pionowe po ustaleniu, resztę bilansu i źródło tolerancji. Użyj tego samego kroku solvera i porównaj z tarą. Zakres obejmuje próbę istniejącej fizyki.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave19PalletBalanceTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave19PalletBalanceTests.cs.meta`

## Odbiór
Przesuń ten sam ładunek ku tyłowi. W stanie ustalonym reakcja na siodle spada, na osiach naczepy rośnie. Porównaj sumę z ciężarem w tolerancji solvera.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-palety-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-palety-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-432 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-palety-s25/WYNIKI.md. Bez push i scalania.
