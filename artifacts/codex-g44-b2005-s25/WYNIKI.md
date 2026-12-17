# B-2005 · Odbiór palet

Gałąź codex-g44-b2005-s25, start 94fa863cd8 zawiera e2bbd0c2d4. Brak BACKLOG-S39 w checkout, zakres z karty.
W game/Assets/_Project dodano Gameplay/ReceiptExpiryMargin.cs i Tests/EditMode/B2005Tests.cs z unikalnymi .meta.
Dowody w artifacts/codex-g44-b2005-s25 obejmują STATUS.md, WYNIKI.md, proba/{Program.cs,proba.csproj}, przed.log, po.log i gis.log.

## Próba WORKING_VALUE

`dotnet run --project artifacts/codex-g44-b2005-s25/proba` (SDK 10.0.404, kontrola przepełnień).
MSBuild kopiuje CargoFit.cs i ReceiptExpiryMargin.cs do obj. Brak atrap silnika i zależności Unity.
Log bazowy przed.log z b299e5c81 i po.log mają te same wejścia w stałej kolejności. PASS 20 przypadków .NET.
Odbiór 123 s, produkt i reguła A, minimum 2 doby, deklaracja Pallets. Oczekiwania potwierdzone asercjami.

| Wygaśnięcie (s) | Przed | Po | Pełne doby |
|---|---|---|---|
| 123 | Compatible | Expired | 0 |
| 172923 | Compatible | MeetsMinimum | 2 |
| 172922 | Compatible | TooShort | 1 |
| brak | Compatible | MissingData | — |

Dla produktu a z regułą A wynik zmienia się z Compatible na MissingData (Ordinal).
Deklaracje null i None zachowują odpowiednio Unknown i Incompatible bez obliczeń.
Przyjęto nieujemny czas i minimum, wygaśnięcie wyłączne, zero pozostałych dób po terminie.
Brak kompletu danych lub pasującej reguły ma pierwszeństwo przed oceną czasu. Jedna dostawa daje jeden wynik.
Bez integracji widoków, zmian profilu i księgowania.

## Odbiór

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g44-b2005-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
gis.log potwierdza 77 passed w 109,88 s. Unity i visual-qa UNVERIFIED (D107). Lider uruchamia 21 przypadków B2005Tests w zbiorczym EditMode.
