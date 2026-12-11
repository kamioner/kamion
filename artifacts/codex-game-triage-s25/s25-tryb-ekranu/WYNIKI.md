# B-162 · Potwierdzanie trybu ekranu

- Gałąź `codex-g-tryb-ekranu-s25`, baza `48a16e20fd73b1d8ef07158a6e3c6cee156b8a2c`, poprawka `c180fd577`.
- `PcSettingsPanel.cs` rozstrzyga akceptację, cofnięcie, odliczanie i zamknięcie panelu. `PcSettingsRuntime.cs` trwale zapisuje tryb ekranu po akceptacji. Cofnięcie przywraca tryb, wymiary i odświeżanie zastane przed podglądem, także przy ustawieniach CLI.
- Próba dwuprocesowa z tymczasowym profilem i atrapami Unity. Wejście to zapisany `borderless` w rozdzielczości natywnej, żądane `windowed 1280×720` i zmiana limitu z 60 na 75 FPS. Na bazie restart odtwarzał `windowed 1280×720`. Po zmianie odtwarza `borderless` i utrzymuje 75 FPS. Akceptacja zapisuje `1280×720`, a cofnięcie przywraca bieżące okno `1600×900` z próby CLI. [Bazowy log](bazowy-repro.log) · [Log po zmianie](po-repro.log)
- `PcSettingsTests.cs` obejmuje odczyt pliku w trakcie podglądu i po decyzji, symulowany tryb okna oraz limit FPS. Unity EditMode Win64 **30/30 → 36/36**. [Baza](przed-editmode.log) · [Poprawka i sześć regresji](po-editmode.log)
- Cztery bramki budżetowe uruchomione przez `wgpy.cmd` dały **77/77** w 241,09 s. [Pytest](pytest.log)
- DrivingLab PC High, clear i overcast, 1920×1080, na bazie i po zmianie. **0 PNG**. Każda próba zakończyła się błędem pustej referencji `VehicleDataAsset` w `PlaceVehiclesForPreview`. Worktree nie ma też wygenerowanego prefabu ciągnika wskazanego przez scenę. Integracja obrazu **UNVERIFIED**. [Stosy przed](przed-vqa-stos.log) · [Stosy po](po-vqa-stos.log) · [Stan zależności](drivinglab-zaleznosci.log)
- Pauza DrivingLab otwiera `ControlSettingsPanel`. Podpięcie `PcSettingsPanel` w pauzie wymaga zmiany `DrivingLabBootstrap.cs` poza zakresem zadania.

## Odbiór po wznowieniu 11–12.12

Scalono main `9eadcb402` do gałęzi zadania w `d97c402d4`. Po scaleniu [EditMode 36/36](merge-editmode.log), [cztery bramki GIS 77/77 w 97,77 s](merge-pytest.log). Po [pierwszym zatrzymaniu](smoke-win64-zastoj.log) ponowny [build Win64 z -nographics](merge-build.log) zakończył się kodem 0.

**Boot Win64 PASS.** W tymczasowej kopii buildu zmieniono identyfikator firmy w app.info i globalgamemanagers na b162test93133. Log potwierdza osobny katalog profilu z kopią testowego JSON. Uruchomiono `Kamion.exe -ui_settings_tab 0` bez wymuszenia rozdzielczości. Zmieniono limit 60 → 75 FPS oraz rozdzielczość okna 1280×720 → 1176×664. Po „Zastosuj” pojawiło się pytanie „Zachować nowy tryb ekranu?” z czytelnymi przyciskami „Przywróć” i „Zachowaj”. Przy 15 s odliczania przerwano proces 27136. Plik zawierał 1280×720 i 75 FPS. Drugi proces zastosował obie te wartości. Obejrzane PNG pokazują tę samą rozdzielczość i zmianę limitu. [Przed próbą](boot.png) · [Po restarcie](restart.png) · [Log i fragment JSON](smoke.log). Oba PNG pochodzą z poprawionego buildu. Bazę kodu sprawdzono w próbie z atrapami.

**Pauza i porównanie pogody UNVERIFIED.** Dodatkowy start Win64 `-scene DrivingLab -tier High` zwrócił NullReferenceException w VehicleBody.Initialize podczas DrivingLabBootstrap.Awake. Na [zrzucie playera](lab.png) widać plac bez pojazdu i HUD-u. [Log](lab.log). Nie udało się rozpocząć jazdy ani otworzyć dialogu w pauzie.

Lider powinien na projekcie z kompletem danych pojazdu powtórzyć DrivingLab High clear i overcast przed i po oraz ustalić osobny zakres podłączenia ustawień PC w pauzie. Odtworzenie zasobów pod slotem heavy przez `pwsh scripts/build-lab.ps1 -SkipAudio -BuildTarget Win64` wykracza poza listę zapisu.
