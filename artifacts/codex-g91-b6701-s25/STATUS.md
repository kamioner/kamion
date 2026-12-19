B-6701. Przeczytano zasady, D102–107. BACKLOG-S86 nieobecny. Dodano model i metadane. Przed zmianą brak modelu i testów.
Następnie sprawdź API przed testami: Get-Content game/Assets/_Project/Gameplay/BowlingLanePairs.cs
Przygotowano 8 przypadków NUnit i kopie do kompilacji D107.
Następnie: dotnet build artifacts/codex-g91-b6701-s25/proba
Offline 69/69, budżety 77/77. Raport WYNIKI.md. Unity UNVERIFIED do odbioru fali.
Następnie lider po odbiorze: Select-String -Path <plik-XML-odbioru> -Pattern 'Game.Tests.EditMode.B6701Tests'
Powtórka lokalna: dotnet run --project artifacts/codex-g91-b6701-s25/proba
