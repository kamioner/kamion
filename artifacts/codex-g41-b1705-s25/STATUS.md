1. Baza 56bd151e3 jest przodkiem HEAD 36f0a0379. CargoFit zwrócił trzy werdykty bez oceny paliwa (przed.log). Dalej po dodaniu modelu i asercji: dotnet run --project artifacts/codex-g41-b1705-s25/proba
2. Model i próba .NET PASS 21 (po.log). Dalej po dodaniu NUnit: git diff --cached --check
3. Pięć testów NUnit zapisanych bez uruchamiania. GUID unikalne. GIS 77 PASS. Dalej: git diff --check 36f0a0379
4. Raport zapisany, poprawiono pusty wiersz projektu, powtórka PASS 21. Dalej przy odbiorze fali przez lidera: pwsh scripts/test.ps1 -Platform EditMode
