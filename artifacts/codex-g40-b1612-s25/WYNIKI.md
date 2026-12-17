# B-1612 — konflikty wyładunku

Gałąź codex-g40-b1612-s25, start d3589a9100 zawiera 56bd151e3.
Nowe pliki pod game/Assets/_Project to Gameplay/PalletDropConflicts.cs i Tests/EditMode/B1612Tests.cs wraz z .meta. Wspólny wynik dla obu skórek, bez zmian widoków i zapisu.

## Próba offline

`dotnet run --project artifacts/codex-g40-b1612-s25/proba`

SDK 10.0.404, 36/36 asercji. proba/ zawiera projekt, Program.cs oraz kopie CargoFit.cs i PalletDropConflicts.cs zgodne według SHA-256. Brak atrap silnika i zależności Unity. Logi [przed](przed.txt) i [po](po.txt).

Dane WORKING_VALUE w mm. Podłoga 20 × 20, A (0,0,10,10), B (9,10,10,10) w kolejności x, y, szerokość, głębokość. Styk w osi y i wspólny 1 mm w osi x.

| Postoje A,B | CargoFit dla Pallets przed | Pary po |
|---|---|---|
| 2,1 | Compatible | 1 na postoju 1, A blokuje B |
| 1,1 | Compatible | 0 |
| 1,2 | Compatible | 0 |

Baza nie wyznaczała par. We wszystkich wariantach null daje Unknown, None daje Incompatible przed i po. Oba kończą analizę przed geometrią.
Sprawdzono także styk boczny, wiele blokad, kolejność grup, niezmienność wejścia, błędne ID, wymiary, kolizje i przekroczenie int.MaxValue.

[Budżety](budzety.txt) — 77 przeszło w 148,94 s. Komenda z PYTHONDONTWRITEBYTECODE=1

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g40-b1612-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## Ograniczenia i odbiór

Przyjęto dodatnie numery postojów i unikatowe ID z rozróżnianiem wielkości liter. Tylko proste tory do y=0, bez symulacji manewrów. Pary dotyczą pierwotnego układu. Porównanie każdej pary ma koszt kwadratowy.
Unity UNVERIFIED zgodnie z D107. Bez visual-qa i build_world. Lider uruchamia B1612Tests w zbiorczym EditMode.
