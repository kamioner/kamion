# B-2106 · codex-g45-b2106-s25

Wynik offline pozytywny. W karcie pozostały zmienne $p i $q, więc zastosowano układ katalogów CargoFit i B1906Tests. W game/Assets/_Project dodano Gameplay/DockTransferJoin.cs oraz Tests/EditMode/B2106Tests.cs i ich .meta. Poza nimi zmiany obejmują STATUS.md i dowody w tym katalogu.

## Próby WORKING_VALUE

| Deklaracja i wejście | Przed, CargoFit | Po, DockTransferJoin |
|---|---|---|
| null lub nieznana flaga 128, obie kolekcje null | Unknown | Unknown |
| None, obie kolekcje null | Incompatible | Incompatible |
| Pallets, wymagane a,B,A,B, skany X@8 A@3 A@4 | Compatible | Waiting, brakuje B,a |
| Pallets, C,A,B, skany C@9 A@14 B@9 A@2 X@17 i odwrotnie | Compatible | Complete w minucie 9, kończą B,C |
| Pallets, A, jeden skan w 0 lub 9223372036854775807 | Compatible | Complete w podanej minucie, kończy A |
| Pallets, A, bez skanów | Compatible | Waiting, brakuje A |
| Pallets, null kolekcji, pusty zestaw wymagań, biały ID, domyślny skan lub minuta −1 | Compatible | Invalid |

Wymagania są zbiorem. ID porównujemy i sortujemy przez StringComparer.Ordinal. Każdy skan musi mieć poprawny ID i nieujemny czas, także dla obcej partii. Poprawne obce skany pomijamy. Potwierdzenia to zdarzenia punktowe od wspólnej epoki. Brak okien i dodatkowych limitów w karcie. Maksimum z minimów nie wymaga arytmetyki na czasie.

## Odtworzenie z katalogu worktree

- dotnet run --project artifacts/codex-g45-b2106-s25/proba
- cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

SDK 10.0.404, C# 9, kontrola przepełnienia włączona. Bez atrap. Git hash-object potwierdził identyczność kopii obu źródeł z grą, w tym CargoFit z b887c95397. Program.cs sprawdza stan, czas i obie listy w 15 próbach oraz dwie właściwości wejścia po obliczeniu. Łącznie 62 udane asercje w run.txt. Cztery zestawy GIS dały 77 zaliczeń w 69,12 s w budgets.txt.

Unity UNVERIFIED według D107. Lider uruchamia pięć testów Game.Tests.EditMode.B2106Tests w odbiorze fali. Bez visual-qa, zmian UI, ekonomii, danych i buildów. Dowody zapisano wyłącznie w worktree zadania.
