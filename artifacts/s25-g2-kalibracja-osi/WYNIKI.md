# B-191 · Skręt i wspólna oś pedałów

Gałąź codex-g2-kalibracja-osi-s25, baza c7ffdd4826ddc5b4e5b09bd65ab3626302a5ba0d. Pomiar 64fa6fbe7, regresja 89c997b7f, testowany HEAD a2cc05ec1.

Jedyna zmiana w grze to game/Assets/_Project/Tests/EditMode/PcWheelDataTests.cs. Pokrycie B-191 wzrosło z 0 do 5 przypadków parametrycznych. Nie wykazano usterki dla badanych danych. WheelAxis.cs i WheelSettings.cs bez zmian.

## Pomiary

Przed i po zmianie bezpośrednio w .NET wykonano Sanitize, Steer i SplitCombined na kodzie WheelAxis.cs. before.csv i after.csv zawierają po 50 identycznych próbek, bez równoczesnego gazu i hamulca. Dane syntetyczne WORKING_VALUE. Wejście w CSV oznacza kolejno lewy koniec, środek, prawy koniec i dwie martwe strefy.

| Wejście | invert | surowe próbki | skręt przed i po | gaz | hamulec |
|---|---|---|---|---|---|
| -1 / 0,25 / 1 / 0 / 0 | nie | -1 / 0,25 / 1 | -1 / 0 / 1 | 0 / 0 / 1 | 1 / 0 / 0 |
| -1 / 0,25 / 1 / 0 / 0 | tak | -1 / 0,25 / 1 | 1 / 0 / -1 | 1 / 0 / 0 | 0 / 0 / 1 |
| 1 / 0,25 / -1 / 0 / 0 | nie | 1 / 0,25 / -1 | -1 / 0 / 1 | 0 / 0 / 1 | 1 / 0 / 0 |
| 0 / 0 / 0 / 0,5 / 0,5 | nie | 0 / 0,5 / 1 | -1 / 0 / 1 | 0 / 0 / 1 | 1 / 0 / 0 |
| -1 / 2 / 1 / -1 / 2 | nie | -1 / 0 / 1 | -1 / 0 / 1 | 0 / 0 / 1 | 1 / 0 / 0 |
| 1 / -2 / -1 / 2 / -1 | tak | 1 / 0 / -1 | 1 / 0 / -1 | 1 / 0 / 0 | 0 / 0 / 1 |

Sanitize rozszerza równe końce o jednostkę. Steer używa połowy zakresu dla środka na końcu lub poza zakresem. To zastępstwo przy obliczeniu, pole rawCentre pozostaje w zapisie. Zakres skrętu od −1 do 1, pedałów od 0 do 1.

## Weryfikacja

Unity 6000.3.28f1 EditMode Win64, filtr Game.Tests.PcWheelDataTests, kod wyjścia 0. Wynik 12/12, 0 pominiętych. Próba funkcjonalna po zmianie sprawdza WheelSettings.FromJson dla skrętu i WheelProfiles.FromJson dla osi sprzężonej. Pięć konfiguracji × dwa kierunki × pięć próbek × dwa cykle JSON daje 100 porównań trójek z oczekiwanymi wartościami. Drugi zapis zachował wyniki. Dowody edit.xml i wyciąg nunit.log. Po opóźnionym zapisie Unity w edit.log zachowano wyciąg dotyczący uruchomienia testów. Cztery wskazane bramki GIS przez wgpy.cmd, 77/77 w 75,76 s, gis.log.

UNVERIFIED — osobny odtwarzacz Win64, sprzęt HID oraz PNG High clear i overcast przed i po. Brakuje Tractor4x2_TRAKT.prefab w tym worktree. Odbiór wizualny i sprzętowy po stronie lidera na kompletnym projekcie. Po sprawdzeniu PHONE_RUN następna komenda dla lidera to:

    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kalibracja-osi

Po próbach w finally wykonać tę samą komendę z -Release zamiast -Acquire.
