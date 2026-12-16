# g18-gps-s25 · B-902 · Nie zgubić drogi do klienta po wyłączeniu wskazówek

Fala 18 · M (WORKING_VALUE). Zależności obejmują B-801. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Rozdziel rezerwację prowadzenia od zajętości przez osie. Dołącz sekwencję źródeł popytu po każdym przełączeniu. Nie anuluj zlecenia przy wyłączeniu GPS.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/NavStreamFollower.cs`
- `game/Assets/_Project/World/Runtime/Streaming/BranchDemand.cs`
- `game/Assets/_Project/Tests/EditMode/B902Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B902Tests.cs.meta`

## Odbiór
Wyłącz prowadzenie w połowie kursu. Usuń popyt GPS, zachowaj popyt fizyczny pod zestawem i ID odbiorcy. Ponowne prowadzenie zakłada tylko jedną rezerwację tego wylotu.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-gps-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-gps-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-902 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-gps-s25/WYNIKI.md. Bez push i scalania.
