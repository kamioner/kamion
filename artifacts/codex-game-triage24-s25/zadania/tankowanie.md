# g24-tankowanie-s25 · B-607 · Prześledzić zakup paliwa między kursami bez przypisania go dwóm zleceniom

Fala 24 · M (WORKING_VALUE). Cel gracza — Rozliczyć jeden zakup między kursami.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D102 · Jeden profil to jedna firma. Kwoty w PLN, stała cena paliwa z danych, oferty stałego klienta po trzech udanych opłaconych dostawach. Raport o północy czasu symulacji. Parametry ekonomii w danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/FuelLedger.cs`, `Gameplay/DeliveryReceipt.cs`.
Dodaj FuelAttributionTrace. Dla Snapshot.Costs i dwóch kolejnych kursów jednej firmy pokaż przypisanie po DeliveryId oraz osobno położenie czasu zakupu względem końca A i początku B przekazanych do analizy. Nie zgaduj zlecenia z czasu. Purchase wymaga niepustego ID. Obce ID pokaż poza parą.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FuelAttributionTrace.cs`
- `game/Assets/_Project/Gameplay/FuelAttributionTrace.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave24B607Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave24B607Tests.cs.meta`

## Odbiór
Tabela ReceiptId, czas, DeliveryId, kategoria i PLN. Przetestuj oba przypisania w przerwie, granice czasu i powtórzenie Purchase z tym samym ID w tymczasowej firmie. Suma A, B i pozostałych ma równać się TotalCost także po ponownym odczycie.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-tankowanie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-tankowanie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-607 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-tankowanie-s25/WYNIKI.md.
