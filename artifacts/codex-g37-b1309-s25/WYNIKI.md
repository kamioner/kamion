# B-1309 · codex-g37-b1309-s25
Start a2b6e13f4 zawiera bazę a0ccf72ae. Weryfikacja offline PASS.
W game/Assets/_Project dodano Gameplay/RoutePayoutRange.cs i Tests/EditMode/B1309Tests.cs oraz oba .meta z unikalnymi GUID.
`dotnet run --project artifacts/codex-g37-b1309-s25/proba` (SDK 10.0.404). proba/proba.csproj kopiuje DeliveryLedger.cs i RoutePayoutRange.cs do obj. Brak zależności silnika i atrap.
proba/Program.cs porównuje referencyjny LINQ (przed.log) z jednym przebiegiem po historii firmy (po.log). Wszystkie wejścia zachowały kolejność i referencje.
Dane WORKING_VALUE w PLN dla A. Kolejność wyników to liczba, minimum, maksimum, rozstęp.

| Wejście | Przed (model) | Po |
|---|---|---|
|100, null, 130|2, 100, 130, 30|2, 100, 130, 30|
|null|0, null, null, null|0, null, null, null|
|puste|0, null, null, null|0, null, null, null|
|0|1, 0, 0, 0|1, 0, 0, 0|
|12.35, 900 dla a, 12.34, 12.35|3, 12.34, 12.35, 0.01|3, 12.34, 12.35, 0.01|

budzety.log potwierdza 77/77 PASS przez wgpy.cmd dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge.
Unity UNVERIFIED (D107). Lider uruchamia B1309Tests podczas odbioru fali. NUnit tworzy wpisy przez refleksję z powodu wewnętrznego konstruktora. Bez zmian UI, profilu i scen, bez visual-qa.
