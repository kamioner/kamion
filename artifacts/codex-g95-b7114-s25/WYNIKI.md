# B-7114 · Kaucja za zwrot skrzyń

Baza a259c2330356ea391f0c734f54321033086fa007 bez modelu i testów B-7114. SHA kodu z testami 025e5e7a1c1e6d6035bef126604ca11d83d24827.
Dodano Gameplay/KilnTileDeposit.cs i Tests/EditMode/B7114Tests.cs pod game/Assets/_Project wraz z .meta. Oba GUID unikalne w śledzonych .meta gry. SHA-256 kopii trzech plików C# zgodne z oryginałami.

## Dane WORKING_VALUE i wyniki w groszach PLN

| Wydanie | Skany | Zwrot | Zablokowane |
|---|---|---:|---:|
| A 1250, B 3400, C 1250 | przed skanami (suma stawek) | 0 | 5900 |
| jak wyżej | B, a, B, A | 4650 | 1250 |
| A long.MaxValue − 1, a 1 | brak | 0 | 9223372036854775807 |
| jak wyżej | a, A, A | 9223372036854775807 | 0 |

Pierwsza seria daje kolejno Accepted, Foreign, Duplicate, Accepted. Status odpowiada indeksowi skanu. ID porównywane ordinal, bez białych znaków na brzegach. Przyjęto dodatnie stawki i dopuszczono pustą listę wydań. Niepoprawne dane powodują wyjątek argumentu, przepełnienie sumy wydań powoduje OverflowException. Unknown i Incompatible kończą obliczenie przed walidacją, bez rozliczenia. Bez księgowania.

## Odtworzenie z katalogu worktree

~~~powershell
$p = 'artifacts/codex-g95-b7114-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/KilnTileDeposit.cs,game/Assets/_Project/Tests/EditMode/B7114Tests.cs $p
dotnet test $p --logger 'console;verbosity=detailed'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

.NET SDK 10.0.404, NUnit 3.14.0, Game.Tests.EditMode.B7114Tests. Offline 15/15 przypadków, 41 wywołań Assert w przeliczeniu na przypadki (9 + 5 + 3 + 4×2 + 5×2 + 2×1 + 4). Log [dotnet.log](dotnet.log).
Budżety 77/77 w 130,50 s, [budget.log](budget.log).

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider przy odbiorze fali powinien uruchomić EditMode i potwierdzić 15 przypadków klasy w XML.
