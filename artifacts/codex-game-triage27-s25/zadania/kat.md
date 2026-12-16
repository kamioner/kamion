# g27-kat-s25 · B-727 · Porównać kąt koła w kabinie z zakresem zapisanym w profilu

Fala 27 · M (WORKING_VALUE). Cel gracza — Porównaj obrót kierownicy w kabinie z profilem.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
PC · Syntetyczne wejście bez sprzętu. Wynik sprzętowy UNVERIFIED.

## Zakres
Tylko odczyt — `game/Assets/_Project/Input/WheelSteeringMap.cs`, `game/Assets/_Project/Input/SteeringColumn.cs`, `game/Assets/_Project/Input/WheelDeviceProfile.cs`.
Przepuść syntetyczne próbki od lewego do prawego oporu przez mapowanie profilu i SteeringColumn. Rozróżnij pełny zakres i jednostronny limit. Po ustaleniu porównaj AngleDeg z niezależnym wyliczeniem dla danego trybu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave27B727Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave27B727Tests.cs.meta`

## Odbiór
Podaj tabelę kątów urządzenia, oczekiwanych i uzyskanych kątów kolumny oraz błąd w stopniach. Sprawdź zero, symetrię, nasycenie i zmianę zakresu. Rozdziel wynik modelu od obserwacji siatki w kabinie.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-kat-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-kat-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-727 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-kat-s25/WYNIKI.md. Bez push i scalania.
