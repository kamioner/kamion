# g18-zakup-s25 · B-906 · Zobaczyć rzeczywisty stan zbiornika i konta po przerwaniu zakupu

Fala 18 · L (WORKING_VALUE). Zależności obejmują D102, B-333. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Wstrzyknij błąd zapisu w magazynie testowym. Zapisz identyfikator operacji, stan zbiornika i saldo na każdym etapie. Wystaw wynik oczekuje, błąd lub zatwierdzono dla B-915.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FuelLedger.cs`
- `game/Assets/_Project/Gameplay/RefuelVolume.cs`
- `game/Assets/_Project/Gameplay/GameBootstrap.cs`
- `game/Assets/_Project/Tests/EditMode/B906Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B906Tests.cs.meta`

## Odbiór
Przerwij między aktualizacją litrów i zapisem obciążenia. Po odzyskaniu porównaj parę litrów i PLN z poprzednią lub pełną transakcją. Ponowienie tego samego zakupu daje dokładnie jeden paragon.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-zakup-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-zakup-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-906 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-zakup-s25/WYNIKI.md. Bez push i scalania.
