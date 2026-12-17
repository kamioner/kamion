# B-1801 · codex-g42-b1801-s25

Baza 36f0a0379 bez S37, zakres z karty. Dane prób WORKING_VALUE.
Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g42-b1801-s25/proba`.
SDK 10.0.404 kopiuje CargoFit.cs i BulkPayloadLimit.cs do obj i kompiluje je bez atrap silnika. 15/15 PASS.

| Deklaracja | L × g/l | brutto − tara (kg) | przed (przed.log) | po (po.log), ten sam werdykt i dodatkowo |
|---|---|---|---|---|
| null | 3 × 666 | 10 − 8 | Unknown | brak kg |
| None | 3 × 666 | 10 − 8 | Incompatible | brak kg |
| LooseBulk | 3 × 666 | 10 − 8 | Compatible | 1 kg, objętość |
| LooseBulk | 3 × 666 | 10 − 9 | Compatible | 1 kg, oba ograniczenia |
| LooseBulk | 3 × 666 | 10 − 11 | Compatible | 0 kg, tara ponad limit |
| LooseBulk | 4 × 750 | 10 − 8 | Compatible | 2 kg, masa brutto |

Wejścia całkowite. Zerowa objętość jest dopuszczalna. Ujemne dane lub zerowa gęstość po potwierdzeniu zgodności dają InvalidInput bez kg. Iloczyn Int32 mieści się w Int64. Remis po odrzuceniu ułamka kg.
Pełny log po.log obejmuje też int.MaxValue, flagi łączone i nieznane, błędne dane i tarę równą limitowi.
Budżety przez wgpy.cmd -m pytest -q -p no:cacheprovider dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py w tests/gis przeszły 77/77 (budget.log).

Dodano game/Assets/_Project/Gameplay/BulkPayloadLimit.cs i game/Assets/_Project/Tests/EditMode/B1801Tests.cs z plikami .meta. W katalogu raportu są STATUS.md, WYNIKI.md, trzy logi oraz proba/Program.cs i proba/proba.csproj.
Bez zmian widoków, profilu i scen. Unity i EditMode UNVERIFIED zgodnie z D107, bez visual-qa. Lider przy odbiorze fali uruchamia po zajęciu slotu `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
