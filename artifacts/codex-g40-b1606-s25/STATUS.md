B-1606. Start d3589a9100 zawiera 56bd151e3. CargoFit zwrócił trzy różne werdykty, bez masy (przed.log).
Dalej po dodaniu obliczeń i asercji: dotnet run --project artifacts/codex-g40-b1606-s25/proba
Próba .NET przeszła 20 przypadków. Wynik partii 1030 kg, zapas −30 kg, ID B (WORKING_VALUE).
Dalej po zapisaniu NUnit: git diff --cached --check
Dodano testy NUnit EditMode i dwa GUID. Unity UNVERIFIED (D107).
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
GIS 77/77 PASS, raport WYNIKI.md gotowy. Lider przy odbiorze fali po zajęciu slotu:
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
