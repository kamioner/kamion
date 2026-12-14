# g16-masa-s25 · B-318 · Masa z manifestu

Fala 16 · L (WORKING_VALUE). Cel gracza — Poczuć różnicę między pustym powrotem a pełnym kursem.
Zależności S22 — B-317. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Vehicle/Physics/CombinationModel.cs`, `UI/Navigation/NavTrip.cs`. Poza listą zapisu tylko odczyt.
Odbierz gotowość B-317. Przekaż preset do modelu zestawu przez Gameplay. Zablokuj zmianę w ruchu i powtórne dodanie masy. Zapisz reakcje i źródło tolerancji. Udostępnij rozładunek dla GUID.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ManifestLoad.cs`
- `game/Assets/_Project/Gameplay/ManifestLoad.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16ManifestLoadTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16ManifestLoadTests.cs.meta`

## Odbiór
Przez adapter Gameplay załaduj dwa presety cargoPreset na postoju. Porównaj sumę reakcji po ustaleniu z ciężarem zestawu w tolerancji solvera. Rozładunek przywraca tarę. Nie dodawaj zależności Vehicle od UI.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-masa-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-masa-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-318 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-masa-s25/WYNIKI.md. Bez push i scalania.
