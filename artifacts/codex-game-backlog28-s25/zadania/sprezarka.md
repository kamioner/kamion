# g18-sprezarka-s25 · B-913 · Usłyszeć odcięcie sprężarki mimo przycięcia obrazu

Fala 18 · M (WORKING_VALUE). Zależności obejmują istniejąca pneumatyka. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Zachowaj istniejące naprzemienne warianty upustu. Zestaw zbocza CompressorLoaded z poleceniami audio. Osobno sprawdź start sesji i pauzę bez przyrostu czasu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/Pneumatics.cs`
- `game/Assets/_Project/Gameplay/TruckAudioController.cs`
- `game/Assets/_Project/Tests/EditMode/B913Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B913Tests.cs.meta`

## Odbiór
Odtwórz dwa cykle sprężarki, drugi w całości między odczytami audio. Porównaj z renderem po każdym kroku fizyki. Każde odcięcie daje jeden impuls audio, stałe ciśnienie i inicjalizacja z pełnym zbiornikiem dają ciszę. Użyj rejestratora zdarzeń.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-sprezarka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-sprezarka-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-913 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-sprezarka-s25/WYNIKI.md. Bez push i scalania.
