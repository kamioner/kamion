# B-1502 | codex-g39-b1502-s25
Baza febbc8e81 bez S34, zakres według karty. Dane prób WORKING_VALUE, metry i radiany.
`dotnet run --project artifacts/codex-g39-b1502-s25/proba` — SDK 10.0.404, 13 przypadków PASS.
proba/proba.csproj kopiuje DockEnvelope.cs i DockCenterCorrection.cs do obj. Program.cs wykonuje asercje. Bez atrap silnika i bez zależności Unity.
przed.log i po.log zawierają wejścia i wyniki. Z 7 ustawień Fits akceptował 1, po korektach 5.
Rampa 4 × 10, naczepa 2 × 6 w (3, −4) wymaga (−2, +2). Szerokość 5 daje NoSpace, yaw π/2 daje WrongDirection. Oba bez wektora.
Tolerancja 0,25 na każdą krawędź pozwala zmieścić szerokość 4,5 po ruchu (+2, 0). Sprawdzono też obrót rampy, narożniki, braki i błędne dane.
Rzut środka na przedziały wynikające z narożników daje minimum. Przy błędzie zaokrąglenia próby minimalnie zawężają przedziały. Bez potwierdzenia Fits wynik PrecisionLimit nie proponuje ruchu. Gałąź PrecisionLimit nie była osobno testowana.
Nowe pliki pod game/Assets/_Project to Gameplay/DockCenterCorrection.cs i Tests/EditMode/B1502Tests.cs wraz z .meta. Pozostałe pliki to próba, STATUS.md, raport i logi w katalogu zadania.
Budżety GIS — 77 passed in 133.47s, budzety.log, polecenie w STATUS.md.
Unity, NUnit EditMode i visual-qa UNVERIFIED (D107). Bez zmian widoków, scen i zapisu. Lider uruchamia EditMode przy odbiorze fali.
