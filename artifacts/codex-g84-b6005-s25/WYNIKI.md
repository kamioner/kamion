# B-6005 · codex-g84-b6005-s25
SHA kodu b96c0d65fddc8adc13add04608a76fbad85b5aa0. Przed zmianą brak modelu i przypadków B-6005. Po zmianie Gameplay/BilliardBallTray.cs i Tests/EditMode/B6005Tests.cs z dwoma unikalnymi .meta, STATUS.md oraz dowody.
Game.Tests.EditMode.B6005Tests ma 5 przypadków. Unity UNVERIFIED do zbiorczego odbioru z XML (D107). Bez zmian wizualnych, Unity, build_world i zapisu stanu.
Dane WORKING_VALUE, mapa Z=B, A=b. Przed poprawką ułożenia A=B, Z=b daje 2 pomyłki i 0 pustych. Po poprawce A=b, Z=B daje 0 uwag. Z=X bez A daje 1 obcą i 1 pustą. Kolejność mapy, porównanie ordinal. Brak skanu lub null oznacza puste miejsce, powtórzenie fizycznego ID jest błędem danych. Brak operacji arytmetycznych na parametrach kursu.
SDK 10.0.404, kopie źródeł zgodne SHA-256. Offline.cs zawiera odpowiedniki przypadków bez NUnit, Program.cs sprawdza wyniki. offline.log PASS 34/34 (2+10+6+5+11). gis.log PASS 77/77. Brak pomiaru bazowego GIS.
```powershell
dotnet run --project artifacts/codex-g84-b6005-s25/proba -c Release -p:UseSharedCompilation=false
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
Lider po odbiorze fali sprawdza 5 zaliczonych przypadków klasy w XML.
