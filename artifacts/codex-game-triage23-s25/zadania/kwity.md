# g23-kwity-s25 · B-604 · Rozpoznać dwa różne kwity z tym samym identyfikatorem bez nadpisania historii

Fala 23 · S (WORKING_VALUE). Cel gracza — Rozpoznać sprzeczne kwity przed rozliczeniem.
Start od bf34e0957. Bez zależności od innych kart fali.
D102 · PLN, stała cena paliwa z ustawień, odblokowanie po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/CashReconciliation.cs`.
Przed deduplikacją Audit porównaj oryginalne CashEvent po Guid w obrębie jednej firmy. Zachowaj indeksy i obie wersje. Rozróżnij powtórzenie identycznej treści od zmiany SignedPln lub SimulationTime. Nie zapisuj ani nie poprawiaj historii.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ReceiptConflict.cs`
- `game/Assets/_Project/Gameplay/ReceiptConflict.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave23B604Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave23B604Tests.cs.meta`

## Odbiór
Wykaż różnicę dla samej daty oraz samej kwoty, także przy trzecim wystąpieniu. Identyczna kopia nie zgłasza konfliktu. Po analizie kolejność i wartości wejścia pozostają bez zmian.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-kwity-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-kwity-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-604 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-kwity-s25/WYNIKI.md.
