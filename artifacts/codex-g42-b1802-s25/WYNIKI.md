# B-1802 • codex-g42-b1802-s25

Baza 36f0a0379 bez BACKLOG-S37. Zakres według karty. Wynik offline PASS.

## Odtworzenie

`dotnet run --project artifacts/codex-g42-b1802-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i BulkDensityRange.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs porównuje wynik z oczekiwanym. Logi przed.log i po.log, 17/17 prób PASS. Wszystkie dane scenariuszy to WORKING_VALUE.

| kg | g/l | l dostępne | deklaracja | CargoFit przed | po | l wymagane |
|---|---|---|---|---|---|---|
|1|300–600|4|LooseBulk|Compatible|Certain|2–4|
|1|300–600|2|LooseBulk|Compatible|Conditional|2–4|
|1|300–600|1|LooseBulk|Compatible|Impossible|2–4|
|1|600–300|4|LooseBulk|Compatible|InvalidInput|—|
|1|300–600|4|null|Unknown|Unknown|—|
|1|300–600|4|None|Incompatible|Incompatible|—|

Przyjęto całkowite wartości long, dodatnią masę i gęstości oraz nieujemną pojemność. Obie granice włącznie. Minimum litrów wynika z największej gęstości. Oba wyniki zaokrąglane w górę. Dla 1 kg i 250 g/l dokładnie 4 l wystarczą. Gdy maksimum przekracza long, wynik Overflow bez litrów. CargoFit ma pierwszeństwo przed walidacją.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BulkDensityRange.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1802Tests.cs i .meta
- W katalogu zadania próba, trzy logi, STATUS.md i WYNIKI.md.

Budżety GIS przez wgpy.cmd, cztery moduły wymienione w STATUS.md, z --basetemp=artifacts/codex-g42-b1802-s25/tmp. Wynik 77 passed in 89.45s w gis.log.

Unity UNVERIFIED według D107. Lider uruchamia 5 testów B1802Tests przy odbiorze fali. Bez zmian widoków, scen, profilu i CargoFit. Bez visual-qa i PNG. Dowody wyłącznie w worktree zgodnie z ograniczeniem zapisu.
