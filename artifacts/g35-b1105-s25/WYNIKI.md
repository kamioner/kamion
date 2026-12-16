# B-1105 · codex-g35-b1105-s25

.NET SDK 10.0.404 PASS. Początkowy HEAD 630693abc zawiera c250c424d. Zależności próby bez zmian względem bazy karty.

`dotnet run --project artifacts/g35-b1105-s25/proba`

Projekt kopiuje do obj pliki CashReconciliation.cs, CompanyDaySeries.cs, DeliveryAfterGap.cs i LongestBreakReturn.cs z Gameplay. Nie potrzeba atrap silnika. LongestBreakReturn.Find czyta gotową listę, porównuje GapDays i zachowuje pierwsze wystąpienie każdego ID wśród remisów. Bez zmian profilu i widoków.

## Dane i wyniki WORKING_VALUE

Dni symulacji i skrócone ID opłaconych zdarzeń to (0,4), (4,3), (6,2), (10,1). Saldo początkowe 0 PLN, każde zdarzenie +1 PLN, zamknięcie o północy dnia 11.

| Próba | Przed (ID/dni) | Po (ID/dni) |
|---|---|---|
| Raport | 3/3, 2/1, 1/3 | 3/3, 1/3 |
| Pusta historia | [] | [] |
| Powtórzenie w złożonej liście | 2/1, 1/3, 1/3, 3/3 | 1/3, 3/3 |

Log bazowy [przed.log](przed.log) i [log asercji](po.log). Kontrola git diff --check PASS, oba GUID występują po razie w game/Assets.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/LongestBreakReturn.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1105Tests.cs i .meta
- artifacts/g35-b1105-s25/ zawiera proba/Program.cs, proba/proba.csproj, przed.log, po.log, STATUS.md i WYNIKI.md.

Unity UNVERIFIED zgodnie z D107. Lider uruchamia B1105Tests w zbiorczym EditMode fali 35. Bez visual-qa i testów GIS. Próba obejmuje wyłącznie logikę C#.
