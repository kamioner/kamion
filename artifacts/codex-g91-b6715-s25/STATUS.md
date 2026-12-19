B-6715: sprawdzono D102-D107, S86, CargoFit i SDK. Brak modelu i testów na bazie 06b961b.
Następnie: New-Item game/Assets/_Project/Gameplay/BowlingRackDeposit.cs -ItemType File
Model z saldem otwarcia, zwrotami i kontrolą przepełnienia. Kompilacja w build.log.
Następnie: New-Item game/Assets/_Project/Tests/EditMode/B6715Tests.cs -ItemType File
Przygotowano 7 przypadków NUnit. Unity UNVERIFIED.
Następnie: Copy-Item game/Assets/_Project/Tests/EditMode/B6715Tests.cs artifacts/codex-g91-b6715-s25/proba
Offline 7/7, 50/50, GIS 77/77. Raport WYNIKI.md. Odbiór Unity po stronie lidera.
Następnie (lider, zbiorczo po zajęciu slotu): pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
Usunięto pusty wiersz końcowy projektu próby.
Kontrola: git diff --check 06b961b HEAD
