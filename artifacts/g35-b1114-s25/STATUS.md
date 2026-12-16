## 1. Baza
6 wariantów WORKING_VALUE, niedobory 0,01 i 10 PLN, dwa bez wyceny. Log przed.txt.
Dalej po dodaniu grupowania i asercji uruchom `dotnet run --project artifacts/g35-b1114-s25/proba`.

## 2. Grupowanie
.NET PASS dla trzech grup po dwa warianty. GUID unikalne, NUnit przygotowany.
Dalej `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

## 3. Odbiór offline
77 testów GIS PASS. Raport WYNIKI.md gotowy. Unity UNVERIFIED do odbioru fali.
Dalej dla lidera `git diff 630693abc..codex-g35-b1114-s25 -- game/Assets/_Project`.
