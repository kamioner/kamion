1. Sprawdzono instrukcje, D102–107, B-1713 i bazę (36f0a0379 zawiera 56bd151e3). Próba CargoFit w przed.log.
Następnie po dodaniu modelu i asercji: dotnet run --project artifacts/codex-g41-b1713-s25/proba
2. Dodano model z walidacją i sortowaniem kopii. Kompilacja kopii przez SDK.
Następnie: dotnet run --project artifacts/codex-g41-b1713-s25/proba
3. Próba .NET 4/4 PASS, A=0 B=7 C=0 s (WORKING_VALUE). Dodano NUnit, GUID unikalne w Assets.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. Budżety 77/77 PASS. Raport gotowy, Unity UNVERIFIED do odbioru fali.
Następnie: git diff --check 36f0a0379 HEAD
