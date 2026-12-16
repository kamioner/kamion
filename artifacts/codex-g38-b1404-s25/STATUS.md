Baza a2b6e13f4, brak S33, zakres z karty. Próba CargoFit WORKING_VALUE dała dwa wskazania Refrigeration i Unknown dla indeksu 2.
Dalej po dodaniu agregacji i asercji uruchomić `dotnet run --project artifacts/codex-g38-b1404-s25/proba`.
CargoBatchCheck i próba .NET PASS. WORKING_VALUE 8 przypadków, w tym brak mutacji i porządek braków.
Dalej po dodaniu NUnit sprawdzić GUID przez `rg "^guid:" game/Assets/_Project/Tests/EditMode/B1404Tests.cs.meta`.
Dodano 5 testów NUnit EditMode, oba GUID unikalne w Assets. Unity UNVERIFIED zgodnie z D107.
Dalej `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
Budżety GIS 77/77 PASS. Raport i logi gotowe, Unity UNVERIFIED.
Dalej lider przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` po zajęciu slotu.
