# g18-swiatla-s25 · B-910 · Nie utknąć za autem skręcającym przy niedziałających światłach

Fala 18 · M (WORKING_VALUE). Zależności obejmują D103, AI 10–14. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Ustaw wlot bez oznakowania zastępczego. Porównaj awarię przed przekroczeniem linii i po nim. Dołącz listę właścicieli rezerwacji i stan sygnału na każdy krok.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/Traffic/TrafficPhase.cs`
- `game/Assets/_Project/Gameplay/Traffic/TrafficConflict.cs`
- `game/Assets/_Project/Tests/EditMode/B910Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B910Tests.cs.meta`

## Odbiór
Wyłącz sygnał po przyznaniu rezerwacji przed wjazdem. Cofnij niewykorzystane pozwolenie, zachowaj ochronę auta już wewnątrz. Po powrocie zielonego kolejka rusza bez podwójnego właściciela.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-swiatla-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-swiatla-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-910 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-swiatla-s25/WYNIKI.md. Bez push i scalania.
