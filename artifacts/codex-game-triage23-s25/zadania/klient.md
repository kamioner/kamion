# g23-klient-s25 · B-605 · Wyjaśnić, które trzy opłacone kursy otworzyły ofertę klienta

Fala 23 · S (WORKING_VALUE). Cel gracza — Sprawdzić, za które kursy klient udostępnił ofertę.
Start od bf34e0957. Bez zależności od innych kart fali.
D102 · PLN, stała cena paliwa z ustawień, odblokowanie po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/DeliveryLedger.cs`, `Gameplay/PaidClients.cs`, `Gameplay/ClientProgress.cs`.
Z niezmiennego odczytu Snapshot i mapy definicji na klienta wybierz pierwsze unikatowe opłacone ID w kolejności rozliczeń aż do progu z danych. Wylicz pozostałą liczbę zgodnie z ClientProgress.Remaining. Pomiń sieroty i innych klientów.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ClientUnlockEvidence.cs`
- `game/Assets/_Project/Gameplay/ClientUnlockEvidence.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave23B605Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave23B605Tests.cs.meta`

## Odbiór
Przed trzecią wpłatą pokaż brakujący kurs. Czwarta nie zmienia trójki. Ponowny ConfirmUnload, kurs nieopłacony i ponowne wczytanie prywatnego pliku testowego nie zmieniają dowodu. Usuń plik tymczasowy w finally.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-klient-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-klient-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-605 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-klient-s25/WYNIKI.md.
