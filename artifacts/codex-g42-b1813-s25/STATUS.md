1. Przeczytano zasady i D102–107. HEAD e2bbd0c2d zawiera bazę 36f0a0379. CargoFit bez zmian. Próba bazowa w przed.log.
Dalej po dodaniu podziału: dotnet run --project artifacts/codex-g42-b1813-s25/proba
2. Podział i próba .NET PASS, 18 954 bilanse (WORKING_VALUE). Log po.log.
Dalej po napisaniu NUnit: git diff --cached --check
3. Dodano NUnit EditMode bez uruchamiania. Sprawdzono diff i GUID.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77 PASS. Raport i logi gotowe. Unity UNVERIFIED (D107).
Dalej dla lidera po integracji i zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
