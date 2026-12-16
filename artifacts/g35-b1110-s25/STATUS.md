## 1. Baza
Sześć przypadków WORKING_VALUE przeszło na 630693abc. Zależności zgodne z c250c424d. Delta to druga kwota minus pierwsza.
Dalej po dodaniu kierunku i testów uruchom `dotnet run --project artifacts/g35-b1110-s25/proba`.

## 2. Kierunek
6/6 PASS, zachowane referencje komunikatów. Dodano trzy testy EditMode, oba GUID unikalne w Assets.
Dalej uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## 3. Odbiór offline
Budżety 77/77 PASS w 121,49 s. Raport WYNIKI.md. Unity UNVERIFIED.
Lider przy odbiorze fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
