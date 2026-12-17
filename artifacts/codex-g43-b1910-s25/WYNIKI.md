# B-1910 · wymiana skrzynek

Baza e2bbd0c2d4, zakres z karty (brak BACKLOG-S38.md w bazie). Offline PASS. Unity UNVERIFIED według D107.

## Próba WORKING_VALUE

Z katalogu worktree wykonaj `dotnet run --project artifacts/codex-g43-b1910-s25/proba`. SDK 10.0.404 kopiuje CargoFit.cs i CrateSwapSlip.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity.

Wydano A w trzech wierszach po 1. Zwrócono a=1 i A=1. Umowa A przewiduje 1 pustą na 2 pełne. Drugi wariant pomija przelicznik.

| Deklaracja | Baza CargoFit (przed.log) | CrateSwapSlip (po.log) |
|---|---|---|
| null | Unknown | Unknown |
| None | Incompatible | Incompatible |
| Pallets | Compatible, bez bilansu | Mismatch, A wymaga 2, zwrócono 1, brak 1. Dla a wymagane 0, zwrócono 1, nadwyżka 1 |
| Pallets bez przelicznika | Compatible, umowa poza API | MissingRatio bez pozycji |

Próba sprawdza bramkę również z danymi null. 19 asercji PASS. Dwa zwroty A po 1 bez a dają Complete. Założenia obejmują pomijanie zerowych wierszy, Complete dla pustego bilansu i zakres int na typ dla sum oraz wyniku. Suma i iloczyn liczone w long. Przelicznik wymagany tylko dla dodatnich wydań. Brak cen, czasu i księgowania w operacji.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/CrateSwapSlip.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1910Tests.cs i .meta
- W katalogu zadania STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log, gis.log.

Budżety GIS przeszły 77 testów (gis.log).

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Lider uruchamia B1910Tests w zbiorczym EditMode po zajęciu slotu. Bez zmian UI, scen, profilu i CargoFit. Bez Unity, renderów i buildów. Dowody w worktree zgodnie z ograniczeniem zapisu.
