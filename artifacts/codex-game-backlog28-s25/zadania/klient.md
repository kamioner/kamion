# g18-klient-s25 · B-905 · Zatankować po drodze bez utraty postępu u klienta

Fala 18 · M (WORKING_VALUE). Zależności obejmują D102. Bez nowej decyzji właściciela dla próby offline.

## Zakres
Rozróżnij rodzaj dokumentu i ID wystawcy. Zmień kolejność odczytu kwitów i porównaj zbiór ofert. Dołącz tabelę salda i liczby dostaw po każdym wpisie.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CustomerOffers.cs`
- `game/Assets/_Project/Gameplay/DeliveryLedger.cs`
- `game/Assets/_Project/Tests/EditMode/B905Tests.cs`
- `game/Assets/_Project/Tests/EditMode/B905Tests.cs.meta`

## Odbiór
Po dwóch wypłatach wstaw paragon stacji z tym samym lokalnym numerem co trzecia dostawa. Paragon nie zmienia progu, wypłata otwiera ofertę, powtórzenie importu zachowuje saldo i dostęp.

Najpierw odtwórz przypadek na bazie i sprawdź istniejące testy. Jeżeli obejmują cały warunek, podaj test i dowód zamiast powtarzać implementację. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-klient-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-klient-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na scenie testowej High clear i overcast, obejrzyj PNG.

Pracuj na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-905 w docs/owner/BACKLOG-S28.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-klient-s25/WYNIKI.md. Bez push i scalania.
