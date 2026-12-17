# B-1615 · Bilans pustych palet

Gałąź codex-g40-b1615-s25, start d3589a9100 zawiera 56bd151e3. CargoFit identyczny w obu rewizjach. Próba bazowa w 14af30f44.

## Porównanie

Dane WORKING_VALUE, początkowo A=1 i B=4. Obie trasy sprawdzono przy każdej deklaracji. Logi [przed](przed.log) i [po](po.log) zawierają kolejno numer postoju, format i zmianę liczby sztuk.

| Deklaracja i ruchy | Przed | Po |
|---|---|---|
| null, obie trasy | Unknown | Unknown |
| None, obie trasy | Incompatible | Incompatible |
| Pallets, postój 1 +2 A, postój 2 −1 A i −4 B | Compatible bez salda | Complete, wracają 2 A i 0 B |
| Pallets, postój 1 −3 A, postój 2 +2 A | Compatible bez salda | Shortage, indeks 0, brakuje 2 A |

Calculate zwraca wspólny wynik dla obu skórek. Przyjęto nieujemne, niemalejące numery postojów i kolejność wejścia w obrębie postoju. Format to dokładny identyfikator z rozróżnieniem wielkości liter, bez skrajnych spacji. Nieobecny format zaczyna od zera. Zerowy ruch jest błędem. Stan mieści się w int, obliczenia i niedobór w long. Pierwszy błąd zatrzymuje obliczenia, MoveIndex wskazuje ruch od zera, −1 oznacza brak powiązania z ruchem. Brak zmian UI, profilu, ekonomii i scen.

## Dowody offline

- `dotnet run --project artifacts/codex-g40-b1615-s25/proba` dało PASS 25. SDK 10.0.404 kopiuje CargoFit.cs i PalletReturnBalance.cs do obj/copy. Brak atrap silnika i zależności Unity.
- `dotnet build artifacts/codex-g40-b1615-s25/proba -p:CheckTests=true` kompiluje też kopię B1615Tests.cs z lokalnym NUnit 3.14.0 z pamięci NuGet. [Log](build.log) potwierdza 0 błędów i 0 ostrzeżeń.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` dało [77 zaliczonych](budzet.log).

## Pliki i odbiór

Dodano game/Assets/_Project/Gameplay/PalletReturnBalance.cs i game/Assets/_Project/Tests/EditMode/B1615Tests.cs z osobnymi .meta o unikalnych GUID. W katalogu raportu są STATUS.md, WYNIKI.md, cztery logi oraz proba/Program.cs i proba/proba.csproj.

Unity **UNVERIFIED** zgodnie z D107. Bez visual-qa i build_world. Lider uruchamia trzy testy Game.Tests.EditMode.B1615Tests w zbiorczym odbiorze fali.
