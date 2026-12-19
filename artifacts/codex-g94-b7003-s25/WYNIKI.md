# B-7003 · Lampy dla brygad
Gałąź codex-g94-b7003-s25. SHA kodu i testów a4800394a5db9e22c96cb9efc4f844702a4c43f1.
Przed zmianą brak modelu i testów B-7003. Po zmianie DetourLamps.cs i B7003Tests.cs z dwoma unikalnymi .meta.
Game.Tests.EditMode.B7003Tests — 6 przypadków. Unity UNVERIFIED do zbiorczego odbioru z XML (D107). Bez zmian wizualnych.

## Dane WORKING_VALUE i wyniki
Baza przed red 5, Blue 4. Kolejno brygada, typ, potrzeba/sprawne → wydano/brak.
L red 2/8 → 0/0, Z red 5/2 → 3/0, A red 4/0 → 2/2, A Blue 3/1 → 2/0.
Po przydziale Blue 2, red 0. Nadwyżka lokalna zostaje na miejscu.
Jedna definicja na parę brygada–typ. Brak typu w bazie oznacza zero. Błędne dane zgłaszają wyjątek także przy niepotwierdzonych paletach.
Sprawdzono też int.MaxValue, kolejność ordinal, brak mutacji, powtarzalność i trzy werdykty.

## Odtworzenie z katalogu worktree
Kopie CargoFit i DetourLamps w proba. OfflineChecks zawiera te same asercje bez atrybutów Test. Program wywołuje je bez Unity i odczytuje licznik NUnit.
- dotnet run --project artifacts/codex-g94-b7003-s25/proba
- cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

SDK 10.0.404, 6/6 i 35 asercji (dotnet.log). Budżety 77/77 w 103,70 s (pytest.log).
Lider po odbiorze fali sprawdza klasę w XML poleceniem Select-String -Path artifacts/tests/*.xml -Pattern 'Game.Tests.EditMode.B7003Tests'
