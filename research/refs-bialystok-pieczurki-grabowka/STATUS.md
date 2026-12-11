Sprawdzono bbox, kartę, licencje i dostępność czterech arkuszy. ADR 0373 nie ma w tej gałęzi. Dalej: wgpy.cmd research/refs-bialystok-pieczurki-grabowka/teren.py
OSM, ortofoto i kontrola miejska gotowe. Dalej: wgpy.cmd research/refs-bialystok-pieczurki-grabowka/kadry.py
Pobrano 14 zdjęć, lokalnie poza Git. Dalej: wgpy.cmd -B research/refs-bialystok-pieczurki-grabowka/plansze.py
Analiza sieci, oględziny 14 zdjęć i 20 okien ORTO. Testy 77/77. Dalej: wgpy.cmd -B research/refs-bialystok-pieczurki-grabowka/manifest.py
Manifest i odciski SHA-256 gotowe. Dalej: Import-Csv research/refs-bialystok-pieczurki-grabowka/manifest.csv | Group-Object źródło
README i drogi.csv gotowe. Dalej: git diff --check
Raport częściowy i kontrola SHA 34/34. Dalej: Get-Content artifacts/research-bialystok-pieczurki-grabowka-s25/WYNIKI.md -Encoding utf8
Kontrola formatowania oraz daty Commons 5343774. Dalej: git diff --check 42fd1cf2b^ HEAD
