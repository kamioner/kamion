## 1. Model bazowy
.NET SDK 10.0.404, pięć przypadków WORKING_VALUE zgodnych z oczekiwaniami (przed.log). Baza 630693abc jest przodkiem a0ccf72ae.
Dalej po dodaniu selektora: `dotnet run --project artifacts/codex-g36-b1212-s25/proba`
## 2. Selekcja
Kopia kodu przeszła pięć prób WORKING_VALUE, w tym remis A,B oraz Z,a (po.log).
Dalej po dodaniu NUnit: `git diff --cached --check`
## 3. EditMode
Dodano pięć przypadków NUnit bez uruchamiania. Oba GUID występują po razie. Kontrola diff bez błędów.
Dalej: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
## 4. Odbiór offline
77 testów budżetowych przeszło. Raport WYNIKI.md gotowy. Unity UNVERIFIED do odbioru fali.
Dalej dla lidera przed testami Unity: `dotnet run --project artifacts/codex-g36-b1212-s25/proba`
