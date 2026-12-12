Etap 1. Sprawdzono rejestr i kartę. Brak pliku ADR 0378. Wyciąg 236 rekordów © OpenStreetMap contributors, ODbL 1.0, podlaskie-261108.osm.pbf.
Następnie sprawdź źródła obrazów poleceniem Get-Content artifacts/research-bialystok-bagnowka-sowlany-s25/wiki
Etap 2. Obejrzano 20 zdjęć Commons (16 wewnątrz) i 16 wycinków GUGiK. SHA-256 w manifeście.
Następnie sprawdź bramy i szwy przez cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B artifacts/research-bialystok-bagnowka-sowlany-s25/check.py
Etap 3. Opracowano 11 odcinków, 12 kamer i 3 miejsca. 77 testów przeszło. Żaden wjazd nie ma potwierdzenia dla HGV.
Następnie sprawdź raport przez Get-Content -Encoding utf8 artifacts/research-bialystok-bagnowka-sowlany-s25/WYNIKI.md
Etap 4. Raport i dowody skopiowane do artifacts/research-bialystok-bagnowka-sowlany-s25/. Zweryfikowano 36 sum.
Kontrola lidera w worktree — git log -4 --oneline

Runda 2. Sprawdzono bbox rejestru, 16 zdjęć w polu, 4 za szwem. Panoramax i Mapillary bez trafień, KartaView ogranicza dostęp. Commons wskazało dalsze kadry na przedłużeniach osi.
Następnie — Import-Csv research/refs-bialystok-bagnowka-sowlany/manifest.csv | Group-Object zakres
Runda 2. Obejrzano 10 nowych kadrów i 4 archiwalne. Dopisano kontekst i pomiary. Następnie — Import-Csv research/refs-bialystok-bagnowka-sowlany/manifest.csv | Group-Object zakres
Runda 2. Zgodne 46 SHA-256, 77 testów zaliczonych. Odbiór częściowy. Następnie — Get-Content -Encoding utf8 artifacts/research2-bialystok-bagnowka-sowlany-s25/WYNIKI.md
