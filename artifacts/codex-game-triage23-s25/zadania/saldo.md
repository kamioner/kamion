# g23-saldo-s25 · B-601 · Wskazać pierwszą niezgodność między saldem otwarcia, kwitami i saldem zamknięcia

Fala 23 · S (WORKING_VALUE). Cel gracza — Znaleźć pierwszy dzień, od którego kasa się nie zgadza.
Start od bf34e0957. Bez zależności od innych kart fali.
D102 · PLN, stała cena paliwa z ustawień, odblokowanie po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/CashReconciliation.cs`.
Na wyniku Audit wybierz najwcześniejszy dzień z DifferencePln różnym od zera. Zwróć otwarcie, uwzględnione ID, duplikaty, oczekiwane i zaobserwowane zamknięcie oraz podpisaną różnicę. Nie przypisuj winy konkretnemu kwitowi bez dowodu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FirstBalanceMismatch.cs`
- `game/Assets/_Project/Gameplay/FirstBalanceMismatch.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave23B601Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave23B601Tests.cs.meta`

## Odbiór
Dwie rozbieżności o przeciwnych znakach nie znoszą pierwszego alarmu. Sprawdź zdarzenie o północy, duplikat między dniami, pustą historię i zgodny bilans.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-saldo-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-saldo-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-601 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-saldo-s25/WYNIKI.md.
