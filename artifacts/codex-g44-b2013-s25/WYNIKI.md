# B-2013 · Kwota sporna

Gałąź codex-g44-b2013-s25, start b887c95397. Wskazana baza e2bbd0c2d4 jest przodkiem, CargoFit.cs bez różnic. Model wspólny dla obu skórek, bez księgowania.

## Odtworzenie

`dotnet run --project artifacts/codex-g44-b2013-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i ReceiptClaimEstimate.cs do obj/copy przed kompilacją. Brak zależności silnika i atrap. Program.cs sprawdza wyniki asercjami. Bazowa wersja próby w 8fd82a011 sprawdzała tylko deklarację, bo CargoFit nie przyjmuje pozycji ani limitów.

## Wyniki WORKING_VALUE w groszach PLN

[Przed](przed.log) i [po](po.log) obejmują 4 zestawy × 3 deklaracje. Wspólny limit 900. Dla null wynik Unknown, dla None Incompatible, w obu przypadkach bez kwot nawet przy danych grożących przepełnieniem. Dla Pallets baza zwracała Compatible bez kwot. Nowe wyniki zgodne z oczekiwaniami, PASS.

| Wejście Pallets | Przed limitami | Po limitach pozycji | Po wspólnym |
|---|---:|---:|---:|
| a 3 × 200 limit 600, A 4 × 250 limit 500 | 1600 | 1100 | 900 |
| A 0 × 250 limit 500 | 0 | 0 | 0 |
| A 2 × long.MaxValue limit 500 | OverflowException | — | — |
| A 1 × long.MaxValue limit 500, a 1 × 1 limit 1 | OverflowException | — | — |

Przy limicie wspólnym 2000 pozostaje 1100 gr. Rozłączność fizycznych sztuk zapewnia scenariusz. Model wymaga unikalnych, niepustych ID i sortuje kopię według StringComparer.Ordinal. Pusta lista oznacza zero. Brak listy, błędne ID lub wartości ujemne przy Compatible powodują wyjątki argumentów. Limit wspólny dotyczy sumy, bez podziału na pozycje.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptClaimEstimate.cs i .meta
- game/Assets/_Project/Tests/EditMode/B2013Tests.cs i .meta
- W katalogu zadania STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i gis.log.

[GIS](gis.log) 77 testów PASS w 71,35 s.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

Unity UNVERIFIED według D107. Bez uruchamiania Unity, builda i visual-qa. Brak zmian wizualnych. Lider uruchamia pięć testów B2013Tests w zbiorczym EditMode fali 44.
