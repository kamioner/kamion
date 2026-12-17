# B-1814 · codex-g42-b1814-s25

Start e2bbd0c2d4 zawiera wskazaną bazę 36f0a0379. Offline PASS na SDK 10.0.404.
Uruchom `dotnet run --project artifacts/codex-g42-b1814-s25/proba`. Projekt kopiuje CargoFit.cs i BulkDryReceipt.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Wersja bazowa próby w 3fbab80a9.

Dane WORKING_VALUE w przed.log i po.log. Dwie partie po 1 kg, cel 2 g. Baza CargoFit podawała tylko werdykt.

| Deklaracja | Wilgotność każdej partii (pb) | Przed | Po | Suche g | Różnica g |
|---|---|---|---|---:|---:|
| null | 10000, 9994 lub 10001 | Unknown | Unknown | — | — |
| None | 10000, 9994 lub 10001 | Incompatible | Incompatible | — | — |
| LooseBulk | 10000 | Compatible | Accepted | 0 | -2 |
| LooseBulk | 9994 | Compatible | Accepted | 1 | -1 |
| LooseBulk | 10001 | Compatible | InvalidInput | — | — |

Założenia obejmują dodatnie całkowite kg, niepustą listę i nieujemny cel. Różnica to pełne gramy po zsumowaniu minus cel. Próba sprawdza też nadwyżkę, brak mutacji, błędne wejścia i granice long.
Pliki gry pod game/Assets/_Project to Gameplay/BulkDryReceipt.cs i Tests/EditMode/B1814Tests.cs oraz ich .meta. W katalogu raportu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.
Budżety GIS przez wgpy.cmd według STATUS.md z dodatkowym --basetemp=artifacts/codex-g42-b1814-s25/tmp. Wynik w gis.log po 77,16 s, 77 zaliczonych.
Unity UNVERIFIED według D107. Bez zmian UI, scen, zapisu i bez visual-qa. Lider uruchamia 12 przypadków B1814Tests w zbiorczym EditMode.
