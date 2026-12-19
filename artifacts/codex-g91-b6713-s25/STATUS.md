Sprawdzono S86, D102–107 i CargoFit. Brak modelu i testów B-6713.
Następnie: Get-Content game/Assets/_Project/Gameplay/CargoFit.cs
Dodano model i meta. CargoFit blokuje przed walidacją, limit wyłączny, kolejność malejąco po czasie i ordinal po ID.
Następnie: Copy-Item game/Assets/_Project/Gameplay/*CargoFit.cs artifacts/codex-g91-b6713-s25/proba/
Dodano 15 przypadków NUnit i projekt offline z kopiami trzech plików C#.
Następnie: dotnet test artifacts/codex-g91-b6713-s25/proba --logger "console;verbosity=normal"
Offline 15/15, 28 asercji, GIS 77/77. Raport i logi zapisane. Unity UNVERIFIED.
Następnie lider przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
