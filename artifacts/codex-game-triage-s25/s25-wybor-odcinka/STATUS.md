# B-216 · status

- Baza worktree `48a16e20fd73b1d8ef07158a6e3c6cee156b8a2c`. Aktualny przy rozpoczęciu `main` miał identyczne trzy pliki zakresu. Próba .NET uruchomiła fragmenty BootMenu na danych A1–A3 i B1–B3. Powroty prowadzą na A1/B1 i wymagają łącznie 2 dodatkowych zmian odcinka przy zawijaniu.
- Następny krok. `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-wybor-odcinka`.

- Oba zakresy #12 rozwiązane z aktualnego katalogu (68/81). Starty Starosielce i S8-07 są w obu zakresach, DW678-01 jest tylko w zakresie 81. Trwa bazowy przebieg Unity po pierwszym odtworzeniu Library.
- Następny krok. `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting overcast -Cameras cab-driver -Width 1920 -Height 1080 -OutputDir artifacts/codex-game-triage-s25/s25-wybor-odcinka/przed-overcast`.

- VQA DrivingLab High, `cab-driver` 1920×1080, clear i overcast. Obie próby zakończyły się wyjątkiem w `PlaceVehiclesForPreview` po zgłoszeniu brakującego prefabu `Tractor4x2_TRAKT`. Zestaw jazdy `UNVERIFIED`. Przygotowuję kontrolę High na dostępnej scenie Boot.
- Następny krok. `pwsh scripts/visual-qa.ps1 -Scene Boot -Pc -BuildTarget Win64 -Tier High -Lighting clear -Cameras boot-eye-level -Width 1920 -Height 1080`.

- Dodano regresje EditMode i PlayMode oraz próbę 68/81 z wirtualną klawiaturą i padem. Kompilację roboczych zmian sprawdzono na referencjach Unity z worktree.
- Następny krok po bazowej VQA Boot. `git diff -- game/Assets/_Project/UI/BootMenu.cs` po wprowadzeniu pamięci ID i przed kolejnym commitem.

- Boot zapamiętuje ostatni oglądany ID w każdej grupie. Po zniknięciu ID wybiera pierwszy dostępny start w grupie lub pierwszy wpis, jeśli żaden start nie jest dostępny. Próba .NET z kodem przed i po dała 58/58 asercji. Powroty A1/B1 → A3/B3, dodatkowe ruchy z zawijaniem 2 → 0.
- Następny krok. `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RegionSelectTests`.

- Poprawka jest w `3166b9aaa`. BootMenu.cs w plikach roboczych ma chwilowo zawartość `48a16e20f` na czas próby bazowej Boot. Proces czeka w kolejce slotu heavy.
- Następny krok po zwolnieniu slotu przez próbę bazową. `git restore --source 3166b9aaa --worktree -- game/Assets/_Project/UI/BootMenu.cs`.

- Bazowa kamera Boot `boot-eye-level` dała dwie czytelne klatki 1920×1080 High. Obejrzano obie. Widoczne szachownica, bryły wzorcowe i cienie. Scena kontrolna Boot nie pokazuje menu ani miejsca startu jazdy. Przywrócono poprawiony BootMenu oraz bazowe QualitySettings.
- Następny krok. `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter StartMenuFlowTests`.

- Wznowienie po scaleniu main w 32d204004. Bramki GIS w budzety.log. Dalej: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter StartMenuFlowTests

- Po utracie fokusu w batchmode fixture przekazuje stan urządzeń do zdarzeń uGUI. Dalej: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RegionSelectTests

- PlayMode 8/9, wyjątek DrivingLab. Boot High identyczny SHA256 przed/po. Odczyt ścieżki po przeładowaniu domeny. Dalej: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RegionSelectTests

- Obejrzano 8 PNG menu i oba kadry po zmianie. EditMode 24/25, PlayMode 8/9, GIS 77/77. Raport WYNIKI.md. Dalej na pełnym imporcie pod slotem heavy: pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter StartMenuFlowTests
