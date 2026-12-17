# B-1808 — pełne łyżki
Gałąź codex-g42-b1808-s25, start 3bc9261c3 zawiera 36f0a0379. Brak BACKLOG-S37, zastosowano kartę.
Dodano game/Assets/_Project/Gameplay/BulkBucketPlan.cs i game/Assets/_Project/Tests/EditMode/B1808Tests.cs wraz z unikalnymi .meta.
W tym katalogu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi poniżej.

## Odtworzenie
`dotnet run --project artifacts/codex-g42-b1808-s25/proba` — SDK 10.0.404, PASS 17. MSBuild kopiuje CargoFit.cs i BulkBucketPlan.cs do obj i kompiluje z kontrolą przepełnień. Bez atrap silnika.
Dane prób WORKING_VALUE. [Przed](przed.log) pokazuje sam CargoFit.Check, [po](po.log) te same wejścia i dodatkowe granice.

Deklaracja | kg na łyżkę | zamówienie kg | wolne kg | przed | po
---|---:|---:|---:|---|---
null |100|150–400|300|Unknown|Unknown
None |100|150–400|300|Incompatible|Incompatible
LooseBulk |100|150–400|300|Compatible|2–3
LooseBulk |100|201–299|400|Compatible|NoOption
LooseBulk |0|150–400|300|Compatible|InvalidInput
LooseBulk |100|300–300|300|Compatible|3–3

Przyjęto całkowite kg i co najmniej jedną pełną łyżkę, również przy dolnej granicy 0 kg. Tylko Available ma użyteczne granice. Bez integracji widoków.
[Budżety](budzet.log) — 77 zaliczonych w 72,73 s przez wgpy.cmd, zestawy test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge.
Unity UNVERIFIED (D107). Bez visual-qa i build_world. Lider uruchamia B1808Tests przy zbiorczym odbiorze EditMode.
