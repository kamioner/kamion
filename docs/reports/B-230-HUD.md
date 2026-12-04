# B-230 · odbiór kontrolek ostrzeżeń HUD

Geometria z `HudScaleModel.Solve` i `DesktopHudLayout.Solve` przechodzi odbiór offline. `HudWarnings.Collect` zwraca oczekiwane etykiety, również przy zapełnieniu trzech miejsc. Czytelność w playerze Windows ma status `UNVERIFIED`.

## Pomiar offline

```powershell
dotnet test tools/hud-runner/Tests/HudTests.csproj --filter FullyQualifiedName~DesktopTelltalesB230Tests --logger 'console;verbosity=detailed'
```

Rozmiar 640×360 to dolna granica zaakceptowana przez `PcSettingsData.Sanitize` i `WORKING_VALUE` z [ADR 0270](../adr/0270-menu-ustawien-pc.md). Na Windows trzeba potwierdzić faktyczny rozmiar obszaru klienta po uruchomieniu. Próba przyjmuje 96 DPI, pełny obszar okna i oba lusterka główne. Sprawdzono cztery tryby HUD i układy dwóch oraz trzech kafli. Wszystkie współrzędne są w pikselach od lewego dolnego rogu, w kolejności `(x, y, szerokość, wysokość)`.

| Okno | Skala | Px/j. | Rząd samych ostrzeżeń | X lewej i prawej strzałki (slot) | X etykiet przy 2 kaflach | X etykiet przy 3 kaflach | Pole jednej etykiety | Nominalny rozmiar tekstu |
| --- | ---: | ---: | --- | --- | --- | --- | --- | --- |
| 1280×720 | 80% | 0,6000 | (424,00 / 19,20 / 432,00 / 31,20) | 424,00 / 817,60 | 533,20 / 648,40 | 475,60 / 590,80 / 706,00 | 98,40×31,20 | 9,60–12,00 px |
| 1280×720 | 140% | 0,6667 | (400,00 / 21,33 / 480,00 / 34,67) | 400,00 / 837,33 | 521,33 / 649,33 | 457,33 / 585,33 / 713,33 | 109,33×34,67 | 10,67–13,33 px |
| 640×360 | 80% | 0,3333 | (200,00 / 10,67 / 240,00 / 17,33) | 200,00 / 418,67 | 260,67 / 324,67 | 228,67 / 292,67 / 356,67 | 54,67×17,33 | 5,33–6,67 px |
| 640×360 | 140% | 0,3333 | (200,00 / 10,67 / 240,00 / 17,33) | 200,00 / 418,67 | 260,67 / 324,67 | 228,67 / 292,67 / 356,67 | 54,67×17,33 | 5,33–6,67 px |

Pola etykiet i sloty strzałek zaczynają się na tej samej wysokości co rząd. Wysokość slotu jest równa wysokości rzędu, a jego szerokość to 64 jednostki razy Px/j. Ikona 36×30 jednostek jest wycentrowana w slocie. Pola etykiet wynikają z geometrii `BuildDesktop` i `RefreshDesktop`. Nominalny rozmiar tekstu wynika z zakresu 16–20 jednostek `best fit`. Log testu drukuje też przesunięcia dla paska i obu trybów rozszerzonych. Przy 640×360 oba ustawienia ogranicza minimalne 1080 jednostek wysokości płótna. [ADR 0283](../adr/0283-hud-menu-lusterka-pc-redesign.md)

## Próba Windows po publikacji #12

1. W `DrivingLab`, PC High, ustaw kamerę kabiny, HUD „tylko ostrzeżenia” i tryb okna. Sprawdź 1280×720 i 640×360 przy 80% i 140%, w `clear` oraz `overcast`. Odczytaj rzeczywistą szerokość i wysokość z `Screen.width` i `Screen.height` lub z pełnego PNG obszaru klienta. Zapisz skalę HUD, DPI i wersję buildu obok PNG. Powtórz z paskiem oraz w trybach rozszerzonych, jeśli układ w playerze odbiega od pomiarów offline.
2. Na postoju włącz hamulec postojowy i kierunkowskaz. Przygotuj niskie ciśnienie na pojeździe bez podpiętej naczepy, np. w scenariuszu testowym przez `VehicleBody.Model.Air.Charge(0)` i krok fizyki z wyłączonym silnikiem. Przy aktywnej fazie lewego kierunkowskazu oczekiwany porządek to zielona strzałka z lewej, `NISKIE CIŚNIENIE`, `POSTOJOWY`. W fazie zgaszonej oba napisy pozostają. Powtórz dla prawej strzałki po przeciwnej stronie. W scenariuszu bez ciśnienia potwierdź `Air.LowPressureWarning` i stan hamulca z modelu.
3. Włącz symulację usterki ABS w panelu laboratorium i zamknij panel. `USTERKA ABS` ma zająć trzecie miejsce, a migacz nadal działać. W osobnej próbie wymuś próbę ruszenia na postojowym i awaryjne hamowanie podpiętej naczepy. Kolejność to `ZWOLNIJ POSTOJOWY`, `NISKIE CIŚNIENIE`, `HAMOWANIE NACZEPY`. Po usunięciu przyczyn sprawdź wygaszenie właściwych miejsc.
4. W każdej kombinacji zapisz PNG w obu fazach migacza, z tej samej kamery. **PASS** wymaga, by na PNG w skali 1:1 dało się odczytać wszystkie oczekiwane etykiety, włącznie z polskimi znakami, oraz rozpoznać kierunek strzałki. Zawinięcie tekstu mieści się w polu etykiety. Ucięty lub zasłonięty znak, brak oczekiwanego napisu, przemieszczenie napisów między fazami albo brak widocznej zmiany stanu strzałki oznacza **FAIL**. Zapisz konkretną etykietę, fazę, rozmiar okna i skalę przy błędzie.

Do kontroli statycznego `POSTOJOWY` można użyć `KAMION_QA_PARK=1` oraz `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras cab-view-b-fov70-hud -Pc -Tier High -BuildTarget Win64 -Width 640 -Height 360 -Lighting overcast -OutputDir artifacts/codex-b230-s25/replay/640-overcast` z analogicznym przebiegiem `clear`. Skrypt zajmuje się kadrem, a pełna próba dwóch faz wymaga żywego pojazdu. Przed Unity sprawdź `PHONE_RUN` i zajmij `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-b230-s25-qa`. Po kontroli zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner codex-b230-s25-qa`.
