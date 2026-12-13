PBF przycięty do bbox, 806 way i 31 węzłów tematycznych. Rejestr zgodny z kartą. Brak pliku ADR 0380 w tej gałęzi.
Następnie uruchom wgpy.cmd research/refs-bialystok-dojlidy-solniczki/ortho.py po przygotowaniu wycinków.
Obejrzano 32 kadry ORTO i 3 uliczne. Manifest zawiera 35 pozycji.
Następnie: Import-Csv research/refs-bialystok-dojlidy-solniczki/manifest.csv | Group-Object licencja
README i raport gotowe, 77 testów OK, 9 kamer, 2 niezatwierdzone place. Brak 27 zdjęć ulicznych.
Następnie: Get-Content artifacts/research-bialystok-dojlidy-solniczki-s25/WYNIKI.md -Encoding utf8
