# B-183 · Status

- Baza startowa gałęzi: `fc8c85a75` (triage: `1fae0ade2`). Odczytano kontrakt i ADR-y. W tej bazie odczyt tarcia nie zależy od sygnału pogody. W worktree nie ma zaimportowanego świata regionu.
- Następnie: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.

- Odtworzenie ścieżki kodu na SHA bazowym: dla wilgotności 0 / 1 / 0,5 / 0 skala oznaczonego suchego asfaltu ma stale 1,00. Fixture B-183: 11 zaliczonych prób offline.
- W toku pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests`, następnie VQA High DrivingLab.

- Pierwsze uruchomienia bazowe EditMode i VQA: Package Manager zakończył Unity kodem 1 (ENOSPC na D:). Dodano próbę hamowania zestawu ze stałymi wejściami.
- Ponowienie po odzyskaniu miejsca: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.

- W logach bazowych wykryto ENOSPC podczas rozwiązywania pakietów, na rzeczywistej ścieżce worktree na D:. W zapisanym wyciągu jest przyczyna zakończenia obu procesów Unity.
- Następnie: po zakończeniu bramek GIS `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.

- Cztery bramki budżetowe GIS: 77 zaliczonych, 0 błędów. Na D: zwolniło się miejsce, trwa ponowienie prób bazowych.
- Następnie: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Cameras lab-surfaces,lab-straight,cab-driver` pod slotem heavy.

- W Unity odtworzono bazę: zmiany wilgotności 0 / 1 / 0,5 / 0 dały stale 1,00 na oznaczonym suchym asfalcie. Mokry asfalt, żwir i brak znacznika zaliczone. Próba hamowania wymagała jawnego Initialize ciągnika w EditMode i została poprawiona.
- Następnie: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter BrakeOnTaggedAsphalt_RecordsCombinationContacts` pod slotem heavy, po bazowym VQA.

- VQA bazowe High clear zakończyło się przed renderem. DrivingLab ma brakujący prefab Traktor4x2_TRAKT oraz puste dane w zastępczym obiekcie. Region nie jest zaimportowany. VQA pozostaje UNVERIFIED.
- Następnie: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter BrakeOnTaggedAsphalt_RecordsCombinationContacts` pod slotem heavy.

- Bazowe hamowanie po poprawieniu testu: 1 próba zaliczona i oczekiwany błąd mokrego asfaltu. Obie drogi i odczyty poszczególnych kół zapisano w baseline-brake.log.
- Następnie: po połączeniu sygnału pogody z kontaktem uruchomić `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.

- Game.Core przechowuje bieżącą wilgotność drogi. Kontakt interpoluje skalę oznaczonego suchego asfaltu po odczycie właściwości z cache. Dodano sprawdzenie resetu przy zamknięciu sceny.
- Następnie: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.

- W zapisanych wyciągach z logów usunięto końcowe białe znaki. Końcowy EditMode czeka w kolejce slotu heavy.
- Następnie: odczytać wynik `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` i zapisać porównanie w WYNIKI.md.

- Końcowy EditMode Win64: 15 zaliczonych, 0 błędów, 1 pominięty (brak importu dk65-07). Hamowanie przy rq_wet=1: 40,95 m przed i 56,58 m po. Slot heavy zwolniony. Raport i dowody skopiowane do artifacts/s25-mokry-asfalt.
- Następnie dla lidera na kompletnym imporcie pod slotem heavy: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras lab-surfaces,lab-straight,cab-driver -OutputDir <katalog-fazy>`. Macierz pogód i region w WYNIKI.md.
