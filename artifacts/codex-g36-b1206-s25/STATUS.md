B-1206 | a0ccf72ae zawiera 630693abc. Brak S31, zakres z karty. SDK 10.0.404, baza PASS.
WORKING_VALUE 4,6,2,8 PLN daje sumy 4,10,12,20. Następnie po dodaniu logiki i asercji:
dotnet run --project artifacts/codex-g36-b1206-s25/proba
Logika, unikalne GUID i 4 testy NUnit gotowe. Próba .NET PASS, trzeci zakup +2 PLN (WORKING_VALUE).
Następnie kontrola zakresu i raport:
git diff --check a0ccf72ae HEAD
Raport gotowy, git diff --check PASS. Unity UNVERIFIED do zbiorczego odbioru D107.
Następnie lider może powtórzyć próbę offline:
dotnet run --project artifacts/codex-g36-b1206-s25/proba
