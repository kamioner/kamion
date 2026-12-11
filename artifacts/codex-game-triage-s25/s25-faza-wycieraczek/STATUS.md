# B-181 · status

- Baza uruchomionego przez lidera worktree to `fc8c85a75`. Sonda .NET z plikiem produkcyjnym odtworzyła po wspólnym starcie fazy Fast 0,78125 oraz 0,859375 i po 13 parkowań. Zapis wejść i pozostałych prób w `proba-przed.log`.
- Następny krok. Dokończyć `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear|overcast` pod slotem heavy, następnie zmienić zegar w `game/Assets/_Project/Vehicle/Runtime/WiperDrive.cs`.

- Dodano próby EditMode dla obu rozkładów B-181, nominalnych 50/60 Hz, dokładnej granicy, długiego kroku przez kolejne przerwy oraz Off. Asercje dla przełączenia biegu i historii maski używają czasu od włączenia. Tolerancja porównania próbek to 2 × 10⁻⁶.
- Następny krok po zakończeniu bazowych ujęć. Zmienić `WiperDrive.Step` i wykonać `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter CabMechanismsTests`.

- Pierwsze uruchomienie Unity zgłosiło CS0103 w nowej telemetrii testowej. Zakwalifikowano `System.FormattableString`. Zegar produkcyjny nadal odpowiada bazie.
- Następny krok. Ponowić `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear|overcast` z fazami bazowymi zmierzonymi po 12,01 s.

- Zegar rozlicza cały krok, a przejścia rozpoznaje z tolerancją 1 µs. Sonda .NET po 12,01 s dała fazę 0,012499776 i 15 parkowań dla obu rozkładów Fast. Po nominalnych 12 s Fast osiągnął 15 parkowań także przy 50 Hz, 60 Hz i jednym kroku.
- Druga próba bazowych renderów zakończyła się błędem dysku D: (Win32 IO 112). Skopiowano wyłącznie lokalny cache Library do katalogu tymczasowego na C: i podłączono go w tym worktree. Oryginał zachowano w ignorowanym `game/obj/B181LibraryBackup`.
- Następny krok. Odtworzyć na czas VQA sam plik `git restore --source fc8c85a75 --worktree -- game/Assets/_Project/Vehicle/Runtime/WiperDrive.cs`, uruchomić VQA High w obu pogodach i przywrócić plik z HEAD.

- Sprawdzono kontrakt dźwięku. Odbiornik porównuje migawki liczników i może zagrać najwyżej jeden start i jeden stuk na aktualizację. Dotychczasowy runner próbuje zapisać fazę końca próbki jako fazę zdarzenia. W próbie 1 ms audyt odrzuca pierwszy start (0,000833333 zamiast 0).
- Następny krok po bazowym VQA. `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter CabMechanismsTests` i próba PlayMode kabiny pod slotem heavy.

- Bazowe PC High clear i overcast przerwały VQA przed renderem. DrivingLab wskazuje brak prefabu Tractor4x2_TRAKT (GUID 4cd4c98f4f348194ea87e419fbf570d6). Ślad stack trace w visual-before.log. Ten sam audyt audio zalicza bazowy ślad.
- Następny krok. pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter CabMechanismsTests, potem VQA po zmianie oraz testy PlayMode i GIS pod slotem heavy.

- Odbiór EditMode Win64. EditMode: 27 total, 27 passed, 0 failed, 0 inconclusive, 0 skipped (Passed), unity exit 0 -> C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g-faza-wycieraczek-s25\artifacts\codex-game-triage-s25\s25-faza-wycieraczek\tests\editmode-20261211-101525.xml. Szczegóły w editmode.log.
- Następny krok. pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear|overcast.

- Wykonano próby VQA po zmianie dla obu oświetleń. Kod i ścieżka w visual-after.log.
- Następny krok. pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter CabMechanismsPlayModeTests.

- Próba DrivingLab. PlayMode: 3 total, 0 passed, 3 failed, 0 inconclusive, 0 skipped (Failed(Child)), unity exit 2 -> C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g-faza-wycieraczek-s25\artifacts\codex-game-triage-s25\s25-faza-wycieraczek\tests\playmode-20261211-101942.xml. Szczegóły w playmode.log.
- Następny krok. & $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.

- Testy czterech bramek GIS. Kod 0 i podsumowanie w budzety-gis.log.
- Następny krok. git diff --check fc8c85a75 i porównanie dostępnych PNG przed zapisaniem WYNIKI.md.

- Końcowa kontrola. EditMode 27/27, GIS 77/77. VQA High przed i po oraz PlayMode mają status UNVERIFIED z powodu brakującego prefabu TRAKT. Ani VQA clear, ani overcast nie zapisały PNG. Potwierdzono brak zmian poza zakresem w git.
- Następny krok lidera po przygotowaniu prefabu. pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter CabMechanismsPlayModeTests. Parametry powtórki VQA i uwagi do audytu audio w WYNIKI.md.
