# B-162 · Stan prac

- Baza bieżącego main przypięta do `48a16e20fd73b1d8ef07158a6e3c6cee156b8a2c`. Na bazie `Apply` podaje pełne `Pending` do `Commit` przed `OpenConfirm`; `KeepDisplay` nie wykonuje zapisu.
- Następny krok: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-tryb-ekranu`, a pod slotem `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear`.

- Próba dwuprocesowa na kodzie bazowym i pliku tymczasowym odtworzyła B-162. W trakcie odliczania plik zawierał `windowed 1280×720` i limit 75, a kolejny proces uruchomił ten tryb. Adaptery ekranu i JSON zastąpiono atrapami .NET. Dowód `bazowy-repro.log`.
- Następny krok: dokończyć `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests` i Visual QA przed zmianą pod trwającym slotem heavy.

- Sprawdzono zależności sceny i zapisano `drivinglab-zaleznosci.log`. Prefab ciągnika z GUID-u zapisanego w DrivingLab nie istnieje w tym worktree.
- Następny krok: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Width 1920 -Height 1080` pod slotem heavy. Bazowy przebieg jest w toku.

- Bazowy EditMode Win64 `PcSettingsTests`: 30/30, kod 0. Dowód `przed-editmode.log`.
- Następny krok: dokończyć High clear/overcast przed zmianą, następnie `git diff --check` i uruchomić `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests` na poprawce.

- DrivingLab High clear i overcast na bazie przerwały render przed PNG. `PlaceVehiclesForPreview` otrzymał pustą referencję `VehicleDataAsset`. Stosy w `przed-vqa-stos.log`.
- Następny krok: zastosować poprawkę i uruchomić `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests` pod slotem heavy.

- Zapis trybu dopiero w `KeepDisplay`. Cofnięcie, timeout i zamknięcie przywracają rzeczywiste wymiary, tryb i odświeżanie sprzed podglądu. Sześć przypadków regresji. `po-repro.log` potwierdza odczyt starego trybu po przerwaniu oraz zachowanie 75 FPS.
- Następny krok: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests` oraz High clear/overcast po zmianie pod slotem heavy.

- Cztery bramki budżetowe z `wgpy.cmd` są zielone. `77 passed in 241.09s` w `pytest.log`.
- Następny krok: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests` na poprawce. Slot heavy w kolejce.

- Poprawka w EditMode Win64 `PcSettingsTests`: 36/36, w tym 6 nowych przypadków, kod 0. Dowód `po-editmode.log`.
- Następny krok: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Width 1920 -Height 1080` i próba buildu gracza w tym samym slocie heavy.

- DrivingLab High clear i overcast po zmianie zwróciły kod 1. Stosy mają tę samą pustą referencję danych pojazdu co na bazie. Cztery wywołania wygenerowały 0 PNG.
- Następny krok: dokończyć `Unity.exe -batchmode -buildTarget Win64 -buildWindows64Player <tymczasowy>/Kamion.exe` pod trwającym slotem heavy.

- Build Win64 z grafiką zatrzymany po 607 s bez wpisu po otwarciu Boot. Skrypty playera zdążyły się skompilować. Przywrócono ustawienia po efektach ubocznych Unity, a wygenerowane pliki z metadanymi przeniesiono do katalogu tymczasowego próby.
- Następny krok: `Unity.exe -batchmode -nographics -buildTarget Win64 -buildWindows64Player <tymczasowy>/Kamion.exe` pod slotem heavy.

- Wznowienie. Scalono main 9eadcb402 do d97c402d4. Brak zmian w PcSettings i DrivingLab względem WIP.
- Następny krok pod slotem heavy `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter PcSettingsTests`.

- Po scaleniu EditMode 36/36 i GIS 77/77 w 97,77 s (GIS). Slot zwolniony.
- Następny krok pod slotem heavy `Unity.exe -batchmode -nographics -buildTarget Win64 -buildWindows64Player <temp>/Kamion.exe`.

- Build Win64 z -nographics zakończony kodem 0, przywrócono ProjectSettings.asset. Slot zwolniony.
- Następny krok na kopii z izolowanym profilem `Kamion.exe -ui_settings_tab 0 -screen-fullscreen 0`.

- Win64 Boot, PID 27136 przerwany w dialogu przy 15 s. 1280×720 → 1176×664 → restart 1280×720. Limit 60 → 75 → 75. Obejrzano boot.png i restart.png.
- Następny krok na kopii `Kamion.exe -scene DrivingLab -tier High -shot_t 5 -quit_t 12`.

- DrivingLab Win64 High przerwał inicjalizację pojazdu, obejrzano lab.png. Raport końcowy w WYNIKI.md. Pauza i pogoda UNVERIFIED.
- Następny krok dla lidera na kompletnym projekcie pod slotem heavy `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Width 1920 -Height 1080`, potem overcast.
