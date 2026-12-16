B-1504, baza febbc8e81. Brak BACKLOG-S34, zakres z karty. Próba bazowa WORKING_VALUE potwierdziła Fits True → False.
Następnie sprawdź kontrakt przed dodaniem porównania — Get-Content game/Assets/_Project/Gameplay/DockEnvelope.cs
Dodano DockApproachTrend. Próba WORKING_VALUE przeszła, odległość 0,5 → 0 m, błąd 0,01 → 0,30 rad, oba Fits zgodne.
Następnie rozszerz próbę o granice i błędy oraz powtórz — dotnet run --project artifacts/codex-g39-b1504-s25/proba
Próba .NET przeszła, dodano 3 testy EditMode (UNVERIFIED), GUID unikalne.
Następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
77 testów budżetowych przeszło. Raport i logi gotowe. Unity UNVERIFIED do odbioru fali przez lidera.
Powtórka offline — dotnet run --project artifacts/codex-g39-b1504-s25/proba
