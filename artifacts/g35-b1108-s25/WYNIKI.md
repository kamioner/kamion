# B-1108 · codex-g35-b1108-s25

Start 630693abc. DeliveryLedger, PaidClients i OrphanFilter zgodne z c250c424d.
W game/Assets/_Project dodano Gameplay/OrphanFilterCount.cs i Tests/EditMode/B1108Tests.cs wraz z .meta. Oba GUID unikalne w Assets.
Konstruktor przyjmuje dwa identyfikatory profilu i dwie listy Rows. Porównuje profile ordinalnie i zbiory Delivery.Id. Niespójność zgłasza ArgumentException. Bez zmian źródła, zapisu i obu skórek.

## Próba WORKING_VALUE
Uruchom z katalogu worktree polecenie `dotnet run --project artifacts/g35-b1108-s25/proba`.
proba/proba.csproj kopiuje cztery rzeczywiste pliki C# do obj przed kompilacją (.NET SDK 10.0.404). Bez atrap silnika. proba/Program.cs tworzy syntetyczny Snapshot w pamięci. Litery oznaczają dostawy, A,A powtarza ten sam Guid.
Model bazowy z f5fb55926 liczył wiersze i różnicę długości, bez walidacji. To model porównawczy, w grze nie było licznika. Logi przed.log i po.log podają widoczne/ukryte.

| Pełny p[A,B,C] | Przed | Po |
|---|---|---|
| p[A,A] | 2/1 | 1/2 |
| p[A,B,C] po Clear | 3/0 | 3/0 |
| p[A,D] | 2/1 | odrzucono |
| P[A,B,C] | 3/0 | odrzucono |
| p[] | 0/3 | 0/3 |

.NET PASS 5/5. Budżety GIS 77 PASS w 127,78 s (budzety.log, komenda w STATUS.md).
Unity UNVERIFIED zgodnie z D107. Bez visual-qa i zmian wizualnych. Lider uruchamia B1108Tests przy odbiorze EditMode fali 35, w tym przypadek dwóch ID tej samej definicji i powtórzenia w pełnym raporcie.
