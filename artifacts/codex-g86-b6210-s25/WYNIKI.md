# B-6210 — Zapas energii agregatu

Gałąź codex-g86-b6210-s25. Baza e578c46ac8799e7242e428e2ec0acaf1656a4dfd bez modelu i testów B6210. SHA kodu z testami 0ffcb7b17b0721fe3590e7da8f4ae971b52c91c4. Próba e354360eed.
Dodano Gameplay/GelatoReserve.cs i Tests/EditMode/B6210Tests.cs pod game/Assets/_Project oraz dwa pliki .meta z unikalnymi GUID. Poza grą STATUS.md i niniejsze dowody.

## Dane i wyniki WORKING_VALUE

- Pojemność 100 Wh, start 80 Wh, rezerwa 20 Wh. [1438,1441) +15 Wh/min daje 100 Wh po ograniczeniu. [1441,1445) −20 Wh/min kończy się na 20 Wh, Completed.
- Start 60 Wh, próg 20 Wh, od 1439 odpływ 10 Wh/min. O 1443 pozostaje 20 Wh, o 1444 jest 10 Wh, BelowReserve. Późniejsze ładowanie pominięte.
- Przyjęto przylegające odcinki w kolejności wejścia i unikalne ID ordinal. Kontrola całej trasy przed bilansem. Start poniżej progu zatrzymuje kurs bez upływu minuty. Przy poborze ponad dostępny zapas sprawdzamy niedobór przed ograniczeniem wskazania do 0 Wh.

## Odtworzenie z katalogu worktree

~~~powershell
dotnet run --project artifacts/codex-g86-b6210-s25/proba/Probe.csproj -c Release --disable-build-servers
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

SDK 10.0.404, kopie CargoFit i GelatoReserve, kontrola przepełnień. [offline.log](offline.log) PASS 10/10 odpowiedników przypadków, 57 asercji. Dodatkowo 19 800 prób minutowych (pojemność 10, start 0–10, próg 0–start, tempo −12 do +12, długość 1–12), 39 600 asercji. Razem 39 657. [gis.log](gis.log) PASS 77/77 w 160,11 s. Przed zmianą brak pomiaru GIS.

Unity UNVERIFIED wg D107. Lider uruchamia zbiorczo EditMode i potwierdza w XML 10 przypadków Game.Tests.EditMode.B6210Tests. Bez integracji, build_world i visual-qa. Dowody w worktree zgodnie z ograniczeniem zapisu.
