1. HEAD 460f6d435 zawiera bazę 36f0a0379. Zapisano wejścia WORKING_VALUE i wyniki CargoFit w przed.log.
Następnie po dodaniu modelu i asercji wykonaj `dotnet run --project artifacts/codex-g42-b1809-s25/proba`.
2. BulkScalePair i kopia .NET przeszły 8 scenariuszy WORKING_VALUE w obu porządkach, bez zmian wejścia.
Następnie dodaj testy EditMode i rozszerz próbę, uruchom `dotnet run --project artifacts/codex-g42-b1809-s25/proba`.
3. Próba .NET PASS także dla long.MaxValue i walidacji. Dodano 4 testy EditMode (UNVERIFIED). GIS 77/77 PASS.
Następnie sprawdź zakres przez `git diff --stat 460f6d435 HEAD` i zapisz WYNIKI.md.
4. Raport gotowy, kopie źródeł zgodne SHA-256. Lider odbiera EditMode w fali 42.
Kontrola offline: `dotnet run --project artifacts/codex-g42-b1809-s25/proba`.
