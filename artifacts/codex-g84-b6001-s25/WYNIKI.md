# B-6001 · codex-g84-b6001-s25
SHA kodu i testów f901acd85424d03d1d8ac79433d96255dc7896cf. SDK 10.0.404, C# 9.
Nowe pliki w game/Assets/_Project to Gameplay/BilliardSlateRun.cs i Tests/EditMode/B6001Tests.cs oraz oba .meta. Git potwierdził po jednym wystąpieniu obu GUID.
Game.Tests.EditMode.B6001Tests — 7 przypadków, 42/42 asercje offline. Program.cs wykonuje kopię metod przez refleksję z lokalnymi odpowiednikami asercji. Log offline.log.
WORKING_VALUE, Pallets, komplet A, N=3. Przed korektą [1,2,2] — 3 płyty, brak 3, dubel 2 (z), 0 obcych, wydanie zablokowane. Po [1,2,3] — 3 płyty, 0 braków, 0 dubli, 0 obcych, wydanie dozwolone.
Indeksy poza 1..N są obce, także zero. Niezamówiony komplet trafia na końcu z zerowym oczekiwaniem. Powtórzone ID płyty oznacza błędne dane. Unknown i Incompatible pomijają analizę. Brak BACKLOG-S79 w Git.
GIS 77/77 w 134,79 s (gis.log). Komendy z katalogu worktree po przygotowaniu Program.cs i proba.csproj:

    Copy-Item game/Assets/_Project/Gameplay/BilliardSlateRun.cs,game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Tests/EditMode/B6001Tests.cs artifacts/codex-g84-b6001-s25/proba
    dotnet run --project artifacts/codex-g84-b6001-s25/proba
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider przy odbiorze fali sprawdza 7 przypadków w XML po pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64.
