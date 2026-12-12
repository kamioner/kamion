1. Sprawdzono gałąź, D43, docs/06, ADR 0182 i 0297 oraz dostęp do API Commons przez curl.exe.
Dalej: uv run --no-project python research/refs-pojazdy/commons.py
2. Zebrano metadane API i przejrzano pierwsze dwie plansze. Odrzucono m.in. kadry wtórne c3 i c5. Miniatury zostają poza Git.
Dalej: Get-ChildItem Data/raw/refs/refs-pojazdy/*.json
3. Przejrzano plansze, sprawdzono opisy 4×2 i lokalizacje w Commons. Manifest i lokalny indeks dla artystów gotowe.
Dalej: uv run --no-project python research/refs-pojazdy/commons.py
4. Audyt czterech archiwalnych kamer, sześć zadań i raport WYNIKI.md. Testy GIS 77/77.
Dalej: Start-Process Data/raw/refs/refs-pojazdy/index.html
5. Dołączono raport, zestawienie PNG i log testów do gałęzi. Robocze zdjęcia poza Git.
Dalej: Get-Content artifacts/research-pojazdy-s25/WYNIKI.md -Encoding utf8
