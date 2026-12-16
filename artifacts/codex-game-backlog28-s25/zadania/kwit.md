# g18-kwit-s25 · B-915 · Rozpoznać w obu skórkach niezatwierdzone tankowanie

Fala 18 · M (WORKING_VALUE). Zależności obejmują B-906, D105. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Odbierz wynik B-906 przez funkcję przekazaną przez hosta do M06. Zachowaj kierunek zależności Gameplay do UI. Zmień skórkę podczas oczekiwania. Dołącz ślad salda i numeru kwitu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Skins/Modules/M06/TruckModel.cs`
- `game/Assets/_Project/UI/Skins/Modules/M06/TruckPanel.cs`
- `game/Assets/_Project/Tests/EditMode/B915Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B915Tests.cs.meta`

## Odbiór
Podaj oczekującą operację, błąd zapisu i ponowne potwierdzenie. Do zatwierdzenia nie pokazuj kwitu ani nowego salda. Po sukcesie obie skórki wskazują ten sam numer i PLN.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Sprawdź Dyspozytornię i List przewozowy zgodnie z D105 i docs/design/UI-SYSTEM.md. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-kwit-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-kwit-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-915 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-kwit-s25/WYNIKI.md. Bez push i scalania.
