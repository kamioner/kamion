# B-6701 · codex-g91-b6701-s25
SHA kodu i testów 6ab2530862a2df796ca01be8996e9c051bcfcdb2. Przed zmianą (1d4ce4c97d) brak modelu i testów, wynik niedostępny.
Po zmianie Game.Gameplay.BowlingLanePairs.Calculate oblicza minimum całkowitych ilorazów zapasu przez (wspólne + 2 × na tor). Remisy ordinal. Brak ID oznacza zero, błędne dane zgłaszają wyjątek. Unknown i Incompatible zwracają null operacji.
Pliki gry w game/Assets/_Project to Gameplay/BowlingLanePairs.cs i Tests/EditMode/B6701Tests.cs oraz oba .meta. Każdy nowy GUID znaleziono raz.
Dane WORKING_VALUE w kolejności tor, Sterownik, uchwyt. Zużycie na parę 2, 1, 5 (1 wspólny + 2 na tor). Każdy pomiar powtórzono dwukrotnie.
- 5/4/20 → 2 pary, tor. 6/0/15 → 0 par, Sterownik (wpis inną wielkością liter).
- 10/5/14 → 2 pary, uchwyt. 5/2/10 → 2 pary i 0/0/0 → 0 par, w obu ograniczają Sterownik, tor, uchwyt.
.NET SDK 10.0.404, lokalne kopie modelu, CargoFit i testów. build.log — 0 błędów i ostrzeżeń. offline.log — 69/69 asercji osobnego Program.cs, w tym błędy danych, przepełnienia i bramka kursu.
Game.Tests.EditMode.B6701Tests — 8 przypadków NUnit skompilowanych. Unity UNVERIFIED. Lider uruchamia EditMode przy odbiorze fali i sprawdza 8 przypadków w XML. Bez Unity, build_world i QA wizualnego.
Polecenia z katalogu worktree (budget.log — 77 passed in 113.49s)
```powershell
Copy-Item game/Assets/_Project/Gameplay/BowlingLanePairs.cs,game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Tests/EditMode/B6701Tests.cs artifacts/codex-g91-b6701-s25/proba/
dotnet build artifacts/codex-g91-b6701-s25/proba
dotnet run --project artifacts/codex-g91-b6701-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
