# B-147 · STATUS

- Baza bieżącego main i gałęzi: adaa15fb6474806bfb5853d66922bebbd06eac57. Próba bazowa wywołała rzeczywiste RenameActions w .NET: pominięto LF/tab, zmieniono zagnieżdżone action i fragment uszkodzonego dokumentu. Wejścia i wyniki w bazowa-migracja.log.
- Następna komenda (pod slotem heavy): pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras cab-view-b-fov70 -Width 960 -Height 540 -OutputDir artifacts/codex-game-triage-s25/s25-zapis-przypisan/przed-clear

- Dodano trzy kopie profili, przypadek ucieczek JSON, dwa uszkodzone dokumenty i próbę F8 przez DrivingActionSet. Testy są gotowe do uruchomienia z bieżącym kodem.
- Następna komenda (pod slotem heavy): pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- Zmiana ogranicza translację do wartości action w obiektach tablicy bindings. Próba .NET: 7/7, w tym literały, zagnieżdżenie i walidacja w całości; migracja-po.log.
- Następna komenda (pod slotem heavy, po próbie bazowej): pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- Cztery bramki budżetowe uruchomione przez wgpy.cmd: 77 zaliczonych, 0 nieudanych, 188,51 s. Próba bazowa Unity zajęła slot heavy i jest w pierwszym imporcie Win64.
- Następna komenda (pod slotem heavy, po próbie bazowej): pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- Wznowienie po merge 9eadcb402 do gałęzi (5cf121ebe). Kod bazowy zgodny z adaa15fb6. XML przed zmianą 14/20, sześć porażek.
- Następna komenda pod slotem heavy jak w pierwszym wpisie, następnie -Lighting overcast.

- High przed clear i overcast przerwane w PlaceVehiclesForPreview:300. Przywrócono poprawkę z WIP po porównaniu pliku z bazą.
- Następna komenda pod slotem heavy: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- EditMode 17/20. Poprawna migracja i effectivePath, brak impulsu po QueueStateEvent. Próba InputState.Change w bieżącej klatce.
- Następna komenda pod slotem heavy: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- Przed startem testu w kolejce dodano inicjalizację kroku Input System wymaganego przez WasPressedThisFrame.
- Następna komenda: Get-Content artifacts/codex-game-triage-s25/s25-zapis-przypisan/po-editmode.log

- 17/20. F8 wciśnięty, ale bez kroku gracza WasPressedThisFrame zwraca false. Włączono aktualizacje gracza na kopii ustawień.
- Następna komenda pod slotem heavy: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- EditMode 19/20, błąd odtwarzania zniszczonego obiektu ustawień. Teraz przełączana wyłącznie flaga w pamięci. Menu 1/1, budżety 77/77. VQA po: ten sam wyjątek.
- Następna komenda pod slotem heavy: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter StartupPersistenceTests

- EditMode 20/20, menu 1/1, budżety 77/77, trzy PNG obejrzane. Jazda i VQA UNVERIFIED, szczegóły w raporcie.
- Następna komenda lidera po imporcie pod slotem heavy: pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras cab-view-b-fov70 -Width 960 -Height 540 -OutputDir artifacts/codex-game-triage-s25/s25-zapis-przypisan/odbior-clear
