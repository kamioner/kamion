# B-1602 — tylne drzwi

Baza 56bd151e3 bez BACKLOG-S35. Zakres według karty. Próba offline PASS.

## Porównanie

Wymiary scenariusza WORKING_VALUE w mm. Drzwi 850 × 2100, luzy lewy 20, prawy 30, dolny 40, górny 60. Zostaje 800 × 2000.
Przed zmianą CargoFit ocenia tylko deklarację. W obu próbach null daje Unknown, None daje Incompatible, Pallets daje Compatible. Dwa pierwsze przypadki kończą ocenę bez wyników sztuk.

| ID | szerokość × głębokość × wysokość | obrót dozwolony | przed (Pallets) | po |
|---|---|---|---|---|
| A | 1200 × 800 × 2000 | tak | brak oceny geometrii | Rotated90 |
| B | 1200 × 800 × 2001 | tak | brak oceny geometrii | TooTall |
| C | 1200 × 800 × 2000 | nie | brak oceny geometrii | RotationForbidden |
| D | 800 × 800 × 2000 | tak | brak oceny geometrii | Straight |
| E | 1200 × 801 × 2000 | tak | brak oceny geometrii | TooWide |

A i B stanowią parę bazową. C–E to dodatkowe kontrole. Przechodzą 2 z 5. Pierwszeństwo ma odmowa z powodu wysokości, potem preferowane jest przejście na wprost. Przyjęto unikalne, niepuste ID z rozróżnianiem wielkości liter. Wadliwe dane lub niedodatnie światło po luzach powodują ArgumentException lub jego podtyp. Odejmowanie w long chroni przed przepełnieniem int. Ocena dotyczy pojedynczego przejścia, bez planowania manewru i rozmieszczenia.

## Odtworzenie z katalogu worktree

    dotnet run --project artifacts/codex-g40-b1602-s25/proba
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

SDK 10.0.404. proba/proba.csproj kopiuje CargoFit.cs i PalletDoorPassage.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs uruchamia asercje. Log bazowy przed.log (7c48e2dc0), końcowy po.log (PASS), gis.log (77 passed, 144,47 s).

Dodano game/Assets/_Project/Gameplay/PalletDoorPassage.cs i game/Assets/_Project/Tests/EditMode/B1602Tests.cs wraz z .meta. Każdy GUID występuje raz. Pozostałe pliki to wymienione dowody, STATUS.md i WYNIKI.md w katalogu zadania.

Unity UNVERIFIED według D107. Lider uruchamia B1602Tests w zbiorczym EditMode. Bez zmian widoków, bez visual-qa i build_world.
