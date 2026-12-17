1. HEAD b887c95397 zawiera e2bbd0c2d4. Model bazowy CargoFit wykonany dla 8 przypadków WORKING_VALUE, wyniki w base.log.
Następnie po dodaniu modelu i asercji uruchom dotnet run --project artifacts/codex-g44-b2008-s25/proba
2. ReceiptRecountVote i kopie obu źródeł w obj. Wszystkie 8 przypadków zgodne z oczekiwaniami.
Następnie dodaj NUnit i sprawdź granice przez dotnet run --project artifacts/codex-g44-b2008-s25/proba
3. Próba granic i błędów PASS. B2008Tests zapisane, Unity UNVERIFIED.
Następnie sprawdź git diff --check b887c95397 i testy GIS przez wgpy.cmd.
4. GIS 77/77 PASS, GUID unikalne, raport WYNIKI.md gotowy. Unity UNVERIFIED.
Następnie lider w zbiorczym odbiorze po zajęciu slotu uruchamia pwsh scripts/test.ps1 -Platform EditMode
