1. Brak BACKLOG-S40. Ścieżki jak B1913. Próba CargoFit w przed.log.
Następnie po dodaniu modelu `dotnet build artifacts/codex-g45-b2105-s25/proba`.
2. Model z opcjonalnym końcem wyłącznym, walidacją i odejmowaniem od reszty.
Następnie `dotnet run --project artifacts/codex-g45-b2105-s25/proba` z asercjami.
3. Cztery testy NUnit do odbioru. Offline 55 asercji OK.
Następnie `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
4. 77 testów GIS OK, kopie zgodne, raport WYNIKI.md.
Następnie lider w zbiorczym odbiorze D107 po zajęciu slotu wykonuje `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
