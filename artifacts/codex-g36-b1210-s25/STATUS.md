1. Baza a0ccf72ae zawiera 630693abc. Brak S31, zakres z karty. Zapisano odcinki dla 8 prób WORKING_VALUE.
Dalej po dodaniu logiki i asercji: dotnet run --project artifacts/codex-g36-b1210-s25/proba
2. Logika i NUnit gotowe. .NET 8/8 PASS (WORKING_VALUE), oba GUID unikalne w Assets.
Dalej: git diff --check a0ccf72ae HEAD
3. Odcinki zgodne, git diff --check czysty, GIS 77 PASS. Raport gotowy. Unity UNVERIFIED (D107).
Dalej dla lidera przy odbiorze fali po zajęciu slotu: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
