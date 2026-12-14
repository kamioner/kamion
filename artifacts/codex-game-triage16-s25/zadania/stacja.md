# g16-stacja-s25 · B-333 · Dystrybutor na stacji

Fala 16 · L (WORKING_VALUE). Cel gracza — Uzupełnić paliwo podczas przewozu bez kończenia kursu.
Zależności S22 — B-310, B-322. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DrivingLabLayout.cs`, `Input/CabInstrumentModels.cs`. Poza listą zapisu tylko odczyt.
Wygeneruj stanowisko testowe. Sprawdź położenie wlewu na granicy i poza nią. Połącz RefuelVolume i B-322 dla aktywnego GUID. Powtórzenie ID ani pełny zbiornik nie mogą dopisać paliwa lub kosztu. Sprawdź etap kursu i saldo.

D102 obowiązuje. Waluta PLN, stała cena paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jeden profil = jedna firma, raport o północy czasu symulacji. Wszystkie wartości zmienne w danych bez rekompilacji. Plik EconomySettings.json należy do B-322.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FuelStation.cs`
- `game/Assets/_Project/Gameplay/FuelStation.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16FuelStationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16FuelStationTests.cs.meta`

## Odbiór
Na syntetycznej stacji pod Knyszynem sprawdź zasięg wlewu i wyłączenie silnika. Poza zasięgiem lub podczas pracy silnika stan bez zmian. Poprawna operacja aktualizuje zbiornik i paragon.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-stacja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-stacja-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-333 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-stacja-s25/WYNIKI.md. Bez push i scalania.
