1. Wyciąg PBF, bbox zgodny, ADR 0371 brak. Następnie: Get-Content research/refs-bialystok-dojlidy-stoczni/graf.csv
2. Obejrzano 37 zdjęć i 3 okna orto. Dalej: Import-Csv research/refs-bialystok-dojlidy-stoczni/manifest.csv | Group-Object źródło
3. Opis osi, 36 przecięć, 8 kamer, 3 place. 77 testów OK. Dalej: git diff --check HEAD~2 HEAD -- research/refs-bialystok-dojlidy-stoczni
