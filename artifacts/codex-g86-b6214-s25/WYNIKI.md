# B-6214 · Należność za kurs

Gałąź codex-g86-b6214-s25. SHA kodu z testami 3ba6d775dc0f82e671a49ba1241a1a8031f06e3d.
Przed zmianą (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoCharge i B6214Tests, 0 przypadków, brak wyceny do porównania. Budżetów przed zmianą nie mierzono.
Po zmianie w game/Assets/_Project dodano Gameplay/GelatoCharge.cs i Tests/EditMode/B6214Tests.cs oraz oba .meta. Każdy nowy GUID znaleziono raz w game/Assets.

WORKING_VALUE — A przyjął 2 kartony mięty i 3 gruszki, a przyjął 1 mięty, B przyjął 0. ID porównywane ordinal. Wynik przy 100 gr za punkt i 7 gr za karton wynosi 2 × 100 + 6 × 7 = 242 gr, również po odwróceniu kolejności. Każdy wiersz to osobny odbiór. Pusty kurs lub same zera dają 0 gr. Unknown i Incompatible zwracają null zamiast kwoty. Wadliwe dane zgłaszają wyjątki argumentów, przepełnienie zgłasza OverflowException. Bez zapisu salda.

## Odtworzenie z katalogu worktree

~~~powershell
pwsh -File artifacts/codex-g86-b6214-s25/check.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

SDK 10.0.404, lokalne NUnit 3.14.0. Skrypt kopiuje źródła do proba, kompiluje także klasę Game.Tests.EditMode.B6214Tests (5 przypadków). Konsola wywołuje kopię metod bez atrybutów Test w OfflineChecks. dotnet.log potwierdza 0 błędów, 0 ostrzeżeń i 23/23 asercje. pytest.log potwierdza 77/77 w 158,75 s.
Unity UNVERIFIED. Lider uruchomi zbiorczy EditMode według D107 i sprawdzi 5 przypadków w XML. Bez build_world, zmian wizualnych i visual-qa.
