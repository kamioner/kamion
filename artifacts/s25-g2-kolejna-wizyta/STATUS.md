1. Baza 49e99845a. Pomiar metod C# potwierdza C -> B = 1/C. Dalej: pwsh artifacts/s25-g2-kolejna-wizyta/probe.ps1 po poprawce.
2. Dodano 6 przypadków PlayMode. Dalej: git diff --check po edycji NavTrip.cs.
3. Zmieniono SetCurrent. Pomiar po zmianie w after.txt. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kolejna-wizyta
4. GIS 77/77. Dalej: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.NavTripTests po uzyskaniu slotu.
5. Raport offline gotowy. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kolejna-wizyta
6. PlayMode Win64 33/33. Slot zwolniony. Odbiór lidera w pełnym projekcie po zajęciu slotu: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.NavTripTests
