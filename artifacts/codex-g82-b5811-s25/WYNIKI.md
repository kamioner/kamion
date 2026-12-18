# Kontrola wilgotności B-5811

SHA kodu i testów 4463153fa0c6ff5671b33a0e3a8ce05eadeddf22. Przed zmianą (b595fb68219193e29e4fed968b70f5cd3e52e111) brak modelu i przypadków B5811, brak wyniku odniesienia. Po zmianie dodano Gameplay/SeedlingProbe.cs i Tests/EditMode/B5811Tests.cs z nowymi .meta w game/Assets/_Project, STATUS.md i dowody.

Dane WORKING_VALUE. Dla palet w [1430,1460), progu 500‰ i ważności 6 min odczyty 1432/499, 1435/500, 1448/0 dały 9 min poniżej progu, 15 bez danych (2+7+6), 6 na progu. Puste [0,9) bez próbek daje 0 poniżej i 9 bez danych. Przyjęto dodatnią ważność, czas nieujemny, próbki od początku do odbioru włącznie (ostatnia granica daje 0 min), największe ID ordinal przy remisie. Błędy danych zgłaszane przez ArgumentException lub pochodne. Unknown i Incompatible kończą operację bez wyniku przed walidacją.

.NET SDK 10.0.404, NUnit 3.14.0. Program.cs wywołuje bezpośrednio metody kopii Game.Tests.EditMode.B5811Tests. 6/6 PASS, 56 wywołań asercji policzonych z kodu w kolejności offline.log (4+16+13+8+7+8). Licznik NUnit poza runnerem zwracał zero. Budżety 77/77 PASS w 383,43 s, budget.log.

Z katalogu worktree w PowerShell

    dotnet run --project artifacts/codex-g82-b5811-s25/proba -c Release
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider sprawdza 6 przypadków klasy w XML zbiorczego odbioru EditMode.
