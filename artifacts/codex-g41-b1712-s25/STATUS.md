1. HEAD 36f0a0379 zawiera 56bd151e3. CargoFit zwrócił trzy werdykty bez czasów w 12 próbach WORKING_VALUE.
Dalej: dotnet run --project artifacts/codex-g41-b1712-s25/proba po dodaniu zegara.
2. Zegar i próba .NET PASS. 12 porównań i 12 przypadków brzegowych WORKING_VALUE.
Dalej: git diff --cached --check po dodaniu NUnit i raportu.
3. Budżety GIS 77/77 PASS przez wgpy.cmd.
Dalej: git diff --cached --check po zapisaniu testów.
4. NUnit i raport gotowe. Unity UNVERIFIED (D107), odbiór przez lidera.
Powtórka: dotnet run --project artifacts/codex-g41-b1712-s25/proba
