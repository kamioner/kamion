# B-5602 · codex-g80-b5602-s25
Przed 955a93a1106eeeaababef8d927610491f18aeaeb — brak modelu i testów karty, 0 przypadków B5602, brak wyniku porównawczego.
Po ba3b3384cb8894071380bcde3dc1d70b12771185 — Gameplay/StandSeatRanges.cs i Tests/EditMode/B5602Tests.cs pod game/Assets/_Project oraz dwa nowe .meta z unikalnymi GUID. Zapis postępu w STATUS.md.
Model agreguje zmiany liczby paczek na granicach long. Dla P paczek i R rzędów pamięć O(P+R), czas O((P+R) log(P+2)). Kolejność rzędów z wejścia, identyfikatory ordinal.
Nakładki dotyczą 1..N. Poza rzędem raportowana jest suma zakresów niezależnie od krotności. Pusta lista rzędów jest błędem. Unknown i Incompatible zwracają null zamiast raportu przed walidacją.
Dane WORKING_VALUE dla N=8 i paczek [2,4], [4,5], [7,7] dały braki [1,1], [6,6], [8,8] i nakładkę [4,4]. Dla [-4,12], [-2,3], [2,2], [4,10], [13,14] nakładka [1,8], poza [-4,0] i [9,14], brak luk.
Próba obejmuje też int.MinValue..int.MaxValue, powtarzalność, błędy i wszystkie werdykty. Kopie modelu i CargoFit w proba, Cases.cs zawiera odpowiedniki metod bez atrybutów NUnit z lokalnymi asercjami Program.cs.
Z katalogu worktree w PowerShell
```powershell
dotnet run --project artifacts/codex-g80-b5602-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
SDK 10.0.404, offline.log — PASS 8/8, 43 asercje. gis.log — PASS 77/77 w 114,93 s.
D107 — Unity UNVERIFIED. Bez build_world i visual-qa. Lider przy odbiorze fali sprawdza w XML EditMode 8 przypadków Game.Tests.EditMode.B5602Tests.
