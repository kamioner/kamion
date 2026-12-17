1. HEAD 56bd151e3 zawiera febbc8e81. Odczyt kontraktu i próba bazowa OK, dwa katalogi WORKING_VALUE w baza.log.
Następnie po dodaniu porównania uruchomić `dotnet run --project artifacts/codex-g39-b1515-s25/proba`.
2. Porównanie i próba .NET OK, 12 kontroli na danych WORKING_VALUE, po.log.
Następnie po dopisaniu NUnit sprawdzić `git diff --cached --check`.
3. Dodano cztery testy NUnit do odbioru fali, Unity UNVERIFIED.
Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
4. GIS 77/77, raport WYNIKI.md i logi w katalogu zadania. Unity UNVERIFIED.
Lider przy odbiorze fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
