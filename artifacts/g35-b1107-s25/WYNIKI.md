# B-1107 · PASS offline

Gałąź codex-g35-b1107-s25 od 630693abc zawiera c250c424d. ReceiptSelection.cs bez różnic względem bazy karty.
W game/Assets/_Project dodano Gameplay/ReceiptPage.cs i Tests/EditMode/B1107Tests.cs wraz z .meta. Oba GUID-y unikalne w śledzonych Assets. git diff --check bez błędów.

## Powtórzenie

`dotnet run --project artifacts/g35-b1107-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje do obj rzeczywiste DeliveryLedger, DeliveryReceipt, ReceiptSelection i ReceiptPage. proba/Program.cs tworzy syntetyczny Snapshot w pamięci. Bez atrap silnika. Test NUnit używa tymczasowego pliku księgi przez publiczne API.

## Dane i wyniki WORKING_VALUE

Wybrano szósty kwit z sześciu w kolejności dostaw. Profil obcy zachowuje identyfikator dostawy. Log bazowy [przed.log](przed.log) z 3dfa51aa2, wynik [po.log](po.log) z 67646c89d. Przeszło 7/7 przypadków.

| Wejście | RestoreIndex przed | (strona, pozycja) po |
|---|---|---|
| Pojemność 5 | 5 | (1, 0) |
| Pojemność 6 | 5 | (0, 5) |
| Pozostało pierwszych pięć | -1 | (null, null) |
| Tylko obcy profil | -1 | (null, null) |
| Bez zaznaczenia | -1 | (null, null) |
| Pojemność 0 lub -1, bez zaznaczenia | model nie przyjmuje pojemności | ArgumentOutOfRangeException w obu próbach |

ReceiptPage.FromIndex przyjmuje wynik RestoreIndex i pojemność. Obie współrzędne liczone od zera. Istniejące wyszukiwanie nadal odpowiada za zgodność profilu i czyszczenie zaznaczenia. Bez zmian widoków, zapisu i scen.

Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez visual-qa i testów GIS. Lider uruchamia zbiorczo `pwsh scripts/test.ps1 -Platform EditMode` i sprawdza Game.Tests.EditMode.B1107Tests.
