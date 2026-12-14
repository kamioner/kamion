# g16-sprzeglo-s25 · B-328 · Trening pracy sprzęgła

Fala 16 · M (WORKING_VALUE). Cel gracza — Porównać nagrzewanie podczas pełzania i postoju.
Zależności S22 — —. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DrivingLabBootstrap.cs`, `Vehicle/Physics/Components/AmtController.cs`. Poza listą zapisu tylko odczyt.
Dodaj samodzielne ćwiczenie placu. Czytaj energię i temperaturę po kroku fizyki. Porównaj pełzanie z postojem, zachowaj próbki w dowodach. Wyświetl wynik po zakończeniu bez modyfikacji sterownika.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ClutchExercise.cs`
- `game/Assets/_Project/Gameplay/ClutchExercise.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave16ClutchExerciseTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave16ClutchExerciseTests.cs.meta`

## Odbiór
Na końcu ćwiczenia pokaż przyrost ClutchEnergyJ i maksimum ClutchTempC zgodne ze śladem solvera. Ponowienie resetuje statystykę bez zerowania temperatury fizycznej.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-sprzeglo-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-sprzeglo-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-328 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-sprzeglo-s25/WYNIKI.md. Bez push i scalania.
