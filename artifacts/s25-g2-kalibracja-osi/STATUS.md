1. Baza c7ffdd482. Brak testu obu odczytów. Pomiar .NET przed zmianą w before.csv, 50 próbek. Dalej: Get-Content game/Assets/_Project/Tests/EditMode/PcWheelDataTests.cs
2. Dodano 5 przypadków z dwoma kierunkami i dwoma odczytami. CSV po zmianie bez różnic. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kalibracja-osi
3. GIS: 77 passed in 75.76s (0:01:15). Dalej: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.PcWheelDataTests
4. Win64 EditMode 12/12, slot zwolniony. VQA UNVERIFIED, brak prefabu. Dalej na pełnym projekcie po sprawdzeniu PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kalibracja-osi
5. Uzupełniono wyciąg Unity po zapisie logu. Dalej: git status -sb
