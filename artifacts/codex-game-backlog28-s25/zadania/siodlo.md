# g18-siodlo-s25 · B-912 · Usłyszeć zmianę kierunku siły w siodle przy zmianie obciążenia

Fala 18 · M (WORKING_VALUE). Zależności obejmują B-314, istniejący sygnał sprzęgu. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Oddziel przebieg siły wzdłużnej od istniejącego pobudzenia pionowego. Zapisz próbki siły i indeksy wywołań Kingpin. Do próby wystarczy atrapa odtwarzacza, bez nowych nagrań.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/FifthWheel.cs`
- `game/Assets/_Project/Gameplay/TrailerRattleGate.cs`
- `game/Assets/_Project/Tests/EditMode/B912Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B912Tests.cs.meta`

## Odbiór
Wymuś ciąg, wybieg i hamowanie z podpiętą naczepą. Wyzwól stuk po przejściu wzdłużnej składowej KingpinLoadLocal między przeciwnymi progami z danych testu. Drgania przy jednym progu i rozpięcie nie wyzwalają kolejnego. Nie zmieniaj sił solvera.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-siodlo-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-siodlo-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-912 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-siodlo-s25/WYNIKI.md. Bez push i scalania.
