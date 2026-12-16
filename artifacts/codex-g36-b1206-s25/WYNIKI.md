# B-1206 | PASS offline

Gałąź codex-g36-b1206-s25, start a0ccf72ae zawiera 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres z karty. Dane prób to WORKING_VALUE.

Przed zmianą [log bazowy](przed.log) pokazuje Snapshot.TotalCost dla kolejnych prefiksów kosztów 4, 6, 2, 8 PLN. Sumy wynoszą 4, 10, 12, 20 PLN. Snapshot nie wyznacza przekroczenia.

Po zmianie [log próby](po.log) potwierdza te same sumy. Przy limicie 10 PLN drugi zakup nie alarmuje. Trzeci (ReceiptId 00000000-0000-0000-0000-000000000003) daje 12 PLN i nadwyżkę 2 PLN. Czwarty nie zmienia wyniku. PASS także dla pustego wejścia, 0,01 PLN przy limicie 0 oraz odrzucenia limitu −0,01 PLN przez ArgumentOutOfRangeException.

## Odtworzenie z katalogu worktree

    dotnet run --project artifacts/codex-g36-b1206-s25/proba

SDK 10.0.404. proba/proba.csproj kopiuje do obj rzeczywiste FuelLedger, DeliveryLedger, DeliveryReceipt, RefuelVolume i RefuelBudgetLimit. proba/Program.cs wykonuje asercje. proba/Unity.cs zastępuje atrybut SerializeField oraz Application, TextAsset, Resources i JsonUtility. Dostęp do funkcji silnika rzuca NotSupportedException. Próba korzysta z konstruktorów wewnętrznych w tej samej kompilacji, NUnit tworzy paragony przez refleksję.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/RefuelBudgetLimit.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1206Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, oba logi i trzy pliki próby wymienione powyżej.

FindFirstExcess przyjmuje uporządkowane paragony jednej firmy. Wywołujący odpowiada za dobór firmy i kolejność. Metoda odejmuje Cost od limitu do pierwszego przekroczenia, zwraca null przy braku przekroczenia. Bez zmian źródła, profilu i UI. Kontrola GUID w Assets oraz git diff --check przeszły.

Unity UNVERIFIED (D107). Lider uruchamia cztery testy Game.Tests.EditMode.B1206Tests w zbiorczym odbiorze fali 36. Bez visual-qa, build_world i pytest GIS.
