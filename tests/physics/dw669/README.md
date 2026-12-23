# DW669 — końcówka etap2-powrot

Trasa testowa dla kopii profil23 z codex-petla-odbior3-s25. Pierwszy wiersz zachowuje jeden punkt startowy GPS w formacie drive27. Pozostałe wiersze to lokalne X Z w metrach, od bramy wokół małego budynku do najazdu na dok od północnego wschodu. Nie używać jako trasy użytkownika. Na tym kaflu część manewru prowadzi po terenie bez utwardzenia.

## Parametry sterownika testowego (WORKING_VALUE)

- Do 53 m postępu ustaw TargetSpeedKmh 14, MinLookAhead 10 m. Samo podniesienie celu z 10 do 14 wystarczyło na niezmienionym drive27 do przejścia przez 41,73 m przy domyślnym MaxLateralAccel.
- Pełny przejazd z wypłatą używał MaxLateralAccel 2,4 m/s² przez całą próbę. Po 53 m ustaw TargetSpeedKmh 11, MinLookAhead 6 m.
- Po Finished zaciągnij postojowy i czekaj na aktywny przycisk. Sam upływ trzech sekund nie zapewnia bezruchu obu ciał.
- Sprawdź Ready, Potwierdź rozładunek, Unloaded, jeden wpis z wypłatą i saldo po ponownym otwarciu. Nie uznawaj samego zakończenia testu jazdy za rozliczenie.

## Odtworzenie w PlayMode

W prywatnym worktree z zaimportowaną sceną Low DW669 użyj tymczasowej sondy replay.diff z artefaktów codex-kontakt-plac-s25. ODB3_PROFILE wskazuje świeżą kopię profil23, ODB3_PATH wskazuje pełną ścieżkę do etap2-powrot.txt. Uruchom pod slotem heavy polecenie `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter KontaktDW`. W nowym procesie powtórz z CHECK_PAID=1 i tą samą kopią profilu. Wycofaj wyłącznie łatę sondy. Próba inicjalizuje ostatni kafel oraz odczytuje checkpoint przez DeliveryResumeAdapter. Pełny start z menu i streaming poprzednich odcinków wymagają oddzielnej próby w playerze.
