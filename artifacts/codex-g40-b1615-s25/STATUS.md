1. Baza d3589a9100 zawiera 56bd151e3, CargoFit bez różnic. Próba bazowa zapisana w przed.log.
Następnie po dodaniu logiki: dotnet build artifacts/codex-g40-b1615-s25/proba
2. Bilans po formatach skompilowany z CargoFit. Indeks wskazuje ruch na wejściu, brak liczony w long.
Następnie: dotnet run --project artifacts/codex-g40-b1615-s25/proba
3. PASS 25 w .NET, dodano 3 testy EditMode bez uruchamiania. Oba GUID występują po razie w Assets.
Następnie: git diff --check d3589a9100 HEAD
4. Poprawiono lokalną funkcję Move. Kompilacja z NUnit bez błędów i ostrzeżeń, ponownie PASS 25, budżety 77/77.
Następnie: git diff --stat d3589a9100 HEAD
5. Raport WYNIKI.md gotowy, Unity UNVERIFIED do zbiorczego odbioru lidera.
Następnie: git diff --check d3589a9100 HEAD
