1. Baza a0ccf72ae, brak S32, zakres z karty. Zapisano 5 serii WORKING_VALUE w przed.log.
Następnie po dodaniu ShiftReserveFloor: dotnet run --project artifacts/codex-g37-b1301-s25/proba
2. ShiftReserveFloor, 5/5 PASS bez mutacji (po.log).
Następnie po dopisaniu NUnit: git diff --cached --check
3. Dodano 5 testów NUnit EditMode, wykonanie Unity UNVERIFIED (D107).
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. Budżety 77 PASS, raport gotowy. Unity UNVERIFIED.
Lider przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
