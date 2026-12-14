# g16-raport-s25 · B-325 · Raport dnia

Fala 16 · M (WORKING_VALUE). Cel gracza — Sprawdzić wynik firmy po zakończeniu dnia jazdy.
Zależności S22 — B-312, B-322, B-324. Start po scaleniu poprzedników przez lidera.

W tej karcie najpierw uzupełnij B-312 (brak w 2dce606d8). Jeśli już scalono, użyj istniejącej implementacji bez jej zmian. W obu przypadkach dodaj do własnego zestawu testów próbę B-312. Oprzyj licznik dni na GameClock. Podaj czas startu i upływ symulacji. Przejdź z 23.59 do 00.01 i sprawdź zmianę dnia. Pauza nie dodaje minut. Po serializacji ułamka minuty kontynuacja daje ten sam wynik co ciągły przebieg.

## Zakres
Punkty odniesienia w game/Assets/_Project — `UI/Navigation/FullMapView.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Na podstawie czasu operacji i dnia TripClock pogrupuj kwity oraz paragony aktywnej firmy. Pokaż przychód, koszty i wynik w widoku raportu. Wpis dokładnie o północy należy do nowego dnia. Powtórne otwarcie pozostawia saldo bez zmian.

D102 obowiązuje. Waluta PLN, stała cena paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jeden profil = jedna firma, raport o północy czasu symulacji. Wszystkie wartości zmienne w danych bez rekompilacji. Plik EconomySettings.json należy do B-322.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DailyStatement.cs`
- `game/Assets/_Project/Gameplay/DailyStatement.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16DailyStatementTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16DailyStatementTests.cs.meta`
- `game/Assets/_Project/Input/TripClock.cs`
- `game/Assets/_Project/Input/TripClock.cs.meta`

## Odbiór
Przypisz dwa kwity po różnych stronach północy do dni symulacji. Podsumowania sumują się do zmiany salda firmy, otwarty kurs nie daje przychodu.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-raport-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-raport-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-325 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-raport-s25/WYNIKI.md. Bez push i scalania.
