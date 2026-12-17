# B-1509 · wynik offline PASS

Baza febbc8e81 bez BACKLOG-S34. Zakres według karty. Nowe pliki w game/Assets/_Project to Gameplay/BayClosureImpact.cs i Tests/EditMode/B1509Tests.cs oraz oba .meta. W katalogu raportu są STATUS.md, baza.log, proba.log, gis.log i proba/{Program.cs,proba.csproj}.

## Próba WORKING_VALUE

Zatoki dostępne L 17,5 × 3 m i S 11,5 × 3 m. Łączny zapas na każdej osi 0,5 m. Zamknięto L (w próbie powtórzono ID). Wyniki na tym samym zbiorze przed → po zamknięciu.

| Zestaw w m | Bazowy Fits | BayClosureImpact | Utrata ostatniej opcji |
|---|---|---|---|
| long 17 × 2,5 | 1 → 0 | 1 → 0 | tak |
| short 11 × 2,5 | 2 → 1 | 2 → 1 | nie |
| wide 11 × 2,51 | 0 → 0 | 0 → 0 | nie |

Każdy zestaw liczy się osobno, bez rezerwacji i zmian wejścia. Równość obu osi akceptuje Fits. ID są porównywane dokładnie. Braki kolekcji, puste lub powielone ID obiektów, nieznane zamknięcia i wadliwe wymiary lub margines powodują wyjątek z rodziny ArgumentException. Pusta lista zatok jest poprawna.

## Odtworzenie z katalogu worktree

```powershell
dotnet run --project artifacts/codex-g39-b1509-s25/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

SDK 10.0.404. MSBuild kopiuje TruckBayFit.cs i BayClosureImpact.cs do obj próby przed kompilacją. Brak atrap silnika i zależności Unity. Pierwotny pomiar w baza.log, ponowne obliczenie i asercje PASS w proba.log. GIS 77/77 w 139,72 s (gis.log).

Unity, NUnit EditMode i visual-qa UNVERIFIED zgodnie z D107. Bez zmian UI, scen, profilu i danych. Lider uruchamia Game.Tests.B1509Tests w zbiorczym odbiorze fali.
