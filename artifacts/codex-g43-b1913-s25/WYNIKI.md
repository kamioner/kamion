# B-1913 · odbiór offline

Baza e2bbd0c2d4 bez BACKLOG-S38. Zakres według karty w zleceniu.
Polecenie z katalogu worktree w SDK 10.0.404

`dotnet run --project artifacts/codex-g43-b1913-s25/proba`

Logi [przed](przed.log) i [po](po.log). PASS 5 grup asercji. Wszystkie dane prób to WORKING_VALUE w groszach PLN. Opłaty p = 200, r = 250. CargoFit przed zmianą zwracał tylko zgodność. Po zmianie null daje Unknown, None daje Incompatible, oba bez kwot. Pallets daje Compatible i poniższy wynik.

| ID | Kaucja | Wady | Potrącenie | Zwrot |
|---|---:|---|---:|---:|
| A | 500 | p,p | 200 | 300 |
| B | 300 | p,r | 300 | 0 |
| C | 800 | X,p | do wyjaśnienia | — |
| Wycenione | 800 | | 500 | 300 |

Wynik dla obu widoków pomija C w obu sumach. Przyjęto nieujemne long, porządek Ordinal, ArgumentException dla błędnych danych (w tym powtórzonych ID) i OverflowException dla przepełnienia sum. Kalkulacja jednorazowa bez przedziałów czasu, księgowania i zmian UI.

## Pliki i weryfikacja

- game/Assets/_Project/Gameplay/CrateDamageCredit.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1913Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, oba logi i proba/ (proba.csproj, Program.cs, Checks.cs, CargoFit.cs, CrateDamageCredit.cs).

Kopie obu klas produkcyjnych zgodne bajtowo z Assets. Bez atrap silnika. Checks.cs powtarza metody testów bez atrybutów NUnit, Program.cs zapewnia IsTrue i Throws. Sprawdzono także sortowanie, wielkość liter, nieznany kod po osiągnięciu limitu, wadliwe dane i obie sumy na granicy long.

Unity UNVERIFIED według D107. Lider uruchamia B1913Tests w zbiorczym EditMode. Bez visual-qa, build_world i testów GIS w tej próbie C#.
