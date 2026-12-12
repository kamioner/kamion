# B-147 · Migracja zapisanych przypisań

Kod i testy zaliczone. Integracja jazdy UNVERIFIED. Baza odtworzenia adaa15fb6474806bfb5853d66922bebbd06eac57, po wznowieniu merge main 9eadcb402 w 5cf121ebe. Końcowy kod dfbf0957a.

## Zakres
- game/Assets/_Project/Input/InputBindingsStore.cs sprawdza cały dokument przez UserJson i zastępuje wyłącznie wartość action w bezpośrednim obiekcie głównej tablicy bindings. Pozostałe fragmenty zachowują zapis źródłowy. Zachowano odzyskiwanie z kopią .bad.
- game/Assets/_Project/Tests/EditMode/StartupPersistenceTests.cs sprawdza kopie schematów 0, 1 i 9, LF, tabulatory, spacje, sekwencje ucieczki, pola zagnieżdżone, literały i uszkodzenia. Test używa przykładowego mapowania LegacyParkingBrake na ParkingBrake. Nie dodano fikcyjnego wpisu produkcyjnego. Test przywraca domyślnie wyłączoną flagę aktualizacji gracza w EditMode.
- STATUS.md, WYNIKI.md, logi i PNG w katalogu zadania.

## Pomiary
- StartupPersistenceTests Win64 przed 14/20, po 20/20. Sześć regresji odtworzonych na bazie. Porównanie całego tekstu po podmianie i oryginalnego pliku. F8 w kolejce wirtualnej klawiatury wywołało ToggleParkingBrake w 3/3 profilach. Wyniki w unity-wyniki.log, po-editmode.log. Próbki .NET w bazowa-migracja.log i migracja-po.log.
- PlayMode Boot_OpensKeyboardAndGamepadBindings 1/1. Obejrzano trzy PNG w menu/boot. Widoczne wejście ze Sterowania, kolumny klawiatury i zakładka pada z informacją o braku urządzenia. Menu pokazuje Spację dla postojowego. Smoke korzystał z ustawień Boot, osobne kopie profili sprawdzono w EditMode.
- Cztery bramki GIS przez wgpy.cmd przed 77/77 (188,51 s), po 77/77 (69,47 s). Logi bramki-budzetowe.log i bramki-po.log. Czasy zależą od obciążenia maszyny.
- DrivingLab PC High Win64, cab-view-b-fov70, 960 × 540, clear i overcast. Przed 0/2 i po 0/2 PNG. Każda próba kończy się NullReferenceException w DrivingLabSceneBuilder.PlaceVehiclesForPreview na data.CreateModel() w linii 300, patrz vqa.log. Brak podstaw do porównania obrazu. Scena i dane pojazdu pozostawione bez zmian.

## Odbiór lidera
Na projekcie z przypisanym lab.vehicle.Data po imporcie powtórzyć przed i po pod slotem heavy dla obu pogodowych wariantów. Sprawdzić menu i jazdę na tym samym tymczasowym profilu F8 oraz tej samej klawiaturze. Ta ciągła próba pozostaje UNVERIFIED.

    pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras cab-view-b-fov70 -Width 960 -Height 540 -OutputDir artifacts/codex-game-triage-s25/s25-zapis-przypisan/odbior-clear
