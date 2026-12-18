# B-6015 · Kaucje za futerały

Gałąź codex-g84-b6015-s25, SHA kodu 996524d4ef712dd1ad6ae84cf5e0167db0647c30. W bazie 64c81ca48d brak modelu i BACKLOG-S79.
Dodano Gameplay/BilliardCaseDeposit.cs oraz Tests/EditMode/B6015Tests.cs z dwoma unikalnymi .meta w game/Assets/_Project. Poza nimi STATUS.md i niniejsze dowody.

## Próba WORKING_VALUE
Wydania X/Z 301, x/A 500, Y/Z 799 gr. Bez skanów zwrot 0 gr, zatrzymane 1600 gr.
Po skanach x,q,Y,q,Y,b,x klub Z zwraca 799 z 1100 gr, zatrzymane 301 gr. Klub A ma zwrot 500 z 500 gr. Razem 1299 + 301 = 1600 gr w obu przebiegach. Obce q,b i duble q,Y,x w kolejności skanów.
ID ordinal, jedno wydanie na ID w kursie. Kaucja zero dopuszczona. Ponowny skan obcego ID jest dublem. Powtórny skan przy long.MaxValue daje jeden zwrot, suma long.MaxValue + 1 zgłasza OverflowException. Unknown i Incompatible pomijają dane.

## Odtworzenie z katalogu worktree
.NET SDK 10.0.404. W proba są kopie CargoFit i modelu oraz Program.cs z warunkami NUnit przeniesionymi na asercje konsolowe. Logi build.log, run.log i gis.log obok raportu.
~~~
dotnet build artifacts/codex-g84-b6015-s25/proba -c Release -warnaserror -p:UseSharedCompilation=false
dotnet run --project artifacts/codex-g84-b6015-s25/proba -c Release --no-build
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py -p no:cacheprovider
~~~
Kompilacja 0 błędów i 0 ostrzeżeń. Offline 52/52 asercje, GIS 77/77 w 96,46 s.
Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider przy odbiorze fali sprawdza w XML 4 przypadki Game.Tests.EditMode.B6015Tests po pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64.
