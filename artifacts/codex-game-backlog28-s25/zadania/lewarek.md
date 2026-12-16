# g18-lewarek-s25 · B-911 · Zachować bieg przy sprzecznych sygnałach lewarka

Fala 18 · M (WORKING_VALUE). Zależności obejmują ADR 0263. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Użyj syntetycznej maski wejść i śladu Selector, ShiftDelta oraz TargetGear. Utrzymaj konflikt dłużej niż NeutralHoldS. Pojedynczy prawidłowy luz musi nadal działać.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Input/HShifterMapper.cs`
- `game/Assets/_Project/Input/HidWheelDriverInput.cs`
- `game/Assets/_Project/Tests/EditMode/B911Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B911Tests.cs.meta`

## Odbiór
Podaj jednocześnie dwie bramki jazdy w przód w obu kolejnościach. Nie wysyłaj żądania ani sztucznego luzu. Po ustaleniu jednej bramki wyślij jej cel raz. Powtórz na wysokim zakresie.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-lewarek-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-lewarek-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-911 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-lewarek-s25/WYNIKI.md. Bez push i scalania.
