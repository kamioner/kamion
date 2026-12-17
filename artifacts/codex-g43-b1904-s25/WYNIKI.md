# B-1904 — zwrot pustych skrzynek

Gałąź codex-g43-b1904-s25, baza e2bbd0c2d4. Dane prób WORKING_VALUE.
W game/Assets/_Project dodano Gameplay/CrateNestHeight.cs i Tests/EditMode/B1904Tests.cs oraz oba pliki .meta.
W tym katalogu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

Uruchom z korzenia worktree `dotnet run --project artifacts/codex-g43-b1904-s25/proba`.
SDK 10.0.404 kopiuje CargoFit.cs i CrateNestHeight.cs do obj i kompiluje z kontrolą przepełnień. Bez atrap silnika.
[Przed](przed.log) CargoFit zwracał tylko zgodność i listę braków. [Po](po.log) PASS 21, pierwsze 9 wejść identyczne.
Dla Pallets, podstawy 100 mm, pierwszej skrzynki 200 mm i przyrostu 50 mm przy wysokości 400 mm limit 9 daje 3 sztuki i 0 mm luzu, limit 2 daje 2 i 50 mm.
Przy 100 mm mieści się sama podstawa, przy 99 mm NoRoomForBase. Null daje Unknown, None daje Incompatible.
Przyjęto nieujemną podstawę i limity, dodatnią pierwszą wysokość i przyrost. Limit zero pozostawia samą podstawę. Luz ma wartość tylko dla Fits.
[Budżety](budzety.log) przez wgpy.cmd, pytest dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge — 77 zaliczonych.
Bez zmian UI, profilu i księgowania. Unity i NUnit EditMode UNVERIFIED według D107. Lider uruchamia B1904Tests przy odbiorze fali.
