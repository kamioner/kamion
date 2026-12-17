1. Baza 56bd151e3 bez S35. Próba CargoFit i sumy pól WORKING_VALUE wskazuje wystarczające pole w obu planach.
Następnie po dodaniu wyszukiwania: dotnet run --project artifacts/codex-g40-b1605-s25/proba
2. Find i kopia źródeł z kontrolą przepełnień. Sześć przypadków zgodnych, NoSpace i Found (500,500).
Następnie rozszerzona próba: dotnet run --project artifacts/codex-g40-b1605-s25/proba
3. PASS 8192 porównań WORKING_VALUE, granice int, deklaracje i walidacja. Dodano 4 testy EditMode (UNVERIFIED).
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. Budżety PASS 77/77. Raport i logi zapisane. Unity UNVERIFIED do zbiorczego odbioru D107.
Następnie lider może sprawdzić zakres: git diff --stat 56bd151e3 codex-g40-b1605-s25
