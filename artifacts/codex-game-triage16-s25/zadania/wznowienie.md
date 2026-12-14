# g16-wznowienie-s25 · B-320 · Powrót po awarii

Fala 16 · L (WORKING_VALUE). Cel gracza — Wznowić przerwany kurs bez ponownego zarobku.
Zależności S22 — B-306, B-307, B-319. Start po scaleniu poprzedników przez lidera.

W tej karcie najpierw uzupełnij B-307 (brak w 2dce606d8). Jeśli już scalono, użyj istniejącej implementacji bez jej zmian. W obu przypadkach dodaj do własnego zestawu testów próbę B-307. Wczytaj nagłówki znanej, przyszłej i brakującej wersji. Tylko obsługiwana wersja dopuszcza zapis. Po próbie autozapisu porównaj bajty obu chronionych plików i powód odmowy.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/GameBootstrap.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Zapisz DriveCheckpoint i etap dla GUID. Po restarcie sprawdź wersję przed zapisem i odtwórz stan z kwitu B-319, także przy zerowej wypłacie. Przyjmuj katalog zapisu od wywołującego.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DeliveryRecovery.cs`
- `game/Assets/_Project/Gameplay/DeliveryRecovery.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16DeliveryRecoveryTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16DeliveryRecoveryTests.cs.meta`
- `game/Assets/_Project/Core/SaveVersionGate.cs`
- `game/Assets/_Project/Core/SaveVersionGate.cs.meta`

## Odbiór
Wstrzyknij przerwanie przed ConfirmUnload i po nim przed zapisem etapu. Uruchom świeżą sesję z plików. W pierwszej można dokończyć, w drugiej kwit zamyka kurs. Saldo po obu ścieżkach identyczne.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-wznowienie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-wznowienie-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-320 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-wznowienie-s25/WYNIKI.md. Bez push i scalania.
