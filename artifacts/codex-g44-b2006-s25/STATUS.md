## Próba bazowa WORKING_VALUE
HEAD e856aa9e0d zawiera bazę e2bbd0c2d4. Brak S39, zakres z karty. Model bazowy liczy wiersze.
Wejście (A, mokry), (A, zgnieciony), (A, mokry). Przed scaleniem 3 wpisy, mokry 2, zgnieciony 1. Oczekuję 1 kartonu i po 1 dla obu przyczyn.
Dalej po dodaniu logiki i próby uruchom `dotnet run --project artifacts/codex-g44-b2006-s25/proba`.
## Logika i próba .NET
PASS, 1 karton, obie przyczyny po 1. Unknown i Incompatible bez danych.
Dalej sprawdź wzór NUnit poleceniem `Get-Content game/Assets/_Project/Tests/EditMode/B1403Tests.cs -TotalCount 15`.
## Odbiór
Dodano B2006Tests i raport, GUID unikalne w Assets. Unity UNVERIFIED.
Lider przy odbiorze fali po zajęciu slotu uruchamia `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
