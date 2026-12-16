# g18-rampa-s25 · B-908 · Przyjąć kolejny kurs w tej samej sesji bez starej rampy

Fala 18 · M (WORKING_VALUE). Zależności obejmują B-319, D102. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Wprowadź dwa różne ID zleceń i ten sam ID klienta. Odtwórz sygnały starej rampy w odwrotnej kolejności. Dołącz ślad przejść etapu i liczby wypłat.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DeliveryFlow.cs`
- `game/Assets/_Project/Gameplay/UnloadGate.cs`
- `game/Assets/_Project/Tests/EditMode/B908Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B908Tests.cs.meta`

## Odbiór
Po wypłacie w Białymstoku przyjmij kurs od tego samego klienta. Pozostań w strefie poprzedniej rampy. Zaległe wyjście i wejście nie zaliczają odbioru ani rozładunku nowego kursu. Właściwa rampa działa.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-rampa-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-rampa-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-908 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-rampa-s25/WYNIKI.md. Bez push i scalania.
