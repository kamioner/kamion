# g18-petla-s25 · B-916 · Przejechać pełny kurs po pętli z wymuszoną awarią zapisu na stacji

Fala 18 · L (WORKING_VALUE). Zależności obejmują B-901, B-906, B-907, B-908, B-905, B-915. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Po integracji pozostałych kart uruchom wspólny scenariusz na makiecie DrivingLab z zegarem testowym. Porównaj oba przebiegi także przy odwrotnej kolejności zakończeń odczytów. Dołącz tabelę wizyt, stanów paliwa, dokumentów i salda. Nie naprawiaj modułów innych kart w tej próbie.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs`
- `game/Assets/_Project/Gameplay/DeliveryRecovery.cs`
- `game/Assets/_Project/Tests/EditMode/B916Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B916Tests.cs.meta`

## Odbiór
Porównaj ciągłą jazdę Białystok–Knyszyn–Tykocin–S8–Białystok z restartem na stacji i ponowieniem płatności. Wymagaj tej samej kolejności portali, końcowych litrów, jednej wypłaty i identycznego salda.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Użyj śladów Maczki z BACKLOG-S28 oraz atrapy źródła scen. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-petla-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-petla-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-916 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-petla-s25/WYNIKI.md. Bez push i scalania.
