# B-1205 · PASS offline

W katalogu worktree uruchom `dotnet run --project artifacts/codex-g36-b1205-s25/proba`. SDK 10.0.404. Logi w tym katalogu raportu — [przed](przed.log) i [po](po.log).

## Porównanie WORKING_VALUE

Jedna dostawa, wejście B (86400 s, 3 l), A (86399 s, 2 l), ponownie A z tym samym ReceiptId. Oba zakupy po 6,25 PLN/l.

| Model | Doba 0 | Doba 1 | Razem |
|---|---|---|---|
| FuelLedger.Snapshot po DistinctBy(ReceiptId) w próbie | brak podziału | brak podziału | 5 l, 31,25 PLN |
| FuelDaySplit.Calculate na pełnym wejściu | 2 l, 12,50 PLN | 3 l, 18,75 PLN | 5 l, 31,25 PLN |

Snapshot oczekuje unikalnych paragonów. Nowa funkcja sama zachowuje pierwszy paragon danego ID i zwraca chronologicznie tylko doby z zakupami jednej firmy. Dodatkowa próba A oraz 0,5 l po 5,01 PLN/l w sekundzie 0 daje 2,5 l i 15,005 PLN bez zaokrąglania ani ponownej wyceny. Puste wejście daje pusty wynik.

## Pliki i ograniczenia

- game/Assets/_Project/Gameplay/FuelDaySplit.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1205Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs, proba/Engine.cs i proba/proba.csproj.

MSBuild kopiuje do obj rzeczywiste FuelDaySplit, FuelLedger, RefuelVolume, DeliveryReceipt i DeliveryLedger. Engine.cs zastępuje atrybut SerializeField i deklaruje Application.persistentDataPath, Resources.Load, TextAsset.text i JsonUtility.FromJson. Wywołanie tych API przerwałoby próbę wyjątkiem. Dane powstały w pamięci. NUnit korzysta z refleksji dla wewnętrznego konstruktora Receipt.

Brak BACKLOG-S31 w checkout, zastosowano zakres wiadomości. Bez zmian profilu, UI i konfiguracji. Bez build_world, visual-qa i testów GIS. Unity UNVERIFIED zgodnie z D107. Lider uruchamia trzy testy B1205Tests w zbiorczym odbiorze EditMode fali 36.
