1. Baza a0ccf72ae, brak S32. Model wyliczył 7 przypadków WORKING_VALUE (przed.log). Po dodaniu algorytmu: dotnet run --project artifacts/codex-g37-b1303-s25/proba
2. .NET 7/7 zgodnych bez mutacji, 2/2 odrzuconych długości. Po dodaniu NUnit: git diff --cached --check
3. Dodano NUnit i raport, GIS 77/77. Lider przy odbiorze fali: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
