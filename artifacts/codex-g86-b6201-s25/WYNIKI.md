# B-6201 · Łączenie zamówień

Baza e578c46ac8799e7242e428e2ec0acaf1656a4dfd. SHA kodu z testami 2d25c42e97c2a85e7a2f49a6a8cc90149dc66785.
Przed zmianą brak modelu i przypadków B-6201. Po zmianie Game.Gameplay.GelatoOrders i Game.Tests.EditMode.B6201Tests (6 przypadków). Oba GUID unikalne w game.

Dane WORKING_VALUE. Wejście P/F [1430,1450) z a×2, Z×3, a×2 oraz Q/F w tym samym oknie B×2. Przed deduplikacją 4 wpisy i 9 kartonów. Po połączeniu 2 grupy B×2 i Z×5, razem 7 przy limicie 7. Odwrócenie kolejności daje ten sam wynik. Okno [1450,1460) pozostaje osobne. Zgodność wymaga równości obu końców. ID grupy to najmniejsze ID ordinal. Pusty kurs traktowany jako błędne dane. Limit całego kursu podaje wywołujący. 4 kartony przy limicie 3 dają Infeasible. Konflikt ID lub przekroczenie long daje InvalidData. Brak częściowych wyników.

## Powtórzenie z katalogu worktree w PowerShell
Program.cs liczy asercje i przerywa przy nierówności. Probe.cs to kopia warunków bez zależności NUnit. SDK 10.0.404, C# 9. Wynik offline 6/6, 75/75 asercji (offline.log). Budżety GIS 77/77 (budzet.log). Brak pomiaru GIS przed zmianą.

~~~powershell
$p = 'artifacts/codex-g86-b6201-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/GelatoOrders.cs,game/Assets/_Project/Gameplay/CargoFit.cs $p
(Get-Content game/Assets/_Project/Tests/EditMode/B6201Tests.cs -Raw).Replace('using NUnit.Framework;', '').Replace('[Test]', '').Replace('Assert.AreEqual','Check.Equal').Replace('B6201Tests','Probe') | Set-Content "$p/Probe.cs"
dotnet run --project $p -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Unity UNVERIFIED. Lider sprawdza 6 przypadków w XML zbiorczego EditMode D107. Bez Unity, visual-qa, build_world i integracji z grą.
