# g17-osie-s25 · B-342 · Próba osi przed kursem

Fala 17 · M (WORKING_VALUE). Cel gracza — Sprawdzić pedały w menu bez poruszania pojazdem.
Zależności S22 — brak. Start równoległy. D102 i D103 pozostają bez zmian.

## Zakres
W panelu pokazuj osobno gaz, hamulec i sprzęgło. Pobieraj próbki tylko do odczytu. Użyj tej samej kalibracji i martwych stref co podczas jazdy (WheelAxisMath.Pedal). Nie zapisuj nastaw podczas próby. Sprawdź również ponowne podłączenie i brak starej wartości. Dołącz tabelę wejścia, oczekiwanego wyjścia i wskazania oraz rejestr komend napędu.
Poza listą zapisu tylko odczyt. Bez importu świata i zmian ekonomii lub ruchu AI.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/ControlSettingsPanel.cs`
- `game/Assets/_Project/Input/WheelAxis.cs`
- `game/Assets/_Project/Input/PcWheel.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave17PedalPreviewTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave17PedalPreviewTests.cs.meta`

## Odbiór
Podaj syntetyczne minimalne, środkowe i maksymalne sygnały, także odwrócone. Podgląd pokazuje wyjście po kalibracji, odłączenie wygasza odczyt. Brak komend do napędu.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g17-osie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g17-osie-s25`. Dołącz XML i przypadki graniczne. Na syntetycznym placu DrivingLab wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-342 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g17-osie-s25/WYNIKI.md. Bez push i scalania.
