# B-6013 — wymiana płyty

Gałąź codex-g84-b6013-s25. SHA kodu i testów 163012000a366ce433d04ab123fb3bb4dffe695d.
Przed zmianą (64c81ca48dd53cebe6499b38e6489cba8b44a4dd) brak modelu i klasy testowej, 0 przypadków B-6013. Po zmianie 1 model i 6 przypadków Game.Tests.EditMode.B6013Tests. Dodano Gameplay/BilliardSwapLedger.cs i Tests/EditMode/B6013Tests.cs pod game/Assets/_Project oraz oba .meta. Każdy GUID występuje w jednym pliku .meta gry.

## Próba WORKING_VALUE

| Wejście przed wydaniem | Wynik po przydziale |
|---|---|
| Z, A wymagają M/I/25 mm. Z 6 płyt pasują wolne a i B. 0 zajęta, 1–3 różnią się modelem, indeksem lub grubością | Z → B, A → a, 0 braków |
| Z, A i 1 wolna P | Z → P, A czeka. Powtórzenie identyczne, wejścia bez zmian |
| Z, K, A i 1 P dla X/I/25 mm | K → P, czekają Z, A |
| Deklaracja null lub 9 / None | Unknown / Incompatible, 0 przydziałów i 0 wpisów oczekujących |

ID są unikalne osobno dla płyt i reklamacji. Model i indeks porównywane dokładnie. Dodatnie mm do int.MaxValue są porównywane bez sumowania. Zero i int.MinValue odrzucone. Nie ma operacji na czasie, masie ani pieniądzach.

## Odtworzenie z katalogu worktree

Kopie w proba, SDK 10.0.404, lokalna biblioteka NUnit 3.14.0. Kompilacja obejmuje klasę NUnit, osobny Program.cs wykonuje wyłącznie asercje konsolowe.

```powershell
$p='artifacts/codex-g84-b6013-s25/proba'
dotnet build $p
dotnet run --no-build --project $p
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

[build.log](build.log) 0 błędów i 0 ostrzeżeń. [proba.log](proba.log) 31/31 asercji. [gis.log](gis.log) 77/77 testów.
Unity UNVERIFIED. Bez build_world i visual-qa. Lider uruchamia EditMode zbiorczo zgodnie z D107 i sprawdza 6 przypadków w XML.
