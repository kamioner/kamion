# g18-autobus-s25 · B-909 · Minąć autobus obsługujący dwa przystanki o tej samej nazwie

Fala 18 · M (WORKING_VALUE). Zależności obejmują D103, AI 05–09. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Przestaw kolejność zatok w kolekcji bez zmiany kolejności wizyt. Zapisz ID pominięcia, obsługi i zwolnienia. Użyj lokalnej makiety według docs/design/RUCH-AI.md.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/TrafficBus.cs`
- `game/Assets/_Project/Gameplay/Traffic/TrafficRoute.cs`
- `game/Assets/_Project/Tests/EditMode/B909Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B909Tests.cs.meta`

## Odbiór
Na trasie wieś–Knyszyn nadaj różnym zatokom tę samą nazwę. Zajmij pierwszą. Autobus pomija tylko jej ID i obsługuje drugą raz, również po zmianie początku świata.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-autobus-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-autobus-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-909 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-autobus-s25/WYNIKI.md. Bez push i scalania.
