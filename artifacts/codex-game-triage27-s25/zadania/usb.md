# g27-usb-s25 · B-725 · Zachować przypisania po zmianie kolejności urządzeń USB

Fala 27 · M (WORKING_VALUE). Cel gracza — Zachowaj przypisania po zamianie portów.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
PC · Syntetyczne wejście bez sprzętu. Wynik sprzętowy UNVERIFIED.

## Zakres
Tylko odczyt — `game/Assets/_Project/Input/WheelDeviceProfile.cs`, `game/Assets/_Project/Input/WheelSettings.cs`.
Przygotuj selektor powiązań dla listy opisów urządzeń i zapisanych profili. Użyj WheelProfileSet oraz stabilnych cech dostępnych w danych. Nie opieraj wyboru na indeksie ani chwilowym ID urządzenia. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Input/Wave27DeviceMatch.cs`
- `game/Assets/_Project/Input/Wave27DeviceMatch.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave27B725Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave27B725Tests.cs.meta`

## Odbiór
Odwróć enumerację, odłącz i dodaj ponownie urządzenie ze zmienionym ID. Porównaj profil, osie i przyciski. Dwa nierozróżnialne egzemplarze wymagają wyboru bez nadpisania przypisań.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-usb-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-usb-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-725 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-usb-s25/WYNIKI.md. Bez push i scalania.
