# g18-bieg-s25 · B-914 · Widzieć na HUD bieg rzeczywisty podczas synchronizacji AMT

Fala 18 · S (WORKING_VALUE). Zależności obejmują D105, AMT. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Podaj sekwencję próbek przekładni do HudReadout. Porównaj etykiety po każdej próbce. Nie przenoś logiki AMT do widoku. Dołącz zestawienie rzeczywisty, żądany i wyświetlany bieg.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Skins/ScreenModels.cs`
- `game/Assets/_Project/Gameplay/ShiftFeedback.cs`
- `game/Assets/_Project/Tests/EditMode/B914Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B914Tests.cs.meta`

## Odbiór
W obu skórkach przeprowadź żądanie, synchronizację i odrzucenie. Pole biegu odpowiada stanowi przekładni w każdym kroku. Po udanej zmianie cel zostaje biegiem dopiero przy załączeniu.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Sprawdź Dyspozytornię i List przewozowy zgodnie z D105 i docs/design/UI-SYSTEM.md. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-bieg-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-bieg-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-914 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-bieg-s25/WYNIKI.md. Bez push i scalania.
