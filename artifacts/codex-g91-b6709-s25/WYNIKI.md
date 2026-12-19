# B-6709 · Dostawa przed ligą
Gałąź codex-g91-b6709-s25. SHA kodu 2b609565ca484d4566813aebdac0880bf0829858.
Przed (cb5b9cdd67dada2493e75b20db96794455491e77) brak modelu i klasy testowej, 0 przypadków B-6709. Brak bazowego pomiaru GIS.
Po zmianie dodano Gameplay/BowlingLeagueSlot.cs i Tests/EditMode/B6709Tests.cs pod game/Assets/_Project wraz z dwoma .meta. GUID sprawdzone w Git.
Game.Tests.EditMode.B6709Tests ma 8 przypadków. Kopia bez atrybutów NUnit z asercjami .NET przeszła 8/8, 49/49 asercji (offline.log, SDK 10.0.404, C# 9, checked).
Dane WORKING_VALUE w minutach. Otwarte [10,100), przyjazd 5, czas 20, liga [30,60) daje [10,30). Przyjazd 11, czas 30, mecze [40,70), [40,45), [20,50), [51,55) dają [70,100).
Założenia: wspólne ID ordinal dla godzin i meczów, sąsiadujące zmiany tworzą ciągłość. Poprawny czas wykraczający poza dostępny zakres daje Unavailable. CargoFit ma pierwszeństwo.
Z katalogu worktree wykonano poniższe polecenia. Testy GIS zakończone 77/77 w 113,65 s (gis.log).
~~~powershell
pwsh -NoProfile -File artifacts/codex-g91-b6709-s25/proba/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
git diff --check cb5b9cdd67
~~~
Bez Unity, build_world i visual-qa. Brak zmian wizualnych. Unity UNVERIFIED. Lider po integracji uruchamia zbiorczy EditMode według D107 i potwierdza 8 przypadków w XML.
