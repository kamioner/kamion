# B-1404 · codex-g38-b1404-s25

Baza a2b6e13f4 bez BACKLOG-S33. Zakres według karty. Wynik offline PASS.

## Odtworzenie
`dotnet run --project artifacts/codex-g38-b1404-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje CargoFit.cs i CargoBatchCheck.cs do obj przed kompilacją. Brak atrap silnika, oba pliki wymagają wyłącznie bibliotek standardowych. proba/Program.cs sprawdza wyniki i brak mutacji.

## Porównanie WORKING_VALUE
Dla [Refrigeration, Refrigeration, null] i deklaracji None model bazowy zwrócił dwa razy Incompatible z Refrigeration oraz raz Unknown (przed.log). Po agregacji KnownRequired = Refrigeration, Missing = [Refrigeration], UnknownIndices = [2] (trzecia partia). Łączny status Unknown zachowuje potwierdzony brak. Wszystkie 8 przypadków PASS (po.log).

Przyjęto, że null lub nieznany bit unieważnia całą daną maskę zgodnie z CargoFit. Nieznana deklaracja zachowuje znane wymagania. Pusta lista przy None daje Compatible, brak listy daje Unknown. Kolejność braków według pierwszego wystąpienia, wewnątrz partii według CargoFit. Bez oceny masy i mieszania.

## Pliki i odbiór
Dodano game/Assets/_Project/Gameplay/CargoBatchCheck.cs oraz game/Assets/_Project/Tests/EditMode/B1404Tests.cs z unikalnymi .meta. Pozostałe pliki to ta dokumentacja, STATUS.md, próba i logi w katalogu zadania.
Budżety GIS przez wgpy.cmd (komenda w STATUS.md) 77/77 PASS w 140,90 s (budzety.log).
Unity UNVERIFIED (D107). Lider uruchamia Game.Tests.EditMode.B1404Tests przy odbiorze fali. Bez zmian widoków, scen, profilu i CargoFit. Bez visual-qa i buildu.
