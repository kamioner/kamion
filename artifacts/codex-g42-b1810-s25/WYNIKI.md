# B-1810 · Czy powtórzyć ważenie?

Offline PASS na codex-g42-b1810-s25. Start e2bbd0c2d zawiera bazę 36f0a0379 i identyczny CargoFit. Unity **UNVERIFIED** zgodnie z D107.

## Porównanie

Dane prób to WORKING_VALUE. Przed zmianą CargoFit.Check oceniał wyłącznie deklarację. W przed.log zapisano 8 Compatible, 2 Unknown i 1 Incompatible. Po zmianie po.log zawiera te same wejścia i wynik Compare. Puste pola oznaczają null. Każdą parę sprawdzono też po zamianie kolejności.

| Pomiary netto ± błąd w kg | Przed | Po |
|---|---|---|
| 100 ± 2 i 105 ± 3 | Compatible | Overlap [102, 102] |
| 100 ± 8 i 101 ± 2 | Compatible | Overlap [99, 103] |
| 100 ± 2 i 106 ± 3 | Compatible | Reweigh, odstęp 1 kg |
| 1 ± 3 i 2 ± 4 | Compatible | Overlap [0, 4] |
| 0 ± 0 i 0 ± 0 | Compatible | Overlap [0, 0] |
| 2147483647 ± 2147483647 i 2147483647 ± 1 | Compatible | Overlap [2147483646, 2147483648] |
| Ujemna masa lub błąd | Compatible | InvalidInput w obu próbach |
| null lub nieznana flaga | Unknown | Unknown |
| None | Incompatible | Incompatible |

Przyjęto całkowite kg na wejściu (int), domknięte granice masy i obliczenia w long. Deklaracja ma pierwszeństwo przed walidacją pomiarów. Wspólny wynik dla obu skórek, bez podłączania widoków.

## Odtworzenie z katalogu worktree

`dotnet run --project artifacts/codex-g42-b1810-s25/proba`

SDK 10.0.404, C# 9, kontrola przepełnień. MSBuild kopiuje CargoFit.cs i BulkScaleTolerance.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. PASS dla 11 przypadków w obu kolejnościach. Bazową próbę zapisano w 8d2fdfbf9.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

budzety.log — 77 passed in 74.88s. git diff --check bez błędów. Każdy nowy GUID występuje raz.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BulkScaleTolerance.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1810Tests.cs i .meta
- artifacts/codex-g42-b1810-s25/ — STATUS.md, WYNIKI.md, przed.log, po.log, budzety.log, proba/Program.cs, proba/proba.csproj

Dowody wyłącznie w worktree. Bez Unity, visual-qa i buildu. Lider uruchamia 5 testów B1810Tests w zbiorczym EditMode fali 42 po zajęciu slotu.
