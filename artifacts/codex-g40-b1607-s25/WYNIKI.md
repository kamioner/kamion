# B-1607 — środek masy ładunku

Gałąź codex-g40-b1607-s25, start d3589a9100 (zawiera 56bd151e3). Dowody w tym worktree.

## Próba offline
`dotnet run --project artifacts/codex-g40-b1607-s25/proba` (SDK 10.0.404).
Logi [przed](przed.txt) i [po](po.txt). W proba/ są proba.csproj, Program.cs oraz kopie CargoFit.cs i PalletBalancePoint.cs zgodne ze źródłami (git diff --no-index, oba kody 0). Brak atrap silnika i zależności Unity.

WORKING_VALUE. Podłoga 1000 × 800 mm. Od lewego tylnego narożnika (x w prawo, y w głąb, szerokość, długość w mm, masa w kg) sztuki (0,0,200,100,1) i (200,100,400,300,3). Po odbiciu x wynosi odpowiednio 800 i 400 mm.

| Deklaracja | Przed, samo CargoFit bez współrzędnych | Po, (x, y, odchylenie) w mm |
|---|---|---|
| null | Unknown | Unknown, brak środka |
| None | Incompatible | Incompatible, brak środka |
| Pallets | Compatible | Calculated (325, 200, −175) |
| Pallets po odbiciu | Compatible | Calculated (675, 200, +175) |

14 przypadków PASS i kontrola niezmienności wejścia. Pusta lista daje Empty, brak listy lub wadliwa geometria lub masa daje Invalid. Dopuszczalny styk. Próba skrajna z int.MaxValue zachowała połówki mm. Przyjęto dodatnie całkowite kg i prostokąty równoległe do krawędzi podłogi. Obliczenia decimal, koszt kontroli nakładania O(n²). Bez oceny nacisków osi.

## Pliki i odbiór
Nowe pliki pod game/Assets/_Project/ to Gameplay/PalletBalancePoint.cs i Tests/EditMode/B1607Tests.cs wraz z .meta (GUID sprawdzone w Assets). W katalogu zadania dodano również STATUS.md, WYNIKI.md i [log budżetów](budzety.txt).
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py --basetemp=artifacts/codex-g40-b1607-s25/pytest-tmp` — 77 passed in 154.72s.

Unity UNVERIFIED (D107). Lider uruchomi B1607Tests w zbiorczym EditMode. Bez zmian UI, scen, profilu i CargoFit. Bez visual-qa i buildu.
