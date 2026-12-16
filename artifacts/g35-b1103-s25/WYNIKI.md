# B-1103 · codex-g35-b1103-s25

Start 630693abc zawiera c250c424d. Offline PASS, SDK 10.0.404, kod wyjścia 0.
Z katalogu worktree uruchom `dotnet run --project artifacts/g35-b1103-s25/proba`.
Projekt proba/proba.csproj kopiuje do obj rzeczywiste DeliveryLedger, UnassignedTrips i BranchRepairDelta. Program.cs buduje migawki w pamięci bez zapisu profilu. Brak atrap silnika i zależności Unity.

## Próba WORKING_VALUE

[baza.log](baza.log) zawiera pełne ID i raporty Find. Przed naprawą A, B i C miały MissingEntry przy pustej mapie. Po usunięciu A, przypisaniu B do west i wpisaniu spacji dla C pozostał 1 brak z 3. Różnica ID raportów obejmuje A i B.
[wynik.log](wynik.log) pokazuje na tych samych wejściach 1 odzyskany kurs B i 1 zmianę C z MissingEntry na BlankBranchId. Powtórzenie i rozłączne zakresy dały po 0 odzyskanych i 0 zmian.

## Pliki i odbiór

Pod game/Assets/_Project dodano Gameplay/BranchRepairDelta.cs i Tests/EditMode/B1103Tests.cs wraz z .meta. Oba GUID występują po razie w Assets. Pozostałe pliki to ta dokumentacja, STATUS.md, próba i logi.
Compare zakłada kompletne raporty Find jednej firmy z unikalnymi ID oraz jawne zakresy kursów. Zachowuje kolejność wcześniejszego raportu. Bez zmian UI i profilu.
Unity UNVERIFIED (D107). Lider uruchomi B1103Tests w zbiorczym EditMode fali 35. Bez visual-qa i testów GIS.
