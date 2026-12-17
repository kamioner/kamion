Baza d3589a9100 zawiera 56bd151e3, CargoFit bez zmian. Próba bazowa przeszła, przed.log zawiera trzy werdykty.
Dalej po dodaniu PalletZoneLoad i asercji: dotnet run --project artifacts/codex-g40-b1608-s25/proba
PalletZoneLoad i kopia w obj skompilowane bez błędów i ostrzeżeń. Dokładne ułamki kg, walidacja geometrii.
Dalej po dodaniu prób: dotnet run --project artifacts/codex-g40-b1608-s25/proba
Próba .NET 5/5 PASS, 100 + 300 = 400 kg. Zapisano równoważne testy NUnit bez uruchamiania.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Budżety 77 PASS. GUID unikalne. WYNIKI.md gotowy, Unity UNVERIFIED do odbioru fali.
Lider przy zbiorczym odbiorze po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
