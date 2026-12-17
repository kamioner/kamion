# B-1912 — zwrot kaucji za puste skrzynki na paletach

Gałąź codex-g43-b1912-s25, baza e2bbd0c2d4. Brak S38 w bazie, zakres z karty.
Dodano Gameplay/CrateDepositLots.cs i Tests/EditMode/B1912Tests.cs pod game/Assets/_Project oraz oba .meta. GUID unikalne w game.
Calculate przyjmuje jeden uznany zwrot zbiorczy i stan otwartych partii. Uwzględnia wydanie w sekundzie zwrotu i pomija późniejsze wydania.
FIFO według czasu i ID Ordinal w obrębie firmy i typu. Wynik zawiera też nietknięte partie. Bez księgowania i integracji widoków.

Dane WORKING_VALUE w BAZA.md. Model bazowy to założenie o użyciu ostatniej stawki, nie pomiar wcześniejszej gry.

| Zwrot | Baza gr | Składniki gr | Wynik gr | Pozostało A/B | Bez pokrycia |
|---|---:|---|---:|---|---:|
| 5 | 750 | 3 × 100 + 2 × 150 | 600 | 0/3 | 0 |
| 10 | 1200 | 3 × 100 + 5 × 150 | 1050 | 0/0 | 2 |

`dotnet run --project artifacts/codex-g43-b1912-s25/proba` — SDK 10.0.404, log proba.log. proba/proba.csproj kopiuje CargoFit.cs i CrateDepositLots.cs do obj przed kompilacją. Brak atrap i zależności silnika. Asercje w proba/Program.cs przeszły, w tym null → Unknown, None → Incompatible, Pallets → Compatible, remis, filtr, duplikat, ujemna stawka i oba przepełnienia.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77 passed.
Unity UNVERIFIED (D107). Lider uruchamia Game.Tests.EditMode.B1912Tests przy odbiorze fali. Bez zmian wizualnych i renderów.
