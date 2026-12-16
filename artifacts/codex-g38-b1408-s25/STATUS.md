1. Baza WORKING_VALUE, FuelQuote rozlicza pierwsze 5 l za 20 PLN. HEAD febbc8e81 zawiera a2b6e13f4.
Dalej: Get-Content game/Assets/_Project/Gameplay/RefuelVolume.cs
2. FuelPlanReplay zatrzymał się przed odcinkiem 2 z 8 l, brak 1 l, koszt 20 PLN (WORKING_VALUE).
Dalej: dotnet run --project artifacts/codex-g38-b1408-s25/proba
3. Próba .NET przeszła, dodano 7 testów EditMode bez uruchamiania Unity.
Dalej: git diff --check febbc8e81
4. Raport gotowy, GUID unikalne, git diff --check czysty. Unity UNVERIFIED.
Dalej dla lidera przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
