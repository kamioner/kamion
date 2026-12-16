# g18-odcisk-s25 · B-907 · Chronić kurs przed uszkodzeniem zawartości zapisu

Fala 18 · M (WORKING_VALUE). Zależności obejmują B-514. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Użyj katalogu tymczasowego z poprawną i zmienioną kopią. Weryfikuj treść przed zastosowaniem danych. Zapisz wynik odczytu każdej części i stan sesji po odmowie. Bez modyfikacji prawdziwego profilu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/SaveCohort.cs`
- `game/Assets/_Project/Gameplay/DeliveryRecovery.cs`
- `game/Assets/_Project/Tests/EditMode/B907Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B907Tests.cs.meta`

## Odbiór
Zmień bajt zawartości Tractor przy komplecie poprawnych nagłówków. Wykryj rozbieżność z odciskiem przed zmianą żywej sesji. Po podstawieniu oryginału odtwórz zestaw, kurs i saldo razem.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-odcisk-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-odcisk-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-907 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-odcisk-s25/WYNIKI.md. Bez push i scalania.
