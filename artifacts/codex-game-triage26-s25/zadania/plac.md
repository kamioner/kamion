# g26-plac-s25 · B-701 · Wznowić przyjęty kurs po zamknięciu gry na placu

Fala 26 · M (WORKING_VALUE). Cel gracza — Wróć do tego samego zestawu i zlecenia po restarcie.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/DeliveryRecovery.cs`, `game/Assets/_Project/Gameplay/DeliveryFlow.cs`, `game/Assets/_Project/Tests/EditMode/Wave16DeliveryRecoveryTests.cs`.
Dodaj adapter YardResume. Przyjmij katalog aktywnego profilu oraz region i granice placu z danych wejściowych. Po Restore sprawdź regionId i pozycję ciągnika z DriveCheckpoint (brak pola ID placu). Rozróżnij kontynuację, zakończony kurs oraz brak zgodnego zapisu. Nie wywołuj Accept ani nie zmieniaj formatu checkpointu. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/YardResume.cs`
- `game/Assets/_Project/Gameplay/YardResume.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B701Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B701Tests.cs.meta`

## Odbiór
Po AutoSave utwórz od nowa wszystkie obiekty sesji. Porównaj ID, etap, pozycję i saldo przed i po dla AwaitingCoupling oraz AtDock. Obcy plac, obcy profil i opłacony kurs nie dają kontynuacji. Pokaż liczbę wpisów księgi po dwóch odczytach.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-plac-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-plac-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-701 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-plac-s25/WYNIKI.md. Bez push i scalania.
