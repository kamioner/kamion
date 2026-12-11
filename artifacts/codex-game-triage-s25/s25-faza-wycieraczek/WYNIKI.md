# B-181 · Równy cykl wycieraczek

- Gałąź `codex-g-faza-wycieraczek-s25`, baza `fc8c85a75`, zmiana zegara `a8536e0e4`.
- `WiperDrive.cs` rozlicza cały dodatni krok od uruchomienia, także przez kolejne parkowania i przerwy. Zmiana biegu obowiązuje od następnego cyklu, Off kończy aktywny cykl. Tolerancja granicy wynosi 1 µs. Zegar zachowuje ujemną różnicę po rozpoznaniu granicy, więc kolejne przejścia nie dodają czasu. `CabMechanismsTests.cs` sprawdza fazę, tryb, okres, starty i parkowania w tolerancji próby 2 × 10⁻⁶.
- Sonda .NET skompilowała produkcyjny plik z atrapami typów geometrii Unity. W próbie B-181 pierwszy krok 10 ms uruchamia Fast, po czym następują 48 par kroków po 125/125 ms albo 62,5/187,5 ms. Porównanie następuje po 12,01 s od wyboru trybu. [Próba przed](proba-przed.log) · [Próba po](proba-po.log)

| Próba | Przed | Po |
| --- | --- | --- |
| Fast, 125/125 ms | faza 0,78125 · 14 startów / 13 parkowań | faza 0,012499776 · 16 / 15 |
| Fast, 62,5/187,5 ms | faza 0,859375 · 14 / 13 | faza 0,012499776 · 16 / 15 |
| Fast, dokładnie jeden okres | faza 0 · 1 / 0 | faza 0 · 2 / 1 · wiek parkowania 0 s |
| Intermittent, jeden krok 8 s | faza 0 · 1 / 0 | faza 0,6666664 · 3 / 2 · wiek parkowania 3,1999998 s |
| Off od połowy Fast, 1 s po wyłączeniu | faza 0 · 1 / 1 · wiek parkowania 0,19999999 s | faza 0 · 1 / 1 · wiek parkowania 0,6 s |
| Fast, nominalne 12 s przy 50 Hz i 60 Hz | faza 0,62500006 i 0,6875002 · po 14 parkowań | faza 0 i 0,00000055879354 · po 15 parkowań |
| Slow, nominalne 12 s przy 50 Hz i 60 Hz | faza 0,83333296 i 0,86111087 · po 9 parkowań | faza 0 i 0,00000012417634 · po 10 parkowań |

- Pióra i maska odczytują stan końca klatki. Maska dostaje także okres zakończonego suwu i czas od ostatniego parkowania. Audio czyta różnice liczników, więc odtwarza najwyżej jeden motor i jeden stuk przy aktualizacji, także gdy sonda przekroczyła kilka cykli. DrivingLab ogranicza `Time.deltaTime` do 0,1 s. W aktualizacji z jednym parkowaniem i bezzwłocznym startem kontroler zleca start i stuk do osobnych źródeł, w tej kolejności.
- Dotychczasowy runner audio eksportuje fazę końca próbki jako fazę zdarzenia. Audyt przy bazie zwraca 0, po zmianie zwraca 1, bo pierwszy start Intermittent w próbce 1 ms ma fazę 0,000833333. Do dostosowania eksport znaczników startu i parkowania do faktycznego momentu przekroczenia granicy. [Ślad runnera i audytu](audio-runner.log)
- EditMode Win64 `CabMechanismsTests` 27/27. Cztery bramki budżetowe GIS 77/77 w 131,58 s. **Integracja DrivingLab UNVERIFIED.** Wszystkie cztery próby VQA PC High clear/overcast przed i po zatrzymały się na braku prefabu `Tractor4x2_TRAKT`. Konfiguracja obejmowała `cab-driver,truck-front`, stałe kadry i FOV, 960 × 540, `rq_wet=1` i fazy obu przebiegów po 12,01 s. Brak PNG do obejrzenia. PlayMode 0/3 zatrzymał się na inicjalizacji tego samego pojazdu. Maska w ruchu i odsłuch w playerze czekają na odbiór. Po zapełnieniu D: cache Unity skopiowano na C: i podłączono w worktree, z zachowaniem oryginału. [EditMode](editmode.log) · [GIS](budzety-gis.log) · [VQA przed](visual-before.log) · [VQA po](visual-after.log) · [PlayMode](playmode.log)
- Lider przygotowuje prefab przez `Game.Editor.Setup.TruckAssetBuilder.BuildBatch` w środowisku integracji pod slotem heavy. Po imporcie powtarza VQA z parametrami w logach, próbę mokrej szyby i odsłuch stuku oraz `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter CabMechanismsPlayModeTests`. Próba PlayMode maski zawiera dodatkowy krok rozruchowy 10 ms, który trzeba uwzględnić w oczekiwanej fazie. Kafle do odświeżenia · brak.
