Baza d3589a9100 zawiera 56bd151e3. CargoFit zwrócił te same werdykty dla trzech kolejności (przed.txt).
Następnie po implementacji wykonaj `Copy-Item game/Assets/_Project/Gameplay/PalletDropConflicts.cs artifacts/codex-g40-b1612-s25/proba`.

Dodano grupowanie i walidację. Kompilacja kopii w SDK 10.0.404 bez błędów i ostrzeżeń.
Następnie po dodaniu asercji wykonaj `dotnet run --project artifacts/codex-g40-b1612-s25/proba`.

36 asercji .NET przeszło, napisano dwa testy EditMode. GUID bez kolizji.
Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

77 testów budżetowych przeszło, kopie zgodne, raport WYNIKI.md gotowy. Unity UNVERIFIED.
Następnie lider w ramach odbioru fali po zajęciu slotu wykona `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
